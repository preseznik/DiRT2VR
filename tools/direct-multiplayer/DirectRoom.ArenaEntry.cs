namespace DiRT2VR.Multiplayer;

// Coming into the running arena while the others drive on. Newcomers load the arena side by side, each for the grid that has
// them as its last driver, and wait in front of the session. Then they go in one after the other: every game sets a parked car
// aside, finds the new driver on its own, and only when all have, all of them hand the car over.
//
// Where that is not possible, the arena opens anew for everybody, as it does for a car of a custom pack, after a driver has
// left, or when a game would not take the new driver. Nobody inside notices a newcomer whose own game does not start.
//
// Steps, under the arena's attempt and the entry's number. From the host to the newcomer: open, prepare, ticket, release; to the
// drivers inside: reserve, withdraw; to both: register, joined. From the newcomer: accepted, declined, prepared, waiting. From the
// drivers inside: reserved, withdrawn. From both: staged, bound, refused.
public sealed partial class DirectRoom
{
    // One driver on the way in. The host has one for each, the other PCs only the one they take part in.
    sealed class ArenaEntry(int number,Grid grid,CancellationToken cancel)
    {
        public readonly int Number=number;
        public readonly Grid Grid=grid;     // with the newcomer as the last driver
        public readonly CancellationTokenSource Stop=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        public readonly TaskCompletionSource Released=new(TaskCreationOptions.RunContinuationsAsynchronously),
            Registered=new(TaskCreationOptions.RunContinuationsAsynchronously), OnTrack=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly HashSet<int> Reserved=[], Staged=[], Withdrawn=[];
        public readonly Dictionary<int,string> Bound=new();
        public bool Accepted, Waiting, Joining, Withdrawing, Closing, Closed;
        public DirectGridReceipt? Expanded;
        // Nobody has left such an arena, so the last driver is also the last number in the game.
        public int Place => Grid.Drivers.Length;
        public int Seat => Grid.Drivers[^1].Seat;
        public string Name => Grid.Drivers[^1].Name;
        public bool Has(int seat) => Grid.Drivers.Any(d=>d.Seat==seat);
    }
    int arenaEntries;
    int[] enteringArena=[];

    Task TellEntry(ArenaEntry e,LobbyMessage message) =>
        Task.WhenAll(links.Where(l=>e.Has(l.Key)).ToArray().Select(l=>Write(l.Value,message)));
    Task TellNewcomer(ArenaEntry e,LobbyMessage message) => links.TryGetValue(e.Seat,out var link) ? Write(link,message) : Task.CompletedTask;
    static LobbyMessage EntryStep(Arena a,ArenaEntry e,string step,string text="",Grid? grid=null,string[]? receipts=null,string[]? addresses=null,long start=0) =>
        new("warmup",text,Grid:grid,Addresses:addresses,Warmup:new(step,a.Attempt,Start:start,Entry:e.Number,Receipts:receipts));

    // ---- The host ----

    // True as long as somebody is on the way in, or could be sent for now. Otherwise only opening the arena again helps.
    bool LetIn(Arena a,int[] late)
    {
        var before=a.Entries.LastOrDefault()?.Grid ?? a.Grid;
        int seat=late.FirstOrDefault(s=>!a.Refused.Contains(s) && !a.Entries.Any(e=>e.Seat==s),-1);
        bool ready=a.Cars is { Ready:true } && ArenaCars.ValidOrigin(a.Race!.Progress.OriginUs);
        if (seat>=0 && a.Settled && a.Cars!=null && !ready && DateTime.UtcNow-a.Opened<ParkTime) { _=LookAgain(a); return true; }
        if (seat>=0 && a.Settled && ready && a.Ticket!=null && before.Drivers.Length<before.Capacity &&
            a.Entries.All(e=>e.Accepted && !e.Closing)) Invite(a,before,seat);
        return a.Entries.Count>0;
    }

    // The arena is open a moment before its free cars are parked and its clock is known.
    static readonly TimeSpan ParkTime=TimeSpan.FromSeconds(30);
    async Task LookAgain(Arena a)
    {
        if (a.Looking) return;
        a.Looking=true;
        try { await Task.Delay(500,stop.Token); }
        catch (OperationCanceledException) { return; }
        a.Looking=false;
        if (arena==a) ConsiderArena();
    }

