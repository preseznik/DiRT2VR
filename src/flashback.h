#pragma once
namespace vr {
bool EnableFlashback();
// A replay is playing or paused (its recorder was seen in a playback state within the last 0.5 s).
bool ReplayPlaying();
}
