// Controller rumble: the strength of the game's own rumble, engine and braking rumble the game
// does not have, and a log of both. Ported from GRID Autosport VR 0.2.16.
//
// The game's rumble. DiRT 2 drives an Xbox controller's two motors through XInputSetState
// (xinput1_3 ordinal 3, imported by ordinal) from its force feedback system
// (forcefeedback/effectsetup.xml), which scales most effects down for a controller with each
// sample's rubmlerScale (sic): surfaces 0.1-0.51, and 0.0 for gravel, sand and cobblestone, which
// no strength can bring back. DIRT2VR_RUMBLE=PERCENT (100-400, the launcher's Controls -> Driving
// -> Controller rumble) sets a strength g = PERCENT / 100: each motor's x (0-1) becomes
// 1 - (1 - x)^g, weak rumble about g times stronger, strong rumble easing towards full.
//
// Engine and braking. The game has no rumble for the engine while driving or for braking.
// DIRT2VR_RUMBLE_FX=ENGINE,BRAKE,PORT,MODE (0-100 percent each, the launcher's Engine and Braking
// sliders) makes them from the game's own motion telemetry: the launcher's session copy of
// hardware_settings_config.xml has <motion ip="127.0.0.1" port=PORT extradata="3" delay="1"> (MODE
// session), or the player's own UDP telemetry already sends extradata 3 to PORT (MODE own). The
// game sends one packet of floats per frame through ws2_32 sendto (ordinal 20); the bridge reads
// the packets for PORT and, in session mode, keeps them on this PC (nothing is sent). Fields used:
//   [0] game time  [7] speed m/s  [25-28] wheel speeds m/s (rl, rr, fl, fr)  [29] throttle
//   [31] brake 0-1  [37] engine rate (rad/s)  [63] max  [64] idle, when the packet has them
// Engine, on the light motor: ENGINE x (0.15 + 0.85 r^2), r the engine's place between idle and
// max, and at the limiter (r > 0.97 with the throttle down) an 8 Hz pulse on the heavy motor.
// Braking, on the heavy motor: BRAKE x 0.6 x brake x min(1, speed / 20 m/s); a wheel turning at
// under 60% of the car's speed while braking (a lock, or ABS working) adds a 12 Hz pulse on both.
// Each motor sends the strongest of the game's (with its strength) and these. They stop when no
// packet came for 0.2 s or the game time stood still for 0.25 s (menus, loading, pause).
//
// Only a controller in use rumbles: one whose buttons, triggers or sticks moved in the last 20 s
// (seen in seat_input.cpp's XInputGetState detour, the one owner of that export). The game keeps
// rumbling controller 0 while the player drives with a keyboard or wheel, so an idle controller
// gets nothing, the game's own rumble included. If the input can't be watched, every controller
// counts as in use. While a replay plays (flashback.cpp sees its recorder), no controller rumbles.
//
// The hooks are import-table hooks on the game exe, so only the game's own calls are changed, not
// the mod's or other DLLs'. Their four bytes are recorded for GFWL's image check like the mod's
// code edits.
//
// The log: the configuration, the first send to each controller with its result (1167: no
// controller there), the first telemetry packet, then a line for each 10 s in which a controller
// vibrated, had engine or braking rumble, or a send failed: sends, how many vibrated, each motor's
// peak and average while on as the game sent them (0-65535; left is the heavy motor), the engine
// and braking peaks, failures, and whether it is in use; and each time a controller goes quiet or
// is used again.
#include <winsock2.h>
#include "rumble.h"
#include "rumble_effects.h"
#include "flashback.h"
#include "import_slot.h"
#include "common.h"
#include "gfwl_compat.h"
#include <MinHook.h>
#include <atomic>
#include <cstring>
#include <cwchar>

