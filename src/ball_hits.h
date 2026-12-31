#pragma once
#include "swinging_ball.h"

// The wrecking balls that push cars. Every player's game moves its own car, so each works out the pushes for itself; the
// balls hang in the same place at the same moment in all of them (DIRT2VR_SCENERY_EPOCH, scenery_motion.h).
namespace vr {
// Without it the balls swing through the cars, and no crash in the warm-up arena counts (ramming.h).
bool EnableBallHits();
// A ball is there from the moment its mesh is loaded until that is released.
void AddBall(const void* owner,const SwingingBall& ball);
void RemoveBall(const void* owner);
struct BallHit { Vec3 place{};double speed{}; };
// The latest hit, if there has been one since `seen`, which it moves on.
bool NewBallHit(unsigned& seen,BallHit& hit);
}
