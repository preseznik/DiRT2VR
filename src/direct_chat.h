#pragma once
#include <windows.h>
#include <string>

struct IDXGISwapChain;
struct ID3D11RenderTargetView;
namespace vr {
struct ChatFrame {
    std::wstring history,draft;
    bool Visible() const { return !history.empty() || !draft.empty(); }
};
bool DirectChatEnabled();
void DirectChatInputReady();
bool DirectChatTyping();
bool DirectChatBlocksKey(unsigned key);
bool DirectChatWindowKey(UINT message,WPARAM key,LPARAM flags);
ChatFrame DirectChatFrame();
void DrawDirectChat(IDXGISwapChain* swapchain,const ChatFrame& chat);
void DrawDirectChat(ID3D11RenderTargetView* target,unsigned width,unsigned height,const ChatFrame& chat,bool headset);
}
