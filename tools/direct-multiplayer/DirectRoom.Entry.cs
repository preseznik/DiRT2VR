namespace DiRT2VR.Multiplayer;

// Ordinary providers keep the lobby seat. A reversible provider can discard
// a pending car independently of the original games.
internal interface IDirectEntry
{
    // Providers with a pre-existing, externally owned game never start a copy.
    bool LaunchClient => false;
    Task PrepareAsync(Grid proposed, DirectLapProgress[] history, CancellationToken token);
    Task ReleaseAsync(CancellationToken token);
    Task<long> ReadOriginAsync(CancellationToken token);
    Task<long> ReadCrossingAsync(CancellationToken token);
    void ApplyOrigin(long originUs);
    void ApplyCrossing(long crossingUs);
    Task<string> ConfirmGridAsync(CancellationToken token);
    Task<int?> Exit { get; }
    void Abort();
}

// A provider that publishes native records must keep them private through
// StageAsync. After Register, Abort may close the game but cannot undo writes.
internal interface IDirectRegistration : IDirectEntry
{
    Task StageAsync(CancellationToken token);
    void Register();
}

// Complete only when registration cannot resume and the original drivers are
// still racing. Any published car must be detached, inactive and hidden.
internal interface IDirectWithdrawal : IDirectRegistration
{
    Task WithdrawAsync(CancellationToken token);
    // True only if this withdrawal also restored a reusable native slot.
    // A hidden car alone can still own a result row.
    bool SlotReleased => false;
}

// Only providers that can detach a committed, appended car and verify the
// original grid may reopen it. A socket loss alone never frees a race slot.
internal interface IDirectReplacement : IDirectEntry
{
    Task RetireAsync(int ordinal, CancellationToken token);
    // Opt in only when the game can reuse this specific original car.
    bool CanReplace(int ordinal,int car) => false;
    int RetiredReport => -1;
}

// A game with multiple missing drivers must prove the inactive row for
// each one, including on an entrant that has never seen the old owners.
internal interface IDirectVacancies : IDirectReplacement, IDirectWithdrawal
{
    void SelectReplacement(int ordinal,int[] otherVacancies);
    int VacancyReport(int ordinal);
}

public sealed partial class DirectRoom
{
    const string RegistrationFailed="Car registration was interrupted. Returning everyone to the lobby without race results.";
    Task entryCleanup=Task.CompletedTask;
    bool retiredEntry;
    int? departingApplicant;
    internal IDirectEntry? EntryProvider { get => live ?? field; init; }
    internal TimeSpan EntryTimeout { get; init; } = TimeSpan.FromSeconds(90);
    internal bool Entering => entry!=null;
    EntryAttempt? entry;
    string? entryTicket;
    // The host can admit another driver only once every active seat has
    // reported progress. At most one first report is outstanding.
    (int Seat,long FirstUs)? awaitingFirstLap;

    // The appending path can shrink the grid, but original drivers leave
    // permanent ordinal positions. Each departure needs its own voting round.
    sealed record Retirement(Guid Attempt,int Seat,Dictionary<int,string>? Original=null)
    {
        internal readonly HashSet<int> Released=[];
        internal bool Started,Local;
        internal int Report=-1;
    }
    Retirement? appended;
    readonly SortedDictionary<int,Retirement> retirements=[];

    void RetireDriver(int seat,Guid attempt)
    {
        if (round==null || EntryProvider is not IDirectReplacement provider ||
            results.Count!=0 || returned.Count!=0 || roundError!=null || !gridConfirmed ||
            !driving.TryGetValue(seat,out var receipt) || !closed.SetEquals(lost)) return;
        int ordinal=receipt[0]-'0';
        if (appended is { } tail)
        {
            if (tail.Seat!=seat || closed.Count!=1) return;
            retirements.Add(seat,tail);
        }
        else
        {
            if (attempt==Guid.Empty || live==null && Grid.Drivers.Length!=Grid.Capacity || ordinal<=1 ||
                (!Multiple && (closed.Count!=1 || entry!=null)) || retiredEntry ||
                Grid.Layout!=null || Grid.HasCustomCars ||
                !provider.CanReplace(ordinal,Grid.Drivers.Single(p=>p.Seat==seat).Car)) return;
            retirements.Add(seat,new(attempt,seat));
        }
        // Losing the last outstanding voter can complete another retirement.
        if (IsHost && Multiple)
            foreach (var other in retirements.Values.Where(r=>r.Seat!=seat).ToArray())
                TryReopen(other);
        StartRetirement();
    }

