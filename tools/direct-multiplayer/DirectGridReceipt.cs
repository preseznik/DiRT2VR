using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DiRT2VR.Multiplayer;

// Compare each game's actual assignments at green. Native order is allowed to
// differ. Share a digest and this driver's ordinal, never player IDs or pointers.
internal sealed class DirectGridReceipt
{
    static readonly Regex Entry=new(@"\] CONFIG entry native_id=([0-9]{1,3}) role=([24]) livery=([0-9]{1,10}) vehicle=([0-9]{1,5}) class=([0-9]{1,5}) ");
    static readonly Regex Receipt=new(@"\A[1-8]/[1-8]/[A-F0-9]{64}\z");
    readonly SortedDictionary<int,string> cars=new();
    readonly List<int> physical=[];
    int? owner;
    bool invalid;

    internal void Observe(string line)
    {
        if (invalid || !line.Contains("] CONFIG entry ",StringComparison.Ordinal)) return;
        var match=Entry.Match(line);
        if (!match.Success || cars.Count==Grid.Limit) { invalid=true; return; }
        var fields=match.Groups;
        int id=int.Parse(fields[1].Value);
        Add(id,fields[2].Value=="4",fields[4].Value,fields[3].Value,fields[5].Value);
    }

    internal void Add(int id,bool local,string vehicle,string livery,string carClass)
    {
        if (id>255 || !cars.TryAdd(id,$"{vehicle}/{livery}/{carClass}")) invalid=true;
        physical.Add(id);
        if (local)
        {
            if (owner.HasValue) invalid=true;
            owner=id;
        }
    }

    // Mirror native ReportIndex. Physical configuration order is independent
    // of sorted driver ordinals. The local driver always uses sample row 1.
    internal int ReportIndex(int ordinal,int count)
    {
        if (invalid || owner==null || cars.Count!=count || ordinal<1 || ordinal>count) return -1;
        int local=physical.IndexOf(owner.Value);
        int row=physical.IndexOf(cars.Keys.ElementAt(ordinal-1));
        return row==local ? 1 : row==1 ? local : row;
    }

    internal string Finish(int count)
    {
        if (invalid || cars.Count!=count || owner==null) return "";
        int position=1+cars.Keys.TakeWhile(k=>k!=owner).Count();
        string roster=string.Join(",",cars.Select(c=>FormattableString.Invariant($"{c.Key}/{c.Value}")));
        return $"{position}/{count}/"+Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(roster)));
    }

    internal int? LiveryFor(int ordinal)
    {
        if (invalid || cars.Count!=Grid.Limit || !cars.TryGetValue(ordinal,out var choice) ||
            !int.TryParse(choice.Split('/')[1],out var paint) || paint is <=0 or >32767)
            return null;
        return paint;
    }

    internal DirectGridReceipt WithSpare(int vehicle,int count)
    {
        if (Finish(count-1)=="" || cars.Keys.First()!=1 || cars.Keys.Last()!=count-1)
            throw new IOException("The starting grid does not match the live car.");
        var choices=cars.Values.Where(c=>c.StartsWith(vehicle+"/",StringComparison.Ordinal)).Distinct().ToArray();
        if (choices.Length!=1) throw new IOException("The spare car could not be identified.");
        var proposed=new DirectGridReceipt { owner=owner };
        foreach (var pair in cars) proposed.cars.Add(pair.Key,pair.Value);
        proposed.cars.Add(count,choices[0]);
        proposed.physical.AddRange(physical);
        proposed.physical.Add(count);
        return proposed;
    }

    internal static bool Matches(IEnumerable<string> reports,int count)
    {
        var seen=new HashSet<int>();
        string? reference=null;
        foreach (var report in reports)
        {
            if (!Receipt.IsMatch(report) || report[2]-'0'!=count || report[0]-'0'>count ||
                !seen.Add(report[0]-'0')) return false;
            reference??=report[4..];
            if (reference!=report[4..]) return false;
        }
        return seen.Count==count;
    }
}
