using System.IO.MemoryMappedFiles;

namespace DiRT2VR.Multiplayer;

// A fresh, local channel for each DirectRace. No path, handle, process ID or
// mapping name comes from the network. One native registration at a time.
// Keep word offsets in sync with live-entry/channel.inc.
internal sealed class DirectLiveEntry(bool entrant) : IDirectVacancies, IDisposable
{
    const int Retire=0, Retired=1, Target=2, Staged=3, Publish=4, Bound=5, Withdraw=6, Restored=7,
        First=8, Split=16, Epoch=24, Vehicle=25, Parked=26, Mode=27,
        Vacant=28, Paint=29, Pick=30;
    MemoryMappedFile? map;
    MemoryMappedViewAccessor? view;
    DirectRace? race;
    internal DirectGridReceipt? ExpandedGrid { get; private set; }
    int count,ordinal,car,selected,other;
    readonly Dictionary<int,int> released=[];
    bool followup;
    long origin;
    bool attempted;
    internal bool Available => !attempted && view!=null && (released.Count!=0 || ordinal==0 && Read(Parked)==1);
    public bool LaunchClient => true;
    public Task<int?> Exit => throw new InvalidOperationException("The launcher owns this game.");
    public int RetiredReport { get; private set; }=-1;
    public bool SlotReleased { get; private set; }

    internal static bool Supports(Grid grid) => grid.Layout==null && !grid.HasCustomCars &&
        grid.RequiredLaps==2 && RallycrossCatalog.Tracks.Any(t=>t.Id==grid.Track) && grid.CanStart;

    internal void Attach(DirectRace game,Grid grid,int parkedLivery=0)
    {
        if (!OperatingSystem.IsWindows() || !Supports(grid) || race!=null)
            throw new IOException("This race cannot accept a mid-race driver.");
        race=game;
        count=grid.Drivers.Length;
        bool reserve=!entrant && count<Grid.Limit;
        car=grid.Drivers[1].Car;
        if (other!=0)
        {
            if (!entrant || parkedLivery is <=0 or >32767 || game.VacantIndices is not [int vacant])
                throw new IOException("Missing the other car's selection.");
            car=grid.Drivers[vacant].Car;
        }
        map=MemoryMappedFile.CreateNew(@"Local\DiRT2VR.Drive."+game.ExitChannel,128);
        view=map.CreateViewAccessor();
        Write(Vehicle,car);
        Write(Mode,entrant ? 3 : reserve ? 1 : 2);
        Write(Vacant,other);
        Write(Paint,parkedLivery);
        game.LiveEntry=true;
        if (entrant) PublishHistory();
    }

