// Late client only. One gated attempt per process, on the owning game thread.
// Never repeat a partially completed native operation.
namespace cold_grid {
U32 State(U32 root) { return Read(native_components::Find(Read,root,At(0x1490690))+0x64); }
bool Player(U32 player,U32 state) {
    const bool local=player==committedPlayer;
    return Read(state)==At(local?0x13370C0:0x1337120) &&
        NativeStateDescriptor(player)==At(local?0x1490C28:0x1490BA0) &&
        Read(state+0x58)==joinedSession && Read(state+0x68)==player;
}
bool Waiting(U32 tree,U32 session) {
    const auto state=State(tree);
    return session==joinedSession && session && Read(Read(session+0x1EC)+0x1024)==tree &&
        direct_grid::Count()==grid_spare::LocalRow()+1 && lobbyAcknowledged && Read(state)==At(0x1336DAC) &&
        NativeStateDescriptor(tree)==At(0x1490BD0) && Read(state+0x58)==session &&
        Player(committedPlayer,State(committedPlayer));
}
bool Empty(U32 system) {
    return initial_load_v2::Ptr(system) && !Read(system+0x54) && !Read(system+0x58) && !Read(system+0x5C);
}
bool CheckedCode() {
    return entry_code::rebuild(LoadedAdapterRead,base) && entry_code::mode(LoadedAdapterRead,base);
}
bool Current(U32 service,ConfigRef& config) {
    return reinterpret_cast<config_abi::AcquireConfig>(At(0x733D30))(reinterpret_cast<void*>(service),&config.ref)==&config.ref && config.Valid();
}
bool Prior(U32 owner,U32 network,U32 data,U32 service,ConfigRef& old) {
    const U32 mode=Read(owner+0x2E9C),zero=Read(owner+0x2EAC),wrapper=Read(network+0x2238),rx=Read(owner+0x2EB0);
    if(!Current(service,old))return false;
    return Read(Read(owner+0x2E88)+0xAC0)==1 && Read(service+0x3C)==U32(RxRequest().selected.model) &&
        Read(mode)==At(0x1331140) && Read(mode+0x28)==old.ref.pointer && Read(mode+4)==zero &&
        !Read(mode+0x24) && !Read(mode+0x58) && Read(mode+0x30)==1 && !Read(mode+0x34) &&
        Read(mode+8)==rx && Read(rx)==At(0x13315B8) && !Read(rx+0x44) && Read(zero)==At(0x1331558) &&
        Read(zero+0x18)==old.ref.pointer && !Read(old.ref.pointer+0x40) && !Read(old.ref.pointer+0x80) &&
        Read(mode+0x50)==network && Read(mode+0x2C)==wrapper+0x58 && Read(wrapper)==At(0x1335E0C) &&
        Read(wrapper+0x58)==At(0x1335DD4) && Read(wrapper+0x60)==Read(data+0x126C) &&
        Read(wrapper+0x5C)==network+0x1010 && Empty(Read(owner+0x222C)) && CheckedCode();
}
bool Rebind(U32 owner,U32 network,U32 service,U32 old,U32 config) {
    // Check the vector length independently from allocator capacity.
    const auto full=[](U32 begin,U32 end,U32 limit) {
        return !(begin&3) && end==begin+direct_grid::PhysicalBytes() && limit>=end && limit-end<=32 &&
            !((limit-end)&3) && initial_load_v2::Ptr(begin,limit-begin);
    };
    const U32 mode=Read(owner+0x2E9C),zero=Read(owner+0x2EAC),wrapper=Read(network+0x2238),system=Read(owner+0x222C);
    const U32 entries=Read(config+0x20);
    if(config==old || Read(config+0x40) || Read(old+4)!=3 || Read(old+0x20) || Read(old+0x24)) {
        Log("DIRECT_COLD old config still in use or unsupported event\r\n");return false;
    }
    for(unsigned step=0;step<3;step++) {
        const U32 expected=step==2?config:old;
        char line[340]{};
        sprintf_s(line,"DIRECT_COLD step=%u old=%08x new=%08x mode=%08x module=%08x kind=%08x flag=%u ready=%u empty=%u links=%u entries=%u\r\n",
            step,old,config,Read(mode+0x28),Read(zero+0x18),Read(config+0x80),Read(Read(entries)+0xB0)&255,
            unsigned(Waiting(Read(Read(joinedSession+0x1EC)+0x1024),joinedSession)),unsigned(Empty(system)),
            unsigned(Read(mode+0x2C)==wrapper+0x58 && Read(mode+4)==zero),Read(config+0x68)-Read(config+0x64));
        Log(line);
        // Selection creates the mode records. Only the subsequent mode init
        // consumes the selected mode and the per-entry special branch flags.
        if(step==2) {
            const U32 rows=Read(config+0x64),module=Read(zero+8);
            sprintf_s(line,"DIRECT_COLD vectors rows=%u/%u module=%u/%u init=%u\r\n",Read(config+0x68)-rows,
                Read(config+0x6C)-rows,Read(zero+12)-module,Read(zero+16)-module,Read(zero+0x14)&255);
            Log(line);
            if(Read(config+0x80) || (Read(zero+0x14)&255) || !full(rows,Read(config+0x68),Read(config+0x6C)) ||
               !full(module,Read(zero+12),Read(zero+16)) || (rows<Read(zero+16) && module<Read(config+0x6C)))return false;
            for(unsigned i=0;i<direct_grid::PhysicalCount();i++) {
                const U32 row=Read(rows+4*i),entry=Read(entries+4*i);
                if(Read(module+4*i)!=row || Read(row)!=At(0x1330A18) || Read(row+8)!=entry || (Read(entry+0xB0)&255)){
                    sprintf_s(line,"DIRECT_COLD invalid row=%u same=%u type=%u entry=%u special=%u\r\n",i,
                        unsigned(Read(module+4*i)==row),unsigned(Read(row)==At(0x1330A18)),unsigned(Read(row+8)==entry),
                        Read(entry+0xB0)&255);Log(line);return false;
                }
                for(unsigned j=0;j<i;j++)if(Read(rows+4*j)==row)return false;
            }
        }
        if(!Empty(system) || !Waiting(Read(Read(joinedSession+0x1EC)+0x1024),joinedSession) ||
           Read(mode+0x28)!=expected || Read(zero+0x18)!=(step==2?0:old) || Read(mode+0x2C)!=wrapper+0x58 ||
           Read(mode+4)!=zero || Read(owner+0x222C)!=system || Read(At(0x1335DD4)+4)!=At(0x82DB00) ||
           Read(At(0x1331558)+0x1C)!=At(0x800D90) || Read(At(0x1331558)+0x30)!=At(0x7DA850) ||
           (step==1 && (Read(config+0x64) || Read(config+0x68) || Read(config+0x6C)))){Log("DIRECT_COLD owner mismatch\r\n");return false;}
        if(!CheckedCode()){Log("DIRECT_COLD mode signatures changed\r\n");return false;}
        ConfigRef arg(0x132A450);
        if(!Current(service,arg) || arg.ref.pointer!=config){Log("DIRECT_COLD stale reference\r\n");return false;}
        auto transfer=arg.ref;
        arg.ref.pointer=0; // the original consumes its owning by-value argument
        if(step==2)
            reinterpret_cast<void(__thiscall*)(void*,config_abi::Ref32,U32)>(At(0x7BEC90))(reinterpret_cast<void*>(mode),transfer,system);
        else
            reinterpret_cast<void(__thiscall*)(void*,config_abi::Ref32)>(At(step?0x7BF050:0x82DB00))(reinterpret_cast<void*>(step?mode:wrapper+0x58),transfer);
        Log(step==0?"DIRECT_COLD network prepared\r\n":step==1?"DIRECT_COLD mode selected\r\n":"DIRECT_COLD mode initialized\r\n");
    }
    const U32 rows=Read(config+0x64);
    if(!Empty(system) || !full(rows,Read(config+0x68),Read(config+0x6C)) ||
       Read(mode+0x28)!=config || Read(zero+0x18)!=config ||
       (Read(zero+0x14)&255)!=1 || (Read(mode+0x5C)&255)!=1 || Read(old+4)!=1)return false;
    for(unsigned i=0;i<direct_grid::PhysicalCount();i++){
        const auto row=Read(rows+4*i);
        if(Read(row)!=At(0x1330A18) || Read(row+8)!=Read(entries+4*i))return false;
    }
    return true;
}
const char* Append(U32 session) {
    const U32 data=Read(session+0x1EC),tree=Read(data+0x1024),map=Read(data+0x126C);
    const U32 roster=native_components::Find(Read,tree,At(0x1490868)),ids=Read(roster+0x5C);
    const U32 detail=native_components::Find(Read,tree,At(0x149065C));
    const U32 identity=native_components::Find(Read,committedPlayer,At(0x149077C));
    const U32 attr=native_components::Find(Read,committedPlayer,At(0x149064C));
    grid_stage::View v{};
    if(!Waiting(tree,session) || initialConfigCommitted || initialConfigAttempted || roundCarCommitted ||
       !detail || !attr || !identity || !Empty(Read(heldOwner+0x222C)))return "owner";
    if(strcmp(grid_stage::Inspect(session,data,true,v),"ready-map") || v.local!=grid_spare::Incoming() || v.candidate!=v.local)return "map";
    U32 pool[7]{},before[7]{};
    const auto n=grid_spare::LocalRow();
    if(!initial_load_v2::Bytes(map+0x70,pool,n*4) || !initial_load_v2::Bytes(ids,before,n*4))return "prefix";
    for(unsigned i=0;i<n;++i) {
        const auto record=pool[i];
        const U32 root=Read(record+12);
        if(!Player(root,State(root)))return "active player";
    }
    if(!InitialConfigSignatures() || !RevalidateLocalChoice() ||
       !entry_code::record(LoadedAdapterRead,base) || !CheckedCode())return "signature";
    ConfigRef old(0x132A450);
    if(!Prior(heldOwner,configuredNetwork,data,Read(Read(heldOwner+0x2E88)+0x34),old))return "prior owner";
    return grid_stage::Publish(session,committedPlayer,v,map,roster,ids,detail,attr,identity,pool,before,
                               [&]{return Waiting(tree,session);});
}
const char* Attempt(U32 session) {
    __try {return Append(session);}
    __except(EXCEPTION_EXECUTE_HANDLER){return "exception";}
}
void Tick(U32 session) {
    static bool attempted{};
    if(!live_entry::Incoming() || attempted || !lobbyAcknowledged ||
       !live_entry::ReadWord(live_entry::Staged) || live_entry::ReadWord(live_entry::Withdraw) ||
       live_entry::ReadWord(live_entry::Publish)!=grid_spare::Incoming())return;
    attempted=true;
    const U32 allocator=Read(configuredNetwork+0x100C);
    NativeAllocationScope scope(allocator);
    const char* why=scope.Valid(allocator)?Attempt(session):"allocator";
    if(why){char line[96]{};sprintf_s(line,"DIRECT_COLD failed %s\r\n",why);Log(line);return;}
    prepared=true;
    Log("DIRECT_COLD appended local driver, original records retained\r\n");
}
void Registered() {
    static bool noted{};
    if(noted)return;
    noted=true;
    const U32 system=Read(heldOwner+0x222C),first=Read(system+0x54);
    if(!initial_load_v2::Ptr(first,direct_grid::PhysicalBytes()) || Read(system+0x58)!=first+direct_grid::PhysicalBytes()){Log("DIRECT_COLD failed physical count\r\n");return;}
    unsigned seen{},local{};
    for(unsigned i=0;i<direct_grid::PhysicalCount();i++){
        const U32 car=Read(first+4*i),id=Read(Read(car+0x5584)+0xC0)&255;
        if(!id || id>8 || Read(car+0x55A0)!=system || Read(car+0x5588)>1){Log("DIRECT_COLD failed physical ID\r\n");return;}
        seen|=1u<<id;
        if(!Read(car+0x5588))local|=1u<<id;
    }
    registered=seen==(direct_grid::PhysicalMask()<<1) && local==(1u<<grid_spare::Incoming()) && loaded_ack_adapter_v2::Completed(loaded_ack_adapter_v2::Context(),false);
    char line[64]{};
    sprintf_s(line,"DIRECT_COLD loaded local=%u\r\n",grid_spare::Incoming());
    Log(registered?line:"DIRECT_COLD failed physical owners or completion\r\n");
}
}
