// The warm-up arena: puts this player's wrecked car back on a free starting place, on the held
// frontend thread, with what the game itself uses to place the cars before the start.
namespace arena_respawn {
// ArenaBoard.cs and src/arena_board.cpp have the whole of it. Here: how often the launcher
// has asked for a car, and how often it got one (-1: this game cannot).
enum Word { Magic,Version,Asked,Done };
volatile LONG* board{};

bool Open() {
    static bool tried{};
    if(tried)return board!=nullptr;
    tried=true;
    const auto name=trace::Environment(L"DIRT2VR_ARENA_BOARD");
    if(!live_entry::Arena() || !name.starts_with(L"Local\\DiRT2VR-Arena-"))return false;
    const auto file=OpenFileMappingW(FILE_MAP_WRITE,FALSE,name.c_str());
    if(!file)return false;
    board=static_cast<volatile LONG*>(MapViewOfFile(file,FILE_MAP_WRITE,0,0,16));
    CloseHandle(file);
    if(board && board[Magic]!=0x31413244)board=nullptr;
    return board!=nullptr;
}

bool Position(U32 car,float (&at)[3]) {
    const U32 model=Read(car+0x30);
    return Read(model+0x57C)==car && initial_load_v2::Bytes(Read(Read(model+0x1180)+0xC)+0x1B0,at,sizeof(at));
}

const char* Place(U32 game) {
    using grid_spare::Code;
    if(!Code(0xD005E0,0xdb335653,0x20245c38) || !Code(0xCFED80,0x83ec8b55,0xec81f0e4) ||
       !Code(0xDC38A0,0x83ec8b55,0xec83f0e4))return "code";
    const U32 allocator=Read(configuredNetwork+0x100C);
    NativeAllocationScope scope(allocator);
    if(!scope.Valid(allocator))return "allocator";
    const U32 system=Read(game+0x222C),first=Read(system+0x54),last=Read(system+0x58);
    const U32 placement=Read(game+0x2238),grid=Read(placement+0x1F8);
    const U32 start=Read(grid+0x20),end=Read(grid+0x24);
    if(!system || !placement || !grid || Read(placement+0x10)!=system || last<=first || last-first>4*direct_grid::Limit ||
       !initial_load_v2::Ptr(start) || end<=start || end-start>128 || (end-start)%4)return "grid";
    U32 own{};
    float others[direct_grid::Limit][3]{};
    unsigned count{};
    for(U32 at=first;at<last;at+=4) {
        const U32 car=Read(at);
        if(!car)return "cars";
        if(!Read(car+0x5588)){if(own)return "own car";own=car;}
        else if((Read(car+0x83AC)&255)==0 && Position(car,others[count]))++count;
    }
    if(!own || (Read(own+0x83AC)&255))return "own car";
    // The starting place with the most room around it. With nobody else in there, any will do.
    U32 best{};
    float room=-1;
    for(U32 row=start;row<end;row+=4) {
        const U32 slot=Read(row);
        float from[3]{},to[3]{};
        if(!initial_load_v2::Ptr(slot,24) || Read(slot+0x10)>=direct_grid::Limit ||
           !initial_load_v2::Bytes(slot+0x30,from,sizeof(from)) || !initial_load_v2::Bytes(slot+0x40,to,sizeof(to)))continue;
        float nearest=1e9f;
        for(unsigned i=0;i<count;++i) {
            const float x=(from[0]+to[0])/2-others[i][0],z=(from[2]+to[2])/2-others[i][2];
            if(x*x+z*z<nearest)nearest=x*x+z*z;
        }
        if(nearest>room){room=nearest;best=slot;}
    }
    if(!best)return "place";
    // As the start does it, but standing still. Whose place it was on the grid stays as it is:
    // a newcomer's entry checks that.
    struct Still { float speed;U32 known;U32 a,b; } still{0,1,Read(placement+0x14),system+0x1D0};
    using PlaceCar=bool(__thiscall*)(void*,U32,U32,U32,const Still*,U32,U32);
    const U32 owner=Read(best+0x14);
    const bool placed=reinterpret_cast<PlaceCar>(At(0xD005E0))(reinterpret_cast<void*>(grid),own,Read(best+0x10),placement+0x210,&still,0,1);
    *reinterpret_cast<volatile U32*>(best+0x14)=owner;
    if(!placed || (Read(own+0x83AC)&255))return "placement";
    float at[3]{};
    Position(own,at);
    char line[160]{};
    sprintf_s(line,"DIRECT_RESPAWN place=%u at=%.1f,%.1f,%.1f others=%u nearest=%.1f\r\n",
              Read(best+0x10),at[0],at[1],at[2],count,count ? sqrtf(room) : 0.f);
    Log(line);
    return nullptr;
}

void Tick(U32 game) {
    if(!Open() || !direct_race_progress::verifiedDrivingSession.load(std::memory_order_acquire) || game!=heldOwner)return;
    const LONG asked=board[Asked],done=board[Done];
    if(done<0 || asked<=done)return;
    const char* why{};
    __try {why=Place(game);}
    __except(EXCEPTION_EXECUTE_HANDLER){why="native call";}
    if(why) {
        char line[96]{};
        sprintf_s(line,"DIRECT_RESPAWN failed=%s\r\n",why);
        Log(line);
    }
    InterlockedExchange(board+Done,why ? -1 : asked);
}
}
