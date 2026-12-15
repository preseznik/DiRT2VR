#include "game_pause.h"
#include "common.h"
#include "gfwl_compat.h"
#include "photo_mode.h"
#include <MinHook.h>
#include <atomic>
#include <cstring>
#include <array>
#include <mutex>

namespace vr {
namespace {
using PauseFn=int (__thiscall*)(void*,const void*);
PauseFn original{};
std::atomic<bool> paused{};
bool ready{};
std::mutex presentationMutex;
void* pauseOwner{};
std::array<unsigned char,8> pauseMessage{};
int __fastcall Pause(void* self,void*,const void* message) {
    // Shared by the VR renderer and desktop camera input. Observe the native
    // RenderPauseWorld event so gamepad pause is handled too.
    const bool next=static_cast<const unsigned char*>(message)[4]!=0;
    const int result=original(self,message);
    {
        std::lock_guard lock(presentationMutex);
        pauseOwner=self;std::memcpy(pauseMessage.data(),message,pauseMessage.size());
    }
    if(paused.exchange(next)!=next)Log("pause world=%d",next);
    PhotoModePauseChanged(next);
    return result;
}

// StatePauseMonitor runs only under the two native race flows. Consume the
// panel's request there, on the same thread that normally pauses the race.
// Never enter StatePause itself: it would also replace the 3D cockpit with a menu.
using MonitorFn=void* (__thiscall*)(void*,void*);
using LeaveFn=void (__thiscall*)(void*);
using OnlineFn=bool (__thiscall*)(void*);
using LookupFn=void** (__thiscall*)(void**,const char*);
using SendFn=int (__thiscall*)(void*,const void*);
using SchedulerFn=void (__thiscall*)(void*,bool);
struct PauseMessage { void* table; unsigned zero,state; };
struct PauseServices {
    OnlineFn online;
    LookupFn lookup;
    SendFn send;
    LeaveFn release;
    SchedulerFn scheduler;
} services{};
MonitorFn monitor{};
LeaveFn leave{};
unsigned char* image{};
std::atomic<bool> requested{},seatPaused{};
void* seatMonitor{};
void* seatRecorder{};

template<class T> T Field(const void* object,unsigned offset) {
    T value{};
    std::memcpy(&value,static_cast<const unsigned char*>(object)+offset,sizeof value);
    return value;
}
void* Service(void* table,unsigned slot) {
    const unsigned i=Field<unsigned>(image,slot);
    return table && i<4096 ? Field<void*>(table,i*sizeof(void*)) : nullptr;
}
bool Broadcast(bool pause) {
    // Same short-lived handle and stack message as StateSendPauseMsg.
    void* handle{};
    services.lookup(&handle,reinterpret_cast<char*>(image+0xeeee58));
    if(!handle)return false;
    const PauseMessage message{image+0xeee9e0,0,pause?1u:2u};
    const auto status=services.send(handle,&message);
    services.release(&handle);
    return status==0;
}
void DropSeatPause() {
    seatMonitor=seatRecorder=nullptr;
    seatPaused=false;
}
void UpdateSeatPause(void* state,bool open) {
    // Only the monitor's thread touches the service pointers or sends messages.
    __try {
        auto context=Field<void*>(state,0x28);
        auto game=Service(context,0x107f3d8);
        auto scheduler=Service(context,0x107dd30);
        auto session=Service(context,0x107f470);
        if(!game || !scheduler || !session || Field<void*>(game,0)!=image+0xf29a48)return;
        auto network=Service(Field<void*>(session,4),0x107f3f8);
        auto core=Field<void*>(scheduler,4);
        auto recorder=Field<void*>(game,0x229c);
        // Same online/LAN check as the game's normal pause request (0x23d8c9).
        if(!network || !core || !recorder || services.online(network))return;
        const auto mode=Field<int>(core,0x9a58);
        const bool stopped=Field<unsigned char>(game,0x2070)!=0;
        const auto time=Field<double>(recorder,0x1c8);
        if(seatMonitor) {
            if(state!=seatMonitor || recorder!=seatRecorder) { DropSeatPause(); return; }
            if(open) {
                static ULONGLONG sample{};
                const auto now=GetTickCount64();
                if(LoggingEnabled() && now-sample>=1000) {
                    Log("seat pause: held scheduler=%d player_paused=%d time=%.6f",mode,stopped,time);
                    sample=now;
                }
                return;
            }
        } else if(!open || stopped || mode==9 || Field<int>(recorder,0xa60)!=0)return;
        if(!Broadcast(open)) { Log("seat pause: broadcast failed"); return; }
        // StatePause also changes the scheduler, separately from RenderPauseWorld.
        // Only release a pause the panel acquired and that still belongs to it.
        if(open || mode==9)services.scheduler(scheduler,open);
        if(open) {
            seatMonitor=state;
            seatRecorder=recorder;
            seatPaused=true;
        } else DropSeatPause();
        Log("seat pause: %s scheduler=%d->%d player_paused=%d time=%.6f",open?"paused":"resumed",
            mode,Field<int>(core,0x9a58),stopped,time);
    } __except(EXCEPTION_EXECUTE_HANDLER) { Log("seat pause: race services unavailable"); }
}
void* __fastcall Monitor(void* state,void*,void* result) {
    const bool nativeRequest=Field<unsigned char>(state,0x2c)!=0;
    auto answer=monitor(state,result);
    const bool open=requested.load();
    if(!open && !seatMonitor)return answer;
    if(nativeRequest || GamePaused()) {
        // The native pause button or a focus loss can take over. Its pause
        // transition sends its own message and must remain paused until Continue.
        if(GamePaused() || !Field<unsigned char>(state,0x2c))DropSeatPause();
    } else UpdateSeatPause(state,open);
    return answer;
}
void __fastcall Leave(void* state,void*) {
    // A race can exit the monitor without another panel frame (e.g. instant replay).
    if(state==seatMonitor) {
        if(!GamePaused())UpdateSeatPause(state,false);
        DropSeatPause();
    }
    leave(state);
}
bool SeatPauseCodeMatches() {
    auto absolute=[](unsigned at,unsigned rva){return Field<void*>(image,at)==image+rva;};
    auto calls=[](unsigned at,unsigned rva){return image[at]==0xe8 && image+at+5+Field<int>(image,at+1)==image+rva;};
    return absolute(0xf18644,0x23d870) && absolute(0xf18650,0x223530) &&
        !std::memcmp(image+0x23d870,"\x83\xec\x10\x56\x8b\xf1\x8b\x46\x24\xa8\x20",11) &&
        !std::memcmp(image+0x223530,"\x8b\x41\x24\xa9\x00\x01\x00\x00",8) &&
        absolute(0x23d84f,0x107f3d8) && absolute(0x23d8ce,0x107f470) && absolute(0x23d8da,0x107f3f8) &&
        calls(0x23d8e1,0x423160) && !std::memcmp(image+0x423160,"\x8b\x81\x74\x21\x00\x00\x8b\x89\xc0\x10\x00\x00",12) &&
        absolute(0x23d8eb,0xeeee58) && absolute(0x23d8ff,0xeee9e0) && absolute(0xeee9e4,0x524e0) &&
        !std::strcmp(reinterpret_cast<char*>(image+0xeeee58),"game broadcaster") &&
        absolute(0x524e1,0xeee9f0) && !std::strcmp(reinterpret_cast<char*>(image+0xeee9f0),"BroadcastMessage_Pause") &&
        calls(0x23d90b,0x7e5110) && calls(0x23d920,0x262910) && calls(0x23d929,0xd77500) &&
        absolute(0x23cf23,0x107dd30) && calls(0x23cf2c,0x57600) && calls(0x250a59,0x57600) &&
        !std::memcmp(image+0x57600,"\x8b\x49\x04\xe9\xf8\x00\x55\x00",8) &&
        !std::memcmp(image+0x5a7582,"\xc7\x86\xf8\x18\x00\x00\x09\x00\x00\x00",10);
}
}
bool GamePaused(){return paused.load();}
bool SeatPauseActive(){return seatPaused.load();}
void RequestSeatPause(bool open){requested=open;}
bool EnableSeatPause() {
    if(monitor)return true;
    // Offline careers also use LAN_CONFIG. Only real multiplayer launches
    // advertise LAN discovery, the LAN memory layer or a Direct game adapter.
    auto flag=[](const wchar_t* name) { wchar_t value[4]{}; return GetEnvironmentVariableW(name,value,4)==1 && value[0]==L'1'; };
    if(flag(L"DIRT2VR_LAN_DISCOVERY") || flag(L"DIRT2VR_LAN_MEMORY") ||
       GetEnvironmentVariableW(L"DIRT2VR_DIRECT_LAB_EXE",nullptr,0))return false;
    if(!EnablePauseObserver())return false;
    image=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    if(!SeatPauseCodeMatches())return false;
    services={reinterpret_cast<OnlineFn>(image+0x423160),reinterpret_cast<LookupFn>(image+0x7e5110),
        reinterpret_cast<SendFn>(image+0x262910),reinterpret_cast<LeaveFn>(image+0xd77500),
        reinterpret_cast<SchedulerFn>(image+0x57600)};
    auto status=MH_CreateHook(image+0x223530,reinterpret_cast<void*>(Leave),reinterpret_cast<void**>(&leave));
    if(status==MH_OK)status=EnableRecordedHook(image+0x223530);
    if(status==MH_OK)status=MH_CreateHook(image+0x23d870,reinterpret_cast<void*>(Monitor),reinterpret_cast<void**>(&monitor));
    if(status==MH_OK)status=EnableRecordedHook(image+0x23d870);
    Log("seat pause: race monitor=%s",MH_StatusToString(status));
    return status==MH_OK;
}
bool PhotoWorldVisible(bool visible) {
    std::lock_guard lock(presentationMutex);
    if(!original || !pauseOwner || !paused.load())return false;
    auto base=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    void* current{};SIZE_T bytes{};
    if(!ReadProcessMemory(GetCurrentProcess(),base+0x11151f8,&current,sizeof(current),&bytes) ||
       bytes!=sizeof(current) || current!=pauseOwner)return false;
    auto message=pauseMessage;message[4]=visible?0:1;
    original(pauseOwner,message.data()); // Do not change the observed native pause lease.
    Log("photo presentation: world_visible=%d native_pause=%d",visible,paused.load());
    return true;
}
bool EnablePauseObserver() {
    if(ready)return true;
    if(!SupportedHost())return false;
    auto base=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    const unsigned char guard[]={0x8b,0x44,0x24,0x04,0x8a,0x50,0x04,0x56,0x8b,0xf1,
        0x8a,0x8e,0x96,0,0,0,0x88,0x96,0x96,0,0,0};
    if(memcmp(base+0x16ec90,guard,sizeof(guard)))return false;
    auto status=MH_Initialize();if(status!=MH_OK && status!=MH_ERROR_ALREADY_INITIALIZED)return false;
    status=MH_CreateHook(base+0x16ec90,reinterpret_cast<void*>(Pause),reinterpret_cast<void**>(&original));
    if(status==MH_OK) {
        status=EnableRecordedHook(base+0x16ec90);
        if(status!=MH_OK){MH_RemoveHook(base+0x16ec90);original=nullptr;}
    }
    ready=status==MH_OK;
    Log("pause world hook RVA=0x16ec90 status=%s",MH_StatusToString(status));
    return ready;
}
}
