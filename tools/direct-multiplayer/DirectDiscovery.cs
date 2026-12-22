using System.Net;
using System.Net.Sockets;
using System.Text;

namespace DiRT2VR.Multiplayer;

public sealed record DiscoveredLobby(string Name, IPAddress Address, int Players, int Capacity, bool Racing = false,
    string? VersionRequirement = null)
{
    public override string ToString() => (Racing ? "Racing · " : "")+$"{Players}/{Capacity} · {Name} ({Address})"+
        (VersionRequirement==null ? "" : $" · {VersionRequirement}");

    public static bool CanJoin(IEnumerable<DiscoveredLobby> hosts,string address)
    {
        if (string.IsNullOrWhiteSpace(address)) return !hosts.Any();
        return IPAddress.TryParse(address.Trim(),out var ip) &&
            !hosts.Any(h=>h.Address.Equals(ip) && h.VersionRequirement!=null);
    }
}

public static class DirectDiscovery
{
    const int QuerySize = 24;
    static readonly byte[] Query = "D2VRDRQ2"u8.ToArray(), Reply = "D2VRDRH2"u8.ToArray();
    static readonly byte[] VersionQuery = "D2VRDRQ3"u8.ToArray(), VersionReply = "D2VRDRH3"u8.ToArray();
    static readonly byte[][] Queries = [VersionQuery, Query, "D2VRDRQ1"u8.ToArray()];

    internal sealed record Listing(int Players, int Capacity, bool Racing);

