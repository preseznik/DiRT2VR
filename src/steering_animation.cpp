#include "steering_animation.h"
#include "common.h"
#include "gfwl_compat.h"
#include "scene_camera.h"
#include "cockpit_wheel.h"
#include "seat_adjustment.h"
#include "game_pause.h"
#include "flashback.h"
#include <limits>
#include <MinHook.h>
#include <intrin.h>
#include <atomic>
#include <cmath>
#include <cstring>

namespace vr {
namespace {
using LookupFn=void* (__thiscall*)(void*,unsigned);
using SteeringFn=void (__thiscall*)(void*,float);
using FilterFn=void (__thiscall*)(void*,float,float);
using PartFn=void (__thiscall*)(void*,int,const float*);
using DrawFn=void (__thiscall*)(void*,void*,void*,unsigned);
LookupFn lookup{};
SteeringFn steering{};
FilterFn filter{};
PartFn setPart{};
DrawFn drawCharacter{};
void* visualTail{};
unsigned char* gameBase{};
std::atomic<void*> selectedCamera{};
std::atomic<ULONGLONG> cockpitTick{};
std::atomic<bool> enabled{};
std::atomic<void*> playerInterior{},playerModel{},matchedInterior{};
std::atomic<ULONGLONG> playerTick{};
bool headsetMode=true, correctAnimation=true;
struct Actor { void* object{}; unsigned index{}; };
thread_local Actor actor;
thread_local bool normalFilter{};
struct Override { bool active{}; float input{}; bool reached{}; float originalVisual{}; };
thread_local Override visualOverride;

template<class T> bool Read(const void* object,unsigned offset,T& value) {
    SIZE_T bytes{};
    return object && ReadProcessMemory(GetCurrentProcess(),static_cast<const char*>(object)+offset,&value,sizeof(value),&bytes) && bytes==sizeof(value);
}
bool NormalSetter(unsigned caller,bool filtered) {
    return caller==0x7b2720 || (caller==0x79cbac && filtered);
}
const char* Eligibility(void* self,float input,unsigned caller) {
    if(!enabled)return "disabled";
    if(!NormalSetter(caller,normalFilter))return "different-call-path";
    if(!std::isfinite(input) || input < -1.f || input > 1.f)return "input-out-of-range";
    const auto tick=cockpitTick.load();
    const auto camera=selectedCamera.load();
    if(!camera)return "no-player-camera";
    unsigned index{};void* actualCamera{};void* interior{};
    // The actor comes from the lookup immediately preceding this driver's update.
    // Match both its index and camera owner; never infer the player from car type.
    if(!Read(self,0x24,index) || index!=actor.index)return "driver-index-mismatch";
    if(!Read(self,0x20,interior) || !interior)return "no-interior";
    if(!Read(actor.object,0x8384,actualCamera) || actualCamera!=camera)return "camera-owner-mismatch";
    if(headsetMode) {
        if(!tick || GetTickCount64()-tick>=250)return "outside-visible-cockpit";
    } else if(!LiveDrivingCameraState() || ObservedSceneCamera(camera)!=SceneCamera::Cockpit) {
        return "outside-desktop-cockpit";
    }
    return nullptr;
}
// The driver's animation update and the interior pose run on different
// threads. Only publish the driver already matched by index and camera owner.
void IdentifyWheel(void* driver) {
    void* interior{};void* model{};void* table{};
    if(!Read(driver,0x20,interior) || !interior || !Read(driver,0x14,model) ||
       !Read(model,0,table) || table!=gameBase+0xf53db0)return;
    if(playerInterior!=interior || playerModel!=model) {
        matchedInterior=nullptr;
        playerModel=model;playerInterior=interior;
        Log("cockpit wheel: player interior=%p driver model=%p",interior,model);
    }
    playerTick=GetTickCount64();
}
bool ActiveWheel(void* interior) {
    if(!interior || playerInterior!=interior || ReplayPlaying())return false;
    if(SeatPauseActive())return true;
    const auto now=GetTickCount64();
    return now-playerTick.load()<250 && LiveDrivingCameraState() &&
        (headsetMode ? now-cockpitTick.load()<250 : ObservedSceneCamera(selectedCamera.load())==SceneCamera::Cockpit);
}
void __fastcall SetPart(void* interior,void*,int part,const float* matrix) {
    // Part zero at this call is steering_wheel. The next two calls are the
    // hand targets. Pass an aligned copy to the game's four-node movaps writer.
    if(part==0 && matrix && _ReturnAddress()==gameBase+0x79d8b5 && interior==playerInterior) {
        alignas(16) float pose[16];
        std::memcpy(pose,matrix,sizeof(pose));
        const auto travel=ReadWheelTravel();
        if(ActiveWheel(interior) && BoundWheel().Pose(pose,travel)) {
            matchedInterior=interior;
            if(LoggingEnabled()) {
                static std::atomic<ULONGLONG> sample{};
                auto previous=sample.load();
                const auto now=GetTickCount64();
                if(now-previous>=500 && sample.compare_exchange_strong(previous,now)) {
                    Log("cockpit wheel: axis=%.5f degrees=%.2f basis=%.5f,%.5f",travel,travel*BoundWheel().degrees*.5f,pose[0],pose[1]);
                }
            }
            setPart(interior,part,pose);
            return;
        }
        matchedInterior=nullptr;
    }
    setPart(interior,part,matrix);
}
void __fastcall DrawCharacter(void* model,void*,void* a,void* b,unsigned pass) {
    // The driver's hands cannot follow more than the authored clip. Skip only
    // this driver's submission, so switches and replays need no model restore.
    if(model==playerModel && ActiveWheel(matchedInterior.load()))return;
    drawCharacter(model,a,b,pass);
}
void DiagnoseSteering(void* self,float value,unsigned caller,const char* reason) {
    if(!LoggingEnabled())return;
    static thread_local ULONGLONG previous{};
    static thread_local unsigned samples{};
    const auto now=GetTickCount64();
    if(samples>=180 || (samples && now-previous<2000))return;
    ++samples; previous=now;
    unsigned index{};void* owner{};
    Read(self,0x24,index);Read(actor.object,0x8384,owner);
    Log("steering animation: eligibility=%s caller=%x input=%f driver=%u actor=%u owner=%p selected=%p filtered=%d",
        reason?reason:"active",caller,value,index,actor.index,owner,selectedCamera.load(),normalFilter?1:0);
}
// Capture the values actually written by the game's animation setters. These
// offsets are from the guarded steering routine: hand weights at controller+30,
// wheel clip time/duration at +2c/+30. Never dereference an unreadable pointer.
float Value(void* object,unsigned offset) {
    float value=std::numeric_limits<float>::quiet_NaN(); Read(object,offset,value);return value;
}
void DiagnosePose(void* self) {
    if(!LoggingEnabled())return;
    static thread_local ULONGLONG previous{};
    static thread_local unsigned samples{};
    const auto now=GetTickCount64();
    if(samples>=600 || (samples && now-previous<100))return;
    ++samples;previous=now;
    void* interior{};void* handsA{};void* handsB{};void* weightsA{};void* weightsB{};void* clip{};
    unsigned char wheelEnabled{};
    Read(self,0x20,interior);Read(self,0x12c,handsA);Read(self,0x130,handsB);
    Read(handsA,0x30,weightsA);Read(handsB,0x30,weightsB);
    Read(interior,0x31,wheelEnabled);Read(interior,0x210,clip);
    Log("steering pose: sample=%u ms=%llu mode=%s input=%.6f tail=%d original=%.6f applied=%d wheel_enabled=%u wheel_time=%.6f duration=%.6f hands_a=%.6f,%.6f hands_b=%.6f,%.6f,%.6f,%.6f,%.6f",
        samples,now,correctAnimation?"correct":"observe",visualOverride.input,visualOverride.reached,
        visualOverride.originalVisual,visualOverride.active && visualOverride.reached,wheelEnabled,
        Value(clip,0x2c),Value(clip,0x30),Value(weightsA,8),Value(weightsA,12),
        Value(weightsB,0),Value(weightsB,4),Value(weightsB,8),Value(weightsB,12),Value(weightsB,16));
}
void* __fastcall Lookup(void* self,void*,unsigned index) {
    auto result=lookup(self,index);
    if(reinterpret_cast<unsigned char*>(_ReturnAddress())==gameBase+0x7b25d5)actor={result,index};
    return result;
}
void __fastcall Filter(void* self,void*,float value,float dt) {
    const auto old=normalFilter;
    normalFilter=reinterpret_cast<unsigned char*>(_ReturnAddress())==gameBase+0x7b273a;
    filter(self,value,dt);
    normalFilter=old;
}
void __fastcall Steering(void* self,void*,float value) {
    const auto old=visualOverride;
    const auto caller=unsigned(reinterpret_cast<unsigned char*>(_ReturnAddress())-gameBase);
    const auto reason=Eligibility(self,value,caller);
    DiagnoseSteering(self,value,caller,reason);
    if(!reason && setPart)IdentifyWheel(self);
    visualOverride={reason==nullptr && correctAnimation,value};
    // Run the original state update and feedback calculation unchanged. The
    // separate tail hook substitutes only the subsequent animation input.
    steering(self,value);
    const bool flatCockpit=headsetMode && reason && !strcmp(reason,"outside-visible-cockpit") &&
        LiveDrivingCameraState() && ObservedSceneCamera(selectedCamera.load())==SceneCamera::Cockpit;
    if(reason==nullptr || flatCockpit)DiagnosePose(self);
    visualOverride=old;
}
void __cdecl RestoreAnimationInput(float* value) {
    visualOverride.reached=true;
    visualOverride.originalVisual=*value;
    if(visualOverride.active)*value=visualOverride.input;
}
// x86-specific boundary after the original feedback write at 0x77599a, before
// any hand weights or wheel clip time are calculated. Preserve flags, general
// registers, x87 state and all SSE registers across the C++ helper.
__declspec(naked) void VisualTail() {
    __asm {
        pushfd
        pushad
        mov ebx,esp
        sub esp,528
        and esp,0xfffffff0
        fxsave [esp]
        lea eax,[ebx+56] // entry ESP + 0x14: original argument's stack slot
        push eax
        call RestoreAnimationInput
        add esp,4
        fxrstor [esp]
        mov esp,ebx
        popad
        popfd
        movss xmm2,dword ptr [esp+20]
        jmp dword ptr [visualTail]
    }
}
struct Hook { unsigned rva; const unsigned char* guard; size_t size; void* replacement; void** original; };
}
void SteeringSelectCamera(void* manager) {
    if(selectedCamera.exchange(manager)!=manager) {
        cockpitTick=0;playerTick=0;playerInterior=nullptr;playerModel=nullptr;matchedInterior=nullptr;
    }
}
void SteeringCockpitView(bool active) {
    if(enabled)cockpitTick=active ? GetTickCount64() : 0;
}
bool SteeringAnimationRequested() {
    wchar_t flag[8]{};
    return BoundWheel().degrees || (GetEnvironmentVariableW(L"DIRT2VR_STEERING_ANIMATION",flag,8)==1 && (flag[0]==L'1' || flag[0]==L'2'));
}
bool EnableSteeringAnimation(bool headset) {
    if(!SteeringAnimationRequested())return true;
    wchar_t flag[8]{};GetEnvironmentVariableW(L"DIRT2VR_STEERING_ANIMATION",flag,8);
    correctAnimation=flag[0]==L'1';headsetMode=headset;
    if(enabled)return true;
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    gameBase=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    const unsigned char lookupGuard[]={0x8b,0x41,0x54,0x8b,0x4c,0x24,0x04,0x8d,0x04,0x88};
    const unsigned char setGuard[]={0x83,0xec,0x0c,0x56,0x8b,0xf1,0x8b,0x46,0x20};
    const unsigned char filterGuard[]={0x80,0xb9,0x30,0x0d,0,0,0,0x0f,0x57,0xe4};
    unsigned char tailGuard[]={0xf3,0x0f,0x10,0x05,0,0,0,0};
    const auto constant=reinterpret_cast<uintptr_t>(gameBase)+0xeedcf8;
    memcpy(tailGuard+4,&constant,4);
    const unsigned char partGuard[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x8b,0x45,0x0c,0x83,0xec,0x08,0x56,0x57,0x8b,0x7d,0x08};
    const unsigned char drawGuard[]={0x80,0x79,0x42,0,0x74,0x52,0x80,0xb9,0x77,1,0,0,0};
    const unsigned char wheelCall[]={0x6a,0,0x8b,0xce,0x0f,0x29,0x84,0x24,0x88,0,0,0,0xe8,0x8b,0x98,1,0};
    const bool match=BoundWheel().degrees && !memcmp(gameBase+0x79d8a4,wheelCall,sizeof(wheelCall)) &&
        !memcmp(gameBase+0x7b7140,partGuard,sizeof(partGuard)) && !memcmp(gameBase+0x76b210,drawGuard,sizeof(drawGuard)) && EnableSeatInput();
    if(BoundWheel().degrees && !match) {
        Log("cockpit wheel: unsupported code or input unavailable, retaining original range");
        if(flag[0]!=L'1' && flag[0]!=L'2')return false;
    }
    Hook hooks[]={
        {0x9ca030,lookupGuard,sizeof(lookupGuard),reinterpret_cast<void*>(Lookup),reinterpret_cast<void**>(&lookup)},
        {0x7758e0,setGuard,sizeof(setGuard),reinterpret_cast<void*>(Steering),reinterpret_cast<void**>(&steering)},
        {0x79cab0,filterGuard,sizeof(filterGuard),reinterpret_cast<void*>(Filter),reinterpret_cast<void**>(&filter)},
        {0x7759a0,tailGuard,sizeof(tailGuard),reinterpret_cast<void*>(VisualTail),&visualTail},
        {0x7b7140,partGuard,sizeof(partGuard),reinterpret_cast<void*>(SetPart),reinterpret_cast<void**>(&setPart)},
        {0x76b210,drawGuard,sizeof(drawGuard),reinterpret_cast<void*>(DrawCharacter),reinterpret_cast<void**>(&drawCharacter)}};
    const size_t count=match?6:4;
    for(size_t i=0;i<count;++i)if(const auto& h=hooks[i];memcmp(gameBase+h.rva,h.guard,h.size)) {
        Log("steering animation: unsupported code at %x; original animation retained",h.rva);return false;
    }
    auto status=MH_Initialize();
    if(status!=MH_OK && status!=MH_ERROR_ALREADY_INITIALIZED)return false;
    unsigned created=0;
    for(size_t i=0;i<count;++i) {
        const auto& h=hooks[i];
        status=MH_CreateHook(gameBase+h.rva,h.replacement,h.original);
        if(status!=MH_OK)break;
        ++created;
    }
    if(status==MH_OK)for(size_t i=0;i<count;++i) {
        status=EnableRecordedHook(gameBase+hooks[i].rva);
        if(status!=MH_OK)break;
    }
    if(status!=MH_OK) {
        for(unsigned i=0;i<created;++i) {MH_DisableHook(gameBase+hooks[i].rva);MH_RemoveHook(gameBase+hooks[i].rva);*hooks[i].original=nullptr;}
        Log("steering animation: installation failed (%s); original animation retained",MH_StatusToString(status));return false;
    }
    enabled=true;
    Log("steering animation: mode=%s display=%s cockpit wheel degrees=%d axis=%d",correctAnimation?"correct":"observe",headsetMode?"VR":"desktop",
        match?BoundWheel().degrees:0,match?BoundWheel().axis:0);
    return true;
}
}
