namespace DiRT2VR.Multiplayer;

// Both event names are generated on the PC that owns the game. A lobby
// message can never specify an event, path or process to open or close.
internal sealed class DirectEntryGate : IDisposable
{
    internal string Key { get; }=Guid.NewGuid().ToString("N");
    readonly EventWaitHandle ready,release;
    volatile bool waiting;
    // The game is ready and waits for its launcher.
    internal bool Waiting => waiting;

    internal DirectEntryGate()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        EventWaitHandle Create(string suffix)
        {
            var handle=new EventWaitHandle(false,EventResetMode.ManualReset,
                $@"Local\DiRT2VR.Entry.{Key}.{suffix}",out var created);
            if (created) return handle;
            handle.Dispose();
            throw new IOException("An entry event is already in use.");
        }
        ready=Create("ready");
        try { release=Create("release"); }
        catch { ready.Dispose();throw; }
    }

    internal async Task WaitAsync(Task<int?> game,CancellationToken cancel)
    {
        while (!ready.WaitOne(0))
        {
            if (game.IsCompleted)
            {
                await game;
                throw new IOException("DiRT 2 closed before the new driver was ready.");
            }
            await Task.Delay(50,cancel);
        }
        cancel.ThrowIfCancellationRequested();
        waiting=true;
    }

    internal void Release()
    {
        if (!ready.WaitOne(0) || release.WaitOne(0) || !release.Set())
            throw new IOException("The new game is not ready to join.");
        waiting=false;
    }

    // Closing a handle never signals it. A cancelled client stays outside
    // the race even during the delay before its window closes.
    public void Dispose() { ready.Dispose();release.Dispose(); }
}
