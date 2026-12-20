// Direct has already collected every driver's car. The native host still
// offers a 30-second choice window. Only shorten that menu window once the
// complete native roster agrees with the launcher's frozen choices.
namespace direct_selection {
using Tick=U32*(__thiscall*)(void*,U32*,U32,int);
Tick original{};
bool checked{};

bool GridReady(U32 state) {
    if(!roundCarCommitted || initialConfigAttempted || !lobbyAcknowledged ||
       !direct_grid::active.cars[0] || !hostSession || Read(state)!=At(0x1336DFC) ||
       Read(state+0x58)!=hostSession || Read(hostHolder+0x18)!=hostSession ||
       Read(hostHolder+8)!=1 || Read(hostHolder+0x24)!=hostTransport ||
       Read(hostSession+0x24)!=0 || !(Read(hostSession+0x6C)&0xff))return false;
    const U32 data=Read(hostSession+0x1EC),tree=Read(data+0x1024);
    if(Read(data)!=At(0x1336248) || Read(data+0x1028)!=committedPlayer ||
       Read(tree)!=At(0x1335B88) || Read(data+0x1068)!=direct_grid::Count() ||
       Read(native_components::Find(Read,tree,At(0x1490690))+0x64)!=state)return false;
    const U32 database=Read(Read(loadOwner+0x2E84)+0xC);
    if(!database || database!=localChoice.rule.database || !configuredNetwork ||
       Read(loadOwner+0x2CF0)!=configuredNetwork || Read(configuredNetwork+0x2174)!=hostContainer ||
       Read(hostContainer+0x2450)!=hostHolder)return false;
    const U32 allocator=Read(configuredNetwork+0x100C);
    if(!allocator)return false;
    NativeAllocationScope scope(allocator);
    if(!scope.Valid(allocator))return false;

    // The race roster and its mapping are built *after* this menu closes.
    // Check the replicated lobby players here. ConfigPlayers still checks
    // the final mapping and each car before the game starts loading.
    const U32 array=Read(data+0x1060);
    if(array<0x10000 || array>0x7fffffffu-direct_grid::Bytes())return false;
    U32 ids[direct_grid::Limit]{},vehicles[direct_grid::Limit]{};
    unsigned selected{},locals{};
    for(unsigned i=0;i<direct_grid::Count();++i) {
        const U32 player=Read(array+4*i);
        if(!player || NativeStateDescriptor(player)!=At(0x1490B8C))return false;
        const U32 identity=native_components::Find(Read,player,At(0x149077C));
        if(Read(identity)!=At(0x1334B8C))return false;
        ids[i]=Read(identity+4)&0xff;
        vehicles[i]=native_components::Find(Read,player,At(0x1490784));
        for(unsigned j=0;j<i;++j)
            if(ids[i]==ids[j] || vehicles[i]==vehicles[j])return false;
        int livery{};
        distinct_cars::Choice choice{};
        if(!ReadStoredLivery(vehicles[i],livery) || livery<=0 ||
           !InspectChoice(localChoice.rule,livery,choice) ||
           !direct_grid::TakeCar(choice.vehicle,selected))return false;
        if(player==committedPlayer) {
            if(vehicles[i]!=committedVehicleOwner || !(choice==localChoice.actual))return false;
            ++locals;
        }
    }
    return locals==1 && Read(data+0x1060)==array && Read(data+0x1068)==direct_grid::Count();
}

U32* __fastcall SelectionTick(void* self,void*,U32* next,U32 step,int elapsed) {
    // Stay on the game thread. A frame need not contain the last replicated
    // selection yet. On uncertainty the stock transition remains in control.
    if(GetCurrentThreadId()==static_cast<DWORD>(holdThread) && armed && !holdFailed &&
       elapsed>=2000 && elapsed<=30000 && !checked && roundCarCommitted) {
        checked=true;
        const bool ready=GridReady(reinterpret_cast<U32>(self));
        char line[128]{};
        sprintf_s(line,"DIRECT_SELECTION elapsed=%d drivers=%u agreed=%u\r\n",elapsed,direct_grid::Count(),unsigned(ready));
        Log(line);
        // Keep the native host check and transition. No session clock,
        // starting lights, loading acknowledgement or result is modified.
        if(ready)elapsed=30001;
    }
    return original(self,next,step,elapsed);
}

bool Install() {
    constexpr unsigned char body[]{
        0x56,0x8B,0x74,0x24,0x08,0x57,0x8B,0x7C,0x24,0x14,0xC7,0x06,0,0,0,0,
        0x89,0x79,0x64,0xE8,0x58,0xC6,0xF5,0xFF,0x84,0xC0,0x8B,0xC6,0x74,0x0E,
        0x81,0xFF,0x30,0x75,0,0,0x7E,0x06,0xC7,0x06};
    constexpr unsigned char tail[]{0x5F,0x5E,0xC2,0x0C,0};
    auto target=reinterpret_cast<void*>(At(0x8B9BC0));
    if(Read(At(0x1336DFC)+0x10)!=At(0x8B9BC0) || Read(At(0x8B9BE8))!=At(0x1490BB0) ||
       !trace::ReadableEqual(target,body,sizeof(body)) ||
       !trace::ReadableEqual(reinterpret_cast<void*>(At(0x8B9BEC)),tail,sizeof(tail)))return false;
    return MH_CreateHook(target,reinterpret_cast<void*>(SelectionTick),reinterpret_cast<void**>(&original))==MH_OK;
}
}
