using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DiRT2VR.CustomTracks;

public static class SafeFiles
{
    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true, MaxDepth = 32 };
    public static bool Version(string value) => value is not null && Regex.IsMatch(value, @"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$");
    public static bool Digest(string value) => value is not null && value.Length == 64 && value.All(Uri.IsHexDigit);
    public static void Relative(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Length > 220 || path.Contains('\\') || path.Contains(':') ||
            path.Split('/').Any(p => p.Length == 0 || p is "." or ".." || p.EndsWith(' ') || p.EndsWith('.') ||
                p.Any(c => c < 32 || "<>\"|?*".Contains(c)) || Regex.IsMatch(p, @"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(\.|$)", RegexOptions.IgnoreCase)))
            throw new IOException("Unsafe package path: " + path);
    }
    public static void NoLinks(string path)
    {
        for (var cursor = Path.GetFullPath(path); !string.IsNullOrEmpty(cursor); cursor = Path.GetDirectoryName(cursor))
            if ((File.Exists(cursor) || Directory.Exists(cursor)) && (File.GetAttributes(cursor) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Linked files and folders are unsupported: " + cursor);
    }
    public static string Inside(string root, string relative)
    {
        Relative(relative);
        string path = Path.GetFullPath(Path.Combine(root, relative));
        if (!path.StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Package path escapes its destination.");
        NoLinks(path);
        return path;
    }
    public static string Hash(string path, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        NoLinks(path);
        using var stream = File.OpenRead(path);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(1024 * 1024);
        try {
            int count;
            while ((count = stream.Read(buffer)) != 0) { cancel.ThrowIfCancellationRequested(); hash.AppendData(buffer, 0, count); }
            cancel.ThrowIfCancellationRequested();
            return Convert.ToHexString(hash.GetHashAndReset());
        } finally { System.Buffers.ArrayPool<byte>.Shared.Return(buffer); }
    }
    public static T ReadJson<T>(string path)
    {
        NoLinks(path);
        if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Manifest is too large.");
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) ?? throw new IOException("Manifest is empty."); }
        catch (JsonException e) { throw new IOException("Manifest is invalid.", e); }
    }
    public static void WriteJson<T>(string path, T value) => Atomic(path, JsonSerializer.SerializeToUtf8Bytes(value, Json));
    public static void Atomic(string path, byte[] bytes)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        Exception? failure = null;
        try
        {
            NoLinks(path); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes); stream.Flush(true); }
            var attributes = File.Exists(path) ? File.GetAttributes(path) : (FileAttributes?)null;
            // Move-overwrite rejects read-only destinations, even for administrators.
            // Give the replacement the original flags before the atomic rename.
            if (attributes.HasValue) File.SetAttributes(temporary, attributes.Value);
            bool readOnly = attributes.HasValue && (attributes.Value & FileAttributes.ReadOnly) != 0;
            Exception? replaceFailure = null;
            try
            {
                if (readOnly) SetReadOnly(path, false);
                Replace(temporary, path);
            }
            catch (Exception ex) { replaceFailure = ex; throw; }
            finally
            {
                try { if (readOnly && File.Exists(path)) SetReadOnly(path, true); }
                catch (Exception ex) when (replaceFailure != null) { RecordCleanup(replaceFailure, ex); }
            }
        }
        catch (Exception ex)
        {
            failure = ex;
            Annotate(ex, path, "replace");
            throw;
        }
        finally
        {
            // Only remove this call's uncommitted file; retain the original error.
            try { if (File.Exists(temporary)) { SetReadOnly(temporary, false); File.Delete(temporary); } }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (failure != null) RecordCleanup(failure, ex);
                else { Annotate(ex, temporary, "remove temporary file"); throw; }
            }
        }
    }
    // Windows refuses to replace a file while any program has it open, as a virus scanner does
    // for a moment after each write. Give it up to 1.5 s; missing rights show up earlier, when
    // the temporary file is created.
    private static void Replace(string temporary, string path)
    {
        const int sharingViolation = unchecked((int)0x80070020);
        for (int wait = 50; ; wait *= 2)
        {
            try { File.Move(temporary, path, true); return; }
            catch (Exception ex) when (wait <= 800 && (ex is UnauthorizedAccessException || ex.HResult == sharingViolation)) { Thread.Sleep(wait); }
        }
    }
    // Callers must establish ownership and validate any expected content hash first.
    public static void DeleteOwned(string path)
    {
        bool readOnly = false;
        try
        {
            NoLinks(path);
            if (!File.Exists(path)) return;
            readOnly = (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0;
            if (readOnly) SetReadOnly(path, false);
            File.Delete(path);
        }
        catch (Exception ex)
        {
            try { if (readOnly && File.Exists(path)) SetReadOnly(path, true); }
            catch (Exception cleanup) { RecordCleanup(ex, cleanup); }
            Annotate(ex, path, "delete");
            throw;
        }
    }
    private static void RecordCleanup(Exception primary, Exception cleanup)
    {
        primary.Data["DiRT2VR.Cleanup"] = (primary.Data["DiRT2VR.Cleanup"] as string ?? "") + cleanup + Environment.NewLine;
    }
    private static void Annotate(Exception ex, string path, string operation)
    {
        ex.Data["DiRT2VR.Target"] = path;
        ex.Data["DiRT2VR.FileOperation"] = operation;
    }
    public static void SetReadOnly(string path, bool readOnly)
    {
        try
        {
            NoLinks(path);
            var attributes = File.GetAttributes(path);
            var updated = readOnly ? attributes | FileAttributes.ReadOnly : attributes & ~FileAttributes.ReadOnly;
            if (updated != attributes) File.SetAttributes(path, updated);
        }
        catch (Exception ex) { Annotate(ex, path, "restore/set read-only protection"); throw; }
    }
    public static IEnumerable<string> Tree(string root)
    {
        NoLinks(root);
        foreach (var path in Directory.EnumerateFileSystemEntries(root))
        {
            NoLinks(path);
            if (Directory.Exists(path)) { foreach (var child in Tree(path)) yield return child; }
            else yield return path;
        }
    }
    public static void RequireClosed()
    {
        if (GameRunning(wait: true)) throw new IOException("Close DiRT 2 before installing, rebuilding or changing custom tracks.");
    }
    // Any DiRT 2 on this PC: its graphics settings are shared. A game that has ended can stay in Windows' list for good
    // when a driver never answers it; it stops counting after a while. An ordinary one is still letting go of its files then.
    static readonly TimeSpan EndingTime = TimeSpan.FromSeconds(5);
    static readonly System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> ending = new();
    public static bool GameRunning(bool wait = false) => Running(wait, "dirt2", "dirt2_game");   // wait: give a game that is just ending its time first
    internal static bool Running(bool wait, params string[] names)
    {
        while (true)
        {
            bool open = false, last = false;
            foreach (var game in names.SelectMany(name => System.Diagnostics.Process.GetProcessesByName(name)))
                using (game)
                    if (!Ended(game)) open = true;
                    else if (DateTime.UtcNow - ending.GetOrAdd(game.Id, _ => DateTime.UtcNow) < EndingTime) last = true;
            if (open || !last) return open;
            if (!wait) return true;
            Thread.Sleep(100);
        }
    }
    internal static bool Ended(System.Diagnostics.Process process)
    {
        try { if (process.HasExited) return true; }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }   // not ours to ask: it counts
        ending.TryRemove(process.Id, out _);
        return false;
    }
    public static void DeleteWorkTree(string parent, string relative)
    {
        // Only call for this operation's private staging directory, after its
        // process has exited. Resolve and reject links before deleting anything.
        string root = Inside(parent, relative);
        if (!Directory.Exists(root)) return;
        var files = Tree(root).ToArray();
        var directories = Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).OrderByDescending(p => p.Length).ToArray();
        foreach (var directory in directories) NoLinks(directory);
        foreach (var file in files)
        {
            // Older converters copied read-only source flags into their private
            // work directories. Only clear that flag inside the validated tree.
            DeleteOwned(file);
        }
        foreach (var directory in directories) Directory.Delete(directory);
        Directory.Delete(root);
    }
}
