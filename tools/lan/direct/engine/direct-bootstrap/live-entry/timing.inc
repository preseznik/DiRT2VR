namespace grid_lines {
std::atomic<U32> armed{};
U32 LimitUs(){return live_entry::Arena() ? 3600000000u : 535000000u;}
using ClockTick=void(__thiscall*)(void*,const double*);
ClockTick original{};
void Arm(U32 p){ armed.store(p,std::memory_order_release); }
bool CatchUp(U32 now,U32 when,U32 line,U32 crossed) {
    return when && when<now && now-when>=2000000 && line==0xffffffff && !crossed;
}
void Tick(U32 p) {
    if(!p || p!=armed.load(std::memory_order_acquire))return;
    if(live_entry::Arena()){armed.store(0);return;}
    const auto now=Read(p+0x28),key=Read(At(0x147DE90));
    if(!now || now>LimitUs() || Read(p+0x2C) || Read(p)!=At(0x1360454) ||
       Read(p-0xF8)!=At(0x136092C) || Read(heldOwner+0x223C)!=p-0xF8 ||
       Read(p+0x60)!=direct_grid::PhysicalCount() || Read(p+0x6128) || (Read(p+0x14)^key)!=2 ||
       Read(initial_load_v2::ledger.data+0x1068)!=grid_spare::Members()){armed.store(0);return;}
    const auto count=direct_grid::Count();
    unsigned seen{},needed=live_entry::Incoming() ? (1u<<(count-1))-1 : (1u<<(count-1));
    U32 rows[8]{};
    for(unsigned i=0;i<count;i++){
        const U32 row=p+0x68+i*0xC18,car=Read(row+0x84);
        const U32 id=grid_spare::TimingId(Read(Read(car+0x5584)+0xC0)&255);
        if(!id || id>count || (seen&(1u<<(id-1))) || Read(row)!=At(0x1360470) ||
           Read(car+0x55A0)!=Read(heldOwner+0x222C)){armed.store(0);return;}
        seen|=1u<<(id-1);
        if(!(needed&(1u<<(id-1))))continue;
        if(live_entry::Incoming() && grid_spare::TimingId(id)==live_entry::vacantId){
            needed&=~(1u<<(id-1));
            continue;
        }
        if((Read(row+0x18)^key)==1){needed&=~(1u<<(id-1));continue;}
        if(Read(car+0x5588)!=1 || (Read(row+0xC10)&255) || (Read(row+0x18)^key) ||
           Read(car+0x83AC)&255){armed.store(0);return;}
        rows[id-1]=row;
    }
    for(unsigned id=1;id<=count;id++){
        const auto row=rows[id-1];
        if(!row)continue;
        const U32 when=live_entry::ReadWord(live_entry::First+grid_spare::TimingId(id)-1),line=Read(row+0x1C)^key;
        if(!when || when>=LimitUs() || now<when+2000000)continue;
        // Allow native tracking two seconds. Only the pre-line sentinel can
        // change. No writes to lap counts, elapsed times, splits or finishes.
        if(CatchUp(now,when,line,Read(row+0xBB0)&255)){
            reinterpret_cast<void(__thiscall*)(void*,U32)>(At(0x526490))(reinterpret_cast<void*>(row+0x1C),0);
            char detail[128]{};
            sprintf_s(detail,"DIRECT_LINE caught id=%u first=%u elapsed=%u\r\n",id,when,now);Log(detail);
        }
        if((Read(row+0x1C)^key)==0)needed&=~(1u<<(id-1));
    }
    if(!needed){armed.store(0);Log("DIRECT_LINE complete\r\n");}
}
// A late green can let a remote car coast across the line, snap back onto
// the grid, then start again several seconds later. Only extend the repeat
// window for the opening seconds of the race, never for a completed lap.
struct Crossing {
    U32 row{},car{},time{},completed{};
    bool Repeat(U32 current,U32 vehicle,U32 now,U32 laps,U32 line) const {
        return time && row==current && car==vehicle && completed<=1 && laps==completed && line==completed &&
               now>=time && (now-time<1000000 || (!completed && now<8000000));
    }
};
using CrossLine=bool(__thiscall*)(void*,ULONGLONG,U32);
CrossLine cross{};
bool __fastcall Cross(void* self,void*,ULONGLONG offset,U32 flags) {
    static Crossing recent[8]{};
    const U32 row=reinterpret_cast<U32>(self),p=Read(heldOwner+0x223C)+0xF8;
    const U32 delta=row-(p+0x68),key=Read(At(0x147DE90)),car=Read(row+0x84);
    if(delta>=8*0xC18 || delta%0xC18 || Read(p)!=At(0x1360454) || Read(p+0x60)!=direct_grid::PhysicalCount() ||
       (Read(p+0x14)^key)!=static_cast<U32>(RxLaps()) || Read(row)!=At(0x1360470) || Read(car+0x5588)!=1 ||
       (Read(row+0xC10)&255) || Read(row+0x34) || !Read(row+0x30))return cross(self,offset,flags);
    const U32 now=Read(row+0x30);
    auto& last=recent[delta/0xC18];
    if(last.Repeat(row,car,now,Read(row+0x18)^key,Read(row+0x1C)^key)){
        char line[96]{};
        sprintf_s(line,"DIRECT_LINE duplicate id=%u gap_us=%u\r\n",Read(Read(car+0x5584)+0xC0)&255,now-last.time);
        Log(line);
        return false;
    }
    const U32 prior=Read(row+0x1C)^key;
    const bool counted=cross(self,offset,flags);
    const U32 line=Read(row+0x1C)^key,laps=Read(row+0x18)^key;
    // The start can advance the line sentinel without completing a lap.
    if(laps==line && ((prior==0xffffffff && !line) || (counted && line==1)))
        last={row,car,now,laps};
    return counted;
}
// A returning game never supplies the old owner's lap to the new account.
// Replay one validated first split per original on the fresh clock only.
bool ValidSplit(U32 when,U32 ms,U32 now) {
    return when && ms && ms<240000 && when<ms*1000 && ms*1000<now;
}
bool ReadSplits(const U32 (&clocks)[8],U32 target,U32 (&splits)[7]) {
    const auto key=Read(At(0x147DE90)),count=direct_grid::Count();
    const auto id=grid_spare::Incoming();
    if(live_entry::ReadWord(live_entry::First+id-1) || live_entry::ReadWord(live_entry::Split+id-1))return false;
    for(unsigned i=0;i<count;i++){
        const auto row=clocks[i]-0x30;
        if((Read(row+0x1C)^key)!=0xffffffff || (Read(row+0xBB0)&255) || Read(row+0x38))return false;
        if(i+1<count){
            const auto prior=grid_spare::TimingId(i+1)-1;
            const auto when=live_entry::ReadWord(live_entry::First+prior);
            splits[i]=live_entry::ReadWord(live_entry::Split+prior);
            if(prior+1==live_entry::vacantId){
                if(when || splits[i])return false;
                continue;
            }
            if(live_entry::Arena()){if(when || splits[i])return false;continue;}
            if(!when || when>=target || (splits[i] && !ValidSplit(when,splits[i],target)))return false;
        }
    }
    return true;
}
bool Restore(const U32 (&clocks)[8],U32 target,const U32 (&splits)[7]) {
    const auto key=Read(At(0x147DE90));
    const auto count=direct_grid::Count()-1;
    for(unsigned i=0;i<count;i++){
        if(!splits[i])continue;
        const auto row=clocks[i]-0x30,us=splits[i]*1000;
        reinterpret_cast<void(__thiscall*)(void*,U32)>(At(0x526490))(reinterpret_cast<void*>(row+0x1C),0);
        if(!cross(reinterpret_cast<void*>(row),target-us,0) || (Read(row+0x1C)^key)!=1 ||
           (Read(row+0x18)^key)!=1 || Read(row+0x38)!=us || Read(row+0x3C))return false;
    }
    char line[64]{};
    sprintf_s(line,"DIRECT_HISTORY restored=%u fresh=%u\r\n",grid_spare::Members()-1,grid_spare::Incoming());
    Log(line);
    return true;
}

// The frontend validates the retired record, then yields to the clock worker.
// Do not return the record to the free pool until both sides have checked it.
enum class Reset {Idle,Requested,Withdraw,Clean,Failed};
std::atomic<Reset> reset{};
U32 oldClock{},oldRecord{},oldCar{};
void Request(U32 p,U32 record,U32 car,bool withdrawn) {
    armed.store(0);
    oldClock=p;oldRecord=record;oldCar=car;
    reset.store(withdrawn?Reset::Withdraw:Reset::Requested,std::memory_order_release);
}
bool ClearRetired(U32 p,bool withdrawn=false) {
    const auto row=p+0x68+grid_spare::index*0xC18,key=Read(At(0x147DE90)),now=Read(p+0x28);
    const auto car=oldCar,record=oldRecord,bit=Read(At(0x147E2C0))&1;
    if(live_entry::Incoming() || p!=oldClock || p!=Read(heldOwner+0x223C)+0xF8 ||
       Read(p)!=At(0x1360454) || Read(p+0x60)!=direct_grid::PhysicalCount() || Read(p+0x6128) || Read(p+0x2C) ||
       (Read(p+0x14)^key)!=2 ||
       !grid_spare::Retiring(Read(initial_load_v2::ledger.data+0x1068)) || initial_load_v2::ledger.players[grid_spare::index].record!=record ||
       Read(record+8)!=car || Read(record+12) || Read(record+16) || (Read(record+0x40)^key)!=grid_spare::index ||
       (Read(record+0x70)^key)!=7 || Read(record+0x64)!=2 ||
       Read(car+0x5588)!=1 || (Read(car+0x83AC)&65535)!=1 || (Read(Read(car+0x30)+0x498)&255) ||
       Read(row)!=At(0x1360470) || Read(row+0x84)!=car || Read(row+0x34) || (Read(row+0xC10)&255))return false;
    // Never reset a finisher. Only the hidden, detached owner's clock
    // can be reset. A provisional driver cannot have a completed lap.
    const auto laps=Read(row+0x18)^key,line=Read(row+0x1C)^key;
    if(laps>1 || (withdrawn && laps) || (laps && (line!=1 || !Read(row+0x38))) ||
       (!laps && ((line && line!=0xffffffff) || Read(row+0x38) || Read(row+0x70))))return false;
    unsigned seen{};
    const auto count=direct_grid::Count();
    for(unsigned i=0;i<count;i++){
        const auto other=p+0x68+i*0xC18,remote=Read(other+0x84);
        const auto id=Read(Read(remote+0x5584)+0xC0)&255;
        const auto& vacancy=grid_spare::vacancies[i];
        if(!remote || !id || id>count || seen&(1u<<id) || (remote==car)!=(i==grid_spare::index) ||
           (vacancy.nativeId ? vacancy.car!=remote || vacancy.nativeId!=id :
            Read(initial_load_v2::ledger.players[i].record+8)!=remote))return false;
        seen|=1u<<id;
    }
    const auto mode=Read(row+0xBB4);
    reinterpret_cast<void(__thiscall*)(void*,U32,U32)>(At(0xCF3BB0))(reinterpret_cast<void*>(row),1,mode);
    *reinterpret_cast<volatile U32*>(row+0x30)=now;
    *reinterpret_cast<volatile unsigned char*>(row+4)=static_cast<unsigned char>(bit^1);
    return Read(row+0x84)==car && Read(row+0x30)==now && !Read(row+0x34) && !Read(row+0x38) &&
        !Read(row+0x70) && !(Read(row+0x18)^key) && (Read(row+0x1C)^key)==0xffffffff &&
        !(Read(row+0xBB0)&255) && Read(p+0x28)==now && !Read(p+0x6128);
}
void AfterTick(U32 p) {
    const auto request=reset.load(std::memory_order_acquire);
    if(request==Reset::Requested || request==Reset::Withdraw){
        const bool withdrawn=request==Reset::Withdraw;
        const bool ok=ClearRetired(p,withdrawn);
        char line[64]{};
        sprintf_s(line,"DIRECT_HISTORY %s=%u\r\n",withdrawn?"withdrawn":"cleared",grid_spare::Target());
        Log(ok?line:"DIRECT_HISTORY reset declined\r\n");
        reset.store(ok?Reset::Clean:Reset::Failed,std::memory_order_release);
    }
    Tick(p);
}
void __fastcall Observe(void* self,void*,const double* dt) {
    original(self,dt);
    AfterTick(reinterpret_cast<U32>(self)+0xF8);
}
bool Install() {
    // Both stock and custom circuits need the crossing guard even when
    // nobody can join mid-race. Stage starts use different timing rules.
    if(RxRequest().race!=1 && RxRequest().race!=3)return true;
    constexpr unsigned char site[]={0x6a,0xff,0x8d,0x4e,0x1c,0xe8,0xc5,0x28,0x83,0xff};
    constexpr unsigned char tick[]={86,139,241,139,70,4,139,80,4,87,139,124};
    if(live_entry::channel) {
        if(!trace::ReadableEqual(reinterpret_cast<void*>(At(0xCF3BC1)),site,sizeof(site)))return false;
        constexpr unsigned char init[]={0x56,0x8b,0xf1,0xe8,0xf8,0xfd,0xff,0xff,0x8b,0x44,0x24,0x08};
        constexpr unsigned char clear[]={0x83,0xec,8,0x53,0x55,0x56,0x8b,0xf1,0x57,0x33,0xdb,0x53};
        if(!trace::ReadableEqual(reinterpret_cast<void*>(At(0xCF3BB0)),init,sizeof(init)) ||
           !trace::ReadableEqual(reinterpret_cast<void*>(At(0xCF39B0)),clear,sizeof(clear)))return false;
    }
    constexpr unsigned char crossing[]={0x83,0xEC,8,0x53,0x56,0x32,0xDB,0xF6,5};
    constexpr unsigned char caller[]={0xE8,2,0xDD,0xFF,0xFF,0x84,0xC0,0x0F,0x84};
    auto target=reinterpret_cast<void*>(At(0xCF3F40));
    if(!trace::ReadableEqual(target,crossing,sizeof(crossing)) ||
       !trace::ReadableEqual(reinterpret_cast<void*>(At(0xCF6239)),caller,sizeof(caller)) ||
       MH_CreateHook(target,reinterpret_cast<void*>(&Cross),reinterpret_cast<void**>(&cross))!=MH_OK)return false;
    if(!live_entry::channel || live_entry::Incoming())return true; // no extra clock callback
    auto fn=reinterpret_cast<void*>(At(0xCF8F30));
    return Read(At(0x1360930))==At(0xCF8F30) && trace::ReadableEqual(fn,tick,sizeof(tick)) &&
        MH_CreateHook(fn,reinterpret_cast<void*>(&Observe),reinterpret_cast<void**>(&original))==MH_OK;
}
}
