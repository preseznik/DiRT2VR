#include "live-entry/timing.inc"
// Post-green progress and remote car retirement on the held frontend thread.
// The starting grid remains fixed even when the network roster shrinks.
namespace direct_race_progress {
std::atomic<U32> verifiedDrivingSession{};
struct Report {
    int present{-1}, completed{-1}, current{-1}, lapMs[3]{-1,-1,-1};
    int lastSplitMs{-1};
};

int Protected(U32 address,U32 key,int minimum,int maximum) {
    U32 raw{};
    if(!LoadedAdapterRead(address,raw))return -1;
    const int value=static_cast<int>(raw^key);
    return value>=minimum && value<=maximum ? value : -1;
}

// These small codes identify observed native states, not finishing positions.
int State(U32 root,U32 session,bool player) {
    const U32 component=native_components::Find(Read,root,At(0x1490690));
    if(Read(component)!=At(0x1335C88))return -1;
    const U32 state=Read(component+0x64);
    if(Read(state+0x58)!=session || (player && Read(state+0x68)!=root))return -1;
    const U32 table=Read(state);
    if(table<At(0x12F0000) || table>=At(0x1400000))return -1;
    const U32 getter=Read(table);
    if(getter<base || getter>=At(0x12F0000) || !initial_load_v2::Flag(getter,0xB8) ||
       !initial_load_v2::Flag(getter+5,0xC3))return -1;
    const U32 descriptor=Read(getter+1);
    if(descriptor<At(0x1490000) || descriptor>=At(0x1492000) || Read(component+0x64)!=state)return -1;
    constexpr U32 sessionStates[]{0x1490BD0,0x1490B74,0x1490B90,0x1490BA8,0x1490BC4,0x1490BBC,0x1490BB0};
    constexpr U32 playerStates[]{0x1490BA0,0x1490B68,0x1490AE8,0x1490C24};
    const U32* states=player ? playerStates : sessionStates;
    const unsigned count=player ? _countof(playerStates) : _countof(sessionStates);
    for(unsigned i=0;i<count;++i)if(descriptor==At(states[i]))return static_cast<int>(i+1);
    return 0;
}

void ResultRecord(const initial_load_v2::Ledger&,const ConfigPlayer&,U32,int&,int&,int&);

// Native disconnect (8306A0) clears both links and marks an unfinished
// record 7/2. Keep the result and original grid ordinal. Never follow a
// former player's root or identity after it leaves the live array.
bool Disconnected(const initial_load_v2::Ledger& l,unsigned i,U32 key) {
    const auto& p=l.players[i];
    int slot=-1,status=-1,kind=-1;
    ResultRecord(l,p,key,slot,status,kind);
    U32 links[2]{};
    return slot>=0 && status==7 && kind==2 && p.root!=committedPlayer &&
        initial_load_v2::Bytes(p.record+0xC,links,sizeof(links)) && !links[0] && !links[1];
}

bool BoundRoster(const initial_load_v2::Ledger& l,unsigned* departed=nullptr,bool* pendingEntry=nullptr) {
    if(l.game!=heldOwner || Read(l.game+0x2CF0)!=l.network || Read(l.network+0x2174)!=l.container ||
       Read(l.container+0x2450)!=l.holder || Read(l.holder)!=At(0x133549C) || Read(l.holder+0x18)!=l.session ||
       Read(l.session)!=At(0x1335844) || Read(l.session+0x1EC)!=l.data || Read(l.data)!=At(0x1336248) ||
       Read(l.data+0x1024)!=l.tree || Read(l.tree)!=At(0x1335B88) || Read(l.data+0x1028)!=committedPlayer ||
       Read(l.roster)!=At(0x13360B4) || Read(l.roster+0x58)!=l.session ||
       native_components::Find(Read,l.tree,At(0x1490868))!=l.roster)return false;
    const U32 active=Read(l.data+0x1068),members=Read(l.roster+0x64);
    // Only the exit observer can accept a trailing network root. All original
    // racers must still be present, with no change to the roster of driver IDs.
    const unsigned count=grid_spare::Members();
    const bool pending=pendingEntry && count<direct_grid::Limit && active==count+1 && members==count;
    if(!pending && (!active || active>count || members<active || members>count))return false;
    U32 key{};
    if(active<count && (!departed || !(Read(At(0x147DE98))&1) ||
       !LoadedAdapterRead(At(0x147DE90),key)))return false;
    const U32 array=Read(l.data+0x1060),ids=Read(l.roster+0x5C);
    U32 roots[direct_grid::Limit]{},nativeIds[direct_grid::Limit]{};
    if(!initial_load_v2::Bytes(array,roots,active*4) || !initial_load_v2::Bytes(ids,nativeIds,members*4))return false;
    if(pending && !roots[count])return false;
    unsigned locals{},missing{},live{};
    for(unsigned i=0;i<direct_grid::Count();++i) {
        const auto& p=l.players[i];
        if(const auto& v=grid_spare::vacancies[i];v.nativeId){
            if(p.root || p.record || p.identity || p.nativeId!=v.nativeId || !v.record || !v.car)return false;
            for(unsigned k=0;k<members;k++)if(nativeIds[k]==p.nativeId)return false;
            continue;
        }
        if(p.root==committedPlayer)++locals;
        unsigned owners{},matches{};
        if(pending && roots[count]==p.root)return false;
        for(unsigned j=0;j<active;++j)if(roots[j]==p.root)++owners;
        for(unsigned j=0;j<members;++j)if(nativeIds[j]==p.nativeId)++matches;
        if(!owners) {
            if(active>=count || matches>1 || !Disconnected(l,i,key))return false;
            missing|=1u<<i;
            continue;
        }
        U32 identityId{};
        if(owners!=1 || matches!=1 ||
           Read(p.record+0xC)!=p.root || Read(p.record+0x10)!=p.identity || Read(p.identity)!=At(0x1334B8C) ||
           !LoadedAdapterRead(p.identity+4,identityId) || (identityId&255)!=p.nativeId)return false;
        ++live;
    }
    if(locals!=1 || live+unsigned(pending)!=active || Read(l.data+0x1068)!=active || Read(l.roster+0x64)!=members)return false;
    if(departed)*departed=missing;
    if(pendingEntry)*pendingEntry=pending;
    return true;
}

int ConfigLaps(const initial_load_v2::Ledger& l) {
    if(l.config!=initialConfig || l.service!=initialConfigService || Read(l.game+0x2E88)!=l.manager ||
       Read(l.manager)!=At(0x132B1CC) || Read(l.manager+0x34)!=l.service || Read(l.manager+0xAC0)!=1 ||
       Read(l.service)!=At(0x132AC70) || Read(l.service+0x38)!=l.database || Read(l.config)!=At(0x132A450) ||
       Read(l.config+0x3C)!=l.database || Read(l.config+0x40)!=l.configKind || Read(l.config+0x78)!=l.trackRow)return -1;
    const U32 entries=Read(l.config+0x20);
    if(!initial_load_v2::Ptr(entries,direct_grid::PhysicalBytes()) || Read(l.config+0x24)!=entries+direct_grid::PhysicalBytes())return -1;
    for(unsigned i=0;i<direct_grid::PhysicalCount();++i)if(Read(entries+4*i)!=l.entries[i])return -1;
    U32 laps{};
    return LoadedAdapterRead(l.config+0x44,laps) && laps<=254 ? static_cast<int>(laps) : -1;
}

U32 RaceClock(const initial_load_v2::Ledger& l) {
    const U32 outer=Read(l.game+0x223C),clock=outer+0xF8;
    if(outer!=l.copies[6] || Read(outer)!=At(0x136092C) || Read(clock)!=At(0x1360454) ||
       Read(clock+4)!=At(0x1360400) || Read(At(0x1360458))!=At(0xCF8480) || Read(clock+0x60)!=direct_grid::PhysicalCount())return 0;
    return clock;
}

struct Crossing {
    U32 cars[direct_grid::Limit]{};
    ULONGLONG finishUs[direct_grid::Limit]{};
    U32 localRow{};
    int stopped{-1},mode{-1},laps[direct_grid::Limit]{},listed[direct_grid::Limit]{};
    char order[direct_grid::Limit+1]{};
    Crossing(){for(auto& n:laps)n=-1;for(auto& n:listed)n=-1;}
};

// Keep index 1 local for older pair logs. Swap its original occupant into
// the local slot so each remote driver retains a separate report.
unsigned ReportIndex(const initial_load_v2::Ledger& l,unsigned index) {
    for(unsigned i=0;i<direct_grid::Count();++i)if(l.players[i].root==committedPlayer)
        return index==i ? 1u : index==1 ? i : index;
    return direct_grid::Limit;
}
// Index 1 stays this PC's for a driver alone, too.
unsigned ReportRows(){return direct_grid::Count()<2 ? 2u : direct_grid::Count();}
// Parked cars have no driver whose times count.
bool Unowned(const initial_load_v2::Ledger& l,U32 configuration) {
    for(unsigned i=direct_grid::Count();i<direct_grid::PhysicalCount();i++)
        if(l.entries[i]==configuration)return true;
    return false;
}
Crossing ClockCrossing(const initial_load_v2::Ledger& l,U32 clock,U32 key) {
    Crossing clockOnly;
    if(!clock || Read(At(0x1360470)+0x14)!=At(0xCF3D70))return clockOnly;
    U32 mode{},count{},boolKey{};
    unsigned char stopped{};
    if(!LoadedAdapterRead(clock+0x6170,mode) || mode>3 || !LoadedAdapterRead(clock+0x6128,count) || count>direct_grid::Count() ||
       !(Read(At(0x147E2C8))&1) || !LoadedAdapterRead(At(0x147E2C0),boolKey) ||
       !initial_load_v2::Byte(clock+0x11,stopped) || stopped>1)return clockOnly;
    clockOnly.stopped=stopped^(boolKey&1);
    clockOnly.mode=static_cast<int>(mode);
    native_vehicle_physics_v1::Snapshot physical{};
    if(native_vehicle_physics_v1::Inspect(LoadedAdapterRead,base,l.game,l.copies[2],l.entries,l.liveries,physical)
       !=native_vehicle_physics_v1::Gate::Ready)return clockOnly;
    Crossing result=clockOnly;
    U32 finishers[direct_grid::Limit]{},rows[direct_grid::Limit]{};
    unsigned ordinals[direct_grid::Limit]{};
    if(count && !initial_load_v2::Bytes(clock+0x612C,finishers,count*sizeof(U32)))return result;
    for(unsigned i=0;i<direct_grid::PhysicalCount();++i) {
        const U32 row=clock+0x68+0xC18*i,car=Read(row+0x84);
        if(Unowned(l,Read(car+0x5584)))continue;
        if(Read(row)!=At(0x1360470))return clockOnly;
        unsigned local=direct_grid::Limit;
        for(unsigned j=0;j<direct_grid::PhysicalCount();++j)if(physical.car[j]==car) {
            const U32 entry=Read(car+0x5584);
            for(unsigned k=0;k<direct_grid::Count();++k)if(l.entries[k]==entry) {
                local=ReportIndex(l,k);
                if(local>=ReportRows())return clockOnly;
                ordinals[local]=direct_grid::Ordinal(l.players,k);
            }
        }
        if(local>=ReportRows() || rows[local])return clockOnly;
        rows[local]=row;
        if(local==1)result.localRow=row;
        result.cars[local]=car;
        unsigned char packed{};
        U32 raw{};
        if(!initial_load_v2::Byte(row+0xC10,packed))return clockOnly;
        if(packed) {
            unsigned short value{};
            if(!initial_load_v2::Bytes(row+0xBBE,&value,sizeof(value)))return clockOnly;
            result.laps[local]=value&0x3FF;
        } else {
            if(!LoadedAdapterRead(row+0x18,raw))return clockOnly;
            result.laps[local]=(raw^key)&0xFFFF;
        }
        result.listed[local]=0;
    }
    for(unsigned i=0;i<count;++i) {
        unsigned index{};
        while(index<ReportRows() && finishers[i]!=rows[index])++index;
        if(index==ReportRows())return clockOnly;
        int& listed=result.listed[index];
        if(listed)return clockOnly;
        listed=1;
        result.order[i]=static_cast<char>('0'+ordinals[index]);
        // The global clock keeps running for the other cars. Each listed
        // driver's row holds its own elapsed time at the finish line.
        if(result.mode==1 && result.stopped==1) {
            ULONGLONG elapsed{},check{};
            const U32 row=rows[index];
            if(initial_load_v2::Bytes(row+0x30,&elapsed,sizeof(elapsed)) &&
               elapsed && elapsed<86400000000ull && Read(row+0x84)==result.cars[index] &&
               initial_load_v2::Bytes(row+0x30,&check,sizeof(check)) && check==elapsed)
                result.finishUs[index]=elapsed;
        }
    }
    // A changed finisher array cannot supply a reliable order even if its length is unchanged.
    for(unsigned i=0;i<count;++i) {
        U32 value{};
        if(!LoadedAdapterRead(clock+0x612C+4*i,value) || value!=finishers[i])return clockOnly;
    }
    U32 currentCount{};
    if(!LoadedAdapterRead(clock+0x6128,currentCount) || currentCount!=count ||
       !initial_load_v2::Flag(clock+0x11,stopped))return Crossing{};
    return result;
}

void ResultRecord(const initial_load_v2::Ledger& l,const ConfigPlayer& player,U32 key,
                  int& slot,int& status,int& kind) {
    const U32 facade=Read(l.data+0x1274),map=Read(facade+0x6C),records=Read(map+0x60);
    if(Read(facade)!=At(0x1335A38) || Read(l.data+0x126C)!=map || Read(map)!=At(0x1335DA4) ||
       Read(map+0x58)!=l.data || Read(map+0x68)!=grid_spare::Members() || records!=map+0x70 ||
       Read(player.record)!=At(0x13344D8))return;
    U32 slots[direct_grid::Limit]{};
    if(!initial_load_v2::Bytes(records,slots,grid_spare::Members()*4))return;
    for(unsigned i=0;i<grid_spare::Members();++i)if(slots[i]==player.record) {
        if(slot!=-1){slot=-1;return;}
        slot=static_cast<int>(i);
    }
    if(slot<0)return;
    status=Protected(player.record+0x70,key,0,255);
    U32 value{};
    if(LoadedAdapterRead(player.record+0x64,value) && value<=255)kind=static_cast<int>(value);
}

Report Progress(U32 root,U32 data,bool haveKey,U32 key,int target) {
    Report values;
    const U32 report=native_components::Find(Read,root,At(0x1490830));
    const U32 allocator=Read(data+0x5C),context=Read(data+0x64);
    if(Read(report)!=At(0x1336350) || !initial_load_v2::Ptr(allocator) || !initial_load_v2::Ptr(context) ||
       Read(report+0x54)!=allocator || Read(report+0x58)!=context ||
       Read(At(0x1336350)+0x10)!=At(0x82ACC0) || Read(At(0x1336350)+0x14)!=At(0x847950))return values;
    unsigned char present{};
    if(!initial_load_v2::Byte(report+0x47C,present) || present>1)return values;
    values.present=present;
    if(!present || !haveKey)return values;
    values.completed=Protected(report+0x5C,key,0,254);
    values.current=Protected(report+0x60,key,-1,254);
    for(int i=0;i<values.completed && i<3;++i)
        values.lapMs[i]=Protected(report+0x84+4*i,key,0,0x7FFFFFFF);
    // Longer circuits need the cumulative split before the last lap.
    // Keep this separate from the three splits shared while driving.
    if(target>=5 && target<=20 && values.completed>=target-1 && values.completed<=target) {
        int previous=0;
        for(int i=0;i<target-1;++i) {
            const U32 field=report+0x84+4*i;
            const int time=Protected(field,key,1,86399999);
            if(time<=previous || Protected(field,key,1,86399999)!=time)break;
            previous=time;
            if(i==target-2)values.lastSplitMs=time;
        }
    }
    if(values.completed!=Protected(report+0x5C,key,0,254) || values.current!=Protected(report+0x60,key,-1,254) ||
       !initial_load_v2::Flag(report+0x47C,1))return Report{};
    for(int i=0;i<values.completed && i<3;++i)
        if(values.lapMs[i]!=Protected(report+0x84+4*i,key,0,0x7FFFFFFF))return Report{};
    return values;
}

void Policy(U32 root,int& flag,int& reason) {
    const U32 policy=native_components::Find(Read,root,At(0x14906A8));
    unsigned char observed{};
    if(Read(policy)!=At(0x1336390) || Read(At(0x1336390))!=At(0x8B45E0) ||
       !initial_load_v2::Byte(policy+0x68,observed) || observed>1)return;
    flag=observed;
    U32 raw{};
    if(flag && LoadedAdapterRead(policy+0x6C,raw) && raw<=4)reason=static_cast<int>(raw);
}

// A departed applicant can disappear from the network before its result
// record returns to the pool. Check the original cars and all eight slots
// only while a replacement is waiting. Active records can change rank.
bool EntryRecordsReady(const initial_load_v2::Ledger& l,const Crossing& crossing) {
    const unsigned count=grid_spare::Members(),limit=direct_grid::Limit;
    const U32 map=Read(l.data+0x126C);
    if(count>=limit || Read(map)!=At(0x1335DA4) || Read(map+0x58)!=l.data ||
       Read(map+0x60)!=map+0x70 || Read(map+0x64)!=limit || Read(map+0x68)!=count ||
       Read(map+0x90)!=map+0xA0 || Read(map+0x94)!=limit || Read(map+0x98)!=limit-count)return false;
    U32 records[direct_grid::Limit]{};
    if(!initial_load_v2::Bytes(map+0x70,records,4*count) ||
       !initial_load_v2::Bytes(map+0xA0,records+count,(limit-count)*4))return false;
    for(unsigned i=0;i<limit;++i) {
        if(!initial_load_v2::Ptr(records[i]))return false;
        for(unsigned j=0;j<i;++j)if(records[j]==records[i])return false;
    }
    for(unsigned i=0;i<direct_grid::Count();++i) {
        if(const auto& v=grid_spare::vacancies[i];v.nativeId){
            const unsigned row=ReportIndex(l,i);
            if(row>=direct_grid::Count() || row==1 || !v.car || crossing.cars[row]!=v.car ||
               l.players[i].root || l.players[i].record || l.players[i].nativeId!=v.nativeId)return false;
            unsigned slot=count;
            while(slot<limit && records[slot]!=v.record)++slot;
            if(slot==limit)return false;
            for(unsigned j=0;j<i;++j){
                const auto& prior=grid_spare::vacancies[j];
                if(prior.nativeId && (prior.record==v.record || prior.car==v.car || prior.nativeId==v.nativeId))return false;
            }
            continue;
        }
        const U32 record=l.players[i].record;
        const unsigned row=ReportIndex(l,i);
        unsigned slot{};
        while(slot<count && records[slot]!=record)++slot;
        if(slot==count || row>=ReportRows() || Read(record)!=At(0x13344D8) ||
           !crossing.cars[row] || Read(record+8)!=crossing.cars[row])return false;
    }
    return true;
}

// The launcher can confirm a normal game exit several seconds before the
// network timeout. These local events never supply a result or a car pointer.
struct ExitEvents {
    HANDLE signals[direct_grid::Limit]{};
    std::wstring roster;
    unsigned stable{};
    unsigned expected{};
    bool waiting{};
    ExitEvents() {
        const auto channel=trace::Environment(L"DIRT2VR_ENGINE_EXIT_CHANNEL");
        if(channel.size()!=32 || channel.find_first_not_of(L"0123456789abcdef")!=std::wstring::npos)return;
        if(trace::Environment(L"DIRT2VR_ENGINE_ENTRY_ROSTER")==L"1")
            roster=L"Local\\DiRT2VR-Roster-"+channel+L"-";
        expected=live_entry::vacantId ? 8u : direct_grid::Count();
        for(unsigned i=0;i<(live_entry::pool ? direct_grid::Limit : expected);++i) {
            wchar_t name[80]{};
            swprintf_s(name,L"Local\\DiRT2VR-Closed-%ls-%u",channel.c_str(),i+1);
            signals[i]=CreateEventW(nullptr,TRUE,FALSE,name);
        }
    }
    ~ExitEvents() {for(auto signal:signals)if(signal)CloseHandle(signal);}
    bool Closed(unsigned ordinal) const {
        const auto signal=signals[ordinal-1];
        return signal && WaitForSingleObject(signal,0)==WAIT_OBJECT_0;
    }
    // The launcher owns a fresh event only while this game is being asked.
    // An uncommitted network member can outlive its process by several seconds.
    void CheckRoster(const initial_load_v2::Ledger& l,const Crossing* crossing) {
        if(roster.empty())return;
        // The arena is asked again before every newcomer, about those who are in it by then.
        const auto name=roster+std::to_wstring(live_entry::pool ? direct_grid::Count() : expected);
        HANDLE request=OpenEventW(EVENT_MODIFY_STATE|SYNCHRONIZE,FALSE,name.c_str());
        if(!request){stable=0;waiting=false;return;}
        if(WaitForSingleObject(request,0)==WAIT_TIMEOUT) {
            if(!crossing || !EntryRecordsReady(l,*crossing)) {
                stable=0;
                if(!waiting)Log("DIRECT_ENTRY roster=pending\r\n");
                waiting=true;
            } else if(++stable>=3 && SetEvent(request)) {
                Log("DIRECT_ENTRY roster=confirmed\r\n");
                stable=0;waiting=false;
            }
        }
        CloseHandle(request);
    }
};

// Use the same vehicle operation as the game's network detach path
// (8313EA). The result record and clock must still own the original car.
void Retire(const initial_load_v2::Ledger& l,unsigned i,U32 car,U32 key,bool disconnected) {
    static unsigned attempted{},confirmed{};
    // The next departure can select a different row before this observer
    // runs again. Reset only rows whose records were actually released.
    if(grid_spare::releasedRows){
        attempted&=~grid_spare::releasedRows;
        confirmed&=~grid_spare::releasedRows;
        grid_spare::releasedRows=0;
    }
    const unsigned bit=1u<<i;
    const auto& player=l.players[i];
    if(!car || (confirmed&bit) || player.root==committedPlayer || Read(player.record+8)!=car ||
       Read(car+0x5584)!=l.entries[i] || (Read(l.entries[i]+0xC0)&255)!=l.players[i].nativeId ||
       Read(car+0x5588)!=1 || !Read(Read(car+0x30)+0x1180))return;
    if(disconnected) {
        if(!Disconnected(l,i,key))return;
    } else {
        int slot=-1,status=-1,kind=-1;
        ResultRecord(l,player,key,slot,status,kind);
        if((attempted&bit) || slot<0 || status!=3 || kind!=0 || State(player.root,l.session,true)!=1)return;
    }
    constexpr unsigned char remove[]{0x55,0x8B,0xEC,0x83,0xE4,0xF0,0x83,0xEC,0x6C,0x56,0x8B,0xF1,0x8B,0x46,0x30};
    constexpr unsigned char hide[]{0xE8,0xAB,0xA7,0x02,0x00,0xC6,0x86,0xAD,0x83,0,0,0};
    if(!trace::ReadableEqual(reinterpret_cast<void*>(At(0xDC38A0)),remove,sizeof(remove)) ||
       !trace::ReadableEqual(reinterpret_cast<void*>(At(0xDC3B30)),hide,sizeof(hide)))return;
    attempted|=bit;
    if(disconnected)confirmed|=bit;
    auto* vehicle=reinterpret_cast<void*>(car);
    if(initial_load_v2::Flag(car+0x83AC,0))
        reinterpret_cast<bool(__thiscall*)(void*,int)>(At(0xDC38A0))(vehicle,0);
    if(initial_load_v2::Flag(car+0x83AC,1) && initial_load_v2::Flag(car+0x83AD,1))
        reinterpret_cast<initial_load_v2::NoArgs>(At(0xDC3AE0))(vehicle);
    char line[128]{};
    sprintf_s(line,"DIRECT_RACE %s ordinal=%u inactive=%d hidden=%d\r\n",
              disconnected ? "departure" : "closed",direct_grid::Ordinal(l.players,i),
              initial_load_v2::Flag(car+0x83AC,1),initial_load_v2::Flag(car+0x83AD,0));
    Log(line);
}

// Publish only this game's driver. Use the native session timer's epoch,
// never a machine's uptime or a process-local performance counter on the wire.
bool SessionTime(const initial_load_v2::Ledger& l,ULONGLONG& us) {
    const U32 timer=native_components::Find(Read,l.tree,At(0x1490768));
    LARGE_INTEGER start{},end{},hz{},now{};
    double offset{};
    if(!timer || !initial_load_v2::Bytes(timer+0x68,&start,sizeof(start)) ||
       !initial_load_v2::Bytes(timer+0x70,&end,sizeof(end)) ||
       !initial_load_v2::Bytes(timer+0x78,&hz,sizeof(hz)) ||
       !initial_load_v2::Bytes(timer+0x90,&offset,sizeof(offset)) ||
       !QueryPerformanceCounter(&now) || start.QuadPart<=0 || end.QuadPart ||
       hz.QuadPart<=0 || start.QuadPart>now.QuadPart)return false;
    const double value=double(now.QuadPart-start.QuadPart)*1000000.0/double(hz.QuadPart)+offset*1000.0;
    if(!(value>0 && value<86400000000.0))return false;
    us=static_cast<ULONGLONG>(value+0.5);
    return true;
}

void ShareProgress(const initial_load_v2::Ledger& l,unsigned i,U32 clock,U32 key,
                   const Crossing& crossing,const Report& report,int target) {
    static int sent=-1;
    static ULONGLONG origin{},first{};
    const int laps=report.completed;
    const auto row=crossing.localRow;
    if(!row || target<2 || target>20 || laps<=sent || laps>=target || !report.present ||
       crossing.laps[1]!=laps || crossing.listed[1]!=0 || Read(row+0x84)!=crossing.cars[1] ||
       Read(l.players[i].record+8)!=crossing.cars[1] || Read(crossing.cars[1]+0x5588)!=0)return;
    ULONGLONG elapsed{};
    if(!initial_load_v2::Bytes(clock+0x28,&elapsed,sizeof(elapsed)) || !elapsed || elapsed>=86400000000ull)return;
    if(!first) {
        ULONGLONG session{};
        if(laps || !initial_load_v2::Flag(row+0xBB0,1) || Protected(row+0x1C,key,0,0)!=0 ||
           !SessionTime(l,session) || session<=elapsed)return;
        origin=session-elapsed;
        first=elapsed;
    }
    // The existing provider report exposes the first three cumulative splits.
    int times[3]{};
    for(int j=0;j<laps && j<3;++j) {
        times[j]=report.lapMs[j];
        if(times[j]<1 || (j && times[j]<=times[j-1]) || ULONGLONG(times[j])*1000>elapsed+100000)return;
    }
    char line[256]{};
    sprintf_s(line,"DIRECT_RACE progress ordinal=%u target=%d origin_us=%llu first_us=%llu elapsed_us=%llu completed=%d splits_ms=%d,%d,%d\r\n",
              direct_grid::Ordinal(l.players,i),target,origin,first,elapsed,laps,times[0],times[1],times[2]);
    Log(line);
    sent=laps;
}

// Without a line to cross, the clock's own start tells a newcomer where the others' clocks are.
void ShareOrigin(const initial_load_v2::Ledger& l,U32 clock) {
    static ULONGLONG next{},said{};
    const auto now=GetTickCount64();
    ULONGLONG elapsed{},session{};
    if(now<next || !initial_load_v2::Bytes(clock+0x28,&elapsed,sizeof(elapsed)) || !elapsed ||
       !SessionTime(l,session) || session<=elapsed)return;
    next=now+5000;
    // A game that stood still for a moment has its clock behind from then on.
    const auto origin=session-elapsed;
    if(said && origin<said+20000 && said<origin+20000)return;
    said=origin;
    char line[96]{};
    sprintf_s(line,"DIRECT_RACE origin us=%llu elapsed_us=%llu\r\n",origin,elapsed);
    Log(line);
}

void Observe(U32 game) {
    static ULONGLONG lastSample{},lastUpdate{};
    static char previous[direct_grid::Limit][320]{};
    static char previousCrossing[direct_grid::Limit][256]{};
    static U32 previousFinishCount=~0u;
    static int previousStopByte=-1;
    const auto& l=initial_load_v2::ledger;
    if(!activation_live_v1::attempt.naturalGreenObserved || game!=l.game || l.thread!=GetCurrentThreadId())return;
    const ULONGLONG now=GetTickCount64();
    const ULONGLONG gap=lastUpdate ? now-lastUpdate : 0;
    lastUpdate=now;
    const U32 clock=RaceClock(l);
    U32 finishCount=~0u;
    unsigned char stopByte{};
    const int stop=clock && initial_load_v2::Byte(clock+0x11,stopByte) ? stopByte : -1;
    if(clock)LoadedAdapterRead(clock+0x6128,finishCount);
    // Check the first frontend frame after a clock stop or finish-list change.
    if(now-lastSample<100 && finishCount==previousFinishCount && stop==previousStopByte)return;
    lastSample=now;
    unsigned departed{};
    static ExitEvents exits;
    bool pending=false;
    if(!BoundRoster(l,&departed,&pending)){exits.CheckRoster(l,nullptr);return;}
    if(!pending)verifiedDrivingSession.store(l.session,std::memory_order_release);
    const bool changed=finishCount!=previousFinishCount || stop!=previousStopByte;
    previousFinishCount=finishCount;
    previousStopByte=stop;
    U32 key{};
    const bool haveKey=(Read(At(0x147DE98))&1) && LoadedAdapterRead(At(0x147DE90),key);
    const int config=ConfigLaps(l),active=clock && haveKey ? Protected(clock+0x14,key,0,254) : -1;
    const Crossing crossing=haveKey ? ClockCrossing(l,clock,key) : Crossing{};
    // Measure callback gaps separately from the native race clock. Keep
    // these observations out of the result and placement decisions.
    if(!pending && (changed || gap>=250) && crossing.mode==1 && finishCount<=direct_grid::Count()) {
        ULONGLONG elapsed{};
        if(initial_load_v2::Bytes(clock+0x28,&elapsed,sizeof(elapsed)) && elapsed<86400000000ull) {
            char line[160]{};
            sprintf_s(line,"DIRECT_RACE clock gap_ms=%llu elapsed_us=%llu listed=%u stopped=%d\r\n",
                      gap,elapsed,finishCount,crossing.stopped);
            Log(line);
        }
    }
    const int sessionState=State(l.tree,l.session,false);
    const bool running=!departed && sessionState==1 && config==RxLaps() && active==config &&
        crossing.localRow && crossing.mode==1 && crossing.stopped==0 && !finishCount;
    exits.CheckRoster(l,running && !pending ? &crossing : nullptr);
    if(live_entry::pool && running && !pending)ShareOrigin(l,clock);
    // Never confirm admission or publish laps, results or disconnects from
    // a provisional roster. A closed game can still have its own car hidden.
    if(pending && (!running || !EntryRecordsReady(l,crossing)))return;
    if(crossing.mode==1 && crossing.stopped==1 && crossing.order[0] && (sessionState==3 || sessionState==5)) {
        static char previousOrder[direct_grid::Limit+1]{};
        if(strcmp(previousOrder,crossing.order)!=0) {
            strcpy_s(previousOrder,crossing.order);
            char detail[64]{};
            sprintf_s(detail,"DIRECT_RACE order finishers=%s\r\n",crossing.order);
            Log(detail);
        }
    }
    for(unsigned i=0;i<direct_grid::Count();++i) {
        const auto& p=l.players[i];
        if(grid_spare::vacancies[i].nativeId)continue;
        const int local=static_cast<int>(ReportIndex(l,i));
        if(local>=static_cast<int>(ReportRows()))return;
        const bool gone=(departed&(1u<<i))!=0;
        if(sessionState==1 && config==RxLaps() && active==config && crossing.mode==1 &&
           crossing.stopped==0 && crossing.listed[local]==0 && (gone || exits.Closed(direct_grid::Ordinal(l.players,i))))
            Retire(l,i,crossing.cars[local],key,gone);
        if(gone || pending)continue;
        const int playerState=State(p.root,l.session,true);
        const Report report=Progress(p.root,l.data,haveKey,key,crossing.finishUs[local] ? config : 0);
        int flag=-1,reason=-1;
        Policy(p.root,flag,reason);
        if(local==1 && p.root==committedPlayer && sessionState==1 && playerState==1 && flag==0 &&
           config==RxLaps() && active==config && crossing.mode==1 && crossing.stopped==0)
            ShareProgress(l,i,clock,key,crossing,report,config);
        char line[320]{};
        sprintf_s(line,"DIRECT_RACE sample local=%d session_state=%d player_state=%d config_laps=%d active_laps=%d report=%d completed=%d current=%d lap1_ms=%d lap2_ms=%d lap3_ms=%d policy_flag=%d policy_reason=%d\r\n",
            local,sessionState,playerState,config,active,report.present,report.completed,report.current,
            report.lapMs[0],report.lapMs[1],report.lapMs[2],flag,reason);
        if(strcmp(previous[local],line)!=0) {
            strcpy_s(previous[local],line);
            Log(line);
        }
        int slot=-1,status=-1,kind=-1;
        if(haveKey)ResultRecord(l,p,key,slot,status,kind);
        char detail[256]{},timing[48]{};
        if(crossing.finishUs[local] && (sessionState==3 || sessionState==5) && (playerState==3 || playerState==4) &&
           config==RxLaps() && active==config && crossing.laps[local]==config && flag==0 && slot>=0 && status==0 && kind==2) {
            if(report.lastSplitMs>0 && ULONGLONG(report.lastSplitMs)*1000<crossing.finishUs[local])
                sprintf_s(timing," finish_us=%llu prior_ms=%d",crossing.finishUs[local],report.lastSplitMs);
            else sprintf_s(timing," finish_us=%llu",crossing.finishUs[local]);
        }
        sprintf_s(detail,"DIRECT_RACE crossing local=%d session_state=%d player_state=%d clock_mode=%d clock_stopped=%d clock_laps=%d clock_listed=%d result_slot=%d result_status=%d result_kind=%d%s\r\n",
            local,sessionState,playerState,crossing.mode,crossing.stopped,crossing.laps[local],
            crossing.listed[local],slot,status,kind,timing);
        if(strcmp(previousCrossing[local],detail)!=0) {
            strcpy_s(previousCrossing[local],detail);
            Log(detail);
        }
    }
}
} // namespace direct_race_progress
