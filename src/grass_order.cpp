#include "grass_order.h"
#include "common.h"
#include "gfwl_compat.h"
#include <d3dcompiler.h>
#include <intrin.h>
#include <atomic>
#include <cstddef>
#include <cstring>

using Microsoft::WRL::ComPtr;
namespace vr {
namespace {
// The game's drawing of a view: one list of things after the other, in a fixed order. Walk (RVA 0x7f83c0) draws one list.
constexpr unsigned Colours=0x2934e0,Walk=0x7f83c0,Grass=0x2894a0;
constexpr unsigned Cards=0x2938b7; // The view's list +0xb8, where object_laser.fx stands: the packs' cards.
constexpr unsigned GrassTurn=0x293a3b,GrassLast=0x293b1a; // The grass comes in one of these two places, after the cards.
constexpr unsigned char ColoursCode[]{0x53,0x8b,0xdc,0x83,0xec,8,0x83,0xe4,0xf0,0x83,0xc4,4,0x55,0x8b,0x6b,4};
constexpr unsigned char WalkCode[]{0x83,0xec,0x24,0x55,0x56,0x8b,0x74,0x24,0x30,0x33,0xed,0x3b,0xf5};
constexpr unsigned char GrassCode[]{0x83,0xec,0x10,0x56,0x8b,0xf1,0x83,0xbe,0xe0,0,0,0,0,0x74,0x71};
constexpr unsigned char CardsCode[]{0x8b,0x82,0xb8,0,0,0,0x57,0x51,0x6a,0,0x50,0xe8,0xf9,0x4a,0x56,0};
constexpr unsigned char GrassTurnCode[]{0x80,0x7d,0xff,0,0x75,8,0x57,0x8b,0xce,0xe8,0x57,0x5a,0xff,0xff};
constexpr unsigned char GrassLastCode[]{0x57,0x8b,0xce,0xe8,0x7e,0x59,0xff,0xff};

using ColoursFn=void (__thiscall*)(void*,void*,void*);
using WalkFn=int (__cdecl*)(void*,void*,unsigned,void*,void*,unsigned,unsigned);
using GrassFn=void (__thiscall*)(void*,void*);
ColoursFn drawColours{};WalkFn walk{};GrassFn drawGrass{};
unsigned char* gameBase{};
std::atomic<int> cardSets{};

// The view being drawn, and whether its grass has had its turn already.
struct Drawing { void* view{};void* context{};bool grassDone{}; };
thread_local Drawing drawing;
thread_local bool ahead{};

void __fastcall ColoursOfView(void* view,void*,void* context,void* lists) {
    const auto outer=drawing;
    drawing=cardSets>0 ? Drawing{view,context,false} : Drawing{};
    drawColours(view,context,lists);
    drawing=outer;
}
int __cdecl WalkList(void* list,void* zero,unsigned mask,void* view,void* context,unsigned a,unsigned b) {
    if(drawing.view && !drawing.grassDone && _ReturnAddress()==gameBase+Cards+sizeof(CardsCode)) {
        drawing.grassDone=ahead=true;
        drawGrass(drawing.view,drawing.context);
        ahead=false;
    }
    return walk(list,zero,mask,view,context,a,b);
}
void __fastcall GrassOfView(void* view,void*,void* context) {
    if(!drawing.grassDone || drawing.view!=view)drawGrass(view,context);
}
bool GrassOrderCodeMatches(const unsigned char* base) {
    return !std::memcmp(base+Colours,ColoursCode,sizeof(ColoursCode)) && !std::memcmp(base+Walk,WalkCode,sizeof(WalkCode)) &&
           !std::memcmp(base+Grass,GrassCode,sizeof(GrassCode)) && !std::memcmp(base+Cards,CardsCode,sizeof(CardsCode)) &&
           !std::memcmp(base+GrassTurn,GrassTurnCode,sizeof(GrassTurnCode)) && !std::memcmp(base+GrassLast,GrassLastCode,sizeof(GrassLastCode));
}
template<class F> bool Hook(unsigned rva,void* to,F& original) {
    const auto entry=gameBase+rva;
    auto status=MH_CreateHook(entry,to,reinterpret_cast<void**>(&original));
    if(status==MH_OK) {
        status=EnableRecordedHook(entry);
        if(status!=MH_OK)MH_RemoveHook(entry);
    }
    if(status!=MH_OK)original=nullptr;
    Log("grass order: hook RVA=%#x status=%s",rva,MH_StatusToString(status));
    return status==MH_OK;
}

// Both of the game's grass shaders take the blade's picture from t0 and multiply its alpha by what is left at that distance.
constexpr char source[]=R"(
Texture2D blades : register(t0);
SamplerState filtered : register(s0);
void main(float4 position : SV_Position, float4 colour : COLOR0, centroid float3 at : TEXCOORD0) {
    clip(blades.Sample(filtered, at.xy).a * at.z - .5);
}
)";
struct Own {
    ComPtr<ID3D11Device> device;
    ComPtr<ID3D11PixelShader> pixel;
    ComPtr<ID3D11BlendState> blend;
    ComPtr<ID3D11DepthStencilState> from,depth; // `depth` is `from` with its writes on.
    HRESULT Make(ID3D11Device* now) {
        *this={};
        device=now;
        ComPtr<ID3DBlob> code,error;
        HRESULT hr=D3DCompile(source,std::strlen(source),nullptr,nullptr,nullptr,"main","ps_5_0",
            D3DCOMPILE_ENABLE_STRICTNESS|D3DCOMPILE_OPTIMIZATION_LEVEL3,0,&code,&error);
        if(SUCCEEDED(hr))hr=now->CreatePixelShader(code->GetBufferPointer(),code->GetBufferSize(),nullptr,&pixel);
        D3D11_BLEND_DESC none{}; // Writes no colour.
        none.RenderTarget[0].SrcBlend=none.RenderTarget[0].SrcBlendAlpha=D3D11_BLEND_ONE;
        none.RenderTarget[0].DestBlend=none.RenderTarget[0].DestBlendAlpha=D3D11_BLEND_ZERO;
        none.RenderTarget[0].BlendOp=none.RenderTarget[0].BlendOpAlpha=D3D11_BLEND_OP_ADD;
        if(SUCCEEDED(hr))hr=now->CreateBlendState(&none,&blend);
        if(FAILED(hr))pixel.Reset();
        Log("grass order: grass before the cards, depth shader hr=0x%08x",unsigned(hr));
        return hr;
    }
} own;
}

