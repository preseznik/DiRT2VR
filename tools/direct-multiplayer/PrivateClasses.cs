using DiRT2VR.CustomTracks;
using EgoEngineLibrary.Data;

namespace DiRT2VR.Multiplayer;

// Every PC derives the same event class from the grid. Only the private database
// changes. Individual car assets and handling stay intact.
internal static class PrivateClasses
{
    const string JournalFolder = "class-session", DatabasePath = "database/database.bin";

    static void Validate(ExternalSession.Journal journal) =>
        ExternalSession.Validate(journal, 1, path => path == DatabasePath, _ => false);

    internal static void Recover(string cache) =>
        ExternalSession.Recover(SafeFiles.Inside(cache, "game"), SafeFiles.Inside(cache, JournalFolder), Validate);

    // The caller owns the session mutex and has prepared the track and any custom cars.
    internal static IReadOnlyList<(int Vehicle, int Class)> Activate(string cache, Grid grid, int model, CancellationToken cancel)
    {
        SafeFiles.RequireClosed();
        if (grid.Drivers.Length < 2) throw new IOException("At least two drivers are required.");
        string game = SafeFiles.Inside(cache, "game");
        string folder = SafeFiles.Inside(cache, JournalFolder);
        if (File.Exists(SafeFiles.Inside(folder, "pending.json"))) throw new IOException("Private class recovery is pending.");
        string temporary = "class-registration-" + Guid.NewGuid().ToString("N");
        string work = SafeFiles.Inside(cache, temporary);
        try
        {
            Directory.CreateDirectory(work);
            string schema = CircuitCatalog.WriteSchema(work);
            string target = SafeFiles.Inside(game, DatabasePath);
            string original = SafeFiles.Hash(target, cancel);
            string staged = SafeFiles.Inside(work, "database.bin");
            IReadOnlyList<(int Vehicle, int Class)> changes;
            using (var database = new DatabaseFile(target, schema))
            {
                var (discipline, alternate) = DirectRace.EventOf(grid);
                changes = CircuitCatalog.SharedClass(database, model, grid.Drivers.Select(p=>CircuitCatalog.VehicleId(database, p)).ToArray(), discipline, alternate);
                if (changes.Count == 0) return changes;
                foreach (var (vehicle, vehicleClass) in changes) CircuitCatalog.SetClass(database, vehicle, vehicleClass);
                using var output = File.Open(staged, FileMode.CreateNew, FileAccess.Write);
                database.Write(output);
            }
            if (SafeFiles.Hash(target, cancel) != original) throw new IOException("The private game database changed during preparation.");
            ExternalSession.Apply(game, folder, [(new(DatabasePath, original, SafeFiles.Hash(staged, cancel), File.GetAttributes(target)), staged)],
                Validate, null, cancel);
            return changes;
        }
        catch
        {
            Recover(cache);
            throw;
        }
        finally { SafeFiles.DeleteWorkTree(cache, temporary); }
    }
}
