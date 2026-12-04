#pragma once
namespace vr {
// VR replays with 3D chase replays and 3D trackside replays on: the cinematic (trackside) shots
// become places to stand (see trackside_view.h) and are drawn in 3D like the chase views.
bool TracksideRequested();
// For the replay camera export (chase_camera.cpp): the trackside view for this export, or null.
float* TracksideExport(void* owner,const float* native);
// Whether the render cameras are a trackside view this module exported.
bool MatchingTracksideCamera(const float* a,const float* b);
}
