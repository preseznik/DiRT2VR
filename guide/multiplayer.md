# Multiplayer

[← Back to README](../README.md)

Use the supported game and the same launcher build on every PC. For LAN, connect everyone to the same private network. For play across networks, use [Internet lobbies](#internet-lobbies-experimental) in Direct.

## Play safely

**Only play with people you know and trust, in every multiplayer mode.** The DiRT community warns of a security fault in DiRT 2's own LAN play that a malicious player could use to run harmful software on your PC. We don't know the details, so assume that DiRT2VR's LAN and Direct multiplayer are affected too.

- Set a password for Internet lobbies, and share it and the room code privately.
- On shared networks such as Radmin VPN, don't host for or join strangers.
- Don't run the launcher or DiRT 2 as administrator.
- In desktop multiplayer, DiRT2VR has Windows stop DiRT 2 from starting other programs. That makes misuse harder, but doesn't remove the fault. It doesn't apply in VR, because headset software can need to start its own programs.

## Direct lobby (Super Experimental)

Direct is available in Experimental builds. A room can hold **two to eight drivers**, including the host, up to the selected track’s starting grid limit. Use a separate PC for each driver. **Races across more than two PCs, mid-race driving across separate PCs and in-game chat still need testing.** By default everyone starts together. You can join a running lobby to follow the race and drive in the next one. For friends on different networks, see [Internet lobbies](#internet-lobbies-experimental).

1. In Modern, select a career under **Drive → Profile**, then open **Drive → Multiplayer → Direct**. In Classic, use **Profile** and **Multiplayer → Direct (Super Experimental)**. The lobby opens inside the launcher. Enter a player name. If your original files are in another installation, choose **Stock game folder…** before connecting. Keep imported packs in your mod installation.
2. For LAN, leave **Internet** off. On one PC choose **HOST → Host lobby**. On every other PC choose **JOIN**, select a LAN host or enter its private IPv4 address and choose **Join lobby**. The browser shows occupied seats and capacity. **Refresh** searches again. Full rooms disappear from the list. Use **+** and **−** to manage favorites. The launcher remembers the last address you joined.
3. The host chooses the track. For **1–20 laps**, choose a Rallycross, Landrush or custom circuit. Rally, Trailblazer and Raid stages run once from start to finish. Switching back to a circuit restores the previous lap count. **Disqualify stationary drivers** starts off in each new lobby. Enable it to apply the game’s standing-still penalty to everyone. Other penalties and finish rules still apply.
4. Choose your own car and display mode. Desktop is the default. To use VR, connect your headset, start its runtime and select **Launch in VR on this PC**. Each PC uses its own saved rendering settings and recenter shortcut.
5. Guests choose **Ready**. The host chooses **Start race** when all guests are ready, or **Force start** to include guests who are still choosing. Joining a lobby lets the host launch DiRT 2 on your PC without a second prompt. Leave the lobby if you don’t want to race. Changing drivers, cars, tracks, laps or race rules clears ready marks. Setup, matching files and local administrator or VR checks still apply.
6. Keep the launchers open. Quit DiRT 2 to return locally while others drive, or have the remaining drivers choose **Return to lobby**. The launchers request an automatic return once the remaining games confirm results. A driver disqualified for standing still can return once a finish is confirmed. If the games stay open, quit them locally. Once all games close you can change the grid and race again in the same room.

**Player collisions** starts on in each new Direct lobby. The host can turn it off before a race to let cars pass through one another. Everyone sees the same choice. It stays in effect until the host changes it between races. With collisions on, DiRT 2 still lets others pass through a car that has been slow for a while (under 16 km/h for 2 seconds, or under 48 km/h for 7 seconds) or is more than a lap behind.

The in-game leaderboard uses the name you entered in the lobby. It fits 15 plain English letters or fewer characters for some other alphabets. The launcher keeps your full name in the lobby and results.

The driver count includes the host. A two-position duel is available with at most two drivers. To free a seat before starting, the host can select a guest and choose **Remove driver**. **Leave lobby** returns a guest to the server list. **Close lobby** ends the room for everyone.

If a guest’s game crashes before reaching green and their launcher stays connected, Direct can restart with the host and at least one other guest. The affected guest can follow progress and results in the lobby. Their game stays closed until they join the next race.

If a guest disconnects during startup, keep the launchers open. With the host and at least one guest left, the lobby keeps everyone’s choices and continues with the smaller grid. Games already loading may close and reopen automatically. If a driver cancels or a game fails to close cleanly, check the lobby messages and start again from the same room.

In a room with three or more drivers, leave the launchers open if the games lose contact during startup. The lobby can try once more with the same drivers and cars when everyone is still connected and every game has closed safely before the starting lights. If the retry fails, check each PC’s lobby message before starting again.

### Warm-up arena (Experimental)

While the lobby fills up, drivers can meet in a scrapyard bowl with swinging wrecking balls. Joining it is optional, and nothing in there counts for the race.

1. The arena is a separate download. As soon as you have opened or joined a lobby, choose **Download arena (18.9 MB)**; when it is done, the button reads **Warm up**. You need it once: an update of DiRT2VR keeps it, unless the arena itself has changed. The host and everyone who wants to warm up need it. Without it you still join the lobby and the race as usual.
2. Choose your car, then **Warm up**. The arena opens a few seconds after the host has joined the warm-up, for the host and every guest who has chosen it too, and DiRT 2 starts on those PCs only. A host can also drive there alone, even while nobody else is in the lobby yet. Guests need the host in there. If you chose **Launch in VR on this PC**, you warm up in VR.
3. Drive as you like. There is no finish to reach. In the middle, a ramp from either side leads over a steel deck and an underpass runs beneath it; at each end of the underpass the bowl rises to a high curved wall that you can drive up. The balls hang in the same place for everyone and knock cars away. Cars stay solid in the arena, also when they are slow, so you can ram each other whatever the host chose for the race: see [Points and health](#points-and-health).
4. Everyone else stays in the lobby. The host can still change the track, laps and rules, and new drivers can join.
5. When the host chooses **Start race**, the arena closes on every PC and the race starts for **everyone in the lobby**, from the arena and from the launcher. Drivers in the warm-up count as ready. **Force start** also takes guests who are still choosing.

A download that is still running when the race starts is stopped, so that it does not slow your connection. Choose the button again afterwards.

Joining later: choose **Warm up** while the others are driving. DiRT 2 starts on your PC and puts you into the arena beside them; nobody in there has to stop. Several drivers can come at the same time and go in one after the other. Until the race starts, you drive the same car model as the host in there; the car you chose for the race stays chosen. The drivers inside see on the screen who is coming, and also when someone joins the lobby. DiRT 2's own list of positions doesn't add newcomers for them; it means nothing in the arena.

Sometimes the arena can't take a new driver while it runs: after someone has left it, when a driver in there has a car from a car pack, or when one of the games doesn't accept the newcomer. Then it closes and opens again for everyone, with a notice on the screen first, no sooner than about 90 seconds after it last opened. If only the host is in there, it closes right after a 15-second notice.

To leave, press **Esc** (or **Start** on an Xbox controller) and choose **Quit to the lobby**: DiRT 2 closes, you stay in the lobby and the others drive on. Choose with the arrow keys and Enter, or with the D-pad and A. **Leave the warm-up** in the launcher does the same. If the host leaves, the arena closes for everyone; the lobby stays open. If you were there when the arena opened, you drive the car you had chosen by then.

#### Points and health

A list at the left shows everyone in the arena with a health bar and points, the best first. Your own line is marked, and below the list you see what just happened to you.

- **Points** are for driving into others, and there are more for a harder crash. Your front into another car's **side** counts double. Hitting its tail, a head-on crash, or your tail into its side count once. You only get points if you were the one driving at the other: waiting for a crash earns nothing.
- **Health** starts at 100. A hit on your side costs the most, one on your front the least, so a good attack costs you little. The wrecking balls cost health too, and give nobody points. Touches at low speed cost nothing.
- **At 0** your car is wrecked and you lose 10 % of your points. About two seconds later you are back on a free starting place with full health, and for the first three seconds there nothing can hurt you.

In the arena, damage is only visible: your car always drives normally, whatever you set for damage in DiRT 2. Dents and lost parts stay, also after a wreck. Points stay until the race starts, also if you leave the arena and come back.

Chat works in the arena even with **In-game chat** off: press Enter to type. Commands:

| Type | What it does |
|---|---|
| `/leave` | Takes you back to the launcher. For the host, it closes the arena. |
| `/start` | Host: starts the race when every guest is ready or warming up. |
| `/force` | Host: starts the race with everyone. |

All PCs need the same DiRT2VR build. If the button stays grey, the line next to it says what is missing.

### Internet lobbies (Experimental)

Use the same Experimental build on every PC. The previous 0.19.5 test build used a different sign-in method and cannot join these rooms. For private LAN play, leave **Internet** off.

#### Host

1. You need a reachable public IPv4 address. Allow the launcher through your firewall and forward **TCP 39823** on your router to the host PC only. Leave the game’s UDP ports and TCP 39822 private. Hosting may be unavailable behind carrier-grade NAT.
2. Select **HOST** and **Internet**. Choose a public nickname. To restrict browser access, enter a unique game password. Without a password anyone can join, strangers too, and the launcher warns you before it lists the lobby. See [Play safely](#play-safely).
3. Choose **Host lobby** and review the public listing. Once listed, you can use **Copy code** to invite someone privately. **The code admits its holder even when a password is set.** Share it only with trusted players. Closing the room invalidates the code.

#### Join

- **From the browser** — Select **JOIN**, enable **Internet** and choose **Refresh**. Compare tracks, driver counts and race status in the list. In Modern, use **Filter** to find a host or track. Select a room, enter a password only if requested, then choose **Join lobby**.
- **By invitation** — On **JOIN**, paste the 12-character room code and choose **Join by code**, or press Enter. There is no need to change the network switch, find the listing or enter a password. Spaces and hyphens are accepted. If a valid code stops working, the room may be full, loading or closed.

Guests do not need port forwarding. Only join hosts you trust. The host can start the game on your PC even when you haven’t marked yourself ready. Try stock cars on desktop at Shibuya first. Drive three laps, compare lobby results, then start a second event in the same room. Save **race logs** on each PC before the next start if anything goes wrong.

Cloudflare receives the host's public address, player name, track label, driver count, capacity, race state, password requirement, launcher version, build and certificate fingerprints and a one-way lookup value for the invitation. Browsing uses a Windows signing key for this installation. The public list hides IP addresses. A compatible client can request a host address before admission. The host sees guest addresses. Only play with people you trust.

The host launcher carries chat and race traffic over encrypted connections. The directory receives no password, room code or gameplay. A listing does not prove that the host is reachable. Rooms can disappear when full, loading or unable to admit another guest. A stale listing expires after three minutes. If the directory goes offline, keep existing connections open. Internet racing between separate networks is still unverified. Host upload speed and connection delays can affect all drivers.

### Joining while others race

Select a room marked **Racing** and choose **Join lobby**. The host can choose **Allow** or **Decline** in the launcher. Requests expire after a minute. If the race is loading, a departure is still being confirmed or someone has requested a return, try again later.

Once approved, you can chat, follow the drivers’ lap updates and see results. Your seat counts toward the track limit. When the current race ends, choose your car and ready up without reconnecting.

#### Driving in the current race

1. Before hosting or connecting, everyone who will start the race must select **Mid-race driving**. Choose a **two-lap stock Rallycross** event with stock cars, such as London – Battersea Bridge or Japan – Shibuya. Other events, including Landrush, start everyone together. Guests joining during those events wait for the next race.
2. The incoming player also selects **Mid-race driving** before joining. Wait until everyone has crossed the start line. If a guest disconnected, the remaining games must first confirm that the car is free. At least two drivers must still be racing.
3. The host chooses **Allow racing now**, **Next race only** or **Decline**. If only **Allow** and **Decline** appear, approval is for the next race. Keep the launcher open during loading and drive across the start line promptly.

If the race started with eight drivers and two cars are free, the host can approve both replacements. Choose **Allow racing now** for the first guest and **Queue for this race** for the second while the first is joining. If you see **Queued for this race**, keep the launcher open. Your game will start automatically once the first request is resolved and the remaining games confirm a free car. Smaller grids support one vacant car at a time.

A new driver gets a copy of the first guest’s car or takes a disconnected driver’s car. If a replacement disconnects after joining the race, wait for the remaining games to confirm that the same car is free again. The host can then offer it to another guest. Each new driver starts with zero laps. The race clock keeps running for everyone, so a late starter can run out of time.

If the first replacement disconnects during registration, the queued guest can take that car without another approval. All six remaining games must confirm the car is free before the queued guest starts. If the queued guest also disconnects during registration, wait for the six games to confirm again. The host can then choose **Allow racing now** for a new guest. The other car stays empty.

If a lap changes while the new game loads, the attempt can be cancelled. If the games cannot confirm a car is safe to reuse, the next driver waits for the next race. If the games cannot confirm that a partially registered car was removed, they may return to the lobby without results.

### Chat and race status

Use the message box to chat in the lobby. To see and send messages while driving, select **In-game chat (Enter)** before starting. This is optional on each PC. On desktop it enables DirectX 11 in the private race copy only. After the race starts, press **Enter**, type up to 200 characters and press **Enter** again to send. **Esc** cancels. Keyboard driving input is suspended while typing. The launcher keeps the conversation between races.

The roster shows each driver’s setup, readiness and race status. **Back in lobby** means the driver closed the game and kept their seat. **Disconnected** means a guest left the room. Their seat normally opens after the race. With mid-race driving enabled, the host may be able to admit a replacement sooner.

On multi-lap circuits, **Lap 2/3** means the driver completed one lap and is driving the second. The lobby shows **On track** until all games agree on the starting grid and that driver reports a crossing. Lap updates do not determine finishing positions.

After a race, each driver's game sends its own time to the lobby. **Total** is the time at the finish. **Splits** are cumulative times at earlier crossings. **Final lap** is the difference between the total and the preceding split. A driver can have a confirmed finish even if the game provided no time. A disqualification for standing still is shown separately from a disconnection.

The launchers compare the cars, liveries and driver assignments loaded on each PC. Once all games close, chat can show the finish order if the starting grids match and the games agree on who disconnected. If one game missed a finish or recorded a remote car’s previous lap as its finish, the lobby checks each driver’s own result against other games before awarding places. The lobby order can differ from the affected game’s results screen. A guest who drops out before finishing appears separately as **Disconnected (DNF)**. If the order is missing or unconfirmed, check the in-game results and save logs on each PC.

### Cars and layouts

You can leave **CUSTOM tracks** and **CUSTOM cars** on or off in **Race setup** (Classic **Launcher → Main**). Direct uses the host’s track and each driver’s car selection in the lobby. Your single-player choices stay saved.

Choose a stock Race/Practice car, an imported Ferrari F2004 or an installed external car. Drivers can choose the same model. Direct groups mixed classes for the selected event in the private game copy. Cars retain their own handling.

The host can choose stock Race/Practice layouts, Spa and installed race-capable layouts from Aspen, Smelter, Misty Loch, Nordschleife, Mizu Mountain, Pikes Peak and external packs. External layouts need a standing grid and support for each driver’s display mode. The desktop prototype is limited to solo practice.

Use **Manage** to install matching custom packs on every PC before opening the lobby. Find Spa under **GRID 2 → Spa-Francorchamps**. Direct checks custom layouts and every selected custom car. If files differ, check the pack and **Stock game folder…** on the affected PC. Reopen the lobby after installing cars. To recheck a layout, switch to a stock track and back.

### Setup and troubleshooting

**Grey lobby?** The LAN and Internet lists show open Direct rooms from other builds. Check **Status** for the version you need, install the same Experimental package as the host and refresh the list. If the version is unknown, ask the host which package they use. Entering an IP address or room code still requires a compatible build.

Very early two-player LAN rooms show a version range. Ask the host for their exact version. Hosts on older builds waiting alone may see **Connection closed** when a newer launcher checks their version. The room stays open.

Direct keeps a private cache on each PC so multiplayer changes leave your normal game intact. A first stock race at Battersea with two different cars used about 4 GB in testing. Space depends on the grid and track. Allow about 12 GB if you play many stock combinations, plus space for custom content. After two weeks without a Direct race the launcher removes the cache. Direct uses a snapshot of the selected career. Progress stays in that copy. Allow the launcher and private game on Windows Private networks. Discovery uses UDP 39822, joining uses TCP 39822 and DiRT 2 uses UDP 39001 and 39002.

Direct checks shared files, the selected stock track folder and the car models and interiors needed by the grid. Custom circuits also keep stock scenery available. **Preparing game files** shows the percentage by data size and counts the files checked and copied. Changing the grid can add files. Later races reuse verified files and replace missing or changed ones. Existing full copies still work. Keep the original game drive connected and use the same installation path.

The host waits for all PCs to finish preparation. Guests then wait for the host to open the LAN session before their games launch. During **Confirming the selected cars**, the host can end the game's 30-second selection window early if the full grid matches the lobby choices. All PCs still need to load the race before the countdown.

Direct retries the in-game search once if it finds no sessions or the number of open seats changes during the search. If the game cannot verify the host, let the private game windows close and ready up again. If this keeps happening, save the race logs on the host and the affected guest.

A failed configuration or career check blocks the start. Read the local message on the affected PC, back up your saves and restore missing or damaged files from your own backup. Choose **Check again**. To select a different career, close the lobby and open **Profile**. After a failed start, let the private games close and ready up again. A guest who disconnects can rejoin when a seat is available.

Direct allows two minutes for local launch checks and up to 12 minutes for everyone to load. After a cancelled start, a guest whose game has not closed within a minute may need to rejoin. There is no time limit on driving.

After 30 seconds without a response, Direct treats a PC as disconnected. If a guest drops out while loading, wait for the lobby to confirm the smaller grid. Once everyone is driving, the remaining drivers can continue. If all guests leave, the host can keep racing to the selected distance or choose **Return to lobby**. If the host disconnects, the other launchers ask their games to close. Quit DiRT 2 locally if it stays open.

If Direct reports that DiRT 2 stopped the clock early, the lap count shows how far you got. A partial race earns no finish time. Choose **Return to lobby** and save the race logs before restarting.

If another driver has finished and the game records that you missed the finish before the clock stopped, the lobby shows **Did not finish before the race clock stopped**. You can still return automatically. Crossing the line afterward does not earn a place or time.

When a guest quits mid-race, Direct removes their car from the track. If the launcher cannot report the exit, the car may keep moving for several seconds until DiRT 2 detects the disconnect. If a car stays on track or drivers see different cars, choose **Return to lobby** and save the race logs before restarting.

On multi-lap circuits, the lobby measures each driver’s total and cumulative splits from the host’s start when both games report their start times. If your game started its timer late, your lobby total may be longer than the time on your own screen. Your final lap takes the same amount of time either way.

On Rally and Trailblazer stages, drivers can start at different times. The lobby ranks finishers by the elapsed time on each driver's own game clock. If a game misses a remote finish, another game must confirm that driver crossed the line. The games must agree on all disconnects and DNFs. If a driver's own finish time is missing or two times tie to the millisecond, the lobby leaves the order unconfirmed.

On circuits, if a game misses another car crossing the finish line, the lobby can recover the order from the drivers’ own official finish times. Each time needs confirmation from another game. The games must agree on who disconnected, who did not finish and the relative order of the cars they saw finish. If two drivers finished within 350 ms of each other, the lobby needs two games that saw both crossings in the same order to recover those places. A driver who ran out of time or was disqualified gets no place or finish time.

If the results conflict or there isn’t enough evidence, the lobby keeps individual times and leaves the finish order unconfirmed. A warning such as **different numbers of finishers (3–4)** means one game listed three finishers and another listed four. Save the race logs on each PC before starting another race. They include long gaps between game updates, changes in the number of finishers and when a car was removed. Cars are identified by their driver number for that race.

If you lose your connection to the host while driving, your launcher asks DiRT 2 to close. Wait for the race to end, then join the same room again if a seat is available. Check your car and mark yourself ready again. The host can keep the lobby open.

### Testing Direct on separate PCs

Start on desktop with the same Experimental build on each PC. Use the [Direct lobby setup](#direct-lobby-super-experimental) above. Keep the host lobby open between races. Two PCs are enough for the first two checks.

1. **Finish a full race.** Leave **Mid-race driving** off. Use stock cars at Shibuya or Battersea Bridge, with **Laps** set to **3**. Check that everyone sees the same cars moving. Finish all three laps and wait for the games to return. Compare the order, totals, splits and final laps in each launcher's chat.
2. **Change events in the same room.** Try Rally or Trailblazer. With staggered starts, compare elapsed times even if someone crossed the line first. Try another circuit and check that the previous results do not carry over. For custom tracks, install matching packs on every PC first.
3. **With three or more PCs**, have one guest quit DiRT 2 after the start. Keep the launchers open. Check that the car disappears and the others finish without awarding that guest a place. Once back in the lobby, have the guest ready up again. If their launcher lost contact, have them rejoin the same room first.
4. **Try a late join separately.** Close the room and enable **Mid-race driving** on every PC before reconnecting. Start a **two-lap stock Rallycross** race with at least two drivers and a free seat. Have another guest request entry just after everyone crosses the start line. Follow [Driving in the current race](#driving-in-the-current-race). Check that the newcomer starts with zero laps and everyone else's clock and progress continue.

To test a replacement, start with three or more drivers. Once a guest quits and the remaining games confirm the vacancy, have a new player request that car. Check that the replacement starts with zero laps and the original drivers keep their progress.

Earlier builds raced on two PCs. Eight games on one PC completed a five-race test with guest departures and returns. Please also check automatic return, custom tracks, in-game chat and VR on separate PCs.

**If something goes wrong**, quit DiRT 2 and choose **Save race logs…** on each PC **before starting another race**. Include each ZIP in a [report](https://github.com/preseznik/DiRT2VR/issues) with the build number, host and guest names, track, cars, lap count and what each driver saw. For slow starts, note whether the delay was during **Preparing game files** or after the game opened. The logs include lap reports, results, car registration and removal events, and a starting grid comparison when available.

Leave **Record lap telemetry** off to keep your usual motion feed. Enabling it redirects the game's motion output away from an external dashboard or rig for that race.

## XLLN (In-game LAN)

Turn off **CUSTOM tracks** and **CUSTOM cars** before hosting or joining through the game’s LAN menu. To race on supported custom tracks, use the [Direct lobby](#direct-lobby-super-experimental) in an Experimental build.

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
