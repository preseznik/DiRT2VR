namespace DiRT2VR.Multiplayer;

// The game in the warm-up arena: health, points and new cars (ArenaScore.cs). Each PC's game reports what hits its own car, the
// host counts, and everyone gets the new table. Steps: "hit" from a guest, "table" from the host.
public sealed partial class DirectRoom
{
    // So long a wreck stays where it is.
    internal TimeSpan WreckTime { get; init; } = TimeSpan.FromSeconds(2);
    // And so long after another new car: each game chooses the place for its own, away from all others, and has to see them there.
    // One crash often wrecks both.
    internal TimeSpan NewCarGap { get; init; } = TimeSpan.FromSeconds(1);
    readonly ArenaScore score=new();
    DateTime nextNewCar;
    int arenaNotes;

    // ---- The host ----

    void OpenArenaGame(Arena a)
    {
        foreach (var d in a.Grid.Drivers) score.Enter(d.Seat,d.Name);
        TellTable(a);
    }
    void JoinArenaGame(Arena a,int seat,string driver)
    {
        score.Enter(seat,driver);
        TellTable(a);
    }

    // The games know each other's drivers by their number in the grid; so do the receipts of all PCs.
    static int SeatOf(Arena a,int number) => a.Inside.FirstOrDefault(s=>a.Driving.TryGetValue(s,out var d) && d.Length>0 && d[0]-'0'==number,-1);

    void CountHit(Arena a,int seat,ArenaHit hit)
    {
        if (!a.Open || a.Ending!=null || !a.Inside.Contains(seat)) return;
        int by=hit.By==0 ? -1 : SeatOf(a,hit.By);
        if (hit.By!=0 && by<0 || score.Hit(seat,by,hit,DateTime.UtcNow) is not { } e) return;
        TellTable(a,e);
        if (e.Wreck) _=NewCar(a,seat);
    }

    async Task NewCar(Arena a,int seat)
    {
        var now=DateTime.UtcNow;
        var at=now+WreckTime;
        if (at<nextNewCar) at=nextNewCar;
        nextNewCar=at+NewCarGap;
        try
        {
            await Task.Delay(at-now,stop.Token);
            if (arena!=a || a.Ending!=null || !score.Respawn(seat,DateTime.UtcNow)) return;
            TellTable(a);
            await Task.Delay(ArenaScore.SafeTime+TimeSpan.FromMilliseconds(50),stop.Token);
        }
        catch (OperationCanceledException) { return; }
        if (arena==a && a.Ending==null) TellTable(a);
    }

    void TellTable(Arena a,ArenaEvent? e=null)
    {
        if (!IsHost || !a.Open) return;
        var rows=score.Rows(a.Inside,DateTime.UtcNow);
        _=TellArena(a,new("warmup",Warmup:new("table",a.Attempt,Table:rows,Event:e)));
        ShowTable(a,rows,e);
    }

    // ---- Every PC in the arena ----

    Task ReportHit(Arena a,ArenaHit hit)
    {
        if (!IsHost) return Tell(new("hit",a.Attempt,Hit:hit));
        CountHit(a,0,hit);
        return Task.CompletedTask;
    }

    void ShowTable(Arena a,ArenaRow[] rows,ArenaEvent? e)
    {
        if (a.Race is not { } game) return;
        string Name(int seat) => a.Grid.Drivers.FirstOrDefault(d=>d.Seat==seat)?.Name ?? "?";
        string note=e==null ? "" : ArenaScore.Note(e,LocalSeat,Name);
        // What a wreck cost stays to be read, also when the same crash gives points.
        if (e!=null && e.Victim!=LocalSeat && rows.Any(r=>r.Seat==LocalSeat && r.Health<=0)) note="";
        if (note!="") arenaNotes++;
        else note=game.ArenaList?.Note ?? "";
        game.ArenaList=new([..rows.Select(r=>new ArenaViewRow(OneLine(Name(r.Seat)),r.Health,r.Points,r.Health<=0,r.Safe))],
            Array.FindIndex(rows,r=>r.Seat==LocalSeat),rows.FirstOrDefault(r=>r.Seat==LocalSeat)?.Spawns ?? 0,arenaNotes,note);
    }
}
