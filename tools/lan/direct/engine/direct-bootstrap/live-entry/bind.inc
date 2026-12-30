namespace grid_stage {
// The normal placement pass reactivates all cars, including the unowned ones.
// Wait for that pass, then retire only the unowned cars before the lights.
void Park() {
    static bool attempted{};
    if(attempted || !grid_spare::Enabled() || !direct_grid::reserved ||
       (activation_live_v1::attempt.stage!=native_activation::Stage::Running &&
        !((live_entry::vacantId || live_entry::Arena()) && activation_live_v1::attempt.stage==native_activation::Stage::Complete)))return;
    const unsigned n=grid_spare::index,total=direct_grid::PhysicalCount();
    auto& l=initial_load_v2::ledger;
    const auto system=Read(heldOwner+0x222C),first=Read(system+0x54);
    if(!grid_spare::Valid(l.config) || total<=n || Read(Read(l.data+0x126C)+0x68)!=n ||
       Read(l.data+0x1068)!=n || !initial_load_v2::Ptr(first,4*total) || Read(system+0x58)!=first+4*total)return;
    for(unsigned k=n;k<total;k++){
        const auto car=Read(first+4*k);
        if(Read(car+0x5584)!=grid_spare::cars[k].entry || Read(car+0x55A0)!=system || Read(car+0x5564)!=k ||
           Read(car+0x5588)!=1 || !Read(Read(car+0x30)+0x1180))return;
        for(unsigned i=0;i<k;i++)if(Read(first+4*i)==car)return;
    }
    for(unsigned i=0;i<n;i++)if(Read(l.players[i].record+8)!=Read(first+4*i))return;
    constexpr unsigned char hide[]{0xE8,0xAB,0xA7,0x02,0x00,0xC6,0x86,0xAD,0x83,0,0,0};
    if(!grid_spare::Code(0xDC38A0,0x83ec8b55,0xec83f0e4) ||
       !trace::ReadableEqual(reinterpret_cast<void*>(At(0xDC3B30)),hide,sizeof(hide)))return;
    attempted=true;
    unsigned parked{};
    for(unsigned k=n;k<total;k++){
        const auto car=Read(first+4*k);
        auto* object=reinterpret_cast<void*>(car);
        if(initial_load_v2::Flag(car+0x83AC,0))
            reinterpret_cast<bool(__thiscall*)(void*,int)>(At(0xDC38A0))(object,0);
        if(initial_load_v2::Flag(car+0x83AC,1) && initial_load_v2::Flag(car+0x83AD,1))
            reinterpret_cast<initial_load_v2::NoArgs>(At(0xDC3AE0))(object);
        if((Read(car+0x83AC)&65535)==1 && !(Read(Read(car+0x30)+0x498)&255))++parked;
    }
    if(parked==total-n){
        char line[64]{};
        sprintf_s(line,"DIRECT_ENTRY spare parked=%u\r\n",parked);
        Log(line);
        live_entry::Signal(live_entry::Parked,1);
    }
}
U32 Component(U32 root,U32 key){return native_components::Find(Read,root,At(key));}
// A late game can load seven drivers while the other car stays hidden.
// Only extend its result ledger once the local racing transition completes.
bool TrackVacancy(){
    const auto id=live_entry::vacantId;
    if(!id)return true;
    auto& l=initial_load_v2::ledger;
    const auto car=Read(Read(Read(heldOwner+0x222C)+0x54)+28);
    const auto map=Read(l.data+0x126C),record=Read(map+0xA0);
    if(!grid_spare::Valid(l.config) || Read(map+0x68)!=7 || Read(map+0x98)!=1 ||
       Read(record)!=At(0x13344D8) || direct_grid::Count()!=7 ||
       l.players[7].root || l.players[7].record || l.nativeIds[7]!=id ||
       Read(car+0x5584)!=grid_spare::entry || (Read(car+0x83AC)&65535)!=1 ||
       l.entries[7]!=grid_spare::entry || (Read(Read(car+0x30)+0x498)&255))return false;
    l.players[7].nativeId=id;
    grid_spare::vacancies[7]={id,record,car};
    direct_grid::active.cars[7]=int(live_entry::ReadWord(live_entry::Vehicle));
    direct_grid::active.count=8;
    return direct_race_progress::BoundRoster(l) && direct_race_progress::ReportIndex(l,7)==7;
}
U32 formerAccount[8][2]{};
const char* Attach(U32 session,U32 data,U32 root,const View& expected) {
    auto& l=initial_load_v2::ledger;
    const auto at=grid_spare::index,id=grid_spare::Target(),n=grid_spare::Members();
    const auto rows=grid_spare::SelectedVacant() ? direct_grid::Count() :
        live_entry::pool ? direct_grid::Count()+1 : direct_grid::PhysicalCount();
    if(n<live_entry::Least() || n>=8 || (n+1!=rows && !(rows==8 && n==6 && grid_spare::SelectedVacant())))return "membership";
    View v{};
    const auto why=Inspect(session,data,false,v,true);
    if(strcmp(why,"ready-map"))return why;
    if(v.local!=expected.local || v.candidate!=id || v.roster!=expected.roster ||
       memcmp(v.liveries,expected.liveries,sizeof(v.liveries)) || strcmp(v.places,expected.places) ||
       v.liveries[id-1]<=0 || v.places[at]!='0' || !grid_spare::Valid(l.config) || l.data!=data ||
       l.session!=session || l.entries[at]!=grid_spare::entry || l.players[at].root)return "grid changed";
    const U32 tree=Read(data+0x1024),map=Read(data+0x126C),roster=Component(tree,0x1490868);
    const U32 detail=Component(tree,0x149065C),ids=Read(roster+0x5C),provider=Component(root,0x14906C8);
    const U32 attr=Component(root,0x149064C),identity=Component(root,0x149077C),record=Read(map+0xA0+4*(7-n));
    if(grid_spare::SelectedVacant()){
        const auto& old=grid_spare::vacancies[at];
        if(old.nativeId!=id || old.record!=record)return "vacant record changed";
    }
    if(grid_spare::SelectedVacant() && (!(Read(attr+0x18)|Read(attr+0x1C)) ||
       (Read(attr+0x18)==formerAccount[at][0] && Read(attr+0x1C)==formerAccount[at][1])))return "old account";
    const U32 system=Read(heldOwner+0x222C),first=Read(system+0x54),car=Read(first+4*at),model=Read(car+0x30);
    if(grid_spare::SelectedVacant() && grid_spare::vacancies[at].car!=car)return "vacant car changed";
    const U32 placement=Read(heldOwner+0x2238),grid=Read(placement+0x1F8);
    const U32 pos=Read(Read(Read(model+0x1180)+12)+0x2E4);
    ConfigPlayer player{root,identity,Component(root,0x1490784),id,record,v.liveries[id-1]};
    if(!InspectChoice(localChoice.rule,player.livery,player.choice) ||
       player.choice.rows[0].row!=grid_spare::livery ||
       (!grid_spare::SelectedVacant() && player.choice.vehicle!=int(live_entry::ReadWord(live_entry::Vehicle))) ||
       (Read(identity+4)&255)!=id || Read(Read(provider)+8)!=At(0x812C10) || Read(model+0x57C)!=car ||
       Read(car+0x558C)!=grid_spare::livery || Read(car+0x5564)!=at || !Read(car+0x83B0))return "vehicle";
    // At 100 km a single float step is 7.8 mm. The physics transform can
    // round by one step even with the model off. Keep the parked check local.
    float parked[3]{};
    if((Read(car+0x83AC)&65535)!=1 || (Read(model+0x498)&255) || Read(car+0x83A0)!=1 ||
       !initial_load_v2::Bytes(pos,parked,sizeof(parked)))return "not dormant";
    const float x=parked[0]-100000.f,y=parked[1]+100000.f,z=parked[2];
    if(!(x*x+y*y+z*z<0.05f*0.05f))return "parking position";
    using grid_spare::Code;
    if(!entry_code::record(LoadedAdapterRead,base) ||
       !Code(0x812C10,0x33c0570f,0x1c4189c0) || !Code(0x8415E0,0x56d98b53,0x850c738b) ||
       !Code(0xD00690,0x1024548b,0x3210ec83) || !Code(0xD005E0,0xdb335653,0x20245c38) ||
       !Code(0xDDA930,0xe8e98b55,0xfffe9138) || !Code(0xDC3AC0,0x02a81be8,0xad86c600))return "signature";
    U32 pool[7]{},before[7]{},cars[8]{};
    if(!initial_load_v2::Bytes(map+0x70,pool,n*4) || !initial_load_v2::Bytes(ids,before,n*4) ||
       !initial_load_v2::Bytes(first,cars,4*rows))return "prefix";
    const auto current=[&]{
        if(Read(session+0x1EC)!=data || Read(data+0x1068)!=n+1 || Read(data+0x1024)!=tree ||
           Applicant(data,id)!=root || direct_race_progress::State(root,session,true)!=1 ||
           direct_race_progress::State(tree,session,false)!=1 || Read(system+0x54)!=first ||
           Read(first+4*at)!=car || Read(car+0x30)!=model || Read(placement+0x1F8)!=grid)return false;
        for(unsigned j=0;j<rows;j++){
            if(j==at)continue;
            if(const auto& spare=grid_spare::vacancies[j];spare.nativeId){
                if(n!=6 || Read(map+0xA0)!=spare.record || Read(first+4*j)!=spare.car ||
                   (Read(spare.car+0x83AC)&65535)!=1)return false;
                continue;
            }
            const auto& p=l.players[j];
            if(Read(first+4*j)!=cars[j] || Read(cars[j]+0x5584)!=l.entries[j] ||
               Read(p.record+8)!=cars[j] || Read(p.record+12)!=p.root ||
               direct_race_progress::State(p.root,session,true)!=1)return false;
        }
        return true;
    };
    if(const auto error=Publish(session,root,v,map,roster,ids,detail,attr,identity,pool,before,current))return error;
    if(Read(provider+16) || Read(provider+8) || Read(record+8))return "provider changed";
    // The per-driver part of native event 9. Never call it on an original car.
    using Method=void(__thiscall*)(void*);
    *reinterpret_cast<volatile U32*>(provider+16)=car;
    *reinterpret_cast<volatile U32*>(provider+8)=root;
    reinterpret_cast<Method>(At(0x812C10))(reinterpret_cast<void*>(provider));
    if(Read(provider+16)!=car || Read(provider+8)!=root || Read(model+0xD470)!=0x3f000000 ||
       Read(record+8) || Read(record+12)!=root)return "provider";
    reinterpret_cast<Method>(At(0x8415E0))(reinterpret_cast<void*>(record));
    if(!current() || Read(record+8)!=car || Read(record+16)!=identity)return "copy";
    l.players[at]=player;l.identities[at]=identity;
    // Restore the vacant car at its own grid key.
    using Place=bool(__thiscall*)(void*,U32,U32,U32,U32,U32,U32);
    if(!reinterpret_cast<Place>(At(0xD00690))(reinterpret_cast<void*>(placement),car,at,0,grid,1,1))return "placement";
    if(!current() || Read(record+8)!=car || Read(provider+16)!=car)return "placed owner";
    // The grid restores the physics model. Undo the separate native hide
    // operation as well, only after the new owner has been validated.
    if(initial_load_v2::Flag(car+0x83AD,0))
        reinterpret_cast<Method>(At(0xDC3A70))(reinterpret_cast<void*>(car));
    if(!initial_load_v2::Flag(car+0x83AD,1))return "visibility";
    if(!grid_spare::SelectedVacant())direct_grid::active.cars[n]=player.choice.vehicle;
    grid_spare::vacancies[at]={};
    direct_grid::active.count=rows;
    grid_lines::Arm(Read(heldOwner+0x223C)+0xF8);
    return nullptr;
}
// Native registration can only begin after every local preflight.
bool bindingStarted{};
U32 applicant{};
View expected{};
bool StageRemote(U32 data,const View& stable) {
    const auto id=grid_spare::Target(),root=Applicant(data,id);
    decltype(localChoice.actual) choice{};
    if(bindingStarted || !root || !id || id>direct_grid::Limit || stable.candidate!=id ||
       (Read(Component(root,0x149077C)+4)&255)!=id ||
       !InspectChoice(localChoice.rule,stable.liveries[id-1],choice) ||
       choice.rows[0].row!=grid_spare::livery)return false;
    applicant=root;
    expected=stable;
    return true;
}
void Remote(U32 session,U32 data) {
    const auto n=grid_spare::Members();
    if(bindingStarted || !direct_grid::reserved || n<live_entry::Least() || n>=8 || Read(data+0x1068)!=n+1)return;
    const auto root=Applicant(data,grid_spare::Target());
    if(!applicant || applicant!=root || direct_race_progress::State(root,session,true)!=1)return;
    bindingStarted=true;
    const char* why{};
    __try {why=Attach(session,data,root,expected);}
    __except(EXCEPTION_EXECUTE_HANDLER){why="native call";}
    live_entry::Signal(live_entry::Bound,why?-1:int(expected.candidate));
    char line[132]{};
    sprintf_s(line,"DIRECT_SPARE binding=%s local=%u players=%u records=%u\r\n",why?why:"ready",expected.local,
              Read(data+0x1068),Read(Read(data+0x126C)+0x68));
    Log(line);
}
}
