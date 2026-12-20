using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using DiRT2VR.Profiles;

namespace DiRT2VR.Multiplayer;

internal sealed record Asset(string path, long size, string sha256);

internal static class PrivateGame
{
    internal static void PlainPath(string path)
    {
        for (string? p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p))
            if ((File.Exists(p) || Directory.Exists(p)) && (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Direct cannot use a linked file or folder: " + p);
    }

    internal static string Hash(string path)
    {
        using var f = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(f));
    }

    internal static List<Asset> StockAssets()
    {
        using var packed = typeof(PrivateGame).Assembly.GetManifestResourceStream("DirectStockAssets")!;
        using var plain = new GZipStream(packed, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<List<Asset>>(plain)!;
    }

    const string LiveConfig = "dirt2_game.exe.cfg";
    static readonly Lazy<Asset> StockConfig = new(() => StockAssets().Single(a => a.path == LiveConfig));
    internal static byte[] ReadConfig(string install)
    {
        var path = Path.Combine(install, LiveConfig);
        PlainPath(path);
        if (!File.Exists(path)) throw new IOException($"Missing {LiveConfig}. Check the stock game folder.");
        var stock = StockConfig.Value;
        if (new FileInfo(path).Length > stock.size) throw new IOException($"Unexpected size for {LiveConfig}. Check the stock game folder.");
        byte[] bytes = File.ReadAllBytes(path);
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        // PC5070 has the system-link flag enabled. Normalize only this exact
        // variant, in memory, and still require the stock digest on output.
        if (hash == "0BCA362016A123B7E84B17019F63B093188387B4AD40FCC918094FC3439D3B16")
        {
            var text = System.Text.Encoding.ASCII.GetString(bytes);
            bytes = System.Text.Encoding.ASCII.GetBytes(text.Replace("<enableCrossPlatformSystemLink>true<", "<enableCrossPlatformSystemLink>false<"));
        }
        if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(stock.sha256, StringComparison.OrdinalIgnoreCase))
            throw new IOException($"Modified {LiveConfig}. Check the stock game folder. SHA-256 {hash}");
        return bytes;
    }

    internal static void CheckSetup(string install, string userRoot)
    {
        var cached = Path.Combine(userRoot, "Direct", "game", LiveConfig);
        PlainPath(cached);
        if (!File.Exists(cached) || new FileInfo(cached).Length != StockConfig.Value.size ||
            !Hash(cached).Equals(StockConfig.Value.sha256, StringComparison.OrdinalIgnoreCase)) ReadConfig(install);
        ReadCareer(userRoot, null);
    }

