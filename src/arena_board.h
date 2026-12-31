#pragma once
#include <string>
#include <vector>

// The warm-up arena's list of drivers with their health and points. The lobby's host keeps it (ArenaScore.cs); this end shows
// it and tells the launcher what hit this player's car. ArenaBoard.cs is the other end of the shared memory.
namespace vr {
struct Ram;
struct ArenaRow {
    std::wstring name;
    int health{},points{};
    bool own{},wrecked{},safe{}; // safe: just back on the track, nothing counts yet
};
struct ArenaBoard {
    std::vector<ArenaRow> rows;
    std::wstring note;           // the latest thing that happened to this player, for a few seconds
};
bool ArenaBoardEnabled();
ArenaBoard ArenaBoardFrame();
// From the game's physics threads; never waits.
void ReportRam(const Ram& ram);
}
