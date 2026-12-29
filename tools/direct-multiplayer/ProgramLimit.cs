using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DiRT2VR;

// In multiplayer DiRT 2 takes data from other players' PCs, and it needs no other program for that. Windows is
// asked to refuse any that the game tries to start, so that a player who misuses a fault in the game can't simply
// run one. This doesn't mend such a fault, and whatever runs inside the game keeps the player's own rights.
// The limit is set from outside and stays with the game until it closes, also when the launcher closes first.
public static class ProgramLimit
{
    const int BasicLimits = 2;
    const uint ActiveProcess = 0x8;

    // VR runtimes and the neural rendering helper start programs from inside the game: those launches stay as they are.
    public static bool Applies(IDictionary<string,string?> environment) =>
        !(environment.TryGetValue("DIRT2VR_HEADSET",out var headset) && headset=="1") &&
        !environment.Keys.Any(k=>k.StartsWith("DIRT2VR_",StringComparison.OrdinalIgnoreCase) && k.EndsWith("_HELPER",StringComparison.OrdinalIgnoreCase));

    // False if Windows refuses. The game then runs as before.
    public static bool Apply(Process game)
    {
        try
        {
            using var job = CreateJobObjectW(0,null);
            var limits = new Limits { Flags=ActiveProcess, Processes=1 };
            return !job.IsInvalid && SetInformationJobObject(job,BasicLimits,ref limits,Marshal.SizeOf<Limits>()) &&
                AssignProcessToJobObject(job,game.SafeHandle);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { return false; }
    }

    // The running dirt2_game.exe of this path.
    public static bool Apply(string executable)
    {
        bool applied = false;
        foreach (var game in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executable)))
            using (game)
                try
                {
                    if (string.Equals(game.MainModule?.FileName,executable,StringComparison.OrdinalIgnoreCase)) applied |= Apply(game);
                }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { }
        return applied;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Limits
    {
        public long ProcessTime, JobTime;
        public uint Flags;
        public nuint MinimumMemory, MaximumMemory;
        public uint Processes;
        public nuint Affinity;
        public uint Priority, Scheduling;
    }

    [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
    static extern SafeFileHandle CreateJobObjectW(nint attributes,string? name);
    [DllImport("kernel32.dll",SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool SetInformationJobObject(SafeFileHandle job,int kind,ref Limits limits,int size);
    [DllImport("kernel32.dll",SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool AssignProcessToJobObject(SafeFileHandle job,SafeProcessHandle process);
}
