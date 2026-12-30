namespace grid_stage {
constexpr unsigned limit=direct_grid::Limit;
struct View {
    unsigned local{},candidate{},roster{},cars{},capacity{};
    int liveries[limit]{};
    char places[limit+1]{'-'};
};

// The network can insert a replacement into a hole in the middle of
// the root list. Find its unique native ID again just before binding.
U32 Applicant(U32 data,unsigned id) {
    U32 players[limit]{},match{};
    const auto roots=Read(data+0x1060);
    const auto count=grid_spare::Members()+1;
    if(!id || id>limit || (count<=live_entry::Least() || count>8) || Read(data+0x1068)!=count ||
       !initial_load_v2::Bytes(roots,players,4*count))return 0;
    for(unsigned i=0;i<count;i++){
        const auto root=players[i];
        const auto identity=native_components::Find(Read,root,At(0x149077C));
        if(!root || Read(identity)!=At(0x1334B8C))return 0;
        if((Read(identity+4)&255)!=id)continue;
        if(match)return 0;
        match=root;
    }
    return Read(data+0x1060)==roots && Read(data+0x1068)==count ? match : 0;
}

// Physical grid keys are independent of lobby seats, roster order and car IDs.
// The waiting game has no track yet. Only inspect the racing peers here.
const char* Placement(U32 system,U32 first,unsigned n,char* out) {
    const U32 placement=Read(heldOwner+0x2238),grid=Read(placement+0x1F8);
    const U32 start=Read(grid+0x20),end=Read(grid+0x24);
    if(!placement || !grid || Read(placement+16)!=system || !Read(placement+20) ||
       !initial_load_v2::Ptr(start) || end<=start || end-start>128 || (end-start)%4)return "grid";
    const auto holes=grid_spare::VacancyMask();
    const auto last=direct_grid::PhysicalCount()-1;
    unsigned seen{},used{};
    for(U32 row=start;row<end;row+=4) {
        const U32 slot=Read(row);
        U32 key{},car{};
        if(!initial_load_v2::Ptr(slot,24) || (slot&15) ||
           !LoadedAdapterRead(slot+16,key) || !LoadedAdapterRead(slot+20,car))return "grid-slot";
        if(key>last){if(car)return "grid-range";continue;}
        if(seen&(1u<<key))return "grid-key";
        seen|=1u<<key;
        out[key]='0';
        if(!car)continue;
        if(key>n && !holes){
            if(car!=Read(first+4*key) || (Read(car+0x83AC)&65535)!=1)return "parked car";
            continue;
        }
        if((holes&(1u<<key)) && car==Read(first+4*key))continue;
        if(direct_grid::reserved && Read(car+0x5584)==grid_spare::entry) {
            if(key!=grid_spare::index || car!=Read(first+4*grid_spare::index))return "spare-placement";
            continue;
        }
        unsigned j{};
        while(j<direct_grid::PhysicalCount() && Read(first+4*j)!=car)++j;
        if(j==direct_grid::PhysicalCount() || (used&(1u<<j)))return "grid-car";
        used|=1u<<j;
        out[key]=char('0'+(Read(Read(car+0x5584)+0xC0)&255));
    }
    const unsigned expected=holes ? direct_grid::Mask()^holes : (1u<<n)-1;
    if(used!=expected || seen!=(1u<<(last+1))-1)return "grid-missing";
    return nullptr;
}

const char* Inspect(U32 session,U32 data,bool entering,View& v,bool racing=false) {
    const unsigned n=entering ? direct_grid::Count()-1 : grid_spare::Members();
    const auto find=[](U32 p,U32 type){return native_components::Find(Read,p,At(type));};
    const U32 tree=Read(data+0x1024),roster=find(tree,0x1490868),ids=Read(roster+0x5C);
    const U32 map=Read(data+0x126C),roots=Read(data+0x1060);
    if(n<live_entry::Least() || n>=limit || Read(data+0x1028)!=committedPlayer || Read(tree)!=At(0x1335B88) ||
       Read(roster)!=At(0x13360B4) || Read(roster+0x58)!=session || Read(roster+0x60)!=limit ||
       Read(roster+0x64)!=n || Read(map)!=At(0x1335DA4) || Read(map+0x58)!=data ||
       Read(map+0x54)!=Read(data+0x5C) || Read(Read(data+0x1274)+0x6C)!=map ||
       Read(map+0x60)!=map+0x70 || Read(map+0x64)!=limit || Read(map+0x68)!=n ||
       Read(map+0x90)!=map+0xA0 || Read(map+0x94)!=limit || Read(map+0x98)!=limit-n)return "storage";
    U32 pool[limit]{},players[limit]{};
    if(!initial_load_v2::Bytes(map+0x70,pool,n*4) ||
       !initial_load_v2::Bytes(map+0xA0,pool+n,(limit-n)*4) ||
       !initial_load_v2::Bytes(roots,players,(n+1)*4))return "table";
    const U32 source=find(Read(data+0x68),0x1490720);
    for(unsigned i=0;i<limit;++i) {
        if(!source || Read(pool[i])!=At(0x13344D8) || Read(pool[i]+4)!=source)return "record";
        for(unsigned j=0;j<i;++j)if(pool[j]==pool[i])return "alias";
    }
    const U32 system=Read(heldOwner+0x222C),first=Read(system+0x54),end=Read(system+0x58),cap=Read(system+0x5C);
    if(!initial_load_v2::Ptr(system) || end<first || cap<end || (first|end|cap)&3 ||
       (cap && (!initial_load_v2::Ptr(first) || !initial_load_v2::Ptr(cap-4))))return "physical";
    v.cars=(end-first)/4;
    v.capacity=(cap-first)/4;
    if(v.cars!=(entering?0:direct_grid::PhysicalCount()))return "car-count";
    const U32 clock=Read(heldOwner+0x223C)+0xF8;
    if(!entering && Read(clock+0x60)!=v.cars)return "clock-count";
    if(!entering && direct_grid::reserved){
        const U32 spare=Read(first+4*grid_spare::index);
        if(Read(spare+0x5584)!=grid_spare::entry || Read(spare+0x5588)!=1 ||
           Read(spare+0x55A0)!=system || !Read(spare+0x30) ||
           Read(clock+0x68+grid_spare::index*0xC18+0x84)!=spare)return "spare";
    }
    unsigned used{},members{},timed{};
    for(unsigned i=0;i<n;++i) {
        const unsigned id=Read(ids+4*i);
        if(!id || id>limit || (members&(1u<<id)))return "roster";
        members|=1u<<id;
        v.roster=10*v.roster+id;
    }
    for(unsigned i=0;i<=n;++i) {
        const U32 root=players[i],identity=find(root,0x149077C),vehicle=find(root,0x1490784);
        const unsigned id=Read(identity+4)&255;
        if(Read(root)!=At(0x13359AC) || Read(identity)!=At(0x1334B8C) ||
           !id || id>limit || v.liveries[id-1])return "identity";
        if(!ReadStoredLivery(vehicle,v.liveries[id-1]) || v.liveries[id-1]<=0)return "livery";
        if(root==committedPlayer)v.local=id;
        const U32 provider=find(root,0x14906C8);
        if(!(members&(1u<<id))) {
            const U32 state=Read(find(root,0x1490690)+0x64),ready=find(root,0x14905E4);
            if(v.candidate || Read(state)!=At(racing?0x1337120:0x13370C0) || Read(state+0x58)!=session ||
               Read(state+0x68)!=root)return "candidate";
            if(!racing && (Read(ready)!=At(0x1336370) || (Read(ready+0x5C)&255)!=1))return "ready";
            U32 owner{},link{};
            if(Read(provider)!=At(0x1334BE0) || !LoadedAdapterRead(provider+8,owner) ||
               !LoadedAdapterRead(provider+16,link) || owner || link)return "candidate-link";
            v.candidate=id;
            continue;
        }
        unsigned slot{};
        while(slot<n && Read(pool[slot]+12)!=root)++slot;
        if(slot==n || Read(pool[slot]+16)!=identity || Read(pool[slot]+0x4C)!=session)return "binding";
        if(!entering) {
            const U32 car=Read(pool[slot]+8);
            unsigned j{};
            while(j<v.cars && Read(first+4*j)!=car)++j;
            if(j==v.cars || (used&(1u<<j)) || Read(car+0x55A0)!=system ||
               (Read(Read(car+0x5584)+0xC0)&255)!=id)return "car";
            used|=1u<<j;
            if(Read(provider)!=At(0x1334BE0) || Read(provider+8)!=root || Read(provider+16)!=car)
                return "incumbent-link";
            unsigned row{};
            while(row<v.cars && Read(clock+0x68+row*0xC18+0x84)!=car)++row;
            if(row==v.cars || (timed&(1u<<row)) || Read(clock+0x68+row*0xC18)!=At(0x1360470))return "clock-car";
            timed|=1u<<row;
        }
    }
    if(!entering)if(const auto why=Placement(system,first,n,v.places))return why;
    if(!v.local || !v.candidate || (v.local==v.candidate)!=entering ||
       (Read(session+0x28)&255)!=v.local || Read(data+0x1068)!=n+1 ||
       Read(roster+0x64)!=n || Read(map+0x68)!=n || Read(map+0x98)!=limit-n ||
       Read(map+0xA0+(limit-n-1)*4)!=pool[limit-1] || Read(system+0x54)!=first ||
       Read(system+0x58)!=end || Read(system+0x5C)!=cap)return "changed";
    return "ready-map";
}

bool StageRemote(U32 data,const View& stable);
void Remote(U32 session,U32 data);
void Observe(U32 session) {
    if(!live_entry::channel || !lobbyAcknowledged || Read(session)!=At(0x1335844) ||
       live_entry::ReadWord(live_entry::Withdraw))return;
    const bool entering=live_entry::Incoming();
    const auto target=live_entry::ReadWord(live_entry::Target);
    if(!target || target>8 || (entering ? initialConfigCommitted :
       !direct_grid::reserved || target!=grid_spare::Target() ||
       (!grid_spare::SelectedVacant() && !grid_spare::SpareParked())))return;
    const U32 data=Read(session+0x1EC);
    static unsigned samples{};
    static ULONGLONG next{};
    static char previous[224]{};
    if(Read(data)!=At(0x1336248) || Read(data+0x1068)!=grid_spare::Members()+unsigned(!entering)) {
        samples=0;previous[0]=0;return;
    }
    const auto now=GetTickCount64();
    if(now<next)return;
    next=now+50;
    const U32 allocator=Read(configuredNetwork+0x100C);
    NativeAllocationScope scope(allocator);
    if(!scope.Valid(allocator)){samples=0;previous[0]=0;Log("DIRECT_ENTRY check=allocator\r\n");return;}
    if(!entering && live_entry::ReadWord(live_entry::Publish)==target)Remote(session,data);
    if(!entering && grid_spare::Members()==Read(data+0x1068))return;
    View v{};
    const char* state=Inspect(session,data,entering,v);
    const auto& l=v.liveries;
    char line[224]{};
    sprintf_s(line,"DIRECT_ENTRY check=%s cold=%u local=%u new=%u roster=%u cars=%u capacity=%u places=%s liveries=%d,%d,%d,%d,%d,%d,%d,%d\r\n",
              state,unsigned(entering),v.local,v.candidate,v.roster,v.cars,v.capacity,v.places,l[0],l[1],l[2],l[3],l[4],l[5],l[6],l[7]);
    if(strcmp(previous,line)!=0){strcpy_s(previous,line);samples=0;Log(line);}
    if(!strcmp(state,"ready-map") && !live_entry::ReadWord(live_entry::Staged) && ++samples==4){
        // The next applicant can have the same roster, car and placement.
        samples=0;
        Log("DIRECT_ENTRY stable=4\r\n");
        if(v.candidate!=target || (!entering && !StageRemote(data,v))){
            live_entry::Signal(live_entry::Staged,-1);
            return;
        }
        live_entry::Signal(live_entry::Staged,target);
    }
}
}
