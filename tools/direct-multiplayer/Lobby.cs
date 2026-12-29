using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace DiRT2VR.Multiplayer;

using System.Text.Json.Serialization;

public sealed record Player(string Name, int Car, bool Ready = false, DirectCustomCar? CustomCar = null,
    int Seat = 0, bool? Setup = true, bool? CarsMatch = null, bool? LayoutMatch = null);

public enum LayoutAgreement { Pending, Matching, Different }

[method: JsonConstructor]
public sealed record Grid(int Track, Player[] Drivers, int Revision, DirectLayout? Layout, int Laps, int CarRevision)
{
    public const int Limit = 8;
    public bool PlayerCollisions { get; init; } = true;
    public bool StationaryDq { get; init; }
    public Grid(int Track, Player Host, Player? Guest, int Revision = 0, DirectLayout? Layout = null,
        LayoutAgreement Agreement = LayoutAgreement.Pending, int Laps = 3, int CarRevision = 0,
        bool? HostCarsMatch = null, bool? GuestCarsMatch = null)
        : this(Track, Guest == null ? [Host] : [Host with { CarsMatch=HostCarsMatch },
            Guest with { Seat=1, CarsMatch=GuestCarsMatch, LayoutMatch=Agreement switch {
                LayoutAgreement.Matching=>true, LayoutAgreement.Different=>false, _=>null } }],Revision,Layout,Laps,CarRevision) {}

    public bool Equals(Grid? other) => other!=null && Track==other.Track && Revision==other.Revision &&
        Layout==other.Layout && Laps==other.Laps && PlayerCollisions==other.PlayerCollisions &&
        StationaryDq==other.StationaryDq &&
        CarRevision==other.CarRevision && Drivers.SequenceEqual(other.Drivers);
    public override int GetHashCode() => HashCode.Combine(Track,Revision,Layout,Laps,CarRevision,PlayerCollisions,StationaryDq);
    [JsonIgnore] public Player Host => Drivers[0];
    [JsonIgnore] internal Player? Guest => Drivers.ElementAtOrDefault(1);
    [JsonIgnore] internal bool? HostCarsMatch => Host.CarsMatch;
    [JsonIgnore] internal bool? GuestCarsMatch => Guest?.CarsMatch;
    [JsonIgnore] public int Capacity => Layout?.Positions ?? Limit;
    [JsonIgnore] public LayoutAgreement Agreement => Layout==null || Drivers.Length<2 ? LayoutAgreement.Pending :
        Drivers.Skip(1).Any(d=>d.LayoutMatch==false) ? LayoutAgreement.Different :
        LayoutsMatch ? LayoutAgreement.Matching : LayoutAgreement.Pending;
    [JsonIgnore] internal bool LayoutsMatch => Drivers.Skip(1).All(d=>d.LayoutMatch==true);
    [JsonIgnore] public bool SupportsRace => RallycrossCatalog.Supports(this);
    [JsonIgnore] public bool HasCustomCars => Drivers.Any(d=>d.CustomCar!=null);
    [JsonIgnore] public bool CanStart => Drivers.Length>=2 && Complete;
    // Everything a private game needs. That is enough for the warm-up arena, which a host can also enter alone.
    [JsonIgnore] internal bool Complete => Drivers.Length<=Capacity && SupportsRace &&
        Drivers.All(d=>d.Setup==true) && (Layout==null || LayoutsMatch) &&
        (!HasCustomCars || Drivers.All(d=>d.CarsMatch==true));
    [JsonIgnore] public bool AllReady => CanStart && Drivers.All(d=>d.Ready);
    [JsonIgnore] public bool GuestsReady => CanStart && Drivers.Skip(1).All(d=>d.Ready);
    [JsonIgnore] internal bool BothReady => AllReady;
    [JsonIgnore] public bool IsCircuit => Layout is null ? ValidTrack(Track) && DirectStockCatalog.Track(Track).Circuit
        : Layout.ExternalCircuit ?? DiRT2VR.CustomTracks.TrackPacks.ForLayout(Layout.Id).GetLayout(Layout.Id).Circuit;
    [JsonIgnore] public int RequiredLaps => IsCircuit ? Laps : 1;
    public static bool ValidLaps(int laps) => laps is >= 1 and <= 20;
    public static bool ValidCar(int id, DirectCustomCar? custom = null) =>
        custom == null ? DirectStockCatalog.Cars.ContainsKey(id) : id == 0 && custom.Valid;
    public static bool ValidTrack(int id) => id == DirectStockCatalog.PrototypeId || DirectStockCatalog.Tracks.ContainsKey(id);

