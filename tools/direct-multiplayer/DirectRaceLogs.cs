using System.IO.Compression;
using System.Text.RegularExpressions;

namespace DiRT2VR.Multiplayer;

public static class DirectRaceLogs
{
    // Only copy known measurements. Other native records can contain a join
    // ticket, session addresses, private profile names, or filesystem paths.
    static readonly Regex NativeRecord = new(
        @"^\[tick=(\d{1,20}) thread=\d+\] (RX_REQUEST|EVENT defaults|EVENT configured|LOBBY observe|SEARCH complete|DIRECT_SELECTION|LOAD|ACT|ACT_GREEN original_return|DIRECT_RACE order|DIRECT_RACE sample|DIRECT_RACE crossing|DIRECT_RACE distance|BOOT held native-frontend-job|HUD) ");
    static readonly Regex SelectionMeasurement = new(@"(?:^| )(elapsed=[0-9]{1,5}|drivers=[2-8]|agreed=[01])(?= |$)");
    static readonly Regex SearchMeasurement = new(@"(?:^| )(elapsed=[0-9]{1,6}|count=[0-9]{1,3})(?= |$)");
    static readonly Regex HostRejection = new(
        @"^\[tick=[0-9]{1,20} thread=[0-9]{1,10}\] JOIN REJECT no consistent genuine native host identity check=(?:state|count|record|changed|duplicate|peer|conflict|key|payload|slots|properties|identity|missing|model)\z");
    static readonly Regex StartupObservation = new(
        @"^\[tick=[0-9]{1,20} thread=[0-9]{1,10}\] (?:SEARCH retry (?:empty|slots)|SEARCH timeout; no retry or synthetic completion|CAREER initialized fresh context|CAREER wait busy|CAREER REJECT (?:busy timeout|handler already owned))\z");
    static readonly Regex LoadMeasurement = new(@"(?:^| )(phase=[0-7]|vehicles_complete=[01])(?= |$)");
    static readonly Regex StartMeasurement = new(@"(?:^| )(stage=[0-9]|green=[01]|network_wait_ms=3000|gap_ms=[0-9]{1,6}|tick_called=[01]|tick_result=[0-9]{1,2})(?= |$)");
    static readonly Regex RaceObservation = new(
        @"^\[tick=[0-9]{1,20} thread=[0-9]{1,10}\] DIRECT_RACE (?:stationary_dq suppressed=1|closed ordinal=[1-8] inactive=1 hidden=1|clock gap_ms=[0-9]{1,6} elapsed_us=[0-9]{1,11} listed=[0-8] stopped=[01])\z");
    // Keep the car and result row so a failed registration can be traced
    // across games. Other entry records include session and object addresses.
    static readonly Regex EntryObservation = new(
        @"^\[tick=[0-9]{1,20} thread=[0-9]{1,10}\] (?:DIRECT_ENTRY (?:retired=[2-8] report=[0-7] state=ready|roster=confirmed|stable=4)" +
        @"|DIRECT_HISTORY (?:(?:cleared|withdrawn)=[2-8]|restored=[1-7] fresh=[2-8])" +
        @"|DIRECT_SPARE binding=ready local=[1-8] players=[2-8] records=[2-8])\z");
    static readonly Regex OrderMeasurement = new(@"(?:^| )(finishers=[1-8]{1,8})(?= |$)");
    static readonly Regex CrossingMeasurement = new(
        @"(?:^| )((?:local|session_state|player_state|clock_mode|clock_stopped|clock_laps|clock_listed|result_slot|result_status|result_kind)=-?[0-9]{1,10}|finish_us=[0-9]{1,11}|prior_ms=[0-9]{1,8})(?= |$)");
    static readonly Regex FrontendMeasurement = new(
        @"(?:^| )(calls=[0-9]{1,10}|original_called=[01])(?= |$)");
    static readonly Regex HudMeasurement = new(
        @"(?:^| )((?:status|reason)=-?[0-9]{1,2}|(?:overall|enabled|render_requested|frontend_calls|defaulted)=[01])(?= |$)");
    static readonly Regex Measurement = new(
        @"(?:^| )((?:race|class|rounds|track|location|laps|collision|defaulted|native_race|native_class|active|ready|ack|result|local|session_state|player_state|config_laps|active_laps|report|completed|current|lap[123]_ms|policy_flag|policy_reason|clock_mode|clock_stopped|clock_laps|clock_listed|result_slot|result_status|result_kind)=-?[0-9]{1,10})(?= |$)");
    static readonly Regex ExitRecord = new(
        @"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{7}Z (?:DiRT 2 stopped the clock after (?:[1-9]|1[0-9]) of (?:[2-9]|1[0-9]|20) laps\. No finish time\.|Grid receipt [1-8]/[2-8]/[A-F0-9]{64}|Green\. Requested laps: \d+\. Lap telemetry: (?:on|off)\.|First motion packet: \d+ bytes\.|Motion packets received: \d+\.|(?:Lost connection to the host|Race start cancelled|All drivers (?:confirmed the result|reported results or exited|requested return)|Both drivers (?:requested return|finished three laps)|Both PCs confirmed the race result)\. Window close sent: (?:True|False)\.|Process exited: 0x[0-9A-Fa-f]{8}\.|Motion bytes=\d+ raceSeconds=[\d.-]+ lapSeconds=[\d.-]+ lapMetres=[\d.-]+ totalMetres=[\d.-]+ lapIndex=[\d.-]+ position=(?:absent|[\d.Ee+-]+) totalLaps=(?:absent|[\d.Ee+-]+))$");

