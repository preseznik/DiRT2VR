#pragma once
#include <windows.h>
#include <xinput.h>
namespace vr {
// The launcher's Controls -> Driving -> Controller rumble (DIRT2VR_RUMBLE, DIRT2VR_RUMBLE_FX).
bool RumbleRequested();
// The import hooks on the game's XInputSetState and, for engine and braking rumble, its sendto
// and the controller input watch. Call once the game's imports are resolved.
bool EnableRumble();
// The XInputGetState detour (seat_input.cpp) reports each controller read here.
void RumbleObserveInput(unsigned slot,const XINPUT_GAMEPAD& pad);
}
