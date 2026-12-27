#pragma once
#include <d3d11.h>
#include <wrl/client.h>

// Smoke, fire and far scenery of a track pack (scenery_cards.h) and the game's grass. The game draws the grass after them, and
// from the depths alone it cannot tell that smoke stands before a meadow: the meadow was painted over the smoke. While such cards
// are loaded the grass is drawn just before them instead, and writes its depth, so that it still hides what is behind it.
namespace vr {
bool EnableGrassOrder();
// Cards loaded and released again; without any the game keeps its own order.
void GrassOrderCards(int change);
// True for the thread that draws the grass ahead of its turn.
bool GrassAhead();
// Sets up the depths of the grass that has just been drawn, for the same draw once more. What the game had bound comes back after it.
class GrassDepth {
public:
    explicit GrassDepth(ID3D11DeviceContext* context);
    ~GrassDepth();
    GrassDepth(const GrassDepth&)=delete;
    GrassDepth& operator=(const GrassDepth&)=delete;
    explicit operator bool() const { return ready_; }
private:
    ID3D11DeviceContext* context_{};
    bool ready_{};
    Microsoft::WRL::ComPtr<ID3D11PixelShader> pixel_;
    Microsoft::WRL::ComPtr<ID3D11BlendState> blend_;
    Microsoft::WRL::ComPtr<ID3D11DepthStencilState> depth_;
    float factor_[4]{};
    UINT mask_{},stencil_{};
};
}