    void StartRetirement()
    {
        if (round==null || !WorkerActive || entry!=null || retiredEntry || departingApplicant!=null || roundError!=null ||
            returned.Count!=0 || results.Count!=0 || retirements.Values.Any(r=>r.Started)) return;
        if (retirements.Values.FirstOrDefault() is not { } next) return;
        next.Started=true;
        _=ReleaseDriver(next,round.Token);
    }

    async Task ReleaseDriver(Retirement last,CancellationToken cancel)
    {
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(EntryTimeout);
        var provider=(IDirectReplacement)EntryProvider!;
        int ordinal=driving[last.Seat][0]-'0';
        try
        {
            await provider.RetireAsync(ordinal,limit.Token).WaitAsync(limit.Token);
            if (retirements.GetValueOrDefault(last.Seat)!=last || !WorkerActive ||
                !race!.Progress.Departures.Contains((char)('0'+ordinal))) return;
            if (last.Original==null)
            {
                int index=provider is IDirectVacancies multi ? multi.VacancyReport(ordinal) : provider.RetiredReport;
                if (index is <0 or 1 || index>=Grid.Drivers.Length || vacancies.ContainsValue(index) ||
                    Multiple && provider.LaunchClient && race.InitialGrid?.ReportIndex(ordinal,Grid.Drivers.Length)!=index)
                    throw new IOException("Vacant car does not match the original game grid.");
                last.Report=index;
            }
            last.Local=true;
            if (IsHost)
            {
                last.Released.Add(0);
                TryReopen(last);
            }
            else await Send(new("entry",Seat:last.Seat,Track:Grid.Track,Revision:Grid.Revision,
                Entry:new(last.Attempt,"vacant")));
        }
        catch (Exception ex)
        {
            if (retirements.GetValueOrDefault(last.Seat)==last && !disposed)
                Chat?.Invoke("Could not verify the vacant car. "+ex.Message);
        }
    }

    void TryReopen(Retirement last)
    {
        if (!last.Local || results.Count!=0 || returned.Count!=0 || roundError!=null ||
            !closed.SetEquals(lost) || last.Original!=null && closed.Count!=1 ||
            Grid.Drivers.Any(p=>!lost.Contains(p.Seat) && !last.Released.Contains(p.Seat))) return;
        _=Broadcast(new("entry",Seat:last.Seat,Track:Grid.Track,Revision:Grid.Revision,
            Entry:new(last.Attempt,"reopen")));
        Reopen(last);
    }

    void Reopen(Retirement last)
    {
        if ((!last.Local && !WaitingForNextRace) || !retirements.Remove(last.Seat)) return;
        if (last.Original==null)
        {
            vacancies.Add(last.Seat,last.Report);
            UpdateAdmission();
            SetStatus("All remaining games confirmed the vacant car.");
            StartRetirement();
            BeginNextEntry();
            return;
        }
        var former=Grid.Drivers[^1];
        race!.Progress.RetireLast(Grid.Drivers.Length);
        Grid=Grid with { Drivers=Grid.Drivers[..^1] };
        driving.Remove(last.Seat);
        foreach (var pair in last.Original) driving[pair.Key]=pair.Value;
        race.GridReceipt=driving[LocalSeat];
        finishOrders.Remove(last.Seat);
        closed.Remove(last.Seat);
        lost.Remove(last.Seat);
        awaitingFirstLap=null;
        appended=null;
        Chat?.Invoke("Disconnected (DNF) — "+former.Name);
        UpdateAdmission();
        SetStatus("All remaining games confirmed the vacant car.");
    }

