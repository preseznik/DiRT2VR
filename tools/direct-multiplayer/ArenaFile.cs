using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using DiRT2VR.CustomTracks;

namespace DiRT2VR.Multiplayer;

// The warm-up arena is a file of its own at each release, for the players who want it. Which file belongs to this version is
// written in warm-up-arena.json, so everyone in a lobby has the same one.
public sealed record ArenaFile(string File, long Size, string Sha256)
{
    public static ArenaFile Current { get; } = Read();
    public string Megabytes => (Size/1e6).ToString("0.0",CultureInfo.InvariantCulture)+" MB";

    static ArenaFile Read()
    {
        using var stream=typeof(ArenaFile).Assembly.GetManifestResourceStream("WarmUpArena")!;
        return JsonSerializer.Deserialize<ArenaFile>(stream)!;
    }

    // With the player's own files: an update of DiRT2VR leaves it there, and only another arena is downloaded again.
    public static string Home(string userRoot) => SafeFiles.Inside(userRoot,"warm-up-arena");
    internal string Folder(string userRoot) => Path.Combine(Home(userRoot),Sha256[..12]);

    // The checked download becomes the arena of this PC. An interrupted one is noticed when the arena is read.
    internal void Unpack(string zip,string userRoot)
    {
        string home=Home(userRoot), folder=Folder(userRoot);
        try
        {
            SafeFiles.DeleteWorkTree(home,Path.GetFileName(folder));
            ZipFile.ExtractToDirectory(zip,folder);
        }
        finally { System.IO.File.Delete(zip); }
        // Nothing else belongs here: arenas of earlier versions, and the rest of a download that never ended.
        try
        {
            foreach (var old in Directory.GetDirectories(home).Where(d=>d!=folder)) SafeFiles.DeleteWorkTree(home,Path.GetFileName(old));
            foreach (var rest in Directory.GetFiles(home)) System.IO.File.Delete(rest);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
