// Stopping the wheel's force feedback when the game exits (ProJict 3374285a).
//
// DiRT 2 quits without stopping or releasing the effects it plays on a force feedback wheel, so
// the wheel kept its last forces (still turning, still heavy) after the game was gone. Watch the
// DirectInput devices the game uses (Poll, Acquire and CreateEffect are hooked in dinput8, so
// devices opened before these hooks are found too) and remember those with force feedback. When
// the process exits (ExitProcess, or TerminateProcess on itself), stop all their effects, reset
// them and unacquire them, before Windows ends the game's threads; from then on the game can't
// acquire them or create effects again. Release is watched so a device the game freed is never
// touched. A crash still ends the game without this.
#define DIRECTINPUT_VERSION 0x0800
#include "ffb_stop.h"
#include "gfwl_compat.h"
#include "common.h"
#include <dinput.h>
#include <MinHook.h>
#include <atomic>
#include <map>
#include <mutex>
#include <vector>

namespace vr {
namespace {
using ReleaseFn=ULONG (STDMETHODCALLTYPE*)(IDirectInputDevice8W*);
using DeviceFn=HRESULT (STDMETHODCALLTYPE*)(IDirectInputDevice8W*);
using EffectFn=HRESULT (STDMETHODCALLTYPE*)(IDirectInputDevice8W*,REFGUID,LPCDIEFFECT,LPDIRECTINPUTEFFECT*,LPUNKNOWN);
using ExitFn=void (WINAPI*)(UINT);
using TerminateFn=BOOL (WINAPI*)(HANDLE,UINT);
// [0] the Unicode interface, [1] the ANSI one when its method is a different function.
ReleaseFn release[2]{};
DeviceFn acquire[2]{},poll[2]{};
EffectFn createEffect[2]{};
ExitFn exitProcess{};
TerminateFn terminateProcess{};

std::mutex mutex;
std::map<IDirectInputDevice8W*,bool> devices; // every device seen, and whether it has force feedback
std::atomic<bool> exiting{};

bool Watch(IDirectInputDevice8W* self) {
    std::lock_guard lock(mutex);
    if(auto it=devices.find(self);it!=devices.end()) return it->second;
    DIDEVCAPS caps{sizeof(caps)};
    const bool feedback=SUCCEEDED(self->GetCapabilities(&caps)) && (caps.dwFlags&DIDC_FORCEFEEDBACK);
    devices.emplace(self,feedback);
    if(feedback) Log("force feedback stop: watching a force feedback device (%lu axes, %lu buttons)",caps.dwAxes,caps.dwButtons);
    return feedback;
}
// Once the game is exiting, its threads may still run: keep them from starting forces again.
bool Blocked(IDirectInputDevice8W* self) { return Watch(self) && exiting.load(); }

template<int V> ULONG STDMETHODCALLTYPE Release(IDirectInputDevice8W* self) {
    const ULONG left=release[V](self);
    if(!left) { std::lock_guard lock(mutex); devices.erase(self); }
    return left;
}
template<int V> HRESULT STDMETHODCALLTYPE Acquire(IDirectInputDevice8W* self) {
    return Blocked(self) ? DIERR_OTHERAPPHASPRIO : acquire[V](self);
}
template<int V> HRESULT STDMETHODCALLTYPE Poll(IDirectInputDevice8W* self) {
    Watch(self);
    return poll[V](self);
}
template<int V> HRESULT STDMETHODCALLTYPE CreateEffect(IDirectInputDevice8W* self,REFGUID id,LPCDIEFFECT effect,LPDIRECTINPUTEFFECT* out,LPUNKNOWN outer) {
    if(Blocked(self)) { if(out) *out=nullptr; return DIERR_NOTEXCLUSIVEACQUIRED; }
    return createEffect[V](self,id,effect,out,outer);
}

struct Stopped { HRESULT stop{E_FAIL},reset{E_FAIL},unacquire{E_FAIL}; bool fault{}; };
Stopped Stop(IDirectInputDevice8W* device) {
    Stopped result;
    __try {
        result.stop=device->SendForceFeedbackCommand(DISFFC_STOPALL);
        result.reset=device->SendForceFeedbackCommand(DISFFC_RESET);
        result.unacquire=device->Unacquire();
    } __except(EXCEPTION_EXECUTE_HANDLER) {
        result.fault=true;
    }
    return result;
}
void StopAll(const char* how) {
    if(exiting.exchange(true)) return;
    std::vector<IDirectInputDevice8W*> wheels;
    {
        std::lock_guard lock(mutex);
        for(const auto& [device,feedback]:devices) if(feedback) wheels.push_back(device);
    }
    for(auto* device:wheels) {
        const auto result=Stop(device);
        Log("force feedback stop: game %s, stop all=0x%08lx reset=0x%08lx unacquire=0x%08lx%s",how,
            static_cast<unsigned long>(result.stop),static_cast<unsigned long>(result.reset),static_cast<unsigned long>(result.unacquire),
            result.fault ? " (device gone)" : "");
    }
    if(wheels.empty()) Log("force feedback stop: game %s, no force feedback device in use",how);
}
void WINAPI Exit(UINT code) {
    StopAll("exiting");
    exitProcess(code);
}
BOOL WINAPI Terminate(HANDLE process,UINT code) {
    if(process==GetCurrentProcess() || GetProcessId(process)==GetCurrentProcessId()) StopAll("terminating");
    return terminateProcess(process,code);
}

bool Hook(void* target,void* replacement,void** original) {
    auto status=MH_CreateHook(target,replacement,original);
    if(status==MH_OK) status=EnableRecordedHook(target);
    return status==MH_OK;
}
// One vtable method on both interfaces; the ANSI one only if it is a different function.
template<class F> bool HookMethod(void** const (&tables)[2],unsigned index,void* unicode,void* ansi,F (&original)[2]) {
    if(!Hook(tables[0][index],unicode,reinterpret_cast<void**>(&original[0]))) return false;
    return tables[1][index]==tables[0][index] || Hook(tables[1][index],ansi,reinterpret_cast<void**>(&original[1]));
}
// Each interface's vtable, from a keyboard opened only to read it.
void** DeviceTable(HMODULE module,bool unicode) {
    using Create=HRESULT (WINAPI*)(HINSTANCE,DWORD,REFIID,void**,IUnknown*);
    const auto create=reinterpret_cast<Create>(GetProcAddress(module,"DirectInput8Create"));
    if(!create) return nullptr;
    void** table{};
    if(unicode) {
        IDirectInput8W* input{};
        if(FAILED(create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,reinterpret_cast<void**>(&input),nullptr))) return nullptr;
        IDirectInputDevice8W* keyboard{};
        if(SUCCEEDED(input->CreateDevice(GUID_SysKeyboard,&keyboard,nullptr))) { table=*reinterpret_cast<void***>(keyboard); keyboard->Release(); }
        input->Release();
    } else {
        IDirectInput8A* input{};
        if(FAILED(create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8A,reinterpret_cast<void**>(&input),nullptr))) return nullptr;
        IDirectInputDevice8A* keyboard{};
        if(SUCCEEDED(input->CreateDevice(GUID_SysKeyboard,&keyboard,nullptr))) { table=*reinterpret_cast<void***>(keyboard); keyboard->Release(); }
        input->Release();
    }
    return table;
}
}

