// Reserve dormant physical cars without adding a network participant: one in a race,
// all free places in the warm-up arena. "entry" and "index" are the car the next driver gets.
// If an original racer leaves, prefer the existing row to this extra car.
namespace grid_spare {
bool Enabled(){return live_entry::mode==1 || live_entry::vacantId!=0 || live_entry::pool>direct_grid::Count();}
struct Car { U32 entry{},livery{},id{}; };
Car cars[direct_grid::Limit]{};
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
    if(Read(config+0x24)!=Read(config+0x20)+direct_grid::PhysicalBytes())return false;
    const auto owned=[&](unsigned row,const Car& car) {
        const U32 p=car.entry;
        return p && Read(Read(config+0x20)+4*row)==p &&
           Read(p)==At(0x132A398) && Read(p+4)>0 && Read(p+8)==Read(config+8) &&
           Read(p+0xC)==Read(config+0x3C) && (Read(p+0xC0)&255)==car.id && Read(p+0x1C)==2 &&
           Read(p+0x40)==p+0x50 && Read(p+0x48)==1 && Read(p+0x54)==car.livery;
    };
    if(!owned(index,{entry,livery,Target()}))return false;
    if(live_entry::pool)for(unsigned i=0;i<direct_grid::PhysicalCount();i++)
        if(cars[i].entry && !owned(i,cars[i]))return false;
    return true;
}
bool Code(U32 p,U32 a,U32 b){return Read(At(p))==a && Read(At(p+4))==b;}
// One more car at the end of the configuration, with nobody to drive it.
const char* Append(U32 config,U32 allocator,U32 database,unsigned id,int paint,int gradeId,U32 row,U32 grade,U32& created) {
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
    *reinterpret_cast<unsigned char*>(storage+0xC0)=static_cast<unsigned char>(id);
    if(Read(storage+0x10)!=key || reinterpret_cast<Set>(At(0x735A50))(object,gradeId,key) ||
       reinterpret_cast<Set>(At(0x7359C0))(object,paint,key) || Read(storage+0x54)!=row ||
       Read(storage+0x58)!=grade || Read(storage+4)!=1)return "selection";
    // The configuration consumes one owning reference, as at 75238D.
    if(!reinterpret_cast<bool(__thiscall*)(void*,U32)>(At(0xB3EAB0))(reinterpret_cast<void*>(config),storage) ||
       Read(storage+4)!=1)return "append";
    created=storage;
    return nullptr;
}
// Loading parks each car without a driver, all at one spot. The reset before the start then
// wakes them together, up to seven inside each other, and they burst apart. Some ended with
// an invalid position, which parking them later didn't repair. So park them again as soon as
// the drivers' cars are placed, before a physics step can run.
bool __fastcall PlaceDrivers(void* placement,void*,U32 first,U32 reset) {
    const bool placed=reinterpret_cast<bool(__thiscall*)(void*,U32,U32)>(At(0xD01460))(placement,first,reset);
    const auto list=Read(Read(reinterpret_cast<U32>(placement)+0x10)+0x54);
    for(unsigned row=index;row<direct_grid::PhysicalCount();row++) {
        const auto car=Read(list+4*row);
        if(cars[row].entry && Read(car+0x5584)==cars[row].entry)
            reinterpret_cast<bool(__thiscall*)(void*,int)>(At(0xDC38A0))(reinterpret_cast<void*>(car),0);
    }
    return placed;
}
bool KeepParked() {
    // The start's own call of D01460. Loading gets there after the configuration.
    auto* site=reinterpret_cast<unsigned char*>(At(0x752952));
    if(!Code(0xD01460,0x8b575351,0xe801b3f9) || !Code(0xDC38A0,0x83ec8b55,0xec83f0e4) ||
       !Code(0x75294F,0xe8016a52,0x005aeb09))return false;
    const U32 target=reinterpret_cast<U32>(&PlaceDrivers)-At(0x752957);
    DWORD previous{},ignored{};
    if(!VirtualProtect(site+1,4,PAGE_EXECUTE_READWRITE,&previous))return false;
    memcpy(site+1,&target,4);
    return VirtualProtect(site+1,4,previous,&ignored) && FlushInstructionCache(GetCurrentProcess(),site,5) &&
           !memcmp(site+1,&target,4);
}
const char* Create(U32 config,U32 service,U32 database,U32 data,U32 roster) {
    const U32 first=Read(config+0x20),allocator=Read(service+8),map=Read(data+0x126C);
    const unsigned n=direct_grid::Count();
    if(entry || n<live_entry::Least() || n>=direct_grid::Limit || !live_entry::Laps() ||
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
    const unsigned total=live_entry::pool ? live_entry::pool : n+1;
    for(unsigned row=n;row<total;row++){
        auto& car=cars[row];
        car={0,livery,row==n ? spare : row+1};
        if(const auto why=Append(config,allocator,database,car.id,selected,gradeId,livery,grade,car.entry))return why;
    }
    if(Read(data+0x1068)!=n || Read(roster+0x64)!=n || Read(map+0x68)!=n)return "append";
    for(unsigned i=0;i<n;i++)if(Read(Read(config+0x20)+4*i)!=prefix[i])return "prefix";
    entry=cars[n].entry;index=n;selectedId=spare;direct_grid::physicalSize=total;direct_grid::reserved=true;
    if(!Valid(config))return "config";
    if(live_entry::Arena() && !KeepParked())return "placement";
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
    sprintf_s(line,"DIRECT_SPARE setup=%s entry=%08x livery=%08x cars=%u records=%u players=%u allocator=%08x\r\n",
              why?why:"ready",entry,livery,direct_grid::PhysicalCount(),Read(Read(data+0x126C)+0x68),Read(data+0x1068),Read(Read(Read(service+8))+8)-base+0x400000);
    Log(line);
    return !why;
}
}