bool EnableGrassOrder() {
    if(drawColours)return true;
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    gameBase=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    if(!GrassOrderCodeMatches(gameBase)) {
        Log("grass order: unsupported code");
        return false;
    }
    // The first two change nothing until the third tells which view is drawn.
    return Hook(Grass,reinterpret_cast<void*>(GrassOfView),drawGrass) && Hook(Walk,reinterpret_cast<void*>(WalkList),walk) &&
           Hook(Colours,reinterpret_cast<void*>(ColoursOfView),drawColours);
}
void GrassOrderCards(int change) { cardSets+=change; }
bool GrassAhead() { return ahead; }

GrassDepth::GrassDepth(ID3D11DeviceContext* context):context_(context) {
    ComPtr<ID3D11Device> device;context->GetDevice(&device);
    if(own.device.Get()!=device.Get())own.Make(device.Get());
    context->OMGetDepthStencilState(&depth_,&stencil_);
    if(!own.pixel || !depth_)return;
    if(own.from!=depth_) {
        D3D11_DEPTH_STENCIL_DESC desc{};depth_->GetDesc(&desc);
        own.from=depth_;own.depth.Reset();
        desc.DepthWriteMask=D3D11_DEPTH_WRITE_MASK_ALL;desc.StencilEnable=FALSE;
        if(desc.DepthEnable)device->CreateDepthStencilState(&desc,&own.depth);
    }
    if(!own.depth)return;
    context->PSGetShader(&pixel_,nullptr,nullptr);
    context->OMGetBlendState(&blend_,factor_,&mask_);
    context->PSSetShader(own.pixel.Get(),nullptr,0);
    context->OMSetBlendState(own.blend.Get(),factor_,mask_);
    context->OMSetDepthStencilState(own.depth.Get(),stencil_);
    ready_=true;
}
GrassDepth::~GrassDepth() {
    if(!ready_)return;
    context_->PSSetShader(pixel_.Get(),nullptr,0);
    context_->OMSetBlendState(blend_.Get(),factor_,mask_);
    context_->OMSetDepthStencilState(depth_.Get(),stencil_);
}
}
