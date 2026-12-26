#include "running_feet.h"
#include "running_gait.h"
#include "common.h"
#include "gfwl_compat.h"
#include <MinHook.h>
#include <array>
#include <cmath>
#include <cstring>
#include <mutex>

// The game's drivers near the eye are bodies with joints whose feet are pulled to two anchors of the cockpit, D_Lfoot_Dummy and
// D_Rfoot_Dummy: at rest where the pack puts them, the right one moved along by the pedal clips. That is all the legs can do, so a
// foot-powered car (Shanks Pony) could only have its driver stand on something. A pack asks for more by standing the driver on the road:
// a left anchor with the sole flat and the ankle just as high as it is above a sole. No stock car has that. The anchors then follow
// RunningGait, but only for the length of the game's own call; after it they are back in their places. The clips and the car stay as
// they are.
namespace vr {
namespace {
using BodyFn=void (__thiscall*)(void*,float,void*,void*);
using DriversFn=void (__thiscall*)(void*,void*,void*,unsigned,const float*,float);
BodyFn body{};
DriversFn drivers{};
unsigned char* gameBase{};
bool enabled{};

template<class T> bool Read(const void* object,size_t offset,T& value) {
    SIZE_T bytes{};
    return object && ReadProcessMemory(GetCurrentProcess(),static_cast<const char*>(object)+offset,&value,sizeof(value),&bytes) && bytes==sizeof(value);
}
using Matrix=std::array<float,16>; // rows: three axes and the place

// Where the road is under a car, in the cockpit's own coordinates (x to its left, z ahead): its body leans and bounces on its springs.
struct Road {
    float height{},across{},along{}; // metres, and metres per metre
    float At(float x,float z) const { return height+across*x+along*z; }
};
struct Runner { void* driver{};RunningGait gait;Road road;bool placed{};double clock{}; };
struct Member { void* driver{};void* body{}; };
// The game updates its drivers and moves their limbs on different threads.
struct {
    std::mutex mutex;
    void* cars{};
    std::array<Member,24> members;
    double clock{};                // the race's own time: still while it is paused
    ULONGLONG tick{};
    std::array<Runner,24> runners;
} state;

constexpr size_t LocalMatrix=0x50; // where one of the cockpit's nodes keeps its place in the cockpit
// The game's two functions, and how they start: with other code there, nothing is hooked.
constexpr unsigned BodyCode=0x7a8130,DriversCode=0x7b2220;
constexpr unsigned char BodyGuard[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x81,0xec,0x94,0x06,0,0,0x53,0x56,0x57,0x8b,0xf9,0x80,0xbf,0xc1,0x11,0,0,0};
constexpr unsigned char DriversGuard[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x81,0xec,0xf4,0x02,0,0,0x8b,0x81,0xd8,0,0,0};

// The two anchors, left and right, as the game looks them up (0x7b70f0): in the first level of detail that has them.
bool Anchors(void* interior,unsigned char* (&node)[2]) {
    void* scene{};
    if(!Read(interior,0xc,scene) || !scene)return false;
    for(int side=0;side<2;++side) {
        std::array<unsigned char*,4> levels{};
        if(!Read(interior,side ? 0x108 : 0xf8,levels))return false;
        for(auto* level:levels)if(level){node[side]=level;break;}
    }
    return node[0] && node[1];
}
bool StandsOnTheRoad(const Matrix& local) {
    for(float value:local)if(!std::isfinite(value))return false;
    return local[1]<-.98f && std::abs(local[0])<.1f && std::abs(local[13]-RunningGait::AnkleHeight)<.03f &&
        std::abs(local[12])<1.f && std::abs(local[14])<1.5f;
}
// An anchor's x axis points out of the sole, y to the car's right and z out of the heel; flat is the pitch it has with the sole flat.
Matrix Anchor(float x,const FootPlace& foot,float flat,const Road& road) {
    const float pitch=foot.pitch+flat+road.along,c=std::cos(pitch),s=std::sin(pitch);
    return {0,-c,s,0, -1,0,0,0, 0,-s,-c,0, x,foot.y+road.At(x,foot.z),foot.z,1};
}
float Pedal(void* interior,unsigned offset) {
    void* clip{};float time{},duration{};
    if(!Read(interior,offset,clip) || !Read(clip,0x2c,time) || !Read(clip,0x30,duration) || !(duration>.01f) || !std::isfinite(time))return 0;
    return std::clamp(time/duration,0.f,1.f);
}
struct Car { void* physics{};void* actor{};float speed{},revs{},limit{}; };
Car Physics(void* cars,void* driver) {
    Car car;
    int index{};unsigned begin{},end{};
    if(!Read(driver,0x24,index) || index<0 || !Read(cars,0x54,begin) || !Read(cars,0x58,end) || end<begin || (end-begin)/4>64 ||
       unsigned(index)>=(end-begin)/4 || !Read(reinterpret_cast<void*>(begin),size_t(index)*4,car.actor) || !Read(car.actor,0x30,car.physics) ||
       !Read(car.physics,0x2218,car.speed) || !(std::abs(car.speed)<200))return {};
    if(!Read(car.physics,0x1af4,car.revs) || !Read(car.physics,0x13f0,car.limit) || !std::isfinite(car.revs) || !(car.limit>1))car.revs=car.limit=0;
    return car;
}
// The game keeps for each wheel where it is hung up in the car's body, how far up its spring it stands (also in a replay) and its
// radius, and for the body where the car's own origin is, the cockpit's middle on the ground.
bool Ground(const Car& car,float dt,Runner& runner) {
    std::array<float,3> origin{};
    if(!Read(car.physics,0x19e0,origin))return false;
    std::array<std::array<float,3>,4> spots{};
    for(size_t i=0;i<4;++i) {
        std::array<float,3> mount{};float travel{},radius{};const size_t wheel=i*0x170;
        if(!Read(car.physics,0x1bd0+wheel,mount) || !Read(car.physics,0x1c30+wheel,travel) || !Read(car.physics,0x1cb0+wheel,radius))return false;
        spots[i]={mount[0]-origin[0],mount[1]+travel-radius-origin[1],mount[2]-origin[2]};
        for(float value:spots[i])if(!std::isfinite(value) || std::abs(value)>3)return false;
    }
    const auto& [rl,rr,fl,fr]=spots;
    const float track=(fl[0]+rl[0]-fr[0]-rr[0])*.5f,base=(fl[2]+fr[2]-rl[2]-rr[2])*.5f;
    if(std::abs(track)<.5f || std::abs(base)<1)return false;
    Road now;
    now.across=std::clamp((fl[1]+rl[1]-fr[1]-rr[1])*.5f/track,-.3f,.3f);
    now.along=std::clamp((fl[1]+fr[1]-rl[1]-rr[1])*.5f/base,-.3f,.3f);
    const auto average=[&](size_t axis) { return (fl[axis]+fr[axis]+rl[axis]+rr[axis])*.25f; };
    now.height=std::clamp(average(1)-now.across*average(0)-now.along*average(2),-.25f,.25f);
    const float share=runner.placed ? 1-std::exp(-std::abs(dt)/.04f) : 1;
    runner.road.height+=(now.height-runner.road.height)*share;
    runner.road.across+=(now.across-runner.road.across)*share;
    runner.road.along+=(now.along-runner.road.along)*share;
    runner.placed=true;
    return true;
}
void Diagnose(void* driver,const Car& car,float brake,const Runner& runner) {
    if(!LoggingEnabled())return;
    static unsigned samples{};static ULONGLONG previous{}; // under the state's lock
    int index{};
    const auto now=GetTickCount64();
    if(!Read(driver,0x24,index) || index!=0 || samples>=300 || now-previous<(samples<60 ? 1000u : 5000u))return;
    previous=now;++samples;
    const auto& gait=runner.gait;const auto& road=runner.road;
    Log("running feet: speed=%.2f revs=%.0f/%.0f brake=%.2f run=%.2f brakes=%.2f steps=%.2f/s stroke=%.2f road=%.3f,%.3f,%.3f",
        car.speed,car.revs,car.limit,brake,gait.Running(),gait.Braking(),gait.Cadence()*2,gait.Stroke(),road.height,road.across,road.along);
}
void __fastcall Drivers(void* self,void*,void* cars,void* a,unsigned b,const float* eye,float dt) {
    if(std::isfinite(dt) && std::abs(dt)<1.f) {
        std::array<Member,24> members;unsigned begin{},end{};
        if(Read(self,0xd8,begin) && Read(self,0xdc,end) && begin && end>=begin)
            for(size_t i=0;i<std::min<size_t>((end-begin)/4,members.size());++i)
                if(!Read(reinterpret_cast<void*>(begin),i*4,members[i].driver) || !Read(members[i].driver,0x78,members[i].body))members[i]={};
        std::lock_guard lock(state.mutex);
        state.cars=cars;state.members=members;state.clock+=dt;state.tick=GetTickCount64();
    }
    drivers(self,cars,a,b,eye,dt);
}
struct Feet { FootPlace place[2];Road road; };
// Takes the driver's run a step further.
Feet Run(void* driver,void* interior,const Matrix (&local)[2]) {
    const float brake=Pedal(interior,0x248);
    std::lock_guard lock(state.mutex);
    Runner* runner{};
    for(auto& other:state.runners) {
        if(other.driver==driver){runner=&other;break;}
        if(!runner || other.clock<runner->clock)runner=&other; // the one unused for longest makes room
    }
    if(runner->driver!=driver || std::abs(state.clock-runner->clock)>2){*runner={};runner->driver=driver;runner->clock=state.clock;}
    const float dt=float(state.clock-runner->clock);
    runner->clock=state.clock;
    const auto car=GetTickCount64()-state.tick<1000 ? Physics(state.cars,driver) : Car{};
    if(dt!=0)runner->gait.Advance({dt,car.speed,car.limit>1 ? car.revs/car.limit : 0,brake}); // paused, the pose stays
    if(car.physics)Ground(car,dt,*runner);
    Feet feet{{},runner->road};
    const float seat=local[0][14]-RunningGait::StandingAnkle; // where the pack stands the driver
    for(int side=0;side<2;++side) {
        auto& foot=feet.place[side];
        foot=runner->gait.Foot(side);
        foot=runner->gait.Foot(side,runner->road.At(local[side][12],foot.z+seat));
        foot.z+=seat;
    }
    if(car.physics)Diagnose(driver,car,brake,*runner);
    return feet;
}
// How far an anchor is turned when its sole is flat, by the pack's left one.
float Flat(const Matrix& local) { return std::atan2(local[2],-local[1]); }
// The game takes the anchors' places in the cockpit, pulls the driver's feet there and works out the rest of the body.
void __fastcall SolveBody(void* self,void*,float dt,void* a,void* b) {
    unsigned char active{};void* interior{};void* driver{};unsigned char* node[2]{};Matrix local[2];
    if(Read(self,0x11c1,active) && active && Read(self,0x11c8,interior) && Anchors(interior,node) &&
       Read(node[0],LocalMatrix,local[0]) && StandsOnTheRoad(local[0]) && Read(node[1],LocalMatrix,local[1])) {
        std::lock_guard lock(state.mutex);
        for(const auto& member:state.members)if(member.body==self)driver=member.driver;
    }
    if(!driver) {
        body(self,dt,a,b);
        return;
    }
    const auto feet=Run(driver,interior,local);
    for(int side=0;side<2;++side) {
        const auto place=Anchor(local[side][12],feet.place[side],Flat(local[0]),feet.road);
        std::memcpy(node[side]+LocalMatrix,place.data(),sizeof(place));
    }
    body(self,dt,a,b);
    for(int side=0;side<2;++side)std::memcpy(node[side]+LocalMatrix,local[side].data(),sizeof(Matrix));
}
struct Hook { unsigned rva;const unsigned char* guard;size_t size;void* replacement;void** original; };
}
bool EnableRunningFeet() {
    wchar_t code[16]{};
    // Only a car pack can stand its driver on the road, one with its own engine sound: the patter of feet. Without such a pack
    // the game's code stays as it is.
    if(enabled || !GetEnvironmentVariableW(L"DIRT2VR_PACK_ENGINE",code,16))return true;
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    gameBase=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    const Hook hooks[]={
        {BodyCode,BodyGuard,sizeof(BodyGuard),reinterpret_cast<void*>(SolveBody),reinterpret_cast<void**>(&body)},
        {DriversCode,DriversGuard,sizeof(DriversGuard),reinterpret_cast<void*>(Drivers),reinterpret_cast<void**>(&drivers)}};
    for(const auto& h:hooks)if(memcmp(gameBase+h.rva,h.guard,h.size)) {
        Log("running feet: unsupported code at %x",h.rva);return false;
    }
    auto status=MH_Initialize();
    if(status!=MH_OK && status!=MH_ERROR_ALREADY_INITIALIZED)return false;
    size_t created=0;
    for(const auto& h:hooks) {
        status=MH_CreateHook(gameBase+h.rva,h.replacement,h.original);
        if(status!=MH_OK)break;
        ++created;
    }
    if(status==MH_OK)for(const auto& h:hooks) {
        status=EnableRecordedHook(gameBase+h.rva);
        if(status!=MH_OK)break;
    }
    if(status!=MH_OK) {
        for(size_t i=0;i<created;++i) { MH_DisableHook(gameBase+hooks[i].rva);MH_RemoveHook(gameBase+hooks[i].rva);*hooks[i].original=nullptr; }
        Log("running feet: installation failed (%s)",MH_StatusToString(status));
        return false;
    }
    enabled=true;
    Log("running feet: ready for a driver who stands on the road");
    return true;
}
}
