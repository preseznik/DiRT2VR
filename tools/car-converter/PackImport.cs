using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using DiRT2VR.CustomTracks;

namespace DiRT2VR.CustomCars;

// A track or car found in a ZIP, or the reason why the ZIP has none that can be installed.
public sealed class PackOffer
{
    internal PackOffer(string archive) => (Archive, Name) = (archive, Path.GetFileName(archive));
    public string Archive { get; }
    public string Kind { get; internal set; } = ""; // "track", "car", or empty without a pack
    public string Id { get; internal set; } = "";   // as in the launcher's lists, e.g. external-track-bedlam or f04
    public string Name { get; internal set; }
    public string Version { get; internal set; } = "";
    public string Author { get; internal set; } = "";
    public string Description { get; internal set; } = "";
    public int Layouts { get; internal set; }
    public string Problem { get; internal set; } = "";
    public string Warning { get; internal set; } = "";
    public string? InstalledVersion { get; internal set; } // null: not installed; empty: installed, but damaged
    public bool SameContents { get; internal set; }
    public bool CanInstall => Problem.Length == 0;
    public bool Older => InstalledVersion is { Length: > 0 } installed && PackImport.Number(Version) < PackImport.Number(installed);
    public bool External => Manifest is not null;
    public string Folder => GameRoot.TrimEnd('/'); // an external pack's own folder in the DiRT 2 folder
    public long Bytes => Files.Sum(f => f.Bytes);
    // Where the pack's files are in the ZIP, and where they belong in the DiRT 2 folder. Files are relative to both.
    internal string ArchiveRoot = "", GameRoot = "";
    internal PackFile[] Files = [];
    internal ExternalManifest? Manifest;
}

// The counterpart of PackExport, and of the ZIPs that authors make by hand. Only files in a pack's own inventory
// ever leave the ZIP, each checked against its size and SHA-256, and only to the pack's own folders.
public static class PackImport
{
    const string ManifestName = "manifest.json", WorkFolder = "DiRT2VR/pack-install";
    const string Incomplete = "This ZIP holds only a part of a DiRT2VR pack. Download it again.";
    const string Damaged = "This isn't a ZIP file, or its download is incomplete. Download it again.";
    const string Unreadable = "The ZIP is damaged, or packed in a way that DiRT2VR can't read. Download it again, or extract it yourself.";
    // Versions are checked before, but only for digits: a number can still be too large.
    internal static Version Number(string version) => System.Version.TryParse(version, out var number) ? number : new(0, 0, 0);

    // Reads the ZIPs without writing anything. checkGameFiles also compares the original files that a pack needs.
    public static PackOffer[] Inspect(IEnumerable<string> archives, string game, string launcherVersion, bool checkGameFiles = true, CancellationToken cancel = default)
    {
        var offers = new List<PackOffer>();
        foreach (string archive in archives)
        {
            cancel.ThrowIfCancellationRequested();
            try { offers.AddRange(Read(archive, launcherVersion)); }
            catch (Exception ex) when (ex is not OperationCanceledException) { offers.Add(new(archive) { Problem = Reason(ex) }); }
        }
        foreach (var group in offers.Where(o => o.CanInstall).GroupBy(o => o.Id))
            foreach (var spare in group.OrderByDescending(o => Number(o.Version)).Skip(1))
                spare.Problem = "The same or a newer version of this pack is in the list already.";
        Compare(offers, game, launcherVersion, checkGameFiles, cancel);
        return offers.ToArray();
    }

    static string Reason(Exception ex) => ex switch
    {
        InvalidDataException or EndOfStreamException => Unreadable,
        JsonException => "The pack's description can't be read. Download it again, or ask its author.",
        IOException or UnauthorizedAccessException => ex.Message,
        _ => "The pack's description isn't valid. Ask its author."
    };