    int Read(int word) => view!.ReadInt32(word*4);
    void Write(int word,long value) => view!.Write(word*4,checked((int)value));
    async Task<int> WaitFor(int word,CancellationToken cancel)
    {
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            if (view==null) throw new IOException("The local game closed.");
            int value=Read(word);
            if (value<0) throw new IOException("DiRT 2 could not verify the incoming car.");
            if (value>0) return value;
            await Task.Delay(50,cancel);
        }
    }

    DirectLapProgress[] history=[];
    internal void Update(DirectLapProgress lap)
    {
        if (view==null || lap.Ordinal==ordinal || !Valid(lap)) return;
        Write(First+lap.Ordinal-1,lap.FirstUs);
        if (lap.Completed==1) Write(Split+lap.Ordinal-1,lap.Split1Ms);
    }
    internal static bool Valid(DirectLapProgress lap) => lap.Ordinal is >=1 and <=Grid.Limit &&
        lap.Advances(null,lap.Ordinal,2) && lap.OriginUs<=240000000 && lap.ElapsedUs<535000000 &&
        lap.Split1Ms<240000;

    // Only a committed owner can later retire from this position.
    internal void ReplacementCommitted()
    {
        released.Remove(ordinal);
        followup=other!=0;
        other=selected=0;
        RetiredReport=-1;
        attempted=false;
    }

    bool CanRetire(int position) =>
        !entrant && !attempted && count>=3 && position>1 && position<=count &&
        !released.ContainsKey(position) && (ordinal==0 ? released.Count==0 ||
            count==Grid.Limit && released.Count==1 : position==ordinal && released.Count==0);

    public int VacancyReport(int position) => released.GetValueOrDefault(position,-1);

    public void SelectReplacement(int position,int[] remaining)
    {
        if (attempted || position is <2 or >Grid.Limit || remaining.Length>1 ||
            SlotReleased && position!=ordinal ||
            remaining.Any(i=>i<=position || i>Grid.Limit) ||
            race!=null && !released.Keys.ToHashSet().SetEquals(remaining.Append(position)))
            throw new IOException("The available cars changed.");
        selected=position;
        other=remaining.SingleOrDefault();
        RetiredReport=VacancyReport(position);
    }

    public bool CanReplace(int position,int vehicle) => CanRetire(position) && Grid.ValidCar(vehicle);

    public async Task RetireAsync(int position,CancellationToken cancel)
    {
        if (race==null || view==null || !CanRetire(position) || Read(Withdraw)!=0)
            throw new IOException("No reusable car.");
        while (!race.Progress.Departures.Contains((char)('0'+position))) await Task.Delay(50,cancel);
        cancel.ThrowIfCancellationRequested();
        bool prior=Read(Retire)!=0;
        if (ordinal!=0 && Read(Bound)!=position || prior && Read(Retired)<=0)
            throw new IOException("The previous replacement was not confirmed.");
        // The game reads the acknowledgement before the request. Publish
        // the next position before reopening an occupied mailbox.
        Write(Retire,position);
        if (prior) Write(Retired,0);
        int row=await WaitFor(Retired,cancel)-1;
        if (race.InitialGrid?.ReportIndex(position,count)!=row ||
            Read(Target)!=0 || Read(Staged)!=0 || Read(Publish)!=0 || Read(Bound)!=0)
            throw new IOException("The retired driver does not match the starting grid.");
        RetiredReport=row;
        released.Add(position,row);
    }

    public async Task PrepareAsync(Grid proposed,DirectLapProgress[] laps,CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        int n=proposed.Drivers.Length;
        bool joining=entrant && race==null;
        if (attempted || !Supports(proposed) || (!joining && !Available) ||
            other!=0 && n!=Grid.Limit || laps.Length!=n-1-(other==0?0:1) ||
            laps.Any(l=>!Valid(l) || l.Ordinal>n || l.Ordinal==other) ||
            laps.Select(l=>l.Ordinal).Distinct().Count()!=laps.Length || laps[0].Ordinal!=1)
            throw new IOException("The running grid or lap history changed.");
        ordinal=Enumerable.Range(1,n).Single(i=>i!=other && laps.All(l=>l.Ordinal!=i));
        if (selected!=0 && ordinal!=selected || !joining && (RetiredReport>=0 ? n!=count :
            n!=count+1 || ordinal!=n || proposed.Drivers[^1].Car!=car))
            throw new IOException("The available car does not match this request.");
        attempted=true;
        history=laps;
        origin=laps[0].OriginUs;
        count=n;
        if (joining) return;
        if (other!=0 || followup)
        {
            if (SlotReleased)
            {
                // All survivors confirmed withdrawal. Disable the previous
                // target before unblocking the game. Pick revalidates the
                // free records and clears the previous registration votes.
                Write(Target,0);
                Write(Restored,0);
                Write(Withdraw,0);
                SlotReleased=false;
            }
            Write(Pick,ordinal);
            while (Read(Pick)>0) await Task.Delay(25,cancel);
            if (Read(Pick)!=0 || Read(Target)!=0 || Read(Staged)!=0 || Read(Publish)!=0 || Read(Bound)!=0)
                throw new IOException("The game did not confirm the requested vacant car.");
        }
        PublishHistory();
    }

    void PublishHistory()
    {
        foreach (var lap in history) Update(lap);
        // Do not copy the disconnected owner's time to their successor.
        Write(First+ordinal-1,0);
        Write(Split+ordinal-1,0);
        if (other!=0)
        {
            Write(First+other-1,0);
            Write(Split+other-1,0);
        }
        Write(Epoch,origin);
        Write(Target,ordinal);
    }

    public Task ReleaseAsync(CancellationToken cancel) => Task.CompletedTask;
    public async Task StageAsync(CancellationToken cancel)
    {
        if (await WaitFor(Staged,cancel)!=ordinal) throw new IOException("Incorrect native driver.");
    }
    public void Register() => Write(Publish,ordinal);
    public Task<long> ReadOriginAsync(CancellationToken cancel) => Task.FromResult(origin);
    public void ApplyOrigin(long value)
    {
        if (value!=origin) throw new IOException("Race start time changed.");
    }
    public async Task<long> ReadCrossingAsync(CancellationToken cancel)
    {
        if (await WaitFor(Bound,cancel)!=ordinal) throw new IOException("Race clock alignment failed.");
        while (race!.Progress.LatestLap==null) await Task.Delay(50,cancel);
        var lap=race.Progress.LatestLap;
        if (!Valid(lap) || lap.Ordinal!=ordinal || lap.Completed!=0)
            throw new IOException("Missing the new driver’s first crossing.");
        return lap.FirstUs;
    }
    public void ApplyCrossing(long us)
    {
        if (us is <=0 or >=535000000) throw new IOException("Invalid crossing time.");
        Write(First+ordinal-1,us);
    }
    public async Task<string> ConfirmGridAsync(CancellationToken cancel)
    {
        if (await WaitFor(Bound,cancel)!=ordinal || race?.InitialGrid is not { } proof)
            throw new IOException("The new car was not confirmed.");
        // Keep the original result rows intact until the host commits.
        if (entrant && other!=0)
        {
            int row=proof.ReportIndex(other,count);
            if (row!=count-1 || Read(Parked)!=1) throw new IOException("Missing the remaining vacant car.");
            released.Add(other,row);
        }
        if (!entrant && RetiredReport<0) ExpandedGrid=proof.WithSpare(car,count);
        string receipt=(ExpandedGrid ?? proof).Finish(count);
        if (receipt.Length==0) throw new IOException("The cars do not match.");
        return receipt;
    }
    public void Abort()
    {
        if (view!=null) Write(Withdraw,1);
    }
    public async Task WithdrawAsync(CancellationToken cancel)
    {
        Abort();
        int restored=await WaitFor(Restored,cancel);
        await race!.WaitForRosterAsync(RetiredReport>=0 ? count : count-1,cancel);
        // A game that never bound the applicant acknowledges with 1.
        // A game that did bind must return this car's original result row.
        // Neither kind can authorize a retry on behalf of another game.
        if (other==0 || !attempted || selected!=ordinal || RetiredReport<0 ||
            Read(Target)!=ordinal || Read(Staged)!=ordinal || Read(First+ordinal-1)!=0 ||
            Read(Retire)!=ordinal || Read(Retired)!=RetiredReport+1 ||
            race.InitialGrid?.ReportIndex(ordinal,count)!=RetiredReport) return;
        int bound=Read(Bound);
        if (bound==0 ? restored!=1 : bound!=ordinal || restored!=RetiredReport+1) return;
        SlotReleased=true;
        attempted=false;
    }

    public void Dispose()
    {
        view?.Dispose(); view=null;
        map?.Dispose(); map=null;
    }
}
