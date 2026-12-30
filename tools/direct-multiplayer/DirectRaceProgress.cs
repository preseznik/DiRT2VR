using System.Text;
using System.Text.RegularExpressions;

namespace DiRT2VR.Multiplayer;

// The provider writes lap reports and official clock results independently.
internal sealed class DirectRaceProgress
{
    internal int RequiredLaps { get; }
    volatile Driver[] drivers;
    internal Driver Local => drivers[1];
    internal Driver Peer => drivers[0];
    static readonly Regex OrderLine = new(@"^\[tick=[0-9]+ thread=[0-9]+\] DIRECT_RACE order finishers=([1-8]{1,8})$");
    internal static readonly Regex DepartureLine = new(@"^\[tick=[0-9]{1,20} thread=[0-9]{1,10}\] DIRECT_RACE departure ordinal=([1-8]) inactive=1 hidden=1\z");
    readonly SortedSet<char> departures = [];
    internal string Departures { get { lock (departures) return string.Concat(departures); } }
    string? order;

    // Only the stopped race clock supplies places. A timed lap, a participant
    // slot or the order of TCP messages cannot substitute for that evidence.
    internal string ConfirmedOrder(string receipt)
    {
        if (string.IsNullOrEmpty(order) || receipt.Length!=68) return "";
        bool confirmed=order.Contains(receipt[0]) ? Local.ClockFinish :
            Local.StationaryDnf || (Local.MissedFinish && LocalResultReady);
        return confirmed ? order : "";
    }

    // Optional evidence for a remote car that skipped the finish line. The
    // times follow the reported order. Slots and physical rows vary by game.
    internal DirectFinishReport FinishReport(string receipt,DirectGridReceipt? grid,int offsetMs=0)
    {
        string order=ConfirmedOrder(receipt);
        string absent=Departures;
        var native=new DirectFinishReport(order,absent,null);
        int count=drivers.Length;
        if (order.Length==0 || grid?.Finish(count)!=receipt) return native;
        var times=new int[order.Length];
        int stale=-1;
        string dnfs="";
        for (int id=1;id<=count;id++)
        {
            char ordinal=(char)('0'+id);
            if (absent.Contains(ordinal)) continue;
            var driver=drivers[grid.ReportIndex(id,count)];
            int position=order.IndexOf(ordinal);
            if (position<0)
            {
                if (driver.StationaryDnf || driver.MissedFinish) dnfs+=ordinal;
                else if (ordinal==receipt[0] || !driver.UnlistedFinalLap) return native;
            }
            else if (driver.TotalMs is int total)
            {
                if (total+offsetMs is <=0 or >=86400000) return native;
                times[position]=total+offsetMs;
            }
            else if (driver.FinishAtPreviousSplit)
            {
                // A duplicated start-line crossing can freeze a remote clock at
                // the previous lap. Never let it rank that car or replace its
                // owner's result. Reconciliation still needs independent clocks.
                if (ordinal==receipt[0] || stale>=0) return new("",absent,null);
                stale=position;
            }
            else return native;
        }
        if (stale>=0) return new(order.Remove(stale,1),absent,[..times[..stale],..times[(stale+1)..]],dnfs);
        return new(order,absent,times,dnfs);
    }

    internal DirectRaceProgress(int requiredLaps = 3,int count = 2)
    {
        if (!Grid.ValidLaps(requiredLaps)) throw new ArgumentOutOfRangeException(nameof(requiredLaps));
        RequiredLaps = requiredLaps;
        if (count is <2 or >Grid.Limit) throw new ArgumentOutOfRangeException(nameof(count));
        drivers=Enumerable.Range(0,count).Select(_=>new Driver(requiredLaps,count)).ToArray();
    }

    // Publish the enlarged array only after the games agree. Preserve the
    // local and original remote samples, including prior lap evidence.
    internal void ExtendGrid(int count)
    {
        if (count<=drivers.Length || count>Grid.Limit) return;
        var expanded=drivers.Concat(Enumerable.Range(drivers.Length,count-drivers.Length)
            .Select(_=>new Driver(RequiredLaps,count))).ToArray();
        foreach (var driver in expanded) driver.Capacity=count;
        drivers=expanded;
    }