    internal Grid Update(int seat, Func<Player,Player> change) =>
        this with { Drivers=Drivers.Select(d=>d.Seat==seat ? change(d) : d).ToArray() };

    internal Grid ReplaceDrivers(IEnumerable<Player> drivers)
    {
        int next=checked(Revision+1);
        var members=drivers.Select(d=>d with { Ready=false, CarsMatch=null, LayoutMatch=null }).ToArray();
        if (members.Length>Capacity) throw new IOException("The starting grid is full.");
        return this with { Drivers=members, Revision=next, CarRevision=next };
    }

    internal Grid ClearReady() => this with { Drivers=Drivers.Select(d=>d with { Ready=false }).ToArray() };

    internal Grid Select(int seat, int car, int track, DirectLayout? layout = null, DirectCustomCar? customCar = null)
    {
        if (!ValidCar(car,customCar) || !ValidSelection(track,layout) || seat!=0 && (track!=Track || layout!=Layout))
            throw new InvalidDataException("Invalid race selection.");
        var player=Drivers.Single(d=>d.Seat==seat);
        if (Drivers.Length>(layout?.Positions ?? Limit))
            throw new IOException($"This layout has {layout!.Positions} start positions for {Drivers.Length} drivers. Choose a larger grid.");
        if (player.Car==car && player.CustomCar==customCar && Track==track && Layout==layout) return this;
        int next=checked(Revision+1);
        bool recheck=player.CustomCar!=customCar;
        return this with {
            Track=track, Layout=layout, Revision=next, CarRevision=recheck ? next : CarRevision,
            Drivers=Drivers.Select(d=>d with {
                Ready=false, Car=d.Seat==seat ? car : d.Car, CustomCar=d.Seat==seat ? customCar : d.CustomCar,
                CarsMatch=recheck ? null : d.CarsMatch, LayoutMatch=layout==Layout ? d.LayoutMatch : null
            }).ToArray()
        };
    }

    internal Grid SetReady(int seat, bool ready, int revision) =>
        revision!=Revision || (ready && !CanStart) ? this : Update(seat,d=>d with { Ready=ready });

    public Grid SetLaps(int laps)
    {
        if (!ValidLaps(laps)) throw new InvalidDataException("Choose 1 to 20 laps.");
        return Laps==laps ? this : ClearReady() with { Laps=laps, Revision=checked(Revision+1) };
    }

    internal static bool ValidSelection(int track, DirectLayout? layout) => layout == null ? ValidTrack(track)
        : track == 0 && layout.Positions is >= 2 and <= Limit && DiRT2VR.CustomTracks.SafeFiles.Digest(layout.Digest) &&
          (layout.ExternalCircuit.HasValue ? DiRT2VR.CustomTracks.ExternalPacks.IsTrackLayoutId(layout.Id) : DirectLayout.Known(layout.Id));
}

public sealed record DriverSnapshot(int Seat, string Receipt, DirectLapProgress? Lap);
public sealed record EntrySignal(Guid Attempt, string Step, long Microseconds = 0, string[]? Receipts = null,
    int VacantLivery = 0);

// Only a clean launcher-directed shutdown before activation can vote for a retry.
public enum StartupExit { None, Cancelled, SessionLost, Interrupted, Crashed }

