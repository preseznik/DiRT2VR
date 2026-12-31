#include "cockpit_start.h"
#include "common.h"
#include "seat_adjustment.h"
#include "steering_animation.h"
#include "chase_camera.h"
#include "replay_camera.h"
#include "photo_mode.h"
#include "gfwl_compat.h"
#include <MinHook.h>
#include <intrin.h>
#include <cstring>

namespace vr {
namespace {
using FindViewFn=int (__thiscall*)(void*,const char*);
FindViewFn findView{};
using ResetRaceFn=int (__thiscall*)(void*,void*);
ResetRaceFn resetRace{};
bool forceCockpitStart{};
unsigned char* gameBase{};
// Saved current_camera restoration, deferred/start-event override and demo start.
// Camera cycling, look-back, replay and frontend lookups are deliberately excluded.
constexpr unsigned startupCalls[]={0x233ce4,0x3217b0,0x352772,0x245360};
constexpr unsigned resetRaceRva=0x352700,localCarRva=0x9ca040,setViewRva=0x72f840;
void PlayerCamera(void* manager) {
    SeatSelectCamera(manager);
    SteeringSelectCamera(manager);
    ChaseSelectCamera(manager);
    PhotoSelectCamera(manager);
}
int StartingView(void* manager,const char* name,unsigned caller) {
    const char* startup="head-cam";
    char diagnostic[48]{};
    if(LoggingEnabled() && GetEnvironmentVariableA("DIRT2VR_CAMERA_PROBE",diagnostic,sizeof(diagnostic)))
        for(auto candidate:{"bonnet","bumper","chase_close","chase_far"})if(!strcmp(candidate,diagnostic))startup=candidate;
    const int cockpit=findView(manager,startup);
    Log("VR starting camera: requested=%s cockpit=%d caller=%x",name?name:"(none)",cockpit,caller);
    return cockpit;
}
int __fastcall FindView(void* manager,void*,const char* name) {
    const auto caller=reinterpret_cast<unsigned char*>(_ReturnAddress());
    if(ReplayCameraProbe()) {
        static unsigned count{};
        char observed[48]{};SIZE_T bytes{};
        if(count<256 && name && ReadProcessMemory(GetCurrentProcess(),name,observed,sizeof(observed)-1,&bytes)) {
            Log("replay camera lookup manager=%p name=%s caller=%x",manager,observed,unsigned(caller-gameBase));
            ++count;
        }
    }
    for(const auto call:startupCalls) {
        if(caller!=gameBase+call+5) continue;
        PlayerCamera(manager);
        if(!forceCockpitStart && !ChaseCameraDiagnostic()) return findView(manager,name);
        const int cockpit=StartingView(manager,name,call);
        if(cockpit>=0) return cockpit;
        break; // Unsupported car: preserve the game's fallback rather than an invalid index.
    }
    return findView(manager,name);
}
// A race started from the Direct lobby runs without the game's menu flow, which
// restores the saved camera, so none of the lookups above happens there. The race
// reset at the end of loading does run; an event may choose its camera there, too.
int __fastcall ResetRace(void* race,void*,void* argument) {
    const int result=resetRace(race,argument);
    __try {
        const auto cars=*reinterpret_cast<void**>(static_cast<unsigned char*>(race)+0x222c);
        const auto car=cars ? reinterpret_cast<unsigned char* (__thiscall*)(void*,int)>(gameBase+localCarRva)(cars,0) : nullptr;
        const auto manager=car ? *reinterpret_cast<void**>(car+0x8384) : nullptr;
        // Once per loaded race: a later reset keeps the camera chosen meanwhile.
        static void* started{};
        if(!manager || manager==started) return result;
        started=manager;
        PlayerCamera(manager);
        const int cockpit=StartingView(manager,nullptr,resetRaceRva);
        if(cockpit>=0) reinterpret_cast<void (__thiscall*)(void*,int)>(gameBase+setViewRva)(manager,cockpit);
    } __except(EXCEPTION_EXECUTE_HANDLER) { Log("VR starting camera: race reset failed; game's view kept"); }
    return result;
}
bool ResetRaceMatches() {
    constexpr unsigned char start[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x81,0xec,0xf4,0,0,0,0x53,0x56,0x57,0x8b,0xf1};
    constexpr unsigned char cars[]={0x8b,0x8e,0x2c,0x22,0,0,0x6a,0,0xe8};
    constexpr unsigned char manager[]={0x8b,0xb8,0x84,0x83,0,0};
    constexpr unsigned char car[]={0x8b,0x41,0x54,0x85,0xc0,0x53,0x55,0x56,0x57};
    int displacement{};
    std::memcpy(&displacement,gameBase+0x35277b,sizeof(displacement));
    return !std::memcmp(gameBase+resetRaceRva,start,sizeof(start)) && !std::memcmp(gameBase+0x35274e,cars,sizeof(cars)) &&
        !std::memcmp(gameBase+0x35275f,manager,sizeof(manager)) && !std::memcmp(gameBase+localCarRva,car,sizeof(car)) &&
        gameBase[0x35277a]==0xe8 && 0x35277fu+displacement==setViewRva;
}
}
bool EnableCockpitStart(bool forceCockpit) {
    forceCockpitStart=forceCockpit;
    if(findView) return true;
    if(!SupportedHost()) return false;
    gameBase=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    constexpr unsigned target=0x724f90;
    const unsigned char guard[]={0x83,0x7c,0x24,0x04,0x00,0x53,0x55,0x56,0x57,0x8b,0xe9};
    if(std::memcmp(gameBase+target,guard,sizeof(guard))) return false;
    for(const auto call:startupCalls) {
        int displacement{};
        std::memcpy(&displacement,gameBase+call+1,sizeof(displacement));
        if(gameBase[call]!=0xe8 || gameBase+call+5+displacement!=gameBase+target) return false;
    }
    auto status=MH_Initialize();
    if(status==MH_OK || status==MH_ERROR_ALREADY_INITIALIZED) {
        status=MH_CreateHook(gameBase+target,reinterpret_cast<void*>(FindView),reinterpret_cast<void**>(&findView));
        if(status==MH_OK) status=EnableRecordedHook(gameBase+target);
    }
    if(status==MH_OK && forceCockpitStart && GetEnvironmentVariableW(L"DIRT2VR_DIRECT_LAB_EXE",nullptr,0)) {
        auto lobby=ResetRaceMatches() ? MH_CreateHook(gameBase+resetRaceRva,reinterpret_cast<void*>(ResetRace),reinterpret_cast<void**>(&resetRace)) : MH_ERROR_UNSUPPORTED_FUNCTION;
        if(lobby==MH_OK) lobby=EnableRecordedHook(gameBase+resetRaceRva);
        Log("player camera: lobby start hook=%s",MH_StatusToString(lobby));
    }
    Log("player camera: hook=%s force_cockpit=%d",MH_StatusToString(status),forceCockpitStart);
    return status==MH_OK;
}
}
