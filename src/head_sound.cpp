// In VR the game's sounds stay where they are when the player turns their head. The game places every sound from its
// camera and knows nothing of the head, so in headphones all of them turn along with it. With DIRT2VR_HEAD_SOUND=1
// each placed sound is turned the other way by as much. Loudspeakers stand still by themselves and want this off.
//
// Every sound with a place passes one function of the game's audio engine, once a frame and after the game's own
// logic. What follows depends on its distance and on place times speed, which a turn of both does not change. Sounds
// without a place (co-driver, HUD, wind, music) never pass there and stay with the head. How this was found, and the
// other ways: docs/head-sound.md.
#include "head_sound.h"
#include "camera_math.h"
#include "common.h"
#include "gfwl_compat.h"
#include <MinHook.h>
#include <atomic>
#include <cstring>

namespace vr {
namespace {
using PlaceFn=void (__thiscall*)(unsigned char* voice);
using EchoFn=void (__cdecl*)(unsigned slot,float* settings);
PlaceFn placeOriginal{};
EchoFn echoOriginal{};
// Drawing hands the head over; the game's audio update runs on another thread.
SRWLOCK headLock=SRWLOCK_INIT;
XrQuaternionf head{0,0,0,1};
ULONGLONG headTick{};
std::atomic<unsigned> turned{},echoes{};

// Without a picture for a second (headset off, tracking lost) the game's own listener counts again.
bool Head(XrQuaternionf& orientation) {
    AcquireSRWLockShared(&headLock);
    orientation=head;
    const bool current=headTick && GetTickCount64()-headTick<1000;
    ReleaseSRWLockShared(&headLock);
    return current;
}

// The engine's listener has the headset's axes: x right, y up, z back.
void Turn(const XrQuaternionf& orientation,float* v) {
    const auto seen=RelativePose({orientation,{0,0,0}},{{0,0,0,1},{v[0],v[1],v[2]}}).position;
    v[0]=seen.x;v[1]=seen.y;v[2]=seen.z;
}

void __fastcall Place(unsigned char* voice,void*) {
    placeOriginal(voice);
    XrQuaternionf orientation;
    if(!Head(orientation))return;
    Turn(orientation,reinterpret_cast<float*>(voice+0xb0));  // its place
    Turn(orientation,reinterpret_cast<float*>(voice+0xd0));  // its speed, for the pitch
    turned++;
}

// Echoes from the walls have a direction of their own, with z ahead. The settings are a copy made for this call.
void __cdecl Echo(unsigned slot,float* settings) {
    XrQuaternionf orientation;
    if(Head(orientation)) {
        settings[2]=-settings[2];
        Turn(orientation,settings);
        settings[2]=-settings[2];
        echoes++;
    }
    echoOriginal(slot,settings);
}

bool CodeMatches(const unsigned char* image) {
    // The two functions, and their only callers: one leaves out sounds without a place, the other copies the settings.
    constexpr unsigned char place[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x81,0xec,0xd8,0x00,0x00,0x00,0x0f,0x57,0xc0};
    constexpr unsigned char placing[]={0x8b,0x8e,0x84,0x00,0x00,0x00,0x80,0x79,0x20,0x00,0x75,0x07,0x8b,0xce,0xe8,0x0a,0xd5,0xff,0xff};
    constexpr unsigned char echo[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x83,0xec,0x24,0x53,0x8b,0x5d,0x08};
    constexpr unsigned char copying[]={0x83,0x79,0x44,0x00,0x74,0x7e,0x0f,0x28,0x41,0x50,0x0f,0x29,0x41,0x70};
    constexpr unsigned char echoing[]={0xe8,0x3f,0xcf,0xff,0xff,0x83,0xc4,0x08,0xc3};
    const auto same=[&](unsigned rva,const auto& code) { return !std::memcmp(image+rva,code,sizeof code); };
    return same(0xbff650,place) && same(0xc02133,placing) && same(0xbf0490,echo) && same(0xbf34d0,copying) && same(0xbf354c,echoing);
}
}

bool EnableHeadSound() {
    char value[4]{};
    if(GetEnvironmentVariableA("DIRT2VR_HEAD_SOUND",value,sizeof value)!=1 || value[0]!='1' || placeOriginal)return true;
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    const auto image=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    if(!CodeMatches(image))return false;
    auto status=MH_Initialize();
    if(status==MH_ERROR_ALREADY_INITIALIZED)status=MH_OK;
    const auto hook=[&](unsigned rva,void* ours,void** original) {
        if(status==MH_OK)status=MH_CreateHook(image+rva,ours,original);
        if(status==MH_OK)status=EnableRecordedHook(image+rva);
    };
    hook(0xbff650,reinterpret_cast<void*>(Place),reinterpret_cast<void**>(&placeOriginal));
    hook(0xbf0490,reinterpret_cast<void*>(Echo),reinterpret_cast<void**>(&echoOriginal));
    Log("head sound: placed sounds RVA=0xbff650, echoes RVA=0xbf0490, status=%s",MH_StatusToString(status));
    return status==MH_OK;
}

void HeadSoundPose(const XrQuaternionf& orientation) {
    if(!placeOriginal)return;
    const auto now=GetTickCount64();
    AcquireSRWLockExclusive(&headLock);
    head=orientation;headTick=now;
    ReleaseSRWLockExclusive(&headLock);
    static ULONGLONG reported{};
    if(!LoggingEnabled() || now-reported<5000)return;
    reported=now;
    Log("head sound: head=%.3f,%.3f,%.3f,%.3f turned %u times for sounds, %u for echoes",orientation.x,orientation.y,orientation.z,orientation.w,
        turned.exchange(0),echoes.exchange(0));
}
}