public sealed record LobbyMessage(string Kind, string Text = "", int Car = 0, int Track = 0,
                                 bool Ready = false, int Revision = 0, Grid? Grid = null, int? ExitCode = null,
                                 DirectCustomCar? CustomCar = null, int Seat = 0, string[]? Addresses = null, string Order = "",
                                 string Departures = "", DirectLapProgress? Progress = null,
                                 Player[]? Waiting = null, DriverSnapshot[]? Snapshot = null, EntrySignal? Entry = null,
                                 int[]? VacantSeats = null, int[]? FinishTimesMs = null, string FinishDnfs = "",
                                 [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
                                 StartupExit Startup = StartupExit.None,
                                 [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
                                 bool LiveEntry = false,
                                 [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
                                 int QueuedSeat = 0,
                                 [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
                                 WarmupSignal? Warmup = null);

// Only the host publishes the grid and starts the race. LAN frames are unchanged.
public sealed class LobbyConnection : IDisposable
{
    public const int Port = 39822;
    private const int MaxFrame = 16 * 1024;
    readonly TcpClient client;
    readonly Stream stream;
    readonly InternetTransport? internet;
    readonly int remote;
    int pendingGame;
    internal volatile bool InRace;
    readonly SemaphoreSlim writing = new(1);
    public IPAddress Peer { get; }

    internal LobbyConnection(TcpClient connected,System.Net.Security.SslStream tls,InternetTransport transport,int slot)
    {
        client=connected;
        Peer=((IPEndPoint)client.Client.RemoteEndPoint!).Address;
        stream=tls;
        internet=transport;
        remote=slot;
    }

    public LobbyConnection(TcpClient connected)
    {
        client = connected;
        Peer = ((IPEndPoint)client.Client.RemoteEndPoint!).Address;
        if (!IsPrivate(Peer)) { client.Dispose(); throw new IOException("Direct requires a private LAN IPv4 address."); }
        client.NoDelay = true;
        stream = client.GetStream();
    }

    public static bool IsPrivate(IPAddress address)
    {
        var b = address.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and <= 31);
    }

    public static bool ValidText(string? text, int max) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= max && !text.Any(char.IsControl);

    public async Task SendAsync(LobbyMessage message, CancellationToken token)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);
        if (body.Length > MaxFrame) throw new InvalidDataException("Direct lobby message too long.");
        byte[] frame = new byte[body.Length + 4];
        BinaryPrimitives.WriteInt32BigEndian(frame, body.Length);
        body.CopyTo(frame, 4);
        await Write(frame,token);
    }

    async Task Write(byte[] frame,CancellationToken token)
    {
        await writing.WaitAsync(token).ConfigureAwait(false);
        try { await stream.WriteAsync(frame, token).ConfigureAwait(false); }
        finally { writing.Release(); }
    }

    // Drop excess UDP traffic instead of building an unbounded queue behind
    // a slow receiver. A stalled transport is closed by the lobby heartbeat.
    internal void SendGame(int route,ReadOnlyMemory<byte> packet)
    {
        if (internet==null || packet.Length is <1 or >MaxFrame) return;
        if (Interlocked.Increment(ref pendingGame)>64) { Interlocked.Decrement(ref pendingGame); return; }
        _=SendPacket();
        async Task SendPacket()
        {
            try {
                var frame=new byte[packet.Length+5];
                BinaryPrimitives.WriteInt32BigEndian(frame,-packet.Length);
                frame[4]=(byte)route;
                packet.CopyTo(frame.AsMemory(5));
                await Write(frame,CancellationToken.None).ConfigureAwait(false);
            }
            catch(Exception e) when (e is IOException or ObjectDisposedException or SocketException or OperationCanceledException)
            { client.Dispose(); }
            finally { Interlocked.Decrement(ref pendingGame); }
        }
    }

    public async Task<LobbyMessage> ReceiveAsync(CancellationToken token)
    {
        var header = new byte[4];
        while (true) {
            await stream.ReadExactlyAsync(header,token).ConfigureAwait(false);
            int length=BinaryPrimitives.ReadInt32BigEndian(header);
            if (internet!=null && length is <0 and >=-MaxFrame) {
                var packet=new byte[1-length];
                await stream.ReadExactlyAsync(packet,token).ConfigureAwait(false);
                internet.Receive(this,remote,packet[0],packet.AsMemory(1));
                continue;
            }
            if (length is < 1 or > MaxFrame) throw new InvalidDataException("Invalid Direct lobby message size.");
            var body = new byte[length];
            await stream.ReadExactlyAsync(body,token).ConfigureAwait(false);
            return JsonSerializer.Deserialize<LobbyMessage>(body) ?? throw new InvalidDataException("Empty Direct lobby message.");
        }
    }

    public void Dispose()
    {
        internet?.Detach(remote,this);
        client.Dispose();
        if (internet!=null) stream.Dispose();
    }
}