namespace vr {
bool EnableXboxInput();
namespace {
using SetStateFn=DWORD (WINAPI*)(DWORD,XINPUT_VIBRATION*);
using SendToFn=int (WINAPI*)(SOCKET,const char*,int,int,const sockaddr*,int);
SetStateFn stockSetState{};
SendToFn stockSendTo{};

double strength=1.0;                    // the game's rumble, g
double engineShare{},brakeShare{};      // 0-1
unsigned short telemetryPort{};
bool sessionTelemetry{};                // the launcher's: keep the packets on this PC

bool inputWatched{};
std::atomic<ULONGLONG> lastInput[XUSER_MAX_COUNT];

SRWLOCK telemetryLock=SRWLOCK_INIT;
float packet[rumble::Fields];
int packetFields{};
ULONGLONG received{},timeMoved{};
rumble::EngineRange range;
std::atomic<unsigned> packets;

int WINAPI ObservedSendTo(SOCKET socket,const char* buffer,int length,int flags,const sockaddr* to,int toLength) {
    if(to && toLength>=int(sizeof(sockaddr_in)) && to->sa_family==AF_INET) {
        const auto* address=reinterpret_cast<const sockaddr_in*>(to);
        const auto port=static_cast<unsigned short>((address->sin_port>>8)|(address->sin_port<<8));
        if(port==telemetryPort && buffer) {
            if(length>=rumble::MinimumFields*4) {
                const ULONGLONG now=GetTickCount64();
                float next[rumble::Fields]{};
                const int fields=std::min(length/4,rumble::Fields);
                std::memcpy(next,buffer,size_t(fields)*4);
                AcquireSRWLockExclusive(&telemetryLock);
                // A new event (menus or loading in between): relearn the limiter for its car.
                if(received && now-received>2000 && !range.fromPacket) range.highest=0.0;
                range.Observe(next,fields);
                if(next[0]!=packet[0]) timeMoved=now;
                std::memcpy(packet,next,sizeof(packet));
                packetFields=fields;
                received=now;
                const double idle=range.Idle(),max=range.Max();
                const bool fromPacket=range.fromPacket;
                ReleaseSRWLockExclusive(&telemetryLock);
                if(++packets==1)
                    Log("Rumble telemetry: first packet on port %u (%s), %d bytes, engine rate=%.1f (%.0f rpm), range idle=%.1f max=%.1f (%s), gears=%.0f",
                        port,sessionTelemetry ? "kept on this PC" : "the player's own, passed on",length,next[37],next[37]*9.5493,idle,max,
                        fromPacket ? "from the packet" : "learned while driving",fields>65 ? next[65] : 0.0f);
            } else {
                static std::atomic<bool> told;
                if(!told.exchange(true))
                    Log("Rumble telemetry: %d-byte packets on port %u; engine and braking rumble need extradata=3",length,port);
            }
            if(sessionTelemetry) return length;
        }
    }
    return stockSendTo(socket,buffer,length,flags,to,toLength);
}

rumble::Extra ExtraRumble(ULONGLONG now) {
    if(!telemetryPort || (engineShare<=0.0 && brakeShare<=0.0)) return {};
    float f[rumble::Fields];
    ULONGLONG at,moved;
    double idle,max;
    AcquireSRWLockShared(&telemetryLock);
    std::memcpy(f,packet,sizeof(f));
    at=received; moved=timeMoved; idle=range.Idle(); max=range.Max();
    ReleaseSRWLockShared(&telemetryLock);
    if(!rumble::Live(now,at,moved)) return {};
    return rumble::Compute(f,idle,max,engineShare,brakeShare,now);
}

bool InUse(DWORD user,ULONGLONG now) {
    return !inputWatched || (user<XUSER_MAX_COUNT && rumble::InUse(lastInput[user].load(),now));
}

struct Window { unsigned sends,on,failed,locks; DWORD lastError; WORD peakLeft,peakRight; unsigned long long sumLeft,sumRight; double engine,brake; };
Window windows[XUSER_MAX_COUNT];
bool seen[XUSER_MAX_COUNT],wasInUse[XUSER_MAX_COUNT];
ULONGLONG windowStart{};
SRWLOCK logLock=SRWLOCK_INIT;

DWORD WINAPI RumbleSetState(DWORD user,XINPUT_VIBRATION* vibration) {
    if(!vibration) return stockSetState(user,vibration);
    const ULONGLONG now=GetTickCount64();
    const bool inUse=InUse(user,now);
    // Replays: no rumble at all, the game's own included (it rumbles as if you drove).
    const bool replay=ReplayPlaying();
    rumble::Extra extra{};
    XINPUT_VIBRATION sent{};                                  // an idle controller: quiet
    if(inUse && !replay) {
        extra=ExtraRumble(now);
        sent={rumble::Mixed(rumble::Boosted(vibration->wLeftMotorSpeed,strength),extra.heavy),
              rumble::Mixed(rumble::Boosted(vibration->wRightMotorSpeed,strength),extra.light)};
    }
    const DWORD result=stockSetState(user,&sent);
    if(user>=XUSER_MAX_COUNT) return result;
    AcquireSRWLockExclusive(&logLock);
    if(!seen[user]) {
        seen[user]=true;
        wasInUse[user]=inUse;
        Log("Rumble: the game sends vibration to controller %lu, result=%lu%s, %s",user,result,
            result==ERROR_SUCCESS ? "" : result==ERROR_DEVICE_NOT_CONNECTED ? " (no controller connected there)" : "",
            inUse ? "in use" : "quiet until it is used");
    } else if(inUse!=wasInUse[user]) {
        wasInUse[user]=inUse;
        if(inUse) Log("Rumble controller %lu: in use (input), rumbling",user);
        else Log("Rumble controller %lu: no input for %.0f s, quiet (the game's own rumble too) until it is used again",user,rumble::InputHoldMs/1000.0);
    }
    static bool wasReplay{};
    if(replay!=wasReplay) {
        wasReplay=replay;
        Log(replay ? "Rumble: replay playing, every controller quiet" : "Rumble: replay ended, rumble back");
    }
    Window& window=windows[user];
    ++window.sends;
    if(result!=ERROR_SUCCESS) { ++window.failed; window.lastError=result; }
    if(vibration->wLeftMotorSpeed || vibration->wRightMotorSpeed) {
        ++window.on;
        window.peakLeft=std::max(window.peakLeft,vibration->wLeftMotorSpeed);
        window.peakRight=std::max(window.peakRight,vibration->wRightMotorSpeed);
        window.sumLeft+=vibration->wLeftMotorSpeed;
        window.sumRight+=vibration->wRightMotorSpeed;
    }
    window.engine=std::max(window.engine,extra.engine);
    window.brake=std::max(window.brake,extra.brake);
    if(extra.locked) ++window.locks;
    if(!windowStart) windowStart=now;
    if(now-windowStart>=10000) {
        double idle,max;
        AcquireSRWLockShared(&telemetryLock);
        idle=range.Idle(); max=range.Max();
        ReleaseSRWLockShared(&telemetryLock);
        for(DWORD i=0;i<XUSER_MAX_COUNT;++i) {
            const Window& w=windows[i];
            if(w.on || w.engine>0.0 || w.brake>0.0 || (w.failed && w.lastError!=ERROR_DEVICE_NOT_CONNECTED))
                Log("Rumble controller %lu, last %.0f s: %u sends, %u vibrating, peak left=%u right=%u, average while on left=%llu right=%llu, "
                    "engine peak=%.0f%% braking peak=%.0f%% (%u locked), telemetry packets=%u engine range %.1f-%.1f, failed=%u (last %lu), strength=%.0f%%, %s",
                    i,(now-windowStart)/1000.0,w.sends,w.on,w.peakLeft,w.peakRight,w.on ? w.sumLeft/w.on : 0ull,w.on ? w.sumRight/w.on : 0ull,
                    w.engine*100.0,w.brake*100.0,w.locks,packets.load(),idle,max,w.failed,w.lastError,strength*100.0,
                    !inputWatched ? "in use (input not watched)" : InUse(i,now) ? "in use (input)" : "not in use, quiet");
            windows[i]={};
        }
        windowStart=now;
    }
    ReleaseSRWLockExclusive(&logLock);
    return result;
}

// Swaps one of the game's ordinal imports; the four slot bytes are recorded for GFWL's image check.
bool HookImport(const char* dll,WORD ordinal,void* replacement,void** original) {
    const auto slot=FindImportSlot(reinterpret_cast<uintptr_t>(GetModuleHandleW(nullptr)),dll,ordinal);
    if(!slot || !*slot) return false;
    DWORD protect{};
    if(!VirtualProtect(slot,sizeof(void*),PAGE_READWRITE,&protect)) return false;
    void* const before=*slot;
    *original=before;
    unsigned char from[sizeof(void*)],to[sizeof(void*)];
    std::memcpy(from,&before,sizeof(from)); std::memcpy(to,&replacement,sizeof(to));
    for(unsigned i=0;i<sizeof(void*);++i) RecordCodeByte(reinterpret_cast<unsigned char*>(slot)+i,from[i],to[i]);
    InterlockedExchangePointer(slot,replacement);
    VirtualProtect(slot,sizeof(void*),protect,&protect);
    return true;
}

bool Number(const wchar_t*& at,long minimum,long maximum,long& value) {
    wchar_t* end{};
    value=wcstol(at,&end,10);
    if(end==at || value<minimum || value>maximum) return false;
    at=end;
    return true;
}
bool Setting(const wchar_t* name,wchar_t (&value)[64]) {
    const DWORD length=GetEnvironmentVariableW(name,value,64);
    return length>0 && length<64;
}
}

bool RumbleRequested() {
    wchar_t value[64]{};
    return Setting(L"DIRT2VR_RUMBLE",value) || Setting(L"DIRT2VR_RUMBLE_FX",value) || Setting(L"DIRT2VR_RUMBLE_NOTE",value);
}

void RumbleObserveInput(unsigned slot,const XINPUT_GAMEPAD& pad) {
    if(slot<XUSER_MAX_COUNT && rumble::Moved(pad)) lastInput[slot]=GetTickCount64();
}

bool EnableRumble() {
    static bool attempted{},ready{};
    if(attempted) return ready;
    attempted=true;
    if(!RumbleRequested()) return ready=true;
    if(!SupportedHost() || !EnableGfwlCompatibility()) { Log("Rumble: unsupported game; the game's own rumble is kept"); return false; }
    wchar_t value[64]{};
    // DIRT2VR_RUMBLE=PERCENT, 100-400; anything else keeps the game's own rumble.
    if(Setting(L"DIRT2VR_RUMBLE",value)) {
        const wchar_t* at=value;
        long percent{};
        if(Number(at,100,400,percent) && !*at) strength=percent/100.0;
        else Log("Rumble: DIRT2VR_RUMBLE is not 100-400; the game's own rumble is kept");
    }
    // DIRT2VR_RUMBLE_FX=ENGINE,BRAKE,PORT,session|own.
    if(Setting(L"DIRT2VR_RUMBLE_FX",value)) {
        const wchar_t* at=value;
        long engine{},brake{},port{};
        const bool parsed=Number(at,0,100,engine) && *at++==L',' && Number(at,0,100,brake) && *at++==L',' &&
                          Number(at,1,65535,port) && *at++==L',' && (!wcscmp(at,L"session") || !wcscmp(at,L"own"));
        if(parsed && (engine || brake)) {
            sessionTelemetry=!wcscmp(at,L"session");
            const bool sendWatched=HookImport("ws2_32.dll",20,reinterpret_cast<void*>(&ObservedSendTo),reinterpret_cast<void**>(&stockSendTo));
            if(sendWatched) { engineShare=engine/100.0; brakeShare=brake/100.0; telemetryPort=static_cast<unsigned short>(port); }
            Log("Rumble: engine=%ld%% braking=%ld%% from the game's motion telemetry on port %ld (%s), sendto watched=%d",
                engine,brake,port,sessionTelemetry ? "the session's, kept on this PC" : "the player's own",sendWatched);
        } else if(!parsed) Log("Rumble: DIRT2VR_RUMBLE_FX is not ENGINE,BRAKE,PORT,session|own; no engine or braking rumble");
    } else if(Setting(L"DIRT2VR_RUMBLE_NOTE",value)) {
        // The launcher's reason for no telemetry this session.
        const wchar_t* reason=!wcscmp(value,L"extradata") ? L"the player's own motion telemetry has extradata below 3; set extradata=\"3\" in hardware_settings_config.xml" :
                              !wcscmp(value,L"port") ? L"the player's own motion telemetry has no usable port" :
                              !wcscmp(value,L"motion") ? L"hardware_settings_config.xml has no <motion> element" :
                              !wcscmp(value,L"dbox") ? L"the game's motion output goes to D-BOX (ip=\"dbox\" with D-BOX's software on this PC) and is left as it is" :
                              !wcscmp(value,L"file") ? L"no hardware_settings_config.xml yet; run the game once" : value;
        Log("Rumble: no engine or braking rumble: %ls",reason);
    }
    const auto status=MH_Initialize();
    inputWatched=(status==MH_OK || status==MH_ERROR_ALREADY_INITIALIZED) && EnableXboxInput();
    ready=HookImport("xinput1_3.dll",3,reinterpret_cast<void*>(&RumbleSetState),reinterpret_cast<void**>(&stockSetState));
    Log("Rumble: XInputSetState watched=%d strength=%.0f%%, controller input watched=%d (%s)",ready,strength*100.0,inputWatched,
        inputWatched ? "only a controller used in the last 20 s rumbles" : "every controller rumbles");
    return ready;
}
}
