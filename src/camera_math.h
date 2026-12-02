#pragma once
#include <openxr/openxr.h>
#include <array>

namespace vr {
XrPosef CenterPose(const std::array<XrView,2>& views);
// Recenter position and yaw only; previous must be a yaw-only reference (identity initially).
XrPosef RecenterPose(const XrPosef& center,const XrPosef& previous);
XrPosef RelativePose(const XrPosef& reference,const XrPosef& eye);
XrPosef ScreenPose(const XrPosef& reference,float distance);
// Clip-space corners (top-left, top-right, bottom-left, bottom-right) of a quad of this size at
// pose, as the eye sees it; D3D depth from nearPlane to farPlane metres.
std::array<XrVector4f,4> QuadClipCorners(const XrView& eye,const XrPosef& pose,XrExtent2Df size,float nearPlane=.05f,float farPlane=100.f);
// Translate in the pose's local axes (e.g. a simulated eye on a turned head).
XrPosef OffsetPose(const XrPosef& pose,XrVector3f localOffset);
// Conservative prototype filter, not a complete game-state/camera-type API.
bool CockpitCameraCandidate(const float* cameraA,const float* cameraB,float nearPlane=.075f);
// Only the verified XYZ basis/position fields in the 0x70-byte record change.
void ApplyEyePose(float* camera,const XrPosef& pose,float unitsPerMetre);
// Preserve this engine's depth convention; replace its angular projection.
void ApplyFov(float* projection,const XrFovf& fov);
void MultiplyMatrices(const float* a,const float* b,float* result);
// World-to-clip box preserving the native scenery extent for every head direction.
bool VisibilityBox(const float* cameraA,const float* cameraB,float* matrix,const float* originalFrustum=nullptr);
// The same box around a native perspective volume's eye, sized by its own far
// distance, for a pass that builds its frustum without a camera record.
bool FrustumEyeBox(const float* originalFrustum,float* matrix);
}
