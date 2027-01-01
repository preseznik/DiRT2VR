#include "distance_blur.h"
#include "common.h"
#include "flashback.h"
#include "game_pause.h"
#include "photo_dof.h"
#include "photo_mode.h"
#include "scene_camera.h"
#include <windows.h>

namespace vr {
namespace {
int Level() {
    static const int level=[] {
        wchar_t value[8]{};
        const int chosen=GetEnvironmentVariableW(L"DIRT2VR_DISTANCE_BLUR",value,8)==1 ? value[0]-L'0' : 0;
        const int clamped=chosen>=1 && chosen<=3 ? chosen : 0;
        if(clamped)Log("distance blur: level=%d",clamped);
        return clamped;
    }();
    return level;
}
bool watched{};
}

bool DistanceBlurRequested(){return Level()>0;}

bool EnableDistanceBlur() {
    if(!DistanceBlurRequested())return true;
    // Called after EnableFlashback, which watches the race's recorder when the blur asks for it.
    watched=EnablePauseObserver();
    return watched;
}

void DistanceBlurApply(IDXGISwapChain* swapchain) {
    if(!DistanceBlurRequested() || !swapchain || PhotoModeActive())return;
    static bool shown=true;
    const bool show=DistanceBlurShown(watched,LiveDrivingCameraState(),ReplayPlaying(),GamePaused());
    if(show!=shown){shown=show;Log("distance blur: shown=%d paused=%d driving=%d replay=%d",show,GamePaused(),LiveDrivingCameraState(),ReplayPlaying());}
    if(!show){PhotoDofWanted(false);return;}
    // The game's own atmosphere already greys far scenery; the blur only takes the edge off it. Up to 0.19.27 it was
    // 2.5 / 5 / 7.5 px at 1080p and started nearer, which looked like a fault at Strong.
    const auto look=DistanceBlurLevel(Level());
    PhotoDofSettings settings;
    settings.autoFocus=false;settings.farRadius=look.radius;
    settings.farStart=look.start;settings.farFull=look.full;
    static unsigned long long frames{},applied{};
    if(PhotoDofApply(swapchain,settings))++applied;
    if(++frames%600==0)Log("distance blur: frames=%llu applied=%llu",frames,applied);
    // Ask for the next frame's depth (Photo Mode sets this itself while it is open).
    PhotoDofWanted(true);
}
}
