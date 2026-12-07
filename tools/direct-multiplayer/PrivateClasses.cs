using DiRT2VR.CustomTracks;
using EgoEngineLibrary.Data;

namespace DiRT2VR.Multiplayer;

// Any two cars can race on any Direct track. When they share no class the track's multiplayer events admit,
// the private game's database gives the car outside the chosen class that class (CircuitCatalog.SharedClass).
// A vehicle class only groups cars into events: each car keeps its own files and handling. Both PCs make the
// same change from the same grid, so their prepared grids and the race start's file check still match.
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
        var guest = grid.Guest ?? throw new IOException("The Direct starting grid needs two players.");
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
                changes = CircuitCatalog.SharedClass(database, model, CircuitCatalog.VehicleId(database, grid.Host),
                    CircuitCatalog.VehicleId(database, guest), discipline, alternate);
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
