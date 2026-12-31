using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EgoEngineLibrary.Data;

namespace DiRT2VR.Multiplayer;

public class DirectRace
{
    private static readonly Regex Ticket = new(@"\A([0-9a-f]{16}) ([0-9a-f]{16}) ([0-9a-f]{76})\z", RegexOptions.CultureInvariant);
    private readonly TaskCompletionSource<string> start = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool returnRequested;
    private volatile bool resultReturn;
    private volatile string? exitReason;
    internal int LocalIndex { get; set; } = -1;
    internal string[] GuestAddresses { get; set; } = [];
    internal InternetTransport? Internet { get; set; }
    internal int[] VacantIndices { get; set; } = [];
    internal DirectRaceProgress Progress { get; private set; } = new();
    // The local driver has the second row, also when alone in the warm-up arena.
    internal void InitializeProgress(Grid grid) => Progress = new(grid.RequiredLaps,Math.Max(2,grid.Drivers.Length));
    internal Action? LocalResultReady { get; set; }
    internal Action<DirectLapProgress>? LapChanged { get; set; }
    internal Action<string>? SendChat { get; set; }
    readonly Queue<string> messages=new();
    internal void ShowChat(string line)
    {
        if (SendChat==null) return;
        lock (messages)
        {
            if (messages.Count==8) messages.Dequeue();
            messages.Enqueue(line);
        }
    }
    internal bool RecordLapTelemetry { get; set; }
    internal bool ShortNetworkWait { get; init; }
    internal Action<ProcessStartInfo,string>? ConfigureVr { get; set; }
    internal string? LayoutInstallRoot { get; set; }
    // The warm-up: where its arena is, and the moment its moving scenery counts from (file time by this PC's clock).
    internal string? ArenaRoot { get; set; }
    internal long SceneryStart { get; set; }
    // There the game also shows a list of the drivers, and tells what hit this player's car.
    internal Action<ArenaHit>? ArenaHit { get; set; }
    internal ArenaView? ArenaList { get => arenaList; set => arenaList=value; }
    volatile ArenaView? arenaList;
    internal string? RunDirectory { get; set; }
    internal string GridReceipt { get; set; } = "";
    internal DirectGridReceipt? InitialGrid { get; set; }
    internal StartupExit Startup { get; set; }
    internal string ExitChannel { get; } = Guid.NewGuid().ToString("N");
    internal DirectEntryGate? EntryGate { get; set; }
    internal bool CheckEntryRoster { get; set; }
    internal bool LiveEntry { get; set; }

    // The local game checks the original player identities and clock rows.
    // Never reuse a previous attempt's signal or accept a different grid size.
    internal async Task WaitForRosterAsync(int count,CancellationToken cancel)
    {
        if (!OperatingSystem.IsWindows() || !CheckEntryRoster || count<(ArenaRoot==null ? 2 : 1) || count>Grid.Limit)
            throw new IOException("This game cannot confirm its current drivers.");
        using var clean=new EventWaitHandle(false,EventResetMode.ManualReset,
            $@"Local\DiRT2VR-Roster-{ExitChannel}-{count}",out var created);
        if (!created) throw new IOException("A previous driver check is still active.");
        var elapsed=Stopwatch.StartNew();
        while (!clean.WaitOne(0))
        {
            if (elapsed.Elapsed>=TimeSpan.FromSeconds(15))
                throw new IOException("DiRT 2 could not confirm the original drivers in time.");
            await Task.Delay(50,cancel);
        }
        cancel.ThrowIfCancellationRequested();
    }

