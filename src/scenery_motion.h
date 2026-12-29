#pragma once
#include "grass_order.h"
#include <d3d11.h>

// Moving scenery on external tracks: wind-turbine rotors that turn, a train that follows its railway and
// smoke that faces the player. Stock DiRT 2 cannot animate track meshes, so the pack builder writes each moving part as its
// own world-space mesh whose first vertices carry a marker and the part's motion (never indexed, so
// never drawn). When the game creates such a vertex buffer it is registered here; for the draws that
// use it, the object shader's cb0 `model` (offset 0, row vectors) becomes L * model, where L is the
// part's world-space motion since load, and `prevModel` (offset 256, velocity passes) likewise.
//
// Marker, in the float3 positions of the first vertices (stride bytes apart):
//   v0 = (kMarker, stride, kind)
//   kind 1, rotor:      v1 = hub (m), v2 = unit axis, v3 = (rpm, 0, 0)
//   kind 2, train part: v1 = (motion, distance at load cm, wheelbase cm), v2 = part position (cm, x along,
//                       y right, z up), v3 = (radius cm, speed cm/s, 0), v4 = (railway points, 0, 0),
//                       then that many railway points (Unreal cm, closed loop) when this mesh carries them.
//   motion: 0 car body, 1 fixed part, 2 wheel, 3 side rod, 4 bogie.
//   kind 3, cards:      smoke, fire and the like, drawn by object_laser.fx with vertices of our own (scenery_cards.h)
//                       and the shader's own movement of the picture (speedU, speedV) switched off.
//   kind 4, wrecking ball: v1 = what it hangs from (m), v2 = unit axis it swings about, v3 = (degrees to each side,
//                       seconds there and back, where in its swing it starts 0-1), v4 = the ball's centre at rest (m),
//                       v5 = (its radius m, 1 when it pushes cars, 0). The mesh hangs at rest and has no collision of
//                       its own: ball_hits.cpp gives the push.
// The clock starts with the first moving part, or at DIRT2VR_SCENERY_EPOCH where several players have to see the same.
namespace vr {
constexpr float kSceneryMotionMarker=-987654.25f;
// Device and context hooks for desktop sessions, where the trace hooks are not installed; in headset
// sessions trace.cpp forwards its Map/Unmap/DrawIndexed hooks here instead.
void AttachSceneryMotion(ID3D11Device* device,ID3D11DeviceContext* context,bool ownDrawHooks);
// The clock every moving part goes by, in seconds; negative while there is no moving part.
double SceneryMotionSeconds();
// A frame is done. Until the next one all scenery stands still, so both eyes see the same moment.
void SceneryMotionPresented();
// Observers for the trace hooks (headset sessions).
void SceneryMotionMapped(ID3D11Resource* resource,D3D11_MAP mode,const D3D11_MAPPED_SUBRESOURCE* mapped);
void SceneryMotionUnmapped(ID3D11Resource* resource);
// What the game had bound where a moved draw takes something of its own.
struct SceneryMotionBound { ID3D11Buffer* constants{};ID3D11Buffer* vertices{};UINT stride{},offset{}; };
bool SceneryMotionPrepare(ID3D11DeviceContext* context,SceneryMotionBound& game);
void SceneryMotionRestore(ID3D11DeviceContext* context,SceneryMotionBound& game);
// Draws the indexed call with moved scenery when its vertex buffer is a registered moving part, and the grass with
// its depths when it comes before cards; returns false (nothing drawn) otherwise. `draw` issues the original call.
template<class Draw> bool SceneryMotionDraw(ID3D11DeviceContext* context,Draw&& draw) {
    if(GrassAhead()) {
        draw();
        if(const GrassDepth depth{context})draw();
        return true;
    }
    SceneryMotionBound game;
    if(!SceneryMotionPrepare(context,game))return false;
    draw();
    SceneryMotionRestore(context,game);
    return true;
}
}