    sealed class EntryAttempt(Guid id,Grid proposed,int seat,CancellationToken cancel)
    {
        internal readonly Guid Id=id;
        internal readonly Grid Grid=proposed;
        internal readonly int Seat=seat;
        internal readonly CancellationTokenSource Stop=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        internal readonly HashSet<int> Ready=[];
        internal readonly HashSet<int> Staged=[];
        internal HashSet<int>? Withdrawn;
        internal readonly HashSet<int> Reclaimed=[];
        internal CancellationTokenSource? Retirement;
        internal readonly TaskCompletionSource Publish=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly Dictionary<int,string> Reports=[];
        internal readonly Dictionary<int,int> VacantReports=[];
        internal readonly TaskCompletionSource Released=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource<long> Origin=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource<long> Crossing=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal string? LocalReceipt;
        internal DirectRace? Client;
        internal Task<int?>? Game;
        internal readonly TaskCompletionSource Started=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal LobbyMessage Message(string step,long us=0,string[]? receipts=null) =>
            new("entry",Revision:Grid.Revision,Track:Grid.Track,Seat:Seat,Entry:new(Id,step,us,receipts));
    }

    readonly List<int> applicants=[];
    IEnumerable<int> OtherVacancies(int replacing) =>
        Grid.Drivers.Where(p=>p.Seat!=replacing && vacancies.ContainsKey(p.Seat)).Select(p=>p.Seat);

    bool Eligible(int seat) => Racing && waiting.Any(p=>p.Seat==seat) &&
        Survivors.Count()<Grid.Capacity && Grid.Layout==null && !Grid.HasCustomCars &&
        Survivors.All(p=>progress.ContainsKey(p.Seat)) && (WaitingForNextRace || WorkerActive && onTrack);

    Grid EntryPlan(int seat)
    {
        var driver=waiting.Single(p=>p.Seat==seat);
        if (live!=null) driver=driver with { Car=Grid.Drivers[1].Car };
        if (NextVacancy is not int vacantSeat) return Grid with { Drivers=[..Grid.Drivers,driver] };
        return Grid with { Drivers=Grid.Drivers.Select(p=>p.Seat==vacantSeat ? driver with { Car=p.Car } : p).ToArray() };
    }

    void BeginNextEntry()
    {
        if (!IsHost || entry!=null || retiredEntry || departingApplicant!=null ||
            applicants.Count==0 || !Eligible(applicants[0])) return;
        int seat=applicants[0];
        applicants.RemoveAt(0);
        var msg=new LobbyMessage("entry",Seat:seat,Track:Grid.Track,Revision:Grid.Revision,Entry:new(Guid.NewGuid(),"prepare"));
        if (EntryProvider?.LaunchClient==true)
        {
            if (!DirectRace.ValidTicket(entryTicket)) return;
            if (live!=null && vacancies.Count==2 && NextVacancy is int current)
            {
                int other=OtherVacancies(current).Single();
                if (race?.InitialGrid?.LiveryFor(driving[other][0]-'0') is not int paint)
                {
                    retiredEntry=true;
                    _=PublishWaiting();
                    SetStatus("Could not verify the vacant car. Guests will wait for the next race.");
                    return;
                }
                msg=msg with { Entry=msg.Entry! with { VacantLivery=paint } };
            }
            if (Internet) links[seat].InRace=true;
            msg=msg with { Text=entryTicket!,Addresses=Internet ? [] : EntryPlan(seat).Drivers.Skip(1)
                .Where(p=>!vacancies.ContainsKey(p.Seat)).Select(p=>links[p.Seat].Peer.ToString()).ToArray() };
        }
        _=ReceiveEntry(0,msg);
    }

    // The host may have delivered Register to only part of the grid. Require
    // independent cleanup from every surviving original game, even those
    // without a car. An original driver can also leave during this decision.
    void WithdrawEntry()
    {
        if (entry is not { } a || a.Withdrawn!=null) return;
        if (!a.Publish.Task.IsCompleted || EntryProvider is not IDirectWithdrawal)
        {
            CancelEntry();
            return;
        }
        a.Withdrawn=[];
        a.Stop.Cancel();
        _=Broadcast(a.Message("withdraw"));
        _=ExpireWithdrawal(a,round!.Token);
        _=RetireCar(a);
    }

    async Task ExpireWithdrawal(EntryAttempt a,CancellationToken cancel)
    {
        try { await Task.Delay(EntryTimeout,cancel); }
        catch (OperationCanceledException) { return; }
        if (entry==a) CancelEntry();
    }