    // The local provider owns these events for one game only. If it has
    // already closed or is unavailable, the native disconnect still applies.
    internal static bool SignalGameClosed(string channel,char ordinal)
    {
        if (!OperatingSystem.IsWindows() || !Guid.TryParseExact(channel,"N",out _) || ordinal is <'1' or >'8') return false;
        try
        {
            if (!EventWaitHandle.TryOpenExisting($@"Local\DiRT2VR-Closed-{channel}-{ordinal}",out var signal)) return false;
            using (signal) return signal.Set();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
    internal string? PreparedGrid { get; set; }
    internal bool ReturnRequested => returnRequested;
    internal void RequestExit(string reason)
    {
        exitReason=reason;
        returnRequested=true;
    }
    internal void RequestReturn(bool result = false)
    {
        if (result) resultReturn = true;
        returnRequested = true;
    }
    public static bool ValidTicket(string? value) => value != null && Ticket.IsMatch(value);
    public void Launch(string ticket) => start.TrySetResult(ticket);

    internal static string PayloadHash(string install, string name)
    {
        string manifest = Path.Combine(install, "DiRT2VR", "package.json");
        PrivateGame.PlainPath(manifest);
        using var json = JsonDocument.Parse(File.ReadAllText(manifest));
        var files = json.RootElement.GetProperty("Files");
        if (!files.TryGetProperty("DiRT2VR/payload/"+name,out var entry) || entry.GetString() is not string hash || !Regex.IsMatch(hash, @"\A[0-9a-fA-F]{64}\z"))
            throw new IOException("Install the complete Experimental package with Direct multiplayer.");
        return hash.ToUpperInvariant();
    }

    public static string PackageIdentity(string install)
    {
        var hashes = new List<string>();
        foreach (var role in new[] { "host", "client" })
        {
            string name = $"direct-{role}.dll";
            string hash = PayloadHash(install,name);
            var file = Path.Combine(install,"DiRT2VR","payload",name);
            PrivateGame.PlainPath(file);
            if (!PrivateGame.Hash(file).Equals(hash,StringComparison.OrdinalIgnoreCase)) throw new IOException($"The Direct {role} library differs from this package.");
            hashes.Add(hash);
        }
        // Lobby messages can change between builds that use the same native race libraries.
        return $"D2DIRECT21-{typeof(DirectRoom).Module.ModuleVersionId:N}/" + string.Join("/",hashes);
    }

    // A Windows mutex must be released on its acquiring thread. Keep it through
    // preparation, the launch barrier, and the owned game's entire lifetime.
    public virtual Task<int?> RunAsync(string gameRoot, string packageRoot, string userRoot, bool host, Grid grid, IPAddress peer,
                         Action<string> status, Action prepared, Action<string> ticketReady, CancellationToken cancel, Action? started = null)
    {
        // Cancellation before launch leaves no game to close. Once the wrapper
        // starts, only an observed clean shutdown can permit a smaller grid.
        Startup=StartupExit.Interrupted;
        return Task.Factory.StartNew(() => Run(gameRoot,packageRoot,userRoot,host,grid,peer,status,prepared,ticketReady,cancel,started),
                                     cancel,TaskCreationOptions.LongRunning,TaskScheduler.Default);
    }

    // A host alone in the warm-up arena has no other PC to reach.
    internal bool Accepts(Grid grid, IPAddress peer) => (ArenaRoot!=null ? grid.Complete : grid.CanStart) && Grid.ValidLaps(grid.Laps) &&
        (Internet!=null || grid.Drivers.Length==1 || LobbyConnection.IsPrivate(peer));

    private int? Run(string stockRoot, string packageRoot, string userRoot, bool host, Grid grid, IPAddress peer,
                     Action<string> status, Action prepared, Action<string> ticketReady, CancellationToken cancel, Action? started)
    {
        if (!Accepts(grid,peer))
            throw new IOException("The Direct starting grid is incomplete.");
        InitializeProgress(grid);
        using var session = ReservePc();
        string cache = Path.Combine(userRoot,"Direct");
        IOException? failure = null;
        try
        {
            var identity = PackageIdentity(packageRoot).Split('/');
            var (gameRoot, model) = PrepareGame(stockRoot,cache,LayoutInstallRoot ?? packageRoot,grid,status,cancel,ConfigureVr != null,ArenaRoot);
            var role = host ? "host" : "client";
            var run = Path.Combine(cache,"runs", role+"-"+Guid.NewGuid().ToString("N"));
            PrivateGame.PlainPath(run);
            Directory.CreateDirectory(run);
            var profile = PrivateGame.Snapshot(userRoot,run);
            using var telemetry = RecordLapTelemetry ? LapTelemetry.Open(run,gameRoot) : null;
            var localDll = Path.Combine(gameRoot,"xlive.dll");
            var temp = Path.Combine(cache,Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                File.Copy(Path.Combine(packageRoot,"DiRT2VR","payload",$"direct-{role}.dll"),temp);
                if (PrivateGame.Hash(temp) != identity[host ? 1 : 2]) throw new IOException("Direct library changed during preparation.");
                File.Move(temp,localDll,true);
            }
            finally { File.Delete(temp); }
            var config = Path.Combine(run,"xlln.ini");
            var peers = Internet?.Targets ?? BroadcastAddresses(host,peer,GuestAddresses,LocalIndex,grid.Drivers.Length,VacantIndices);
            File.WriteAllLines(config,["[XLLN-Config-Version:1.6.2.1]", "xlive_username_p1 = D2"+Guid.NewGuid().ToString("N")[..10],
                "xlive_user_auto_login_p1 = 1","xlive_user_live_enabled_p1 = 0","xlive_user_online_enabled_p1 = 0",
                "xlive_net_disable = 0","xlive_xhv_engine_enabled = 0","xlln_debug_log_level = 0x00000000",
                "xlln_network_instance_base_port = 39000",$"xlln_network_instance_port = {Internet?.GamePort ?? (host?39001:39002)}",
                $"xlive_broadcast_address = {peers}","xlive_fps_limit = 60"]);
            var exe = Path.Combine(gameRoot,"dirt2_game.exe");
            var log = Path.Combine(run,"direct.log");
            var psi = new ProcessStartInfo(Path.Combine(gameRoot,"dirt2.exe")) { WorkingDirectory=gameRoot,UseShellExecute=false };
            foreach (var key in psi.Environment.Keys.Where(k=>k.StartsWith("DIRT2VR_",StringComparison.OrdinalIgnoreCase)).ToArray()) psi.Environment.Remove(key);
            var env = psi.Environment;
            env["DIRT2VR_ACTIVE"]="0"; env["DIRT2VR_DIRECT_LAB_EXE"]=exe; env["DIRT2VR_LAN_CONFIG"]=config;
            env["DIRT2VR_PROFILE_ROOT"]=Path.Combine(run,"career"); env["DIRT2VR_LAN_DOCUMENTS"]=Path.Combine(run,"Documents");
            env["DIRT2VR_OUTPUT"]=run; env["DIRT2VR_ENGINE_EXPECTED_NAME"]=profile; env["DIRT2VR_ENGINE_CAREER_LOG"]=log;
            PreparedGrid = ConfigureGrid(psi,grid,host,model,gameRoot,run,LocalIndex);
            if (ShortNetworkWait)
            {
                env["DIRT2VR_ENGINE_SHORT_WAIT"]="1";
                PreparedGrid+="/wait3000";
            }
            env["DIRT2VR_ENGINE_EXIT_CHANNEL"]=ExitChannel;
            if (CheckEntryRoster) env["DIRT2VR_ENGINE_ENTRY_ROSTER"]="1";
            if (LiveEntry)
            {
                env["DIRT2VR_ENGINE_LIVE_ENTRY"]=ExitChannel;
                PreparedGrid+="/live";
            }
            if (!host && EntryGate!=null) env["DIRT2VR_ENGINE_ENTRY"]=EntryGate.Key;
            foreach (var key in new[]{"ACTIVATION_CANDIDATE","LOADED_ACK_CANDIDATE","FINALIZATION_CANDIDATE","INITIAL_LOAD","INITIAL_CONFIG","EVENT_PROBE","CAREER","BOOTSTRAP_HOLD"})
                env["DIRT2VR_ENGINE_"+key]="1";
            using var chat=SendChat!=null ? new DirectChat() : null;
            if (ConfigureVr!=null || chat!=null) PrivateVrRenderer.Prepare(cache,packageRoot);
            ConfigureVr?.Invoke(psi,run);
            if (chat!=null)
            {
                if (ConfigureVr==null) DirectChat.PrepareDesktop(run);
                env["DIRT2VR_ACTIVE"]="1";
                env["DIRT2VR_DIRECT_CHAT"]=chat.Name;
            }
            using var board=ArenaRoot!=null && ArenaHit!=null ? new ArenaBoard() : null;
            if (board!=null) env["DIRT2VR_ARENA_BOARD"]=board.Name;
            if (ArenaRoot!=null)
            {
                env["DIRT2VR_ENGINE_ARENA"]="1";
                env["DIRT2VR_ARENA_MENU"]=host ? "host" : "guest";   // its own menu: the game's cannot open (direct_chat.cpp)
                env["DIRT2VR_ENGINE_STATIONARY_DQ"]="free";   // nor for driving against the route, or staying in one place: there is none to keep to
                env["DIRT2VR_SCENERY_EPOCH"]=SceneryStart.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var pack=DirectLayout.Pack(grid.Layout!.Id).External!;
                if (pack.Layout(grid.Layout.Id).Sounds is { } sounds)
                    env["DIRT2VR_PACK_SOUNDS"]=DiRT2VR.CustomTracks.ExternalSounds.List(pack.Root,sounds);
            }
            cancel.ThrowIfCancellationRequested();
            // As before every other launch. No DiRT 2 runs from here to this one's start, so the file cannot grow meanwhile.
            if (ShaderCache.Oversized(ShaderCache.Folders()).Count>0)
            {
                status("Clearing DiRT 2's oversized NVIDIA shader cache…");
                ShaderCache.Clear(ShaderCache.Folders());
            }
            prepared();
            string ticket = start.Task.WaitAsync(TimeSpan.FromMinutes(12),cancel).GetAwaiter().GetResult();
            if (!host && !ValidTicket(ticket)) throw new IOException("Invalid Direct host ticket.");
            if (!host)
            {
                var parts = ticket.Split(' ');
                env["DIRT2VR_ENGINE_HOST_XUID"]=parts[0]; env["DIRT2VR_ENGINE_JOIN_KEY"]=parts[1]; env["DIRT2VR_ENGINE_JOIN_ADDRESS"]=parts[2];
            }
            status("Starting DiRT 2…");
            cancel.ThrowIfCancellationRequested();
            DateTime began = DateTime.UtcNow;
            Startup=StartupExit.None;
            if (Internet!=null) Internet.GameRunning=true;
            using var wrapper = Process.Start(psi) ?? throw new IOException("DiRT 2 did not start.");
            RunDirectory = run;
            // Resolve the launched game even if the lobby closes during wrapper startup.
            using var game = FindGame(exe,began) ?? throw new IOException("The private DiRT 2 game did not start. Logs: "+run);
            if (ProgramLimit.Applies(env)) ProgramLimit.Apply(game);
            return Supervise(game,run,host,ticketReady,cancel,grid.Drivers.Length,status,started,telemetry,chat,board);
        }
        catch (IOException ex) { failure = ex; throw; }
        finally
        {
            if (Internet!=null) Internet.GameRunning=false;
            try
            {
                try { if (ConfigureVr!=null || SendChat!=null) PrivateVrRenderer.Recover(cache); }
                finally
                {
                    PrivateClasses.Recover(cache);
                    if (grid.HasCustomCars) PrivateCars.Recover(cache);
                    if (grid.Layout!=null) PrivateCircuit.Recover(cache);
                }
            }
            // The next preparation cleans up first. Say why the game failed, but as a plain error: a failed clean-up still rules out a retry.
            catch (IOException ex) when (failure!=null) { throw new IOException(failure.Message,ex); }
        }
    }

    // One DiRT 2 session on a PC at a time. The lab, with several games side by side, replaces it.
    internal virtual IDisposable ReservePc()
    {
        var guard = new Mutex(false,@"Global\DiRT2VR.Session");
        bool held = false;
        try
        {
            try { held = guard.WaitOne(0); } catch (AbandonedMutexException) { held = true; }
            if (!held) throw new IOException("Another DiRT 2 session is active.");
            foreach (var name in new[]{"dirt2","dirt2_game"})
            {
                var games = Process.GetProcessesByName(name);
                foreach (var running in games) running.Dispose();
                if (games.Length > 0) throw new IOException("Close DiRT 2 before starting Direct.");
            }
            return new PcSession(guard);
        }
        catch
        {
            if (held) guard.ReleaseMutex();
            guard.Dispose();
            throw;
        }
    }
    sealed class PcSession(Mutex guard) : IDisposable
    {
        public void Dispose() { guard.ReleaseMutex(); guard.Dispose(); }
    }

    internal static (string Root, int Model) PrepareGame(string stockRoot, string cache, string layoutRoot,
        Grid grid, Action<string> status, CancellationToken cancel, bool vr = false, string? arenaRoot = null)
    {
        if (!Grid.ValidLaps(grid.Laps) || !Grid.ValidSelection(grid.Track,grid.Layout) || (grid.Layout!=null && !grid.LayoutsMatch))
            throw new IOException("All PCs must agree on the selected circuit before preparation.");
        string root = PrivateGame.Prepare(stockRoot,cache,grid,status,cancel);
        int model = grid.Track;
        if (grid.Layout!=null)
        {
            status("Preparing the selected layout in the private game folder…");
            model = PrivateCircuit.Activate(cache,arenaRoot ?? layoutRoot,grid.Layout,cancel,vr).Model;
        }
        if (grid.HasCustomCars)
        {
            status("Preparing the selected cars in the private game folder…");
            try { PrivateCars.Activate(cache,layoutRoot,stockRoot,grid,vr,cancel); }
            catch
            {
                PrivateCars.Recover(cache);
                if (grid.Layout!=null) PrivateCircuit.Recover(cache);
                throw;
            }
        }
        try
        {
            if (PrivateClasses.Activate(cache,grid,model,cancel).Count>0)
                status("The cars share one race class and keep their own handling.");
        }
        catch
        {
            if (grid.HasCustomCars) PrivateCars.Recover(cache);
            if (grid.Layout!=null) PrivateCircuit.Recover(cache);
            throw;
        }
        return (root,model);
    }

    // The layout's race discipline, and whether its Landrush circuit also holds a Rallycross event.
    internal static (string? Discipline, bool Alternate) EventOf(Grid grid) =>
        grid.Layout is { } pack
            ? (CircuitCatalog.Discipline(DirectLayout.Pack(pack.Id).GetLayout(pack.Id), pack.ExternalCircuit.HasValue), grid.IsCircuit)
            : (null, false);

    internal static string BroadcastAddresses(bool host, IPAddress peer, string[] guests, int index, int count,
        int[]? vacant=null)
    {
        // The game keeps the original car indices. Only the list of connected
        // peers is compacted, in grid order, with the local endpoint excluded.
        if (vacant is { Length:>0 })
        {
            if (host || count>Grid.Limit || index<=0 || index>=count || guests.Length+vacant.Length!=count-1 ||
                vacant.Any(i=>i<=0 || i>=count || i==index) || vacant.Distinct().Count()!=vacant.Length)
                throw new IOException("Invalid vacant Direct positions.");
            index-=vacant.Count(i=>i<index);
            count-=vacant.Length;
        }
        if (count==2 && guests.Length==0) return $"{peer}:{(host?39002:39001)}";
        // Alone in the warm-up arena: nobody listens there, as before the first guest's game is up.
        if (count==1 && host) return $"{IPAddress.Loopback}:39002";
        if (guests.Length!=count-1 || index<0 || index>=count || host!=(index==0) ||
            guests.Any(a=>!IPAddress.TryParse(a,out var ip) || !LobbyConnection.IsPrivate(ip) || ip.ToString()!=a))
            throw new IOException("Invalid Direct LAN endpoints.");
        var targets=guests.Where((_,i)=>i+1!=index).Select(ip=>ip+":39002");
        return string.Join(",",host ? targets : targets.Prepend(peer+":39001"));
    }

    internal static string ConfigureGrid(ProcessStartInfo start, Grid grid, bool host, int model, string gameRoot, string run, int index=-1)
    {
        if (index<0 && grid.Drivers.Length==2) index=host?0:1;
        if (index<0 || index>=grid.Drivers.Length || host!=(index==0)) throw new IOException("Missing local race seat.");
        if (grid.Layout == null && model != grid.Track)
            throw new IOException("The prepared track does not match the lobby selection.");
        if (!grid.Complete || !Grid.ValidLaps(grid.Laps))
            throw new IOException("All drivers need compatible cars and a matching race layout.");
        string schema = CircuitCatalog.WriteSchema(run);
        try
        {
            using var database = new DatabaseFile(Path.Combine(gameRoot, "database", "database.bin"), schema);
            var route = CircuitCatalog.ReadTrack(database, model);
            if (grid.Layout is { } pack && CircuitCatalog.ReadLayout(database, DirectLayout.Pack(pack.Id).GetLayout(pack.Id)) != route)
                throw new IOException("The prepared route differs from the selected layout.");
            var (discipline, alternate) = EventOf(grid);
            var cars = grid.Drivers.Select(d=>CircuitCatalog.VehicleId(database,d)).ToArray();
            if (cars.Any(id=>id is <=0 or >short.MaxValue)) throw new IOException("Invalid vehicle ID.");
            var (race, vehicleClass) = CircuitCatalog.RaceEvent(database,model,cars,discipline,alternate);
            WriteRaceRequest(start,grid.RequiredLaps,race,vehicleClass,route,cars[index],cars[index!=0 || cars.Length==1 ? 0 : 1]);
            string sequence=string.Join(",",cars);
            start.Environment["DIRT2VR_ENGINE_GRID"]=sequence;
            start.Environment["DIRT2VR_ENGINE_DRIVER_NAME"]=LeaderboardName(grid.Drivers[index].Name);
            start.Environment["DIRT2VR_ENGINE_PLAYER_COLLISIONS"]=grid.PlayerCollisions ? "1" : "0";
            start.Environment["DIRT2VR_ENGINE_STATIONARY_DQ"]=grid.StationaryDq ? "1" : "0";
            return FormattableString.Invariant($"{race}/{vehicleClass}/{route.Model}/{route.Track}/{route.Location}/{grid.RequiredLaps}/") +
                string.Join("/",cars) + (grid.PlayerCollisions ? "" : "/ghost") + (grid.StationaryDq ? "/dq" : "");
        }
        finally { File.Delete(schema); }
    }

    // Both native session paths copy into a 16-byte field including the terminator.
    // Fit complete UTF-8 characters without shortening the lobby or results name.
    internal static string LeaderboardName(string name)
    {
        Encoding.UTF8.GetEncoder().Convert(name.AsSpan(),stackalloc byte[15],true,out int chars,out _,out _);
        return name[..chars].TrimEnd();
    }

    internal static void WriteRaceRequest(ProcessStartInfo start, int laps, int race, int vehicleClass, CircuitCatalog route, int local, int peer)
    {
        if (!Grid.ValidLaps(laps) || new[] { route.Model, route.Track, route.Location, local, peer }.Any(id => id is <= 0 or > short.MaxValue))
            throw new IOException("The selected cars or layout are outside the game's supported range.");
        start.Environment["DIRT2VR_ENGINE_VEHICLE_ID"] = local.ToString(System.Globalization.CultureInfo.InvariantCulture);
        start.Environment["DIRT2VR_ENGINE_LAPS"] = laps.ToString(System.Globalization.CultureInfo.InvariantCulture);
        start.Environment["DIRT2VR_ENGINE_RX_REQUEST"] = JsonSerializer.Serialize(new {
            native_race = race, native_class = vehicleClass, track_model = route.Model, track_id = route.Track,
            location_id = route.Location, local_car = local, peer_car = peer
        });
    }

    internal int? WaitForReturn(Process game,string run,Action<string> status,LapTelemetry? telemetry,DirectChat? chat=null,ArenaBoard? board=null)
    {
        StreamWriter? record = null;
        try
        {
            try { record = new StreamWriter(Path.Combine(run,"race-exit.log")) { AutoFlush=true }; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { status("Race log unavailable: "+ex.Message); }
            void Write(string line)
            {
                try { record?.WriteLine($"{DateTime.UtcNow:O} {line}"); }
                catch (IOException) { /* Logging must never close a running game. */ }
            }
            Write($"Green. Requested laps: {Progress.RequiredLaps}. Lap telemetry: {(telemetry==null ? "off" : "on")}.");
            if (GridReceipt.Length>0) Write("Grid receipt "+GridReceipt);
            // We discovered the wrapper's child by PID. Process.ExitCode needs a
            // handle retained while it is alive, even after WaitForExit succeeds.
            try { _ = game.SafeHandle; }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            { Write("Could not retain the process handle: "+ex.Message); }
            bool closeSent = false;
            bool resultSent = false;
            bool earlyStopShown = false;
            int newCars = 0;
            DirectLapProgress? lastLap=null;
            Stopwatch? finalClockWait=null;
            using var native = new DirectRaceProgress.Tail(Path.Combine(run,"direct.log"),Progress);
            while (!game.WaitForExit(150))
            {
                if (chat!=null)
                {
                    chat.Receive(SendChat!);
                    lock (messages)
                        while (messages.TryPeek(out var line) && chat.Display(line)) messages.Dequeue();
                }
                if (board!=null)
                {
                    board.Receive(ArenaHit!);
                    board.Show(ArenaList);
                    if (board.Respawned!=newCars) Write((newCars=board.Respawned)<0 ? "The game cannot give this driver a new car." : $"New car {newCars}.");
                }
                telemetry?.Poll(Write);
                native.Poll();
                if (Progress.LatestLap is { } lap && lap!=lastLap)
                {
                    lastLap=lap;
                    LapChanged?.Invoke(lap);
                }
                if (Progress.LocalResultReady && !resultSent)
                {
                    resultSent = true;
                    LocalResultReady?.Invoke();
                }
                if (!earlyStopShown && !returnRequested && Progress.Local.EarlyStop is string stopped)
                {
                    earlyStopShown = true;
                    Write(stopped);
                    status(stopped+" Choose Return to lobby when you're ready.");
                }
                if (!returnRequested || closeSent) continue;
                // All timed laps can arrive just before the final clock update.
                // Manual return and loss of the host must remain immediate.
                if (resultReturn && exitReason==null && Progress.ConfirmedOrder(GridReceipt).Length==0 &&
                    (finalClockWait??=Stopwatch.StartNew()).Elapsed<TimeSpan.FromSeconds(3)) continue;
                closeSent = true;
                bool requested = false;
                try { game.Refresh(); requested = game.CloseMainWindow(); }
                catch (InvalidOperationException) when (game.HasExited) { }
                catch (System.ComponentModel.Win32Exception ex) { Write("Window close failed: "+ex.Message); }
                string reason = exitReason ?? (resultReturn ? "All drivers reported results or exited." : "All drivers requested return.");
                if (requested && exitReason!=null) Startup=StartupExit.Interrupted;
                Write($"{reason} Window close sent: {requested}.");
                status(reason+" If DiRT 2 stays open, close its window.");
            }
            native.Poll();
            telemetry?.Poll(Write);
            if (telemetry != null) Write($"Motion packets received: {telemetry.Received}.");
            int? exitCode = null;
            try { exitCode = game.ExitCode; }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            { Write("Process exited; exit code unavailable: "+ex.Message); }
            if (exitCode.HasValue) Write($"Process exited: 0x{exitCode.Value:X8}.");
            return exitCode;
        }
        finally { try { record?.Dispose(); } catch (IOException) { } }
    }

    static Process? FindGame(string exe,DateTime began)
    {
        while (DateTime.UtcNow-began < TimeSpan.FromSeconds(45))
        {
            foreach (var p in Process.GetProcessesByName("dirt2_game"))
            {
                try { if (p.StartTime.ToUniversalTime() >= began && string.Equals(p.MainModule?.FileName,exe,StringComparison.OrdinalIgnoreCase)) return p; }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                p.Dispose();
            }
            Thread.Sleep(100);
        }
        return null;
    }

    // Keep native identifiers and addresses out of the launcher. Each marker
    // describes the beginning of a phase, not its successful completion.
    internal static string? LoadStatus(string line)
    {
        int at=line.IndexOf("] ",StringComparison.Ordinal);
        if (at<0) return null;
        var text=line.AsSpan(at+2);
        if (text.StartsWith("SEARCH CALL ")) return "Searching for the LAN session…";
        if (text.StartsWith("SEARCH retry empty")) return "No LAN session found yet. Searching again…";
        if (text.SequenceEqual("SEARCH retry slots")) return "The number of open slots changed. Searching again…";
        if (text.StartsWith("JOIN CALL ")) return "Joining the LAN session…";
        if (text.StartsWith("ROUND CAR committed ")) return "Confirming the selected cars…";
        if (text.StartsWith("CONFIG entry ")) return "Setting up the starting grid…";
        if (text.StartsWith("LOAD phase=7 ")) return "Preparing race audio…";
        if (text.StartsWith("LOAD phase=1 ")) return "Preloading the race…";
        if (text.StartsWith("LOAD phase=2 ")) return "Loading cars…";
        if (text.StartsWith("LOAD phase=3 ")) return "Loading the track…";
        if (text.StartsWith("LOAD phase=4 ")) return "Finalizing the race…";
        if (text.StartsWith("ACT stage=")) return "Waiting for the start…";
        return null;
    }

    // Only terminal provider records end startup. Never show raw native details.
    internal sealed class StartupAbort(string message) : IOException(message);
    internal sealed class StartupCrash(int code) : IOException($"DiRT 2 exited during startup with code 0x{code:X8}.")
    {
        internal int ExitCode => code;
    }

    internal static string? StartupFailure(string line,bool host)
    {
        int at=line.IndexOf("] ",StringComparison.Ordinal);
        if (at<0 || !line.StartsWith("[tick=",StringComparison.Ordinal)) return null;
        var text=line.AsSpan(at+2);
        if (text.StartsWith("CAREER REJECT ") || text.StartsWith("HEADLESS REJECT "))
            return "DiRT 2 could not load the private career. Check your profile before trying again.";
        if (text.StartsWith("CONFIG REJECT ") || text.StartsWith("LOADED_ROSTER reject ") ||
            text.StartsWith("LOAD phase=5 "))
            return "DiRT 2 could not load the agreed starting grid. Check the cars and connections before retrying.";
        if (text.StartsWith("ACT rejected stage="))
            return "DiRT 2 could not start the race. Return to the lobby and try again.";
        if (host)
        {
            if (text.StartsWith("HOST completion timeout;"))
                return "DiRT 2 timed out opening the LAN session. Return to the lobby and try again.";
            if (text.StartsWith("HOST REJECT ") || text.StartsWith("HOST initiation al=0 ") ||
                text.StartsWith("HOST ended or failed;"))
                return "DiRT 2 could not open the LAN session. Check the host connection and try again.";
            return null;
        }
        if (text.StartsWith("SEARCH timeout;"))
            return "DiRT 2 timed out searching for the host. Return to the lobby and try again.";
        if (text.StartsWith("SEARCH complete ") && text.Contains(" count=0 ",StringComparison.Ordinal))
            return "DiRT 2 could not find the host. Check private LAN access for UDP 39001/39002.";
        if (text.StartsWith("JOIN REJECT no consistent genuine native host identity"))
            return "DiRT 2 could not verify the host. Return to the lobby and try again.";
        if (text.StartsWith("SEARCH REJECT ") || text.StartsWith("SEARCH native failure") ||
            text.StartsWith("JOIN REJECT ") || text.StartsWith("JOIN native failure or teardown;") ||
            text.StartsWith("JOIN completion timeout;"))
            return "DiRT 2 could not join the LAN session. Check the host connection and try again.";
        return null;
    }

    // Inspect the complete log after exit. A late activation or a different
    // failure between the last poll and process shutdown vetoes a restart.
    internal static StartupExit ClassifyStartup(IEnumerable<string> lines,bool host,bool cancelled)
    {
        bool joining=false,selected=false,agreed=false,lost=false,activated=false;
        foreach (var line in lines)
        {
            int at=line.IndexOf("] ",StringComparison.Ordinal);
            if (at<0 || !line.StartsWith("[tick=",StringComparison.Ordinal)) continue;
            var text=line.AsSpan(at+2);
            if (text.StartsWith("ACT ") || text.StartsWith("DIRECT_RACE "))
            {
                if (lost || !cancelled || StartupFailure(line,host)!=null) return StartupExit.None;
                activated=true;
            }
            if (!host && text.StartsWith("JOIN CALL ")) joining=true;
            if (text.StartsWith("ROUND CAR committed ")) selected=true;
            if (text.StartsWith("DIRECT_SELECTION ") && text.EndsWith(" agreed=1",StringComparison.Ordinal)) agreed=true;
            if (!selected)
            {
                // The native join can fail before the TCP disconnect is detected.
                if (joining && text.StartsWith("JOIN native failure or teardown;")) lost=true;
                else if (StartupFailure(line,host)!=null) return StartupExit.None;
                continue;
            }
            if ((!host && text.StartsWith("JOIN native failure or teardown;")) ||
                (host && agreed && text.SequenceEqual("CONFIG REJECT real roster/selected cars")) ||
                text.StartsWith("LOADED_ROSTER reject gate=1 reason=owner check 11: ") ||
                text.StartsWith("LOAD phase=5 reason=bound loader/session changed "))
                lost=true;
            else if (lost && text.StartsWith("LOAD phase=5 reason=configuration or metadata changed ")) continue;
            else if (StartupFailure(line,host)!=null) return StartupExit.None;
        }
        if (activated || (lost && !selected)) return StartupExit.Interrupted;
        if (lost) return StartupExit.SessionLost;
        if (!cancelled) return StartupExit.None;
        return selected ? StartupExit.Cancelled : StartupExit.Interrupted;
    }

    internal int? Supervise(Process game,string run,bool host,Action<string> ticketReady,CancellationToken cancel,
        int count,Action<string> status,Action? started,LapTelemetry? telemetry=null,DirectChat? chat=null,ArenaBoard? board=null)
    {
        try
        {
            status(host ? "DiRT 2 is opening the LAN session…" : "DiRT 2 is connecting to the host…");
            // Retain the actual child handle so its exit code survives a crash.
            try { _=game.SafeHandle; }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            Observe(game,run,host,ticketReady,cancel,count,status);
            started?.Invoke();
            chat?.Activate();
            return WaitForReturn(game,run,status,telemetry,chat,board);
        }
        finally
        {
            if (!game.HasExited)
            {
                status("Close the Direct game window to return to the lobby.");
                bool canVote=count>2 && InitialGrid==null && EntryGate==null;
                // The wrapper's child was found by PID. Retain its handle before
                // asking it to close or the exit code can no longer be read.
                if (canVote)
                {
                    try { _=game.SafeHandle; }
                    catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                    { canVote=false; }
                }
                // An early departure can cancel a child before it has a window.
                if (canVote && cancel.IsCancellationRequested)
                {
                    var wait=Stopwatch.StartNew();
                    while (!game.HasExited && game.MainWindowHandle==IntPtr.Zero && wait.Elapsed<TimeSpan.FromSeconds(15))
                    {
                        game.WaitForExit(100);
                        game.Refresh();
                    }
                }
                bool requested=(!returnRequested || exitReason!=null) && !game.HasExited && game.CloseMainWindow();
                game.WaitForExit();
                if (canVote && requested && game.ExitCode==0)
                {
                    try { Startup=ClassifyStartup(File.ReadLines(Path.Combine(run,"direct.log")),host,cancel.IsCancellationRequested); }
                    catch (FileNotFoundException) when (cancel.IsCancellationRequested) { Startup=StartupExit.Interrupted; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* No retry without proof. */ }
                }
            }
        }
    }

    internal static bool StartupExpired(TimeSpan elapsed,TimeSpan lastProgress,bool groupStart) =>
        elapsed>=TimeSpan.FromMinutes(groupStart ? 6 : 3) || elapsed-lastProgress>=TimeSpan.FromMinutes(3);

    void Observe(Process game,string run,bool host,Action<string> ticketReady,CancellationToken cancel,int count,Action<string> status)
    {
        string path = Path.Combine(run,"direct.log");
        var limit = Stopwatch.StartNew();
        StreamReader? reader = null;
        var receipt=new DirectGridReceipt();
        var shown=new HashSet<string>();
        bool sent = false;
        try
        {
            // A slow host can spend most of three minutes waiting for seven
            // guests. Give new loading phases time, without extending a hang.
            var lastProgress=TimeSpan.Zero;
            while (!StartupExpired(limit.Elapsed,lastProgress,count>2 && EntryGate==null))
            {
                cancel.ThrowIfCancellationRequested();
                // Newcomers go into the arena one by one, and one of them may load for long.
                if (ArenaRoot!=null && EntryGate is { Waiting:true }) { limit.Restart(); lastProgress=TimeSpan.Zero; }
                if (reader == null && File.Exists(path)) reader = new StreamReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite));
                while (reader?.ReadLine() is string line)
                {
                    receipt.Observe(line);
                    if (LoadStatus(line) is { } stage && shown.Add(stage))
                    {
                        lastProgress=limit.Elapsed;
                        status(stage);
                    }
                    if (EntryGate!=null && (line.Contains("] HEADLESS REJECT ") || line.Contains("] CAREER REJECT ")))
                        throw new IOException("DiRT 2 rejected the local career. You can wait in the lobby for the next race.");
                    int at = line.IndexOf("] DIRECT_HOST ",StringComparison.Ordinal);
                    if (host && !sent && at >= 0)
                    {
                        string value = line[(at+14)..];
                        if (!ValidTicket(value)) throw new IOException("Invalid native host ticket. Logs: "+run);
                        VerifyCareerMount(run);
                        lastProgress=limit.Elapsed;
                        sent = true; ticketReady(value);
                        status("LAN session open. Waiting for the other games to join…");
                    }
                    if (line.Contains("] ACT stage=4 status=3 ") && line.EndsWith(" green=1",StringComparison.Ordinal))
                    { VerifyCareerMount(run); InitialGrid=receipt; GridReceipt=receipt.Finish(count); return; }
                    if (StartupFailure(line,host) is { } failure) throw new StartupAbort(failure);
                }
                if (game.HasExited)
                {
                    int code=0;
                    try { code=game.ExitCode; }
                    catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                    if (code==0 || returnRequested || cancel.IsCancellationRequested) break;
                    if (!host && count>2 && EntryGate==null) throw new StartupCrash(code);
                    throw new IOException($"DiRT 2 exited during startup with code 0x{code:X8}. Logs: {run}");
                }
                Thread.Sleep(150);
            }
            throw new IOException("DiRT 2 did not reach the race start. Logs: "+run);
        }
        finally { reader?.Dispose(); }
    }

    static void VerifyCareerMount(string run)
    {
        var receipt = Path.Combine(run,"Documents","profile-ready.txt");
        if (!File.Exists(receipt) || !File.ReadAllText(receipt).Contains("Managed career mount active",StringComparison.Ordinal))
            throw new IOException("DiRT 2 could not confirm the private career. Logs: "+run);
    }
}
