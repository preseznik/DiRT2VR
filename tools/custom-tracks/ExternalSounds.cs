using System.Globalization;
using System.Text;

namespace DiRT2VR.CustomTracks;

// A sound of a layout's own, played by DiRT2VR through the game's audio engine in Direct sessions (src/pack_sounds.cpp).
// File: a 16-bit mono PCM WAV under payload/sounds/, read from the pack and never installed into the game.
// Position in game metres; full volume up to Near, silent from Reach on. Without Every it is a loop; with it, it plays
// once every Every seconds, first at At, on the clock that runs the moving effects. With Every -1 it plays where and when a
// wrecking ball hits a car, louder for a harder hit.
public sealed record ExternalSound(string File, double[] Position, double Near, double Reach, double Volume = 1,
    double Every = 0, double At = 0, ExternalTurn? Turn = null);
// Position goes round Hub on Axis with the pack's moving scenery: the three numbers a turning part carries.
public sealed record ExternalTurn(double[] Hub, double[] Axis, double Rpm);

public static class ExternalSounds
{
    public const string Folder = "payload/sounds/";
    public const int Maximum = 64;
    public const double OnHit = -1;
    // Of all the files one list uses: they stay in the 32-bit game's memory for the whole session.
    public const long MaximumBytes = 8 * 1024 * 1024;
    // The samples of a WAV file: where they are, and how fast they play.
    public sealed record Wave(long Offset, int Bytes, int Rate) { public double Seconds => Bytes / 2.0 / Rate; }

    internal static bool IsFile(string path) => path.StartsWith(Folder, StringComparison.Ordinal) && Path.GetExtension(path) == ".wav";

    // Every list a layout can play, one at a time: its own, and that of each lighting choice with one of its own.
    internal static IEnumerable<ExternalSound[]> Lists(ExternalLayout layout) =>
        new[] { layout.Sounds }.Concat((layout.Conditions ?? []).Select(c => c?.Sounds)).OfType<ExternalSound[]>();

    internal static void Validate(ExternalSound[] sounds, ExternalFile[] files, HashSet<string> used)
    {
        static bool Within(double value, double least, double most) => value >= least && value <= most;
        static bool Point(double[]? p) => p is { Length: 3 } && p.All(v => Within(v, -50000, 50000));
        if (sounds.Length is < 1 or > Maximum) throw new IOException("Invalid external sound list.");
        foreach (var sound in sounds)
        {
            if (sound?.File is null || !IsFile(sound.File) || !files.Any(f => f.Path == sound.File))
                throw new IOException("External sound needs a WAV file of the pack under " + Folder + ".");
            if (!Point(sound.Position) || !Within(sound.Near, 1, 5000) || !Within(sound.Reach, 1, 5000) || sound.Near >= sound.Reach || !Within(sound.Volume, .001, 1) ||
                sound.Every is not (0 or OnHit) && !Within(sound.Every, .5, 3600) || !(sound.At == 0 || sound.At > 0 && sound.At < sound.Every))
                throw new IOException("Invalid place, reach, volume or time of external sound: " + sound.File);
            if (sound.Turn is { } turn && (!Point(turn.Hub) || !Point(turn.Axis) || Math.Abs(turn.Axis.Sum(v => v * v) - 1) > .01 ||
                !Within(turn.Rpm, -10000, 10000) || Speed(sound.Position, turn) > 250)) // well below the speed of sound, for the Doppler shift
                throw new IOException("Invalid turn of external sound, or faster than 250 m/s: " + sound.File);
            used.Add(sound.File);
        }
        if (files.Where(f => sounds.Any(s => s.File == f.Path)).Sum(f => f.Bytes) > MaximumBytes)
            throw new IOException("One list of external sounds exceeds 8 MiB.");
    }

    // Metres a second along the circle: the distance from the axis times the turning speed.
    static double Speed(double[] place, ExternalTurn turn)
    {
        double[] arm = [place[0] - turn.Hub[0], place[1] - turn.Hub[1], place[2] - turn.Hub[2]], axis = turn.Axis;
        double[] across = [axis[1] * arm[2] - axis[2] * arm[1], axis[2] * arm[0] - axis[0] * arm[2], axis[0] * arm[1] - axis[1] * arm[0]];
        return Math.Sqrt(across.Sum(v => v * v)) * Math.Abs(turn.Rpm) * Math.PI / 30;
    }

    // Checks the files themselves (their headers only), once they are known to be there.
    internal static void CheckFiles(string root, ExternalSound[] sounds)
    {
        foreach (var group in sounds.GroupBy(s => s.File))
        {
            var wave = Read(SafeFiles.Inside(root, group.Key));
            // With room for the Doppler shift: driving away from a sound stretches it, and one still playing is not started again.
            if (group.Any(s => s.Every > 0 && s.Every < wave.Seconds * 1.25))
                throw new IOException("External sound needs an Every of at least 1.25 times its length: " + group.Key);
        }
    }

    public static Wave Read(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new BinaryReader(stream);
        byte[] head = reader.ReadBytes(12);
        int rate = 0;
        if (Encoding.ASCII.GetString(head).StartsWith("RIFF", StringComparison.Ordinal) && Encoding.ASCII.GetString(head).EndsWith("WAVE", StringComparison.Ordinal))
            while (stream.Position + 8 <= stream.Length)
            {
                string name = Encoding.ASCII.GetString(reader.ReadBytes(4));
                long size = reader.ReadUInt32(), start = stream.Position;
                if (start + size > stream.Length) break;
                if (name == "fmt " && size >= 16)
                {
                    bool mono = reader.ReadUInt16() == 1 & reader.ReadUInt16() == 1; // plain PCM, one channel
                    rate = reader.ReadInt32();
                    stream.Position += 6;
                    if (!mono || reader.ReadUInt16() != 16 || rate is < 8000 or > 48000) break;
                }
                else if (name == "data")
                {
                    if (rate == 0 || size < 2 || size % 2 != 0) break;
                    return new(start, checked((int)size), rate);
                }
                stream.Position = start + size + size % 2;
            }
        throw new IOException("Unsupported external sound (use a 16-bit mono PCM WAV of 8000 to 48000 Hz): " + Path.GetFileName(path));
    }

    // What the DLL is told (src/pack_sound_list.h): the pack's folder, then a line per sound with numbers and its file.
    // The place of the samples is among the numbers, so WAV headers are read here only. Six decimals keep the longest list
    // within the 32,767 characters of an environment variable.
    public static string List(string root, ExternalSound[] sounds)
    {
        var text = new StringBuilder(Path.GetFullPath(root));
        foreach (var sound in sounds)
        {
            var wave = Read(SafeFiles.Inside(root, sound.File));
            var turn = sound.Turn ?? new([0, 0, 0], [0, 1, 0], 0);
            double[] numbers = [wave.Offset, wave.Bytes, wave.Rate, sound.Near, sound.Reach, sound.Volume, .. sound.Position,
                sound.Every, sound.At, .. turn.Hub, .. turn.Axis, turn.Rpm];
            text.Append('\n').AppendJoin(' ', numbers.Select(n => n.ToString("0.######", CultureInfo.InvariantCulture))).Append(' ').Append(sound.File);
        }
        return text.ToString();
    }
}
