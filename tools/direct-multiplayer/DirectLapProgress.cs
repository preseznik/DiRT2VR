using System.Text.RegularExpressions;

namespace DiRT2VR.Multiplayer;

// Times are relative to the game's network session and race, never a PC's
// wall clock. The local provider exposes up to three cumulative splits.
public sealed record DirectLapProgress(int Ordinal, int Target, long OriginUs, long FirstUs, long ElapsedUs,
                                       int Completed, int Split1Ms, int Split2Ms, int Split3Ms)
{
    static readonly Regex Line=new(@"\A\[tick=[0-9]+ thread=[0-9]+\] DIRECT_RACE progress ordinal=([1-8]) target=([0-9]+) origin_us=([0-9]+) first_us=([0-9]+) elapsed_us=([0-9]+) completed=([0-9]+) splits_ms=([0-9]+),([0-9]+),([0-9]+)\z");

    internal static DirectLapProgress? Parse(string line)
    {
        var match=Line.Match(line);
        if (!match.Success) return null;
        Span<long> n=stackalloc long[9];
        for (int i=0;i<n.Length;i++)
            if (!long.TryParse(match.Groups[i+1].ValueSpan,out n[i]) ||
                (i is not (2 or 3 or 4) && n[i]>int.MaxValue)) return null;
        return new((int)n[0],(int)n[1],n[2],n[3],n[4],(int)n[5],(int)n[6],(int)n[7],(int)n[8]);
    }

    // Both origins use the native network session timer. A late green
    // shortens every cumulative time in that game by the same amount.
    internal int OffsetMs(long? hostOriginUs)
    {
        if (hostOriginUs is not >0 || Target<2) return 0;
        long offset=(OriginUs-hostOriginUs.Value)/1000;
        if (Math.Abs(offset)>8000 || FirstUs+offset*1000<=0) return 0;
        return (int)offset;
    }

    internal bool Advances(DirectLapProgress? prior, int ordinal, int target)
    {
        if (Ordinal!=ordinal || Target!=target || target is <2 or >20 || Completed<0 || Completed>=target ||
            OriginUs is <=0 or >=86400000000 || FirstUs<=0 || ElapsedUs<FirstUs || ElapsedUs>=86400000000)
            return false;
        if (prior!=null && (prior.Ordinal!=Ordinal || prior.Target!=Target || prior.OriginUs!=OriginUs ||
            prior.FirstUs!=FirstUs || prior.Completed>=Completed || prior.ElapsedUs>=ElapsedUs)) return false;
        ReadOnlySpan<int> times=[Split1Ms,Split2Ms,Split3Ms];
        ReadOnlySpan<int> old=[prior?.Split1Ms??0,prior?.Split2Ms??0,prior?.Split3Ms??0];
        for (int i=0;i<times.Length;i++)
        {
            if (i>=Completed) { if (times[i]!=0) return false; continue; }
            if (times[i]*1000L<=(i==0 ? FirstUs : times[i-1]*1000L) || times[i]*1000L>ElapsedUs+100000 ||
                old[i]!=0 && old[i]!=times[i]) return false;
        }
        return true;
    }
}
