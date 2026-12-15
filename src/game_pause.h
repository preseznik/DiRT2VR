#pragma once
namespace vr {
bool EnablePauseObserver();
bool GamePaused();
// The seat panel pauses simulation only. The game's own pause menu still controls GamePaused().
bool EnableSeatPause();
void RequestSeatPause(bool open);
bool SeatPauseActive();
// Change only pause presentation; native StatePause continues to own simulation.
bool PhotoWorldVisible(bool visible);
}
