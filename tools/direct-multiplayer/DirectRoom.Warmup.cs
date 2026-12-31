using DiRT2VR.CustomTracks;

namespace DiRT2VR.Multiplayer;

// What the PCs of a lobby tell each other about the warm-up. Steps from the host: state, notice, open, prepare, ticket, driving,
// departed, end, next (an end with another game to follow). From a guest: join, leave, accepted, declined, prepared, driving,
// closed. Both: clock. DirectRoom.ArenaEntry.cs has those for a driver coming into the running arena, DirectRoom.ArenaGame.cs
// those of the game in there.
public sealed record WarmupSignal(string Step, int Attempt = 0, int[]? Seats = null, int[]? Inside = null, long Clock = 0, long Start = 0,
    int Entry = 0, int[]? Entering = null, string[]? Receipts = null, ArenaHit? Hit = null, ArenaRow[]? Table = null, ArenaEvent? Event = null);

// The warm-up arena: a shared drive beside the lobby, for whoever wants one until the race starts. It has its own small grid, its own
// private game on each PC and its own messages, and the lobby stays open around it: track, cars and laps can change, drivers can
// join. Starting the race closes it first, on all PCs, and then takes everyone along, from the arena and from the launcher alike.
// The game's own host is the lobby's, so nobody is in there without them. They can be in there alone, also in an empty lobby.
//
// Whoever comes later joins the others while they drive (DirectRoom.ArenaEntry.cs). Where that is not possible, they are let in
// by opening the arena anew for all, not more often than every ReopenAfter. A host alone in there only gets the notice.
public sealed partial class DirectRoom
{
    // The lap never ends there, so the number means nothing. The game sends no more than 10 to the other PCs, and a session
    // whose copies differ does not start.
    const int ArenaLaps=3;
    internal TimeSpan GatherTime { get; init; } = TimeSpan.FromSeconds(4);
    internal TimeSpan ReopenNotice { get; init; } = TimeSpan.FromSeconds(15);
    internal TimeSpan ReopenAfter { get; init; } = TimeSpan.FromSeconds(90);
    internal TimeSpan SettleTime { get; init; } = TimeSpan.FromSeconds(15);
    internal string? ArenaRoot { get; init; }
    internal ArenaFile ArenaSource { get; init; } = ArenaFile.Current;
    // Gets the arena's file for a PC without it and answers with the checked download.
    public Func<ArenaFile,IProgress<int>,CancellationToken,Task<string>>? DownloadArena { get; init; }

    sealed class Arena(int attempt,Grid grid,string[] endpoints)
    {
        public readonly int Attempt=attempt;
        public Grid Grid=grid;
        public readonly int Opening=grid.Drivers.Length;   // so many opened it
        public readonly string[] Endpoints=endpoints;
        public readonly CancellationTokenSource Cancel=new();
        public readonly HashSet<int> Accepted=[], Closed=[];
        public readonly Dictionary<int,string> Prepared=new(), Driving=new();
        public DirectRace? Race;
        public bool Checking, Worker, OnTrack, Reported, Follows;
        public string? Ending;
        public DateTime Opened;
        // For those who come while it is open: the free cars of this PC's game, and on the host who is on the way in.
        public ArenaCars? Cars;
        public ArenaEntry? Own, Turn;      // this PC's own way in; the driver being let in just now
        public readonly List<ArenaEntry> Entries=[];
        public readonly HashSet<int> Refused=[];
        public bool Settled=true;          // nobody has left, and every game has the same cars free
        public bool Looking;
        public long Start;
        public string? Ticket;
        public bool Has(int seat) => Grid.Drivers.Any(d=>d.Seat==seat) || Entries.Any(e=>e.Seat==seat);
        public bool Open => Driving.Count==Grid.Drivers.Length;
        // Drivers whose game is, or will be, in there.
        public IEnumerable<int> Inside => Grid.Drivers.Select(d=>d.Seat).Where(s=>!Closed.Contains(s));
    }
    Arena? arena;
    int arenaAttempt;
    DirectLayout? arenaLayout;
    bool arenaSearched;
    CancellationTokenSource? arenaDownload;
    int arenaPercent;
    string? arenaProblem, arenaStatus, arenaClosing;
    readonly HashSet<int> warming=[];    // seats that want to be in the arena
    int[] insideArena=[];
    CancellationTokenSource? arenaTimer;
    TaskCompletionSource? arenaClosed;
    bool raceWanted, raceLogs;
    // This PC's clock against the host's, from the quickest answer: the wrecking balls hang in the same place for everyone.
    long clockAhead;
    TimeSpan clockTrip=TimeSpan.MaxValue;

