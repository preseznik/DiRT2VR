namespace DiRT2VR.CustomTracks;

public sealed record TrackProgress(int Percent, string Message, bool CanCancel = true);
public sealed record Layout(string Id, string Name, string Folder, string Condition, string Discipline = "Rallycross", bool Circuit = true);
public sealed record Fingerprint(string Game, string Path, string Sha256);
public sealed record PackFile(string Path, long Bytes, string Sha256);
public sealed record SessionFile(string Path, string OriginalSha256, string InstalledPath);
public sealed record LayoutSession(string LayoutId, SessionFile[] Files,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Version = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool PerformanceAssets = false);
public sealed record PackReceipt(int Schema, string Id, string Version, string MinimumLauncher,
    PackFile[] Files, LayoutSession[] Sessions, Fingerprint[] Sources,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool HighQualityAssets = false);
public sealed record ConversionProfile(string Id, string Name, string Version, string MinimumLauncher,
    long StagingBytes, long InstalledBytes,
    string[] Modes, Layout[] Layouts, Fingerprint[] Sources);

public static class AspenPack
{
    public const string Id = "aspen-rallycross";
    public const string Version = "1.1.1";
    public const string MinimumLauncher = "0.17.29";
    public const string Support = "DiRT2VR/custom-tracks/aspen-rallycross";
    public const string Receipt = Support + "/receipt.json";
    public static readonly string[] Modes = ["desktop-solo", "vr-solo", "desktop-race", "vr-race"];
    public static readonly Layout[] Layouts = [
        new("aspen-lakeside", "Lakeside", "d2vr_aspen", "Night"),
        new("aspen-lake-view", "Lake View", "d2vr_aspen_lv", "Morning sun"),
        new("aspen-snowmass-sprint", "Snowmass Sprint", "d2vr_aspen_ss", "Evening sun"),
        new("aspen-snowmass-loop", "Snowmass Loop", "d2vr_aspen_sl", "Overcast"),
        new("aspen-eagle-hill-rise", "Eagle Hill Rise", "d2vr_aspen_ehr", "Night", "Landrush"),
        new("aspen-eagle-hill-loop", "Eagle Hill Loop", "d2vr_aspen_ehl", "Night", "Landrush"),
        new("aspen-brush-creek-sprint", "Brush Creek Sprint", "d2vr_aspen_bcs", "Evening sun", "Landrush"),
        new("aspen-brush-creek-dash", "Brush Creek Dash", "d2vr_aspen_bcd", "Evening sun", "Landrush"),
        new("aspen-buttermilk-descent", "Buttermilk Descent", "d2vr_aspen_bd", "Overcast", "Head-to-head"),
        new("aspen-buttermilk-climb", "Buttermilk Climb", "d2vr_aspen_bc", "Overcast", "Head-to-head")];
    public static readonly string[] SharedTargets = ["surface_materials.xml", "database/database.bin",
        "language/language_eng.lng", "language/language_fre.lng", "language/language_ger.lng",
        "language/language_ita.lng", "language/language_jpn.lng", "language/language_pol.lng",
        "language/language_rus.lng", "language/language_spa.lng", "language/language_use.lng",
        "effects/pfx_kickup_data_set.xml", "effects/pfx_pssg_dataset.xml", "tracks/light_definitions.xml"];
    public static string[] InstallRoots => TrackPacks.Aspen.InstallRoots;
    public static Layout GetLayout(string id) => TrackPacks.Aspen.GetLayout(id);
    public static bool IsLayout(string id) => TrackPacks.Aspen.IsLayout(id);
    public static bool SupportsRace(PackReceipt receipt) => TrackPacks.Aspen.SupportsRace(receipt);
    public static void RequireMode(string id, bool vr, string mode, string car, int opponents, int laps) => TrackPacks.Aspen.RequireMode(id, vr, mode, car, opponents, laps);
    public static void Validate(ConversionProfile offer, string launcherVersion) => TrackPacks.Aspen.Validate(offer, launcherVersion);
    public static void Validate(PackReceipt receipt) => TrackPacks.Aspen.Validate(receipt);
    public static void ValidateSources(Fingerprint[] sources) => TrackPack.ValidateSources(sources);
    public static PackReceipt Read(string game, bool verify = true, CancellationToken cancel = default) => TrackPacks.Aspen.Read(game, verify, cancel);
    public static void Verify(string root, PackReceipt receipt, CancellationToken cancel = default) => TrackPacks.Aspen.Verify(root, receipt, cancel);
    public static void VerifySources(ConversionProfile offer, string dirt2, string dirt3, IProgress<TrackProgress>? progress, CancellationToken cancel) => TrackPack.VerifySources(offer, dirt2, dirt3, progress, cancel);
}

