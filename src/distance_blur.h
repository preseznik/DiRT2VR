#pragma once
struct IDXGISwapChain;

namespace vr {
// Distance blur while driving (desktop, opt-in: DIRT2VR_DISTANCE_BLUR=1 slight, 2 medium, 3 strong). Far scenery
// and the sky soften with distance (the Photo Mode depth-of-field pass in its far-only mode, on the scene depth
// copied from the shadow-mask pass); the road, cars and the near landscape stay sharp. The HUD is captured
// apart and drawn back on top (as for live neural rendering), so it is never blurred. Menus are drawn into the
// frame like the scene, so there is no blur while the game is paused or shows its menus (ProJict 7500edbb).
struct DistanceBlurLook { float radius,start,full; }; // Pixels at 1080p at most; metres where it starts and is full.
inline DistanceBlurLook DistanceBlurLevel(int level) {
    constexpr DistanceBlurLook looks[]{{0,0,0},{1.f,400,3000},{1.8f,320,2500},{2.8f,250,2000}};
    return looks[level<0?0:level>3?3:level];
}
// watched: the hooks that tell driving, replays and pauses are there; without them only a known pause counts.
inline bool DistanceBlurShown(bool watched,bool driving,bool replay,bool paused) {
    return !paused && (!watched || driving || replay);
}
bool DistanceBlurRequested();
// At startup, when requested: watch for pauses and for driving.
bool EnableDistanceBlur();
// Each desktop Present, before the HUD goes back on top; not while Photo Mode is active (it has its own blur).
void DistanceBlurApply(IDXGISwapChain* swapchain);
}
