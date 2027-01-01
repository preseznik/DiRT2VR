#include "startup_hooks.h"
#include "event_diagnostics.h"
#include "draw_distance.h"
#include "gfwl_compat.h"
#include "driving_controls.h"
#include "transmission.h"
#include "force_feedback.h"
#include "ffb_stop.h"
#include "rumble.h"
#include "f04_audio.h"
#include "pack_sounds.h"
#include "head_sound.h"
#include "sound_guard.h"
#include "cockpit_start.h"
#include "scene_camera.h"
#include "flashback.h"
#include "steering_animation.h"
#include "chase_camera.h"
#include "replay_camera.h"
#include "replay_start_camera.h"
#include "replay_trackside.h"
#include "test_message.h"
#include "background_play.h"
#include "photo_mode.h"
#include "water_ripples.h"
#include "running_feet.h"
#include "ball_hits.h"
#include "scene_worker.h"
#include "grass_order.h"
#include "distance_blur.h"
namespace vr { bool EnableSeatAdjustment(); bool DesktopSeatRequested(); bool EnableLanMemory(); }
#include "common.h"

namespace vr {
bool EnableStartupHooks(bool headset, bool cockpit, bool direct) {
    const bool steering=SteeringAnimationRequested();
    const bool chase=ChaseCameraRequested();
    const bool replayProbe=ReplayCamerasEnabled();
    const bool photo=PhotoModeRequested();
    // Direct desktop sessions also edit game code, even without driving overrides.
    if((headset || cockpit || direct || steering || chase || replayProbe || photo) && !EnableGfwlCompatibility()) {
        Log("GFWL compatibility: initialization failed; stopping launch"); return false;
    }
    if(!EnableFlashback()) { Log("flashback: incompatible process"); return false; }
    if(!headset && !EnableDistanceBlur()) Log("distance blur: pause watch unavailable; menus may be blurred");
    if(!EnableBackgroundPlay()) { Log("background play: incompatible process"); return false; }
    if(!EnableDrivingControls()) { Log("driving controls: incompatible process"); return false; }
    if(!EnableLegacyEngineAudio()) { Log("engine audio: incompatible process"); return false; }
    if(!EnablePackSounds()) Log("pack sounds: unavailable; the track stays without its own sounds");
    // In a crash one broken car part can silence the game for the rest of the race, with any car, on desktop as in VR.
    if(!EnableSoundGuard()) Log("sound guard: unavailable; a broken car part can silence the game");
    if(headset && !EnableHeadSound()) Log("head sound: unavailable; the game's sounds turn with the head");
    if(!EnableTransmission()) { Log("transmission: incompatible process"); return false; }
    // Unlike the overrides above, the game's own FFB default is a safe fallback.
    if(!EnableForceFeedback()) Log("force feedback: keep-on unavailable; game default kept");
    // The game leaves the wheel's forces on when it quits; without this it still does.
    if(!EnableForceFeedbackStop()) Log("force feedback stop: unavailable; the wheel may keep its forces after the game exits");
    // The game's own controller rumble is a safe fallback too.
    if(!EnableRumble()) Log("Rumble: unavailable; the game's own rumble is kept");
    // The game's first ripple update skips two of three texture uploads, so puddles
    // flicker on first approach on desktop as in VR. VR also enables it in trace.cpp.
    if(!EnableWaterRippleInitialization()) Log("water ripples: first-use fix unavailable; game behaviour kept");
    // The game can close when a race starts after its picture has changed size, on desktop as in VR.
    if(!EnableSceneWorkerWait()) Log("scene worker: wait unavailable; game behaviour kept");
    // Only tracks with smoke of their own are drawn differently; the others keep the game's order.
    if(!EnableGrassOrder()) Log("grass order: unavailable; grass is drawn over a track's smoke");
    if(headset && !KeepVrPictureSize()) Log("VR picture size: may still follow the window");
    // A foot-powered car pack still drives without it: its driver then only stands on the road.
    if(!EnableRunningFeet()) Log("running feet: unavailable; the driver stands still");
    // Only a track with wrecking balls has any for it to give.
    if(!EnableBallHits()) Log("ball hits: unavailable; wrecking balls swing through the cars");
    // The desktop seat panel needs the startup camera lookup to identify the car.
    const bool desktopSeat=!headset && direct && DesktopSeatRequested();
    const bool playerCameraReady=!(cockpit || steering || chase || replayProbe || photo || desktopSeat) || EnableCockpitStart(cockpit);
    if(cockpit && !playerCameraReady) { Log("VR starting camera: incompatible process"); return false; }
    if(headset && !EnableDrawDistance()) { Log("VR draw distance: incompatible process"); return false; }
    if(!EnableGrassBudget(headset)) {
        if(headset) { Log("VR grass budget: incompatible process"); return false; }
        Log("grass budget: unavailable; native grass budget retained");
    }
    const bool observerReady=!(headset || cockpit || steering || chase || replayProbe || photo) || EnableSceneCameraObserver(steering || chase || replayProbe || photo);
    if(!observerReady) Log("camera observer: unavailable; original steering visuals retained");
    if(steering && (!playerCameraReady || !observerReady || !EnableSteeringAnimation(headset))) Log("steering animation: unavailable; original visuals retained");
    const bool chaseReady=!chase || (playerCameraReady && observerReady && EnableChaseCamera());
    if(!chaseReady)Log("chase camera: unavailable; native view retained");
    if(photo && (!chaseReady || !playerCameraReady || !observerReady || !EnablePhotoMode())) {Log("photo mode: incompatible process");return false;}
    // VR with 3D chase replays: replays start in the chase view, since the cinematic cameras stay
    // flat. With 3D cinematic replays they are 3D too, so replays start on them as the game intends.
    if(headset && ReplayStereoEnabled() && !TracksideRequested() && !EnableReplayStartCamera()) Log("replay start camera: unavailable; replays start on the cinematic cameras");
    if(headset && !EnableLanMemory()) Log("VR LAN: in-memory camera/motion-blur changes unavailable; original files are kept");
    if((headset || desktopSeat) && !EnableSeatAdjustment()) Log("seat adjustment: unavailable; %s",headset ? "existing VR remains active" : "desktop seat panel off");
    if(headset && TestMessagesEnabled())Log("headset reply input ready=%d",EnableTestMessageInput());
    EnableEventDiagnostics();
    return true;
}
}
