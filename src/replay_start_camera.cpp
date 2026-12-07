// VR replays start in the chase view when 3D chase replays is on.
//
// DiRT 2's replay camera controller (the game object's +0x22f8) shows either the replay's own
// cinematic cameras or the followed car's cameras; its byte +0x19 chooses, set through
// SetCarCameras (0x921e70). The replay's camera input (the game object's +0x2300, 0x3a8580) keeps
// the same choice as a group at +0x40 (0 cinematic, 1 the car's cameras). Replay Next Camera (RB,
// F8 by default) goes from cinematic to the car's cameras with SetCarCameras(1) and FirstCarCamera
// (0x918bc0: chase near), then on through them; Replay Previous Camera goes back.
//
// The replay states set the cinematic cameras when they start (the calls at 0x234bba, 0x234c04 and
// 0x23eb19). Without 3D cinematic replays only the car's views are 3D in VR, so those calls choose the
// car's first camera instead, as one press of Replay Next Camera would, and the input's group
// follows before it next handles a press: RB and LB then step on from chase near and back to the
// cinematic cameras as usual.
#include "replay_start_camera.h"
#include "common.h"
#include "gfwl_compat.h"
#include <MinHook.h>
#include <intrin.h>
#include <atomic>
#include <cstring>
#include <initializer_list>

namespace vr {
namespace {
using SetCarCamerasFn=void(__thiscall*)(void*,bool);
using FirstCarCameraFn=void(__thiscall*)(void*);
using CameraInputFn=bool(__thiscall*)(void*,void*,void*);
SetCarCamerasFn setCarCameras{};
FirstCarCameraFn firstCarCamera{};
CameraInputFn cameraInput{};
unsigned char* base{};
bool ready{}; // both hooks on; until then they only pass calls through
std::atomic<void*> switched{}; // the controller just switched to the chase view; the input's group follows
constexpr unsigned SetCarCamerasAt=0x921e70,FirstCarCameraAt=0x918bc0,CameraInputAt=0x3a8580;
constexpr unsigned startCalls[]={0x234bba,0x234c04,0x23eb19};

template<class T> bool Read(const void* object,unsigned offset,T& value) {
    SIZE_T bytes{};
    return object && ReadProcessMemory(GetCurrentProcess(),static_cast<const char*>(object)+offset,&value,sizeof(value),&bytes) && bytes==sizeof(value);
}
void __fastcall SetCarCameras(void* controller,void*,bool car) {
    const auto caller=static_cast<unsigned char*>(_ReturnAddress());
    unsigned start=0;
    for(const auto call:startCalls)if(caller==base+call+5)start=call;
    if(LoggingEnabled()) {
        static unsigned logged{};
        if(logged<64){++logged;Log("replay start camera: %s cameras from %x controller=%p",car?"car":"cinematic",unsigned(caller-base),controller);}
    }
    if(car || !start || !ready){setCarCameras(controller,car);return;}
    setCarCameras(controller,true);
    firstCarCamera(controller);
    switched=controller;
    Log("replay start camera: chase view instead of the cinematic cameras (call %x)",start);
}
bool __fastcall CameraInput(void* input,void*,void* events,void* other) {
    if(void* controller=ready?switched.load():nullptr) {
        void* own{};unsigned char car{};
        if(Read(input,0xc,own) && own==controller && Read(controller,0x19,car)) {
            // The group the game keeps beside the controller's choice: as after Replay Next Camera.
            *reinterpret_cast<int*>(static_cast<char*>(input)+0x40)=car?1:0;
            switched=nullptr;
            Log("replay start camera: camera input follows (group %d)",car?1:0);
        }
    }
    return cameraInput(input,events,other);
}
bool Matches(unsigned at,std::initializer_list<unsigned char> bytes) {
    return !std::memcmp(base+at,bytes.begin(),bytes.size());
}
}

bool EnableReplayStartCamera() {
    if(ready)return true;
    if(setCarCameras)return false; // an earlier attempt failed part way
    if(!SupportedHost())return false;
    base=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    // The three functions, the input's group (+0x40) and controller (+0xc), and the start calls.
    if(!Matches(SetCarCamerasAt,{0x8a,0x44,0x24,0x04,0x3a,0x41,0x19,0x74,0x08,0x88,0x41,0x19,0xe8}) ||
       !Matches(FirstCarCameraAt,{0x56,0x8b,0xf1,0x8b,0x46,0x14,0x8b,0x80,0x54,0x0d,0x00,0x00}) ||
       !Matches(CameraInputAt,{0x53,0x56,0x57,0x8b,0x7c,0x24,0x14,0x8b,0x07,0x8b,0x50,0x0c,0x8b,0xf1,0x6a,0x1e}) ||
       !Matches(0x3a859f,{0x83,0x7e,0x40,0x01,0xb3,0x01,0x75,0x0c,0x8b,0x4e,0x0c}))return false;
    for(const auto call:startCalls) {
        int displacement{};std::memcpy(&displacement,base+call+1,sizeof(displacement));
        if(base[call]!=0xe8 || base+call+5+displacement!=base+SetCarCamerasAt)return false;
    }
    firstCarCamera=reinterpret_cast<FirstCarCameraFn>(base+FirstCarCameraAt);
    auto status=MH_Initialize();
    if(status==MH_OK || status==MH_ERROR_ALREADY_INITIALIZED) {
        status=MH_CreateHook(base+SetCarCamerasAt,reinterpret_cast<void*>(SetCarCameras),reinterpret_cast<void**>(&setCarCameras));
        if(status==MH_OK)status=MH_CreateHook(base+CameraInputAt,reinterpret_cast<void*>(CameraInput),reinterpret_cast<void**>(&cameraInput));
        if(status==MH_OK)status=EnableRecordedHook(base+SetCarCamerasAt);
        if(status==MH_OK)status=EnableRecordedHook(base+CameraInputAt);
    }
    ready=status==MH_OK;
    Log("replay start camera: hooks=%s",MH_StatusToString(status));
    return ready;
}
}
