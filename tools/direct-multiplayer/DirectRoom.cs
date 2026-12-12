using System.Net;
using System.Net.Sockets;

namespace DiRT2VR.Multiplayer;

// All membership and round state belongs to the launcher UI thread. A seat is
// assigned once per connection and never reused for a replacement driver.
public sealed class DirectRoom : IDisposable
{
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
    readonly Dictionary<int,string> prepared = new(), driving = new(), finishOrders = new();
    TcpListener? listener;
    volatile Grid? advertised;
    CancellationTokenSource? layoutCheck,carCheck,round;
    DirectRace? race;
    string? previousRunDirectory,roundError;
    bool launching,resetting,onTrack,disposed;
    int nextSeat,firstCarRevision,checkedCarRevision=-1,checkedLayoutRevision=-1;
    DirectLayout? verifiedLayout;
    string[] endpoints=[];
    public int LocalSeat { get; private set; }
    public Player LocalPlayer => Grid.Drivers.Single(p=>p.Seat==LocalSeat);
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
    public bool CanRequestReturn => Connected && onTrack && WorkerActive && !returned.Contains(LocalSeat);
    public Grid Grid { get; private set; }
    public bool IsHost { get; }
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
        if (driving.ContainsKey(seat)) return "On track";
        return round==null ? "Confirming" : "Starting";
    }
    public string? LastRunDirectory => race?.RunDirectory ?? previousRunDirectory;
    public string Status { get; private set; } = "";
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

    bool Accepting => CanConfigure && Grid.Drivers.Length<Grid.Capacity;
    // Keep one discovery socket for the lifetime of the host. A null snapshot
    // hides the room while racing or full, without a port rebind on a quick rejoin.
    void Advertise() => advertised=Accepting ? Grid : null;

    public async Task OpenAsync(string address)
    {
        try
        {
            if (IsHost)
            {
                listener=new(IPAddress.Any,LobbyConnection.Port);
                listener.Start(Grid.Limit);
                SetStatus("Waiting for players. Host IP: "+string.Join(", ",Dns.GetHostAddresses(Dns.GetHostName()).Where(LobbyConnection.IsPrivate)));
                Advertise();
                _=DirectDiscovery.AdvertiseAsync(name,()=>advertised,stop.Token);
                _=CheckSetupAsync();
                while (!stop.IsCancellationRequested)
                {
                    var socket=await listener.AcceptTcpClientAsync(stop.Token);
                    _=ServePeer(socket);
                }
            }
            else
            {
                if (!IPAddress.TryParse(address,out var ip) || !LobbyConnection.IsPrivate(ip))
                    throw new IOException("Enter the host PC’s private LAN IPv4 address.");
                using var socket=new TcpClient(AddressFamily.InterNetwork);
                SetStatus("Connecting to "+ip+"…");
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                await socket.ConnectAsync(ip,LobbyConnection.Port,timeout.Token);
                await ServePeer(socket);
            }
        }
        catch(Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
        { if (!disposed) SetStatus(ex.Message); }
        finally { listener?.Stop(); stop.Cancel(); Changed?.Invoke(); }
    }

    async Task ServePeer(TcpClient socket)
    {
        int seat=-1;
        string? failure=null;
        using (socket)
        try
        {
            using var link=new LobbyConnection(socket);
            using (var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                await link.SendAsync(new("hello",identity),timeout.Token);
                var hello=await link.ReceiveAsync(timeout.Token);
                if (hello.Kind!="hello" || hello.Text!=identity) throw new IOException("All players need the same Direct multiplayer build.");
                await link.SendAsync(new("name",name),timeout.Token);
                var other=await link.ReceiveAsync(timeout.Token);
                if (other.Kind!="name" || !LobbyConnection.ValidText(other.Text,32)) throw new IOException("Invalid Direct player name.");
                if (IsHost)
                {
                    if (!Accepting)
                    {
                        await link.SendAsync(new(launching ? "busy" : "full"),timeout.Token);
                        return;
                    }
                    seat=checked(++nextSeat);
                    Grid=Grid.ReplaceDrivers(Grid.Drivers.Append(new Player(other.Text,85,Seat:seat,Setup:null)));
                    firstCarRevision=Grid.Revision;
                    links.Add(seat,link);
                    Advertise();
                    // Queue the welcome before any parallel grid publications.
                    await link.SendAsync(new("welcome",Grid:Grid,Seat:seat),timeout.Token);
                    await Publish();
                }
                else
                {
                    var initial=await link.ReceiveAsync(timeout.Token);
                    if (initial.Kind=="full") throw new IOException("This lobby is full.");
                    if (initial.Kind=="busy") throw new IOException("A race is in progress. Try again after the race.");
                    if (initial.Kind!="welcome" || !ValidGrid(initial.Grid) || initial.Grid!.Host.Name!=other.Text ||
                        initial.Seat<=0 || !initial.Grid.Drivers.Any(p=>p.Seat==initial.Seat && p.Name==name))
                        throw new IOException("Invalid initial Direct grid.");
                    Grid=initial.Grid;
                    LocalSeat=initial.Seat;
                    seat=0;
                    links.Add(0,link);
                    _=CheckSetupAsync();
                    CheckContent();
                }
            }
            SetStatus("Lobby open. Choose your cars and mark yourselves ready.");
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
        catch(Exception ex) when (ex is IOException or InvalidDataException or SocketException or OperationCanceledException or System.Text.Json.JsonException or ObjectDisposedException or ArgumentException)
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
                    if (WorkerActive) race?.RequestExit("Lost connection to the host.");
                    round?.Cancel();
                    SetStatus("Lost connection to the host. "+failure);
                }
            }
            else if (!disposed && !Connected && failure!=null) SetStatus(failure);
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
        var driver=Grid.Drivers.Single(p=>p.Seat==seat);
        lost.Add(seat);
        Chat?.Invoke(driver.Name+(reason=="Connection timed out." ? " timed out." : " left the lobby."));
        if (!launching)
        {
            Grid=Grid.ReplaceDrivers(Grid.Drivers.Where(p=>p.Seat!=seat));
            lost.Clear();
            firstCarRevision=Grid.Revision;
            SetStatus("Waiting for players.");
            await Publish();
        }
        else if (round==null) await CancelStart("A driver left before the start.");
        else
        {
            closed.Add(seat);
            if (driving.Count<Grid.Drivers.Length) await FailRoundAsync("A driver disconnected during race preparation.");
            else
            {
                await Broadcast(new("closed",Seat:seat,Revision:Grid.Revision));
                CheckReturn();
                SetStatus(driver.Name+" disconnected. Remaining drivers can finish or return.");
            }
            await Finish();
        }
    }

    readonly HashSet<int> lost=[];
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
        try { await Task.Run(()=>ValidateSetup(gameRoot,userRoot),stop.Token); }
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
        var driver=Grid.Drivers.Single(d=>d.Seat==seat);
        var line=driver.Name+": "+text;
        Chat?.Invoke(line);
        if (WorkerActive) race?.ShowChat(line);
        return IsHost ? Broadcast(new("chat",text,Seat:seat)) : Task.CompletedTask;
    }

    public async Task StartAsync(bool force)
    {
        LobbyOnly();
        if (!SetupReady) throw new IOException(SetupStatus);
        if (CheckingLayout) throw new IOException("The selected layout is still being checked.");
        if (Grid.Layout!=null && Grid.Agreement!=LayoutAgreement.Matching)
            throw new IOException("All PCs need matching files for the selected custom layout.");
        if (!IsHost || !Grid.CanStart || (!force && !Grid.AllReady))
            throw new IOException("Only the host can start a valid grid. Ready up or choose Force start.");
        int revision=Grid.Revision;
        if (!await ConfirmStart())
        {
            // A local confirmation error can include the host's private paths.
            if (launching && Grid.Revision==revision) await ResetHost("The host cancelled the start.",false,Status);
            return;
        }
        if (!launching || Grid.Revision!=revision) return;
        accepted.Add(0);
        endpoints=Grid.Drivers.Skip(1).Select(d=>links[d.Seat].Peer.ToString()).ToArray();
        _=WaitForConfirmation(revision);
        await Broadcast(new("start",Grid:Grid,Revision:revision,Addresses:endpoints));
    }
    async Task WaitForConfirmation(int revision)
    {
        try { await Task.Delay(ConfirmationTimeout,stop.Token); }
        catch (OperationCanceledException) { return; }
        if (launching && Grid.Revision==revision && round==null)
            await CancelStart("Timed out waiting for all drivers to confirm.");
    }

    // A guest may still have a local prompt open when another driver cancels.
    // Keep reading reset and disconnect messages while that prompt is outstanding.
    async Task ConfirmGuestStart(int revision)
    {
        bool ok=await ConfirmStart();
        if (!launching || Grid.Revision!=revision || !Connected || disposed) return;
        if (ok) accepted.Add(LocalSeat);
        await Send(new(ok ? "accepted" : "declined",Revision:revision));
    }

    async Task<bool> ConfirmStart()
    {
        int revision=Grid.Revision;
        launching=true;
        Advertise();
        SetStatus("Waiting for all drivers to confirm…");
        try
        {
            if (await confirmLocalLaunch().WaitAsync(ConfirmationTimeout,stop.Token) && Connected && !stop.IsCancellationRequested) return true;
            if (Grid.Revision==revision) SetStatus("Race start cancelled on this PC.");
        }
        catch (Exception ex)
        {
            if (Grid.Revision==revision && !stop.IsCancellationRequested)
                SetStatus(ex is TimeoutException ? "Race confirmation timed out." : "Could not confirm this race start: "+ex.Message);
        }
        return false;
    }
    Task CancelStart(string reason) => ResetHost(reason,false);

    public async Task ReturnAsync()
    {
        if (!CanRequestReturn) return;
        SetStatus(Grid.Drivers.Length==2 ? "Return requested. Waiting for the other player…" : "Waiting for the other drivers to return…");
        await Report(new("return"));
    }

    async Task Receive(int sender,LobbyMessage msg)
    {
        int seat=IsHost ? sender : msg.Seat;
        switch (msg.Kind)
        {
            case "chat" when LobbyConnection.ValidText(msg.Text,200) && Grid.Drivers.Any(p=>p.Seat==seat):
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
                Grid.Layout==verifiedLayout && msg.Addresses?.Length==Grid.Drivers.Length-1 &&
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
                if (accepted.Add(sender) && accepted.Count==Grid.Drivers.Length)
                {
                    var sent=Broadcast(new("prepare",Revision:Grid.Revision));
                    BeginPreparation();
                    await sent;
                }
                return;
            case "prepare" when !IsHost && round==null && accepted.Contains(LocalSeat):
                BeginPreparation(); return;
            case "prepared" when IsHost && round!=null && LobbyConnection.ValidText(msg.Text,128):
                await Prepared(sender,msg.Text); return;
            case "ticket" when !IsHost && race!=null && DirectRace.ValidTicket(msg.Text):
                if (roundError==null) race.Launch(msg.Text);
                return;
            case "closed" or "result" or "return" or "driving" when round!=null && Grid.Drivers.Any(p=>p.Seat==seat):
                await Record(seat,msg); return;
            case "error" when round!=null:
                await FailRoundAsync("Race failed on another PC. Check its lobby for details.",IsHost); return;
            default: throw new IOException("Unexpected Direct race message.");
        }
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
        if (msg.Kind=="driving" && driving.Count==Grid.Drivers.Length)
        {
            if (DirectGridReceipt.Matches(driving.Values,Grid.Drivers.Length))
                Chat?.Invoke($"All {driving.Count} games reported the same starting grid.");
            else
                Chat?.Invoke("Could not confirm the same starting grid on every PC. Save race logs after the race.");
        }
        if (msg.Kind=="closed" && roundError==null)
        {
            finishOrders[seat]=msg.Order is {Length:>=1 and <=Grid.Limit} ? msg.Order : "";
            if (Grid.Drivers.Length>2 && LobbyConnection.ValidText(msg.Text,200)) Chat?.Invoke(driver+" "+msg.Text);
            Chat?.Invoke(msg.ExitCode is null or 0 ? $"{driver} closed DiRT 2." : $"{driver}’s game exited with code 0x{msg.ExitCode:X8}.");
            if (seat!=LocalSeat && onTrack && WorkerActive) SetStatus(driver+" closed DiRT 2. Choose Return to lobby when you're ready.");
        }
        else if (msg.Kind=="return" && seat!=LocalSeat && onTrack && !returned.Contains(LocalSeat))
            SetStatus(Grid.Drivers.Length==2 ? "The other player wants to return. Choose Return to lobby when you're ready." : driver+" wants to return to the lobby.");
        if (msg.Kind=="closed" && closed.Count==Grid.Drivers.Length && roundError==null)
            ShowFinishOrder();
        Changed?.Invoke();
        if (IsHost) await Broadcast(msg with { Seat=seat });
        CheckReturn();
        await Finish();
    }
    void ShowFinishOrder()
    {
        if (finishOrders.Values.All(string.IsNullOrEmpty)) return;
        int count=Grid.Drivers.Length;
        var order=finishOrders.Values.First();
        if (finishOrders.Count!=count || order.Length==0 || order.Distinct().Count()!=order.Length ||
            order.Any(c=>c<'1' || c-'0'>count) || finishOrders.Values.Any(value=>value!=order) ||
            !DirectGridReceipt.Matches(driving.Values,count))
        {
            Chat?.Invoke("Finish order unconfirmed. The games did not report matching results.");
            return;
        }
        var names=Grid.Drivers.ToDictionary(p=>driving[p.Seat][0],p=>p.Name);
        Chat?.Invoke("Finish order — "+string.Join("   ",order.Select((id,i)=>$"{i+1}. {names[id]}")));
    }

    void CheckReturn()
    {
        if (!WorkerActive) return;
        if (results.Contains(LocalSeat) && Grid.Drivers.All(p=>results.Contains(p.Seat) || closed.Contains(p.Seat)))
            race?.RequestReturn(result:true);
        else if (returned.Contains(LocalSeat) && Grid.Drivers.All(p=>returned.Contains(p.Seat) || closed.Contains(p.Seat)))
            race?.RequestReturn();
    }

    void BeginPreparation()
    {
        round=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        var current=race=CreateRace();
        current.LayoutInstallRoot=layoutRoot;
        current.ConfigureVr=ConfigureLocalVr;
        current.RecordLapTelemetry=RecordLapTelemetry;
        if (ChatOverlay) current.SendChat=text=>Post(current,()=>Connected ? ChatAsync(text) : Task.CompletedTask);
        current.LocalIndex=Array.FindIndex(Grid.Drivers,p=>p.Seat==LocalSeat);
        current.GuestAddresses=endpoints;
        current.LocalResultReady=()=>Post(current,()=>Report(new("result")));
        WorkerActive=true;
        SetStatus("Preparing the private game copy…");
        if (IsHost) _=WaitForGrid(current,round.Token);
        _=ObserveRace(current,round.Token);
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
            if (!closed.Contains(seat)) link.Dispose();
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

    async Task ObserveRace(DirectRace current,CancellationToken cancel)
    {
        int? exitCode=null;
        try
        {
            exitCode=await current.RunAsync(gameRoot,packageRoot,userRoot,IsHost,Grid,links.Values.First().Peer,
                s=>Post(current,()=>{ SetStatus(s); return Task.CompletedTask; }),
                ()=>Post(current,()=>{
                    SetStatus("Game files ready. Waiting for the other drivers…");
                    if (current.PreparedGrid==null) throw new IOException("The local race grid was not prepared.");
                    return IsHost ? Prepared(0,current.PreparedGrid) : Send(new("prepared",current.PreparedGrid,Revision:Grid.Revision));
                }),
                ticket=>Post(current,()=>Broadcast(new("ticket",ticket,Revision:Grid.Revision))),cancel,()=>Post(current,()=>{
                    onTrack=true;
                    SetStatus("Race started. Quit DiRT 2 at any time to return to this room.");
                    CheckReturn();
                    return Report(new("driving",current.GridReceipt));
                }));
        }
        catch(Exception ex)
        {
            if (!stop.IsCancellationRequested) await FailRoundAsync(ex.Message);
        }
        finally
        {
            if (current.RunDirectory!=null) previousRunDirectory=current.RunDirectory;
            WorkerActive=false;
            Changed?.Invoke();
        }
        if (stop.IsCancellationRequested || disposed) return;
        if (current.RunDirectory!=null || roundError==null) LocalGameClosed?.Invoke();
        if (roundError==null)
        {
            if (current.Progress.SawSample && Grid.Drivers.Length==2)
            {
                var progress=current.Progress;
                Chat?.Invoke(progress.Local.Summary(name));
                Chat?.Invoke(progress.Peer.Summary(Grid.Drivers.Single(p=>p.Seat!=LocalSeat).Name));
            }
            SetStatus("Game closed. Waiting for the other drivers…");
        }
        var summary=current.Progress.SawSample && Grid.Drivers.Length>2 ? current.Progress.Local.Summary("").Trim() : "";
        await Report(new("closed",summary,ExitCode:exitCode,Order:current.Progress.ConfirmedOrder(current.GridReceipt)));
    }
    async Task FailRoundAsync(string reason,bool notify=true)
    {
        if (roundError!=null) return;
        roundError=reason;
        SetStatus(reason);
        Chat?.Invoke(reason);
        var sent=notify ? Broadcast(new("error",Revision:Grid.Revision)) : Task.CompletedTask;
        if (race!=null)
        {
            if (IsHost) _=WaitForCleanup(race);
            if (WorkerActive) race.RequestExit("Race start cancelled.");
        }
        round?.Cancel();
        await sent;
    }

    Task Finish()
    {
        if (!IsHost || round==null || resetting || !Grid.Drivers.All(d=>closed.Contains(d.Seat))) return Task.CompletedTask;
        return ResetHost("All drivers returned. Choose cars for the next race.",roundError!=null);
    }

    async Task ResetHost(string reason,bool recheck,string? localReason=null)
    {
        resetting=true;
        Grid=Grid.ReplaceDrivers(Grid.Drivers.Where(p=>!lost.Contains(p.Seat))
            .Select(p=>recheck ? p with { Setup=null } : p));
        firstCarRevision=Grid.Revision;
        var sent=Broadcast(new("reset",reason,Grid:Grid));
        NextRace(roundError ?? localReason ?? reason);
        await sent;
    }
    void NextRace(string reason)
    {
        round?.Cancel(); round?.Dispose(); round=null; roundError=null; race=null;
        launching=resetting=onTrack=false;
        accepted.Clear(); prepared.Clear(); driving.Clear(); finishOrders.Clear(); closed.Clear(); returned.Clear(); results.Clear(); lost.Clear();
        if (LocalPlayer.Setup==null) _=CheckSetupAsync();
        Advertise(); CheckContent();
        SetStatus(reason);
    }
    public void Dispose()
    {
        disposed=true;
        stop.Cancel(); listener?.Stop();
        foreach (var link in links.Values.ToArray()) link.Dispose();
    }
}