    async Task RetireCar(EntryAttempt a)
    {
        using var retirement=CancellationTokenSource.CreateLinkedTokenSource(round!.Token);
        a.Retirement=retirement;
        var token=retirement.Token;
        try
        {
            var provider=(IDirectWithdrawal)EntryProvider!;
            await provider.WithdrawAsync(token).WaitAsync(token);
            if (entry!=a) return;
            var report=a.Message(provider.SlotReleased && !a.Crossing.Task.IsCompleted ? "reclaimed" : "retired");
            if (IsHost) await ReceiveEntry(0,report);
            else await Send(report);
        }
        catch (Exception ex)
        {
            if (entry!=a) return;
            if (!IsHost) _=Send(a.Message("retire-failed"));
            CancelEntry();
            Chat?.Invoke("Could not verify the departing car. "+ex.Message);
        }
        finally { a.Retirement=null; }
    }

    Task TryContinueRace()
    {
        // Check identities, not counts. A guest may confirm and then leave,
        // or leave while it is the last game we are waiting for.
        if (!IsHost || entry is not { Withdrawn: { } retired } a ||
            Grid.Drivers.Any(p=>!closed.Contains(p.Seat) && !retired.Contains(p.Seat)))
            return Task.CompletedTask;
        var sent=Broadcast(a.Message("continue"));
        EndWithdrawal(a);
        return sent;
    }

    void EndWithdrawal(EntryAttempt a)
    {
        entry=null;
        a.Stop.Dispose();
        // A vacant seat has already been retired. Every surviving game
        // must independently confirm reuse for this attempt.
        retiredEntry=IsHost && (a.Crossing.Task.IsCompleted ||
            Grid.Drivers.Any(p=>!closed.Contains(p.Seat) && !a.Reclaimed.Contains(p.Seat)));
        if (retiredEntry && live!=null && applicants.Count>0) _=PublishWaiting();
        // A provider can report a lost car before its TCP connection closes.
        // Do not race the next applicant against the old connection.
        if (IsHost && waiting.Any(p=>p.Seat==a.Seat)) departingApplicant=a.Seat;
        SetStatus("The joining driver left. The race continues.");
        StartRetirement();
        BeginNextEntry();
        Advertise();
    }

    void CancelEntry()
    {
        if (entry is not { } current) return;
        entry=null;
        if (IsHost && Internet && links.TryGetValue(current.Seat,out var joining)) joining.InRace=false;
        if (IsHost && !disposed && roundError==null)
        {
            if (current.Publish.Task.IsCompleted) _=FailRoundAsync(RegistrationFailed);
            else _=Broadcast(current.Message("abort"));
        }
        current.Client?.RequestExit("Race entry cancelled.");
        current.Retirement?.Cancel();
        current.Stop.Cancel();
        current.Stop.Dispose();
        current.Client?.EntryGate?.Dispose();
        bool watching=WaitingForNextRace && LocalSeat!=current.Seat;
        try { if (!watching) EntryProvider?.Abort(); }
        catch (Exception ex) { if (!disposed) Chat?.Invoke("Local late-entry cleanup failed. "+ex.Message); }
        Advertise();
        if (disposed || roundError!=null) return;
        if (IsHost && applicants.Count!=0 && !current.Publish.Task.IsCompleted)
        {
            if (live==null) ui.Post(_=>BeginNextEntry(),null);
            else
            {
                retiredEntry=true;
                _=PublishWaiting();
            }
        }
        if (LocalSeat==current.Seat && Connected) SetStatus("Race entry cancelled. Waiting in the lobby for the next race.");
        else if (live!=null && WorkerActive) SetStatus("Race entry cancelled. The original drivers can keep racing.");
        else Changed?.Invoke();
    }

