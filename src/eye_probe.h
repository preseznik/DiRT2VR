#pragma once
// Lab diagnostic, only in the launcher's --diagnostic-capture sessions (the caller checks): every 15th frame copies one pixel row of each
// finished eye image and reads it back a few frames later without waiting on the GPU, and logs when an eye's
// picture goes black and when it comes back (a headset picture lost with VR particles, ProJict fdb66f62).
#include <d3d11.h>
#include <wrl/client.h>
#include <windows.h>
#include <array>
#include <cstdint>
#include <filesystem>
#include <fstream>
#include "common.h"

namespace vr {
class EyeProbe {
    struct Slot { Microsoft::WRL::ComPtr<ID3D11Texture2D> row; uint64_t frame{}; bool pending{}; };
    std::array<std::array<Slot,4>,2> slots_{};
    std::array<int,2> black_{-1,-1};
    unsigned requests_{};
    Microsoft::WRL::ComPtr<ID3D11Device> device_;
    D3D11_TEXTURE2D_DESC source_{};
    void Read(ID3D11DeviceContext* context,unsigned eye,Slot& slot) {
        D3D11_MAPPED_SUBRESOURCE mapped{};
        if(FAILED(context->Map(slot.row.Get(),0,D3D11_MAP_READ,D3D11_MAP_FLAG_DO_NOT_WAIT,&mapped))) return;
        const auto* p=static_cast<const unsigned char*>(mapped.pData);
        unsigned peak{}; uint64_t sum{};
        for(UINT x=0;x<source_.Width;++x) {
            const unsigned char* c=p+x*4;
            const unsigned v=c[0]>c[1]?(c[0]>c[2]?c[0]:c[2]):(c[1]>c[2]?c[1]:c[2]);
            sum+=v; if(v>peak) peak=v;
        }
        context->Unmap(slot.row.Get(),0);
        slot.pending=false;
        const double mean=source_.Width?double(sum)/source_.Width:0;
        const int black=peak<=6?1:0;
        if(black!=black_[eye] || slot.frame%900==0)
            Log("eye probe eye=%u frame=%llu %s mean=%.1f peak=%u",eye+1,static_cast<unsigned long long>(slot.frame),
                black?"BLACK":(black_[eye]==1?"recovered":"picture"),mean,peak);
        // With a capture-on-black file in the logs folder, the first two times an eye goes black ask for the usual
        // capture (eye images, draw lists and the pipeline trace of that frame), as a capture.request file would.
        // Without it, lab scripts keep all their captures.
        std::error_code missing;
        if(black && black_[eye]!=1 && requests_<2 && std::filesystem::exists(Output().parent_path()/"capture-on-black",missing)) {
            std::ofstream(Output()/"capture.request") << "cockpit";
            ++requests_;
            Log("eye probe requested capture %u after a black eye",requests_);
        }
        black_[eye]=black;
    }
public:
    void Sample(ID3D11Texture2D* image,unsigned eye,uint64_t frame) {
        if(!LoggingEnabled() || !image || eye>1) return;
        D3D11_TEXTURE2D_DESC desc{}; image->GetDesc(&desc);
        if(desc.SampleDesc.Count!=1 || desc.Height<4 || (desc.Format!=DXGI_FORMAT_R8G8B8A8_UNORM &&
           desc.Format!=DXGI_FORMAT_R8G8B8A8_UNORM_SRGB && desc.Format!=DXGI_FORMAT_B8G8R8A8_UNORM)) return;
        Microsoft::WRL::ComPtr<ID3D11Device> device; image->GetDevice(&device);
        Microsoft::WRL::ComPtr<ID3D11DeviceContext> context; device->GetImmediateContext(&context);
        if(device!=device_ || desc.Width!=source_.Width || desc.Height!=source_.Height || desc.Format!=source_.Format) {
            slots_={}; device_=device; source_=desc;
        }
        for(auto& slot:slots_[eye]) if(slot.pending) Read(context.Get(),eye,slot);
        if(frame%15) return;
        auto& slot=slots_[eye][(frame/15)%slots_[eye].size()];
        if(slot.pending) return;
        if(!slot.row) {
            D3D11_TEXTURE2D_DESC row{}; row.Width=desc.Width; row.Height=1; row.MipLevels=1; row.ArraySize=1;
            row.Format=desc.Format; row.SampleDesc={1,0}; row.Usage=D3D11_USAGE_STAGING; row.CPUAccessFlags=D3D11_CPU_ACCESS_READ;
            if(FAILED(device->CreateTexture2D(&row,nullptr,&slot.row))) return;
        }
        // A row through the windscreen and the scenery ahead, above the dashboard.
        const UINT y=desc.Height*35/100;
        const D3D11_BOX box{0,y,0,desc.Width,y+1,1};
        context->CopySubresourceRegion(slot.row.Get(),0,0,0,0,image,0,&box);
        slot.frame=frame; slot.pending=true;
    }
};
}