    internal sealed class Driver(int requiredLaps,int count=2)
    {
        internal volatile int Capacity=count;
        int timedLaps = -1;
        internal int Completed => ClockFinish ? requiredLaps : timedLaps;
        readonly int[] times = new int[3];
        bool sawDriving, leftEarly, sawDistance, inconsistentTarget, policy, timedFinish;
        (int Session, int Player) sampleState, resultState;
        bool matchingTarget, endedShort, clockFinish, clockDnf;
        int flag = -1, reason = -1;
        internal int ResultSlot { get; private set; } = -1;
        bool MatchingResult => sawDriving && matchingTarget && !inconsistentTarget && sampleState == resultState;
        internal bool ClockFinish => MatchingResult && clockFinish && !endedShort && !policy && flag == 0;
        long finishUs;
        int priorMs;
        internal int? TotalMs
        {
            get
            {
                if (!ClockFinish || finishUs is <1000 or >=86400000000) return null;
                int ms=(int)(finishUs/1000);
                return times.Take(requiredLaps-1).Any(t=>t>=ms) ? null : ms;
            }
        }
        internal bool FinishAtPreviousSplit => ClockFinish && requiredLaps is >=2 and <=4 &&
            timedLaps==requiredLaps-1 && finishUs>=1000 &&
            times[requiredLaps-2]*1000L-finishUs is >=0 and <=DirectFinishReport.ToleranceMs*1000L;

        internal int? FinalLapMs
        {
            get
            {
                if (requiredLaps==1 || TotalMs is not int total) return null;
                int split=requiredLaps<=4 ? times[requiredLaps-2] : priorMs;
                if (split<=0 || split>=total || times.Take(requiredLaps-2).Any(t=>t>=split)) return null;
                return total-split;
            }
        }
        internal bool StationaryDnf => MatchingResult && clockDnf && flag == 1 && reason == 1;
        internal bool MissedFinish => MatchingResult && clockDnf && !policy && flag==0 && !Finished;
        internal bool Finished => timedFinish || ClockFinish;
        bool unlistedFinalLap;
        internal bool UnlistedFinalLap => MatchingResult && unlistedFinalLap && !policy && flag==0 && !Finished;
        int shortLaps;
        internal string? EarlyStop => MatchingResult && !policy && flag==0 && !Finished &&
            shortLaps>0 && shortLaps==timedLaps
            ? $"DiRT 2 stopped the clock after {shortLaps} of {requiredLaps} laps. No finish time." : null;

        internal void Sample(int session, int player, int config, int active, int report,
            int completed, int first, int second, int third, int policyFlag, int policyReason)
        {
            sampleState = (session, player);
            matchingTarget = config == requiredLaps && active == requiredLaps;
            flag = policyFlag;
            reason = policyReason;
            if (config >= 0 && config != requiredLaps || active >= 0 && active != requiredLaps) inconsistentTarget = true;
            if (policyFlag == 1) policy = true;
            if (player == 1) sawDriving = true;
            // A point-to-point route can mark its start as a finish-type timing gate.
            // Only a listed, stopped-clock result can credit the single run.
            if (requiredLaps == 1)
            {
                if (report == 1 && completed >= 0) timedLaps = 0;
                return;
            }
            if (!leftEarly && report == 1 && completed >= 0 && completed <= requiredLaps)
            {
                timedLaps = Math.Max(timedLaps, completed);
                if (completed >= 1 && first > 0) times[0] = first;
                if (completed >= 2 && second > 0) times[1] = second;
                if (completed >= 3 && third > 0) times[2] = third;
                if (sawDriving && requiredLaps <= times.Length && completed == requiredLaps && times.Take(requiredLaps).All(t => t > 0)) sawDistance = true;
            }
            if (player is 2 or 3 or 4 && sawDriving && !sawDistance)
                leftEarly = true;
            if (sawDistance && !leftEarly && !policy && !inconsistentTarget && policyFlag == 0 &&
                matchingTarget && player is 3 or 4 && session is 3 or 4 or 5 or 7)
                timedFinish = true;
        }

        internal void Crossing(int session, int player, int mode, int stopped, int laps, int listed,
            int slot, int status, int kind, long elapsedUs=0, int previousMs=0)
        {
            if (requiredLaps == 1 && !sawDriving) return;
            resultState = (session, player);
            int previousSlot = ResultSlot;
            ResultSlot = slot;
            bool final = session is 3 or 5 && player is 3 or 4 && mode == 1 && stopped == 1 && slot>=0 && slot<Capacity;
            bool shortOfFinish = laps >= 0 && laps < requiredLaps;
            if (final && listed == 0 && shortOfFinish) endedShort = true;
            // After the last opponent leaves the game can record status 0/2
            // with an empty finish list. Keep the lap count, never award a place.
            unlistedFinalLap = final && listed==0 && laps==requiredLaps-1 && status==0 && kind==2;
            shortLaps = final && listed==0 && shortOfFinish && status==0 && kind==2 ? laps : 0;
            clockFinish = final && listed == 1 && laps == requiredLaps && status == 0 && kind == 2;
            finishUs = clockFinish ? elapsedUs : 0;
            priorMs = clockFinish ? previousMs : 0;
            // After the clock stops, an unplaced car can coast across the line.
            // Keep its DNF only while the same final result record still says 1/1.
            clockDnf = final && status==1 && kind==1 && (listed==0 && shortOfFinish ||
                clockDnf && previousSlot==slot && listed==1 && laps==requiredLaps);
        }

