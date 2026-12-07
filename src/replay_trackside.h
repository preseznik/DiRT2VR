#pragma once
namespace vr {
// VR replays with 3D chase replays and 3D cinematic replays on: the trackside shots become places
// to stand (see trackside_view.h), the cameras on the car ride along, and both are drawn in 3D like
// the chase views. The hood, bumper and driver views ride along with 3D chase replays alone.
bool TracksideRequested();
// For the replay camera export (chase_camera.cpp): the 3D view for this export, or null.
float* TracksideExport(void* owner,const float* native);
// Whether the render cameras are a view this module exported.
bool MatchingTracksideCamera(const float* a,const float* b);
}
