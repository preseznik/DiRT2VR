// Reserve one dormant physical car without adding a network participant.
// If an original racer leaves, prefer the existing row to this extra car.
namespace grid_spare {
bool Enabled(){return live_entry::mode==1 || live_entry::vacantId!=0;}
U32 entry{},livery{};
unsigned index{},releasedRows{},selectedId{};
unsigned Target(){return selectedId;}
unsigned Incoming(){return live_entry::incomingId;}
unsigned LocalRow(){return live_entry::vacantId?6u:direct_grid::Count()-1;}
unsigned TimingId(unsigned id){
    auto target=live_entry::Incoming()?Incoming():Target();
    auto last=direct_grid::Count();
    return id==target?last:id==last?target:id;
}
struct Vacancy { U32 nativeId{},record{},car{}; };
Vacancy vacancies[direct_grid::Limit]{};
unsigned Members() {
    unsigned n=direct_grid::Count();
    for(const auto& v:vacancies)if(v.nativeId && n)--n;
    return n;
}
bool SelectedVacant(){return vacancies[index].nativeId!=0;}
bool Retiring(unsigned active){
    const auto n=Members();
    return active>=2 && (active+1==n || (active==6 && n==8));
}
bool SpareParked(){
    return direct_grid::Count()<direct_grid::PhysicalCount();
}
unsigned VacancyMask(){
    unsigned mask{};
    for(unsigned i=0;i<8;i++)if(vacancies[i].nativeId)mask|=1u<<i;
    return mask;
}
bool Valid(U32 config) {
    if(!direct_grid::reserved)return !Enabled();
    return entry && Read(config+0x24)==Read(config+0x20)+direct_grid::PhysicalBytes() && Read(Read(config+0x20)+4*index)==entry &&
           Read(entry)==At(0x132A398) && Read(entry+4)>0 && Read(entry+8)==Read(config+8) &&
           Read(entry+0xC)==Read(config+0x3C) && (Read(entry+0xC0)&255)==Target() && Read(entry+0x1C)==2 &&
           Read(entry+0x40)==entry+0x50 && Read(entry+0x48)==1 && Read(entry+0x54)==livery;
}
bool Code(U32 p,U32 a,U32 b){return Read(At(p))==a && Read(At(p+4))==b;}
const char* Create(U32 config,U32 service,U32 database,U32 data,U32 roster) {
    const U32 first=Read(config+0x20),allocator=Read(service+8),map=Read(data+0x126C);
    const unsigned n=direct_grid::Count();
    if(entry || n<2 || n>=direct_grid::Limit || RxLaps()!=2 ||
       !first || Read(config+0x24)!=first+4*n || Read(config+8)!=allocator || !allocator ||
       Read(Read(allocator)+8)!=At(0x11A1740) || Read(data+0x1068)!=n || Read(roster+0x64)!=n ||
       Read(map+0x68)!=n || Read(map+0x98)!=8-n || Read(At(0x132A450)+0x50)!=At(0xB3EAB0) ||
       Read(At(0x132A450)+0x58)!=At(0xB18DB0))return "configuration";
    const unsigned missing=live_entry::vacantId,spare=missing?missing:n+1;
    U32 prefix[7]{},mask{},grade{},source{};
    for(unsigned i=0;i<n;i++){
        const U32 p=prefix[i]=Read(first+4*i),id=Read(p+0xC0)&255;
        if(!id || id>n+1 || id==spare || Read(p)!=At(0x132A398) || Read(p+8)!=allocator || Read(p+0x48)!=1 ||
           Read(Read(roster+0x5C)+4*i)!=id)return "original";
        mask|=1u<<id;
        int paint{};
        decltype(localChoice.actual) choice{};
        if(!ConfigRowId(database,"vehicle_livery",Read(p+0x54),paint) ||
           !InspectChoice(localChoice.rule,paint,choice))return "car";
        if(!missing && choice.vehicle==int(live_entry::ReadWord(live_entry::Vehicle))){
            if(source && livery!=Read(p+0x54))return "ambiguous car";
            source=p;livery=Read(p+0x54);grade=Read(p+0x58);
        }
    }
    decltype(localChoice.actual) parked{};
    if(missing){
        if(n!=7 || !InspectChoice(localChoice.rule,int(live_entry::ReadWord(live_entry::Paint)),parked) ||
           parked.vehicle!=int(live_entry::ReadWord(live_entry::Vehicle)))return "vacant car";
        livery=parked.rows[0].row;
        grade=parked.rows[3].row;
    }
    int selected{},gradeId{};
    if((mask|(1u<<spare))!=(4u<<n)-2 || !livery || !grade || !ConfigRowId(database,"vehicle_livery",livery,selected) ||
       selected<=0 || !ConfigRowId(database,"vehicle_grade",grade,gradeId) || gradeId<=0)return "choice";
    if(!Code(0x11A1740,0x57f18b56,0x8b607e8d) || !Code(0x78B1F0,0x0824448b,0x8b006a56) ||
       !Code(0x735A50,0x83ec8b55,0xec83f0e4) || !Code(0x7359C0,0x83ec8b55,0xec83f0e4) ||
       !Code(0xB3EAB0,0x748b5653,0x51570c24) || !Code(0x79D750,0xf18b5651,0x8504568b))return "code";
    using Alloc=U32(__thiscall*)(void*,U32,U32);
    using Set=int(__thiscall*)(void*,int,U32);
    const auto storage=reinterpret_cast<Alloc>(At(0x11A1740))(reinterpret_cast<void*>(allocator),0xD0,1);
    auto object=reinterpret_cast<void*>(storage);
    if(!storage || reinterpret_cast<Alloc>(At(0x78B1F0))(object,allocator,2)!=storage ||
       Read(storage)!=At(0x132A398) || Read(storage+4) || Read(storage+8)!=allocator ||
       Read(storage+0x1C)!=2 || Read(storage+0x40)!=storage+0x50 || Read(storage+0x48))return "create";
    const auto key=Read(At(0x134FB70));
    InterlockedIncrement(reinterpret_cast<volatile LONG*>(storage+4));
    *reinterpret_cast<U32*>(storage+12)=database;
    *reinterpret_cast<unsigned char*>(storage+0xC0)=static_cast<unsigned char>(spare);
    if(Read(storage+0x10)!=key || reinterpret_cast<Set>(At(0x735A50))(object,gradeId,key) ||
       reinterpret_cast<Set>(At(0x7359C0))(object,selected,key) || Read(storage+0x54)!=livery ||
       Read(storage+0x58)!=grade || Read(storage+4)!=1)return "selection";
    // The configuration consumes one owning reference, as at 75238D.
    if(!reinterpret_cast<bool(__thiscall*)(void*,U32)>(At(0xB3EAB0))(reinterpret_cast<void*>(config),storage) ||
       Read(storage+4)!=1 || Read(data+0x1068)!=n || Read(roster+0x64)!=n || Read(map+0x68)!=n)return "append";
    for(unsigned i=0;i<n;i++)if(Read(Read(config+0x20)+4*i)!=prefix[i])return "prefix";
    entry=storage;index=n;selectedId=spare;direct_grid::physicalSize=n+1;direct_grid::reserved=true;
    if(!Valid(config))return "config";
    if(missing){
        char line[160]{};
        sprintf_s(line,"CONFIG entry native_id=%u role=2 livery=%d vehicle=%d class=%d grade=%d parked=1\r\n",
                  spare,selected,parked.vehicle,parked.carClass,gradeId);
        Log(line);
    }
    return nullptr;
}
bool Prepare(U32 config,U32 service,U32 database,U32 data,U32 roster) {
    if(!Enabled())return true;
    const char* why{};
    __try {why=Create(config,service,database,data,roster);}
    __except(EXCEPTION_EXECUTE_HANDLER){why="native call";}
    char line[192]{};
    sprintf_s(line,"DIRECT_SPARE setup=%s entry=%08x livery=%08x records=%u players=%u allocator=%08x\r\n",
              why?why:"ready",entry,livery,Read(Read(data+0x126C)+0x68),Read(data+0x1068),Read(Read(Read(service+8))+8)-base+0x400000);
    Log(line);
    return !why;
}
}
