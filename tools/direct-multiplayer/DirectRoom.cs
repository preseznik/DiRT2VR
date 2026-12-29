using System.Net;
using System.Net.Sockets;

namespace DiRT2VR.Multiplayer;

// All membership and round state belongs to the launcher UI thread. A seat is
// assigned once per connection and never reused for a replacement driver.
public sealed partial class DirectRoom : IDisposable
{
    const string StartupDisconnect="A driver disconnected during race preparation.";
    readonly string gameRoot, packageRoot, userRoot, name, identity, layoutRoot;
    readonly SynchronizationContext ui;
    readonly Func<Task<bool>> confirmLocalLaunch;
    readonly CancellationTokenSource stop = new();
    internal TimeSpan PeerTimeout { get; init; } = TimeSpan.FromSeconds(30);
    internal TimeSpan ConfirmationTimeout { get; init; } = TimeSpan.FromMinutes(2);
    internal TimeSpan LoadingTimeout { get; init; } = TimeSpan.FromMinutes(12);
    internal TimeSpan CleanupTimeout { get; init; } = TimeSpan.FromMinutes(1);
    readonly Dictionary<int,LobbyConnection> links = new();
    readonly HashSet<int> accepted = [], returned = [], results = [], closed = [];
    readonly Dictionary<int,string> prepared = new(), driving = new();
    readonly Dictionary<int,DirectLapProgress> progress = new();
    long? hostOriginUs;
    DirectLapProgress? pendingLap;
    bool gridConfirmed;
    readonly Dictionary<int,StartupExit> restartVotes=[];
    bool restarted;
    readonly Dictionary<int,DirectFinishReport> finishOrders = new();
    TcpListener? listener;
    volatile DirectDiscovery.Listing? advertised;
    CancellationTokenSource? layoutCheck,carCheck,round;
    DirectRace? race;
    string? previousRunDirectory,roundError;
    bool launching,resetting,onTrack,disposed;
    int nextSeat,firstCarRevision,checkedCarRevision=-1,checkedLayoutRevision=-1;
    DirectLayout? verifiedLayout;
    string[] endpoints=[];
    public int LocalSeat { get; private set; }
    public Player LocalPlayer => Members.Single(p=>p.Seat==LocalSeat);
    public bool CheckingLayout => layoutCheck is { IsCancellationRequested:false };
    public bool Connected => links.Count!=0;
    public bool SetupReady => Connected && Grid.Drivers.All(d=>d.Setup==true);
    public bool CanRetrySetup => Connected && !launching && LocalPlayer.Setup==false && SetupError!=null;
    public string? SetupError { get; private set; }
    public string? SetupStatus => !Connected || SetupReady ? null : SetupError ??
        (LocalPlayer.Setup!=true ? "Checking this PC’s game configuration and career…" :
        "Waiting for setup on "+string.Join(", ",Grid.Drivers.Where(p=>p.Setup!=true).Select(p=>p.Name))+".");
    internal Action<string,string> ValidateSetup { get; init; } = PrivateGame.CheckSetup;
    internal Func<DirectRace> CreateRace { get; init; } = () => new DirectRace();
    public Action<System.Diagnostics.ProcessStartInfo,string>? ConfigureLocalVr { get; set; }
    public bool ChatOverlay { get; set; }
    public bool RecordLapTelemetry { get; set; }
    public bool CanRequestReturn => (IsHost || Connected) && onTrack && WorkerActive && roundError==null &&
        !stop.IsCancellationRequested && !returned.Contains(LocalSeat);
    public Grid Grid { get; private set; }
    public bool IsHost { get; }
    public bool Internet { get; init; }
    public InternetListing? SelectedRoom { get; init; }
    public string Password { private get; init; } = "";
    public string? RoomCode => IsHost ? internet?.Code : null;
    public string DirectoryStatus { get; private set; } = "";
    InternetTransport? internet;
    public bool CanConfigure => IsHost && !launching && !disposed && !stop.IsCancellationRequested;
    public bool Starting => launching;
    public bool WorkerActive { get; private set; }
    public string? RaceStatus(int seat)
    {
        if (!launching) return null;
        if (lost.Contains(seat)) return "Disconnected";
        if (closed.Contains(seat)) return "Back in lobby";
        if (returned.Contains(seat)) return "Wants to return";
        if (results.Contains(seat)) return "Result confirmed";
        if (progress.TryGetValue(seat,out var lap)) return $"Lap {lap.Completed+1}/{lap.Target}";
        if (driving.ContainsKey(seat)) return "On track";
        return round==null ? "Checking launch" : "Starting";
    }
    public string? LastRunDirectory => race?.RunDirectory ?? previousRunDirectory;
    public string Status { get; private set; } = "";
    public string? LauncherVersion { get; init; }
    public event Action? Changed;
    public event Action<string>? Chat;
    public event Action? LocalGameClosed;

    public DirectRoom(bool host,string gameRoot,string userRoot,string name,string packageRoot,Func<Task<bool>> confirmLocalLaunch,string? layoutRoot = null)
    {
        if (!LobbyConnection.ValidText(name,32)) throw new ArgumentException("Enter a player name of 1 to 32 characters.");
        this.gameRoot=gameRoot; this.packageRoot=packageRoot; this.userRoot=userRoot; this.name=name;
        this.layoutRoot=layoutRoot ?? packageRoot;
        this.confirmLocalLaunch=confirmLocalLaunch ?? throw new ArgumentNullException(nameof(confirmLocalLaunch));
        identity=DirectRace.PackageIdentity(packageRoot);
        ui=SynchronizationContext.Current ?? throw new InvalidOperationException("Open a Direct lobby from the launcher.");
        IsHost=host;
        Grid=new(143,new Player(host?name:"Host",88,Setup:null),null);
    }

    bool Accepting => CanConfigure && !raceWanted && Grid.Drivers.Length<Grid.Capacity;
    void Advertise() => advertised=Accepting || CanReview
        ? new(Survivors.Count()+waiting.Length,Grid.Capacity,launching) : null;

