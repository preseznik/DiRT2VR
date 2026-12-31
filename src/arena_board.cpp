#include "arena_board.h"
#include "ramming.h"
#include <windows.h>
#include <algorithm>
#include <cstring>
#include <mutex>
#include <string_view>

namespace vr {
namespace {
// ArenaBoard.cs owns the mapping. The launcher writes the table, "version" being odd meanwhile, and empties the hits; the game
// fills those. The network provider reads "respawn" and answers in "respawned" (live-entry/respawn.inc).
struct Row { LONG health,points,flags,length;wchar_t name[24]; };
struct Table { LONG rows,own,noteNumber,noteLength;Row row[8];wchar_t note[64]; };
struct Hit { volatile LONG filled;LONG by,speed,own,other,approach,spare[2]; };
struct Memory { DWORD magic;volatile LONG version,respawn,respawned;Table table;Hit hits[8]; };
static_assert(sizeof(Table)==656 && sizeof(Hit)==32 && sizeof(Memory)==928);

Memory* Open() {
    wchar_t name[96]{};
    constexpr std::wstring_view prefix=L"Local\\DiRT2VR-Arena-";
    if(GetEnvironmentVariableW(L"DIRT2VR_ARENA_BOARD",name,96)!=prefix.size()+32 || !std::wstring_view(name).starts_with(prefix))return nullptr;
    const auto handle=OpenFileMappingW(FILE_MAP_WRITE,FALSE,name);
    if(!handle)return nullptr;
    auto* view=static_cast<Memory*>(MapViewOfFile(handle,FILE_MAP_WRITE,0,0,sizeof(Memory)));
    CloseHandle(handle);
    if(view && view->magic!=0x31413244){UnmapViewOfFile(view);return nullptr;}
    return view; // For as long as the game runs.
}
Memory* Shared(){static auto* const memory=Open();return memory;}
std::wstring Text(const wchar_t* text,LONG length,size_t most) {
    return {text,std::min(size_t(std::max(length,0L)),most)};
}
}

bool ArenaBoardEnabled(){return Shared()!=nullptr;}

ArenaBoard ArenaBoardFrame() {
    auto* memory=Shared();
    if(!memory)return {};
    static std::mutex mutex;
    static ArenaBoard board;
    static LONG seen{},note{};
    static ULONGLONG until{};
    std::lock_guard lock(mutex);
    // While the launcher is writing, the last picture stays.
    if(const LONG version=InterlockedCompareExchange(&memory->version,0,0);version!=seen && !(version&1)) {
        Table t;
        std::memcpy(&t,&memory->table,sizeof t);
        if(InterlockedCompareExchange(&memory->version,0,0)==version) {
            seen=version;board.rows.clear();
            for(LONG i=0;i<std::clamp(t.rows,0L,8L);++i) {
                const auto& r=t.row[i];
                board.rows.push_back({Text(r.name,r.length,std::size(r.name)),int(std::clamp(r.health,0L,100L)),int(r.points),i==t.own,(r.flags&1)!=0,(r.flags&2)!=0});
            }
            if(t.noteNumber!=note){note=t.noteNumber;board.note=Text(t.note,t.noteLength,std::size(t.note));until=GetTickCount64()+4000;}
        }
    }
    if(!board.note.empty() && GetTickCount64()>=until)board.note.clear();
    return board;
}

void ReportRam(const Ram& ram) {
    auto* memory=Shared();
    if(!memory)return;
    static std::mutex mutex;
    static unsigned next{};
    std::lock_guard lock(mutex);
    auto& hit=memory->hits[next];
    if(InterlockedCompareExchange(&hit.filled,0,0))return; // The launcher has stopped reading.
    hit.by=ram.by;hit.speed=LONG(ram.speed*100);hit.approach=LONG(ram.approach*100);
    hit.own=LONG(ram.own);hit.other=LONG(ram.other);
    InterlockedExchange(&hit.filled,1);
    next=(next+1)%8;
}
}
