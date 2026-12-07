// VR replays: the game's cinematic cameras in 3D.
//
// The trackside replay cameras zoom and turn to follow the car, and cut every few seconds, which
// works on a flat screen but not in a headset. With 3D cinematic replays on, the camera the replay
// exports for rendering (owner +0x24 is its manager) is replaced while a trackside camera is shown
// (by name, TracksideCameraName): the same position, level, facing where the shot began, with a
// normal field of view (trackside_view.h). A camera on the car (CarCameraName) keeps its place and
// turning, riding with the car like the cockpit view when driving, with a normal field of view; so
// do the hood, bumper and driver views you pick (OnboardViewName), with 3D chase replays alone. The
// renderer then recognises the exported view, as it does the F5/F6 follow view, and draws it in 3D
// with head tracking and the scene widened to every direction.
#include "replay_trackside.h"
#include "trackside_view.h"
#include "common.h"
#include "photo_mode.h"
#include "replay_camera.h"
#include "scene_camera.h"
#include <array>
#include <cstring>
#include <mutex>

namespace vr {
namespace {
// About 57 degrees: the cinematic cameras' long lenses would otherwise pick distant detail levels
// for a view that shows far more than they do.
constexpr float MinimumFov=1.f;
std::mutex mutex;
TracksideView view;
// The views last handed to rendering, to recognise them there (the export can run more than once a frame).
std::array<std::array<float,28>,4> exported{};unsigned exportNext{};ULONGLONG exportTick{};

template<class T> bool Read(const void* object,unsigned offset,T& value) {
    SIZE_T bytes{};
    return object && ReadProcessMemory(GetCurrentProcess(),static_cast<const char*>(object)+offset,&value,sizeof(value),&bytes) && bytes==sizeof(value);
}
// Which replay cameras are shown, for the log: each change while a replay plays, bounded. The game
// reuses one camera object and renames it, so the name counts as a change too.
void NoteCamera(const void* camera,const char* name,const char* kind,const float* native) {
    static const void* previous{};static char previousName[48]{};static unsigned logged{};
    if((camera==previous && !strcmp(name,previousName)) || logged>=200)return;
    previous=camera;strcpy_s(previousName,name);++logged;
    Log("replay trackside: shown camera=%p name=%s kind=%s p=%.2f,%.2f,%.2f fov=%.3f near=%.3f",
        camera,name,kind,native[16],native[17],native[18],native[20],native[21]);
}
bool Finite(const float* record) {
    for(int i:{4,5,6,8,9,10,12,13,14,16,17,18,20,21,22})if(!std::isfinite(record[i]))return false;
    return true;
}
}

bool TracksideRequested() {
    static const bool enabled=[] {wchar_t value[8]{};return GetEnvironmentVariableW(L"DIRT2VR_REPLAY_TRACKSIDE",value,8)==1 && value[0]==L'1';}();
    return enabled && ReplayStereoEnabled();
}

float* TracksideExport(void* owner,const float* native) {
    if(!ReplayStereoEnabled() || !native || PhotoModeActive())return nullptr;
    const auto now=GetTickCount64();
    void* manager{};
    if(!ObservedReplayPlayback().Available(now) || !Read(owner,0x24,manager) || !manager || manager!=ObservedDisplayManager())return nullptr;
    void* camera=ObservedDisplayCamera();char name[48]{};
    if(!camera || !Read(camera,0x80,name) || !memchr(name,0,sizeof(name)))return nullptr;
    // The hood, bumper and driver views you pick come with 3D chase replays; the cinematic cameras
    // need 3D cinematic replays too.
    const bool onboard=OnboardViewName(name);
    if(!onboard && !TracksideRequested())return nullptr;
    const bool trackside=TracksideCameraName(name),car=onboard || CarCameraName(name);
    std::lock_guard lock(mutex);
    NoteCamera(camera,name,trackside?"trackside":onboard?"onboard":car?"car":"other",native);
    // The game reuses one camera object for every shot and renames it, so a new name is a new shot.
    static char shown[48]{};
    if(strcmp(name,shown)){strcpy_s(shown,name);view.Cut();}
    alignas(16) thread_local std::array<float,28> output;
    if(car) {
        // On the car: as the game has it, only with a normal field of view.
        view.Cut();
        if(!Finite(native))return nullptr;
        for(int i=0;i<28;++i)output[i]=native[i];
        output[20]=std::max(native[20],MinimumFov);
        exported[exportNext++%exported.size()]=output;exportTick=now;
        return output.data();
    }
    if(!trackside){view.Cut();return nullptr;}
    if(!view.Update(camera,native,now,output,MinimumFov))return nullptr;
    if(view.started && view.shots<=300)
        Log("replay trackside: shot %u camera=%p p=%.2f,%.2f,%.2f heading=%.3f,%.3f fov=%.3f->%.3f",
            view.shots,camera,output[16],output[17],output[18],output[12],output[14],native[20],output[20]);
    exported[exportNext++%exported.size()]=output;exportTick=now;
    return output.data();
}

bool MatchingTracksideCamera(const float* a,const float* b) {
    std::lock_guard lock(mutex);
    if(!exportTick || GetTickCount64()-exportTick>=250)return false;
    for(const auto& record:exported)if(MatchingSceneCamera(a,record.data()) && MatchingSceneCamera(b,record.data()))return true;
    return false;
}
}
