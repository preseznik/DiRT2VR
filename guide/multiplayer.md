# LAN multiplayer

[← Back to README](../README.md)

LAN support is included in the launcher package. Use the supported game and the same launcher build on every PC on the same private network.

## Direct lobby (Super Experimental)

Direct is available in Experimental builds. A room can hold **two to eight drivers**, including the host, up to the selected track’s starting grid limit. Use a separate PC for each driver. **Driving with more than two people and in-game chat still need live testing.** Everyone starts together. You can join between races.

1. Select an existing career on **Profile**. Open **Multiplayer**, choose **Direct (Super Experimental)** and select **Open Direct lobby**. Enter a player name. If your original files are in another installation, choose **Stock game folder…** before connecting. Keep imported packs in your mod installation.
2. On one PC choose **Host lobby**. Everyone else can select a room under **LAN hosts** or enter the host’s private IPv4 address and choose **Join lobby**. The browser shows occupied seats and capacity. **Refresh** searches again. Full rooms and races in progress disappear from the list. Use **+** and **−** to manage favorites. The launcher remembers the last address you joined.
3. The host chooses the track and **Laps** (1–20 for circuits, one run for point-to-point). The counter includes the host. A two-position duel can only be selected with at most two drivers in the room. To free a seat before starting, the host can select a guest and choose **Remove driver**. **Leave lobby** returns a guest to the server list. **Close lobby** ends the room for everyone.
4. Choose your own car and display mode. Desktop is the default. To use VR, connect your headset, start its runtime and select **Launch in VR on this PC**. Each PC uses its own saved rendering settings and recenter shortcut.
5. Choose **Ready** on each PC, then **Start race** on the host. Driver, car, layout and distance changes clear ready marks. **Force start** skips the ready vote. Every PC must still pass setup and content checks and confirm any local administrator prompt. Cancelling leaves the room intact.
6. Keep the launchers open. Quit DiRT 2 to return locally while others drive, or have the remaining drivers choose **Return to lobby**. The launchers request an automatic return once the remaining games confirm results. A driver disqualified for standing still can return once a finish is confirmed. If the games stay open, quit them locally. Once all games close you can change the grid and race again in the same room.

### Chat and race status

Use the message box to chat in the lobby. To see and send messages while driving, select **In-game chat (Enter)** before starting. This is optional on each PC. On desktop it enables DirectX 11 in the private race copy only. After the race starts, press **Enter**, type up to 200 characters and press **Enter** again to send. **Esc** cancels. Keyboard driving input is suspended while typing. The launcher keeps the conversation between races.

The roster shows each driver’s setup, readiness and race status. The launchers compare the cars, liveries and driver assignments loaded on each PC. Once all games close, chat can show the finish order if every game reported a matching grid and finish list. If the order is missing or unconfirmed, check the in-game results and save logs on each PC.

### Cars and layouts

Choose a stock Race/Practice car, an imported Ferrari F2004 or an installed external car. Drivers can choose the same model. Direct groups mixed classes for the selected event in the private game copy. Cars retain their own handling.

The host can choose stock Race/Practice layouts, Spa and installed race-capable layouts from Aspen, Smelter, Misty Loch, Nordschleife, Mizu Mountain, Pikes Peak and external packs. External layouts need a standing grid and support for each driver’s display mode. The desktop prototype is limited to solo practice.

Use **Manage** to install matching custom packs on every PC before opening the lobby. Find Spa under **GRID 2 → Spa-Francorchamps**. Direct checks custom layouts and every selected custom car. If files differ, check the pack and **Stock game folder…** on the affected PC. Reopen the lobby after installing cars. To recheck a layout, switch to a stock track and back.

### Setup and troubleshooting

Allow about 12 GB free per PC for the private game copy. After two weeks without a Direct race the launcher removes that copy and prepares it again at the next start. Direct uses a snapshot of the selected career. Progress stays in that copy. Allow the launcher and private game on Windows Private networks. Discovery uses UDP 39822, joining uses TCP 39822 and DiRT 2 uses UDP 39001 and 39002.

A failed configuration or career check blocks the start. Read the local message on the affected PC, back up your saves and restore missing or damaged files from your own backup. Choose **Check again**. To select a different career, close the lobby and open **Profile**. After a failed start, let the private games close and ready up again. A guest who disconnects can rejoin when a seat is available.

Direct allows two minutes to confirm a start and up to 12 minutes for everyone to load. After a cancelled start, a guest whose game has not closed within a minute may need to rejoin. There is no time limit on driving.

After 30 seconds without a response, Direct treats a PC as disconnected. Losing a guest during loading cancels the start. Once everyone is driving, the remaining drivers can continue. If the host disconnects, the other launchers ask their games to close. Quit DiRT 2 locally if it stays open.

Two PCs previously raced together on Battersea Air and started another race in the same room. Larger races, headset driving, the race HUD, custom circuits and automatic return still need live checks with this build.

For a grid warning, missing race HUD or early AI takeover, quit DiRT 2 and choose **Save race logs…** on each PC before the next start. Include each ZIP, the affected PC and car, and where the problem occurred. The logs include lap reports, results and a starting grid comparison when available. **Record lap telemetry** redirects the game’s motion output away from an external dashboard or rig for that race. Leave it off to keep your usual motion feed.