    // From the moment a lobby is open: a host still alone in it can get the arena and drive there.
    public bool WarmupOffered => (IsHost || Connected) && !launching && !WaitingForNextRace && !disposed;
    // A guest who has just left waits for their own game to close, or the host would take its end for a second goodbye.
    public bool CanWarmUp => arenaLayout!=null && WarmupOffered && !raceWanted && LocalPlayer.Setup==true && (IsHost || arena==null);
    public bool WarmingUp => warming.Contains(LocalSeat);
    bool ArenaMissing => arenaSearched && arenaLayout==null && DownloadArena!=null;
    // The lobby's one button for the warm-up: get the arena, go there, leave it.
    public (string Text,bool Enabled) WarmupButton =>
        WarmingUp ? ("Leave the warm-up",true) :
        arenaDownload!=null ? ("Cancel download",true) :
        ArenaMissing ? ($"Download arena ({ArenaSource.Megabytes})",WarmupOffered && !raceWanted) :
        ("Warm up",CanWarmUp);
    public Task UseWarmupButton()
    {
        if (!WarmupButton.Enabled) return Task.CompletedTask;
        if (arenaDownload is { } running) { running.Cancel(); return Task.CompletedTask; }
        if (WarmingUp || !ArenaMissing) return WarmUpAsync(!WarmingUp);
        _=GetArenaAsync();
        return Task.CompletedTask;
    }
    // A game of this lobby is running or being prepared on this PC: the race's, or the arena's.
    public bool GameActive => WorkerActive || arena is { Worker:true };
    // Changes with every launch that this PC is asked to confirm, and is null when none is.
    public int? LaunchCheck => launching ? Grid.Revision : arena is { Checking:true } a ? a.Own is { } own ? int.MinValue+own.Number : -a.Attempt : null;
    // Whoever is in the arena, or on the way there, has shown up for the race.
    public bool GuestsReady => Grid.CanStart && Grid.Drivers.Skip(1).All(d=>d.Ready || warming.Contains(d.Seat));

    public string? WarmupRole(int seat) => launching ? null : insideArena.Contains(seat) ? "Warming up" :
        enteringArena.Contains(seat) ? "Joining the arena" : warming.Contains(seat) ? "Going to the arena" : null;
    public string WarmupStatus
    {
        get
        {
            if (arenaDownload!=null) return $"Downloading the arena: {arenaPercent} %";
            if (arenaProblem!=null) return arenaProblem;
            if (!WarmupOffered) return "";
            if (raceWanted) return "Closing the arena on all PCs. The race starts next."+(arena is { Worker:true } && arenaClosing!=null ? " "+arenaClosing : "");
            if (arena is { Worker:true,Ending:not null } && arenaClosing!=null) return arenaClosing;
            if (arenaStatus!=null) return arenaStatus;
            // To a host still alone, nothing else says why the button stays grey.
            if (arenaLayout!=null && !Connected && LocalPlayer.Setup==false) return SetupError ?? "";
            if (arena is { Worker:true }) return "";
            if (IsHost && WarmingUp && arena==null && !Entrants().Contains(0)) return "The arena opens once this PC’s setup is checked.";
            string others=string.Join(", ",Grid.Drivers.Where(d=>d.Seat!=LocalSeat && warming.Contains(d.Seat)).Select(d=>d.Name));
            if (!WarmingUp) return others.Length==0 ? "" : "In the warm-up: "+others+".";
            if (IsHost) return "The arena is about to open…";
            return !warming.Contains(0) ? "Waiting for the host to join the warm-up." :
                insideArena.Length==0 ? "The arena is about to open…" :
                enteringArena.Contains(LocalSeat) ? "You are on the way into the arena…" :
                Grid.Drivers.FirstOrDefault(d=>enteringArena.Contains(d.Seat)) is { } next ? next.Name+" is joining the arena. You are next." :
                "Waiting for the arena. It lets you in, or opens again for everyone, within about "+(int)Math.Ceiling(ReopenAfter.TotalMinutes)+" minutes.";
        }
    }

    string ArenaFolder => ArenaRoot ?? ArenaSource.Folder(userRoot);

