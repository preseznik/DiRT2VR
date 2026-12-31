#include "ball_hits.h"
#include "arena_board.h"
#include "ramming.h"
#include "scenery_motion.h"
#include "common.h"
#include "gfwl_compat.h"
#include <MinHook.h>
#include <atomic>
#include <cstring>
#include <mutex>
#include <vector>

// The game moves each car in steps. A step begins by taking the car's place and speeds from its body in the physics world
// (RVA 0xca6970) and works out springs, tyres and engine from them. A push given to the body just before that is there for the
// whole step, as if the car had been hit since the last one. How this was found: docs/warm-up.md.
namespace vr {
namespace {
using StepFn=void (__thiscall*)(unsigned char* physics);
StepFn original{};
constexpr unsigned StepCode=0xca6970;
constexpr unsigned char StepGuard[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x81,0xec,0x84,0,0,0,0x53,0x56,0x8b,0xf1,0x8b,0x8e,0x80,0x11,0,0,0x57,0x8d,0xbe,0x60,0x18,0,0,0x57};

struct Hanging { const void* owner{};SwingingBall ball; };
std::mutex mutex;
std::vector<Hanging> balls;
std::atomic<int> pushing{};
std::atomic<bool> failed{},counting{}; // counting: this is the warm-up arena, where crashes make points
struct { BallHit hit;unsigned count{};const void* car{};double at{-10}; } latest;

template<class T> T Field(const void* object,unsigned offset) {
    T value{};std::memcpy(&value,static_cast<const unsigned char*>(object)+offset,sizeof value);return value;
}
Vec3 Vector(const void* object,unsigned offset) {
    const auto f=Field<std::array<float,3>>(object,offset);
    return {f[0],f[1],f[2]};
}
void Add(void* object,unsigned offset,const Vec3& change) {
    const Vec3 now=Vector(object,offset)+change;
    const float f[3]={float(now[0]),float(now[1]),float(now[2])};
    std::memcpy(static_cast<unsigned char*>(object)+offset,f,sizeof f);
}
constexpr unsigned Body=0x1180,Rigid=0xc,Outside=0x49a;           // a car's physics; 0x49a: not in the physics world now
constexpr unsigned Axes=0x180,Place=0x1b0,Spin=0x1c0,Speed=0x1d0,Mass=0x2e4; // its body there
constexpr unsigned Wheels=0x1bd0,Travel=0x60,Radius=0xe0,NextWheel=0x170;
constexpr unsigned Owner=0x57c,Entry=0x5584,Role=0x5588,Number=0xc0; // its car in the game, that one's line on the grid; role 0: this player's
constexpr unsigned OnlyLooks=0xd482;                                 // damage shows, but nothing breaks and the car never retires

// The box reaches from a little above the road to the roof, and past the wheels as far as cars do.
bool Box(const unsigned char* physics,const unsigned char* body,CarBox& car) {
    Vec3 low{1e9,0,1e9},high{-1e9,0,-1e9};double road{};
    for(unsigned i=0;i<4;++i) {
        const auto wheel=physics+Wheels+i*NextWheel;
        const Vec3 mount=Vector(wheel,0);
        for(int k:{0,2}){low[k]=std::min(low[k],mount[k]);high[k]=std::max(high[k],mount[k]);}
        road+=(mount[1]+Field<float>(wheel,Travel)-Field<float>(wheel,Radius))/4;
    }
    const double wide=high[0]-low[0],length=high[2]-low[2];
    if(!(wide>.8 && wide<3 && length>1.2 && length<6 && std::abs(road)<3))return false;
    car.half={wide/2+.12,.63,length/2+.75};
    const Vec3 middle{(low[0]+high[0])/2,road+.2+car.half[1],(low[2]+high[2])/2};
    car.middle=Vector(body,Place);
    for(int i=0;i<3;++i) {
        car.axes[i]=Vector(body,Axes+16*i);
        if(!(std::abs(Dot(car.axes[i],car.axes[i])-1)<.05))return false;
        car.middle=car.middle+car.axes[i]*middle[i];
    }
    const auto mass=Field<const void*>(body,Mass);
    if(!mass)return false;
    car.mass=Vector(mass,0);car.velocity=Vector(body,Speed);car.spin=Vector(body,Spin);
    return Length(car.mass-car.middle)<4 && Length(car.velocity)<150 && Length(car.spin)<50;
}
void Note(const void* car,const CarBox& box,const BallPush& push,double seconds) {
    // One hit is a few steps long.
    if(push.speed>1 && (latest.car!=car || std::abs(seconds-latest.at)>.4)) {
        latest.hit={push.place,push.speed};++latest.count;
        if(latest.count<=60)Log("ball hits: car %p at %.1f m/s, met at %.1f, sent off by %.1f and %.1f rad/s, at %.1f %.1f %.1f, t=%.2f",car,Length(box.velocity),
            push.speed,Length(push.velocity),Length(push.spin),push.place[0],push.place[1],push.place[2],seconds);
    }
    latest.car=car;latest.at=seconds;
}
RamWatch watch;
std::vector<OtherCar> others;
double ballAt{-10};
void Tell(const Ram& ram,double seconds) {
    ReportRam(ram);
    static int noted{};
    if(noted++<200)Log("arena: hit by %d at %.1f m/s, %.1f of it theirs, their side %d on own side %d, t=%.2f",ram.by,ram.speed,ram.approach,int(ram.other),int(ram.own),seconds);
}
// True for this player's own car. The others are kept as they were in their latest step.
bool Follow(unsigned char* physics,const CarBox& box,double seconds) {
    const auto owner=Field<const unsigned char*>(physics,Owner);
    const auto entry=owner?Field<const unsigned char*>(owner,Entry):nullptr;
    if(!entry)return false;
    if(Field<int>(owner,Role)) {
        const int id=entry[Number];
        for(auto& other:others)if(other.id==id){other.box=box;other.seconds=seconds;return false;}
        others.push_back({id,box,seconds});
        return false;
    }
    if(!physics[OnlyLooks]){Log("arena: own car is number %d; its damage only shows from now on",entry[Number]);physics[OnlyLooks]=1;}
    std::vector<Ram> found;
    watch.Step(box,others,seconds,found);
    for(const auto& ram:found)Tell(ram,seconds);
    return true;
}
void Hit(unsigned char* physics) {
    const auto handle=Field<const unsigned char*>(physics,Body);
    if(!handle || physics[Outside])return;
    const auto body=Field<unsigned char*>(handle,Rigid);
    CarBox car;
    if(!body || !Box(physics,body,car)) {
        static std::atomic<int> noted{};
        if(body && noted++<4)Log("ball hits: car %p does not look like one",static_cast<void*>(physics));
        return;
    }
    const double seconds=SceneryMotionSeconds();
    std::lock_guard lock(mutex);
    static const void* seen[4]{};
    for(auto& other:seen) {
        if(other==physics)break;
        if(other)continue;
        other=physics;
        Log("ball hits: car %p, box %.2f x %.2f x %.2f m at %.2f %.2f %.2f, mass at %.2f %.2f %.2f",other,car.half[0]*2,car.half[1]*2,car.half[2]*2,
            car.middle[0],car.middle[1],car.middle[2],car.mass[0],car.mass[1],car.mass[2]);
        break;
    }
    const bool own=counting && Follow(physics,car,seconds);
    for(const auto& hanging:balls) {
        BallPush push;
        if(!hanging.ball.pushes || !Push(hanging.ball,seconds,car,push))continue;
        Add(body,Speed,push.velocity);Add(body,Spin,push.spin);
        Note(physics,car,push,seconds);
        // One swing is one hit, however long the ball leans on the car.
        if(own) {
            if(push.speed>1 && std::abs(seconds-ballAt)>.8)Tell({0,push.speed,push.speed},seconds);
            ballAt=seconds;
        }
    }
}
void HitSafely(unsigned char* physics) {
    __try { Hit(physics); }
    __except(EXCEPTION_EXECUTE_HANDLER) { failed=true;Log("ball hits: stopped, the game's cars are not as expected"); }
}
void __fastcall Step(unsigned char* physics) {
    if((pushing || counting) && !failed)HitSafely(physics);
    original(physics);
}
}

bool EnableBallHits() {
    if(original)return true;
    counting=ArenaBoardEnabled();
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    const auto entry=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr))+StepCode;
    if(std::memcmp(entry,StepGuard,sizeof StepGuard)) { Log("ball hits: unsupported code");return false; }
    auto status=MH_Initialize();
    if(status!=MH_OK && status!=MH_ERROR_ALREADY_INITIALIZED)return false;
    status=MH_CreateHook(entry,reinterpret_cast<void*>(Step),reinterpret_cast<void**>(&original));
    if(status==MH_OK) {
        status=EnableRecordedHook(entry);
        if(status!=MH_OK)MH_RemoveHook(entry);
    }
    if(status!=MH_OK)original=nullptr;
    Log("ball hits: hook RVA=%#x status=%s",StepCode,MH_StatusToString(status));
    return status==MH_OK;
}
void AddBall(const void* owner,const SwingingBall& ball) {
    std::lock_guard lock(mutex);
    balls.push_back({owner,ball});
    if(ball.pushes)++pushing;
}
void RemoveBall(const void* owner) {
    std::lock_guard lock(mutex);
    for(size_t i=balls.size();i-->0;)if(balls[i].owner==owner) {
        if(balls[i].ball.pushes)--pushing;
        balls.erase(balls.begin()+i);
    }
}
bool NewBallHit(unsigned& seen,BallHit& hit) {
    std::lock_guard lock(mutex);
    if(seen==latest.count)return false;
    seen=latest.count;hit=latest.hit;
    return true;
}
}