    void Invite(Arena a,Grid before,int seat)
    {
        // The parked cars are the host's model.
        var driver=Grid.Drivers.Single(d=>d.Seat==seat) with { Car=ArenaCars.Model(a.Grid),CustomCar=null,Ready=true,Setup=true,LayoutMatch=true,CarsMatch=true };
        var e=new ArenaEntry(++arenaEntries,before with { Drivers=[..before.Drivers,driver] },stop.Token);
        a.Entries.Add(e);
        Announce(e.Name+" is coming into the arena.");
        _=TellNewcomer(e,EntryStep(a,e,"open",grid:e.Grid,
            addresses:Internet ? [] : e.Grid.Drivers.Skip(1).Select(d=>links[d.Seat].Peer.ToString()).ToArray()));
        _=EntryDeadline(a,e,ConfirmationTimeout,()=>!e.Accepted);
        _=PublishWarmup();
    }

    async Task EntryDeadline(Arena a,ArenaEntry e,TimeSpan time,Func<bool> late,bool unsettled=false)
    {
        try { await Task.Delay(time,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (arena!=a || a.Ending!=null || e.Closing || !a.Entries.Contains(e) || !late()) return;
        if (unsettled) a.Settled=false;
        else if (e.Accepted) a.Refused.Add(e.Seat);
        StopEntry(a,e,again:unsettled);
    }

    // From the newcomer or a driver inside, the host included.
    void FromEntry(Arena a,ArenaEntry e,int seat,string step,string text)
    {
        if (a.Ending!=null || e.Closing && step is not ("withdrawn" or "refused")) return;
        bool newcomer=seat==e.Seat;
        switch (step)
        {
            case "accepted" when newcomer && !e.Accepted:
                e.Accepted=true;
                if (Internet && links.TryGetValue(seat,out var link)) link.InRace=true;
                _=TellNewcomer(e,EntryStep(a,e,"prepare",start:a.Start));
                _=EntryDeadline(a,e,LoadingTimeout,()=>!e.Waiting);
                ConsiderArena();
                return;
            case "prepared" when newcomer:
                if (text!=WithNewcomers(a.Race!.PreparedGrid!,a.Opening,e.Place-a.Opening))
                {
                    a.Refused.Add(seat);
                    StopEntry(a,e,again:false,"This PC prepared other files for the arena. Use the same DiRT2VR version and car packs on every PC.");
                }
                else if (!ArenaCars.ValidOrigin(a.Race.Progress.OriginUs)) { a.Settled=false; StopEntry(a,e,again:true); }
                else _=TellNewcomer(e,EntryStep(a,e,"ticket",a.Ticket!,start:a.Race.Progress.OriginUs));
                return;
            case "waiting" when newcomer: e.Waiting=true; NextTurn(a); return;
            case "reserved" when !newcomer && e.Joining:
                if (e.Reserved.Add(seat) && e.Reserved.Count==e.Place-1) _=TellNewcomer(e,EntryStep(a,e,"release"));
                return;
            case "staged" when e.Joining:
                if (!e.Staged.Add(seat) || e.Staged.Count<e.Place) return;
                e.Registered.TrySetResult();
                _=TellEntry(e,EntryStep(a,e,"register"));
                return;
            case "bound" when e.Joining && e.Registered.Task.IsCompleted:
                if (!e.Bound.TryAdd(seat,text) || e.Bound.Count<e.Place) return;
                string[] receipts=[..e.Grid.Drivers.Select(d=>e.Bound[d.Seat])];
                if (!SameGrid(a,e,receipts)) { a.Settled=false; StopEntry(a,e,again:true); return; }
                _=TellEntry(e,EntryStep(a,e,"joined",receipts:receipts));
                Joined(a,e,receipts);
                return;
            case "withdrawn" when e.Withdrawing && !newcomer:
                if (!e.Withdrawn.Add(seat) || e.Withdrawn.Count<e.Place-1) return;
                e.Withdrawing=false;
                EntryDone(a,e);
                return;
            case "refused":
                if (newcomer) a.Refused.Add(seat);
                else a.Settled=false;   // the games may no longer have the same cars free
                StopEntry(a,e,again:true);
                if (newcomer || !e.Withdrawing) return;
                e.Withdrawing=false;
                EntryDone(a,e);
                return;
        }
    }

    // What a PC has to arrive at with more drivers: the host's own result, with the host's car for each of them.
    internal static string WithNewcomers(string prepared,int drivers,int more)
    {
        var parts=prepared.Split('/').ToList();
        if (parts.Count<6+drivers || drivers<1 || more<0) return "";
        parts.InsertRange(6+drivers,Enumerable.Repeat(parts[6],more));
        return string.Join('/',parts);
    }

    // Everybody has their old place, and the new driver the last one.
    static bool SameGrid(Arena a,ArenaEntry e,string[]? receipts) => receipts?.Length==e.Place && receipts.All(r=>r!=null) &&
        DirectGridReceipt.Matches(receipts,e.Place) && receipts[^1][0]-'0'==e.Place &&
        a.Grid.Drivers.Take(e.Place-1).Select((d,i)=>!a.Driving.TryGetValue(d.Seat,out var old) || old[0]==receipts[i][0]).All(x=>x);

    void NextTurn(Arena a)
    {
        if (a.Ending!=null || !a.Settled || a.Entries.FirstOrDefault() is not { Waiting:true,Joining:false,Closing:false } e) return;
        e.Joining=true;
        _=Task.WhenAll(links.Where(l=>e.Has(l.Key) && l.Key!=e.Seat).ToArray().Select(l=>Write(l.Value,EntryStep(a,e,"reserve",grid:e.Grid))));
        _=TakeIn(a,e);
        _=EntryDeadline(a,e,EntryTimeout,()=>true,unsettled:true);
    }

    // They do not come in this time. "again": they still want to, and the arena finds another way.
    void StopEntry(Arena a,ArenaEntry e,bool again,string reason="You could not join the arena.")
    {
        if (a.Ending!=null || e.Closing) return;
        if (!again) warming.Remove(e.Seat);
        if (e.Registered.Task.IsCompleted)
        {
            // Some games may have handed the car over, others not. They no longer agree.
            a.Settled=false;
            EndArena(e.Name+" could not join. The arena opens again in a moment.",follows:true);
            return;
        }
        Announce(e.Name+" did not get into the arena.");
        // Whoever prepared for a grid with this driver in it starts over.
        foreach (var later in a.Entries.SkipWhile(x=>x!=e).ToArray())
        {
            if (later.Closing) continue;
            later.Closing=true;
            later.Stop.Cancel();
            if (later.Closed) continue;
            bool own=later==e;
            _=TellNewcomer(later,EntryStep(a,later,own && !again ? "end" : "next",own ? reason : "The arena changed. You go in again in a moment."));
            _=DropUnclosed(a,later);
        }
        if (e.Joining)
        {
            e.Withdrawing=true;
            _=Task.WhenAll(links.Where(l=>e.Has(l.Key) && l.Key!=e.Seat).ToArray().Select(l=>Write(l.Value,EntryStep(a,e,"withdraw"))));
            _=GiveBack(a,e);
            _=ExpireWithdrawal(a,e);
        }
        foreach (var later in a.Entries.SkipWhile(x=>x!=e).ToArray()) EntryDone(a,later);
        _=PublishWarmup();
    }

    async Task ExpireWithdrawal(Arena a,ArenaEntry e)
    {
        try { await Task.Delay(EntryTimeout,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (arena!=a || !e.Withdrawing) return;
        a.Settled=e.Withdrawing=false;
        EntryDone(a,e);
    }

    // As after the arena: a PC whose game does not close is not taken along.
    async Task DropUnclosed(Arena a,ArenaEntry e)
    {
        try { await Task.Delay(CleanupTimeout,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (arena==a && !e.Closed && a.Entries.Contains(e) && links.TryGetValue(e.Seat,out var link)) link.Dispose();
    }

    // The newcomer's game is closed, or never was open. "failed": by itself.
    void EntryClosed(Arena a,int seat,bool failed)
    {
        if (a.Entries.FirstOrDefault(e=>e.Seat==seat) is not { Closed:false } e) return;
        e.Closed=true;
        if (failed) a.Refused.Add(seat);
        StopEntry(a,e,again:false);
        EntryDone(a,e);
    }

    void EntryDone(Arena a,ArenaEntry e)
    {
        if (!e.Closed || e.Withdrawing && a.Ending==null || !a.Entries.Remove(e)) return;
        if (a.Turn==e) a.Turn=null;
        e.Stop.Dispose();
        if (Internet && links.TryGetValue(e.Seat,out var link)) link.InRace=false;
        ArenaGone(a);
        if (arena==a && a.Ending==null) { NextTurn(a); ConsiderArena(); }
        _=PublishWarmup();
    }

    // ---- Every PC the newcomer meets, and their own ----

    Task ReportEntry(Arena a,ArenaEntry e,string step,string text="")
    {
        if (!IsHost) return Tell(new(step,a.Attempt,Entry:e.Number),text);
        FromEntry(a,e,0,step,text);
        return Task.CompletedTask;
    }

    async Task Arrive(Arena a,ArenaEntry e,Task<int?> game)
    {
        var gate=a.Race!.EntryGate!;
        try
        {
            await gate.WaitAsync(game,e.Stop.Token);
            SetArenaStatus("Warm-up: waiting for your place in the arena…");
            await ReportEntry(a,e,"waiting");
            await e.Released.Task.WaitAsync(e.Stop.Token);
            gate.Release();
        }
        // RunArena tells why the game closed.
        catch (Exception) when (game.IsCompleted || a.Ending!=null || e.Stop.IsCancellationRequested) { return; }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException) { await ReportEntry(a,e,"refused"); return; }
        await TakeIn(a,e);
    }

    async Task TakeIn(Arena a,ArenaEntry e)
    {
        a.Turn=e;
        try
        {
            var cancel=e.Stop.Token;
            var game=a.Race!;
            var cars=a.Cars ?? throw new IOException("This game has no free cars.");
            if (a.Own!=e)
            {
                await game.WaitForRosterAsync(e.Place-1,cancel);
                await cars.ReserveAsync(e.Place,cancel);
                await ReportEntry(a,e,"reserved");
            }
            await cars.StageAsync(e.Place,cancel);
            await ReportEntry(a,e,"staged");
            await e.Registered.Task.WaitAsync(cancel);
            cars.Register(e.Place);
            await cars.BoundAsync(e.Place,cancel);
            if (a.Own==e) await e.OnTrack.Task.WaitAsync(cancel);
            else e.Expanded=(game.InitialGrid ?? throw new IOException("This game's cars are not known.")).WithSpare(ArenaCars.Model(a.Grid),e.Place);
            string receipt=e.Expanded?.Finish(e.Place) ?? game.GridReceipt;
            if (receipt.Length==0) throw new IOException("The cars do not match.");
            await ReportEntry(a,e,"bound",receipt);
        }
        catch (Exception) when (a.Turn!=e || a.Ending!=null || e.Stop.IsCancellationRequested) { }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or TimeoutException) { await ReportEntry(a,e,"refused"); }
    }

    // The newcomer is not coming after all: the car is free again.
    async Task GiveBack(Arena a,ArenaEntry e)
    {
        if (a.Turn==e) a.Turn=null;
        e.Stop.Cancel();
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        limit.CancelAfter(EntryTimeout);
        try
        {
            if (a.Cars is { } cars) await cars.WithdrawAsync(limit.Token);
            await ReportEntry(a,e,"withdrawn");
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
        { if (a.Ending==null && !stop.IsCancellationRequested) await ReportEntry(a,e,"refused"); }
        if (!IsHost) e.Stop.Dispose();
    }

    // All games have the same cars and drivers now.
    void Joined(Arena a,ArenaEntry e,string[] receipts)
    {
        bool own=a.Own==e;
        a.Turn=a.Own=null;
        a.Entries.Remove(e);
        a.Grid=e.Grid;
        a.Driving.Clear();
        for (int i=0;i<receipts.Length;i++) a.Driving[e.Grid.Drivers[i].Seat]=receipts[i];
        var game=a.Race!;
        if (e.Expanded!=null) game.InitialGrid=e.Expanded;
        game.GridReceipt=a.Driving[LocalSeat];
        game.Progress.ExtendGrid(e.Place);
        e.Stop.Dispose();
        if (own)
        {
            SetArenaStatus(InArenaStatus);
            ShowInArena("You’re in the arena, in the same car as the host. "+RamHint+ChatHint);
        }
        if (!IsHost) return;
        Announce(e.Name+" is in the arena.");
        JoinArenaGame(a,e.Seat,e.Name);
        if (e.Place==2) ShowInArena(StartHint);
        NextTurn(a);
        ConsiderArena();
        _=PublishWarmup();
    }

    // ---- From the host ----

    void FromArenaHost(Arena a,WarmupSignal signal,LobbyMessage msg)
    {
        if (a.Ending!=null) return;
        if (signal.Step=="reserve")
        {
            if (a.Own!=null || !ValidGrid(msg.Grid) || msg.Grid!.Drivers.Length!=a.Grid.Drivers.Length+1 ||
                !msg.Grid.Drivers.Take(a.Grid.Drivers.Length).SequenceEqual(a.Grid.Drivers) || msg.Grid.Layout!=a.Grid.Layout)
            { _=Tell(new("refused",signal.Attempt,Entry:signal.Entry)); return; }
            a.Turn?.Stop.Cancel();
            _=TakeIn(a,new ArenaEntry(signal.Entry,msg.Grid,stop.Token));
            return;
        }
        if ((a.Turn ?? a.Own) is not { } e || e.Number!=signal.Entry) return;
        switch (signal.Step)
        {
            case "release" when a.Own==e: e.Released.TrySetResult(); return;
            case "register": e.Registered.TrySetResult(); return;
            case "withdraw" when a.Own!=e: _=GiveBack(a,e); return;
            case "joined":
                if (SameGrid(a,e,signal.Receipts) && e.Grid.Drivers.Select((d,i)=>d.Seat!=LocalSeat || signal.Receipts![i]==(e.Expanded?.Finish(e.Place) ?? a.Race!.GridReceipt)).All(x=>x))
                    Joined(a,e,signal.Receipts!);
                return;
        }
    }
}
