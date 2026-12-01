#pragma once
#include <d3d11.h>
#include <wrl/client.h>
#include <cstdint>
#include <functional>

namespace vr {
class MenuMotionBlur {
    Microsoft::WRL::ComPtr<ID3D11Device> device_;
    Microsoft::WRL::ComPtr<ID3D11ShaderResourceView> still_;
    bool attempted_{};
public:
    // The texture slot holding the velocity in a version of the native final pass that applies
    // motion blur, or -1 for every other pixel shader.
    static int VelocitySlot(uint64_t pixel);
    bool Draw(ID3D11DeviceContext* context,uint64_t vertex,uint64_t pixel,const std::function<void()>& draw);
};
}
