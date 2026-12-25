#pragma once
#include <openxr/openxr.h>

// In VR, keeps the game's sounds in place when the player turns their head; does nothing without DIRT2VR_HEAD_SOUND=1.
namespace vr {
bool EnableHeadSound();
// For every frame drawn: the head as the picture has it, relative to its straight ahead.
void HeadSoundPose(const XrQuaternionf& orientation);
}
