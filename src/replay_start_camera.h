#pragma once
namespace vr {
// VR with 3D chase replays: replays start in the chase view (the car's first replay camera)
// instead of the cinematic cameras, which stay flat in VR.
bool EnableReplayStartCamera();
}