    // The arena is known by its layout id only: no track list shows it.
    async Task FindArena()
    {
        string root=ArenaFolder;
        try
        {
            arenaLayout=await Task.Run(()=>
            {
                if (!Directory.Exists(root)) return null;
                var pack=TrackPacks.DiscoverArena(root,LauncherVersion ?? "999.0.0");
                return DirectLayout.Read(root,pack.Layouts[0].Id,stop.Token,gameRoot);
            },stop.Token);
        }
        catch (OperationCanceledException) { return; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
        { arenaProblem??="The warm-up arena on this PC is damaged. Download it again. "+ex.Message; }
        arenaSearched=true;
        if (arenaLayout!=null) arenaProblem=null;
        Changed?.Invoke();
    }

    async Task GetArenaAsync()
    {
        using var cancel=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        arenaDownload=cancel;
        arenaPercent=0;
        arenaProblem=null;
        Changed?.Invoke();
        try
        {
            string zip=await DownloadArena!(ArenaSource,new Progress<int>(percent=>
            {
                if (arenaDownload!=cancel) return;
                arenaPercent=percent;
                Changed?.Invoke();
            }),cancel.Token);
            await Task.Run(()=>ArenaSource.Unpack(zip,userRoot));
        }
        catch (OperationCanceledException) { if (!cancel.IsCancellationRequested) arenaProblem="The arena download took too long. Try again."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or HttpRequestException)
        { arenaProblem="The arena could not be downloaded. "+ex.Message; }
        finally { arenaDownload=null; }
        if (!disposed) await FindArena();
    }

    // A race needs the connection more.
    void StopArenaDownload()
    {
        if (arenaDownload is not { } running) return;
        arenaProblem="The arena download stopped for the race.";
        running.Cancel();
    }

    public Task WarmUpAsync(bool join)
    {
        if (join && !CanWarmUp) throw new IOException(arenaProblem ?? "The warm-up is not available now.");
        if (IsHost) return SetWarming(0,join);
        if (!Connected) return Task.CompletedTask;
        arenaStatus=null;
        if (join) _=MeasureClock();
        else if (arena is { Ending:null } a) StopArena(a,"You left the arena.");
        return Tell(new(join ? "join" : "leave"));
    }

    Task Tell(WarmupSignal signal,string text="",int? exitCode=null) => Send(new("warmup",text,ExitCode:exitCode,Warmup:signal));
    Task TellArena(Arena a,LobbyMessage message) =>
        Task.WhenAll(links.Where(l=>a.Has(l.Key)).ToArray().Select(l=>Write(l.Value,message)));

    async Task MeasureClock()
    {
        clockTrip=TimeSpan.MaxValue;
        for (int i=0;i<6 && Connected && !stop.IsCancellationRequested;i++)
        {
            await Tell(new("clock",Clock:DateTime.UtcNow.ToFileTimeUtc()));
            await Task.Delay(250);
        }
    }

    Task PublishWarmup()
    {
        if (IsHost)
        {
            insideArena=arena is { Open:true } a ? a.Inside.ToArray() : [];
            enteringArena=arena?.Entries.Where(e=>!e.Closing).Select(e=>e.Seat).ToArray() ?? [];
        }
        Changed?.Invoke();
        return IsHost ? Broadcast(WarmupState()) : Task.CompletedTask;
    }
    LobbyMessage WarmupState() => new("warmup",Warmup:new("state",Seats:warming.ToArray(),Inside:insideArena,Entering:enteringArena));
    // Names, and the reasons that come from Windows, can be longer than a line of the game's chat or hold line breaks.
    static string OneLine(string text)
    {
        text=string.Concat(text.Select(c=>char.IsControl(c) ? ' ' : c)).Trim();
        return text.Length<=200 ? text : text[..199]+"…";
    }
    void Announce(string text)
    {
        text=OneLine(text);
        ShowNotice(text);
        _=Broadcast(new("warmup",text,Warmup:new("notice")));
    }
    void ShowNotice(string text)
    {
        Chat?.Invoke(text);
        ShowInArena(text);
    }
    void ShowInArena(string line)
    {
        if (arena is { Worker:true } a) a.Race?.ShowChat(OneLine(line));
    }

    // ---- The host ----

    Task SetWarming(int seat,bool join)
    {
        if (disposed || launching || raceWanted || !Grid.Drivers.Any(d=>d.Seat==seat)) return Task.CompletedTask;
        if (!(join ? warming.Add(seat) : warming.Remove(seat))) return Task.CompletedTask;
        if (seat==0) arenaStatus=null;
        if (!join && seat==0) EndArena("The host closed the arena.");
        else if (!join && arena?.Entries.FirstOrDefault(e=>e.Seat==seat) is { } way) StopEntry(arena,way,again:false,"You left the arena.");
        ConsiderArena();
        return PublishWarmup();
    }

    int[] Entrants()
    {
        var want=Grid.Drivers.Where(d=>warming.Contains(d.Seat) && d.Setup==true).ToArray();
        // The host's own cars are enough for the host alone. Whoever comes along needs the custom cars of all, and so does the host then.
        if (want.Any(d=>d.CustomCar!=null)) want=want.Where(d=>d.Seat==0 || d.CarsMatch==true && Grid.Host.CarsMatch==true).ToArray();
        return want.Take(arenaLayout?.Positions ?? 0).Select(d=>d.Seat).ToArray();
    }

    // Called whenever something about the lobby or the arena has changed.
    void ConsiderArena()
    {
        if (!IsHost || disposed || launching || raceWanted || arenaTimer!=null || arenaLayout==null) return;
        var want=Entrants();
        if (!want.Contains(0)) return;
        if (arena==null) { _=OpenLater(GatherTime,null); return; }
        if (arena.Ending!=null || !arena.Open) return;
        var late=want.Except(arena.Inside).ToArray();
        if (late.Length==0 || LetIn(arena,late)) return;
        var wait=arena.Inside.Count()==1 ? ReopenNotice : arena.Opened+ReopenAfter-DateTime.UtcNow;
        if (wait<ReopenNotice) wait=ReopenNotice;
        var names=string.Join(", ",Grid.Drivers.Where(d=>late.Contains(d.Seat)).Select(d=>d.Name));
        Announce($"Joining the warm-up: {names}. The arena opens again for everyone in {Math.Ceiling(wait.TotalSeconds):0} seconds.");
        _=OpenLater(wait,arena);
    }

    async Task OpenLater(TimeSpan wait,Arena? replaced)
    {
        using var timer=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        arenaTimer=timer;
        try { await Task.Delay(wait,timer.Token); }
        catch (OperationCanceledException) { }
        bool due=!timer.IsCancellationRequested;
        if (arenaTimer==timer) arenaTimer=null;
        if (!due || disposed || launching || raceWanted || arena!=replaced) { if (!disposed) ConsiderArena(); return; }
        if (replaced==null) OpenArena();
        // Closed on all PCs, it opens for everyone who wants in by then.
        else if (Entrants().Except(replaced.Inside).Any()) EndArena("The arena opens again in a moment.",follows:true);
    }

    void OpenArena()
    {
        var want=Entrants();
        if (!want.Contains(0)) return;
        int attempt=++arenaAttempt;
        var drivers=Grid.Drivers.Where(d=>want.Contains(d.Seat))
            .Select(d=>d with { Ready=true,Setup=true,LayoutMatch=true,CarsMatch=true }).ToArray();
        var grid=new Grid(0,drivers,attempt,arenaLayout,ArenaLaps,attempt);
        var a=arena=new Arena(attempt,grid,Internet ? [] : drivers.Skip(1).Select(d=>links[d.Seat].Peer.ToString()).ToArray());
        _=TellArena(a,new("warmup",Grid:grid,Addresses:a.Endpoints,Warmup:new("open",attempt)));
        _=PublishWarmup();
        _=EnterHost(a);
        _=ArenaDeadline(a,ConfirmationTimeout,()=>a.Race==null,
            ()=>{ foreach (int seat in a.Inside.Where(s=>!a.Accepted.Contains(s)).ToArray()) warming.Remove(seat); EndArena("Not every PC confirmed the warm-up. It opens again without them."); });
    }

    async Task EnterHost(Arena a)
    {
        if (await CheckArena(a)) Accepted(a,0);
        else if (arena==a && a.Ending==null) { warming.Remove(0); EndArena("The host cancelled the warm-up."); }
    }

    async Task ArenaDeadline(Arena a,TimeSpan time,Func<bool> late,Action expired)
    {
        try { await Task.Delay(time,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (arena==a && a.Ending==null && late()) expired();
    }

    void Accepted(Arena a,int seat)
    {
        if (arena!=a || a.Ending!=null || !a.Accepted.Add(seat) || a.Accepted.Count<a.Grid.Drivers.Length) return;
        long start=a.Start=DateTime.UtcNow.ToFileTimeUtc();
        if (Internet) foreach (var (guest,link) in links) link.InRace=a.Has(guest);
        _=TellArena(a,new("warmup",Warmup:new("prepare",a.Attempt,Start:start)));
        _=RunArena(a,start);
        _=ArenaDeadline(a,LoadingTimeout,()=>!a.Open,()=>{ warming.Clear(); EndArena("The arena did not open in time. Check the other PCs before trying again."); });
    }

    void Prepared(Arena a,int seat,string digest)
    {
        if (a.Ending!=null || !a.Prepared.TryAdd(seat,digest)) return;
        if (a.Prepared.Values.Distinct().Count()>1)
        {
            warming.Clear();
            EndArena("The PCs prepared different cars for the warm-up. Check the car packs on every PC.");
        }
        else if (a.Prepared.Count==a.Grid.Drivers.Length) a.Race!.Launch("");
    }

    void Driving(Arena a,int seat,string receipt)
    {
        if (!a.Driving.TryAdd(seat,receipt) || !IsHost) return;
        _=TellArena(a,new("warmup",receipt,Seat:seat,Warmup:new("driving",a.Attempt)));
        if (!a.Open || a.Ending!=null) return;
        a.Opened=DateTime.UtcNow;
        Announce("The arena is open. "+(a.Grid.Drivers.Length>1 ? RamHint : "")+ChatHint);
        OpenArenaGame(a);
        if (Connected) ShowInArena(StartHint);
        ConsiderArena();
        _=PublishWarmup();
    }

    const string ChatHint="Press Esc or Start to quit to the lobby, Enter to chat.";
    const string RamHint="Ram the others for points: a hit on the side counts double. ";
    const string StartHint="Type /start to take everyone to the race.";
    const string InArenaStatus="You’re in the arena. Press Esc there to come back here, or wait for the race.";

    void EndArena(string reason,bool follows=false)
    {
        if (arena is not { Ending:null } a) return;
        a.Ending=reason;
        a.Follows=follows;
        Announce(reason);
        _=TellArena(a,new("warmup",reason,Warmup:new(follows ? "next" : "end",a.Attempt)));
        StopArena(a,reason);
        foreach (var e in a.Entries.ToArray()) EntryDone(a,e);
        _=CleanUpArena(a);
    }

    async Task CleanUpArena(Arena a)
    {
        try { await Task.Delay(CleanupTimeout,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (arena!=a) return;
        // As after a race: a PC whose game still holds the private files is not taken along.
        foreach (var (seat,link) in links.ToArray())
            if (a.Has(seat) && !a.Closed.Contains(seat)) link.Dispose();   // also whoever was still on the way in
    }

    void ArenaSeatClosed(Arena a,int seat,bool lost=false)
    {
        if (a.Entries.Any(e=>e.Seat==seat)) { EntryClosed(a,seat,failed:lost); return; }
        if (!a.Closed.Add(seat)) return;
        a.Settled=false;
        // Nobody waits any more for this PC to give a car back.
        foreach (var e in a.Entries.Where(e=>e.Withdrawing).ToArray()) { e.Withdrawing=false; EntryDone(a,e); }
        if (a.Ending==null)
        {
            // Whoever leaves by themself has warmed up. Before all are in, the game's session does not survive it.
            warming.Remove(seat);
            string driver=a.Grid.Drivers.Single(d=>d.Seat==seat).Name;
            if (seat==0) EndArena("The host left the arena. It opens again when the host joins the warm-up.");
            else if (!a.Open) EndArena(driver+" could not enter the arena. It opens again without them.");
            else
            {
                Announce(driver+" left the arena.");
                TellTable(a);
                if (!lost)
                {
                    Departed(a,seat);
                    _=TellArena(a,new("warmup",Seat:seat,Warmup:new("departed",a.Attempt)));
                }
                // Their grid still had this driver in it.
                if (a.Entries.FirstOrDefault() is { } next) StopEntry(a,next,again:true);
            }
        }
        ArenaGone(a);
        _=PublishWarmup();
    }

    // Every game that was in there, or on the way, has closed.
    void ArenaGone(Arena a)
    {
        if (arena!=a || a.Closed.Count<a.Grid.Drivers.Length || a.Entries.Count>0) return;
        arena=null;
        a.Cancel.Dispose();
        if (Internet) foreach (var link in links.Values) link.InRace=false;
        arenaClosed?.TrySetResult();
        // A countdown belonged to the arena that is gone.
        StopArenaTimer();
        ConsiderArena();
    }

    // A guest's launcher is gone, and with it the driver's place in the warm-up.
    void LeaveArena(int seat)
    {
        bool wanted=warming.Remove(seat);
        if (arena is { } a && a.Has(seat)) ArenaSeatClosed(a,seat,lost:true);
        else if (wanted) _=PublishWarmup();
    }

    void StopArenaTimer()
    {
        var timer=arenaTimer;
        arenaTimer=null;
        timer?.Cancel();
    }

    // The race takes over: no arena on any PC, and none on its way.
    async Task CloseArenaForRace()
    {
        raceWanted=true;
        try
        {
            StopArenaTimer();
            Advertise();
            if (arena==null) return;
            Changed?.Invoke();
            // Whoever reports the last game closed first finishes what they are at, such as taking a lost driver off the grid.
            var closed=arenaClosed=new(TaskCreationOptions.RunContinuationsAsynchronously);
            EndArena("The race is starting. Your game closes and comes back on the grid.",follows:true);
            await closed.Task.WaitAsync(stop.Token);
            // Meanwhile the track or a car may have changed, or a driver may be gone: the files are then compared once more.
            var limit=DateTime.UtcNow+SettleTime;
            while (Connected && Grid.Drivers.Length>=2 && (CheckingLayout || !Grid.CanStart) && DateTime.UtcNow<limit) await Task.Delay(50,stop.Token);
        }
        finally
        {
            raceWanted=false;
            Advertise();
            arenaClosed=null;
            warming.Clear();
            score.Clear();
            _=PublishWarmup();
        }
    }

    // ---- Every PC in the arena ----

    async Task<bool> CheckArena(Arena a)
    {
        a.Checking=true;
        arenaStatus="Checking the launch settings for the warm-up…";
        Changed?.Invoke();
        string? problem=null;
        try
        {
            if (a.Grid.Layout!=arenaLayout) throw new IOException(arenaProblem ?? "The arena’s files differ between the PCs. Use the same DiRT2VR version on all of them.");
            if (await confirmLocalLaunch().WaitAsync(ConfirmationTimeout,a.Cancel.Token) && arena==a && a.Ending==null) return true;
            problem="Warm-up cancelled on this PC.";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { problem=ex is TimeoutException ? "The launch checks for the warm-up timed out." : "Could not join the warm-up: "+ex.Message; }
        finally { a.Checking=false; }
        arenaStatus=problem;
        Changed?.Invoke();
        return false;
    }

    async Task EnterGuest(Arena a)
    {
        _=MeasureClock();
        bool ready=await CheckArena(a);
        if (arena!=a || a.Ending!=null || disposed || !Connected) return;
        if (!ready) arena=null;
        await Tell(new(ready ? "accepted" : "declined",a.Attempt,Entry:a.Own?.Number ?? 0));
    }

    async Task RunArena(Arena a,long start)
    {
        var current=a.Race=CreateRace();
        current.Internet=internet;
        current.LayoutInstallRoot=layoutRoot;
        current.ArenaRoot=ArenaFolder;
        current.SceneryStart=start;
        current.ConfigureVr=ConfigureLocalVr;
        current.LocalIndex=Array.FindIndex(a.Grid.Drivers,d=>d.Seat==LocalSeat);
        current.GuestAddresses=a.Endpoints;
        // Always there, unlike in a race: it tells the drivers when the arena closes and why.
        current.SendChat=text=>PostArena(a,()=>ArenaChat(a,text));
        current.ArenaHit=hit=>PostArena(a,()=>ReportHit(a,hit));
        a.Worker=true;
        arenaClosing=null;
        SetArenaStatus("Preparing the arena…");
        int? exitCode=null;
        string? problem=null;
        try
        {
            if (ArenaCars.Possible(a.Grid) && (a.Own!=null || a.Grid.Drivers.Length<a.Grid.Capacity)) a.Cars=new ArenaCars(current,a.Grid,a.Own!=null);
            if (a.Own!=null) current.EntryGate=new DirectEntryGate();
            var game=current.RunAsync(gameRoot,packageRoot,userRoot,IsHost,a.Grid,links.Values.FirstOrDefault()?.Peer ?? System.Net.IPAddress.Loopback,
                text=>PostArena(a,()=>{
                    if (a.Ending==null) SetArenaStatus("Warm-up: "+text);
                    else { arenaClosing=text; Changed?.Invoke(); }   // what to do when the game does not close
                    return Task.CompletedTask;
                }),
                ()=>PostArena(a,()=>{
                    if (current.PreparedGrid==null) throw new IOException("The arena’s grid was not prepared.");
                    if (!IsHost) return Tell(new("prepared",a.Attempt,Entry:a.Own?.Number ?? 0),current.PreparedGrid);
                    Prepared(a,0,current.PreparedGrid);
                    return Task.CompletedTask;
                }),
                ticket=>PostArena(a,()=>TellArena(a,new("warmup",a.Ticket=ticket,Warmup:new("ticket",a.Attempt)))),
                a.Cancel.Token,()=>PostArena(a,()=>{
                    a.OnTrack=true;
                    if (a.Own is { } own) { own.OnTrack.TrySetResult(); return Task.CompletedTask; }
                    SetArenaStatus(InArenaStatus);
                    Driving(a,LocalSeat,current.GridReceipt);
                    return IsHost ? Task.CompletedTask : Tell(new("driving",a.Attempt),current.GridReceipt);
                }));
            if (a.Own is { } entry) _=Arrive(a,entry,game);
            exitCode=await game;
        }
        catch (OperationCanceledException) when (a.Cancel.IsCancellationRequested) { }
        catch (Exception ex) { if (a.Ending==null) problem="Warm-up: "+ex.Message; }
        finally
        {
            // The logs on offer stay those of the last race, once there was one.
            if (current.RunDirectory!=null && !raceLogs) previousRunDirectory=current.RunDirectory;
            a.Worker=false;
            StopEntering(a);
            a.Cars?.Dispose();
            current.EntryGate?.Dispose();
        }
        if (disposed || stop.IsCancellationRequested) { Changed?.Invoke(); return; }
        SetArenaStatus(problem);
        // On the way to the race or back into the arena, the launcher stays where it is.
        if (current.RunDirectory!=null && !a.Follows) LocalGameClosed?.Invoke();
        await ReportArenaClosed(a,exitCode,failed:problem!=null);
    }

    static void StopEntering(Arena a)
    {
        foreach (var e in new[]{a.Own,a.Turn}) try { e?.Stop.Cancel(); } catch (ObjectDisposedException) { }
    }

    void SetArenaStatus(string? text) { arenaStatus=text; Changed?.Invoke(); }

    Task ReportArenaClosed(Arena a,int? exitCode=null,bool failed=false)
    {
        if (a.Reported) return Task.CompletedTask;
        a.Reported=true;
        if (IsHost) { ArenaSeatClosed(a,0); return Task.CompletedTask; }
        if (arena==a) arena=null;
        a.Cancel.Dispose();
        Changed?.Invoke();
        return Tell(new("closed",a.Attempt,Entry:a.Own?.Number ?? 0),failed ? "failed" : "",exitCode);
    }

    // Closes this PC's game, or its preparation. RunArena tells when that is done.
    void StopArena(Arena a,string reason)
    {
        a.Ending??=reason;
        StopEntering(a);
        if (a.Worker)
        {
            a.Race!.RequestExit(reason);
            if (!a.OnTrack) a.Cancel.Cancel();
            return;
        }
        if (a.Reported) return;
        a.Cancel.Cancel();
        SetArenaStatus(null);
        _=ReportArenaClosed(a);
    }

    // The launcher closes or has lost the host: nobody is left to tell.
    void DropArena(string reason)
    {
        warming.Clear(); insideArena=enteringArena=[];
        StopArenaTimer();
        if (arena is not { } a) return;
        a.Ending??=reason;
        StopEntering(a);
        if (a.Worker) a.Race!.RequestExit(reason);
        if (!a.OnTrack && !a.Reported) a.Cancel.Cancel();
        if (!a.Worker) arena=null;
    }

    static void Departed(Arena a,int seat)
    {
        if (a.Race is { } current && DirectGridReceipt.Matches(a.Driving.Values,a.Grid.Drivers.Length) && a.Driving.TryGetValue(seat,out var receipt))
            DirectRace.SignalGameClosed(current.ExitChannel,receipt[0]);
    }

    void PostArena(Arena a,Func<Task> callback) => ui.Post(async _ =>
    {
        if (disposed || arena!=a || !a.Worker) return;
        try { await callback(); }
        catch (Exception ex)
        {
            SetArenaStatus("Warm-up: "+ex.Message);
            StopArena(a,"The warm-up stopped on this PC.");
        }
    },null);

    async Task ArenaChat(Arena a,string text)
    {
        string command=text.Trim().ToLowerInvariant();
        if (!command.StartsWith('/'))
        {
            if (IsHost && !Connected) { ShowInArena("Nobody else is in the lobby yet."); return; }
            try { await ChatAsync(text); }
            catch (IOException ex) { ShowInArena(ex.Message); }
            return;
        }
        switch (command)
        {
            case "/leave":
                if (IsHost) await SetWarming(0,false);
                else await WarmUpAsync(false);
                return;
            case "/start" or "/force" when IsHost && !Connected: ShowInArena("The race needs another driver in the lobby."); return;
            case "/start" or "/force" when IsHost:
                try
                {
                    if (command=="/start" && !GuestsReady)
                    {
                        var names=Grid.Drivers.Skip(1).Where(d=>!d.Ready && !warming.Contains(d.Seat)).Select(d=>d.Name).ToArray();
                        if (names.Length>0) { ShowInArena("Not ready: "+string.Join(", ",names)+". Type /force to start anyway."); return; }
                    }
                    await StartAsync(command=="/force");
                }
                // The race's own checks say what is missing; the arena stays open.
                catch (IOException ex) { ShowInArena(ex.Message); SetArenaStatus("Could not start the race: "+ex.Message); }
                return;
            default:
                ShowInArena(IsHost ? "Commands: /start takes everyone to the race, /leave closes the arena." :
                    "Commands: /leave goes back to the launcher. The host starts the race.");
                return;
        }
    }

    // ---- Messages ----

    async Task ReceiveWarmup(int sender,LobbyMessage msg)
    {
        if (msg.Warmup is not { } signal) throw new IOException("Invalid warm-up message.");
        // A race has its own rules; what was still on its way for the arena has no meaning then.
        if (IsHost) { if (!launching && Grid.Drivers.Any(d=>d.Seat==sender)) await FromGuest(sender,signal,msg); }
        else await FromHost(signal,msg);
    }

    async Task FromGuest(int seat,WarmupSignal signal,LobbyMessage msg)
    {
        switch (signal.Step)
        {
            case "join" or "leave": await SetWarming(seat,signal.Step=="join"); return;
            case "clock":
                await Write(links[seat],new("warmup",Warmup:new("clock",Clock:signal.Clock,Start:DateTime.UtcNow.ToFileTimeUtc())));
                return;
        }
        if (arena is not { } a || a.Attempt!=signal.Attempt || !a.Has(seat)) return;
        // The number may be missing or old: a PC on its way in does not always know how far the others are.
        if (signal.Step is "declined" or "closed" && a.Entries.FirstOrDefault(e=>e.Seat==seat) is { } leaving)
        {
            if (signal.Entry==0 || signal.Entry==leaving.Number) EntryClosed(a,seat,failed:msg.Text=="failed");
            return;
        }
        if (signal.Entry!=0 && signal.Step!="closed")
        {
            if (a.Entries.FirstOrDefault(e=>e.Number==signal.Entry) is { } entry && (entry.Seat==seat || a.Grid.Drivers.Any(d=>d.Seat==seat)))
                FromEntry(a,entry,seat,signal.Step,msg.Text ?? "");
            return;
        }
        switch (signal.Step)
        {
            case "accepted": Accepted(a,seat); return;
            case "declined":
                warming.Remove(seat);
                EndArena(a.Grid.Drivers.Single(d=>d.Seat==seat).Name+" cancelled the warm-up. It opens again without them.");
                ArenaSeatClosed(a,seat);   // also when the arena was already ending for another reason
                return;
            case "prepared" when LobbyConnection.ValidText(msg.Text,128): Prepared(a,seat,msg.Text); return;
            case "driving": Driving(a,seat,msg.Text is { Length:68 } ? msg.Text : ""); return;
            case "closed": ArenaSeatClosed(a,seat); return;
            case "hit" when signal.Hit!=null: CountHit(a,seat,signal.Hit); return;
        }
    }

    async Task FromHost(WarmupSignal signal,LobbyMessage msg)
    {
        switch (signal.Step)
        {
            case "state":
                warming.Clear();
                warming.UnionWith(signal.Seats ?? []);
                insideArena=signal.Inside ?? [];
                enteringArena=signal.Entering ?? [];
                Changed?.Invoke();
                return;
            case "notice" when LobbyConnection.ValidText(msg.Text,200): ShowNotice(msg.Text); return;
            case "clock":
                long now=DateTime.UtcNow.ToFileTimeUtc();
                var trip=TimeSpan.FromTicks(now-signal.Clock);
                if (trip>=TimeSpan.Zero && trip<clockTrip) { clockTrip=trip; clockAhead=now-trip.Ticks/2-signal.Start; }
                return;
            case "open" when !launching && ValidGrid(msg.Grid) && msg.Grid!.Drivers.Any(d=>d.Seat==LocalSeat && d.Name==name) &&
                msg.Addresses?.Length==(Internet ? 0 : msg.Grid.Drivers.Length-1) &&
                msg.Addresses.All(x=>System.Net.IPAddress.TryParse(x,out var ip) && LobbyConnection.IsPrivate(ip)):
                // The host opens an arena only after every PC has reported the last one closed.
                if (arena!=null || signal.Entry!=0 && msg.Grid.Drivers[^1].Seat!=LocalSeat) { await Tell(new("declined",signal.Attempt,Entry:signal.Entry)); return; }
                _=EnterGuest(arena=new Arena(signal.Attempt,msg.Grid,msg.Addresses) { Own=signal.Entry==0 ? null : new(signal.Entry,msg.Grid,stop.Token) });
                return;
        }
        if (arena is not { } a || a.Attempt!=signal.Attempt)
        {
            // Asked to close what this PC has already left.
            if (signal.Step is "end" or "next") await Tell(new("closed",signal.Attempt,Entry:signal.Entry));
            return;
        }
        switch (signal.Step)
        {
            case "prepare" when !a.Worker && a.Ending==null: _=RunArena(a,signal.Start+clockAhead); return;
            case "ticket" when DirectRace.ValidTicket(msg.Text) && a.Ending==null:
                if (a.Own!=null) try { a.Cars?.SetOrigin(signal.Start); } catch (IOException) { await ReportEntry(a,a.Own,"refused"); return; }
                a.Race?.Launch(msg.Text);
                return;
            case "driving": if (msg.Seat!=LocalSeat && a.Has(msg.Seat)) Driving(a,msg.Seat,msg.Text); return;
            case "departed": if (msg.Seat!=LocalSeat) Departed(a,msg.Seat); return;
            case "table" when signal.Table is { Length:<=Grid.Limit }: ShowTable(a,signal.Table,signal.Event); return;
            case "end" or "next": a.Follows=signal.Step=="next"; StopArena(a,LobbyConnection.ValidText(msg.Text,200) ? msg.Text : "The arena closed."); return;
        }
        if (signal.Entry!=0) FromArenaHost(a,signal,msg);
    }
}
