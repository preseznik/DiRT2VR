// Only the incoming client transitions. The existing games keep racing.
namespace grid_racing {
// Publish one request after the native racing transition. Only the clock
// worker can consume it, at the end of one positive tick before local input.
using ClockTick=void (__thiscall*)(void*,const double*);
ClockTick originalTick{};
std::atomic<U32> pending{};
ULONGLONG origin{};

void RequestClock() {
    origin=live_entry::ReadWord(live_entry::Epoch);
    if(origin && origin<=(live_entry::Arena() ? 2000000000u : 240000000u) && Read(heldOwner+0x223C))
        pending.store(Read(heldOwner+0x223C)+0xF8,std::memory_order_release);
}
bool Align(U32 p) {
    const auto& l=initial_load_v2::ledger;
    const U32 before=Read(p+0x28),bit=Read(At(0x147E2C0))&1,flags=Read(p+0x10);
    if(!before || before>500000 || Read(p+0x2C) || !Read(p+0x20) || Read(p+0x20)>100000 ||
       !cold_grid::registered || l.host || heldOwner!=l.game || l.session!=joinedSession ||
       Read(l.game+0x223C)!=p-0xF8 || Read(p-0xF8)!=At(0x136092C) || Read(p)!=At(0x1360454) ||
       Read(p+4)!=At(0x1360400) || Read(p+0x60)!=direct_grid::PhysicalCount() || Read(p+0x6128) ||
       ((flags&255)^bit)!=1 || (((flags>>8)&255)^bit) || Read(l.data+0x1068)!=grid_spare::LocalRow()+1 ||
       (Read(p+0x14)^Read(At(0x147DE90)))!=U32(RxLaps()))return false;
    U32 clocks[8]{};
    // Parked cars count along, for the drivers who come after this one.
    for(unsigned i=0;i<direct_grid::PhysicalCount();i++){
        const U32 row=p+0x68+i*0xC18,car=Read(row+0x84);
        const U32 id=grid_spare::TimingId(Read(Read(car+0x5584)+0xC0)&255);
        if(!car || !id || id>direct_grid::PhysicalCount() || clocks[id-1] || Read(row)!=At(0x1360470) ||
           Read(car+0x5588)!=(id==direct_grid::Count()?0u:1u) || Read(car+0x55A0)!=Read(l.game+0x222C) ||
           (id==direct_grid::Count() && Read(l.players[grid_spare::LocalRow()].record+8)!=car) || ((Read(row+4)&255)^bit)!=1 ||
           Read(row+0x30)!=before || Read(row+0x34) || (Read(row+0xC10)&255) ||
           (Read(row+0x18)^Read(At(0x147DE90)))!=0)return false;
        clocks[id-1]=row+0x30;
    }
    ULONGLONG now{};
    if(!direct_race_progress::SessionTime(l,now) || now<=origin+before)return false;
    // An arena can be open for hours. Its clock decides nothing, so it stops short of what fits.
    if(live_entry::Arena() && now-origin>grid_lines::LimitUs())now=origin+grid_lines::LimitUs();
    if(now-origin>grid_lines::LimitUs())return false;
    const auto target=U32(now-origin);
    U32 splits[7]{};
    if(!grid_lines::ReadSplits(clocks,target,splits))return false;
    *reinterpret_cast<volatile U32*>(p+0x28)=target;
    for(unsigned i=0;i<direct_grid::PhysicalCount();i++)*reinterpret_cast<volatile U32*>(clocks[i])=target;
    if(!grid_lines::Restore(clocks,target,splits))return false;
    grid_lines::Arm(p);
    live_entry::Signal(live_entry::Bound,grid_spare::Incoming());
    char line[180]{};
    sprintf_s(line,"DIRECT_CLOCK original=%u session=%llu origin=%llu elapsed=%u\r\n",before,now,origin,target);
    Log(line);
    return true;
}
void __fastcall ObserveClock(void* self,void*,const double* dt) {
    originalTick(self,dt);
    const U32 p=reinterpret_cast<U32>(self)+0xF8;
    if(p==pending.load(std::memory_order_acquire) && pending.exchange(0)==p && !Align(p)){
        Log("DIRECT_CLOCK declined\r\n");
        live_entry::Signal(live_entry::Bound,-1);
    }
    grid_lines::AfterTick(p);
}
bool InstallClock() {
    if(!live_entry::Incoming())return true;
    constexpr unsigned char op[]{86,139,241,139,70,4,139,80,4,87,139,124};
    auto fn=reinterpret_cast<void*>(At(0xCF8F30));
    return
        Read(At(0x1360930))==At(0xCF8F30) && trace::ReadableEqual(fn,op,sizeof(op)) &&
        MH_CreateHook(fn,reinterpret_cast<void*>(&ObserveClock),reinterpret_cast<void**>(&originalTick))==MH_OK;
}
struct Scope {
    U32 game{},session{},thread{},allocator{},slot{},previous{},car{};
    NativeAllocationScope* live{};
    bool Current(bool closed) const {
        const auto& l=initial_load_v2::ledger;
        if(!cold_grid::registered || game!=heldOwner || l.game!=game || l.session!=session || session!=joinedSession ||
           thread!=GetCurrentThreadId() || thread!=l.thread || allocator!=Read(l.network+0x100C) ||
           Read(At(0x147D1F8))!=slot || !l.began || !SelectedCareerLoaded() ||
           activation_live_v1::attempt.stage!=native_activation::Stage::Complete ||
           !activation_live_v1::attempt.naturalGreenObserved || Read(l.data+0x1028)!=committedPlayer ||
           Read(l.data+0x1068)!=grid_spare::LocalRow()+1 || Read(l.roster+0x64)!=grid_spare::LocalRow()+1 || Read(game+0x2CF0)!=l.network ||
           Read(session+0x1EC)!=l.data || Read(l.players[grid_spare::LocalRow()].record+8)!=car || Read(car+0x5588) ||
           Read(car+0x55A0)!=Read(game+0x222C) || (Read(Read(car+0x5584)+0xC0)&255)!=grid_spare::Incoming())return false;
        return closed ? !live && reinterpret_cast<U32>(TlsGetValue(slot))==previous :
            live && live->slot==slot && live->previous==previous && live->Valid(allocator);
    }
};
using Execution=late_racer_runtime_v1::Execution<decltype(LoadedAdapterRead),Scope>;
bool Dispatch(Execution& call,late_racer_transition_v1::Owners seed) {
    __try {return call.Run(seed);}
    __except(EXCEPTION_EXECUTE_HANDLER){call.Exception(GetExceptionCode());return false;}
}
void Tick() {
    const bool enabled=live_entry::Incoming();
    static bool attempted{};
    if(!enabled || attempted || !cold_grid::registered ||
       activation_live_v1::attempt.stage!=native_activation::Stage::Complete)return;
    const auto& l=initial_load_v2::ledger;
    static const auto green=GetTickCount64();
    if(GetTickCount64()-green<250)return;
    attempted=true;
    const U32 car=Read(l.players[grid_spare::LocalRow()].record+8),slot=Read(At(0x147D1F8)),allocator=Read(l.network+0x100C);
    if(slot>=1088 || !allocator || !car || l.host || l.players[grid_spare::LocalRow()].root!=committedPlayer || l.nativeIds[grid_spare::LocalRow()]!=grid_spare::Incoming() ||
       !cold_grid::Waiting(l.tree,l.session) || allocator!=l.allocator ||
       !initial_load_v2::Flag(l.game+0x2E80,1) || !initial_load_v2::Flag(l.game+0x2E81,1)){
        Log("DIRECT_RACER invalid local driver\r\n");return;
    }
    Scope window{l.game,l.session,l.thread,allocator,slot,reinterpret_cast<U32>(TlsGetValue(slot)),car};
    Execution call(LoadedAdapterRead,window,base,car);
    bool dispatched=false;
    {
        NativeAllocationScope scope(allocator);
        window.live=&scope;
        late_racer_transition_v1::Owners seed{};
        seed.image=base;seed.game=l.game;seed.session=l.session;seed.data=l.data;seed.localRoot=committedPlayer;
        seed.thread=l.thread;seed.callback=U32(holdCalls);seed.scope=reinterpret_cast<U32>(scope.words);
        seed.allocator=allocator;seed.localId=grid_spare::Incoming();
        // Settings readback validates the frontend thread's current allocation frame.
        if(window.Current(false) && NativeDriverSettingsReady(l.game))dispatched=Dispatch(call,seed);
        call.Unbind();
        window.live=nullptr;
    }
    const bool ok=dispatched && call.Closed() && NativeStateDescriptor(committedPlayer)==At(0x1490BA0);
    if(ok && grid_stage::TrackVacancy()){
        RequestClock();
    }else live_entry::Signal(live_entry::Bound,-1);
    const auto& r=call.attempt.Result();
    const auto& fail=call.failure;
    char line[360]{};
    sprintf_s(line,"DIRECT_RACER entered=%u accepted=%u calls=%u gate=%u field=%08x actual=%08x expected=%08x phase=%u ready=%u changed=%u state=%08x exception=%08x\r\n",
        call.entered,unsigned(ok),call.checks,unsigned(fail.gate),fail.address,fail.actual,fail.expected,r.lastPhase,
        r.readyValue,r.transitionReturned,NativeStateDescriptor(committedPlayer)-base+0x400000,call.exception);
    Log(line);
}
}