    static List<PackOffer> Read(string archive, string launcherVersion)
    {
        if (Directory.Exists(archive)) throw new IOException("This is a folder. Choose the pack's ZIP file instead.");
        if (Path.GetExtension(archive).ToLowerInvariant() is ".rar" or ".7z")
            throw new IOException("DiRT2VR can only read ZIP files. Extract this file yourself, then copy its DiRT2VR folder into your DiRT 2 folder.");
        using var zip = Open(archive);
        var entries = Entries(zip);
        var found = new List<PackOffer>();
        // The folder around a manifest doesn't matter: some ZIPs start at DiRT2VR, others at the pack itself.
        foreach (string name in entries.Keys.Where(n => Named(n, ManifestName)))
        {
            string root = name[..^ManifestName.Length];
            if (entries.Keys.Any(n => n.StartsWith(root + "payload/", StringComparison.OrdinalIgnoreCase)))
                found.Add(External(archive, root, entries, launcherVersion));
        }
        // Tracks and the car that DiRT2VR builds, saved with Export pack ZIP.
        foreach (var pack in TrackPacks.BuiltIn)
            foreach (string name in entries.Keys.Where(n => Named(n, pack.Receipt)))
                found.Add(Built(new(archive) { Kind = "track", Id = pack.Id, Name = pack.Name, ArchiveRoot = name[..^pack.Receipt.Length] }, entries, bytes =>
                {
                    var receipt = Json<PackReceipt>(bytes);
                    pack.Validate(receipt);
                    if (Number(receipt.MinimumLauncher) > Number(launcherVersion))
                        throw new IOException("Update DiRT2VR to " + receipt.MinimumLauncher + " or later for this pack.");
                    return (receipt.Version, receipt.Sessions.Length, pack.Receipt, receipt.Files);
                }));
        foreach (string name in entries.Keys.Where(n => Named(n, CarPack.Receipt)))
            found.Add(Built(new(archive) { Kind = "car", Id = CarPack.Code, Name = CarPack.Name, ArchiveRoot = name[..^CarPack.Receipt.Length] }, entries, bytes =>
            {
                var receipt = Json<CarReceipt>(bytes);
                CarPack.Validate(receipt);
                return (receipt.Version, 0, CarPack.Receipt, receipt.Files);
            }));
        return found.Count > 0 ? found : throw new IOException(Unknown(entries.Keys));
    }

    // Why a ZIP without a pack can't be used, as far as its names tell.
    static string Unknown(ICollection<string> names)
    {
        if (names.Any(n => Named(n, "DiRT2VR.exe"))) return "This is DiRT2VR itself, not a track or car. Extract it into your DiRT 2 folder to install or update it.";
        if (names.Any(n => n.Contains("payload/", StringComparison.OrdinalIgnoreCase) || n.Contains("DiRT2VR/custom-", StringComparison.OrdinalIgnoreCase))) return Incomplete;
        if (names.FirstOrDefault(n => Path.GetExtension(n).ToLowerInvariant() is ".zip" or ".rar" or ".7z") is { } inner)
            return "This ZIP holds another archive, " + Path.GetFileName(inner) + ". Extract the ZIP, then install the one inside.";
        if (names.Any(n => n.Split('/')[..^1].Any(folder => folder.ToLowerInvariant() is "cars" or "tracks" or "interiors")))
            return "This looks like a mod that replaces DiRT 2's own files, not a track or car for DiRT2VR.";
        return "There is no DiRT2VR track or car in this ZIP.";
    }

