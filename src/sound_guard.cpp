// When cars collide, a part that comes loose can get "not a number" for its place. Its sound then passes the game's check for
// sounds too far away to be heard, and goes to the audio library at full loudness but without a direction. From there on the
// library gives out no sound at all, of anything, until that one ends: for a dangling part at the end of the race. A saved
// replay keeps the sounds as the race made them, so it falls silent at the same moment.
//
// Such a sound is put out of earshot just before the game works out its loudness. The game then treats it like any other far
// away, and the rest plays on. How this was found: docs/sound-guard.md.
#include "sound_guard.h"
#include "common.h"
#include "gfwl_compat.h"
#include <algorithm>
#include <cmath>
#include <cstring>

namespace vr {
namespace {
// Each playing sound passes here once a frame, after its place was worked out and before anything of it goes to the library.
constexpr unsigned Loudness=0xbff1e0,Call=0xc02133,TooFar=0xbff3e6;
constexpr unsigned char LoudnessCode[]{0x55,0x8b,0xec,0x83,0xe4,0xf0,0x83,0xec,0x2c,0x56,0x8b,0xf1,0x8b,0x86,0x84,0,0,0,0x80,0x78,0x20,0};
constexpr unsigned char CallCode[]{0x8b,0x8e,0x84,0,0,0,0x80,0x79,0x20,0,0x75,7,0x8b,0xce,0xe8,0x0a,0xd5,0xff,0xff,
    0x8b,0xce,0xe8,0xb3,0xb2,0xff,0xff,0x8b,0xce,0xe8,0x8c,0xd0,0xff,0xff};
constexpr unsigned char TooFarCode[]{0x0f,0x2f,0x46,0x64,0xf3,0x0f,0x11,0x86,0xe0,0,0,0,0x72,0x25};

using LoudnessFn=void (__thiscall*)(unsigned char* voice);
LoudnessFn original{};

void Report() {
    static ULONGLONG reported{};static unsigned frames{};
    frames++;
    const auto now=GetTickCount64();
    if(!LoggingEnabled() || (reported && now-reported<5000))return;
    reported=now;
    Log("sound guard: sounds without a valid place left out, %u times since the last line",frames);
    frames=0;
}

void __fastcall Guard(unsigned char* voice,void*) {
    const auto at=[&](unsigned offset) { return reinterpret_cast<float*>(voice+offset); };
    const auto valid=[](const float* v) { return std::all_of(v,v+4,[](float f) { return std::isfinite(f); }); };
    const auto group=*reinterpret_cast<unsigned char**>(voice+0x84);
    if(!group[0x20]) {  // music, co-driver and HUD have no place
        const auto place=at(0xb0),speed=at(0xd0);  // as the listener has them
        if(!valid(place) || !std::isfinite(*at(0x1c)) || !std::isfinite(*at(0x20))) {  // its own loudness and pitch
            constexpr float away[4]{0,0,-1e6f,0};  // m
            std::copy_n(away,4,place);
            Report();
        }
        if(!valid(speed))std::fill_n(speed,4,0.f);  // for the pitch; also in the frame after a place was not valid
    }
    original(voice);
}

bool GuardCodeMatches(const unsigned char* image) {
    const auto same=[&](unsigned rva,const auto& code) { return !std::memcmp(image+rva,code,sizeof code); };
    return same(Loudness,LoudnessCode) && same(Call,CallCode) && same(TooFar,TooFarCode);
}
}

bool EnableSoundGuard() {
    if(original)return true;
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    const auto image=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    if(!GuardCodeMatches(image)) { Log("sound guard: unsupported code");return false; }
    auto status=MH_Initialize();
    if(status!=MH_OK && status!=MH_ERROR_ALREADY_INITIALIZED)return false;
    const auto entry=image+Loudness;
    status=MH_CreateHook(entry,reinterpret_cast<void*>(Guard),reinterpret_cast<void**>(&original));
    if(status==MH_OK) {
        status=EnableRecordedHook(entry);
        if(status!=MH_OK)MH_RemoveHook(entry);
    }
    if(status!=MH_OK)original=nullptr;
    Log("sound guard: hook RVA=%#x status=%s",Loudness,MH_StatusToString(status));
    return status==MH_OK;
}
}
