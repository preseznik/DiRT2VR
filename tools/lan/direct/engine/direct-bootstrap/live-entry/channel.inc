// Local to the game and its launcher. The game never uses values from
// this mapping as addresses. See DirectLiveEntry.cs for the other end.
namespace live_entry {
enum Word { Retire,Retired,Target,Staged,Publish,Bound,Withdraw,Restored,
            First=8,Split=16,Epoch=24,Vehicle=25,Parked=26,Mode=27,
            Vacant=28,Paint=29,Pick=30,Pool=31 };
volatile LONG* channel{};
unsigned mode{},incomingId{},vacantId{};
// The warm-up arena: no line to cross, and laps that never count. Its games start with a car
// for every place on the grid, "pool" in all. Those without a driver are parked until one joins.
unsigned pool{};
unsigned ReadWord(unsigned i){return channel?static_cast<unsigned>(channel[i]):0;}
void Signal(Word i,int value){if(channel)InterlockedExchange(channel+i,value);}
bool Incoming(){return mode==3;}
bool Arena(){static const bool on=trace::Environment(L"DIRT2VR_ENGINE_ARENA")==L"1";return on;}
bool Laps(){return RxLaps()==2 || Arena();}
unsigned Least(){return Arena()?1u:2u;} // drivers already on the track
bool Open(bool host){
    const auto token=trace::Environment(L"DIRT2VR_ENGINE_LIVE_ENTRY");
    if(token.empty())return true;
    if(token.size()!=32 || token.find_first_not_of(L"0123456789abcdef")!=std::wstring::npos ||
       token!=trace::Environment(L"DIRT2VR_ENGINE_EXIT_CHANNEL") || !Laps())return false;
    const auto file=OpenFileMappingW(FILE_MAP_WRITE,FALSE,(L"Local\\DiRT2VR.Drive."+token).c_str());
    if(!file)return false;
    channel=static_cast<volatile LONG*>(MapViewOfFile(file,FILE_MAP_WRITE,0,0,128));
    CloseHandle(file);
    if(!channel)return false;
    mode=ReadWord(Mode);
    const auto n=direct_grid::Count();
    if(Arena()){
        // Nobody has left an arena that lets drivers in, so the newcomer is the last one.
        pool=ReadWord(Pool);
        if(pool<n || pool>direct_grid::Limit || !ReadWord(Vehicle) || ReadWord(Vehicle)>32767)return false;
        if(mode==1)return n<pool;
        incomingId=ReadWord(Target);
        return mode==3 && !host && n>=2 && incomingId==n && trace::Environment(L"DIRT2VR_ENGINE_ENTRY").size()==32;
    }
    if(mode==1)return n>=2 && n<8 && ReadWord(Vehicle)>0 && ReadWord(Vehicle)<=32767;
    if(mode==2)return n==8;
    incomingId=ReadWord(Target);
    if(mode!=3 || host || n<3 || n>8 || incomingId<=1 || incomingId>n ||
       trace::Environment(L"DIRT2VR_ENGINE_ENTRY").size()!=32)return false;
    vacantId=ReadWord(Vacant);
    if(!vacantId)return true;
    // Load only the seven real participants. Reserve the missing model
    // separately when building the physical configuration.
    if(n!=8 || vacantId<=incomingId || vacantId>8 || !ReadWord(Paint) || ReadWord(Paint)>32767)return false;
    auto& plan=direct_grid::active;
    for(unsigned i=1;i<n;i++)if(plan.cars[i]==int(ReadWord(Vehicle))){
        plan.cars[i]=plan.cars[n-1];
        plan.cars[n-1]=0;
        --plan.count;
        return true;
    }
    return false;
}
}