        static string Time(int ms) => $"{ms/60000}:{ms/1000%60:00}.{ms%1000:000}";

        internal string Summary(string name,int offsetMs=0)
        {
            if (MissedFinish) return $"{name} — Did not finish before the race clock stopped.";
            if (EarlyStop is string stopped) return $"{name} — {stopped}";
            string total = TotalMs is int ms && ms+offsetMs is >0 and <86400000
                ? $"Total {Time(ms+offsetMs)}." : "Finish time unavailable.";
            if (requiredLaps == 1)
            {
                if (ClockFinish) return $"{name} — Run finished. {total}";
                if (StationaryDnf) return $"{name} — Disqualified for standing still.";
                return $"{name} — Run finish unconfirmed.";
            }
            if (ClockFinish)
            {
                string final = FinalLapMs is int lap ? $" Final lap {Time(lap)}." : "";
                string splits = string.Join(" / ", times.Take(requiredLaps-1).TakeWhile(t=>t>0).Select(t=>Time(t+offsetMs)));
                string recorded = splits.Length>0 ? $" Splits {splits}." : "";
                return $"{name} — Finished. {requiredLaps} of {requiredLaps} laps recorded. {total}{final}{recorded}";
            }
            if (StationaryDnf && Completed<0) return $"{name} — Disqualified for standing still.";
            if (Completed < 0) return $"{name} — lap count unavailable.";
            var laps = times.Take(Completed).Select(t => t <= 0 ? "—" : Time(t));
            string timing = string.Join(" / ", laps);
            string outcome = Finished ? "Finished. " : StationaryDnf ? "Disqualified for standing still. " : "";
            return $"{name} — {outcome}{Completed} of {requiredLaps} laps recorded" + (timing.Length == 0 ? "." : $" ({timing}).");
        }
    }

    static readonly Regex SampleLine = new(@"^\[tick=[0-9]+ thread=[0-9]+\] DIRECT_RACE sample local=([0-7]) session_state=(-?\d+) player_state=(-?\d+) config_laps=(-?\d+) active_laps=(-?\d+) report=(-?\d+) completed=(-?\d+) current=-?\d+ lap1_ms=(-?\d+) lap2_ms=(-?\d+) lap3_ms=(-?\d+) policy_flag=(-?\d+) policy_reason=(-?\d+)$", RegexOptions.CultureInvariant);
    static readonly Regex CrossingLine = new(@"^\[tick=[0-9]+ thread=[0-9]+\] DIRECT_RACE crossing local=([0-7]) session_state=(-?\d+) player_state=(-?\d+) clock_mode=(-?\d+) clock_stopped=(-?\d+) clock_laps=(-?\d+) clock_listed=(-?\d+) result_slot=(-?\d+) result_status=(-?\d+) result_kind=(-?\d+)(?: finish_us=([0-9]{1,11})(?: prior_ms=([0-9]{1,8}))?)?$", RegexOptions.CultureInvariant);
    internal bool SawSample { get; private set; }
    internal DirectLapProgress? LatestLap { get; private set; }
    // The warm-up arena, where no line is crossed: when this game's clock began, in the time all its games share.
    static readonly Regex OriginLine = new(@"^\[tick=[0-9]+ thread=[0-9]+\] DIRECT_RACE origin us=([0-9]{1,18}) elapsed_us=[0-9]{1,18}\z", RegexOptions.CultureInvariant);
    long originUs;
    internal long OriginUs => Interlocked.Read(ref originUs);
    internal bool LocalResultReady => Local.Finished ||
        ((Local.StationaryDnf || Local.MissedFinish) && drivers.Any(d=>d.ClockFinish && d.ResultSlot!=Local.ResultSlot));

    internal void RecordDeparture(char ordinal)
    {
        lock (departures)
            if (ordinal>='1' && ordinal-'0'<=drivers.Length) departures.Add(ordinal);
    }

    // Report indices are process-local. Index 1 always belongs to this game.
    // Replace only the detached car's sample buffer, never a survivor's.
    internal void ReplaceRemote(int ordinal,int report)
    {
        lock (departures)
        {
            if (report is <0 or 1 || report>=drivers.Length || ordinal<2 || ordinal>drivers.Length ||
                !departures.Remove((char)('0'+ordinal)))
                throw new InvalidOperationException("No matching remote departure.");
            var next=(Driver[])drivers.Clone();
            next[report]=new Driver(RequiredLaps,next.Length);
            drivers=next;
        }
    }

    // Called after unanimous native retirement. The following ExtendGrid
    // gives the new driver an empty sample history at the same ordinal.
    internal void RetireLast(int count)
    {
        lock (departures)
        {
            if (drivers.Length!=count || count<=2 || !departures.Remove((char)('0'+count)))
                throw new InvalidOperationException("No matching last driver departure.");
            drivers=drivers[..^1];
            foreach (var driver in drivers) driver.Capacity=count-1;
        }
    }

