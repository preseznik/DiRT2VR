#pragma once
#include <windows.h>
#include <xinput.h>

namespace vr {
// The warm-up arena's own menu: DiRT 2's pause menu cannot open in Direct multiplayer. Escape or Start opens and closes
// it. It only holds what was pressed; direct_chat.cpp feeds it, tells the launcher and hides what it took from the game.
struct ArenaMenu {
    enum Row { KeepDriving, QuitToLobby, Rows };
    bool open{};
    int selected{};
    ULONGLONG leaving{}; // When the player chose to quit; the launcher then closes the game.

    // True when the player has just chosen to go back to the lobby.
    bool Press(unsigned key,ULONGLONG now) {
        if(leaving)return false;
        if(key==VK_ESCAPE){open=!open;selected=KeepDriving;return false;}
        if(!open)return false;
        if(key==VK_UP || key==VK_DOWN)selected=(selected+(key==VK_UP?Rows-1:1))%Rows;
        if(key!=VK_RETURN)return false;
        if(selected==KeepDriving){open=false;return false;}
        leaving=now?now:1;
        return true;
    }
    // The launcher answers within a second or two. Without an answer the player drives on.
    void Tick(ULONGLONG now){if(leaving && now-leaving>=20000){leaving=0;open=false;}}
};

// One gamepad as the game reads it: new presses go to the menu, and stay hidden from the game until they are let go.
struct ArenaMenuPad {
    WORD held{},hidden{};
    bool Read(ArenaMenu& menu,WORD& buttons,ULONGLONG now) {
        struct Key { WORD button; unsigned key; };
        constexpr Key keys[]={{XINPUT_GAMEPAD_START,VK_ESCAPE},{XINPUT_GAMEPAD_B,VK_ESCAPE},{XINPUT_GAMEPAD_DPAD_UP,VK_UP},
            {XINPUT_GAMEPAD_DPAD_DOWN,VK_DOWN},{XINPUT_GAMEPAD_A,VK_RETURN}};
        const WORD pressed=buttons&~held;
        held=buttons;hidden&=buttons;
        bool quit=false;
        for(const auto& [button,key]:keys)if((pressed&button) && (menu.open || button==XINPUT_GAMEPAD_START)) {
            hidden|=button;
            quit|=menu.Press(key,now);
        }
        buttons&=~hidden;
        return quit;
    }
};
}
