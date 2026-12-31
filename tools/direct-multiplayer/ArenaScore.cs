namespace DiRT2VR.Multiplayer;

// What a game reports about its own car: which driver's car hit it (0: a wrecking ball), how fast they met and how much of that
// the other one brought (cm/s), and which sides met: 1 front, 2 rear, 3 side, 4 roof (src/ramming.h).
public sealed record ArenaHit(int By,int Speed,int Own,int Other,int Approach);
// A line of the list. "Spawns": how many new cars the driver has had. "Safe": just back on the track.
public sealed record ArenaRow(int Seat,int Health,int Points,int Spawns=0,bool Safe=false);
// The latest thing that happened. "By" is -1 for a wrecking ball; "Lost" are the points that the wreck cost.
public sealed record ArenaEvent(int Victim,int By,int Damage,int Points=0,bool Wreck=false,int Lost=0,int Own=0,int Other=0);

// The arena's game: everybody starts with full health and rams the others. Whoever drives into another car gets the damage they
// did in points, and twice as much for a hit with the front into the other's side. At no health the car is a wreck: that
// costs a tenth of the points, and a moment later the driver gets a new car. The lobby's host keeps this, for all.
internal sealed class ArenaScore
{
    internal const int Full=100;
    const int Front=1, Rear=2, Side=3;
    // From this speed on a crash counts (m/s), so much health for each m/s more, and at most this much at once.
    const double Harmless=3, PerSpeed=2.2, Most=60;
    internal static readonly TimeSpan SafeTime=TimeSpan.FromSeconds(3);
    static readonly TimeSpan SameCrash=TimeSpan.FromSeconds(.8);

    sealed class Driver { public string Name=""; public int Health=Full, Points, Spawns; public DateTime SafeUntil; public readonly Dictionary<int,DateTime> Last=new(); }
    readonly Dictionary<int,Driver> drivers=new();

    // Points stay with a driver who leaves and comes back, and when the arena opens again. A new game starts with a whole car.
    internal void Enter(int seat,string name)
    {
        if (!drivers.TryGetValue(seat,out var d) || d.Name!=name) { drivers[seat]=new() { Name=name }; return; }
        d.Health=Full; d.Spawns=0; d.SafeUntil=default;
    }
    internal void Clear() => drivers.Clear();

    internal ArenaRow[] Rows(IEnumerable<int> seats,DateTime now) =>
        [..seats.Where(drivers.ContainsKey).Select(s=>(Seat:s,Driver:drivers[s])).OrderByDescending(x=>x.Driver.Points).ThenBy(x=>x.Seat)
            .Select(x=>new ArenaRow(x.Seat,x.Driver.Health,x.Driver.Points,x.Driver.Spawns,now<x.Driver.SafeUntil))];

    internal static int Damage(ArenaHit hit)
    {
        double part=hit.By==0 ? .8 : hit.Own switch { Front=>.35, Rear=>.8, Side=>1.2, _=>1 };
        double damage=Math.Min((hit.Speed/100.0-Harmless)*PerSpeed*part,Most);
        return damage<=0 ? 0 : Math.Max(1,(int)Math.Round(damage));
    }

    // Only whoever drove at the other gets something, not whoever stood in the way.
    internal static int Points(ArenaHit hit,int damage)
    {
        if (hit.By==0 || hit.Approach<200 || hit.Approach<hit.Speed*.4) return 0;
        return (hit.Other,hit.Own) switch
        {
            (Front,Side) => 2*damage,
            (Front,_) or (Rear,Side) => damage,
            _ => 0
        };
    }

    // Null when it does not count. "attacker": the seat of the driver named in it, -1 for a ball.
    internal ArenaEvent? Hit(int victim,int attacker,ArenaHit hit,DateTime now)
    {
        if (victim==attacker || hit.Speed is <0 or >10000 || hit.Approach>10000 || !drivers.TryGetValue(victim,out var d) || d.Health<=0 || now<d.SafeUntil) return null;
        if (d.Last.TryGetValue(attacker,out var last) && now-last<SameCrash) return null;
        int damage=Math.Min(Damage(hit),d.Health);
        if (damage==0) return null;
        d.Last[attacker]=now;
        d.Health-=damage;
        int points=attacker>=0 && drivers.TryGetValue(attacker,out var other) ? Points(hit,damage) : 0;
        if (points>0) drivers[attacker].Points+=points;
        int lost=0;
        if (d.Health==0) d.Points-=lost=(int)Math.Round(d.Points*.1,MidpointRounding.AwayFromZero);
        return new(victim,attacker,damage,points,d.Health==0,lost,hit.Own,hit.Other);
    }

    // The wreck's driver gets a new car. False when there is nobody waiting for one.
    internal bool Respawn(int seat,DateTime now)
    {
        if (!drivers.TryGetValue(seat,out var d) || d.Health>0) return false;
        d.Health=Full; d.Spawns++; d.SafeUntil=now+SafeTime;
        return true;
    }

    // What this means for one of the drivers, in the game's own list; empty when it is none of their business.
    internal static string Note(ArenaEvent e,int seat,Func<int,string> name)
    {
        if (e.Victim==seat)
            return e.Wreck ? "Wrecked!"+(e.Lost>0 ? $" −{e.Lost} points" : "") : (e.By<0 ? "Wrecking ball" : name(e.By)+" hit you")+$": −{e.Damage}";
        if (e.By!=seat || e.Points==0) return "";
        return ((e.Other,e.Own) switch { (Front,Side)=>"Side hit on ", (Front,Front)=>"Head-on with ", (Front,Rear)=>"Rear hit on ", _=>"Hit on " })+name(e.Victim)+$": +{e.Points}";
    }
}
