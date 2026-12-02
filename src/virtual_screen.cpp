#include "virtual_screen.h"
#include "graphics_diagnostics.h"
#include <d3dcompiler.h>
#include <cfloat>
#include <cstring>
using Microsoft::WRL::ComPtr;

static_assert(sizeof(std::array<XrVector4f,4>)==64,"four float4 corners");

bool VirtualScreen::Initialize(ID3D11Device* device) {
    *this=VirtualScreen{};
    ComPtr<ID3D11Device1> device1; ComPtr<ID3D11DeviceContext> context; device->GetImmediateContext(&context);
    if(vr::graphics::Failed(device->QueryInterface(IID_PPV_ARGS(&device1)),device,"virtual screen D3D11.1 device") ||
       vr::graphics::Failed(context.As(&context_),device,"virtual screen D3D11.1 context")) return false;
    auto level=device->GetFeatureLevel();
    if(vr::graphics::Failed(device1->CreateDeviceContextState(0,&level,1,D3D11_SDK_VERSION,__uuidof(ID3D11Device),nullptr,&state_),device,"virtual screen context state")) return false;
    // Perspective-correct UVs from the clip-space corners; the last pixel inside the border fades
    // to black, a soft edge instead of stair steps. The sRGB view filters in linear light.
    const char* shader=R"(
cbuffer Quad:register(b0) { float4 corner[4]; };
Texture2D image:register(t0); SamplerState filtered:register(s0);
struct V { float4 position:SV_Position; float2 uv:TEXCOORD; };
V vs(uint id:SV_VertexID) { V v; v.uv=float2(id&1,id>>1); v.position=corner[id]; return v; }
float4 ps(V v):SV_Target {
    float2 edge=min(v.uv,1-v.uv)/max(fwidth(v.uv),1e-6);
    return float4(image.Sample(filtered,v.uv).rgb*saturate(min(edge.x,edge.y)),1);
})";
    ComPtr<ID3DBlob> vertex,pixel,error;
    if(FAILED(D3DCompile(shader,std::strlen(shader),nullptr,nullptr,nullptr,"vs","vs_5_0",0,0,&vertex,&error)) ||
       FAILED(D3DCompile(shader,std::strlen(shader),nullptr,nullptr,nullptr,"ps","ps_5_0",0,0,&pixel,&error))) return false;
    if(vr::graphics::Failed(device->CreateVertexShader(vertex->GetBufferPointer(),vertex->GetBufferSize(),nullptr,&vs_),device,"virtual screen vertex shader") ||
       vr::graphics::Failed(device->CreatePixelShader(pixel->GetBufferPointer(),pixel->GetBufferSize(),nullptr,&ps_),device,"virtual screen pixel shader")) return false;
    D3D11_SAMPLER_DESC sample{}; sample.Filter=D3D11_FILTER_ANISOTROPIC; sample.MaxAnisotropy=8;
    sample.AddressU=sample.AddressV=sample.AddressW=D3D11_TEXTURE_ADDRESS_CLAMP; sample.ComparisonFunc=D3D11_COMPARISON_NEVER; sample.MaxLOD=FLT_MAX;
    D3D11_RASTERIZER_DESC raster{}; raster.FillMode=D3D11_FILL_SOLID; raster.CullMode=D3D11_CULL_NONE; raster.DepthClipEnable=TRUE;
    D3D11_DEPTH_STENCIL_DESC depth{}; depth.DepthFunc=D3D11_COMPARISON_ALWAYS;
    D3D11_BUFFER_DESC buffer{}; buffer.ByteWidth=64; buffer.Usage=D3D11_USAGE_DEFAULT; buffer.BindFlags=D3D11_BIND_CONSTANT_BUFFER;
    if(vr::graphics::Failed(device->CreateSamplerState(&sample,&sampler_),device,"virtual screen sampler") ||
       vr::graphics::Failed(device->CreateRasterizerState(&raster,&raster_),device,"virtual screen raster state") ||
       vr::graphics::Failed(device->CreateDepthStencilState(&depth,&depth_),device,"virtual screen depth state") ||
       vr::graphics::Failed(device->CreateBuffer(&buffer,nullptr,&corners_),device,"virtual screen corners")) return false;
    device_=device; return true;
}
bool VirtualScreen::Update(ID3D11Texture2D* source) {
    if(!source || failed_) return false;
    ComPtr<ID3D11Device> device; source->GetDevice(&device);
    if(device_!=device && !Initialize(device.Get())) { failed_=true; return false; }
    D3D11_TEXTURE2D_DESC desc{}; source->GetDesc(&desc);
    DXGI_FORMAT typeless,srgb;
    switch(desc.Format) {
    case DXGI_FORMAT_R8G8B8A8_UNORM: case DXGI_FORMAT_R8G8B8A8_UNORM_SRGB: typeless=DXGI_FORMAT_R8G8B8A8_TYPELESS; srgb=DXGI_FORMAT_R8G8B8A8_UNORM_SRGB; break;
    case DXGI_FORMAT_B8G8R8A8_UNORM: case DXGI_FORMAT_B8G8R8A8_UNORM_SRGB: typeless=DXGI_FORMAT_B8G8R8A8_TYPELESS; srgb=DXGI_FORMAT_B8G8R8A8_UNORM_SRGB; break;
    default: return false;
    }
    if(desc.ArraySize!=1 || desc.MipLevels!=1 || !desc.Width || !desc.Height) return false;
    if(!image_ || width_!=desc.Width || height_!=desc.Height || format_!=srgb) {
        image_.Reset(); view_.Reset();
        UINT support{};
        if(FAILED(device_->CheckFormatSupport(srgb,&support)) || !(support&D3D11_FORMAT_SUPPORT_MIP_AUTOGEN)) return false;
        vr::graphics::Allocation allocation("virtual screen image");
        D3D11_TEXTURE2D_DESC create{}; create.Width=desc.Width; create.Height=desc.Height; create.ArraySize=1; create.Format=typeless;
        create.SampleDesc={1,0}; create.Usage=D3D11_USAGE_DEFAULT; create.BindFlags=D3D11_BIND_SHADER_RESOURCE|D3D11_BIND_RENDER_TARGET;
        create.MiscFlags=D3D11_RESOURCE_MISC_GENERATE_MIPS; // MipLevels 0: the full chain.
        D3D11_SHADER_RESOURCE_VIEW_DESC srv{}; srv.Format=srgb; srv.ViewDimension=D3D11_SRV_DIMENSION_TEXTURE2D; srv.Texture2D.MipLevels=~0u;
        if(vr::graphics::Failed(device_->CreateTexture2D(&create,nullptr,&image_),device_.Get(),"virtual screen image",&create) ||
           vr::graphics::Failed(device_->CreateShaderResourceView(image_.Get(),&srv,&view_),device_.Get(),"virtual screen image view",&create)) {
            image_.Reset(); view_.Reset(); return false;
        }
        width_=desc.Width; height_=desc.Height; format_=srgb;
    }
    ComPtr<ID3DDeviceContextState> previous;
    context_->SwapDeviceContextState(state_.Get(),&previous);
    if(desc.SampleDesc.Count>1) context_->ResolveSubresource(image_.Get(),0,source,0,desc.Format);
    else context_->CopySubresourceRegion(image_.Get(),0,0,0,0,source,0,nullptr);
    context_->GenerateMips(view_.Get());
    context_->SwapDeviceContextState(previous.Get(),nullptr);
    return true;
}
bool VirtualScreen::Draw(ID3D11RenderTargetView* target,unsigned width,unsigned height,const std::array<XrVector4f,4>& corners) {
    if(!view_ || !target || !width || !height) return false;
    ComPtr<ID3DDeviceContextState> previous;
    context_->SwapDeviceContextState(state_.Get(),&previous);
    const float black[4]{0,0,0,1}; context_->ClearRenderTargetView(target,black);
    context_->UpdateSubresource(corners_.Get(),0,nullptr,corners.data(),0,0);
    context_->OMSetRenderTargets(1,&target,nullptr); context_->OMSetDepthStencilState(depth_.Get(),0);
    context_->OMSetBlendState(nullptr,nullptr,0xffffffff);
    const D3D11_VIEWPORT viewport{0,0,static_cast<float>(width),static_cast<float>(height),0,1};
    context_->RSSetViewports(1,&viewport); context_->RSSetState(raster_.Get());
    context_->IASetInputLayout(nullptr); context_->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
    auto buffer=corners_.Get(); auto view=view_.Get(); auto sampler=sampler_.Get();
    context_->VSSetShader(vs_.Get(),nullptr,0); context_->VSSetConstantBuffers(0,1,&buffer);
    context_->PSSetShader(ps_.Get(),nullptr,0); context_->PSSetShaderResources(0,1,&view); context_->PSSetSamplers(0,1,&sampler);
    context_->Draw(4,0);
    context_->OMSetRenderTargets(0,nullptr,nullptr);
    view=nullptr; context_->PSSetShaderResources(0,1,&view);
    context_->SwapDeviceContextState(previous.Get(),nullptr);
    return true;
}