    internal static List<Asset> RequiredAssets(string install)
    {
        var assets = StockAssets();
        int wrapperIndex = assets.FindIndex(a => a.path == "dirt2.exe");
        var wrapper = Path.Combine(install, "dirt2.exe");
        PlainPath(wrapper);
        var wrapperHash = Hash(wrapper);
        if (wrapperHash == "9D0F5716CBD0235155C638119E0C35607E6FD00CFDB97E4D7F9DC1091F3DB618")
        {
            assets[wrapperIndex] = new("dirt2.exe", 73728, wrapperHash);
            assets.Add(new("dirt2o.exe", 6055256, "7FC1077FBFCEA64236A4FDE0D76058A469960D7D2269C2C0834E0902A9E67E49"));
            assets.Add(new("rld.dll", 91648, "9BBC2FE0CA23C404357A985300CBFEFBAD6ADCD7DEA091F5B4CEBE36163E5484"));
        }
        else if (!string.Equals(wrapperHash, assets[wrapperIndex].sha256, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Unsupported dirt2.exe for Direct. SHA-256 " + wrapperHash);
        return assets;
    }

    // Exclude only catalogued, race-specific content. Cars share physics and
    // setup files, and several routes can share one physical track folder.
    internal static List<Asset> RaceAssets(List<Asset> stock, Grid grid)
    {
        var cars = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var driver in grid.Drivers)
        {
            string? code = driver.CustomCar is { } custom ? custom.Donor() : DirectStockCatalog.CarCodes.GetValueOrDefault(driver.Car);
            if (code == null || !DirectStockCatalog.StockCarCodes.Contains(code))
                throw new IOException("Missing stock car or custom car donor for Direct.");
            cars.Add(code);
        }

        // Custom circuits may reference stock scenery outside their own folder.
        var skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (grid.Layout == null && DirectStockCatalog.TrackFolders.TryGetValue(grid.Track, out var selected))
        {
            skip.UnionWith(DirectStockCatalog.TrackFolders.Values);
            skip.Remove(selected);
        }
        return stock.Where(a =>
        {
            string path = a.path;
            if (path.StartsWith("tracks/", StringComparison.Ordinal))
                return !skip.Any(folder => path.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
            if (path.EndsWith(".pssg", StringComparison.OrdinalIgnoreCase) &&
                (path.StartsWith("cars/", StringComparison.Ordinal) || path.StartsWith("interiors/", StringComparison.Ordinal)))
            {
                string code = path.Split('/')[1];
                return !DirectStockCatalog.StockCarCodes.Contains(code) || cars.Contains(code);
            }
            return true;
        }).ToList();
    }

    internal static string Prepare(string install, string cache, Grid grid, Action<string> status, CancellationToken cancel)
    {
        var root = Path.Combine(cache, "game");
        PlainPath(root);
        Directory.CreateDirectory(root);
        PrivateVrRenderer.Recover(cache);
        PrivateClasses.Recover(cache);
        PrivateCars.Recover(cache);
        PrivateCircuit.Recover(cache);
        var stock = RequiredAssets(install);
        var assets = RaceAssets(stock, grid);
        // Keep verified files from previous grids, including old full caches.
        // They are checked again when a race needs them.
        var allowed = stock.Select(a => Path.GetFullPath(Path.Combine(root,a.path))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        allowed.Add(Path.Combine(root,"xlive.dll"));
        var dirs = new Stack<DirectoryInfo>();
        dirs.Push(new DirectoryInfo(root));
        while (dirs.TryPop(out var dir))
        {
            cancel.ThrowIfCancellationRequested();
            PlainPath(dir.FullName);
            // The root and every parent directory have already been checked.
            // Windows returns type and link attributes with this directory entry.
            foreach (var entry in dir.EnumerateFileSystemInfos())
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Direct cannot use a linked file or folder: " + entry.FullName);
                if (entry is DirectoryInfo child) dirs.Push(child);
                else if (!allowed.Contains(entry.FullName)) throw new IOException("Unexpected file in the Direct cache: " + entry.FullName);
            }
        }

        var staging = Path.Combine(cache, Guid.NewGuid().ToString("N") + ".tmp");
        long total = assets.Sum(a => a.size), done = 0, lastUpdate = 0;
        int copied = 0;
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            for (int i = 0; i < assets.Count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                var a = assets[i];
                if (i == 0 || elapsed.ElapsedMilliseconds - lastUpdate >= 1000)
                {
                    status($"Preparing game files… {done * 100 / total}% ({i:N0} checked, {copied:N0} copied)");
                    lastUpdate = elapsed.ElapsedMilliseconds;
                }
                done += a.size;
                string to = Path.Combine(root,a.path), from = Path.Combine(install,a.path);
                // A previously verified private copy is independently hash-checked on reuse.
                if (File.Exists(to) && new FileInfo(to).Length == a.size && Hash(to).Equals(a.sha256,StringComparison.OrdinalIgnoreCase)) continue;
                PlainPath(from);
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                if (a.path == LiveConfig) File.WriteAllBytes(staging, ReadConfig(install));
                else if (a.path is "tracks/baja/baja_iron/track_light_anims.pssg" or "tracks/london/battersea/track_light_anims.pssg" or "tracks/usa/la_stadium/track_light_anims.pssg"
                    && new FileInfo(from).Length < a.size)
                {
                    byte[] bytes = File.ReadAllBytes(from);
                    using var output = File.Create(staging);
                    for (int j = 0; j < bytes.Length; j++)
                    {
                        if (bytes[j] == 10 && (j == 0 || bytes[j-1] != 13)) output.WriteByte(13);
                        output.WriteByte(bytes[j]);
                    }
                }
                else File.Copy(from,staging,true);
                if (new FileInfo(staging).Length != a.size || !Hash(staging).Equals(a.sha256,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Direct needs the stock game file " + a.path + ". Found SHA-256 " + Hash(from));
                File.Move(staging,to,true);
                copied++;
            }
        }
        finally { File.Delete(staging); }
        status($"Verified {assets.Count:N0} files, copied {copied:N0} in {elapsed.Elapsed.TotalSeconds:N1} s. Preparing the race…");
        return root;
    }

    static string ReadCareer(string userRoot, string? run)
    {
        var store = new ProfileStore(Path.Combine(Path.GetDirectoryName(userRoot)!, "profiles"));
        var id = store.LoadSelection(Path.Combine(userRoot,"profile-selection.json"));
        string docs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"My Games","DiRT2");
        var root = id == ProfileStore.CurrentCareer ? docs : store.ProfileRoot(id);
        var directory = Path.Combine(root,"savegame","Autosave0");
        var records = ProfileStore.ReadAutosave(directory);
        if (run != null)
        {
            directory = Path.Combine(run,"career","savegame","Autosave0");
            Directory.CreateDirectory(directory);
            foreach (var (file, bytes) in records) File.WriteAllBytes(Path.Combine(directory, file), bytes);
        }
        var name = ProfileDetails.Inspect(directory).Name;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 63 || name.Any(c => c < 32 || c > 126))
            throw new IOException("Select a readable existing career before starting Direct.");
        return name;
    }

    internal static string Snapshot(string userRoot, string run)
    {
        var name = ReadCareer(userRoot, run);
        string docs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"My Games","DiRT2");
        var hardware = Path.Combine(run,"Documents","My Games","DiRT2","hardwaresettings");
        Directory.CreateDirectory(hardware);
        foreach (var file in new[]{"hardware_settings_config.xml","hardware_settings_info.xml"})
        {
            var src = Path.Combine(docs,"hardwaresettings",file);
            PlainPath(src);
            if (File.Exists(src)) File.Copy(src,Path.Combine(hardware,file));
        }
        return name;
    }
}
