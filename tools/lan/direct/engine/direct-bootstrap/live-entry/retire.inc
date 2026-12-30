// Reclaim only a disconnected, unlinked record after every game archived it.
namespace grid_stage {
const char* ReleaseCar() {
    auto& l=initial_load_v2::ledger;
    const auto allocator=Read(configuredNetwork+0x100C);
    NativeAllocationScope scope(allocator);
    const auto at=grid_spare::index;
    const bool middle=live_entry::ReadWord(live_entry::Retire)!=0;
    const unsigned n=grid_spare::Members(),active=Read(l.data+0x1068);
    unsigned departed{};
    if(!scope.Valid(allocator) || !grid_spare::Valid(l.config) || n<3 || n>8 || n>direct_grid::PhysicalCount() ||
       !grid_spare::Retiring(active) || !direct_race_progress::BoundRoster(l,&departed) || !(departed&(1u<<at)) ||
       (active+1==n && departed!=(1u<<at)) ||
       direct_race_progress::State(l.tree,l.session,false)!=1)return "roster";
    const auto map=Read(l.data+0x126C),ids=Read(l.roster+0x5C),record=l.players[at].record;
    const auto key=Read(At(0x147DE90)),car=Read(record+8),first=Read(Read(heldOwner+0x222C)+0x54);
    const auto clock=Read(heldOwner+0x223C)+0xF8,row=clock+0x68+at*0xC18;
    if(Read(l.roster+0x64)!=n || Read(l.roster+0x60)!=8 ||
       Read(map)!=At(0x1335DA4) || Read(map+0x58)!=l.data || Read(map+0x60)!=map+0x70 ||
       Read(map+0x64)!=8 || Read(map+0x68)!=n || Read(map+0x90)!=map+0xA0 ||
       Read(map+0x94)!=8 || Read(map+0x98)!=8-n ||
       Read(record)!=At(0x13344D8) || (Read(record+0x40)^key)!=at || l.players[at].nativeId!=grid_spare::Target() ||
       !(Read(record+0x38)|Read(record+0x3C)))return "result";
    if(!car || Read(first+at*4)!=car || Read(car+0x5584)!=grid_spare::entry ||
       (Read(car+0x83AC)&65535)!=1 || (Read(Read(car+0x30)+0x498)&255))return "car";
    if(Read(clock+0x60)!=direct_grid::PhysicalCount() || Read(clock+0x6128) || Read(row+0x84)!=car || (Read(row+0xC10)&255))return "clock";
    const auto reset=grid_lines::reset.load();
    const auto laps=Read(row+0x18)^key,line=Read(row+0x1C)^key,crossed=Read(row+0xBB0)&255;
    const bool prepare=reset==grid_lines::Reset::Idle;
    const bool withdraw=live_entry::ReadWord(live_entry::Withdraw)!=0;
    if(prepare){
        if(laps>1 || (withdraw && laps) || (laps && line!=1))return "unexpected lap";
    }else if(laps || line!=0xffffffff || crossed || reset!=grid_lines::Reset::Clean ||
        car!=grid_lines::oldCar || record!=grid_lines::oldRecord || clock!=grid_lines::oldClock ||
        Read(row+0x38) || Read(row+0x70))return "clock owner";
    // Classification can sort the record list. The native removal searches
    // by pointer and shifts its suffix, preserving the other records.
    U32 pool[8]{},before[8]{},kept[7]{};
    if(!initial_load_v2::Bytes(map+0x70,pool,n*4) || !initial_load_v2::Bytes(ids,before,n*4))return "read";
    unsigned live{},seen{},index=n;
    for(unsigned i=0;i<n;++i){
        if(pool[i]==record)index=i;
        const auto id=before[i];
        if(!id)continue;
        if(live>=active || id>8 || id==grid_spare::Target() || (seen&(1u<<id)))return "ids";
        seen|=1u<<id;kept[live++]=id;
    }
    if(index>=n || live!=active || (!middle && before[n-1]))return "missing vacancy";
    const auto intact=[&](bool removed) {
        for(unsigned j=0;j<n;j++){
            if(Read(ids+4*j)!=before[j])return false;
            if(j<n-unsigned(removed) && Read(map+0x70+4*j)!=pool[j+(removed && j>=index)])return false;
        }
        for(unsigned k=0;k<direct_grid::Count();k++){
            const auto& p=l.players[k];
            if(const auto& v=grid_spare::vacancies[k];v.nativeId){
                if(n!=7 || Read(map+0xA0)!=v.record || Read(first+4*k)!=v.car ||
                   (Read(v.car+0x83AC)&65535)!=1)return false;
                continue;
            }
            unsigned matches{};
            for(unsigned j=0;j<n;++j)if(pool[j]==p.record)++matches;
            if(matches!=1 || !p.record || Read(first+4*k)!=Read(p.record+8))return false;
            if(k==at)continue;
            if(departed&(1u<<k)){
                if(Read(p.record+12) || Read(p.record+16) || (Read(p.record+0x70)^key)!=7 ||
                   Read(p.record+0x64)!=2 || (Read(Read(p.record+8)+0x83AC)&65535)!=1)return false;
                continue;
            }
            if(Read(p.record+12)!=p.root || direct_race_progress::State(p.root,l.session,true)!=1)return false;
        }
        return true;
    };
    using grid_spare::Code;
    if(!intact(false))return "original";
    if(!Code(0x827F80,0x245c8b53,0xf18b5608) || !Code(0x827FCC,0x830cc483,0x5fff6846) ||
       !Code(0x827FF1,0x00988683,0x5e010000))return "signature";
    if(prepare){
        grid_lines::Request(clock,record,car,withdraw);
        return nullptr;
    }
    grid_lines::armed.store(0);
    formerAccount[at][0]=Read(record+0x38);formerAccount[at][1]=Read(record+0x3C);
    reinterpret_cast<void(__thiscall*)(void*,U32)>(At(0x827F80))(reinterpret_cast<void*>(map),record);
    if(!intact(true) || Read(map+0x68)!=n-1 || Read(map+0x98)!=9-n || Read(map+0xA0+4*(8-n))!=record ||
       Read(l.roster+0x64)!=n || Read(l.roster+0x5C)!=ids)return "return";
    // Compact the network membership only. Car, clock, ledger and local
    // sample rows keep their original indices for all surviving drivers.
    for(unsigned j=0;j<n;j++){
        const U32 value=j<active?kept[j]:0;
        if(value!=before[j])*reinterpret_cast<volatile U32*>(ids+4*j)=value;
    }
    *reinterpret_cast<volatile U32*>(l.roster+0x64)=n-1;
    l.players[at]=ConfigPlayer{};l.identities[at]=0;
    if(middle){
        l.players[at].nativeId=grid_spare::Target();
        grid_spare::vacancies[at]={grid_spare::Target(),record,car};
    }else{
        direct_grid::active.cars[n-1]=0;direct_grid::active.count=n-1;
    }
    unsigned remaining{};
    if(!direct_race_progress::BoundRoster(l,&remaining) || remaining!=(departed&~(1u<<at)))return "final";
    grid_spare::releasedRows|=1u<<at;
    return nullptr;
}
const char* TryRelease() {
    __try {return ReleaseCar();}
    __except(EXCEPTION_EXECUTE_HANDLER){return "native call";}
}
void ClearBinding(){
    live_entry::Signal(live_entry::Target,0);
    live_entry::Signal(live_entry::Staged,0);
    live_entry::Signal(live_entry::Publish,0);
    live_entry::Signal(live_entry::Bound,0);
    bindingStarted=false;
    applicant=0;
    expected={};
}

// Each game can observe the two departures in a different order. The
// allocator pops the last free record. Only exchange two verified free
// records so the selected car always gets its own record back.
bool SelectVacancy(unsigned id){
    auto& l=initial_load_v2::ledger;
    const auto n=grid_spare::Members(),map=Read(l.data+0x126C);
    if(direct_grid::Count()!=8 || (n!=6 && n!=7) || !direct_race_progress::BoundRoster(l) ||
       Read(l.roster+0x64)!=n || Read(l.data+0x1068)!=n || Read(map)!=At(0x1335DA4) ||
       Read(map+0x58)!=l.data || Read(map+0x60)!=map+0x70 || Read(map+0x64)!=8 ||
       Read(map+0x68)!=n || Read(map+0x90)!=map+0xA0 ||
       Read(map+0x94)!=8 || Read(map+0x98)!=8-n)return false;
    const auto first=Read(Read(heldOwner+0x222C)+0x54);
    unsigned slot=8,other{};
    for(unsigned i=0;i<8;i++){
        const auto& v=grid_spare::vacancies[i];
        if(!v.nativeId)continue;
        if(Read(first+4*i)!=v.car || (Read(v.car+0x83AC)&65535)!=1 || (Read(Read(v.car+0x30)+0x498)&255) ||
           Read(v.car+0x5584)!=l.entries[i] || Read(v.record)!=At(0x13344D8))return false;
        for(unsigned j=0;j<n;j++)if(Read(map+0x70+4*j)==v.record)return false;
        if(v.nativeId==id)slot=i;
        else other=v.record;
    }
    if(slot>=8)return false;
    const auto record=grid_spare::vacancies[slot].record;
    if(n==6 && (!other || other==record))return false;
    grid_spare::index=slot;
    grid_spare::selectedId=id;
    grid_spare::entry=l.entries[slot];
    grid_spare::livery=l.liveries[slot];
    if(!grid_spare::Valid(l.config))return false;
    if(n==6 && Read(map+0xA0)==record && Read(map+0xA4)==other){
        *reinterpret_cast<volatile U32*>(map+0xA0)=other;
        *reinterpret_cast<volatile U32*>(map+0xA4)=record;
    }
    if(Read(map+0xA0+4*(7-n))!=record || (n==6 && Read(map+0xA0)!=other))return false;
    ClearBinding();
    live_entry::mode=2;
    live_entry::Signal(live_entry::Retire,int(id));
    live_entry::Signal(live_entry::Retired,int(direct_race_progress::ReportIndex(l,slot)+1));
    return true;
}

// The arena's next newcomer gets the first parked car. A game that joined late takes
// them in from here on, like the ones that were there before it.
bool SelectParked(unsigned id){
    auto& l=initial_load_v2::ledger;
    const auto n=direct_grid::Count(),map=Read(l.data+0x126C);
    if(!direct_grid::reserved || n>=direct_grid::PhysicalCount() || id!=n+1 || grid_spare::Members()!=n ||
       live_entry::ReadWord(live_entry::Withdraw) || !direct_race_progress::BoundRoster(l) ||
       Read(l.roster+0x64)!=n || Read(l.data+0x1068)!=n || Read(map)!=At(0x1335DA4) || Read(map+0x68)!=n || Read(map+0x98)!=8-n)return false;
    const auto car=Read(Read(Read(heldOwner+0x222C)+0x54)+4*n);
    const auto& next=grid_spare::cars[n];
    if(l.players[n].root || l.entries[n]!=next.entry || Read(car+0x5584)!=next.entry || next.id!=id ||
       (Read(car+0x83AC)&65535)!=1 || (Read(Read(car+0x30)+0x498)&255))return false;
    grid_spare::index=n;
    grid_spare::selectedId=id;
    grid_spare::entry=next.entry;
    grid_spare::livery=next.livery;
    if(!grid_spare::Valid(l.config))return false;
    ClearBinding();
    live_entry::mode=1;
    return true;
}

// Removing the native membership is asynchronous. Let the original race
// advance until the driver really is detached and hidden on this machine.
void Recycle() {
    using namespace live_entry;
    if(!channel || !initialConfigCommitted)return;
    const bool withdrawing=ReadWord(Withdraw)!=0;
    if(const auto pick=ReadWord(Pick);pick && pick<=8 && !withdrawing){
        if(!grid_lines::armed.load())Signal(Pick,(pool ? SelectParked(pick) : SelectVacancy(pick))?0:-1);
        return;
    }
    if(Incoming())return;
    const auto reply=withdrawing ? Restored : Retired;
    if(ReadWord(reply))return;
    const auto id=withdrawing ? ReadWord(Target) : ReadWord(Retire);
    if(id<2 || id>8)return;
    const auto& l=initial_load_v2::ledger;
    if(!l.data || !l.roster || !l.session)return;
    if(withdrawing && !bindingStarted){
        const auto n=grid_spare::Members();
        if(Read(l.data+0x1068)!=n || Read(Read(l.data+0x126C)+0x68)!=n)return;
        // Some games append a zero ID on departure even before a binding.
        const U32 ids=Read(l.roster+0x5C);
        if(n<8 && Read(l.roster+0x64)==n+1 && ids && Read(ids+4*n)==0){
            U32 seen{};
            for(unsigned k=0;k<n;k++){
                const auto active=Read(ids+4*k);
                if(!active || active>8 || active==id || seen&(1u<<active))return;
                seen|=1u<<active;
            }
            unsigned required=(2u<<(grid_spare::SelectedVacant()?direct_grid::Count():n+1))-2u;
            for(const auto& v:grid_spare::vacancies)if(v.nativeId)required&=~(1u<<v.nativeId);
            if(seen!=(required&~(1u<<id)))return;
            *reinterpret_cast<volatile U32*>(l.roster+0x64)=n;
        }
        if(direct_race_progress::BoundRoster(l))Signal(Restored,1);
        return;
    }
    const auto n=direct_grid::Count();
    const auto members=grid_spare::Members();
    if(n<3 || id>n || !grid_spare::Retiring(Read(l.data+0x1068)))return;
    unsigned departed{};
    if(!direct_race_progress::BoundRoster(l,&departed))return;
    for(unsigned i=0;i<n;i++)
        if((departed&(1u<<i)) && (Read(Read(l.players[i].record+8)+0x83AC)&65535)!=1)return;
    if(!direct_grid::reserved || grid_spare::Target()!=id){
        for(unsigned i=0;i<n;++i){
            const auto& player=l.players[i];
            if(player.nativeId!=id || player.root==committedPlayer || !l.entries[i] || !l.liveries[i])continue;
            if(!(departed&(1u<<i)))return;
            grid_spare::selectedId=id;grid_spare::index=i;
            grid_spare::entry=l.entries[i];grid_spare::livery=l.liveries[i];
            direct_grid::physicalSize=direct_grid::PhysicalCount();direct_grid::reserved=true;
            break;
        }
    }
    if(!direct_grid::reserved || grid_spare::Target()!=id)return;
    const auto state=grid_lines::reset.load();
    if(state==grid_lines::Reset::Requested || state==grid_lines::Reset::Withdraw)return;
    const auto at=grid_spare::index,car=Read(l.players[at].record+8);
    if(!car || (Read(car+0x83AC)&65535)!=1)return;
    const auto report=direct_race_progress::ReportIndex(l,at);
    const auto why=TryRelease();
    if(!why && grid_spare::Members()==members)return;
    char line[120]{};
    sprintf_s(line,"DIRECT_ENTRY retired=%u report=%u state=%s\r\n",id,report,why?why:"ready");
    Log(line);
    if(!why)grid_lines::reset.store(grid_lines::Reset::Idle);
    // ReleaseCar verified and removed this owner. Discard its staged root
    // and votes before acknowledging the vacancy, even for an identical car.
    if(!why && !withdrawing && bindingStarted)ClearBinding();
    Signal(reply,why?-1:int(report+1));
}
}
