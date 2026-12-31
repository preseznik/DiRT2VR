#include "direct_chat.h"
#include "message_reply.h"
#include "seat_adjustment.h"
#include <algorithm>
#include <atomic>
#include <mutex>
#include <string_view>

namespace vr {
namespace {
// DirectChat.cs owns the mapping. Each slot is empty (0) or contains a
// complete line. The rendering and input threads never wait for the launcher.
struct Slot { volatile LONG length; wchar_t text[254]; };
struct Channel { DWORD magic; volatile LONG active; Slot incoming[8],outgoing[8]; };
static_assert(sizeof(Slot)==512 && sizeof(Channel)==8200);
Channel* OpenChannel() {
    wchar_t name[96]{};
    constexpr std::wstring_view prefix=L"Local\\DiRT2VR-Chat-";
    if(GetEnvironmentVariableW(L"DIRT2VR_DIRECT_CHAT",name,96)!=prefix.size()+32 ||
       !std::wstring_view(name).starts_with(prefix))return nullptr;
    auto handle=OpenFileMappingW(FILE_MAP_WRITE,FALSE,name);
    if(!handle)return nullptr;
    auto view=static_cast<Channel*>(MapViewOfFile(handle,FILE_MAP_WRITE,0,0,sizeof(Channel)));
    CloseHandle(handle);
    if(view && view->magic!=0x31433244){UnmapViewOfFile(view);return nullptr;}
    return view; // Process-owned for one race.
}
Channel* Chat(){static auto channel=OpenChannel();return channel;}
std::atomic<bool> ready{},typing{};
std::atomic<bool> blocked[256]{};
std::mutex chatMutex;
MessageReply input;
unsigned outgoing{},incoming{};
struct Line {std::wstring text; ULONGLONG until{};};
Line lines[3];
void Cancel() {input.Cancel();typing=false;}
bool Active(){return ready && Chat()->active==1;}
// "host" or "guest" in the warm-up arena, unset in a race.
wchar_t ArenaSeat() {
    static const wchar_t seat=[]{wchar_t value[8]{};GetEnvironmentVariableW(L"DIRT2VR_ARENA_MENU",value,8);return value[0];}();
    return seat;
}
ArenaMenu menu;
ArenaMenuPad pads[4];
std::atomic<bool> menuOpen{};
// The seat panel closes with Escape too; while it is open, the key is its own.
bool MenuTakes(unsigned key) {
    return ArenaSeat() && !typing && (key==VK_ESCAPE ? !SeatPanelOpen() : menuOpen && (key==VK_UP || key==VK_DOWN || key==VK_RETURN));
}
bool Send(std::wstring_view line) {
    auto& slot=Chat()->outgoing[outgoing];
    if(InterlockedCompareExchange(&slot.length,0,0)!=0)return false;
    std::copy(line.begin(),line.end(),slot.text);
    InterlockedExchange(&slot.length,LONG(line.size()));
    outgoing=(outgoing+1)%8;
    return true;
}
// The launcher takes the same command as from the chat: a guest leaves the arena, the host closes it; the lobby stays.
void MenuPressed(bool quit) {
    if(quit && !Send(L"/leave"))menu.leaving=0; // Eight lines unread: choose it again.
    menuOpen=menu.open;
}
}
bool DirectChatEnabled(){return Chat()!=nullptr;}
void DirectChatInputReady(){ready=DirectChatEnabled();}
bool DirectChatTyping(){return typing;}
bool DirectChatBlocksKey(unsigned key) {
    return key<256 && Active() && (key==VK_RETURN || typing || blocked[key] || MenuTakes(key));
}
bool DirectChatWindowKey(UINT message,WPARAM key,LPARAM flags) {
    if(!Active())return false;
    if(message==WM_KILLFOCUS) {
        std::lock_guard lock(chatMutex);Cancel();
        for(auto& held:blocked)held=false;
        return false;
    }
    if(message==WM_KEYUP && key<256)return blocked[key].exchange(false) || typing || key==VK_RETURN;
    if(message!=WM_CHAR && message!=WM_KEYDOWN)return false;
    std::lock_guard lock(chatMutex);
    if(message==WM_CHAR) {
        if(key==VK_RETURN || (key==VK_ESCAPE && ArenaSeat()))return true;
        if(!typing)return false;
        if(key==VK_BACK || (input.text.size()<200 && (key<127 || key>=160)))input.Character(wchar_t(key));
        return true;
    }
    if(key<256 && MenuTakes(unsigned(key))) {
        blocked[key]=true;
        if(!(flags&(1L<<30)))MenuPressed(menu.Press(unsigned(key),GetTickCount64()));
        return true;
    }
    if(key>=256 || (!typing && key!=VK_RETURN))return false;
    blocked[key]=true;
    if(key==VK_ESCAPE)Cancel();
    if(key!=VK_RETURN || (flags&(1L<<30)))return true;
    if(!typing){input.Begin();typing=true;return true;}
    if(input.text.find_first_not_of(L" ")==std::wstring::npos){Cancel();return true;}
    if(Send(input.text))Cancel(); // Otherwise keep the draft for retry.
    return true;
}
void DirectChatPad(unsigned slot,WORD& buttons) {
    if(slot>=4 || !ArenaSeat() || !Active())return;
    std::lock_guard lock(chatMutex);
    if(!typing)MenuPressed(pads[slot].Read(menu,buttons,GetTickCount64()));
}
ChatFrame DirectChatFrame() {
    ChatFrame frame;
    auto channel=Chat();
    if(!channel || channel->active!=1)return frame;
    std::lock_guard lock(chatMutex);
    const auto now=GetTickCount64();
    for(unsigned i=0;i<8;++i) {
        auto& slot=channel->incoming[incoming];
        const LONG length=InterlockedCompareExchange(&slot.length,0,0);
        if(!length)break;
        if(length>0 && length<=234) {
            lines[0]=std::move(lines[1]);lines[1]=std::move(lines[2]);
            lines[2]={std::wstring(slot.text,size_t(length)),now+9000};
        }
        InterlockedExchange(&slot.length,0);
        incoming=(incoming+1)%8;
    }
    for(const auto& line:lines)if(!line.text.empty() && (line.until>now || typing)) {
        if(!frame.history.empty())frame.history+=L'\n';
        frame.history+=line.text;
    }
    if(typing)frame.draft=L"> "+input.text+L"_";
    menu.Tick(now);menuOpen=menu.open;
    frame.menu=menu;frame.host=ArenaSeat()==L'h';frame.board=ArenaBoardFrame();
    return frame;
}
}
