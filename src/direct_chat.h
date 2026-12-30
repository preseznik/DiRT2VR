#pragma once
#include "arena_menu.h"
#include <string>

struct IDXGISwapChain;
struct ID3D11RenderTargetView;
namespace vr {
struct ChatFrame {
    std::wstring history,draft;
    ArenaMenu menu; // Warm-up arena only.
    bool host{};
    bool Visible() const { return !history.empty() || !draft.empty() || menu.open; }
};
bool DirectChatEnabled();
void DirectChatInputReady();
bool DirectChatTyping();
bool DirectChatBlocksKey(unsigned key);
bool DirectChatWindowKey(UINT message,WPARAM key,LPARAM flags);
// The game's own gamepad reads, for the warm-up arena's menu.
void DirectChatPad(unsigned slot,WORD& buttons);
ChatFrame DirectChatFrame();
void DrawDirectChat(IDXGISwapChain* swapchain,const ChatFrame& chat);
void DrawDirectChat(ID3D11RenderTargetView* target,unsigned width,unsigned height,const ChatFrame& chat,bool headset);
}
