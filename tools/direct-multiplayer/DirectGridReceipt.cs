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
    int? owner;
    bool invalid;

    internal void Observe(string line)
    {
        if (invalid || !line.Contains("] CONFIG entry ",StringComparison.Ordinal)) return;
        var match=Entry.Match(line);
        if (!match.Success || cars.Count==Grid.Limit) { invalid=true; return; }
        var fields=match.Groups;
        int id=int.Parse(fields[1].Value);
        if (id>255 || !cars.TryAdd(id,$"{fields[4].Value}/{fields[3].Value}/{fields[5].Value}")) invalid=true;
        if (fields[2].Value=="4")
        {
            if (owner.HasValue) invalid=true;
            owner=id;
        }
    }

    internal string Finish(int count)
    {
        if (invalid || cars.Count!=count || owner==null) return "";
        int position=1+cars.Keys.TakeWhile(k=>k!=owner).Count();
        string roster=string.Join(",",cars.Select(c=>FormattableString.Invariant($"{c.Key}/{c.Value}")));
        return $"{position}/{count}/"+Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(roster)));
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
