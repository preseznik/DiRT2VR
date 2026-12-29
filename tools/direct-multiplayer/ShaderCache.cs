using System.Text;

namespace DiRT2VR;

// NVIDIA's driver maps a game's whole DirectX shader cache file into the game. DiRT 2 is a 32-bit game, so once
// its cache file has grown to 512 MB the sound engine's start-up memory no longer fits and the game closes while
// loading, without an error. The driver rebuilds the cache, so an oversized DiRT 2 cache file is removed before
// every launch, Direct multiplayer's included. Only files whose header names dirt2_game.exe are touched; other
// programs' caches are left alone.
public static class ShaderCache
{
    public const long LimitBytes = 512L * 1024 * 1024;
    const int NameOffset = 13;

    public static string[] Folders()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return [Path.Combine(local, "NVIDIA", "DXCache"), Path.Combine(Path.GetDirectoryName(local)!, "LocalLow", "NVIDIA", "DXCache")];
    }

    // The DiRT 2 cache files at or above the limit. Unreadable files are skipped.
    public static List<string> Oversized(IEnumerable<string> folders, long limit = LimitBytes)
    {
        var result = new List<string>();
        foreach (string folder in folders.Where(Directory.Exists))
            foreach (string file in Directory.EnumerateFiles(folder, "*.nvph"))
                try { if (new FileInfo(file).Length >= limit && IsDirt2(file)) result.Add(file); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return result;
    }

    // "nvph", then the owning program's file name, NUL-terminated, at byte 13 (byte 12 varies between files).
    public static bool IsDirt2(string file)
    {
        var header = new byte[64];
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var read = header.AsSpan(0, stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false));
        return read.StartsWith("nvph"u8) && read.Length > NameOffset && read[NameOffset..].StartsWith("dirt2_game.exe\0"u8);
    }

    // Removes the oversized DiRT 2 cache files and returns how many. A file that cannot be removed stops the launch
    // with its location, since the game would close while loading anyway.
    public static int Clear(IEnumerable<string> folders, long limit = LimitBytes)
    {
        var files = Oversized(folders, limit);
        foreach (string file in files)
            try { File.Delete(file); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new IOException("NVIDIA's shader cache for DiRT 2 has grown too large, which closes the game while it loads, and DiRT2VR could not remove it. Close DiRT 2 and delete " + file + ", or clear the shader cache with the NVIDIA app.", ex);
            }
        return files.Count;
    }
}