    async Task StartEntryClient(EntryAttempt current,LobbyMessage request,CancellationToken cancel)
    {
        var plan=current.Grid;
        int[] vacant=Enumerable.Range(1,plan.Drivers.Length-1).Where(i=>vacancies.ContainsKey(plan.Drivers[i].Seat)).ToArray();
        if (!DirectRace.ValidTicket(request.Text) || request.Addresses?.Length!=(Internet ? 0 : plan.Drivers.Length-1-vacant.Length) ||
            !request.Addresses.All(a=>System.Net.IPAddress.TryParse(a,out var ip) && LobbyConnection.IsPrivate(ip)))
            throw new IOException("Missing or invalid race connection.");
        if (!await confirmLocalLaunch().WaitAsync(cancel)) throw new IOException("Game launch declined.");
        cancel.ThrowIfCancellationRequested();
        var client=current.Client=CreateRace();
        client.Internet=internet;
        client.CheckEntryRoster=true;
        client.LocalIndex=Array.FindIndex(plan.Drivers,p=>p.Seat==current.Seat);
        client.GuestAddresses=request.Addresses;
        client.VacantIndices=vacant;
        live?.Attach(client,plan,request.Entry!.VacantLivery);
        client.RecordLapTelemetry=RecordLapTelemetry;
        if (ChatOverlay) client.SendChat=text=>Post(client,()=>Connected ? ChatAsync(text) : Task.CompletedTask);
        client.ConfigureVr=ConfigureLocalVr;
        client.LayoutInstallRoot=layoutRoot;
        var gate=client.EntryGate=new DirectEntryGate();
        var game=current.Game=client.RunAsync(gameRoot,packageRoot,userRoot,false,plan,links[0].Peer,
            s=>ui.Post(_=>{ if (entry==current) SetStatus(s); },null),
            ()=>client.Launch(request.Text),_=>{},cancel,()=>current.Started.TrySetResult());
        entryCleanup=WatchNewGame(current,game);
        await gate.WaitAsync(game,cancel);
    }

    async Task WatchNewGame(EntryAttempt current,Task<int?> game)
    {
        string reason="DiRT 2 closed while joining.";
        try { await game; }
        catch (Exception ex) { reason=ex.Message; }
        if (entry!=current) return;
        _=Send(current.Message("failed"));
        // A commit can already be in flight after our final receipt. Keep the
        // attempt until the host decides, so a committed exit gets reported.
        if (current.LocalReceipt==null) CancelEntry();
        Chat?.Invoke(reason);
    }