    internal void RecordOrder(string next)
    {
        if (next.Any(c=>c<'1' || c-'0'>drivers.Length) || next.Distinct().Count()!=next.Length) order="";
        else if (order==null || order==next) order=next;
        else if (!AppendedAfterStop(next)) order="";
    }

    // DiRT 2 can append the sole remaining DNF to the clock list after
    // publishing the results. Never add a place or accept a reordered list.
    bool AppendedAfterStop(string next)
    {
        var absent=Departures;
        if (string.IsNullOrEmpty(order) || next.Length!=order.Length+1 ||
            !next.StartsWith(order,StringComparison.Ordinal) || next.Length+absent.Length!=drivers.Length ||
            next.Any(absent.Contains)) return false;
        return drivers.Count(d=>d.MissedFinish && d.ResultSlot==order.Length)==1 &&
            drivers.Where(d=>d.ClockFinish).Select(d=>d.ResultSlot).Order().SequenceEqual(Enumerable.Range(0,order.Length));
    }

    internal void Accept(string line)
    {
        if (line.Contains("] DIRECT_RACE progress ",StringComparison.Ordinal))
        {
            var value=DirectLapProgress.Parse(line);
            if (value!=null && value.Ordinal<=drivers.Length && value.Advances(LatestLap,value.Ordinal,RequiredLaps))
                LatestLap=value;
            return;
        }
        if (line.Contains("] DIRECT_RACE origin ",StringComparison.Ordinal))
        {
            if (OriginLine.Match(line) is { Success:true } origin) Interlocked.Exchange(ref originUs,long.Parse(origin.Groups[1].ValueSpan));
            return;
        }
        if (line.Contains("] DIRECT_RACE departure ",StringComparison.Ordinal))
        {
            var ordinal=DepartureLine.Match(line).Groups[1].Value;
            if (ordinal.Length==1) RecordDeparture(ordinal[0]);
            return;
        }
        if (line.Contains("] DIRECT_RACE order ",StringComparison.Ordinal))
        {
            RecordOrder(OrderLine.Match(line).Groups[1].Value);
            return;
        }
        bool sample = line.Contains("] DIRECT_RACE sample ", StringComparison.Ordinal);
        if (!sample && !line.Contains("] DIRECT_RACE crossing ", StringComparison.Ordinal)) return;
        var match = (sample ? SampleLine : CrossingLine).Match(line);
        if (!match.Success) return;
        Span<int> fields = stackalloc int[12];
        for (int i = 0; i < (sample ? 12 : 10); i++)
            if (!int.TryParse(match.Groups[i+1].ValueSpan, out fields[i])) return;
        // A confirmed retirement can shrink the array on the lobby thread.
        // Keep the bounds check and the write on the same roster.
        var roster=drivers;
        if (fields[0]>=roster.Length) return;
        var driver = roster[fields[0]];
        if (!sample)
        {
            long.TryParse(match.Groups[11].ValueSpan,out long elapsedUs);
            int.TryParse(match.Groups[12].ValueSpan,out int previousMs);
            driver.Crossing(fields[1],fields[2],fields[3],fields[4],fields[5],fields[6],fields[7],fields[8],fields[9],elapsedUs,previousMs);
            return;
        }
        SawSample=true;
        driver.Sample(fields[1],fields[2],fields[3],fields[4],fields[5],fields[6],fields[7],
            fields[8],fields[9],fields[10],fields[11]);
    }

    internal void RecordSample(int index,int session,int player,int configured,int active,int report,
        int completed,int first,int second,int third,int flag,int reason)
    {
        SawSample=true;
        drivers[index].Sample(session,player,configured,active,report,completed,first,second,third,flag,reason);
    }

    internal sealed class Tail(string path, DirectRaceProgress progress) : IDisposable
    {
        StreamReader? reader;
        readonly char[] buffer = new char[4096];
        readonly StringBuilder partial = new();
        bool skipLine;

        internal void Poll()
        {
            try
            {
                reader ??= new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
                int count;
                while ((count = reader.Read(buffer, 0, buffer.Length)) > 0)
                    for (int i = 0; i < count; i++)
                    {
                        char c = buffer[i];
                        if (c == '\n')
                        {
                            if (!skipLine) progress.Accept(partial.ToString());
                            partial.Clear();
                            skipLine = false;
                        }
                        else if (c != '\r' && !skipLine)
                        {
                            if (partial.Length == 512) skipLine = true;
                            else partial.Append(c);
                        }
                    }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { /* Missing measurements must never interrupt driving. */ }
        }

        public void Dispose() => reader?.Dispose();
    }
}
