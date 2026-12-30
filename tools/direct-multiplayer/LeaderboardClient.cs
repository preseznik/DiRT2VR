using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiRT2VR.Multiplayer;

// Place 0 means no place: the time waits for a check. Driven is a UTC day (0: not known).
public sealed record BoardRow(int Place, string Driver, string Name, string Car, string CarVersion, string Grade, string View, string Source,
    long Milliseconds, long Driven, long Id = 0, string Track = "", string Version = "", bool Waiting = false);
public sealed record BoardPage(int Page, int Pages, int Total, BoardRow[] Rows, bool Found = false, BoardRow? Me = null, long Best = 0);
public sealed record BoardTrack(string Track, string Version, int Drivers, BoardRow Leader);
public sealed record BoardDriver(string Id, string Name, int Times = 0, int Waiting = 0, int Pcs = 1);
public sealed record BoardFilter(string Track = "", string Version = "", string Car = "", string? Grade = null, string? View = null);

// What a shared time carries beside the time itself. Nothing here names the player or the PC.
public sealed record TimeEvidence(long? Microseconds = null, int? Lap = null, string? Recorded = null,
    string? Game = null, string? Mod = null, string? TrackPack = null, string? CarPack = null, string? Replay = null);
public sealed record SharedTime(string Track, string Version, string Car, string CarVersion, string Grade, string View, string Source,
    long Milliseconds, long Driven, TimeEvidence? Evidence = null);
public sealed record SharedResult(string Status, string Reason = "", bool Waiting = false);

// Reason is the service's short word, or "offline", "busy", "unavailable", "key" and "answer" for the connection itself.
public sealed class LeaderboardException(string reason, Exception? inner = null) : IOException("Leaderboards: " + reason, inner)
{
    public string Reason => reason;
}

// Boards are read without any identity. Everything about a driver is signed with a key of its own, made when the
// player joins and kept by Windows; it is unrelated to the one the lobby list uses.
public sealed class LeaderboardClient
{
    const string Root = "/v1/leaderboard", KeyName = "DiRT2VR.leaderboard";
    public const int Batch = 30;
    static readonly JsonSerializerOptions Compact = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    readonly HttpClient http;
    readonly DirectorySession session;
    readonly bool stored;

    public LeaderboardClient() : this(InternetRooms.Http, null) { }
    // A test brings its own service and key; nothing is then kept in Windows.
    public LeaderboardClient(HttpClient service, ECDsa? key)
    {
        http = service; stored = key == null;
        session = new DirectorySession(service, key, KeyName);
    }
    public bool HasKey => !stored || DirectorySession.KeyExists(KeyName);