    public async Task OpenAsync(string address)
    {
        Task? listing=null;
        _=FindArena();
        try
        {
            if (IsHost)
            {
                if (Internet) {
                    if (!InternetListing.ValidName(name,32)) throw new IOException("Enter a public player name without special formatting or angle brackets.");
                    internet=new InternetTransport(password:Password);
                }
                listener=new(IPAddress.Any,Internet ? InternetRooms.Port : LobbyConnection.Port);
                listener.Start(Grid.Limit);
                SetStatus(Internet ? (Password.Length==0 ? "Open Internet lobby." : "Password-protected Internet lobby.") :
                    "Waiting for players. Host IP: "+string.Join(", ",Dns.GetHostAddresses(Dns.GetHostName()).Where(LobbyConnection.IsPrivate)));
                Advertise();
                var build=InternetRooms.Build(identity);
                if (internet!=null) {
                    listing=InternetRooms.Maintain(InternetRooms.Shared,()=> {
                        if (advertised is not { } ad || ad.Players>=ad.Capacity) return null;
                        var track=Grid.Layout!=null ? "Custom circuit" : DirectStockCatalog.Tracks.GetValueOrDefault(Grid.Track)?.Name;
                        return new("",name,InternetListing.ValidName(track,96) ? track! : "Direct",build,internet.Pin,
                            ad.Players,ad.Capacity,ad.Racing,LiveEntryEnabled && DirectLiveEntry.Supports(Grid),
                            Locked:Password.Length!=0,CodeId:InternetRooms.CodeId(internet.Code),LauncherVersion:LauncherVersion);
                    },s=>{DirectoryStatus=s; Changed?.Invoke();},stop.Token);
                } else _=DirectDiscovery.AdvertiseAsync(name,()=>advertised,stop.Token,build,LauncherVersion);
                _=CheckSetupAsync();
                while (!stop.IsCancellationRequested)
                {
                    var socket=await listener.AcceptTcpClientAsync(stop.Token);
                    _=ServePeer(socket);
                }
            }
            else
            {
                IPAddress? ip;
                if (Internet) {
                    var build=InternetRooms.Build(identity);
                    var code=address.Length==0 ? null : InternetTransport.NormalizeCode(address);
                    SetStatus(code==null ? "Looking up the selected Internet lobby…" : "Looking up room code…");
                    var room=code==null ? InternetRooms.RequireCompatible(SelectedRoom,build) :
                        await InternetRooms.ByCode(InternetRooms.Shared,build,code,stop.Token);
                    if (code==null && room.Locked && Password.Length==0) throw new IOException("Enter the lobby password.");
                    internet=new InternetTransport(room.Certificate,code,password:room.Locked ? Password : "");
                    ip=await InternetRooms.Resolve(InternetRooms.Shared,room,stop.Token);
                } else if (!IPAddress.TryParse(address,out ip) || !LobbyConnection.IsPrivate(ip))
                    throw new IOException("Enter the host PC’s private LAN IPv4 address.");
                using var socket=new TcpClient(AddressFamily.InterNetwork);
                SetStatus(Internet ? "Connecting to the Internet host…" : "Connecting to "+ip+"…");
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                await socket.ConnectAsync(ip,Internet ? InternetRooms.Port : LobbyConnection.Port,timeout.Token);
                await ServePeer(socket);
            }
        }
        catch(Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or
            HttpRequestException or System.Text.Json.JsonException or System.Security.Cryptography.CryptographicException)
        { if (!disposed) SetStatus(ex.Message); }
        finally {
            listener?.Stop(); stop.Cancel(); internet?.Dispose(); Changed?.Invoke();
            if (listing!=null) await listing;
        }
    }