    internal static async Task AdvertiseAsync(string name, Func<Listing?> advertised, CancellationToken token,
        string build, string? version)
    {
        try
        {
            using var socket = new UdpClient(new IPEndPoint(IPAddress.Any, LobbyConnection.Port));
            var response = new byte[QuerySize + 2 + Encoding.UTF8.GetByteCount(name)];
            Reply.CopyTo(response, 0);
            Encoding.UTF8.GetBytes(name, response.AsSpan(QuerySize+2));
            var detail=Encoding.UTF8.GetBytes($"{build}\0{LobbyVersions.ValidVersion(version)}\0{name}");
            var versioned=new byte[QuerySize+2+detail.Length];
            VersionReply.CopyTo(versioned,0);
            detail.CopyTo(versioned,QuerySize+2);
            while (!token.IsCancellationRequested)
            {
                var request = await socket.ReceiveAsync(token).ConfigureAwait(false);
                bool modern=request.Buffer.AsSpan().StartsWith(VersionQuery);
                if (request.Buffer.Length != QuerySize || (!modern && !request.Buffer.AsSpan().StartsWith(Query)) ||
                    !LobbyConnection.IsPrivate(request.RemoteEndPoint.Address)) continue;
                if (advertised() is not { } grid) continue;
                var reply=modern ? versioned : response;
                request.Buffer.AsSpan(8).CopyTo(reply.AsSpan(8));
                // Old browsers discard counts above capacity.
                reply[QuerySize]=(byte)(grid.Players | (grid.Racing ? 0x80 : 0));
                reply[QuerySize+1]=(byte)grid.Capacity;
                await socket.SendAsync(reply.AsMemory(), request.RemoteEndPoint, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (SocketException) { } // Manual IP joins still work if discovery is unavailable.
    }

    public static async Task<DiscoveredLobby[]> FindAsync(IEnumerable<IPAddress> destinations, CancellationToken token,
        string? packageRoot = null)
    {
        string? local=packageRoot==null ? null : InternetRooms.Build(DirectRace.PackageIdentity(packageRoot));
        using var socket = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
        var query = new byte[QuerySize];
        Guid.NewGuid().TryWriteBytes(query.AsSpan(8));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(1));
        var found = new Dictionary<IPAddress, DiscoveredLobby>();
        var legacy = new HashSet<IPAddress>();
        var versioned = new HashSet<IPAddress>();
        try
        {
            bool sent = false;
            foreach (var target in destinations.Distinct())
            {
                try
                {
                    var endpoint=new IPEndPoint(target,LobbyConnection.Port);
                    foreach(var header in Queries) {
                        header.CopyTo(query,0);
                        await socket.SendAsync(query.AsMemory(),endpoint,deadline.Token).ConfigureAwait(false);
                    }
                    sent = true;
                }
                catch (SocketException) { }
            }
            if (!sent) throw new IOException("Could not send a LAN search. Enter the host IP to join.");
            while (found.Count < 64)
            {
                UdpReceiveResult answer;
                try { answer = await socket.ReceiveAsync(deadline.Token).ConfigureAwait(false); }
                catch (SocketException ex) when (ex.SocketErrorCode is SocketError.ConnectionReset or SocketError.ConnectionRefused)
                {
                    // An adapter can report an ICMP unreachable while another still has a lobby.
                    continue;
                }
                var data = answer.Buffer;
                var peer = answer.RemoteEndPoint;
                if (peer.Port != LobbyConnection.Port || !LobbyConnection.IsPrivate(peer.Address) ||
                    data.Length <= QuerySize || data.Length > QuerySize + 216 || versioned.Contains(peer.Address) ||
                    !data.AsSpan(8, 16).SequenceEqual(query.AsSpan(8))) continue;
                bool first=data.AsSpan().StartsWith("D2VRDRH1"u8);
                bool modern=data.AsSpan().StartsWith(VersionReply);
                if (!first && (data.Length<=QuerySize+2 || (!modern && !data.AsSpan().StartsWith(Reply)))) continue;
                int players=first ? 1 : data[QuerySize]&0x7f, capacity=first ? 2 : data[QuerySize+1];
                if (players<1 || players>=capacity || capacity>Grid.Limit) continue;
                var name = Encoding.UTF8.GetString(data.AsSpan(first ? QuerySize : QuerySize+2));
                // Q1 hosts stop listening after the first connection. Never
                // consume their only guest slot just to look up a version.
                string? requirement=first ? "Legacy 0.18.55–0.19.1" : null;
                if(modern) {
                    var parts=name.Split('\0');
                    if(parts.Length!=3 || parts[0].Length!=64 || !parts[0].All(char.IsAsciiHexDigit)) continue;
                    name=parts[2];
                    if(local!=null) requirement=LobbyVersions.Requirement(local,parts[0],parts[1]);
                }
                if(!LobbyConnection.ValidText(name,32)) continue;
                if(modern) versioned.Add(peer.Address);
                else if(!first) legacy.Add(peer.Address);
                else if(found.ContainsKey(peer.Address)) continue;
                found[peer.Address]=new(name,peer.Address,players,capacity,!first && (data[QuerySize]&0x80)!=0,requirement);
            }
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        token.ThrowIfCancellationRequested();
        if(local!=null && legacy.Count!=0) {
            legacy.ExceptWith(versioned);
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(1));
            foreach(var host in await Task.WhenAll(legacy.Select(ip=>IdentifyLegacy(found[ip],local,timeout.Token))).ConfigureAwait(false))
                found[host.Address]=host;
            token.ThrowIfCancellationRequested();
        }
        return found.Values.OrderBy(host => host.Name).ThenBy(host => host.Address.ToString()).ToArray();
    }

    // Older UDP replies carry no build. Read only the host's opening hello
    // from a responding LAN lobby. Never send a name or request a seat.
    static async Task<DiscoveredLobby> IdentifyLegacy(DiscoveredLobby host,string local,CancellationToken cancel)
    {
        string? build=null;
        try {
            using var socket=new TcpClient(AddressFamily.InterNetwork);
            await socket.ConnectAsync(host.Address,LobbyConnection.Port,cancel).ConfigureAwait(false);
            using var link=new LobbyConnection(socket);
            var hello=await link.ReceiveAsync(cancel).ConfigureAwait(false);
            if(hello.Kind=="hello" && LobbyConnection.ValidText(hello.Text,256)) build=InternetRooms.Build(hello.Text);
        }
        catch(Exception ex) when(ex is IOException or SocketException or InvalidDataException or
            OperationCanceledException or System.Text.Json.JsonException) {}
        return host with { VersionRequirement=LobbyVersions.Requirement(local,build,null) };
    }
}
