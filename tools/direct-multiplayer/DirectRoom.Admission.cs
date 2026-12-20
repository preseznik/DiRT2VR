namespace DiRT2VR.Multiplayer;

public sealed partial class DirectRoom
{
    // A waiting seat has no rights in the running game. Only a confirmed
    // native entry may extend the grid while preserving the original ordinals.
    Player[] waiting=[];
    TaskCompletionSource<bool>? request;
    IEnumerable<Player> Members => Grid.Drivers.Concat(waiting);
    public IReadOnlyList<Player> Waiting => waiting;
    public bool WaitingForNextRace => waiting.Any(p=>p.Seat==LocalSeat);
    public bool AllowJoinRequests { get; init; }
    public bool LiveEntryEnabled { get; init; }
    public bool CanInviteToRace => wantsToDrive && CanAdmit && !retiredEntry &&
        (entry==null ? live?.Available==true : live!=null && vacancies.Count==2) &&
        Survivors.All(p=>LapFor(p.Seat) is { } lap && DirectLiveEntry.Valid(lap)) &&
        (NextVacancy!=null || Grid.Drivers.Length<Grid.Capacity);
    public int OccupiedSeats => Survivors.Count()+waiting.Length;
    public int? JoiningSeat => entry?.Seat;
    public int QueuedSeat { get; private set; }
    bool wantsToDrive,inviteToRace,liveRound;
    DirectLiveEntry? live;
    public string? PendingDriver { get; private set; }
    internal TimeSpan ReviewTimeout { get; init; } = TimeSpan.FromMinutes(1);

    // Keep the disconnected driver's receipt and DNF until the replacement
    // commits. Native ordinals and the size of the starting grid stay fixed.
    // Seat -> local result index. A waiting observer owns no game or result rows.
    readonly Dictionary<int,int> vacancies=[];
    int? NextVacancy => Grid.Drivers.Where(p=>vacancies.ContainsKey(p.Seat))
        .OrderBy(p=>live==null ? 0 : driving[p.Seat][0]).FirstOrDefault()?.Seat;
    IEnumerable<Player> Survivors => Grid.Drivers.Where(p=>!vacancies.ContainsKey(p.Seat));
    bool Multiple => EntryProvider is IDirectVacancies && (live==null || Grid.Drivers.Length==Grid.Limit);
    readonly List<LobbyConnection> reviews=[];
    int OpenPlaces => Grid.Capacity-Survivors.Count()-waiting.Length;
    bool CanReview => CanAdmit && (reviews.Count==0 || Multiple && vacancies.Count>1 && reviews.Count<OpenPlaces);
    bool Racing => launching && round!=null && gridConfirmed && !resetting && !stop.IsCancellationRequested &&
        roundError==null && closed.SetEquals(vacancies.Keys) && returned.Count==0 && results.Count==0;
    bool CanAdmit => IsHost && AllowJoinRequests && Racing && onTrack && WorkerActive &&
        (entry==null || Multiple && vacancies.Count>1 && entry.Withdrawn==null) && OpenPlaces>0;

    public void AnswerJoin(bool allow) => request?.TrySetResult(allow && CanAdmit);

    public void InviteToRace()
    {
        if (CanInviteToRace && request?.TrySetResult(true)==true) inviteToRace=true;
    }

    void UpdateAdmission()
    {
        if (IsHost && !Racing && entry?.Withdrawn==null) CancelEntry();
        if (!CanAdmit) request?.TrySetResult(false);
        Advertise();
    }

    async Task<bool> ReviewJoin(LobbyConnection link,string driver,CancellationTokenSource timeout,bool drive)
    {
        // One prompt at a time. A second applicant can wait for a different
        // vacancy without replacing the prompt or taking the first driver's seat.
        var raceRound=round;
        reviews.Add(link);
        try
        {
            while (CanAdmit && round==raceRound && reviews[0]!=link)
            {
                timeout.CancelAfter(PeerTimeout);
                await link.SendAsync(new("review",Revision:Grid.Revision),timeout.Token);
                var ack=await link.ReceiveAsync(timeout.Token);
                if (ack.Kind!="waiting" || ack.Revision!=Grid.Revision) return false;
                await Task.Delay(150,timeout.Token);
            }
            return CanAdmit && round==raceRound && await AskHost(link,driver,timeout,drive);
        }
        finally
        {
            reviews.Remove(link);
            Advertise();
        }
    }

    async Task<bool> AskHost(LobbyConnection link,string driver,CancellationTokenSource timeout,bool drive)
    {
        int revision=Grid.Revision;
        bool Current() => CanAdmit && Grid.Revision==revision;
        var decision=request=new(TaskCreationOptions.RunContinuationsAsynchronously);
        wantsToDrive=drive;
        inviteToRace=false;
        PendingDriver=driver;
        Advertise();
        race?.ShowChat(driver+(CanInviteToRace ? " wants to drive now." : " wants to join for the next race.")+" Respond in the lobby.");
        Changed?.Invoke();
        try
        {
            // Each acknowledgement keeps the handshake bounded and detects a
            // withdrawn request even if the host hasn't answered yet.
            var began=Environment.TickCount64;
            do
            {
                timeout.CancelAfter(PeerTimeout);
                await link.SendAsync(new("review",Revision:revision),timeout.Token);
                var ack=await link.ReceiveAsync(timeout.Token);
                if (ack.Kind!="waiting" || ack.Revision!=revision) return false;
                await Task.WhenAny(decision.Task,Task.Delay(750,timeout.Token));
                if (Environment.TickCount64-began>=ReviewTimeout.TotalMilliseconds) decision.TrySetResult(false);
            } while (!decision.Task.IsCompleted && Current());
            if (Current() && await decision.Task)
            {
                PendingDriver=null;
                Changed?.Invoke();
                await link.SendAsync(new("approved",Revision:revision,LiveEntry:inviteToRace),timeout.Token);
                var ready=await link.ReceiveAsync(timeout.Token);
                if (Current() && ready.Kind=="join-ready" && ready.Revision==revision) return true;
            }
            await link.SendAsync(new("denied"),timeout.Token);
            return false;
        }
        finally
        {
            PendingDriver=null;
            request=null;
            Advertise();
            Changed?.Invoke();
        }
    }