    sealed record Failure(string? error);
    static LeaderboardException Refused(HttpStatusCode? status, string answer)
    {
        string? reason = null;
        try { reason = JsonSerializer.Deserialize<Failure>(answer)?.error; } catch (JsonException) { }
        return new(status switch {
            null => "offline",
            HttpStatusCode.TooManyRequests when reason != "full-today" => "busy",
            >= HttpStatusCode.InternalServerError when reason != "paused" => "unavailable",
            _ => reason is { Length: > 0 and <= 32 } && reason.All(c => char.IsAsciiLetterLower(c) || c == '-') ? reason :
                // A service without leaderboards.
                status == HttpStatusCode.NotFound ? "unavailable" : "answer"
        });
    }
    static T Parse<T>(byte[] data) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(data) ?? throw new LeaderboardException("answer"); }
        catch (JsonException e) { throw new LeaderboardException("answer", e); }
    }
    static async Task<T> Guard<T>(Func<Task<T>> request, CancellationToken cancel)
    {
        try { return await request().ConfigureAwait(false); }
        catch (DirectoryException e) { throw Refused(e.StatusCode, e.Answer); }
        catch (HttpRequestException e) when (e.InnerException is CryptographicException) { throw new LeaderboardException("key", e); }
        catch (HttpRequestException e) { throw Refused(e.StatusCode, ""); }
        catch (OperationCanceledException e) when (!cancel.IsCancellationRequested) { throw new LeaderboardException("offline", e); }
        catch (IOException e) when (e is not LeaderboardException) { throw new LeaderboardException("offline", e); }
    }
    Task<T> Public<T>(string path, CancellationToken cancel) where T : class => Guard(async () => {
        using var message = new HttpRequestMessage(HttpMethod.Get, path);
        message.Headers.UserAgent.ParseAdd("DiRT2VR/Leaderboards");
        using var answer = await http.SendAsync(message, cancel).ConfigureAwait(false);
        var data = await answer.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false);
        if (!answer.IsSuccessStatusCode) throw Refused(answer.StatusCode, System.Text.Encoding.UTF8.GetString(data));
        return Parse<T>(data);
    }, cancel);
    // Signing, and making the key on the first use, happen away from the window's thread.
    Task<T> Signed<T>(HttpMethod method, string path, CancellationToken cancel, object? body = null) where T : class => Task.Run(() => Guard(async () =>
        Parse<T>(await session.Send(method, Root + path, cancel, body == null ? "" : JsonSerializer.Serialize(body, Compact)).ConfigureAwait(false)), cancel), cancel);

    static string Query(BoardFilter filter, int page = 0, string find = "", string me = "")
    {
        var values = new List<string>();
        void Add(string name, string? value) { if (value != null) values.Add(name + "=" + Uri.EscapeDataString(value)); }
        if (filter.Track.Length > 0) { Add("track", filter.Track); if (filter.Version.Length > 0) Add("version", filter.Version); }
        if (filter.Car.Length > 0) Add("car", filter.Car);
        Add("grade", filter.Grade); Add("view", filter.View);
        if (find.Length > 0) Add("find", find); else if (page > 1) Add("page", page.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (me.Length > 0) Add("me", me);
        return values.Count == 0 ? "" : "?" + string.Join('&', values);
    }

    // Names come from other players. The service checks them; check again before anything is shown.
    static bool Shown(string? text, int limit) => text != null && text.Length <= limit && !text.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format);
    static BoardRow Valid(BoardRow? row) => row != null && row.Place >= 0 && row.Milliseconds is >= 1 and <= 7200000 && row.Driven >= 0 && row.Driven < 253402300800 &&
        Shown(row.Name, 60) && Shown(row.Driver, 32) && Shown(row.Car, 64) && Shown(row.CarVersion, 20) && Shown(row.Grade, 12) && Shown(row.View, 12) &&
        Shown(row.Source, 12) && Shown(row.Track, 128) && Shown(row.Version, 20) ? row : throw new LeaderboardException("answer");
    static BoardPage Valid(BoardPage page)
    {
        if (page.Rows is not { Length: <= 100 } || page.Page < 1 || page.Pages < 1 || page.Total < 0) throw new LeaderboardException("answer");
        foreach (var row in page.Rows) Valid(row);
        if (page.Me != null) Valid(page.Me);
        return page;
    }

    public async Task<BoardPage> Board(BoardFilter filter, int page, string find, string me, CancellationToken cancel = default) =>
        Valid(await Public<BoardPage>(Root + Query(filter, page, find, me), cancel).ConfigureAwait(false));
    public async Task<BoardTrack[]> Tracks(string car, CancellationToken cancel = default)
    {
        var tracks = await Public<BoardTrack[]>(Root + "/tracks" + Query(new(Car: car)), cancel).ConfigureAwait(false);
        if (tracks.Length > 1000) throw new LeaderboardException("answer");
        foreach (var track in tracks) if (track == null || !Shown(track.Track, 128) || !Shown(track.Version, 20) || track.Drivers < 1) throw new LeaderboardException("answer"); else Valid(track.Leader);
        return tracks;
    }

    static BoardDriver Valid(BoardDriver driver) => driver.Id is { Length: 32 } && driver.Id.All(char.IsAsciiHexDigit) && Shown(driver.Name, 60) ? driver : throw new LeaderboardException("answer");
    public async Task<BoardDriver> Driver(CancellationToken cancel = default) => Valid(await Signed<BoardDriver>(HttpMethod.Get, "/driver", cancel).ConfigureAwait(false));
    // Joining states the player's agreement; the window shows what it covers.
    public async Task<BoardDriver> Join(string name, CancellationToken cancel = default) =>
        Valid(await Signed<BoardDriver>(HttpMethod.Put, "/driver", cancel, new { Name = name, Consent = 1 }).ConfigureAwait(false));
    public async Task<BoardDriver> Link(string code, CancellationToken cancel = default) =>
        Valid(await Signed<BoardDriver>(HttpMethod.Put, "/driver/link", cancel, new { Code = code }).ConfigureAwait(false));
    sealed record Grant(string Code, int Seconds);
    public async Task<string> NewCode(CancellationToken cancel = default)
    {
        var grant = await Signed<Grant>(HttpMethod.Post, "/driver/link", cancel).ConfigureAwait(false);
        return grant.Code is { Length: 12 } && grant.Code.All(char.IsAsciiLetterOrDigit) ? grant.Code : throw new LeaderboardException("answer");
    }
    public async Task<BoardPage> Own(BoardFilter filter, int page, CancellationToken cancel = default) =>
        Valid(await Signed<BoardPage>(HttpMethod.Get, "/driver/times" + Query(filter, page), cancel).ConfigureAwait(false));
    public async Task<SharedResult[]> Submit(string launcher, IReadOnlyCollection<SharedTime> times, CancellationToken cancel = default)
    {
        if (times.Count is < 1 or > Batch) throw new ArgumentOutOfRangeException(nameof(times));
        var results = (await Signed<Submitted>(HttpMethod.Post, "/driver/times", cancel, new { Launcher = launcher, Times = times }).ConfigureAwait(false)).Results;
        return results?.Length == times.Count && results.All(r => r is { Status: "saved" or "kept" or "waiting" or "refused" }) ? results : throw new LeaderboardException("answer");
    }
    sealed record Submitted(SharedResult[] Results);
    sealed record Removed(bool removed);
    public Task Remove(long time, CancellationToken cancel = default) => Signed<Removed>(HttpMethod.Delete, "/driver/times/" + time.ToString(System.Globalization.CultureInfo.InvariantCulture), cancel);
    // Everything online goes first. Only then is the key deleted: without it nobody could ask for that again.
    public async Task Leave(CancellationToken cancel = default) { await Signed<Removed>(HttpMethod.Delete, "/driver", cancel).ConfigureAwait(false); await Forget().ConfigureAwait(false); }
    public async Task Unlink(CancellationToken cancel = default) { await Signed<Removed>(HttpMethod.Delete, "/driver/link", cancel).ConfigureAwait(false); await Forget().ConfigureAwait(false); }
    Task Forget() => stored ? Task.Run(session.Forget) : Task.CompletedTask;
}