    static PackOffer External(string archive, string root, Dictionary<string, ZipArchiveEntry> entries, string launcherVersion)
    {
        var offer = new PackOffer(archive) { ArchiveRoot = root };
        try
        {
            byte[] bytes = Bytes(entries[root + ManifestName], 2 * 1024 * 1024);
            Describe(offer, bytes);
            var manifest = ExternalPacks.Parse(bytes, launcherVersion);
            if (manifest.Kind is not ("track" or "car")) throw new IOException("This pack is neither a track nor a car.");
            ExternalPacks.Validate(manifest, manifest.Kind, manifest.Id, launcherVersion);
            offer.Kind = manifest.Kind; offer.Id = "external-" + manifest.Kind + "-" + manifest.Id; offer.Manifest = manifest;
            offer.Layouts = manifest.Layouts.Sum(l => Math.Max(1, l.Conditions?.Length ?? 0));
            offer.GameRoot = ExternalPacks.RelativeFolder(manifest.Kind) + "/" + manifest.Id + "/";
            offer.Files = [.. manifest.Files.Select(f => new PackFile(f.Path, f.Bytes, f.Sha256.ToUpperInvariant())), Listed(ManifestName, bytes)];
            RequireFiles(offer, entries);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { offer.Problem = Reason(ex); }
        return offer;
    }

    // Names the pack even if this launcher can't use it, for example because it needs a newer one.
    static void Describe(PackOffer offer, byte[] manifest)
    {
        try
        {
            using var document = JsonDocument.Parse(manifest);
            string Text(string name, int maximum) => document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty(name, out var value) &&
                value.ValueKind == JsonValueKind.String && value.GetString() is { } text && text.Length <= maximum && !text.Any(char.IsControl) ? text.Trim() : "";
            if (Text("Name", 100) is { Length: > 0 } name) offer.Name = name;
            offer.Author = Text("Author", 100); offer.Description = Text("Description", 1000); offer.Version = Text("Version", 20);
        }
        catch (JsonException) { } // Parse reports it.
    }

    static PackOffer Built(PackOffer offer, Dictionary<string, ZipArchiveEntry> entries, Func<byte[], (string Version, int Layouts, string Receipt, PackFile[] Files)> read)
    {
        try
        {
            string receiptName = offer.ArchiveRoot + (offer.Kind == "car" ? CarPack.Receipt : TrackPacks.Get(offer.Id).Receipt);
            byte[] bytes = Bytes(entries[receiptName], 4 * 1024 * 1024);
            var pack = read(bytes);
            offer.Version = pack.Version; offer.Layouts = pack.Layouts;
            offer.Files = [.. pack.Files, Listed(pack.Receipt, bytes)];
            RequireFiles(offer, entries);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { offer.Problem = Reason(ex); }
        return offer;
    }

    static void Compare(List<PackOffer> offers, string game, string launcherVersion, bool checkGameFiles, CancellationToken cancel)
    {
        if (!offers.Any(o => o.CanInstall)) return;
        var installed = ExternalPacks.Discover(game, launcherVersion);
        // Track folders and car codes in use: two packs with the same one would block each other.
        static IEnumerable<string> Claims(ExternalManifest m) => m.Kind == "car" ? ["car " + m.Car!.Code] : m.Layouts.Select(l => "track " + l.Folder);
        var claimed = installed.Where(p => p.Ready).Select(p => (p.Id, p.Name, Claims: Claims(p.Manifest!).ToArray())).ToList();
        foreach (var offer in offers.Where(o => o.CanInstall))
        {
            cancel.ThrowIfCancellationRequested();
            try { CompareOne(offer); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { offer.Problem = ex.Message; }
        }
        void CompareOne(PackOffer offer)
        {
            if (offer.Manifest is not { } manifest) { CompareBuilt(offer, game); return; }
            var current = installed.FirstOrDefault(p => p.Id.Equals(offer.Id, StringComparison.OrdinalIgnoreCase));
            if (current is not null)
            {
                offer.InstalledVersion = current.Manifest?.Version is { } version && SafeFiles.Version(version) ? version : "";
                offer.SameContents = current.Ready && current.ManifestHash == offer.Files[^1].Sha256;
            }
            var claims = Claims(manifest).ToArray();
            var other = claimed.FirstOrDefault(p => p.Id != offer.Id && p.Claims.Intersect(claims, StringComparer.OrdinalIgnoreCase).Any());
            if (other.Name is not null)
                offer.Problem = other.Name + (offer.Kind == "car" ? " already uses this car's code" : " already uses this track's folder") + ", so the two can't be installed together.";
            else if (manifest.Car is { } car && !ExternalSession.Pending(game) && new[] { "cars/", "interiors/" }.Select(folder => SafeFiles.Inside(game, folder + car.Code)).Any(folder => Directory.Exists(folder) && SafeFiles.Tree(folder).Any()))
                offer.Problem = "DiRT 2 already has another car with this car's code, " + car.Code + ".";
            else
            {
                claimed.Add((offer.Id, offer.Name, claims));
                if (checkGameFiles) offer.Warning = ChangedOriginals(manifest, game, cancel);
            }
        }
    }

    static void CompareBuilt(PackOffer offer, string game)
    {
        string receipt = SafeFiles.Inside(game, offer.Files[^1].Path);
        if (!File.Exists(receipt)) return;
        offer.InstalledVersion = "";
        try
        {
            offer.InstalledVersion = offer.Kind == "car" ? CarPack.Read(game, false).Version : TrackPacks.Get(offer.Id).Read(game, false).Version;
            offer.SameContents = SafeFiles.Hash(receipt) == offer.Files[^1].Sha256;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    static string ChangedOriginals(ExternalManifest manifest, string game, CancellationToken cancel)
    {
        var changed = manifest.Dependencies.Where(d =>
        {
            string path = SafeFiles.Inside(game, d.Path);
            return !File.Exists(path) || !SafeFiles.Hash(path, cancel).Equals(d.Sha256, StringComparison.OrdinalIgnoreCase);
        }).Select(d => d.Path).ToArray();
        if (changed.Length == 0) return "";
        return "It needs original DiRT 2 files that are missing or changed here: " + string.Join(", ", changed.Take(3)) + (changed.Length > 3 ? " and " + (changed.Length - 3) + " more" : "") +
            ". It can be installed, but won't start until they are restored. Steam does that with Verify integrity of game files.";
    }

    // Unpacks one offer below an empty staging folder, laid out like the DiRT 2 folder.
    public static void Extract(PackOffer offer, string staging, string launcherVersion, Action<TrackProgress>? progress = null, CancellationToken cancel = default)
    {
        if (!offer.CanInstall) throw new IOException(offer.Problem);
        try
        {
            using var zip = Open(offer.Archive);
            var entries = Entries(zip);
            RequireFiles(offer, entries);
            long total = Math.Max(1, offer.Bytes), done = 0;
            int lastPercent = -1;
            byte[] buffer = new byte[1024 * 1024];
            foreach (var file in offer.Files)
            {
                string target = SafeFiles.Inside(staging, offer.GameRoot + file.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                using var input = entries[offer.ArchiveRoot + file.Path].Open();
                using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long bytes = 0;
                int count;
                while ((count = input.Read(buffer)) > 0)
                {
                    cancel.ThrowIfCancellationRequested();
                    bytes += count; done += count;
                    // A ZIP can hold more than its directory says: never write past the pack's own inventory.
                    if (bytes > file.Bytes) break;
                    output.Write(buffer, 0, count); hash.AppendData(buffer, 0, count);
                    int percent = (int)Math.Min(99, done * 100 / total);
                    if (percent == lastPercent) continue;
                    lastPercent = percent;
                    progress?.Invoke(new(percent, "Extracting " + Path.GetFileName(file.Path)));
                }
                if (bytes != file.Bytes || Convert.ToHexString(hash.GetHashAndReset()) != file.Sha256)
                    throw new IOException("A file in the ZIP is damaged: " + file.Path + ". Download the ZIP again.");
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException) { throw new IOException(Unreadable, ex); }
        if (offer.External) Only(staging, launcherVersion); // also reads what only the files themselves tell, such as its sounds
    }

    // Runs in the file worker, on a folder that Extract filled.
    public static void Install(string game, string staging, string launcherVersion)
    {
        SafeFiles.RequireClosed();
        if (File.Exists(SafeFiles.Inside(staging, CarPack.Receipt))) CarInstallation.Install(game, staging);
        else if (TrackPacks.BuiltIn.Any(p => File.Exists(SafeFiles.Inside(staging, p.Receipt)))) PackInstallation.Install(game, staging, launcherVersion);
        else InstallExternal(game, staging, launcherVersion);
    }

    static ExternalPack Only(string root, string launcherVersion)
    {
        var packs = ExternalPacks.Discover(root, launcherVersion);
        if (packs.Length != 1) throw new IOException("The extracted files don't hold exactly one pack.");
        if (!packs[0].Ready) throw new IOException(packs[0].Problem);
        return packs[0];
    }

    // The checked copy is complete beside the installed packs before the installed one moves, so the pack's folder
    // always holds the whole old version or the whole new one.
    static void InstallExternal(string game, string staging, string launcherVersion)
    {
        Tidy(game);
        var pack = Only(staging, launcherVersion);
        string id = Guid.NewGuid().ToString("N"), work = SafeFiles.Inside(game, WorkFolder + "/" + id);
        string target = SafeFiles.Inside(game, pack.Support), fresh = SafeFiles.Inside(work, "new/" + pack.Support), old = SafeFiles.Inside(work, "old/" + pack.Support);
        try
        {
            foreach (string path in pack.Manifest!.Files.Select(f => f.Path).Append(ManifestName)) Copy(pack.Root, fresh, path);
            Only(SafeFiles.Inside(work, "new"), launcherVersion).Verify();
            bool replaces = Directory.Exists(target);
            if (replaces)
            {
                foreach (string path in Additions(target, pack.Manifest, launcherVersion)) Copy(target, fresh, path);
                Directory.CreateDirectory(Path.GetDirectoryName(old)!);
                Move(target, old);
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                Move(fresh, target);
            }
            catch
            {
                if (replaces) Move(old, target);
                throw;
            }
        }
        finally { Tidy(game); }
    }

    // Windows refuses to move a folder while any program has a file in it open, as a virus scanner does for a moment
    // with new files (SafeFiles.Atomic waits for the same reason).
    static void Move(string from, string to)
    {
        for (int wait = 50; ; wait *= 2)
        {
            try { Directory.Move(from, to); return; }
            catch (Exception ex) when (wait <= 1600 && ex is IOException or UnauthorizedAccessException) { Thread.Sleep(wait); }
        }
    }

    static void Copy(string from, string to, string path)
    {
        string target = SafeFiles.Inside(to, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(SafeFiles.Inside(from, path), target, false);
    }

    // Files in an installed pack's folder that belong to neither version, such as the player's notes. They stay.
    static string[] Additions(string folder, ExternalManifest next, string launcherVersion)
    {
        var known = next.Files.Select(f => f.Path).Append(ManifestName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        try { known.UnionWith(ExternalPacks.Parse(File.ReadAllBytes(SafeFiles.Inside(folder, ManifestName)), launcherVersion).Files.Select(f => f.Path)); }
        catch (Exception ex) when (ex is IOException or JsonException or ArgumentNullException or NullReferenceException) { } // Without a readable list, every other file stays.
        return SafeFiles.Tree(folder).Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).Where(f => !known.Contains(f)).ToArray();
    }

    // Removes work folders, also those of an installation that was cut off. If that was between its two moves, the
    // pack's old version goes back first.
    static void Tidy(string game)
    {
        string root = SafeFiles.Inside(game, WorkFolder);
        if (!Directory.Exists(root)) return;
        foreach (string work in Directory.EnumerateDirectories(root).Where(d => Guid.TryParseExact(Path.GetFileName(d), "N", out _)).ToArray())
            try
            {
                foreach (string kind in new[] { "track", "car" })
                {
                    string kept = SafeFiles.Inside(work, "old/" + ExternalPacks.RelativeFolder(kind));
                    if (!Directory.Exists(kept)) continue;
                    foreach (string pack in Directory.EnumerateDirectories(kept).ToArray())
                    {
                        string target = SafeFiles.Inside(game, ExternalPacks.RelativeFolder(kind) + "/" + Path.GetFileName(pack));
                        if (!Directory.Exists(target)) Move(pack, target);
                    }
                }
                SafeFiles.DeleteWorkTree(root, Path.GetFileName(work));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // In use: the next installation tries again.
    }

    static ZipArchive Open(string archive)
    {
        var stream = new FileStream(archive, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            _ = zip.Entries; // reads the ZIP's directory
            return zip;
        }
        catch (Exception ex)
        {
            stream.Dispose();
            if (ex is InvalidDataException or EndOfStreamException) throw new IOException(Damaged, ex);
            throw;
        }
    }

    static Dictionary<string, ZipArchiveEntry> Entries(ZipArchive zip)
    {
        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in zip.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (!name.EndsWith('/') && !entries.TryAdd(name, entry)) throw new IOException("This ZIP holds two files with the same name: " + name);
        }
        return entries;
    }

    static bool Named(string entry, string name) => entry.EndsWith(name, StringComparison.OrdinalIgnoreCase) && (entry.Length == name.Length || entry[^(name.Length + 1)] == '/');

    static void RequireFiles(PackOffer offer, Dictionary<string, ZipArchiveEntry> entries)
    {
        foreach (var file in offer.Files)
        {
            if (!entries.TryGetValue(offer.ArchiveRoot + file.Path, out var entry) || entry.Length != file.Bytes)
                throw new IOException("A file is missing from the ZIP or incomplete: " + file.Path + ". Download the ZIP again.");
            RequireReadable(entry);
        }
    }

    static void RequireReadable(ZipArchiveEntry entry)
    {
        if (entry.IsEncrypted) throw new IOException("This ZIP is protected by a password. Extract it yourself, or ask for one without a password.");
    }

    static byte[] Bytes(ZipArchiveEntry entry, int maximum)
    {
        RequireReadable(entry);
        if (entry.Length > maximum) throw new IOException("The pack's description is too large.");
        using var stream = entry.Open();
        byte[] bytes = new byte[entry.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    static PackFile Listed(string path, byte[] bytes) => new(path, bytes.LongLength, Convert.ToHexString(SHA256.HashData(bytes)));
    static T Json<T>(byte[] bytes) => JsonSerializer.Deserialize<T>(bytes, SafeFiles.Json) ?? throw new IOException("The pack's description is empty.");
}
