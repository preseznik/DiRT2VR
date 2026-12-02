#pragma once
#include <d3d11_1.h>
#include <wrl/client.h>
#include <openxr/openxr.h>
#include <array>

// The flat virtual screen drawn into each eye image, like the 3D scene (ProJict b3565ce9),
// instead of the runtime's quad layer. The game image gets mipmaps, so the panel stays
// filtered at its size and from any angle. Preserves the game's immediate-context state.
class VirtualScreen {
public:
    // Once per frame, before Draw: the game's finished image (RGBA/BGRA, any sample count).
    bool Update(ID3D11Texture2D* source);
    // A black eye image with the screen's quad at these clip-space corners (vr::QuadClipCorners).
    bool Draw(ID3D11RenderTargetView* target,unsigned width,unsigned height,const std::array<XrVector4f,4>& corners);
private:
    bool Initialize(ID3D11Device* device);
    Microsoft::WRL::ComPtr<ID3D11Device> device_;
    Microsoft::WRL::ComPtr<ID3D11DeviceContext1> context_;
    Microsoft::WRL::ComPtr<ID3DDeviceContextState> state_;
    Microsoft::WRL::ComPtr<ID3D11VertexShader> vs_;
    Microsoft::WRL::ComPtr<ID3D11PixelShader> ps_;
    Microsoft::WRL::ComPtr<ID3D11SamplerState> sampler_;
    Microsoft::WRL::ComPtr<ID3D11RasterizerState> raster_;
    Microsoft::WRL::ComPtr<ID3D11DepthStencilState> depth_;
    Microsoft::WRL::ComPtr<ID3D11Buffer> corners_;
    Microsoft::WRL::ComPtr<ID3D11Texture2D> image_;
    Microsoft::WRL::ComPtr<ID3D11ShaderResourceView> view_;
    UINT width_{},height_{};
    DXGI_FORMAT format_{};
    bool failed_{};
};