public static class TrackPacks
{
    public const string MistyHighQualityLauncher = "0.17.113";
    public const string NordHighQualityLauncher = "0.17.114";
    public static readonly TrackPack Aspen = new(AspenPack.Id, "Aspen", AspenPack.Version, AspenPack.MinimumLauncher, AspenPack.Modes, AspenPack.Layouts,
        ["surface_materials.xml", "database/database.bin", "effects/pfx_kickup_data_set.xml", "effects/pfx_pssg_dataset.xml"]);
    public static readonly TrackPack Smelter = new("smelter", "Smelter", "1.1.4", "0.17.30", ["desktop-solo", "vr-solo", "desktop-race", "vr-race"],
        [new("smelter-county-loop", "County Loop", "d2vr_smelter_0", "Morning sun"),
         new("smelter-portage-canal", "Portage Canal", "d2vr_smelter_1", "Morning sun"),
         new("smelter-houghton-sprint", "Houghton Sprint", "d2vr_smelter_2", "Wet lighting (no rain)"),
         new("smelter-waterfront-park", "Waterfront Park", "d2vr_smelter_3", "Wet lighting (no rain)"),
         new("smelter-copper-run", "Copper Run", "d2vr_smelter_6", "Evening sun", "Landrush"),
         new("smelter-maple-woods", "Maple Woods", "d2vr_smelter_7", "Evening sun", "Landrush"),
         new("smelter-atlantic-mill", "Atlantic Mill", "d2vr_smelter_8", "Morning sun", "Landrush"),
         new("smelter-coles-creek", "Cole's Creek", "d2vr_smelter_9", "Morning sun", "Landrush"),
         new("smelter-dredger-duel", "Dredger Duel", "d2vr_smelter_4", "Evening sun", "Head-to-head"),
         new("smelter-furnace-duel", "Furnace Duel", "d2vr_smelter_5", "Evening sun", "Head-to-head")], ["surface_materials.xml", "database/database.bin"]);
    public static readonly TrackPack Nordschleife = new("nordschleife", "Nordschleife", "1.0.1", "0.17.52", ["desktop-solo", "vr-solo", "desktop-race", "vr-race"],
        [new("nordschleife-daylight", "Standard circuit", "d2vr_nord_day", "Daylight"),
         new("nordschleife-overcast", "Standard circuit", "d2vr_nord_cloud", "Overcast"),
         new("nordschleife-evening", "Standard circuit", "d2vr_nord_evening", "Evening")], ["database/database.bin"]);
    public static readonly TrackPack Mizu = new("mizu-mountain", "Mizu Mountain", "1.0.2", "0.17.61", ["desktop-solo", "vr-solo", "desktop-race", "vr-race"],
        [new("mizu-mountain", "Full route · 10.4 km", "d2vr_mizu", "Daylight", "Point-to-point", Circuit: false)], ["database/database.bin"]);
    public static readonly TrackPack Misty = new("misty-loch", "Misty Loch", "1.2.1", "0.17.104", ["desktop-solo", "vr-solo", "desktop-race", "vr-race"],
        [new("misty-loch", "Full circuit · 6.45 km", "d2vr_misty", "Daylight"),
         new("misty-loch-evening", "Full circuit · 6.45 km", "d2vr_misty_evening", "Evening"),
         new("misty-loch-morning-fog", "Full circuit · 6.45 km", "d2vr_misty_morning", "Morning Fog")], ["database/database.bin", "tracks/waterdefs.xml", "dx11/shaderpack/shaderpack.pssg"]);
    public static readonly TrackPack Spa = new("spa-francorchamps", "Spa-Francorchamps", "1.0.3", "0.17.95", ["desktop-solo", "vr-solo", "desktop-race", "vr-race"],
        [new("spa-francorchamps", "GP circuit · 7 km", "d2vr_spa", "Daylight")], ["database/database.bin", "dx11/shaderpack/shaderpack.pssg"]);
    public static readonly TrackPack Pikes = new("pikes-peak", "Pikes Peak", "1.0.1", "0.17.144", ["desktop-solo", "vr-solo", "desktop-race", "vr-race"],
        [new("pikes-peak-tarmac", "Tarmac · Daylight · full course", "d2vr_pikes_tarmac", "Daylight", "Rally", Circuit: false),
         new("pikes-peak-gravel-day", "Gravel · Daylight · full course", "d2vr_pikes_gday", "Daylight", "Rally", Circuit: false),
         new("pikes-peak-gravel-alt", "Gravel · Lower sun · full course", "d2vr_pikes_galt", "Lower sun", "Rally", Circuit: false),
         new("pikes-peak-gravel-wet", "Gravel · Overcast · full course", "d2vr_pikes_gwet", "Overcast", "Rally", Circuit: false)],
        ["database/database.bin", "dx11/shaderpack/shaderpack.pssg", "dx11/shaderpack/postprocess.pssg", "postprocess/effects.xml"]);
    public static readonly TrackPack[] BuiltIn = [Aspen, Smelter, Nordschleife, Mizu, Misty, Spa, Pikes];
    internal static readonly IReadOnlyList<TrackPack> DirectRacePacks =
        Array.AsReadOnly(new[] { Spa, Aspen, Smelter, Misty, Nordschleife, Mizu, Pikes });
    static TrackPack[] external = [];
    public static TrackPack[] All => [..BuiltIn, ..external];
    public static ExternalPack[] External { get; private set; } = [];
    public static void DiscoverExternal(string game, string launcherVersion)
    {
        var found = ExternalPacks.Discover(game, launcherVersion);
        external = found.Where(p => p.Ready && p.Kind == "track").Select(p => p.TrackDefinition()).ToArray();
        External = found;
    }
    // The warm-up arena of Direct lobbies lies in a folder of its own. Known by its id, but in no list of tracks.
    static TrackPack? arena;
    public static TrackPack DiscoverArena(string root, string launcherVersion)
    {
        var found = ExternalPacks.Discover(root, launcherVersion).Where(p => p.Kind == "track").ToArray();
        if (found.Length != 1) throw new IOException("The folder does not hold exactly one track.");
        if (!found[0].Ready) throw new IOException(found[0].Problem);
        return arena = found[0].TrackDefinition();
    }
    public static readonly string[] SessionTargets = [..AspenPack.SharedTargets, "tracks/waterdefs.xml", "tracks/ornament_system_settings.xml", "tracks/tree_system_settings.xml", "dx11/shaderpack/shaderpack.pssg", "dx11/shaderpack/postprocess.pssg", "postprocess/effects.xml"];
    public static TrackPack Get(string id) => All.SingleOrDefault(p => p.Id == id) ?? throw new IOException("Unknown custom-track pack.");
    public static bool IsLayout(string? id) => All.Any(p => p.Layouts.Any(l => l.Id == id));
    public static TrackPack ForLayout(string id) => arena is { } own && own.IsLayout(id) ? own : All.SingleOrDefault(p => p.IsLayout(id)) ?? throw new IOException("Unknown custom layout.");
    public static TrackPack FromStaging(string directory)
    {
        var packs = BuiltIn.Where(p => File.Exists(SafeFiles.Inside(directory, p.Receipt))).ToArray();
        if (packs.Length != 1) throw new IOException("Conversion staging must contain exactly one known pack.");
        return packs[0];
    }
}

