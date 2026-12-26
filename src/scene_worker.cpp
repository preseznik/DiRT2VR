#include "scene_worker.h"
#include "common.h"
#include "gfwl_compat.h"
#include <intrin.h>
#include <atomic>
#include <cstddef>
#include <cstring>

namespace vr {
namespace {
// Every frame a second thread of the game puts together what the main view draws, in a list that belongs to the view. The game
// waits for that thread where it draws the view (RVA 0x288930). After a change of the picture's size it leaves one picture out
// there: it gives the list back without drawing, and so without waiting. A thread still at work then reads a list that is gone,
// and the game closes. The first picture of a race takes longest to put together, so a change while it loads is the worst case.
// Wait there as the game does for a picture it draws, with its own wait: it returns at once when the thread is done.
constexpr unsigned GiveBack=0x3260a0,Wait=0x288c30;
constexpr unsigned Skipped=0x288976,Drawn=0x2889c0; // The two places where the main view gives its list back.
constexpr unsigned ListPointer=0x6c0,List=0x6c4,Signal=0x4f4; // The signal tells that the thread is done.
constexpr unsigned char GiveBackCode[]{0x8b,0x11,0x33,0xc0,0x89,0x42,8,0x8b,0x49,4,0x89,0x41,8,0xc3};
constexpr unsigned char WaitCode[]{0x81,0xc1,0x70,1,0,0,0xe9,0x35,0x2b,0x56,0};
constexpr unsigned char SkippedCode[]{0x8b,0x8e,0xc0,6,0,0,0xe8,0x1f,0xd7,9,0};
constexpr unsigned char DrawnCode[]{0x8b,0x8e,0xc0,6,0,0,0xe8,0xd5,0xd6,9,0};

// In VR the picture is larger than the window on purpose. The game gives it the window's size whenever Windows reports that size,
// as when a click on the title bar ends, and it then stays small for the rest of the session. The game asks a switch of its own
// first (renderer+0x6d), but turns that on itself at the end of its start (RVA 0xd29f01), so VR leaves the whole function out.
constexpr unsigned Follow=0xd24400;
constexpr unsigned char FollowCode[]{0x83,0xec,0x14,0x56,0x8b,0xf1,0x80,0x7e,0x6d,0,0x74,0x71};

using GameFn=void (__thiscall*)(void*);
GameFn giveBack{},waitForWorker{},followWindow{};
unsigned char* gameBase{};
std::atomic<unsigned> logs{};

double Milliseconds() {
    static const double each=[] { LARGE_INTEGER frequency{};QueryPerformanceFrequency(&frequency);return 1000./frequency.QuadPart; }();
    LARGE_INTEGER now{};
    QueryPerformanceCounter(&now);
    return now.QuadPart*each;
}
void __fastcall GiveListBack(unsigned char* list,void*) {
    const auto caller=static_cast<unsigned char*>(_ReturnAddress())-gameBase;
    const bool skipped=caller==static_cast<ptrdiff_t>(Skipped+sizeof(SkippedCode)),drawn=caller==static_cast<ptrdiff_t>(Drawn+sizeof(DrawnCode));
    const auto view=list-List;
    if((skipped || drawn) && *reinterpret_cast<unsigned char**>(view+ListPointer)==list) {
        const bool atWork=LoggingEnabled() && WaitForSingleObject(*reinterpret_cast<HANDLE*>(view+Signal),0)==WAIT_TIMEOUT;
        const auto from=Milliseconds();
        waitForWorker(view);
        if(atWork && logs.fetch_add(1)<32)
            Log("scene worker: still at work when a %s picture gave its list back; waited %.1f ms",skipped ? "skipped" : "drawn",Milliseconds()-from);
    }
    giveBack(list);
}
void __fastcall KeepSize(void*,void*) {}
bool SceneWorkerCodeMatches(const unsigned char* base) {
    return !std::memcmp(base+GiveBack,GiveBackCode,sizeof(GiveBackCode)) && !std::memcmp(base+Wait,WaitCode,sizeof(WaitCode)) &&
           !std::memcmp(base+Skipped,SkippedCode,sizeof(SkippedCode)) && !std::memcmp(base+Drawn,DrawnCode,sizeof(DrawnCode));
}
bool Hook(unsigned rva,void* to,GameFn& original,const char* name) {
    const auto entry=gameBase+rva;
    auto status=MH_CreateHook(entry,to,reinterpret_cast<void**>(&original));
    if(status==MH_OK) {
        status=EnableRecordedHook(entry);
        if(status!=MH_OK)MH_RemoveHook(entry);
    }
    if(status!=MH_OK)original=nullptr;
    Log("%s: hook RVA=%#x status=%s",name,rva,MH_StatusToString(status));
    return status==MH_OK;
}
}

bool EnableSceneWorkerWait() {
    if(giveBack)return true;
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    gameBase=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    if(!SceneWorkerCodeMatches(gameBase)) {
        Log("scene worker: unsupported code");
        return false;
    }
    waitForWorker=reinterpret_cast<GameFn>(gameBase+Wait);
    return Hook(GiveBack,reinterpret_cast<void*>(GiveListBack),giveBack,"scene worker wait");
}
bool KeepVrPictureSize() {
    if(followWindow)return true;
    if(!SupportedHost() || !EnableGfwlCompatibility())return false;
    gameBase=reinterpret_cast<unsigned char*>(GetModuleHandleW(nullptr));
    if(std::memcmp(gameBase+Follow,FollowCode,sizeof(FollowCode))) {
        Log("VR picture size: unsupported code");
        return false;
    }
    return Hook(Follow,reinterpret_cast<void*>(KeepSize),followWindow,"VR picture size kept");
}
}
