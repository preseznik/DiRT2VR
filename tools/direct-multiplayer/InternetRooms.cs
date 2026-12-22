using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DiRT2VR.Multiplayer;

public sealed record InternetListing(string Id, string Name, string Track, string Build, string Certificate,
    int Players, int Capacity, bool Racing, bool Live, string? Region = null, int? EdgePing = null,
    bool Locked = false, string? CodeId = null, string? LauncherVersion = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string? VersionRequirement { get; internal init; }
    internal static bool ValidName(string? s,int limit) => LobbyConnection.ValidText(s,limit) &&
        !s!.Contains('<') && !s.Contains('>') && !System.Text.RegularExpressions.Regex.IsMatch(s,@"\p{C}");
    internal bool Valid => Id is {Length:32} && Id.All(char.IsAsciiHexDigit) &&
        Build is {Length:64} && Build.All(char.IsAsciiHexDigit) &&
        Certificate is {Length:64} && Certificate.All(char.IsAsciiHexDigit) &&
        ValidName(Name,32) && ValidName(Track,96) && Capacity is >=2 and <=Grid.Limit && Players>=1 && Players<Capacity &&
        (Region==null || Region is "EU" or "US" or "NA" or "SA" or "AS" or "AF" or "OC" or "AN");
    public override string ToString() => $"{Players}/{Capacity} · {Name} · {Track}" +
        (Locked ? " · Password" : "") + (Racing ? " · Racing" : "") + (Live ? " · Mid-race" : "") + (Region==null ? "" : $" · {Region}") +
        (VersionRequirement==null ? "" : $" · {VersionRequirement}");
}

// The only public endpoint is resolved on Join. Hosts choose Internet mode separately
// for each room. A listing is never required to keep an existing race running.
public static class InternetRooms
{
    internal const int Port = 39823;
    const string Rooms="/v1/rooms";
    internal static readonly HttpClient Http = new(new SocketsHttpHandler {
        AllowAutoRedirect=false, UseCookies=false, UseProxy=false, PooledConnectionLifetime=TimeSpan.FromMinutes(5),
        ConnectCallback=async (context,token)=>{
            var socket=new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp);
            try {
                await socket.ConnectAsync(context.DnsEndPoint,token);
                return new NetworkStream(socket,ownsSocket:true);
            } catch { socket.Dispose(); throw; }
        }
    }) { BaseAddress=new Uri("https://dirt2vr-directory.preseznik.workers.dev"), Timeout=TimeSpan.FromSeconds(8),
        MaxResponseContentBufferSize=512*1024 };
    internal static readonly DirectorySession Shared=new(Http);
    // Keep the old mandatory-invite handshake out of the new browser even in development builds.
    internal static string Build(string identity) => Digest("direct/2/" + identity);
    static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    internal static string CodeId(string code) => Digest("directory/" + code);

    internal static async Task<InternetListing> ByCode(DirectorySession session,string build,string code,CancellationToken cancel)
    {
        try {
            var data=await session.Send(HttpMethod.Get,$"{Rooms}/code/{CodeId(code)}",cancel);
            var room=JsonSerializer.Deserialize<InternetListing>(data);
            return RequireCompatible(room,build);
        }
        catch (HttpRequestException e) when (e.StatusCode==HttpStatusCode.NotFound) {
            throw new IOException("Check the room code. The lobby may be closed or full.",e);
        }
    }

    public static Task<InternetListing[]> BrowseAsync(string packageRoot,CancellationToken cancel) =>
        Browse(Shared,Build(DirectRace.PackageIdentity(packageRoot)),cancel);

    internal static async Task<InternetListing[]> Browse(DirectorySession session,string build,CancellationToken cancel)
    {
        var data=await session.Send(HttpMethod.Get,Rooms,cancel);
        var rows=JsonSerializer.Deserialize<InternetListing[]>(data) ?? [];
        return rows.Take(128).Where(r=>r is {Valid:true}).Select(r=>r with {
            VersionRequirement=LobbyVersions.Requirement(build,r.Build,r.LauncherVersion)
        }).ToArray();
    }

    internal static InternetListing RequireCompatible(InternetListing? room,string build)
    {
        if (room is not {Valid:true}) throw new IOException("Select a valid Internet lobby.");
        if (LobbyVersions.Requirement(build,room.Build,room.LauncherVersion) is { } requirement)
            throw new IOException($"Incompatible lobby. {requirement}. Use the host’s Experimental package.");
        return room;
    }

    sealed record Target(string Address,string Certificate);
    internal static async Task<IPAddress> Resolve(DirectorySession session,InternetListing room,CancellationToken cancel)
    {
        if (!room.Valid || room.VersionRequirement!=null) throw new IOException("Invalid or incompatible Internet lobby.");
        var response=await session.Send(HttpMethod.Get,$"{Rooms}/{room.Id}",cancel);
        var target=JsonSerializer.Deserialize<Target>(response);
        if (target?.Certificate!=room.Certificate || !IPAddress.TryParse(target.Address,out var ip) ||
            ip.AddressFamily!=AddressFamily.InterNetwork || ip.ToString()!=target.Address ||
            LobbyConnection.IsPrivate(ip) || ip.GetAddressBytes() is [0 or 127 or >=224, ..] or
            [169,254,..] or [100,>=64 and <=127,..] or [198,18 or 19,..] or [192,0,0,..])
            throw new IOException("Invalid or changed Internet lobby. Refresh and try again.");
        return ip;
    }

    internal static async Task Maintain(DirectorySession session,Func<InternetListing?> snapshot,
        Action<string> status,CancellationToken cancel)
    {
        string owner=Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        Task Send(InternetListing? room,CancellationToken token) => session.Send(room==null ? HttpMethod.Delete : HttpMethod.Put,
            Rooms,token,room==null ? "{}" : JsonSerializer.Serialize(room),owner);
        bool cleanup=false;
        try {
            while (!cancel.IsCancellationRequested) {
                var room=snapshot();
                bool failed=false;
                try {
                    if (room!=null || cleanup) {
                        cleanup=true;
                        await Send(room,cancel);
                        cleanup=room!=null;
                    }
                    if (!cancel.IsCancellationRequested) status(room==null ? "Listing paused" : "Listed on Internet");
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException) {
                    if (cancel.IsCancellationRequested) break;
                    failed=true;
                    status("Directory unavailable. Retrying…");
                }
                for (int i=1;i<=60;i++) {
                    await Task.Delay(1000,cancel);
                    if (i>=10 && (failed || snapshot()!=room)) break;
                }
            }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) {}
        finally {
            if (cleanup) {
                using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(4));
                try { await Send(null,timeout.Token); }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException) {} // lease expires
            }
        }
    }
}