// Destinations and supported modes are compiled in, never supplied by a receipt.
public sealed class TrackPack
{
    public ExternalPack? External { get; }
    public string Id { get; }
    public string Name { get; }
    public string Version { get; }
    public string MinimumLauncher { get; }
    public string[] Modes { get; }
    public Layout[] Layouts { get; }
    public string[] RequiredTargets { get; }
    public string Support => External?.Support ?? "DiRT2VR/custom-tracks/" + Id;
    public string Receipt => External?.Receipt ?? Support + "/receipt.json";
    public string SourceGame => External is not null ? "external" : Id switch { "nordschleife" or "misty-loch" => "assettocorsa", "mizu-mountain" or "spa-francorchamps" => "grid2", "pikes-peak" => "dirtrally", _ => "dirt3" };
    public string SourceName => External is not null ? "External" : Id switch { "nordschleife" or "misty-loch" => "Assetto Corsa", "mizu-mountain" or "spa-francorchamps" => "GRID 2", "pikes-peak" => "DiRT Rally", _ => "DiRT 3 Complete Edition" };
    public string[] SharedTargets => Id == "pikes-peak" ? [..AspenPack.SharedTargets, "dx11/shaderpack/shaderpack.pssg", "dx11/shaderpack/postprocess.pssg", "postprocess/effects.xml"] : Id is "nordschleife" or "spa-francorchamps" ? [..AspenPack.SharedTargets, "dx11/shaderpack/shaderpack.pssg"] : Id == "misty-loch" ? [..AspenPack.SharedTargets, "tracks/waterdefs.xml", "dx11/shaderpack/shaderpack.pssg"] : Id == "smelter" ? [..AspenPack.SharedTargets, "tracks/waterdefs.xml", "tracks/ornament_system_settings.xml"] : AspenPack.SharedTargets;
    internal TrackPack(string id, string name, string version, string minimumLauncher, string[] modes, Layout[] layouts, string[] requiredTargets, ExternalPack? external = null)
    {
        External = external;
        Id = id; Name = name; Version = version; MinimumLauncher = minimumLauncher;
        Modes = modes; Layouts = layouts; RequiredTargets = requiredTargets;
    }
    public const string SelectiveBuildLauncher = "0.17.36";
    public string[] InstallRoots => Layouts.Select(l => "tracks/usa/" + l.Folder).Append(Support).ToArray();
    public Layout GetLayout(string id) => Layouts.SingleOrDefault(l => l.Id == id)
        ?? throw new IOException("This custom layout is unavailable. Select an installed layout.");
    public Layout[] SelectLayouts(IEnumerable<string>? ids)
    {
        if (ids is null) return Layouts.ToArray();
        var selected = ids.ToArray();
        if (selected.Length == 0 || selected.Distinct(StringComparer.Ordinal).Count() != selected.Length || selected.Any(id => !IsLayout(id)))
            throw new IOException("Select at least one available layout, without duplicates.");
        return Layouts.Where(l => selected.Contains(l.Id, StringComparer.Ordinal)).ToArray();
    }
    public bool Owns(Layout layout, string path) => path.StartsWith("tracks/usa/" + layout.Folder + "/", StringComparison.Ordinal) ||
        path.StartsWith(Support + "/" + layout.Id + "/", StringComparison.Ordinal);
    public Layout[] ReceiptLayouts(PackReceipt receipt) => receipt.Schema == 2
        ? SelectLayouts(receipt.Sessions?.Select(s => s?.LayoutId ?? "") ?? [])
        : (Id == AspenPack.Id || Id is "smelter" or "misty-loch") && System.Version.TryParse(receipt.Version, out var version) && version < new System.Version(1, 1, 0)
        ? Layouts.Take(Id == AspenPack.Id ? 4 : 1).ToArray() : Layouts;
    public string[] ReceiptRoots(PackReceipt receipt) => ReceiptLayouts(receipt).Select(l => "tracks/usa/" + l.Folder).Append(Support).ToArray();
    // The four duel courses have two authored start positions, not an eight-car grid.
    public int MaximumOpponents(string id, string raceStart = "auto") =>
        Id == "pikes-peak" ? (raceStart == "grid" ? 7 : 3) :
        raceStart == "grid" && SupportsStaggered(id) ? External!.Layout(id).GridMaximumOpponents :
        External?.Layout(id).MaximumOpponents ?? (GetLayout(id).Discipline == "Head-to-head" ? 1 : 7);
    public string PracticeCar(string id) => GetLayout(id).Discipline == "Landrush" ? "kin" : "sti";
    public bool IsLayout(string id) => Layouts.Any(l => l.Id == id);
    public bool SupportsStaggered(string id) => (Id == "pikes-peak" && IsLayout(id)) || External is not null && Modes.Contains("desktop-race") &&
        External.Layout(id).RaceStart == "staggered";
    public bool SupportsGridRace(string id) => Modes.Contains("desktop-race") &&
        (Id == "pikes-peak" || !SupportsStaggered(id) || External!.Layout(id).GridMaximumOpponents > 0);
    public bool SupportsRace(PackReceipt receipt, string? layoutId = null)
    {
        if (External is not null) return Modes.Contains("desktop-race") && (layoutId is null || External.Layout(layoutId).MaximumOpponents > 0);
        var sessions = receipt.Sessions.Where(s => layoutId is null || s.LayoutId == layoutId).ToArray();
        return Modes.Contains("desktop-race") && sessions.Length > 0 && sessions.All(s => System.Version.Parse(s.Version ?? receipt.Version) >= new System.Version(1, 0, 1));
    }
    public void RequireMode(string id, bool vr, string mode, string car, int opponents, int laps, string raceStart = "auto")
    {
        var layout = GetLayout(id);
        if (!layout.Circuit && laps != 1)
            throw new IOException(Name + " is point-to-point. Choose one complete run.");
        if (Id is "nordschleife" or "misty-loch" && mode == "practice" && laps != 1)
            throw new IOException(Name + " Direct practice supports one complete lap per session.");
        if (!Modes.Contains((vr ? "vr-" : "desktop-") + (mode == "race" ? "race" : "solo")))
            throw new IOException("This custom-track launch mode is unavailable.");
        if (raceStart is not ("auto" or "grid" or "staggered") ||
            (mode == "race" && ((raceStart == "grid" && !SupportsGridRace(id)) || (raceStart == "staggered" && !SupportsStaggered(id)))))
            throw new IOException("This custom-track race start is unavailable.");
        if (mode == "race" && opponents > MaximumOpponents(id, raceStart))
            throw new IOException(layout.Name + " supports at most " + MaximumOpponents(id, raceStart) + " AI opponent(s), matching the selected starting grid.");
        if (mode is not ("practice" or "race") || string.IsNullOrWhiteSpace(car) || laps is < 1 or > 20 ||
            (mode == "practice" ? opponents != 0 : opponents is < 1 or > 7))
            throw new IOException("Choose Direct practice or Race, an installed car, and one to twenty laps. Race supports one to seven opponents. LAN is unavailable.");
    }
    public void Validate(ConversionProfile offer, string launcherVersion)
    {
        if (offer is null || offer.Id != Id || !SafeFiles.Version(offer.Version) || !SafeFiles.Version(offer.MinimumLauncher) ||
            System.Version.Parse(launcherVersion) < System.Version.Parse(offer.MinimumLauncher))
            throw new IOException("Update DiRT2VR before installing this custom-track package.");
        if (offer.StagingBytes < 1024 * 1024 || offer.StagingBytes > (Id == "pikes-peak" ? 64L : 16L) * 1024 * 1024 * 1024 ||
            offer.InstalledBytes <= 0 || offer.InstalledBytes > (Id == "pikes-peak" ? 12L : 4L) * 1024 * 1024 * 1024 ||
            offer.Modes is null || !offer.Modes.SequenceEqual(Modes) ||
            offer.Layouts is null || !offer.Layouts.SequenceEqual(Layouts))
            throw new IOException("The bundled conversion tools are unsupported. Reinstall DiRT2VR.");
        ValidateSources(offer.Sources, SourceGame);
    }
    public static void ValidateSources(Fingerprint[] sources, string sourceGame = "dirt3")
    {
        if (sourceGame is not ("dirt3" or "assettocorsa" or "grid2" or "dirtrally") || sources is null || sources.Length is < 2 or > 4096 || sources.Any(f => f is null) ||
            sources.Select(f => f.Game + "/" + f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() != sources.Length ||
            sources.Any(f => (f.Game != "dirt2" && f.Game != sourceGame) || !SafeFiles.Digest(f.Sha256)))
            throw new IOException("Invalid source fingerprint inventory.");
        foreach (var f in sources) SafeFiles.Relative(f.Path);
        if (!sources.Any(f => f.Game == "dirt2") || !sources.Any(f => f.Game == sourceGame)) throw new IOException("Missing source inventory.");
    }
    public void Validate(PackReceipt receipt)
    {
        if (External is not null)
        {
            if (receipt.Id != Id || receipt.Version != Version || receipt.Sessions.Any(s => !IsLayout(s.LayoutId))) throw new IOException("External receipt does not match the selected pack.");
            return;
        }
        if (receipt is null || receipt.Schema is not (1 or 2) || receipt.Id != Id || !SafeFiles.Version(receipt.Version) || !SafeFiles.Version(receipt.MinimumLauncher) ||
            receipt.Files is null || receipt.Files.Length < (receipt.Schema == 1 && Id == AspenPack.Id ? 100 : 7) || receipt.Files.Length > 4096 || receipt.Files.Any(f => f is null) || receipt.Sessions is null || receipt.Sessions.Length != ReceiptLayouts(receipt).Length ||
            receipt.Sessions.Any(s => s is null || s.Files is null || s.Files.Any(f => f is null)) || receipt.Sessions.Select(s => s.LayoutId).Distinct().Count() != ReceiptLayouts(receipt).Length)
            throw new IOException("Unsupported custom-track receipt.");
        if (receipt.Schema == 2 && (System.Version.Parse(receipt.MinimumLauncher) < System.Version.Parse(SelectiveBuildLauncher) ||
            receipt.Sessions.Any(s => !SafeFiles.Version(s.Version!)))) throw new IOException("Invalid selective-build receipt.");
        if (receipt.Sessions.Any(s => s.PerformanceAssets) && Id != "pikes-peak")
            throw new IOException("Performance assets are supported only for Pike's Peak.");
        if (receipt.Schema == 1 && receipt.Sessions.Any(s => s.Version is not null)) throw new IOException("Invalid legacy layout version.");
        if (receipt.HighQualityAssets && (Id is not ("misty-loch" or "nordschleife") || receipt.Schema != 2 || receipt.Sessions.Length != Layouts.Length ||
            System.Version.Parse(receipt.MinimumLauncher) < System.Version.Parse(Id == "nordschleife" ? TrackPacks.NordHighQualityLauncher : TrackPacks.MistyHighQualityLauncher)))
            throw new IOException("High quality assets require all three lighting presets and a supporting launcher. Rebuild the complete pack.");
        ValidateSources(receipt.Sources, SourceGame);
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var allowedRoots = ReceiptLayouts(receipt).Select(l => "tracks/usa/" + l.Folder).Append(Support).ToArray();
        long total = 0;
        foreach (var f in receipt.Files)
        {
            SafeFiles.Relative(f.Path);
            string extension = Path.GetExtension(f.Path);
            bool supported = new[] { ".xml", ".bin", ".pssg", ".ens", ".jpk", ".vis", ".clm", ".grs", ".cqtc", ".cns", ".txt", ".lng", ".htf" }.Contains(extension) ||
                (Id is "nordschleife" or "mizu-mountain" or "misty-loch" or "spa-francorchamps" or "pikes-peak" && extension is ".nfs" or ".gssp");
            // Misty retains its full-resolution source textures in one 517 MiB bundle.
            long maximumFileBytes = Id == "pikes-peak" ? 1536L * 1024 * 1024 : Id == "misty-loch" && Layouts.Any(l => f.Path == $"tracks/usa/{l.Folder}/tracksplit.pssg") ? 768L * 1024 * 1024 : 512L * 1024 * 1024;
            if (!paths.Add(f.Path) || f.Path == Receipt || !allowedRoots.Any(p => f.Path.StartsWith(p + "/", StringComparison.Ordinal)) ||
                (receipt.Schema == 2 && !ReceiptLayouts(receipt).Any(l => Owns(l, f.Path))) ||
                !SafeFiles.Digest(f.Sha256) || f.Bytes < 0 || f.Bytes > maximumFileBytes ||
                !supported)
                throw new IOException("Invalid custom-track file: " + f.Path);
            total = checked(total + f.Bytes);
        }
        if (total > (Id == "pikes-peak" ? 12L : 4L) * 1024 * 1024 * 1024) throw new IOException("Custom-track inventory exceeds its size limit.");
        foreach (var layout in ReceiptLayouts(receipt))
        {
            foreach (var name in new[] { "track.jpk", "routesplit.pssg", "track.vis", "grids.pssg", "progress_track.xml" })
                if (!paths.Contains($"tracks/usa/{layout.Folder}/route_0/{name}")) throw new IOException("Incomplete custom layout: " + layout.Name);
            if (Id == "pikes-peak")
                foreach (string name in SessionFiles.PikesRaceFiles)
                {
                    if (!paths.Contains($"tracks/usa/{layout.Folder}/route_0/{name}")) throw new IOException("Incomplete Pikes Peak practice route.");
                    foreach (string start in new[] { "race", "grid-race" })
                        if (!paths.Contains($"{Support}/{layout.Id}/{start}/{name}")) throw new IOException("Incomplete Pikes Peak race route. Rebuild from source.");
                }
            var session = receipt.Sessions.SingleOrDefault(s => s.LayoutId == layout.Id) ?? throw new IOException("Missing layout session inventory.");
            var targets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var f in session.Files)
            {
                if (!SharedTargets.Contains(f.Path) || !targets.Add(f.Path) || !SafeFiles.Digest(f.OriginalSha256) ||
                    f.InstalledPath is null || !f.InstalledPath.StartsWith(Support + "/" + layout.Id + "/", StringComparison.Ordinal) || !paths.Contains(f.InstalledPath))
                    throw new IOException("Invalid custom session file.");
                var source = receipt.Sources.SingleOrDefault(p => p.Game == "dirt2" && p.Path == f.Path);
                if (source?.Sha256 != f.OriginalSha256) throw new IOException("Session source fingerprint mismatch.");
            }
            // Older installed Smelter receipts remain readable for rebuild/uninstall.
            if (Id == "smelter" && System.Version.Parse(session.Version ?? receipt.Version) >= new System.Version(1, 0, 1) && !targets.Contains("tracks/waterdefs.xml"))
                throw new IOException("Missing Smelter water session definition. Rebuild from source.");
            if (Id == "smelter" && System.Version.Parse(session.Version ?? receipt.Version) >= new System.Version(1, 1, 1) && !targets.Contains("tracks/ornament_system_settings.xml"))
                throw new IOException("Missing Smelter scenery session definition. Rebuild from source.");
            foreach (var required in RequiredTargets)
                if (!targets.Contains(required)) throw new IOException("Incomplete session inventory.");
            if (Id == "nordschleife" && receipt.HighQualityAssets && !targets.Contains("dx11/shaderpack/shaderpack.pssg"))
                throw new IOException("Missing Nordschleife visual shaders. Rebuild the complete pack.");
        }
    }
    public PackReceipt Read(string game, bool verify = true, CancellationToken cancel = default)
    {
        if (External is not null) return External.ReadReceipt(verify, cancel);
        var receipt = SafeFiles.ReadJson<PackReceipt>(SafeFiles.Inside(game, Receipt));
        Validate(receipt);
        if (verify) Verify(game, receipt, cancel);
        return receipt;
    }
    public void Verify(string root, PackReceipt receipt, CancellationToken cancel = default)
    {
        if (External is not null) { Validate(receipt); External.Verify(cancel); return; }
        Validate(receipt);
        foreach (var file in receipt.Files)
        {
            cancel.ThrowIfCancellationRequested();
            var path = SafeFiles.Inside(root, file.Path);
            if (!File.Exists(path) || new FileInfo(path).Length != file.Bytes || SafeFiles.Hash(path, cancel) != file.Sha256)
                throw new IOException("Custom-track file is missing or changed: " + file.Path + ". Use Manage > Rebuild from source.");
        }
    }
    public static Fingerprint[] VerifySources(ConversionProfile offer, string dirt2, string dirt3, IProgress<TrackProgress>? progress, CancellationToken cancel)
    {
        var pack=TrackPacks.Get(offer.Id);
        ValidateSources(offer.Sources, pack.SourceGame);
        var verified = new Fingerprint[offer.Sources.Length];
        for (int i = 0; i < offer.Sources.Length; i++)
        {
            cancel.ThrowIfCancellationRequested(); var source = offer.Sources[i];
            string path = SafeFiles.Inside(source.Game == "dirt2" ? dirt2 : dirt3, source.Path);
            string hash = File.Exists(path) ? SafeFiles.Hash(path, cancel) : "";
            if (hash != source.Sha256 && !KnownSourceVariant(pack.Id, source, hash))
                throw new IOException(hash == ""
                    ? $"Missing {source.Game} source file: {source.Path}. Choose the correct game folder or verify the original files in Steam."
                    // Mods such as "DiRT 2 Director's Cut" replace database.bin; tracks are built from the original.
                    : $"{source.Path} in your {(source.Game == "dirt2" ? "DiRT 2" : pack.SourceName)} folder is not the original file: a mod{(source.Game == "dirt2" ? " (such as DiRT 2 Director's Cut)" : "")} may have replaced it. Custom tracks are built from the original files. Restore it with Steam's \"Verify integrity of game files\" (this also undoes that mod's changes to it), then build and install the track again.");
            verified[i] = source with { Sha256 = hash };
            progress?.Report(new((i + 1) * 100 / offer.Sources.Length, "Checking original game files"));
        }
        return verified;
    }
    // Inspected XML-form PSSG: these two files are byte-identical after CRLF/LF normalization.
    static bool KnownSourceVariant(string pack, Fingerprint source, string hash) =>
        (pack is "nordschleife" or "mizu-mountain" or "misty-loch" or "spa-francorchamps" or "pikes-peak") && source.Game == "dirt2" &&
        source.Path == "tracks/london/battersea/track_light_anims.pssg" &&
        source.Sha256 == "BEAC14E6B3910B404640ADEC1FBE8E687F3505DF4479B8D3924DF42D03A0FD6D" &&
        hash == "7C54720E9C0921E5C1CAC46FD1C8B22DF27E80DE177FAEDACB6282AD4B06BF99";
}

