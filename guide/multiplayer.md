# LAN multiplayer

[← Back to README](../README.md)

LAN support is included in the launcher package; no separate test kit or PowerShell window is needed. Both PCs need the supported game and the current launcher package on the same LAN.

## Direct lobby (Super Experimental)

Direct is available in Experimental builds for two players on the same LAN. Each PC starts on desktop by default. To use a headset, connect it, start its runtime and select **Launch in VR on this PC** before the host starts the race. Either player can change this choice between races, independently of the other player. VR uses that PC’s saved rendering settings and keyboard recenter shortcut. Two-PC checks are still pending for headset driving, Spa and automatic return after the finish.

1. On both PCs, select an existing career on **Profile**. Open **Multiplayer**, choose **Direct (Super Experimental)**, then **Open Direct lobby**.
2. Enter a player name on each PC. If your original game files are in another installation, select **Stock game folder…** before connecting. Keep imported packs in the mod installation. Direct checks their required original files in the stock game folder. On one PC choose **Host lobby**. The host can choose the track, their car and laps while waiting; a joining player receives those choices.
3. On the other PC, select a host under **LAN hosts** or enter its private IPv4 address, then choose **Join lobby**. The lobby searches once when opened. **Refresh** searches again. Use **+** to save the address in **Favorites**, or **−** to remove the selected favorite. The last address you successfully joined is filled in next time.
4. Choose a stock Race/Practice car, the imported Ferrari F2004 or an installed external car on each PC. Both players can pick the same model. The host can select any stock Race/Practice layout, Spa, installed race-capable layouts from Aspen, Smelter, Misty Loch, Nordschleife, Mizu Mountain and Pikes Peak, or an installed external layout. Use matching custom packs on both PCs. Choose 1–20 **Laps** for a circuit. Point-to-point routes use one run. Changing the distance, layout or either car clears both ready marks. Any two cars can race together on any of these tracks. When they belong to different classes, or to a class the track's race type doesn't take, Direct puts them in one class for that race, for example a Rally car and a Rallycross car race as Rallycross on Battersea Bridge and as Rally on a rally stage. Each car keeps its own handling; only the event's grouping changes, in the private game copy. External tracks need a two-car standing grid and support for each player's Desktop or VR mode.
5. Choose **Ready** on both PCs, then **Start race** on the host. With two players connected, the host can also **Force start** before everyone marks ready. If you run the launcher as administrator, it asks for confirmation on your PC before each race. **Cancel** keeps both players in the lobby. Keep both launchers open until both players have quit the game.
6. Quit DiRT 2 on your PC to bring your existing lobby back into view. Your partner can keep driving. The lobby shows each driver's result, lap count and available times. Both launchers ask their games to close once both PCs confirm the finish results. A driver disqualified for standing still can return automatically once the other driver finishes. If the cars keep circling, you can still quit locally or both choose **Return to lobby**. Once both games close, mark ready to race again with the same drivers, cars, track and chat.

If the lobby says both players need the same Direct multiplayer build, install the same launcher package on both PCs and reconnect.

Before **Ready** or **Force start** becomes available, both PCs check the game configuration and the selected career. If a check fails, the affected PC shows the file to check. Keep a backup of your saves. Restore a missing or damaged file from your own backup and choose **Check again**. To select a different career, close the lobby and open **Profile**. Direct leaves your original configuration and saves untouched.

If a race fails to start, check the message on each PC. Keep the launchers open while the private games close. Your chat, cars and event choices stay in the room. When both PCs are ready, try again. If the guest disconnects, the host appears in **LAN hosts** again once the previous game has closed.

When either player selects a custom car, both PCs check its installed files. The roster names the player whose copy is missing or different. Install the same car pack on both PCs and reopen the lobby to refresh the list.

The first start needs about 12 GB free on each PC for a private copy of the stock game. The launcher removes that copy after two weeks without a Direct race; the next race prepares it again. Both PCs verify their files before DiRT 2 opens directly into the event. Each race uses a snapshot of the selected career. Progress from Direct stays in that copy. If the PCs cannot connect, allow the launcher and the private game on the Windows Private network. Lobby discovery uses UDP 39822, joining uses TCP 39822, and DiRT 2 uses UDP 39001 and 39002.

For a custom circuit, install the same layout on both PCs using **Manage** before opening the lobby. Spa is under **GRID 2 → Spa-Francorchamps**. For supported combinations, Ready and Force start become available once both copies match. If you update that layout while the lobby is open, select a stock track and then select the custom layout again to repeat the check. Two-PC driving on these custom circuits is still unverified. The desktop prototype also appears in the list when installed. Driving it is currently limited to solo desktop practice.

Two PCs have raced together on Battersea Air and started another race in the same room after quitting. With the guest parked, the host finished all three laps and AI took over after the finish. If the remaining driver also stops for long enough, DiRT 2 can disqualify both cars and end the race.

Direct requests the standard race HUD after the start on each PC and respects the game's overall HUD setting. Its visibility still needs the queued two-PC check, including each Desktop/VR combination.

If AI takes over early or the race HUD is missing, quit DiRT 2 and choose **Save race logs…** on each PC before starting another race. Send both ZIPs and say which PC and car were affected. For an early AI takeover, include where it happened. The logs include lap reports, finish results and front-end update counts. The optional **Record lap telemetry** setting adds motion data and redirects the game's motion output away from any external dashboard or rig during that race. Leave it off to keep using your normal motion feed.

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