    async Task RunEntry(EntryAttempt current,LobbyMessage request)
    {
        var token=current.Stop.Token;
        var provider=EntryProvider!;
        Task ReportEntry(LobbyMessage msg) => IsHost ? ReceiveEntry(0,msg) : Send(msg);
        try
        {
            var history=progress.Values.OrderBy(l=>l.Ordinal).ToArray();
            if (live!=null && LocalSeat==current.Seat && !inviteToRace)
                throw new IOException("You chose to wait for the next race.");
            if (NextVacancy is int replacing && provider is IDirectVacancies multi)
                multi.SelectReplacement(driving[replacing][0]-'0',OtherVacancies(replacing)
                    .Select(seat=>driving[seat][0]-'0').ToArray());
            await provider.PrepareAsync(current.Grid,history,token).WaitAsync(token);
            if (provider.LaunchClient)
            {
                if (LocalSeat==current.Seat) await StartEntryClient(current,request,token);
                else await race!.WaitForRosterAsync(NextVacancy==null ? current.Grid.Drivers.Length-1 : Grid.Drivers.Length,token);
            }
            else if (LocalSeat==current.Seat && provider is IDirectRegistration)
            {
                current.Game=provider.Exit;
                entryCleanup=WatchNewGame(current,current.Game);
            }
            token.ThrowIfCancellationRequested();
            await ReportEntry(current.Message(provider is IDirectWithdrawal ? "withdraw-ready" :
                provider is IDirectRegistration ? "stage-ready" : "ready"));
            await current.Released.Task.WaitAsync(token);
            await provider.ReleaseAsync(token).WaitAsync(token);
            token.ThrowIfCancellationRequested();
            current.Client?.EntryGate?.Release();
            if (provider is IDirectRegistration registration)
            {
                await registration.StageAsync(token).WaitAsync(token);
                token.ThrowIfCancellationRequested();
                await ReportEntry(current.Message("staged"));
                await current.Publish.Task.WaitAsync(token);
                token.ThrowIfCancellationRequested();
                registration.Register();
            }
            if (IsHost)
                await ReportEntry(current.Message("origin",await provider.ReadOriginAsync(token).WaitAsync(token)));
            var origin=await current.Origin.Task.WaitAsync(token);
            if (!IsHost) provider.ApplyOrigin(origin);
            if (LocalSeat==current.Seat)
                await ReportEntry(current.Message("line",await provider.ReadCrossingAsync(token).WaitAsync(token)));
            var first=await current.Crossing.Task.WaitAsync(token);
            if (LocalSeat!=current.Seat) provider.ApplyCrossing(first);
            var receipt=await provider.ConfirmGridAsync(token).WaitAsync(token);
            if (current.Client is { } client)
            {
                await current.Started.Task.WaitAsync(token);
                if (client.GridReceipt!=receipt)
                    throw new IOException("The new game did not confirm its car.");
            }
            token.ThrowIfCancellationRequested();
            if (current.Game?.IsCompleted==true) throw new IOException("DiRT 2 closed while joining.");
            if (NextVacancy is int original && provider is IDirectVacancies sparse)
            {
                foreach (int seat in OtherVacancies(original))
                {
                    int ordinal=driving[seat][0]-'0';
                    int report=sparse.VacancyReport(ordinal);
                    if (report is <0 or 1 || report>=Grid.Drivers.Length || current.VacantReports.ContainsValue(report) ||
                        LocalSeat!=current.Seat && vacancies[seat]!=report ||
                        current.Client!=null && current.Client.InitialGrid?.ReportIndex(ordinal,Grid.Drivers.Length)!=report)
                        throw new IOException("Unconfirmed vacant car in the new grid.");
                    current.VacantReports.Add(seat,report);
                }
            }
            current.LocalReceipt=receipt;
            await ReportEntry(current.Message("confirmed",receipts:[receipt]));
        }
        catch (Exception ex)
        {
            if (entry!=current || current.Withdrawn!=null) return;
            if (!IsHost) _=Send(current.Message("failed"));
            // An original game can notice the missing car before the lobby
            // notices the socket closing. Keep it available for withdrawal.
            if (IsHost) WithdrawEntry();
            else if (LocalSeat==current.Seat || provider is not IDirectWithdrawal || !current.Publish.Task.IsCompleted)
                CancelEntry();
            Chat?.Invoke(ex is OperationCanceledException ? "Race entry timed out." : "Could not join this race. "+ex.Message);
        }
    }

