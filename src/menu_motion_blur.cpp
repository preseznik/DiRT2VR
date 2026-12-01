#include "menu_motion_blur.h"
#include "common.h"
using Microsoft::WRL::ComPtr;
namespace vr {
// Native frontend final pass (grid VS 051e97f9f805ee40) blurs along a velocity
// input (sampler1), decoded as 2*sample-1 and scaled by motionBlurLength.
// The game derives velocity from the previously rendered camera, which in a
// headset frame is the other eye, so every pixel smears sideways. Bind a still
// velocity for this draw only; the twitch offset and colour grading are unchanged.
// The game picks a version of the pass by its inputs: 56a138db8eaa2db3 is the 3D menus'
// usual one. While heat haze is on screen (the paddock's fire barrels and barbecues, drawn
// in VR with Particles on), it uses a version that reads a warp map in t0 and the velocity
// in t1 (ProJict e7dd0ff5). Every version that blurs along the velocity is listed.
int MenuMotionBlur::VelocitySlot(uint64_t pixel) {
    switch(pixel) {
    case 0x56a138db8eaa2db3ull: case 0xebcfebb2dac45981ull: case 0x16b7042739930941ull:
    case 0x54d925a96d7f9e8bull: case 0x39d47812cd17d53eull: case 0xc7bb03fa2219c84eull: return 0;
    case 0xbc6f19584ec5dca8ull: case 0xea3b2d7852a838abull: case 0x70916f77527e20cdull: return 1;
    default: return -1;
    }
}
bool MenuMotionBlur::Draw(ID3D11DeviceContext* context,uint64_t vertex,uint64_t pixel,const std::function<void()>& draw) {
    const int slot=VelocitySlot(pixel);
    if(vertex!=0x051e97f9f805ee40ull || slot<0 || context->GetType()!=D3D11_DEVICE_CONTEXT_IMMEDIATE)return false;
    ComPtr<ID3D11ShaderResourceView> velocity;context->PSGetShaderResources(UINT(slot),1,&velocity);
    if(!velocity)return false;
    ComPtr<ID3D11Device> device;context->GetDevice(&device);
    if(device_.Get()!=device.Get()){device_=device;still_.Reset();attempted_=false;}
    if(!attempted_) {
        attempted_=true;
        const uint16_t texel[2]{0x3800,0x3800}; // Exactly 0.5 in half floats: no motion.
        D3D11_TEXTURE2D_DESC desc{};desc.Width=desc.Height=desc.MipLevels=desc.ArraySize=1;
        desc.Format=DXGI_FORMAT_R16G16_FLOAT;desc.SampleDesc.Count=1;
        desc.Usage=D3D11_USAGE_IMMUTABLE;desc.BindFlags=D3D11_BIND_SHADER_RESOURCE;
        D3D11_SUBRESOURCE_DATA data{texel,sizeof(texel),0};
        ComPtr<ID3D11Texture2D> texture;
        auto hr=device->CreateTexture2D(&desc,&data,&texture);
        if(SUCCEEDED(hr))hr=device->CreateShaderResourceView(texture.Get(),nullptr,&still_);
        if(FAILED(hr)){still_.Reset();Log("VR menu motion blur correction unavailable hr=%08x",unsigned(hr));}
        else Log("VR menu motion blur correction initialized");
    }
    if(!still_)return false;
    struct Restore {
        ID3D11DeviceContext* context;
        UINT slot;
        ID3D11ShaderResourceView* view;
        ~Restore(){context->PSSetShaderResources(slot,1,&view);}
    } restore{context,UINT(slot),velocity.Get()};
    auto still=still_.Get();context->PSSetShaderResources(UINT(slot),1,&still);
    draw();return true;
}
}
