using System.IO.MemoryMappedFiles;

namespace DiRT2VR.Multiplayer;

// The warm-up arena's games start with a car for every place on its grid. Those without a driver stand parked out of sight, and
// whoever comes later gets the next one while the others drive on. This is the launcher's end of that, a new one for every game.
// It is the memory DirectLiveEntry uses in a race: keep the word offsets in sync with live-entry/channel.inc.
internal sealed class ArenaCars : IDisposable
{
    const int Target=2, Staged=3, Publish=4, Bound=5, Withdraw=6, Restored=7, Epoch=24, Vehicle=25, Parked=26, Mode=27, Pick=30, Pool=31;
    const long LatestOrigin=2000000000;
    readonly MemoryMappedFile map;
    MemoryMappedViewAccessor? view;

    // A parked car is the host's model, on every PC: all of them have that one loaded.
    internal static int Model(Grid grid) => grid.Host.Car;
    internal static bool Possible(Grid grid) => OperatingSystem.IsWindows() && !grid.HasCustomCars;

    // "entering": this game joins the others while they drive, as the last driver of this grid.
    internal ArenaCars(DirectRace game,Grid grid,bool entering)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        map=MemoryMappedFile.CreateNew(@"Local\DiRT2VR.Drive."+game.ExitChannel,128);
        view=map.CreateViewAccessor();
        Write(Mode,entering ? 3 : 1);
        Write(Vehicle,Model(grid));
        Write(Pool,grid.Capacity);
        if (entering) Write(Target,grid.Drivers.Length);
        game.LiveEntry=game.CheckEntryRoster=true;
    }

    // The game has parked them.
    internal bool Ready => view!=null && Read(Parked)==1;

    int Read(int word) => (view ?? throw new IOException("The arena's game has closed.")).ReadInt32(word*4);
    void Write(int word,int value) => (view ?? throw new IOException("The arena's game has closed.")).Write(word*4,value);
    async Task<int> WaitFor(int word,CancellationToken cancel)
    {
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            int value=Read(word);
            if (value<0) throw new IOException("DiRT 2 could not check the car of the new driver.");
            if (value>0) return value;
            await Task.Delay(50,cancel);
        }
    }

    // Where the clocks of the others began, in the time all games share. The new game sets its own by that.
    internal static bool ValidOrigin(long us) => us is >0 and <=LatestOrigin;
    internal void SetOrigin(long us)
    {
        if (!ValidOrigin(us)) throw new IOException("The arena's clock is not known.");
        Write(Epoch,(int)us);
    }

    // The next parked car is for this driver.
    internal async Task ReserveAsync(int driver,CancellationToken cancel)
    {
        if (!Ready || Read(Withdraw)!=0) throw new IOException("The arena has no free car.");
        Write(Pick,driver);
        while (Read(Pick)>0) await Task.Delay(25,cancel);
        cancel.ThrowIfCancellationRequested();
        if (Read(Pick)!=0 || new[]{Target,Staged,Publish,Bound}.Any(w=>Read(w)!=0))
            throw new IOException("DiRT 2 did not confirm the free car.");
        Write(Target,driver);
    }

    internal async Task StageAsync(int driver,CancellationToken cancel)
    {
        if (await WaitFor(Staged,cancel)!=driver) throw new IOException("DiRT 2 found another driver.");
    }
    internal void Register(int driver) => Write(Publish,driver);
    internal async Task BoundAsync(int driver,CancellationToken cancel)
    {
        if (await WaitFor(Bound,cancel)!=driver) throw new IOException("DiRT 2 gave the car to another driver.");
    }

    // The new driver is gone again before anything was registered. Afterwards the car is free for the next one.
    internal async Task WithdrawAsync(CancellationToken cancel)
    {
        while (Read(Pick)>0) await Task.Delay(25,cancel);
        if (Read(Target)==0) return;
        Write(Withdraw,1);
        if (await WaitFor(Restored,cancel)!=1) throw new IOException("DiRT 2 did not free the car.");
        Write(Target,0);
        Write(Restored,0);
        Write(Withdraw,0);
    }

    public void Dispose() { view?.Dispose(); view=null; map.Dispose(); }
}