    async Task ReceiveEntry(int sender,LobbyMessage msg)
    {
        if (msg.Revision!=Grid.Revision || msg.Track!=Grid.Track || msg.Entry is not { } signal ||
            signal.Attempt==Guid.Empty || !launching || round==null) return;
        if (signal.Step is "vacant" or "reopen")
        {
            if (!retirements.TryGetValue(msg.Seat,out var last) || last.Attempt!=signal.Attempt) return;
            if (IsHost && signal.Step=="vacant" && driving.ContainsKey(sender) && !closed.Contains(sender)
                && last.Released.Add(sender)) TryReopen(last);
            else if (!IsHost && sender==0 && signal.Step=="reopen") Reopen(last);
            return;
        }
        if (signal.Step=="prepare" && sender==0 && entry==null)
        {
            // Other waiting clients follow the attempt so they can validate the
            // committed grid, without receiving a ticket or running a provider.
            bool watching=WaitingForNextRace && LocalSeat!=msg.Seat;
            if (!Eligible(msg.Seat) || !watching && (EntryProvider==null || EntryProvider.LaunchClient!=DirectRace.ValidTicket(msg.Text)))
            {
                if (!IsHost && !watching) await Send(new("entry",Seat:msg.Seat,Track:msg.Track,Revision:msg.Revision,Entry:new(signal.Attempt,"failed")));
                return;
            }
            var plan=EntryPlan(msg.Seat);
            if (QueuedSeat==msg.Seat) QueuedSeat=0;
            var started=entry=new EntryAttempt(signal.Attempt,plan,msg.Seat,round.Token);
            Advertise();
            if (live!=null) SetStatus(LocalSeat==msg.Seat ? "Preparing to join the race…" :
                waiting.Single(p=>p.Seat==msg.Seat).Name+" is joining the race…");
            if (IsHost)
            {
                _=ExpireEntry(started);
                var notice=msg with { Text="",Addresses=null };
                await Task.WhenAll(links.ToArray().Select(pair=>
                    Write(pair.Value,plan.Drivers.Any(p=>p.Seat==pair.Key) ? msg : notice)));
            }
            if (!watching && entry==started) _=RunEntry(started,msg);
            return;
        }
        if (entry is not { } a || a.Id!=signal.Attempt || a.Seat!=msg.Seat ||
            !a.Grid.Drivers.Any(p=>p.Seat==sender) || vacancies.ContainsKey(sender)) return;
        // An untouched vacant row retains its verified receipt but has no
        // live game. Only actual drivers and this applicant can vote.
        int count=a.Grid.Drivers.Length-Math.Max(0,vacancies.Count-1);
        if (a.Withdrawn!=null)
        {
            if (IsHost && sender!=a.Seat && !closed.Contains(sender))
            {
                if (signal.Step=="retire-failed") CancelEntry();
                else if (signal.Step is "retired" or "reclaimed" && a.Withdrawn.Add(sender))
                {
                    if (signal.Step=="reclaimed") a.Reclaimed.Add(sender);
                    await TryContinueRace();
                }
            }
            else if (!IsHost && signal.Step=="continue") EndWithdrawal(a);
            return;
        }
        switch (signal.Step)
        {
            case "failed" when IsHost:
                WithdrawEntry();
                return;
            case "withdraw" when !IsHost:
                if (WaitingForNextRace || !WorkerActive) { CancelEntry();return; }
                a.Withdrawn=[];
                a.Stop.Cancel();
                _=RetireCar(a);
                return;
            case "abort" when !IsHost:
                CancelEntry();
                return;
            case "ready" or "stage-ready" or "withdraw-ready" when IsHost:
                if ((signal.Step!="ready")!=(EntryProvider is IDirectRegistration) ||
                    (signal.Step=="withdraw-ready")!=(EntryProvider is IDirectWithdrawal)) { CancelEntry();return; }
                if (a.Ready.Add(sender) && a.Ready.Count==count)
                {
                    var sent=Broadcast(a.Message("release"));
                    a.Released.TrySetResult();
                    await sent;
                }
                return;
            case "release" when !IsHost:
                a.Released.TrySetResult();
                return;
            case "staged" when IsHost && EntryProvider is IDirectRegistration && a.Released.Task.IsCompleted:
                if (a.Staged.Add(sender) && a.Staged.Count==count)
                {
                    // Set this before any write. A lost connection while sending
                    // the decision can leave a subset of games with a new record.
                    a.Publish.TrySetResult();
                    await Broadcast(a.Message("register"));
                }
                return;
            case "register" when !IsHost && EntryProvider is IDirectRegistration && a.Released.Task.IsCompleted:
                a.Publish.TrySetResult();
                return;
            case "origin" when sender==0 && a.Released.Task.IsCompleted &&
                (EntryProvider is not IDirectRegistration || a.Publish.Task.IsCompleted):
                if (signal.Microseconds is >0 and <86400000000 &&
                    Math.Abs(signal.Microseconds-progress[0].OriginUs)<=500000 &&
                    a.Origin.TrySetResult(signal.Microseconds) && IsHost) await Broadcast(msg);
                return;
            case "line" when a.Origin.Task.IsCompleted && (!IsHost || sender==a.Seat):
                if (signal.Microseconds<86400000000 && progress.Values.All(l=>signal.Microseconds>l.ElapsedUs) &&
                    a.Crossing.TrySetResult(signal.Microseconds) && IsHost) await Broadcast(msg);
                return;
            case "confirmed" when IsHost && a.Crossing.Task.IsCompleted && signal.Receipts is [string receipt]:
                if (a.Reports.TryAdd(sender,receipt) && a.Reports.Count==count)
                {
                    var reports=a.Grid.Drivers.Select(p=>vacancies.ContainsKey(p.Seat)
                        ? driving[p.Seat] : a.Reports[p.Seat]).ToArray();
                    if (!ValidEntry(a,reports)) { CancelEntry();return; }
                    var sent=Broadcast(a.Message("commit",receipts:reports));
                    CommitEntry(a,reports);
                    await sent;
                }
                return;
            case "commit" when !IsHost:
                if (!ValidEntry(a,signal.Receipts)) { CancelEntry();return; }
                CommitEntry(a,signal.Receipts!);
                return;
        }
    }