## XLLN (In-game LAN)

1. LAN uses the career selected on **Profile**. **Current game career** uses your usual save in `Documents\My Games\DiRT2`, without importing or copying it. You can also choose a separate launcher-created career.
2. Optionally enable **Skip introduction for LAN multiplayer**. It defaults off and skips the opening first-race movie and forced career tutorial while retaining profile creation.
3. Open the launcher's **Multiplayer** tab. On the host PC, click **HOST**, then choose **Desktop** or **VR** (or **Cancel**). Create a session through the game's **Multiplayer / LAN** menus. Select the event, track and cars inside the game.
4. On the other PC, select the host in the LAN server list and click **JOIN**, then choose **Desktop** or **VR**. Discovery refreshes automatically while this tab is open; **Refresh** starts another scan. JOIN opens LAN play and adds the selected PC to the game's network peers. Complete any startup/profile prompts, then finish joining through the game's **Multiplayer / LAN** menu. It does not enter the lobby automatically.
5. Quit normally after playing. The background launcher restores the original `xlive.dll`, even if you closed its settings window.

HOST and JOIN ask for the display mode every time. Desktop requires no headset. For VR, start your selected headset software and connect your headset first; the launcher uses your saved Graphics and Controls settings. Menus use the virtual screen unless 3D menus is enabled; races start in cockpit VR automatically. Use Recenter when seated. Multiplayer headset acceptance is pending. VR graphics and asset changes are restored alongside the LAN DLL after play.

The game reads and saves the same career and graphics settings in both modes. Use the game's **Save Profile** action to explicitly save changes before quitting; the launcher does not force an autosave. LAN connection settings and this PC's network identity live under `%LOCALAPPDATA%\DiRT2VR\<installation-id>\lan`; do not copy that folder between players. The launcher does not copy, move or rewrite career files.

**Skip startup logo movies (single-player launches)** is a separate Settings checkbox, off by default. It skips the Codemasters, Intel, AMD and EGO logo movies while retaining the legal screen, attract video and other cinematics. It temporarily changes the supported startup definitions and restores them after play. HOST and JOIN retain the logo movies in both Desktop and VR: changing these definitions fails the game's race-loading checks. Intro skipping still controls the LAN first-run movie/tutorial independently. Turning either setting off does not undo saved progress.

If LAN reports altered `system\states.bin`, close the game and use **Restore original files**. DiRT2VR preserves unexpected external changes; restore the original file from your game installation if another mod changed it. On older launcher versions, turn off **Skip startup logo movies** before HOST/JOIN.

## Finding the host

The browser lists PCs launched using **HOST** while their game is running. **HOST game running** does not confirm that a lobby is open; its player count is unavailable and shown as a dash. Create the lobby inside the game before the other player joins. Both PCs need version 0.6.3 or later with the same discovery protocol. Older kits and unmodified games are not listed. Entries disappear when the host game exits; stale entries cannot be joined. Discovery uses UDP 39820 on private IPv4 LANs; guest Wi-Fi/client isolation or firewall rules may block it. No public internet scanning or port forwarding is used.

## Current status

**XLLN multiplayer VR is available but untested.** XLLN HOST opens the game menus. Launcher discovery and JOIN have reached a lobby on two PCs. The Battersea race-loading disconnect was traced to modified startup movie definitions. With logo skipping disabled, both players drove, finished the race and reached results. XLLN automatically keeps those definitions intact. Install the same current package on both PCs. Broader event coverage and repeat races still need testing. A manually saved profile change persisted from XLLN into Normal Launch.

## Problems

**Disconnect right at the race start ("You lost your connection to the session"):** at the start of every LAN race, DiRT 2 checks 56 of its own files (car, track and core data) and also that its program code is unchanged. DiRT2VR's features change that code in memory, always in VR and on desktop with features such as cockpit steering corrections, chase free look, extended grass, anisotropic filtering or launcher driving controls, so such a player left every race at the start. The LAN support now judges only the files: a player whose files differ is still refused. In VR, motion blur and head camera shake are switched off in memory. Graphics filters, **Bloom** off, the desktop cockpit seat and field of view, and the experimental Large Address Aware patch apply in LAN too: the race start doesn't check the files they change. Keep **Skip startup logo movies** off on both PCs. A desktop race with features on has been confirmed on two PCs; VR LAN still needs a test, so if it still drops, please send the logs described below.

For a LAN disconnect report, enable **Settings → Enable diagnostic logging** on both PCs, save, and repeat the event. Quit both games, then use **Open logs** to collect `lan-network.log` and, if present, `lan-network.previous.log` from each PC's newest session folder. These contain network addresses and transport metadata, not packet payloads or save data. LAN traces are limited to 8 MiB per session; turn logging off after the test. The launcher removes old session folders by itself.

After a crash or power failure, close any remaining game processes and choose **Restore original files** before ordinary play. The launcher also recovers interrupted sessions from the older LAN kits. Keep `DiRT2VR/lan-backups`; conflicting edits are preserved and reported. If Windows asks about network access, allow DiRT 2 on your Private/home network rather than disabling the firewall.

Older test-kit profiles and imported copies are not listed in the Profile tab. They are left on disk unchanged. Current game career remains the default until you choose another profile.
