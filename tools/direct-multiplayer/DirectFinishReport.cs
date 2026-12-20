namespace DiRT2VR.Multiplayer;

// A stalled observer can miss a remote crossing even though the driver's
// own clock and other games recorded it. Only reconcile omissions when
// every remaining game agrees on the official non-finishers.
internal sealed record DirectFinishReport(string Order,string Departures,int[]? TimesMs,string Dnfs="")
{
    internal const int ToleranceMs=350;

    internal static string? Reconcile(IReadOnlyDictionary<char,DirectFinishReport> views)
    {
        if (views.Count is <2 or >Grid.Limit) return null;
        string dnfs=views.Values.First().Dnfs;
        if (dnfs.Length>=views.Count || dnfs.Distinct().Count()!=dnfs.Length ||
            dnfs.Any(id=>!views.ContainsKey(id))) return null;
        var owners=new Dictionary<char,int>();
        foreach (var (id,report) in views)
        {
            int local=report.Order.IndexOf(id);
            if (report.Dnfs!=dnfs || report.Order.Length==0 || report.Order.Length>views.Count ||
                report.TimesMs is not { } times || times.Length!=report.Order.Length ||
                times.Any(t=>t is <=0 or >=86400000)) return null;
            if (dnfs.Contains(id)) continue;
            if (local<0) return null;
            owners.Add(id,times[local]);
        }

        // Every observed ordering must agree with the owners' times. Each
        // neighbouring pair must have actually been ranked together, and a
        // second game must corroborate each time within the 350 ms lab bound.
        if (owners.Values.Distinct().Count()!=owners.Count) return null;
        string order=string.Concat(owners.Keys.OrderBy(id=>owners[id]));
        var witnessed=new HashSet<char>();
        foreach (var (observer,report) in views)
        {
            if (string.Concat(order.Where(report.Order.Contains))!=report.Order) return null;
            var times=report.TimesMs!;
            for (int i=0;i<times.Length;i++)
            {
                if (i>0 && times[i]<=times[i-1]) return null;
                char id=report.Order[i];
                if (id!=observer && Math.Abs(times[i]-owners[id])<=ToleranceMs) witnessed.Add(id);
            }
        }
        if (witnessed.Count!=owners.Count) return null;
        for (int i=1;i<order.Length;i++)
        {
            // Within the observation tolerance a single game cannot settle
            // the pair. Require two games to see both in the same order.
            char a=order[i-1],b=order[i];
            int required=owners[b]-owners[a]<=ToleranceMs ? 2 : 1;
            int votes=0;
            foreach (var report in views.Values)
            {
                int j=report.Order.IndexOf(a);
                if (j>=0 && j+1<report.Order.Length && report.Order[j+1]==b &&
                    Math.Abs(report.TimesMs![j]-owners[a])<=ToleranceMs &&
                    Math.Abs(report.TimesMs[j+1]-owners[b])<=ToleranceMs) votes++;
            }
            if (votes<required) return null;
        }
        return order;
    }
}