    public static void Save(string run, string destination)
    {
        destination = Path.GetFullPath(destination);
        if (!string.Equals(Path.GetExtension(destination), ".zip", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a .zip file for the race logs.");
        string temporary = Path.Combine(Path.GetDirectoryName(destination)!, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var zip = ZipFile.Open(temporary, ZipArchiveMode.Create))
            {
                int count = 0;
                foreach (string name in new[] { "direct.log", "race-exit.log" })
                {
                    string source = Path.Combine(run, name);
                    PrivateGame.PlainPath(source);
                    if (!File.Exists(source)) continue;
                    using var output = new StreamWriter(zip.CreateEntry(name).Open());
                    foreach (string line in File.ReadLines(source))
                    {
                        string? safe = name == "direct.log" ? NativeLine(line) : ExitLine(line);
                        if (safe == null) continue;
                        output.WriteLine(safe);
                        count++;
                    }
                }
                if (count == 0) throw new IOException("This race has no recorded race diagnostics to save.");
            }
            File.Move(temporary, destination, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    static string? NativeLine(string line)
    {
        if (line.Length<=256 && (DirectRaceProgress.DepartureLine.IsMatch(line) || RaceObservation.IsMatch(line) ||
            HostRejection.IsMatch(line) || StartupObservation.IsMatch(line) || EntryObservation.IsMatch(line) ||
            line.Contains("] DIRECT_RACE progress ",StringComparison.Ordinal) &&
            DirectLapProgress.Parse(line) is { } lap && lap.Advances(null,lap.Ordinal,lap.Target)))
        {
            // The parser accepts only the complete numeric provider record.
            return line[..line.IndexOf(" thread=",StringComparison.Ordinal)]+line[line.IndexOf(']')..];
        }
        var record = NativeRecord.Match(line);
        if (!record.Success) return null;
        var allowed = record.Groups[2].Value switch
        {
            "BOOT held native-frontend-job" => FrontendMeasurement,
            "SEARCH complete" => SearchMeasurement,
            "DIRECT_SELECTION" => SelectionMeasurement,
            "LOAD" => LoadMeasurement,
            "ACT" => StartMeasurement,
            "HUD" => HudMeasurement,
            "DIRECT_RACE order" => OrderMeasurement,
            "DIRECT_RACE crossing" => CrossingMeasurement,
            _ => Measurement
        };
        var fields = allowed.Matches(line, record.Length - 1).Select(m => m.Groups[1].Value).ToArray();
        return fields.Length == 0 ? null : $"[tick={record.Groups[1].Value}] {record.Groups[2].Value} {string.Join(' ', fields)}";
    }

    static string? ExitLine(string line)
    {
        if (ExitRecord.IsMatch(line)) return line;
        // Preserve the fact of these failures without exporting OS error text.
        var issue = Regex.Match(line, @"^(\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{7}Z (?:Process exited; exit code unavailable|Could not retain the process handle|Window close failed|Motion logging stopped)):");
        return issue.Success ? issue.Groups[1].Value : null;
    }
}