    async Task ServePeer(TcpClient socket)
    {
        int seat=-1;
        var initialRound=round;
        string? failure=null;
        using (socket)
        try
        {
            using var handshake=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            handshake.CancelAfter(TimeSpan.FromSeconds(10));
            using var link=internet==null ? new LobbyConnection(socket) : await internet.Open(socket,handshake.Token);
            handshake.CancelAfter(Timeout.Infinite);
            using (var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                await link.SendAsync(new("hello",identity),timeout.Token);
                var hello=await link.ReceiveAsync(timeout.Token);
                if (hello.Kind!="hello" || hello.Text!=identity) throw new IOException("All players need the same Direct multiplayer build.");
                await link.SendAsync(new("name",name,LiveEntry:LiveEntryEnabled),timeout.Token);
                var other=await link.ReceiveAsync(timeout.Token);
                if (other.Kind!="name" || !LobbyConnection.ValidText(other.Text,32)) throw new IOException("Invalid Direct player name.");
                if (IsHost)
                {
                    if (launching && initialRound==round && CanReview)
                    {
                        if (!await ReviewJoin(link,other.Text,timeout,other.LiveEntry) || initialRound!=round || !CanAdmit) return;
                        seat=checked(++nextSeat);
                        waiting=[..waiting,new Player(other.Text,85,Seat:seat)];
                        links.Add(seat,link);
                        // Queue the complete state before later progress or a reset can overtake it.
                        var welcome=Write(link,Snapshot(seat));
                        // An approved guest can arrive mid-attempt. Send the
                        // observer notice in wire order, never the game ticket.
                        var notice=entry==null ? Task.CompletedTask : Write(link,entry.Message("prepare"));
                        if (live!=null ? inviteToRace && other.LiveEntry : EntryProvider!=null) applicants.Add(seat);
                        await PublishWaiting();
                        await Task.WhenAll(welcome,notice);
                        if (initialRound==round) BeginNextEntry();
                    }
                    else if (!Accepting || initialRound!=null)
                    {
                        await link.SendAsync(new(launching ? "busy" : "full"),timeout.Token);
                        return;
                    }
                    else
                    {
                        seat=checked(++nextSeat);
                        Grid=Grid.ReplaceDrivers(Grid.Drivers.Append(new Player(other.Text,85,Seat:seat,Setup:null)));
                        firstCarRevision=Grid.Revision;
                        links.Add(seat,link);
                        Advertise();
                        // Queue the welcome before any parallel grid publications.
                        await link.SendAsync(new("welcome",Grid:Grid,Seat:seat),timeout.Token);
                        await Publish();
                        await Write(link,WarmupState());
                        ShowInArena(other.Text+" joined the lobby.");
                    }
                }
                else
                {
                    var initial=await link.ReceiveAsync(timeout.Token);
                    bool reviewed=initial.Kind=="review";
                    if (reviewed) initial=await AwaitReview(link,initial,timeout);
                    if (initial.Kind=="full") throw new IOException("This lobby is full.");
                    if (initial.Kind=="busy") throw new IOException("A race is in progress. Try again after the race.");
                    if (initial.Kind=="denied") throw new IOException("The host declined the request or the race changed. Try again later.");
                    if (!ValidGrid(initial.Grid) || initial.Grid!.Host.Name!=other.Text || initial.Seat<=0)
                        throw new IOException("Invalid initial Direct grid.");
                    if (reviewed && initial.Kind=="watch") RestoreSnapshot(initial);
                    else if (initial.Kind!="welcome" || !initial.Grid.Drivers.Any(p=>p.Seat==initial.Seat && p.Name==name))
                        throw new IOException("Invalid initial Direct grid.");
                    Grid=initial.Grid;
                    LocalSeat=initial.Seat;
                    seat=0;
                    links.Add(0,link);
                    if (!WaitingForNextRace)
                    {
                        _=CheckSetupAsync();
                        CheckContent();
                    }
                }
            }
            if (!launching) SetStatus(IsHost ? "Start when guests are ready, or use Force start to launch everyone." :
                "Choose your car and mark yourself ready. The host can start the race even if you’re not ready.");
            else if (!IsHost) SetStatus(inviteToRace ? "Host approved. Waiting for the other games…" :
                "Joined the lobby. Follow the race here and drive in the next race.");
            using var connected=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            _=Heartbeat(link,connected.Token);
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    using var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    deadline.CancelAfter(PeerTimeout);
                    var msg=await link.ReceiveAsync(deadline.Token);
                    deadline.CancelAfter(Timeout.Infinite);
                    if (msg.Kind!="pulse") await Receive(seat,msg);
                }
            }
            finally { connected.Cancel(); }
        }
        catch(Exception ex) when (ex is IOException or InvalidDataException or SocketException or OperationCanceledException or System.Text.Json.JsonException or ObjectDisposedException or ArgumentException or System.Security.Authentication.AuthenticationException)
        { failure=ex switch {
            OperationCanceledException => "Connection timed out.",
            EndOfStreamException => "Connection closed.",
            _ => ex.Message
        }; }
        finally
        {
            if (seat>=0 && links.Remove(seat) && !disposed)
            {
                if (IsHost) await GuestLeft(seat,failure);
                else
                {
                    CancelEntry();
                    progress.Clear();
                    gridConfirmed=false;
                    if (WorkerActive) race?.RequestExit("Lost connection to the host.");
                    DropArena("Lost connection to the host.");
                    round?.Cancel();
                    SetStatus("Lost connection to the host. "+failure);
                }
            }
            else if (!disposed && !launching && !Connected && failure!=null && !(IsHost && (Internet || failure=="Connection closed.")))
                SetStatus(Internet && failure=="Connection closed." ? "Host closed the connection. Refresh the list." : failure);
        }
    }

    // Keep the control connection alive independently of race traffic. A
    // blocked read (including a partial frame) still expires on its deadline.
    async Task Heartbeat(LobbyConnection link,CancellationToken cancel)
    {
        using var timer=new PeriodicTimer(PeerTimeout/4);
        try
        {
            while (await timer.WaitForNextTickAsync(cancel)) await Write(link,new("pulse"));
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) {}
    }

    public void RemoveGuest(int seat)
    {
        if (!CanConfigure || !links.TryGetValue(seat,out var link)) return;
        link.Dispose();
    }

    async Task GuestLeft(int seat,string? reason)
    {
        if (entry?.Grid.Drivers.Any(p=>p.Seat==seat)==true) WithdrawEntry();
        if (waiting.Any(p=>p.Seat==seat))
        {
            waiting=waiting.Where(p=>p.Seat!=seat).ToArray();
            applicants.Remove(seat);
            if (departingApplicant==seat)
            {
                departingApplicant=null;
                StartRetirement();
            }
            await PublishWaiting();
            BeginNextEntry();
            return;
        }
        var driver=Grid.Drivers.Single(p=>p.Seat==seat);
        lost.Add(seat);
        progress.Remove(seat);
        Chat?.Invoke(driver.Name+(reason=="Connection timed out." ? " timed out." : " left the lobby."));
        LeaveArena(seat);
        if (!launching)
        {
            Grid=Grid.ReplaceDrivers(Grid.Drivers.Where(p=>p.Seat!=seat));
            lost.Clear();
            firstCarRevision=Grid.Revision;
            SetStatus("Waiting for players.");
            await Publish();
        }
        else if (round==null)
        {
            if (links.Count==0) await CancelStart("Waiting for another driver.");
            else await PrepareConfirmed();
        }
        else
        {
            if (closed.Add(seat)) ShowFinishOrder();
            if (driving.Count<Grid.Drivers.Length) await FailRoundAsync(StartupDisconnect);
            else
            {
                var attempt=Guid.NewGuid();
                var sent=Broadcast(new("departed",Seat:seat,Revision:Grid.Revision,Entry:new(attempt,"retire")));
                RetireDriver(seat,attempt);
                await TryContinueRace();
                DriverDisconnected(driver.Name);
                await sent;
            }
            await Finish();
        }
    }

    void DriverDisconnected(string driver)
    {
        UpdateAdmission();
        CheckReturn();
        if (roundError==null) SetStatus(driver+" disconnected. Remaining drivers can finish or return.");
        else Changed?.Invoke();
    }

    readonly HashSet<int> lost=[], startupCrashes=[];
    readonly Dictionary<int,Player> parkedDrivers=new();
    static bool ValidGrid(Grid? g) => g is { Drivers.Length: >=2 and <=Grid.Limit } &&
        g.Revision>=0 && g.CarRevision>=0 && g.CarRevision<=g.Revision && Grid.ValidLaps(g.Laps) &&
        Grid.ValidSelection(g.Track,g.Layout) && g.Drivers.Length<=g.Capacity &&
        g.Drivers.All(d=>d!=null && d.Seat>=0 && LobbyConnection.ValidText(d.Name,32) && Grid.ValidCar(d.Car,d.CustomCar)) &&
        g.Host.Seat==0 && g.Drivers.Select(d=>d.Seat).Distinct().Count()==g.Drivers.Length;
    async Task Write(LobbyConnection link,LobbyMessage message)
    {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        deadline.CancelAfter(PeerTimeout);
        try { await link.SendAsync(message,deadline.Token); }
        catch(Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
        { link.Dispose(); }
    }
    Task Broadcast(LobbyMessage msg) => Task.WhenAll(links.Values.ToArray().Select(c=>Write(c,msg)));
    Task Send(LobbyMessage msg) => links.TryGetValue(0,out var host) ? Write(host,msg) : Task.CompletedTask;
    void SetStatus(string value) { Status=value; Changed?.Invoke(); }
    void LobbyOnly()
    {
        if (!Connected || launching) throw new IOException("The lobby is unavailable.");
    }
    void SelectionOnly()
    {
        if (IsHost && CanConfigure) return;
        LobbyOnly();
    }

    public Task RetrySetupAsync() => CanRetrySetup ? CheckSetupAsync() : Task.CompletedTask;
    async Task CheckSetupAsync()
    {
        SetupError=null;
        Changed?.Invoke();
        try
        {
            // A cancelled applicant was never part of the racing grid. Its
            // private game can still be closing when the host resets the room.
            await entryCleanup.WaitAsync(stop.Token);
            await Task.Run(()=>ValidateSetup(gameRoot,userRoot),stop.Token);
        }
        catch(Exception ex) { SetupError=ex.Message; }
        if (stop.IsCancellationRequested) return;
        if (IsHost) { Grid=Grid.Update(0,p=>p with {Setup=SetupError==null}); await Publish(); }
        else await Send(new("setup",Ready:SetupError==null));
        Changed?.Invoke();
    }

    public async Task SelectAsync(int car,int track,DirectCustomCar? customCar = null)
    {
        SelectionOnly();
        if (IsHost)
        {
            layoutCheck?.Cancel();
            await PublishSelection(Grid.Select(0,car,track,track==0 ? Grid.Layout : null,customCar));
        }
        else await Send(new("select",Car:car,Revision:Grid.Revision,CustomCar:customCar));
    }

    public async Task SelectLayoutAsync(int car,string id,DirectCustomCar? customCar = null)
    {
        SelectionOnly();
        if (!IsHost) throw new IOException("Only the host can select the track.");
        layoutCheck?.Cancel();
        using var check=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        layoutCheck=check;
        Changed?.Invoke();
        try
        {
            var layout=await Task.Run(()=>DirectLayout.Read(layoutRoot,id,check.Token,gameRoot),check.Token);
            check.Token.ThrowIfCancellationRequested();
            SelectionOnly();
            var updated=Grid.Select(0,car,0,layout,customCar);
            if (updated==Grid && Grid.Agreement==LayoutAgreement.Different)
                updated=Grid.ReplaceDrivers(Grid.Drivers);
            await PublishSelection(updated);
        }
        finally { if (layoutCheck==check) { layoutCheck=null; Changed?.Invoke(); } }
    }

    public Task SetLapsAsync(int laps)
    {
        SelectionOnly();
        if (!IsHost) throw new IOException("Only the host can set the laps.");
        return PublishSelection(Grid.SetLaps(laps));
    }

    public Task SetPlayerCollisionsAsync(bool enabled)
    {
        SelectionOnly();
        if (!IsHost) throw new IOException("Only the host can change player collisions.");
        if (Grid.PlayerCollisions==enabled) return Task.CompletedTask;
        return PublishSelection(Grid.ClearReady() with { PlayerCollisions=enabled, Revision=checked(Grid.Revision+1) });
    }

    public Task SetStationaryDqAsync(bool enabled)
    {
        SelectionOnly();
        if (!IsHost) throw new IOException("Only the host can change the standing-still rule.");
        if (Grid.StationaryDq==enabled) return Task.CompletedTask;
        return PublishSelection(Grid.ClearReady() with { StationaryDq=enabled, Revision=checked(Grid.Revision+1) });
    }

    void CheckContent()
    {
        if (!Connected || launching) return;
        if (!IsHost && Grid.Revision!=checkedLayoutRevision) _=CheckGuestLayout(Grid);
        if (checkedCarRevision!=Grid.CarRevision) _=CheckCars(Grid);
    }

    async Task CheckGuestLayout(Grid selection)
    {
        checkedLayoutRevision=selection.Revision;
        if (LocalPlayer.LayoutMatch==true && verifiedLayout==selection.Layout) return;
        layoutCheck?.Cancel();
        verifiedLayout=null;
        if (selection.Layout is not { } expected) return;
        using var check=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        layoutCheck=check;
        try
        {
            var local=await Task.Run(()=>DirectLayout.Read(layoutRoot,expected.Id,check.Token,gameRoot),check.Token);
            if (!check.IsCancellationRequested && local==expected) verifiedLayout=local;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or OperationCanceledException or System.Text.Json.JsonException) {}
        finally { if (layoutCheck==check) layoutCheck=null; }
        if (!check.IsCancellationRequested && Grid.Revision==selection.Revision)
            await Send(new("layout-check",Ready:verifiedLayout==expected,Revision:selection.Revision));
    }
    public async Task ReadyAsync(bool ready)
    {
        LobbyOnly();
        if (ready && !SetupReady) throw new IOException(SetupStatus);
        if (IsHost) { Grid=Grid.SetReady(0,ready,Grid.Revision); await Publish(); }
        else await Send(new("ready",Ready:ready,Revision:Grid.Revision));
    }
    async Task CheckCars(Grid selection)
    {
        checkedCarRevision=selection.CarRevision;
        carCheck?.Cancel();
        if (!selection.HasCustomCars) return;
        using var check=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        carCheck=check;
        bool match=false;
        try
        {
            match=await Task.Run(()=>selection.Drivers.Select(d=>d.CustomCar).OfType<DirectCustomCar>()
                .Distinct().All(c=>c.Matches(layoutRoot,gameRoot,check.Token)),check.Token);
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or OperationCanceledException or System.Text.Json.JsonException) {}
        finally { if (carCheck==check) carCheck=null; }
        if (check.IsCancellationRequested || Grid.CarRevision!=selection.CarRevision) return;
        if (IsHost) { Grid=Grid.Update(0,d=>d with { CarsMatch=match }); await Publish(); }
        else await Send(new("cars-checked",Ready:match,Revision:selection.CarRevision));
    }
    Task Publish()
    {
        Advertise();
        CheckContent();
        ConsiderArena();
        Changed?.Invoke();
        return Broadcast(new("grid",Grid:Grid));
    }
    Task PublishSelection(Grid updated)
    {
        if (updated.Track!=Grid.Track || updated.Layout!=Grid.Layout) firstCarRevision=updated.Revision;
        Grid=updated;
        return Publish();
    }
    public Task ChatAsync(string text)
    {
        text=text.Trim();
        if (!Connected || !LobbyConnection.ValidText(text,200)) throw new IOException("Enter a chat message of 1 to 200 characters.");
        return IsHost ? RelayChat(0,text) : Send(new("chat",text));
    }
    Task RelayChat(int seat,string text)
    {
        var driver=Members.Single(d=>d.Seat==seat);
        var line=driver.Name+": "+text;
        Chat?.Invoke(line);
        if (WorkerActive) race?.ShowChat(line);
        ShowInArena(line);
        return IsHost ? Broadcast(new("chat",text,Seat:seat)) : Task.CompletedTask;
    }

    public async Task StartAsync(bool force)
    {
        LobbyOnly();
        if (!SetupReady) throw new IOException(SetupStatus);
        if (CheckingLayout) throw new IOException("The selected layout is still being checked.");
        if (Grid.Layout!=null && Grid.Agreement!=LayoutAgreement.Matching)
            throw new IOException("All PCs need matching files for the selected custom layout.");
        if (!IsHost || !Grid.CanStart || (!force && !GuestsReady))
            throw new IOException("Only the host can start a valid grid. Wait for guests or choose Force start.");
        if (arena!=null || arenaTimer!=null || warming.Count>0)
        {
            if (raceWanted) return;
            await CloseArenaForRace();
            // The lobby stayed open meanwhile. Whoever was ready still is.
            await StartAsync(true);
            return;
        }
        int revision=Grid.Revision;
        // A guest may leave while the host's local launch prompt is open.
        endpoints=Internet ? [] : Grid.Drivers.Skip(1).Select(d=>links[d.Seat].Peer.ToString()).ToArray();
        if (!await ConfirmStart())
        {
            // A local confirmation error can include the host's private paths.
            if (launching && Grid.Revision==revision) await ResetHost("The host cancelled the start.",false,Status);
            return;
        }
        if (!launching || Grid.Revision!=revision) return;
        accepted.Add(0);
        liveRound=LiveEntryEnabled && DirectLiveEntry.Supports(Grid);
        _=WaitForConfirmation(revision);
        await Broadcast(new("start",Grid:Grid,Revision:revision,Addresses:endpoints));
    }
    async Task WaitForConfirmation(int revision)
    {
        try { await Task.Delay(ConfirmationTimeout,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (launching && Grid.Revision==revision && round==null)
            await CancelStart("Timed out waiting for all PCs to complete launch checks.");
    }

    // A guest may still have a local prompt open when another driver cancels.
    // Keep reading reset and disconnect messages while that prompt is outstanding.
    async Task ConfirmGuestStart(int revision)
    {
        bool ok=await ConfirmStart();
        if (!launching || Grid.Revision!=revision || !Connected || disposed) return;
        if (ok) accepted.Add(LocalSeat);
        await Send(new(ok ? "accepted" : "declined",Revision:revision,LiveEntry:LiveEntryEnabled));
    }

    async Task<bool> ConfirmStart()
    {
        int revision=Grid.Revision;
        launching=true;
        StopArenaDownload();
        Advertise();
        SetStatus("Checking launch settings on all PCs…");
        try
        {
            if (await confirmLocalLaunch().WaitAsync(ConfirmationTimeout,stop.Token) && Connected && !stop.IsCancellationRequested) return true;
            if (Grid.Revision==revision) SetStatus("Race start cancelled on this PC.");
        }
        catch (Exception ex)
        {
            if (Grid.Revision==revision && !stop.IsCancellationRequested)
                SetStatus(ex is TimeoutException ? "Launch checks timed out." : "Could not start this race: "+ex.Message);
        }
        return false;
    }
    Task CancelStart(string reason) => ResetHost(reason,false);

    public async Task ReturnAsync()
    {
        if (!CanRequestReturn) return;
        SetStatus(!Connected ? "Returning to the lobby…" :
            Grid.Drivers.Length==2 ? "Return requested. Waiting for the other player…" : "Waiting for the other drivers to return…");
        await Report(new("return"));
    }

    async Task Receive(int sender,LobbyMessage msg)
    {
        int seat=IsHost ? sender : msg.Seat;
        if (msg.Kind=="entry") { await ReceiveEntry(sender,msg); return; }
        if (msg.Kind=="warmup") { await ReceiveWarmup(sender,msg); return; }
        if (IsHost && waiting.Any(p=>p.Seat==sender) && msg.Kind!="chat")
            throw new IOException("Only drivers in the race can report race activity.");
        switch (msg.Kind)
        {
            case "waiting" when !IsHost && launching && round!=null && msg.Revision==Grid.Revision:
                if (!ValidWaiting(Grid,msg.Waiting,vacancies.Count) || WaitingForNextRace && !msg.Waiting!.Any(p=>p.Seat==LocalSeat && p.Name==name))
                    throw new IOException("Invalid waiting drivers.");
                waiting=msg.Waiting!;
                QueuedSeat=waiting.Any(p=>p.Seat==msg.QueuedSeat) ? msg.QueuedSeat : 0;
                Changed?.Invoke();
                return;
            case "progress":
                // Optional telemetry cannot change membership or start a round.
                // Only the host relays updates, including an echo to the sender.
                if (launching && round!=null && msg.Revision==Grid.Revision && msg.Seat==seat &&
                    msg.Track==Grid.Track && msg.Progress is { } lap &&
                    driving.TryGetValue(seat,out var receipt) && msg.Text==receipt)
                    await AcceptProgress(seat,lap);
                return;
            case "chat" when LobbyConnection.ValidText(msg.Text,200) && Members.Any(p=>p.Seat==seat):
                await RelayChat(seat,msg.Text); return;
            case "grid" when !IsHost && !launching && ValidGrid(msg.Grid) && msg.Grid!.Revision>=Grid.Revision &&
                msg.Grid.Drivers.Any(p=>p.Seat==LocalSeat && p.Name==name):
                Grid=msg.Grid; CheckContent(); Changed?.Invoke(); return;
            case "setup" when IsHost:
                if (!launching)
                {
                    Grid=Grid.Update(sender,d=>d with { Setup=msg.Ready,Ready=false });
                    await Publish();
                }
                return;
            case "select" when IsHost:
                if (!launching && msg.Revision>=firstCarRevision && msg.Revision<=Grid.Revision)
                    Grid=Grid.Select(sender,msg.Car,Grid.Track,Grid.Layout,msg.CustomCar);
                if (!launching) await Publish();
                return;
            case "ready" when IsHost:
                if (!launching && SetupReady) { Grid=Grid.SetReady(sender,msg.Ready,msg.Revision); await Publish(); }
                return;
            case "cars-checked" when IsHost:
                if (!launching && Grid.HasCustomCars && msg.Revision==Grid.CarRevision)
                {
                    Grid=Grid.Update(sender,p=>p with { CarsMatch=msg.Ready });
                    await Publish();
                }
                return;
            case "layout-check" when IsHost:
                if (!launching && Grid.Layout!=null && msg.Revision==Grid.Revision)
                {
                    Grid=Grid.Update(sender,p=>p with { LayoutMatch=msg.Ready });
                    await Publish();
                }
                return;
            case "start" when !IsHost && !launching && ValidGrid(msg.Grid) && msg.Grid==Grid && Grid.CanStart &&
                Grid.Layout==verifiedLayout && msg.Addresses?.Length==(Internet ? 0 : Grid.Drivers.Length-1) &&
                msg.Addresses.All(a=>IPAddress.TryParse(a,out var ip) && LobbyConnection.IsPrivate(ip)):
                endpoints=msg.Addresses;
                _=ConfirmGuestStart(Grid.Revision);
                return;
            case "reset" when !IsHost && !WorkerActive && ValidGrid(msg.Grid) && msg.Grid!.Revision>Grid.Revision &&
                msg.Grid.Drivers.Any(d=>d.Seat==LocalSeat && d.Name==name):
                Grid=msg.Grid;
                NextRace(roundError ?? msg.Text);
                return;
        }
        // A delayed acknowledgement must never affect a later start.
        if (msg.Revision<Grid.Revision) return;
        if (!launching || msg.Revision!=Grid.Revision) throw new IOException("Unexpected Direct lobby message.");
        switch (msg.Kind)
        {
            case "declined" when IsHost && round==null:
                await CancelStart(Grid.Drivers.Single(d=>d.Seat==sender).Name+" cancelled this race start."); return;
            case "accepted" when IsHost && round==null:
                if (accepted.Add(sender))
                {
                    liveRound &= msg.LiveEntry;
                    await PrepareConfirmed();
                }
                return;
            case "reduce-grid" when !IsHost && ValidGrid(msg.Grid) && CanReduceGrid(msg.Grid!,msg.Waiting ?? []):
                RestartGrid(msg.Grid,msg.Waiting); return;
            case "retry-grid" when !IsHost && CanRestartGrid():
                RestartGrid(); return;
            case "prepare" when !IsHost && round==null && accepted.Contains(LocalSeat):
                if (msg.LiveEntry && (!LiveEntryEnabled || !DirectLiveEntry.Supports(Grid)))
                    throw new IOException("This PC did not agree to mid-race driving.");
                liveRound=msg.LiveEntry;
                BeginPreparation(); return;
            case "prepared" when IsHost && round!=null && LobbyConnection.ValidText(msg.Text,128):
                await Prepared(sender,msg.Text); return;
            case "ticket" when !IsHost && race!=null && DirectRace.ValidTicket(msg.Text):
                if (roundError==null) race.Launch(msg.Text);
                return;
            case "departed" when !IsHost && round!=null && seat!=0 && seat!=LocalSeat &&
                                 Grid.Drivers.SingleOrDefault(p=>p.Seat==seat) is Player driver:
                // Only the host knows when a launcher disconnects. A regular
                // game exit keeps its seat for the next round.
                if (!lost.Add(seat)) return;
                progress.Remove(seat);
                if (closed.Add(seat)) ShowFinishOrder();
                Chat?.Invoke(driver.Name+" left the lobby.");
                DriverDisconnected(driver.Name);
                RetireDriver(seat,msg.Entry?.Attempt ?? Guid.Empty);
                return;
            case "closed" or "result" or "return" or "driving" when round!=null && Grid.Drivers.Any(p=>p.Seat==seat):
                await Record(seat,msg); return;
            case "error" when round!=null:
                await FailRoundAsync(msg.Text switch
                {
                    "registration" when !IsHost => RegistrationFailed,
                    "startup-disconnect" when !IsHost => StartupDisconnect,
                    _ => "Race failed on another PC. Check its lobby for details."
                },IsHost);
                return;
            default: throw new IOException("Unexpected Direct race message.");
        }
    }

    internal DirectLapProgress? LapFor(int seat) => progress.GetValueOrDefault(seat);

    LobbyMessage ProgressMessage(int seat,DirectLapProgress lap) =>
        new("progress",driving[seat],Track:Grid.Track,Revision:Grid.Revision,Seat:seat,Progress:lap);

    Task AcceptProgress(int seat,DirectLapProgress lap)
    {
        if (!gridConfirmed || roundError!=null || closed.Contains(seat) || lost.Contains(seat) ||
            results.Contains(seat) || !driving.TryGetValue(seat,out var receipt) ||
            !lap.Advances(LapFor(seat),receipt[0]-'0',Grid.RequiredLaps)) return Task.CompletedTask;
        // A reused ordinal alone cannot identify the driver. Bind the first
        // report to the crossing already confirmed for this admission.
        if (awaitingFirstLap is { } admission && admission.Seat==seat)
        {
            if (lap.FirstUs!=admission.FirstUs) return Task.CompletedTask;
            awaitingFirstLap=null;
        }
        // A newly completed lap invalidates the history being loaded.
        if (IsHost && entry!=null) WithdrawEntry();
        if (roundError!=null) return Task.CompletedTask;
        progress[seat]=lap;
        // Keep the shared start even if the host closes its game first.
        if (seat==0) hostOriginUs=lap.OriginUs;
        live?.Update(lap);
        var sent=IsHost ? Broadcast(ProgressMessage(seat,lap)) : Task.CompletedTask;
        BeginNextEntry();
        Changed?.Invoke();
        return sent;
    }

    Task ShareLap(DirectLapProgress lap)
    {
        if (roundError!=null || round==null || !Connected || closed.Contains(LocalSeat)) return Task.CompletedTask;
        // A fast PC can cross the start before the last grid receipt arrives.
        if (!gridConfirmed) { pendingLap=lap; return Task.CompletedTask; }
        if (lap.Ordinal!=driving[LocalSeat][0]-'0') return Task.CompletedTask;
        return IsHost ? AcceptProgress(LocalSeat,lap) : Send(ProgressMessage(LocalSeat,lap));
    }

    Task Report(LobbyMessage msg)
    {
        var report=msg with { Seat=LocalSeat,Revision=Grid.Revision };
        return IsHost ? Record(0,report) : Send(report);
    }
    async Task Record(int seat,LobbyMessage msg)
    {
        string driver=Grid.Drivers.Single(d=>d.Seat==seat).Name;
        bool added=msg.Kind switch {
            "driving"=>driving.TryAdd(seat,msg.Text is { Length:68 } ? msg.Text : ""),
            "closed"=>closed.Add(seat), "return"=>returned.Add(seat), "result"=>results.Add(seat), _=>false };
        if (!added) return;
        if (IsHost && entry?.Publish.Task.IsCompleted==true && msg.Kind!="driving")
        {
            if (msg.Kind=="closed" && seat==0) CancelEntry();
            else WithdrawEntry();
        }
        if (msg.Kind=="driving" && driving.Count==Grid.Drivers.Length)
        {
            gridConfirmed=DirectGridReceipt.Matches(driving.Values,Grid.Drivers.Length);
            if (gridConfirmed)
            {
                Chat?.Invoke($"All {driving.Count} games reported the same starting grid.");
                if (LiveEntryEnabled)
                    Chat?.Invoke(live!=null ? "Mid-race driving enabled. New drivers start with zero laps." :
                        "Guests can wait for the next race. Mid-race driving needs a two-lap stock Rallycross race and every driver’s opt-in before connecting.");
            }
            else
                Chat?.Invoke("Could not confirm the same starting grid on every PC. Save race logs after the race.");
        }
        // Only a guest's own abnormal exit before its first grid receipt can
        // move that guest to the waiting list. A normal close still vetoes a restart.
        if (msg.Kind=="closed" && msg.Startup==StartupExit.Crashed && msg.Seat==seat && seat>0 &&
            msg.ExitCode is not (null or 0) && Grid.Drivers.Length>2 && !driving.ContainsKey(seat) && !gridConfirmed)
        {
            startupCrashes.Add(seat);
            var notice=IsHost ? Broadcast(msg) : Task.CompletedTask;
            await FailRoundAsync($"{driver}’s game exited during startup with code 0x{msg.ExitCode:X8}.",false);
            await notice;
            await Finish();
            return;
        }
        if (msg.Kind=="closed" && roundError!=null && msg.Seat==seat && msg.ExitCode is null or 0 &&
            msg.Startup is StartupExit.SessionLost or StartupExit.Cancelled or StartupExit.Interrupted)
            restartVotes[seat]=msg.Startup;
        if (msg.Kind=="closed" && roundError==null)
        {
            progress.Remove(seat);
            finishOrders[seat]=new(msg.Order ?? "",msg.Departures ?? "",
                msg.Seat==seat ? msg.FinishTimesMs : null,msg.FinishDnfs ?? "");
            if (LobbyConnection.ValidText(msg.Text,200)) Chat?.Invoke(driver+" "+msg.Text);
            Chat?.Invoke(msg.ExitCode is null or 0 ? $"{driver} closed DiRT 2." : $"{driver}’s game exited with code 0x{msg.ExitCode:X8}.");
            if (seat!=LocalSeat && onTrack && WorkerActive) SetStatus(driver+" closed DiRT 2. Choose Return to lobby when you're ready.");
        }
        else if (msg.Kind=="return" && seat!=LocalSeat && onTrack && !returned.Contains(LocalSeat))
            SetStatus(Grid.Drivers.Length==2 ? "The other player wants to return. Choose Return to lobby when you're ready." : driver+" wants to return to the lobby.");
        // A confirmed game exit can arrive before the last grid receipt.
        // Never infer a native car from a seat number or a launcher timeout.
        if (msg.Kind is "closed" or "driving" && closed.Count>0 && roundError==null && WorkerActive &&
            race!=null && DirectGridReceipt.Matches(driving.Values,Grid.Drivers.Length))
        {
            foreach (int guest in closed)
                if (guest!=0 && guest!=LocalSeat && !lost.Contains(guest) && !results.Contains(guest) &&
                    finishOrders[guest].Order.Length==0)
                    DirectRace.SignalGameClosed(race.ExitChannel,driving[guest][0]);
        }
        if (msg.Kind=="closed") ShowFinishOrder();
        UpdateAdmission();
        Changed?.Invoke();
        var sent=IsHost ? Broadcast(msg with { Seat=seat,Startup=msg.Seat==seat?msg.Startup:StartupExit.None }) : Task.CompletedTask;
        if (msg.Kind=="closed") await TryContinueRace();
        if (msg.Kind=="driving" && gridConfirmed && pendingLap is { } lap)
        {
            pendingLap=null;
            await ShareLap(lap);
        }
        await sent;
        CheckReturn();
        await Finish();
    }
    void ShowFinishOrder()
    {
        int count=Grid.Drivers.Length;
        if (roundError!=null || closed.Count!=count) return;
        var reports=finishOrders.Values.Where(r=>r.Order.Length>0).ToArray();
        if (reports.Length==0) return;
        string order=reports[0].Order,departures=reports[0].Departures;
        // An absent finish report is only explained by a native disconnect
        // confirmed by every remaining game, using the original grid IDs.
        bool AccountedFor(Player driver)
        {
            int seat=driver.Seat;
            bool reported=finishOrders.TryGetValue(seat,out var report) && report.Order.Length>0;
            return departures.Contains(driving[seat][0]) ? !reported && !results.Contains(seat) : reported;
        }
        bool accounted=DirectGridReceipt.Matches(driving.Values,count) && Grid.Drivers.All(AccountedFor) &&
            reports.All(r=>r.Departures==departures);
        if (accounted && (!Grid.IsCircuit || reports.Any(r=>r.Order!=order)))
        {
            var active=finishOrders.Where(p=>p.Value.Order.Length>0).ToArray();
            var views=active.ToDictionary(p=>driving[p.Key][0],p=>p.Value);
            order=!Grid.IsCircuit ? DirectFinishReport.StageOrder(views) ?? ""
                : active.All(p=>results.Contains(p.Key)) ? DirectFinishReport.Reconcile(views) ?? "" : "";
        }
        string ids=order+departures;
        if (!accounted || order.Length==0 ||
            ids.Length>count || ids.Distinct().Count()!=ids.Length || ids.Any(c=>c<'1' || c-'0'>count))
        {
            string reason="The games did not report matching results.";
            if (reports.Any(r=>r.Departures!=departures))
                reason="The games disagree on who disconnected. Save race logs on each PC.";
            else if (reports.Any(r=>r.Order.Length!=reports[0].Order.Length))
                reason=$"The games reported different numbers of finishers ({reports.Min(r=>r.Order.Length)}–{reports.Max(r=>r.Order.Length)}). Save race logs on each PC.";
            Chat?.Invoke("Finish order unconfirmed. "+reason);
            return;
        }
        var names=Grid.Drivers.ToDictionary(p=>driving[p.Seat][0],p=>p.Name);
        Chat?.Invoke("Finish order — "+string.Join("   ",order.Select((id,i)=>$"{i+1}. {names[id]}")));
        if (departures.Length>0) Chat?.Invoke("Disconnected (DNF) — "+string.Join(", ",departures.Select(id=>names[id])));
    }

    void CheckReturn()
    {
        if (!WorkerActive) return;
        if (results.Contains(LocalSeat) && Grid.Drivers.All(p=>results.Contains(p.Seat) || closed.Contains(p.Seat)))
            race?.RequestReturn(result:true);
        else if (returned.Contains(LocalSeat) && Grid.Drivers.All(p=>returned.Contains(p.Seat) || closed.Contains(p.Seat)))
            race?.RequestReturn();
    }

    Task PrepareConfirmed()
    {
        if (!Grid.Drivers.All(p=>lost.Contains(p.Seat) || accepted.Contains(p.Seat))) return Task.CompletedTask;
        if (lost.Count>0) return StartRemaining();
        var sent=Broadcast(new("prepare",Revision:Grid.Revision,LiveEntry:liveRound));
        BeginPreparation();
        return sent;
    }

    void BeginPreparation()
    {
        if (Internet && IsHost)
            foreach (var (seat,link) in links) link.InRace=Grid.Drivers.Any(p=>p.Seat==seat);
        round=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        live?.Dispose();
        live=liveRound && DirectLiveEntry.Supports(Grid) ? new DirectLiveEntry(false) : null;
        var current=BindWorker();
        SetStatus("Preparing the private game copy…");
        if (IsHost) _=WaitForGrid(current,round.Token);
        _=ObserveRace(current,round.Token);
    }

    DirectRace BindWorker(DirectRace? attached=null)
    {
        var current=race=attached ?? CreateRace();
        current.Internet=internet;
        hostOriginUs=LapFor(0)?.OriginUs; // incoming drivers already have a snapshot
        if (attached==null) live?.Attach(current,Grid);
        current.CheckEntryRoster=EntryProvider?.LaunchClient==true;
        current.LayoutInstallRoot=layoutRoot;
        current.ConfigureVr=ConfigureLocalVr;
        current.RecordLapTelemetry=RecordLapTelemetry;
        if (ChatOverlay) current.SendChat=text=>Post(current,()=>Connected ? ChatAsync(text) : Task.CompletedTask);
        current.LocalIndex=Array.FindIndex(Grid.Drivers,p=>p.Seat==LocalSeat);
        if (attached==null) current.GuestAddresses=endpoints;
        current.LocalResultReady=()=>Post(current,()=>Report(new("result")));
        current.LapChanged=lap=>Post(current,()=>ShareLap(lap));
        WorkerActive=true;
        return current;
    }

    async Task WaitForGrid(DirectRace current,CancellationToken cancel)
    {
        try { await Task.Delay(LoadingTimeout,cancel); }
        catch (OperationCanceledException) { return; }
        if (race==current && driving.Count<Grid.Drivers.Length)
            await FailRoundAsync("Timed out waiting for the starting grid. Check the other PCs before retrying.");
    }

    async Task WaitForCleanup(DirectRace current)
    {
        try { await Task.Delay(CleanupTimeout,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (race!=current || roundError==null) return;
        // Never start over a local worker that still owns private game files.
        foreach (var (seat,link) in links.ToArray())
            if (!closed.Contains(seat) && Grid.Drivers.Any(d=>d.Seat==seat)) link.Dispose();
    }

    void Post(DirectRace current,Func<Task> callback) => ui.Post(async _ =>
    {
        if (disposed || race!=current || !WorkerActive || roundError!=null) return;
        try { await callback(); }
        catch(Exception ex) { await FailRoundAsync(ex.Message); }
    },null);

    async Task Prepared(int seat,string digest)
    {
        if (roundError!=null || !prepared.TryAdd(seat,digest)) return;
        if (prepared.Values.Distinct().Count()>1)
            await FailRoundAsync("The PCs prepared different race settings. Check the cars and layout on every PC.");
        else if (prepared.Count==Grid.Drivers.Length) race!.Launch("");
    }

    async Task ObserveRace(DirectRace current,CancellationToken cancel,Task<int?>? attached=null)
    {
        int? exitCode=null;
        var startup=StartupExit.None;
        try
        {
            if (attached!=null) exitCode=await attached.WaitAsync(cancel);
            else exitCode=await current.RunAsync(gameRoot,packageRoot,userRoot,IsHost,Grid,links.Values.First().Peer,
                s=>Post(current,()=>{ SetStatus(s); return Task.CompletedTask; }),
                ()=>Post(current,()=>{
                    SetStatus(IsHost ? "Game files ready. Waiting for the other drivers…" :
                        "Game files ready. Waiting for the host to open the LAN session…");
                    if (current.PreparedGrid==null) throw new IOException("The local race grid was not prepared.");
                    return IsHost ? Prepared(0,current.PreparedGrid) : Send(new("prepared",current.PreparedGrid,Revision:Grid.Revision));
                }),
                ticket=>Post(current,()=>{
                    if (EntryProvider?.LaunchClient==true) entryTicket=ticket;
                    var message=new LobbyMessage("ticket",ticket,Revision:Grid.Revision);
                    return Task.WhenAll(links.Where(p=>!waiting.Any(w=>w.Seat==p.Key)).ToArray()
                        .Select(p=>Write(p.Value,message)));
                }),cancel,()=>Post(current,()=>{
                    onTrack=true;
                    SetStatus("Race started. Quit DiRT 2 at any time to return to this room.");
                    CheckReturn();
                    return Report(new("driving",current.GridReceipt));
                }));
            if (exitCode==0 && cancel.IsCancellationRequested && current.Startup==StartupExit.Interrupted)
                startup=StartupExit.Interrupted;
        }
        catch(DirectRace.StartupCrash crash) when (!IsHost && attached==null && Grid.Drivers.Length>2 && crash.ExitCode!=0)
        {
            // RunAsync has unwound private file cleanup. Wait for the host to
            // confirm the smaller grid before changing lobby membership.
            exitCode=crash.ExitCode;
            startup=StartupExit.Crashed;
        }
        catch(Exception ex)
        {
            // A cleanup error must veto a retry, even after a confirmed session loss.
            if (ex is DirectRace.StartupAbort || (ex is OperationCanceledException && cancel.IsCancellationRequested))
                startup=current.Startup;
            if (!stop.IsCancellationRequested) await FailRoundAsync(ex.Message);
        }
        finally
        {
            if (current.RunDirectory!=null) { previousRunDirectory=current.RunDirectory; raceLogs=true; }
            WorkerActive=false;
            Changed?.Invoke();
        }
        if (stop.IsCancellationRequested || disposed) return;
        if (!IsHost && entry?.Withdrawn!=null) CancelEntry();
        if (current.RunDirectory!=null || roundError==null) LocalGameClosed?.Invoke();
        if (roundError==null) SetStatus("Game closed. Waiting for the other drivers…");
        // Keep each driver's own crossings, measured from the same circuit green.
        int offset=Grid.IsCircuit && gridConfirmed ? LapFor(LocalSeat)?.OffsetMs(hostOriginUs) ?? 0 : 0;
        var summary=current.Progress.SawSample ? current.Progress.Local.Summary("",offset).Trim() : "";
        var finish=current.Progress.FinishReport(current.GridReceipt,current.InitialGrid,offset);
        await Report(new("closed",summary,ExitCode:exitCode,Order:finish.Order,
            Departures:finish.Departures,FinishTimesMs:finish.TimesMs,FinishDnfs:finish.Dnfs,Startup:startup));
    }
    async Task FailRoundAsync(string reason,bool notify=true)
    {
        if (roundError!=null) return;
        if (entry?.Publish.Task.IsCompleted==true) reason=RegistrationFailed;
        roundError=reason;
        CancelEntry();
        UpdateAdmission();
        gridConfirmed=false; pendingLap=null; awaitingFirstLap=null; progress.Clear();
        SetStatus(reason);
        Chat?.Invoke(reason);
        var code=reason switch
        {
            RegistrationFailed => "registration",
            StartupDisconnect when IsHost => "startup-disconnect",
            _ => ""
        };
        var sent=notify ? Broadcast(new("error",code,Revision:Grid.Revision)) : Task.CompletedTask;
        if (race!=null)
        {
            if (IsHost) _=WaitForCleanup(race);
            if (WorkerActive) race.RequestExit("Race start cancelled.");
        }
        round?.Cancel();
        await sent;
    }

    // The TCP lobby, approvals and settings survive one lost native session.
    // Wait for every PC to release its game files before issuing a fresh ticket.
    bool CanRestartGrid() => !restarted && restartVotes.ContainsValue(StartupExit.SessionLost) &&
        !restartVotes.ContainsValue(StartupExit.Interrupted) && roundError!=null && !WorkerActive &&
        round!=null && !disposed && !stop.IsCancellationRequested && !onTrack && driving.Count==0 && returned.Count==0 && results.Count==0 &&
        lost.Count==0 && waiting.Length==0 && Grid.Drivers.Length>2 &&
        Grid.Drivers.All(p=>closed.Contains(p.Seat) && restartVotes.ContainsKey(p.Seat));

    // The host can only remove seats from the approved grid, never change a
    // car, reorder drivers or substitute another endpoint under an old approval.
    bool CanReduceGrid(Grid next,Player[] parked)
    {
        if (disposed || stop.IsCancellationRequested || WorkerActive || !accepted.Contains(LocalSeat) ||
            !next.CanStart || next.Drivers.Length>=Grid.Drivers.Length ||
            !ValidWaiting(next,parked,0) || !waiting.All(parked.Contains) ||
            parked.Except(waiting).Any(w=>!startupCrashes.Contains(w.Seat) ||
                !Grid.Drivers.Any(p=>p.Seat==w.Seat && p.Name==w.Name)) ||
            !(next.Drivers.Contains(LocalPlayer) || parked.Any(w=>w.Seat==LocalSeat)) ||
            next!=(Grid with { Revision=checked(Grid.Revision+1),
                Drivers=Grid.Drivers.Where(p=>next.Drivers.Contains(p)).ToArray() })) return false;
        return round==null || (roundError!=null && driving.Count<Grid.Drivers.Length && !gridConfirmed &&
            returned.Count==0 && results.Count==0 &&
            next.Drivers.All(p=>closed.Contains(p.Seat) && restartVotes.ContainsKey(p.Seat)));
    }

    Task StartRemaining()
    {
        var next=Grid with { Revision=checked(Grid.Revision+1),
            Drivers=Grid.Drivers.Where(p=>!lost.Contains(p.Seat) && !startupCrashes.Contains(p.Seat)).ToArray() };
        var parked=waiting.Concat(Grid.Drivers.Where(p=>startupCrashes.Contains(p.Seat) && !lost.Contains(p.Seat))
            .Select(p=>new Player(p.Name,85,Seat:p.Seat))).ToArray();
        if (!CanReduceGrid(next,parked))
            return ResetHost("Race start cancelled. Check the remaining drivers before starting again.",roundError!=null);
        foreach (var p in Grid.Drivers.Where(p=>startupCrashes.Contains(p.Seat))) parkedDrivers[p.Seat]=p;
        var sent=Broadcast(new("reduce-grid",Grid:next,Revision:Grid.Revision,Waiting:parked));
        RestartGrid(next,parked);
        return sent;
    }

    void RestartGrid(Grid? reduced=null,Player[]? parked=null)
    {
        liveRound=false;
        live?.Dispose(); live=null;
        if (reduced!=null)
        {
            endpoints=endpoints.Where((_,i)=>reduced.Drivers.Contains(Grid.Drivers[i+1])).ToArray();
            Grid=reduced;
            waiting=parked ?? [];
            startupCrashes.Clear();
            lost.Clear(); driving.Clear(); finishOrders.Clear(); onTrack=false;
            Chat?.Invoke($"Starting with the {Grid.Drivers.Length} remaining drivers.");
        }
        else
        {
            restarted=true;
            Grid=Grid with { Revision=checked(Grid.Revision+1) };
            Chat?.Invoke("The games lost contact before the start. Retrying once with the same drivers.");
        }
        round?.Dispose(); round=null; roundError=null; entryTicket=null;
        closed.Clear(); prepared.Clear(); restartVotes.Clear();
        if (WaitingForNextRace)
        {
            race=null;
            round=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            SetStatus("Your game exited during startup. You’re still in the lobby for the next race.");
        }
        else BeginPreparation();
    }

    Task Finish()
    {
        if (!IsHost || round==null || resetting || !Grid.Drivers.All(d=>closed.Contains(d.Seat))) return Task.CompletedTask;
        if ((lost.Count>0 || startupCrashes.Count>0) && roundError!=null && driving.Count<Grid.Drivers.Length) return StartRemaining();
        if (CanRestartGrid())
        {
            var sent=Broadcast(new("retry-grid",Revision:Grid.Revision));
            RestartGrid();
            return sent;
        }
        return ResetHost("All drivers returned. Choose cars for the next race.",roundError!=null);
    }

    async Task ResetHost(string reason,bool recheck,string? localReason=null)
    {
        resetting=true;
        Grid=Grid.ReplaceDrivers(Members.Where(p=>!lost.Contains(p.Seat))
            .Select(p=>parkedDrivers.GetValueOrDefault(p.Seat,p))
            .Select(p=>recheck ? p with { Setup=null } : p));
        firstCarRevision=Grid.Revision;
        var sent=Broadcast(new("reset",reason,Grid:Grid));
        NextRace(roundError ?? localReason ?? reason);
        await sent;
    }
    void NextRace(string reason)
    {
        if (Internet) foreach (var link in links.Values) link.InRace=false;
        CancelEntry();
        live?.Dispose(); live=null;
        liveRound=inviteToRace=wantsToDrive=false;
        entryTicket=null;
        appended=null; vacancies.Clear(); retirements.Clear(); applicants.Clear();
        QueuedSeat=0;
        retiredEntry=false; departingApplicant=null;
        round?.Cancel(); round?.Dispose(); round=null; roundError=null; race=null;
        launching=resetting=onTrack=false;
        waiting=[];
        request?.TrySetResult(false);
        gridConfirmed=false; pendingLap=null; awaitingFirstLap=null; progress.Clear();
        restartVotes.Clear(); restarted=false;
        startupCrashes.Clear(); parkedDrivers.Clear();
        accepted.Clear(); prepared.Clear(); driving.Clear(); finishOrders.Clear(); closed.Clear(); returned.Clear(); results.Clear(); lost.Clear();
        if (LocalPlayer.Setup==null) _=CheckSetupAsync();
        Advertise(); CheckContent();
        SetStatus(reason);
    }
    public void Dispose()
    {
        disposed=true;
        CancelEntry();
        DropArena("The lobby closed.");
        live?.Dispose(); live=null;
        stop.Cancel(); listener?.Stop();
        foreach (var link in links.Values.ToArray()) link.Dispose();
    }
}