    async Task ExpireEntry(EntryAttempt current)
    {
        try { await Task.Delay(EntryTimeout,current.Stop.Token); }
        catch (OperationCanceledException) { return; }
        if (entry==current) WithdrawEntry();
    }

    bool ValidEntry(EntryAttempt a,string[]? reports)
    {
        var drivers=a.Grid.Drivers;
        if (!Eligible(a.Seat) || reports==null || reports.Length!=drivers.Length || reports.Any(r=>r==null) ||
            !DirectGridReceipt.Matches(reports,drivers.Length)) return false;
        for (int i=0;i<drivers.Length;i++)
        {
            int seat=drivers[i].Seat;
            if (seat==LocalSeat && reports[i]!=a.LocalReceipt) return false;
            if (seat!=a.Seat && reports[i][0]!=driving[seat][0]) return false;
            if (NextVacancy is int old && reports[i]!=driving[seat==a.Seat?old:seat]) return false;
        }
        return true;
    }

    void CommitEntry(EntryAttempt current,string[] reports)
    {
        entry=null;
        // The attached game keeps running until it returns or the round ends.
        // Only the host has an outstanding admission timer.
        if (IsHost)
        {
            awaitingFirstLap=(current.Seat,current.Crossing.Task.Result);
            current.Stop.Cancel();
        }
        current.Stop.Dispose();
        current.Client?.EntryGate?.Dispose();
        if (NextVacancy is int old)
        {
            if (!WaitingForNextRace)
            {
                race!.Progress.ReplaceRemote(driving[old][0]-'0',vacancies[old]);
                Chat?.Invoke("Disconnected (DNF) — "+Grid.Drivers.Single(p=>p.Seat==old).Name);
            }
            if (!WaitingForNextRace || LocalSeat==current.Seat) live?.ReplacementCommitted();
            closed.Remove(old);
            lost.Remove(old);
            driving.Remove(old);
            finishOrders.Remove(old);
            vacancies.Remove(old);
        }
        else if (live==null && !Multiple && EntryProvider is IDirectReplacement && current.Grid.Drivers.Length==Grid.Capacity &&
            reports[^1][0]-'0'==reports.Length && LocalSeat!=current.Seat && !WaitingForNextRace)
            appended=new(current.Id,current.Seat,new(driving));
        Grid=current.Grid;
        waiting=waiting.Where(p=>p.Seat!=current.Seat).ToArray();
        for (int i=0;i<reports.Length;i++) driving[Grid.Drivers[i].Seat]=reports[i];
        Chat?.Invoke(Grid.Drivers.Single(p=>p.Seat==current.Seat).Name+" joined the race.");
        if (WaitingForNextRace)
        {
            Changed?.Invoke();
            return;
        }
        var worker=LocalSeat==current.Seat ? BindWorker(current.Client) : race!;
        if (live?.ExpandedGrid is { } expanded) worker.InitialGrid=expanded;
        worker.GridReceipt=driving[LocalSeat];
        if (LocalSeat==current.Seat)
        {
            if (current.Client==null) worker.InitializeProgress(Grid);
            else endpoints=worker.GuestAddresses;
            foreach (var pair in current.VacantReports)
            {
                vacancies[pair.Key]=pair.Value;
                worker.Progress.RecordDeparture(driving[pair.Key][0]);
            }
            onTrack=true;
            _=ObserveRace(worker,round!.Token,current.Game ?? EntryProvider!.Exit);
            // The first crossing can precede the final receipt. Supervise
            // only reports changes, so forward the sample already consumed.
            if (worker.Progress.LatestLap is { } lap) _=ShareLap(lap);
        }
        else worker.Progress.ExtendGrid(reports.Length);
        Advertise();
        SetStatus("Race in progress. All games confirmed the new driver.");
    }
}