bool EnableForceFeedbackStop() {
    static bool attempted{},ready{};
    if(attempted) return ready;
    attempted=true;
    const auto module=LoadLibraryExW(L"dinput8.dll",nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
    const auto kernel=GetModuleHandleW(L"kernel32.dll");
    void** const tables[2]{module ? DeviceTable(module,true) : nullptr,module ? DeviceTable(module,false) : nullptr};
    const auto exit=kernel ? GetProcAddress(kernel,"ExitProcess") : nullptr;
    const auto terminate=kernel ? GetProcAddress(kernel,"TerminateProcess") : nullptr;
    if(!tables[0] || !tables[1] || !exit || !terminate) { Log("force feedback stop: DirectInput or exit functions not found"); return false; }
    const auto status=MH_Initialize();
    // Release first: without it a freed device could be touched at exit.
    ready=(status==MH_OK || status==MH_ERROR_ALREADY_INITIALIZED) &&
        HookMethod(tables,2,reinterpret_cast<void*>(Release<0>),reinterpret_cast<void*>(Release<1>),release) &&
        HookMethod(tables,7,reinterpret_cast<void*>(Acquire<0>),reinterpret_cast<void*>(Acquire<1>),acquire) &&
        HookMethod(tables,18,reinterpret_cast<void*>(CreateEffect<0>),reinterpret_cast<void*>(CreateEffect<1>),createEffect) &&
        HookMethod(tables,25,reinterpret_cast<void*>(Poll<0>),reinterpret_cast<void*>(Poll<1>),poll) &&
        Hook(reinterpret_cast<void*>(exit),reinterpret_cast<void*>(Exit),reinterpret_cast<void**>(&exitProcess)) &&
        Hook(reinterpret_cast<void*>(terminate),reinterpret_cast<void*>(Terminate),reinterpret_cast<void**>(&terminateProcess));
    Log("force feedback stop: exit hooks=%d (shared ANSI methods: release=%d acquire=%d effect=%d poll=%d)",ready,
        tables[1][2]==tables[0][2],tables[1][7]==tables[0][7],tables[1][18]==tables[0][18],tables[1][25]==tables[0][25]);
    return ready;
}
}