    async Task<LobbyMessage> AwaitReview(LobbyConnection link,LobbyMessage review,CancellationTokenSource timeout)
    {
        int revision=review.Revision;
        SetStatus("Race in progress. Waiting for the host to approve joining the lobby…");
        timeout.CancelAfter(ReviewTimeout+PeerTimeout);
        while (review.Kind=="review" && review.Revision==revision)
        {
            await link.SendAsync(new("waiting",Revision:revision),timeout.Token);
            review=await link.ReceiveAsync(timeout.Token);
        }
        if (review.Kind=="denied") return review;
        if (review.Kind!="approved" || review.Revision!=revision) throw new IOException("Invalid host approval.");
        if (review.LiveEntry && !LiveEntryEnabled) throw new IOException("Mid-race driving was not requested.");
        inviteToRace=review.LiveEntry;
        SetStatus("Host approved. Checking this PC’s game configuration and career…");
        timeout.CancelAfter(PeerTimeout);
        try { await Task.Run(()=>ValidateSetup(gameRoot,userRoot),timeout.Token).WaitAsync(timeout.Token); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        { throw new IOException("Could not join this race lobby. "+ex.Message,ex); }
        await link.SendAsync(new("join-ready",Revision:revision),timeout.Token);
        var welcome=await link.ReceiveAsync(timeout.Token);
        if (welcome.Kind!="denied" && (welcome.Kind!="watch" || welcome.Revision!=revision))
            throw new IOException("The race changed during approval.");
        return welcome;
    }

    LobbyMessage Snapshot(int seat) => new("watch",Seat:seat,Grid:Grid,Revision:Grid.Revision,LiveEntry:live!=null,
        Track:Grid.Track,Waiting:waiting,VacantSeats:vacancies.Keys.ToArray(),Snapshot:Grid.Drivers.Select(p=>
            new DriverSnapshot(p.Seat,driving[p.Seat],LapFor(p.Seat))).ToArray());

    static bool ValidWaiting(Grid grid,Player[]? list,int vacantCount) => list!=null &&
        list.Length<=grid.Capacity-grid.Drivers.Length+vacantCount &&
        list.All(p=>p!=null && p.Seat>0 && LobbyConnection.ValidText(p.Name,32) && p==new Player(p.Name,85,Seat:p.Seat)) &&
        grid.Drivers.Concat(list).Select(p=>p.Seat).Distinct().Count()==grid.Drivers.Length+list.Length;

    void RestoreSnapshot(LobbyMessage msg)
    {
        var grid=msg.Grid!;
        if (msg.LiveEntry && DirectLiveEntry.Supports(grid))
            live=new DirectLiveEntry(inviteToRace);
        var vacant=msg.VacantSeats ?? [];
        if (!grid.CanStart || msg.Revision!=grid.Revision || msg.Track!=grid.Track ||
            vacant.Length>0 && (EntryProvider is not IDirectReplacement || live==null && grid.Drivers.Length!=grid.Capacity ||
            (live!=null ? vacant.Length>2 || vacant.Length==2 && grid.Drivers.Length!=Grid.Limit :
                vacant.Length>1 && !Multiple) || vacant.Length>=grid.Drivers.Length ||
                vacant.Distinct().Count()!=vacant.Length ||
                vacant.Any(seat=>seat<=0 || !grid.Drivers.Any(p=>p.Seat==seat))) ||
            !ValidWaiting(grid,msg.Waiting,vacant.Length) || !msg.Waiting!.Any(p=>p.Seat==msg.Seat && p.Name==name) ||
            msg.Snapshot is not { } rows || rows.Length!=grid.Drivers.Length ||
            rows.Any(row=>row?.Receipt==null || vacant.Contains(row.Seat) && row.Lap!=null) || !DirectGridReceipt.Matches(rows.Select(r=>r.Receipt),rows.Length) ||
            !rows.Select(r=>r.Seat).SequenceEqual(grid.Drivers.Select(d=>d.Seat)) ||
            rows.Any(r=>r.Lap!=null && !r.Lap.Advances(null,r.Receipt[0]-'0',grid.RequiredLaps)))
            throw new IOException("The host sent inconsistent race progress.");
        foreach (var row in rows)
        {
            driving.Add(row.Seat,row.Receipt);
            if (row.Lap!=null) progress.Add(row.Seat,row.Lap);
        }
        foreach (int seat in vacant)
        {
            vacancies.Add(seat,-1);
            lost.Add(seat);
            closed.Add(seat);
        }
        waiting=msg.Waiting!;
        round=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        launching=gridConfirmed=true;
    }

    Task PublishWaiting()
    {
        QueuedSeat=live!=null && !retiredEntry ? applicants.FirstOrDefault() : 0;
        Advertise();
        Changed?.Invoke();
        return Broadcast(new("waiting",Revision:Grid.Revision,Waiting:waiting,QueuedSeat:QueuedSeat));
    }
}
