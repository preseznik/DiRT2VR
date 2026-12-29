// A track pack's own sounds: loops that stand still or go round with the moving scenery, and timed ones in step
// with the moving effects. The launcher lists them in DIRT2VR_PACK_SOUNDS (pack_sound_list.h); without it nothing
// is hooked and the game's audio stays as it is.
//
// The game's own audio engine plays them, from memory and at a place in the world, as the game itself plays a few
// of its sounds. So the effects volume, the quieter cockpit, silence in menus and pauses, a lost focus, distance,
// Doppler and surround are the game's. All calls are made from the engine's update, once a frame, before the game's
// own part of it. The sounds have the lowest priority: they never take a voice from the game, and one the game takes
// starts again later. How this was found, and the other ways: docs/pack-sounds.md.
#include "pack_sounds.h"
#include "pack_sound_list.h"
#include "scenery_motion.h"
#include "ball_hits.h"
#include "common.h"
#include "gfwl_compat.h"
#include <algorithm>
#include <cstddef>
#include <cstring>
#include <map>

namespace vr {
namespace {
// A playing sound, as the engine lays it out; only what is used here.
struct Voice {
    void** methods;           // the third one stops it
    char a[0x18];
    float volume;             // dB
    char b[0x10];
    float position[4];
    float velocity[4];        // m/s, for the Doppler shift; w 0 marks it as set
    int state;                // 0 new, 1 playing, 4 stopped, 5 over
    char c[0xc];
    float nearest,reach;      // m
    char d[8];
    float lowFrequency;       // dB sent to the subwoofer
    char e[0x14];
    bool distancesChanged;
    char f[0x57];
    float distance;           // m, as the engine last had it
    char g[4];
    float loudness;           // dB, with the group's volume and the distance
};
static_assert(offsetof(Voice,volume)==0x1c && offsetof(Voice,position)==0x30 && offsetof(Voice,velocity)==0x40 &&
    offsetof(Voice,state)==0x50 && offsetof(Voice,nearest)==0x60 && offsetof(Voice,lowFrequency)==0x70 &&
    offsetof(Voice,distancesChanged)==0x88 && offsetof(Voice,distance)==0xe0 && offsetof(Voice,loudness)==0xe8);

using UpdateFn=int (__thiscall*)(void* audio,const double* elapsed);
// Leaves the new voice in *owner, and writes 0 there when it ends or the game takes it.
using StartFn=void (__cdecl*)(Voice** owner,const void* samples,unsigned bytes,int format,unsigned flags,const char* name,int priority,void* group);
using StopFn=void (__thiscall*)(Voice*);

struct Player {
    PackSound sound;
    const char* samples{};
    std::string name;
    Voice* voice{};
    ULONGLONG again{};        // a loop that did not start, or was taken, waits until then
    double distance{};        // m from the camera
};
unsigned char* image{};
UpdateFn original{};
StartFn start{};
std::map<std::wstring,std::vector<char>> files;
std::vector<Player> players;  // never resized once playing: the engine keeps the address of `voice`
bool failed{};

template<class T> T Field(const void* object,unsigned offset) {
    T value{};
    std::memcpy(&value,static_cast<const unsigned char*>(object)+offset,sizeof value);
    return value;
}

// The sound group of collisions in the world: on the effects slider, heard in races and replays only.
void* Group(const unsigned char* audio) {
    constexpr int kWorldCollisions=5;
    const auto groups=Field<void*>(audio,0x1134);
    const auto entry=groups ? Field<void*>(groups,0x10a4+4*kWorldCollisions) : nullptr;
    return entry ? Field<void*>(entry,4) : nullptr;
}

void Report(int mode,double clock,const void* group,const float* listener) {
    static ULONGLONG reported{};
    const auto now=GetTickCount64();
    if(!LoggingEnabled() || now-reported<5000)return;
    reported=now;
    char text[600]{};int playing=0;
    for(const auto& p:players) {
        const auto length=std::strlen(text);
        if(p.voice) {
            playing++;
            _snprintf_s(text+length,sizeof text-length,_TRUNCATE,"; %s state=%d %.0fm %.1fdB",p.name.c_str(),p.voice->state,p.voice->distance,p.voice->loudness);
        } else _snprintf_s(text+length,sizeof text-length,_TRUNCATE,"; %s silent %.0fm",p.name.c_str(),p.distance);
    }
    Log("pack sounds: mode=%d clock=%.2f scenery=%.2f group=%.1fdB camera=%.0f,%.0f,%.0f playing=%d%s",mode,clock,SceneryMotionSeconds(),
        group ? Field<float>(group,0x18) : -999.f,listener[0],listener[1],listener[2],playing,text);
}

void Play(unsigned char* audio) {
    static double before{};
    const double clock=Field<float>(image,0x11db504),last=before;  // the moving effects' clock, seconds
    before=clock;
    // Between a race's sound being set up and its being cleared away, replays included.
    const bool racing=Field<int>(audio,0x14c04)==1 && Field<char>(audio,0x14c0d);
    const auto group=racing ? Group(audio) : nullptr;
    const auto listener=reinterpret_cast<const float*>(audio+0x14b00);
    const double scenery=SceneryMotionSeconds(),turned=scenery>=0 ? scenery : clock;
    const auto now=GetTickCount64();
    static unsigned heard{};BallHit hit;
    const bool struck=NewBallHit(heard,hit);
    for(auto& p:players) {
        const auto& s=p.sound;
        if(s.every<0 && struck && !p.voice)for(int i=0;i<3;i++)p.sound.place[i]=hit.place[i];
        float position[3],velocity[3];
        PlacePackSound(s,turned,position,velocity);
        const double distance=p.distance=std::hypot(position[0]-listener[0],position[1]-listener[1],position[2]-listener[2]);
        const bool loop=s.every==0;
        if(p.voice && (!group || (loop && distance>s.reach*1.1))) {
            if(p.voice->state<4)reinterpret_cast<StopFn>(p.voice->methods[2])(p.voice);
            continue;
        }
        if(!p.voice) {
            if(!group || distance>=s.reach || !(loop ? now>=p.again : s.every<0 ? struck : PackSoundDue(s,last,clock)))continue;
            p.again=now+1000;
            constexpr int kMono16=0x1101;
            constexpr unsigned kLoop=0x100000;
            start(&p.voice,p.samples,s.bytes,kMono16,s.rate|(loop ? kLoop : 0),p.name.c_str(),0,group);
            if(!p.voice) {
                // No voice was free. The game would report the engine's last error as its own.
                static int refused{};
                if(refused<40) { refused++;Log("pack sounds: no voice for %s, engine error %#x",p.name.c_str(),Field<unsigned>(image,0x1244090)); }
                std::memset(image+0x1244090,0,4);
                continue;
            }
            p.voice->volume=float(20*std::log10(s.volume*(s.every<0 ? std::clamp(hit.speed/10,.2,1.) : 1)));
            p.voice->nearest=float(s.nearest);p.voice->reach=float(s.reach);p.voice->distancesChanged=true;
            p.voice->lowFrequency=-256;  // as the game does with its own samples
            static int logged{};
            if(logged<400) { logged++;Log("pack sounds: start %s at %.0f m, clock=%.2f",p.name.c_str(),distance,clock); }
        }
        for(int i=0;i<3;i++) { p.voice->position[i]=position[i];p.voice->velocity[i]=velocity[i]; }
        p.voice->position[3]=1;p.voice->velocity[3]=0;
    }
    if(racing)Report(Field<int>(audio,0x9a58),clock,group,listener);
}

int __fastcall Update(void* audio,void*,const double* elapsed) {
    if(!failed) {
        __try { Play(static_cast<unsigned char*>(audio)); }
        __except(EXCEPTION_EXECUTE_HANDLER) { failed=true;Log("pack sounds: stopped, the game's audio is not as expected"); }
    }
    return original(audio,elapsed);
}

bool CodeMatches() {
    constexpr unsigned char update[]={0x55,0x8b,0xec,0x83,0xe4,0xf0,0x83,0xec,0x48,0x56,0x8b,0xf1,0x80,0xbe,0x71,0x52,0x01,0x00,0x00};
    constexpr unsigned char play[]={0x8b,0x54,0x24,0x20,0x8b,0x0d};
    return !std::memcmp(image+0x5eb920,update,sizeof update) && !std::memcmp(image+0x6264e0,play,sizeof play) &&
        Field<void*>(image,0x6264e6)==image+0x1076d00;
}

bool Load(const std::wstring& list) {
    players.clear();files.clear();
    std::wstring folder;
    auto sounds=ReadPackSounds(list,folder);
    size_t total=0;
    for(auto& s:sounds) {
        auto& samples=files[s.file];
        if(samples.empty()) {
            samples.resize(s.bytes);
            std::ifstream file(std::filesystem::path(folder)/s.file,std::ios::binary);
            if(!file.seekg(s.offset) || !file.read(samples.data(),s.bytes)) { Log("pack sounds: cannot read %ls",s.file.c_str());return false; }
            total+=s.bytes;
        }
        Player p;
        p.samples=samples.data();
        for(const wchar_t c:std::filesystem::path(s.file).filename().wstring())p.name+=c<128 ? char(c) : '?';
        p.sound=std::move(s);
        players.push_back(std::move(p));
    }
    Log("pack sounds: %zu listed, %zu files, %zu KB",players.size(),files.size(),total/1024);
    return !players.empty();
}
}

bool EnablePackSounds() {
    const DWORD length=GetEnvironmentVariableW(L"DIRT2VR_PACK_SOUNDS",nullptr,0);
    if(!length || original)return true;
    std::wstring list(length,L'\0');
    list.resize(GetEnvironmentVariableW(L"DIRT2VR_PACK_SOUNDS",list.data(),length));
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    image=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    if(!CodeMatches())return false;
    if(!Load(list))return false;
    start=reinterpret_cast<StartFn>(image+0x6264e0);
    // The game calls its audio update through this table only. The update's own code stays as it is: a Direct session
    // checks it before it loads the race, and refuses to start when it has been changed.
    auto entry=reinterpret_cast<void**>(image+0xf497b0);
    DWORD access{};
    if(*entry!=image+0x5eb920 || !VirtualProtect(entry,sizeof *entry,PAGE_READWRITE,&access))return false;
    original=reinterpret_cast<UpdateFn>(*entry);
    InterlockedExchangePointer(entry,reinterpret_cast<void*>(Update));
    VirtualProtect(entry,sizeof *entry,access,&access);
    Log("pack sounds: audio update RVA=0x5eb920 taken over at 0xf497b0");
    return true;
}
}
