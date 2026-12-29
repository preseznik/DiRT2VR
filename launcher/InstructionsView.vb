Imports System.Drawing
Imports System.Windows.Forms

Friend Module LauncherHelp
    Friend ReadOnly Titles As String() = {"Getting started", "Desktop graphics", "VR rendering", "VR HUD", "Controls", "Multiplayer", "Recovery & updates", "Advanced", "VR seat position", "Custom cars", "Custom tracks", "Appearance", "Profiles"}
    Friend ReadOnly Pages As String() = {
        "Launch
Modern opens on Quick drive or Race setup. Classic opens on Main. Replays contains saved recordings and recording options. Launch plays on your monitor. Launch VR asks for OpenXR (system default, including VDXR) or SteamVR. Check Remember my choice to skip the prompt next time; change it later under Settings → VR runtime, or select Ask every time. Start the selected headset software and connect your headset first. VDXR remains experimental; startup centering, controls and desktop-window visibility have passed player checks.

Leave the launcher in front while VR loads: it stays visible until the actual game window is ready to come forward. Initial centering waits for headset tracking and runs again on entering cockpit view. Sit in your normal driving position. F10 recenters manually and F9 switches to the flat virtual screen with default bindings. VR enters races in cockpit view automatically. Menus use the virtual screen by default; Advanced → VR graphics has an optional 3D menus switch. Pause screens remain flat.

Direct practice and Race
Practice is solo; Race adds 1–7 AI opponents. Mixed opponents draw from all installed classes; Same class uses your car's game-defined class. Laps apply to circuits; point-to-point stages are one run. Custom events do not award career progress.

Race start defaults to Automatic: stock Rally and Trailblazer stages use Rally (staggered), with separate starts and elapsed-time standings. Grid race starts everyone together and remains available on rally stages. Other tracks use grid starts. External CUSTOM tracks can offer Rally (staggered), Grid race, or both with their own opponent limits. An explicit staggered choice requires a compatible stage. Saved replays retain the format they were recorded with. Spillway Short passed a desktop start, timing, finish, replay and Restart check; broader stage and VR acceptance is pending.

Car class filter
Use Class above either car picker to show All installed stock cars or just Rally, Rallycross, Trailblazer, Raid T1, Stock Baja, Class 1 Buggies or Trophy Trucks. Choosing a class keeps the current car when it matches, otherwise selects the first match. The grade stays unchanged. Reopening the launcher starts at All. CUSTOM cars disable this filter. Mixed opponents still draw from all installed classes.

Car grade
Choose Rookie, Pro or All-Star beside the stock-car picker. The grade applies to you and all AI opponents in Direct practice and Race, including staggered rally and CUSTOM tracks, on desktop or in VR. Rookie is the default. CUSTOM cars keep their own specification. Save settings or launch to keep your choice. Saved replays retain their recorded grade. Normal Launch, LAN and career upgrades use the game's own selections.
The stock list includes the prize cars: MG Metro 6R4, Dallenbach Special, Ford RS200 Evolution, Mitsubishi Pajero Dakar 1993, Toyota Stadium Truck, 1995 Subaru Impreza WRX STI and Dodge Power Wagon. Their installed assets are available to Direct practice and Race independently of career unlocks. They also have individual VR seat settings. Career progress and garage ownership are unchanged.

Vehicle setup
Vehicle setup… opens gear ratio, downforce, suspension, ride height, differential and brake bias, with the same five positions as the game. Enable Use this setup for direct launches, adjust the bars and Apply. Save settings or launch to keep it. Reset to centre restores the middle positions; unchecking the option uses the game's setup. This setup is shared across stock and custom Direct practice and Race, desktop and VR. Normal Launch, AI cars and career saves are unchanged.

Finishing
Use Up/Down to select choices in the pause and finish menus. Full Replay plays the completed run from the start, then returns to the finish menu. Use F1 to pause/resume playback. Esc (keyboard) or B (Xbox controller) opens the replay pause menu; press it again or choose Continue to resume from the same point. Full Replay starts over; Exit replay returns to the finish menu. You can watch it again until restarting or leaving the event. It is unavailable if recording is off or the game could not keep a complete recording. Restart repeats the event. Next event opens a panel where you choose Practice or Race, discipline, track, car, opponents and laps; Up/Down choose a row, Left/Right change it, Enter, A or a wheel's Menu Select button on Start event restarts the game straight into that event, and Esc, B or a wheel's Menu Back button cancels. It lists stock tracks and cars; the launcher keeps its own selection. Return to menus closes the game and reopens Normal Launch in the same Desktop or VR mode. Quit in the custom pause and finish menus exits the game without reopening it; Alt+F4 also quits. Temporary session files are restored after exit.

Saved replays
In Launcher → Replays, switch Record full replays ON before launching Direct practice or Race. It starts OFF, including after updating; changes save immediately and apply on the next launch. OFF skips full-race recording and saving while keeping instant replay, rewind and saved-replay playback available. Normal Launch retains the game's own replays.
With recording on, Full Replay is available in the finish menu and Save last replay keeps the completed run in the library. Auto-save completed runs starts off; enabling it keeps every completed attempt. Otherwise the latest unsaved run is replaced when another run finishes. Auto-save is unavailable while recording is off.
Play or Play in VR checks all recorded cars and the track before launch. Files are compressed automatically; Open folder shows their location in this installation's local DiRT2VR user-data directory. Delete removes a selected saved replay. Auto-save has no storage limit. This experimental player only supports recordings made by this installation; Normal Launch recording and replay sharing are not supported yet.
If the launcher says that a saved replay can't be played, check for a mod that changed the car's cameras after the recording and undo it. Some older recordings lack portable particle-effect data; record a new run with the updated launcher.

Saving settings
Save settings, then launch a new session. Quit the game normally so temporary files are restored. The background manager keeps running if you close the launcher window.

Startup options
Skip startup logo movies affects single-player launches. LAN ignores it to preserve the game's content checks. Skip introduction applies to LAN's opening movie/tutorial; it keeps profile creation and does not undo saved career progress.",
        "Borderless fullscreen
Fills the primary monitor at its current desktop resolution. It applies to desktop Normal Launch, Practice, Race and HOST/JOIN, not Launch VR. The VR mirror remains windowed. Windows resolution and refresh rate stay unchanged. A higher resolution may cost performance.

Resolution
The window's size when the game runs in a window, or the screen mode in exclusive fullscreen. Game setting keeps the resolution chosen in DiRT 2. The list has your main monitor's sizes up to the desktop resolution. Choose windowed or fullscreen in DiRT 2's own graphics options. Borderless fullscreen always uses the desktop resolution, so the list is greyed out while it is on. If your monitor lacks the chosen size, the game's own resolution is used and the launcher tells you. VR and Direct lobbies are not affected. Save and relaunch to apply; the original resolution is restored after play.

VSync
On by default for desktop play, independently of borderless. Turn it off to allow uncapped rendering. The preference is temporary and the original game setting is restored after play. VR keeps its own timing and VSync setup.

Bloom
Adds a soft glow around bright areas. On keeps the game's existing effects; Off removes the glow without disabling colour grading, exposure adjustment or shadows. Desktop and VR have separate choices, both On by default. Save and relaunch to apply. Works with Normal Launch, Practice, Race, custom tracks and HOST/JOIN. Original effect files are restored after play; use Restore original files if recovery is interrupted. Separate custom-track lighting choices are retained.

Desktop shadow distance
Game preserves the native range. Choose 160–640 m in 80 m steps to extend distant desktop shadows while retaining nearby detail. Requires DX11 and shadows enabled in the game. Longer ranges can reduce distant sharpness and performance. Check Also apply in VR to share this outer range with VR; it starts off and requires VR Shadows to be on. Game keeps the native outer range. VR Detailed distance controls nearby detail separately. Save and relaunch to apply.

Filters
Graphics opens on Main; Filters contains Desktop and VR preset choices. Original keeps the track's look. Choose New or Save as, name the preset, then edit its Day and Night adjustments. Selecting a preset in the editor, creating one or importing one also selects it for both Desktop and VR. You can choose different presets with the two launch selectors afterward. Save settings and relaunch to apply; there is no live preview.

Natural gives gentler colour and bloom with the image tint removed. Vivid strengthens colour, contrast and bloom; Muted reduces them. Each includes Day and Night adjustments, leaving gamma and exposure unchanged. These are starting points relative to the track's look. Original remains the default. Use Save as to customize a built-in preset.

100% preserves each track's value; brightness offset 0 and tint Off preserve their original values. Reset adjustments resets the displayed Day or Night variant. Exposure controls scale native game values; their visual response still needs comparison testing. VR motion blur stays disabled. Main's Bloom Off overrides preset glow settings. Differing presets in LAN and headset appearance still need testing; use Original if problems occur.

Import and Export use DiRT2VR preset JSON, not game XML or Assetto Corsa ppfilters. Presets are shared by this Windows account. Rename and Delete manage custom presets; select and save another preset before deleting one used for launching. Built-in presets cannot be changed; importing an exported built-in creates an editable copy. Changing the edited preset offers Save, Discard or Cancel for unsaved adjustments.

Depth of field
Graphics → Main → Supported track effects has a Depth of field checkbox for supported Pikes Peak layouts. On preserves their distance blur for every car; Off keeps the scene sharp. Save and relaunch. Other tracks retain their original effects, and original files return after play.

Road sheen (Experimental)
Graphics → Main has separate Desktop and VR controls. Use track default preserves the installed look. On supported Nordschleife and Misty Loch tracks and replays, uncheck it and choose 0–100%: 0% is matte, 10–25% gives a milder highlight and 100% uses the full-strength Nordschleife reflection response. Rebuilt Misty Loch tracks default to 10% in all three lighting conditions and retain mountain sun occlusion at every setting. Older Misty Loch builds need a rebuild for the new default and slider support; later slider changes only require saving and relaunching. Other tracks, cars, glass and water are unchanged. Original track files return after play. Restore defaults selects Use track default for both modes.

Anisotropic filtering
Desktop and VR have independent Game, Off, 2×, 4×, 8× and 16× choices under Graphics → Main. Game is the default and preserves native filtering. Higher levels can keep road and scenery textures clearer at shallow angles; Off uses ordinary trilinear filtering for these surfaces. Overrides require DX11 and apply to menus, driving and replays, including VR's flat screen. Save and relaunch. No track rebuild or driver-profile change is needed; compare appearance and performance on your setup.

Frame rate
Driver settings, Windows and your monitor can affect frame rate and presentation. Borderless uses the game's windowed rendering path; it does not guarantee a particular frame rate.

First launch and recovery
If the game has not created a graphics file yet, use Normal Launch once before applying display overrides. If Windows rejects a borderless window change, the launcher reports a warning and keeps ordinary windowed play available. Alt+Tab and minimization remain available.",
        "VR render scale
How much detail the game draws for each eye, 50–300%. 100% (the green notch) gives the game image as many pixels as your headset's recommended eye image, read at each VR launch; the image stays 4:3 because DiRT 2 also shows its menus on it. For example, a Valve Index's 2016 × 2240 eye gives 2454 × 1840 at 100%. Higher can be sharper but needs more GPU power and memory; lower is faster but softer. The picture sent to the headset always uses its recommended size. The game supports up to 4800 × 3600; a higher scale is limited to that, and the launcher says so. Before the first VR launch, 100% is 1600 × 1200.

Graphics shows the size it will render and your headset's size from the last VR launch, plus the last launch's measured game and headset dimensions. A mismatch means the game did not retain the requested size; the apparent mirror window size alone is not proof. Enable diagnostic logging before a troubleshooting run to record startup size changes.

Anti-aliasing (MSAA)
VR uses its own Off / 2× / 4× / 8× setting. Default: 2×. Higher values smooth edges but cost memory and GPU time; 4× and especially 8× may make VR unstable in this 32-bit game. Reduce MSAA first if VR crashes. Your desktop MSAA is restored after play.

Texture filtering and road sheen
Graphics → Main also provides independent VR Anisotropic filtering and Road sheen controls. Game filtering and Use track default sheen preserve the original choices. See Desktop graphics for the available values and supported tracks; changing the VR controls does not change their Desktop selections.

Field of view
100% retains the full view. Lower values crop peripheral vision and reduce render resolution proportionally, without stretching the image. Nondefault crops still need broader headset testing.

Mirrors and scenery
Car mirrors may be forced on or off. Tree detail and Object detail use the game's presets; Game preserves your settings. Higher levels keep detailed models farther away, at a performance cost. VR also extends short scenery ranges and keeps nearby cars detailed when you look sideways or behind. Distant cars retain normal detail reduction. VR also draws grass farther away and delays tree/bush detail changes. Trackside props such as tire stacks and flags also stay detailed farther away. This experimental change may cost performance. Some authored visibility limits remain; compare performance on the same section of track when increasing detail.

Headset refresh rate
Set refresh rate in your headset software before launching. The launcher can show the last reported rate, not a live measurement. Desktop VSync does not select headset Hz.

Shadows (experimental)
Off removes VR shadows, like the game's Ultra low option. On includes the cockpit trackside-shadow visibility fix. Shadow quality offers Game (your saved quality), Low, Medium and High. Higher quality costs more performance. Detailed distance defaults to the recommended 14 metres. Longer distances, up to 60 metres, extend detailed road shadows but can cause rapid shadow flicker on walls and scenery. Return to 14 metres if that happens. To extend the outer range too, choose Desktop → Shadow distance and check Also apply in VR. Save and relaunch VR to apply. These shadows remain experimental; desktop settings are unchanged and original graphics settings are restored after play.

Bloom
Adds a soft glow around bright areas. On keeps the game's existing effects; Off removes the glow in VR, including its flat virtual screen. This is separate from shadows and does not disable exposure adjustment or colour grading. Default: On. Save and relaunch VR to apply; the Desktop choice is independent. Works with all launch modes and custom tracks, retaining their separate lighting choices. Original effect files are restored after play.

Crowds (experimental)
Crowds are off by default in VR. Enable Graphics → Main → VR rendering → Crowds, save and relaunch to show spectators using the game's saved crowd quality. This adds rendering work; crowd animation and stereo appearance need broader headset testing. Desktop crowd settings are unchanged. This cannot add spectators to custom tracks that do not include them.

Particles (experimental)
Particles are off by default in VR. Enable Graphics → Main → VR rendering → Particles, save and relaunch to show dust, kick-up, sparks and the water splashing over the windscreen, at the game's High particle quality. Particles need more memory than DiRT 2 normally has, so a VR session with particles also applies Large Address Aware (Advanced → Memory), even when that option is off; the original game program is restored after play. Desktop particle settings are unchanged.

Sounds stay in place
Graphics → Main → VR sound → Sounds stay in place keeps every sound where it comes from when you turn your head. It is on by default, which is right for headphones and the headset's own earphones. If you listen through loudspeakers in the room, turn it off: they stand still by themselves. The co-driver, wind, HUD sounds and race music are unchanged. Save and relaunch VR to apply.

Rendering baseline
VR reduces motion blur, with particles, crowds and shadows off unless enabled in the launcher. Temporary graphics changes are restored after play. Changing crowds only inside the game does not change the launcher's choice for the next VR session.",
        "Distance
Choose 1–20 metres in 0.5 m steps. This changes stereo depth while keeping text at the same apparent size. Default: 1 m.

Follow view
Off keeps the HUD fixed relative to the car. On keeps it in front of your head. Recenter resets your seated position and horizontal direction, without baking head tilt into the view. It keeps your saved seat adjustment and places the fixed HUD ahead. When looking almost straight up or down, it keeps the previous horizontal direction.

Show
Choose gauges (speedometer, gear and revs), lap/time, race position, route map and stage progress. Gauges default off; the other areas default on. These are masks over the standard race HUD, so overlapping elements in the same area are also hidden.

Scope
These options affect the cockpit HUD, not the centre of the view, desktop HUD, menus or virtual screen. Save and relaunch VR to apply. Alternative HUD layouts and nondefault distances still need broader headset testing.",
        "Controls tabs
General contains cockpit animation and chase-camera settings. VR contains Toggle VR and Recenter. Driving opens the driving-controls editor. Seat contains Open seat adjustment and the collapsed optional bindings. Replay opens replay-control bindings. Switching tabs cancels an unfinished binding capture and retains your other edits.

Replay controls
Controls → Replay → Configure replay controls binds play/pause, rewind, fast-forward, camera changes, lap jumps, replay exit, flashback resume and chase zoom. Unassigned native actions keep the game's controls. Custom zoom supports keyboard and Xbox inputs; native playback bindings also support wheels. Save and relaunch to apply. Flashback resume works only where the game allows it; save full recordings through Launcher → Replays instead of the native Save Replay action.

With Free look enabled under General, Xbox left-stick up/down, Page Up/Page Down or the mouse wheel zoom in chase replays, including paused playback. The right stick or mouse orbits. Select replay views with F8/F7 or Xbox RB/LB by default, rather than the driving Change camera control. Other replay camera types do not support custom orbit or zoom.

Chase camera (experimental)
Free look hides the mouse pointer over the game picture while driving in chase view. Pause, menus, other views, window borders and switching apps restore it. The pointer is not locked to the window.

Scroll forward to zoom in, backward to zoom out. No mouse button is needed. Free look must be enabled. General → Chase camera → Maximum zoom out sets the farthest distance from 180% to 1000% of normal, in 10% steps. The default is 180%; try 500% or 750% for a wider view. The closest distance stays at 60%. Replay stick/key zoom shares this limit. Save settings and relaunch to apply. Field of view stays unchanged; the game still checks for obstructions. Changing chase views or starting another session resets the distance. The range above 500% still needs player testing.

Hold the right stick pressed in (R3) to look behind the car with Free look enabled. Release it to return to the normal chase angle, even while stopped. This temporarily takes priority over mouse and stick orbit movement.

Enable General → Chase camera → Free look, save settings and relaunch. Choose Hold left, Hold right (default) or Always on with the mouse-icon buttons, or use an Xbox-compatible controller's right stick. Always on needs no mouse button held. The camera stays at the chosen angle while stopped; when moving it returns behind the car after mouse/stick movement stops. Enable Keep camera angle beside Free look to retain your chosen angle relative to the car while driving and in chase replays, then save settings and relaunch. This option starts off; R3 look back still returns to the normal chase angle when released. Input is suspended in menus, pause and when another window has focus. Mouse and right-stick sensitivity are independent. Invert vertical reverses up/down for both. Desktop requires DX11. VR driving requires Advanced → VR graphics → 3D beyond the cockpit; replay 3D uses the separate 3D chase replays switch. Only genuine chase views are affected. Desktop controls and VR chase-replay orbit/zoom have passed player checks.

VR shortcuts
Click a keyboard binding, then press a key with optional Ctrl, Alt or Shift. Click a controller cell to replace it, + to add another, or × to remove it. Assign one button or a two-button combination on the same device. Release the buttons to finish. Escape cancels. Multiple devices may be assigned.

Button conflicts
Controller buttons still reach DiRT 2. Avoid combinations that also trigger driving or menu actions. Disconnected assignments are kept; Xbox slot changes may require selecting the controller again.

Driving controls
Xbox preset also fills missing keyboard bindings with the game's default keys, while preserving your custom keyboard assignments. Apply the preset again and save if an earlier preset left keyboard controls blank.

Wheel rotation… requires Steer Left and Steer Right bound to your wheel. Set Physical wheel rotation to the lock-to-lock range in your wheel software (SEN on Fanatec). In-game steering range sets how far you turn for full steering lock and works with cockpit matching on or off. With launcher driving bindings enabled and both directions on the same axis, Match cockpit wheel 1:1 (hide driver) lets the cockpit wheel follow yours even past full steering lock and hides the driver. Choose Apply, Save driving controls and relaunch.

Transmission (experimental) uses Automatic, Manual sequential, Manual H-pattern or Manual H-pattern + clutch for your car in every launcher mode, without changing your career's saved setting. + clutch needs a Clutch binding. Use game setting keeps the saved choice; the Ferrari F2004 always uses sequential. Save and relaunch to apply.

Save preset… stores the current bindings, calibration, wheel matching and transmission choices in a named file shared by your installations on this Windows account. Load preset… replaces the editor's settings. Choose Save driving controls to use the preset or Cancel to keep your previous controls.

Direct practice and Race load the existing profile's controls. Already-signed-in accounts continue straight to the event; otherwise, sign in when GFWL asks. Canceling sign-in or a career-load error ends the launch without creating a replacement save. Live device input shows axes, pressed buttons and POV hats for the selected device without changing bindings; pressing a bound input lights up its row in the bindings list. A wheel's D-pad can be bound to Menu Up/Down/Left/Right: press straight in one direction. Refresh after connecting a device. These are raw readings before calibration; resting pedals can read at either end of an axis. Configure driving controls opens the optional editor for driving and menu actions. Pause and Menu Start Button are separate. Bind both to Start on your wheel or controller. If the title screen ignores the button, press Enter on the keyboard. Menu Select confirms, Menu Back cancels and Menu Up/Down/Left/Right navigate. Xbox preset includes these assignments. Unassigned actions use the game's saved controls; an assigned action replaces its saved bindings. Keyboard capture accepts Escape; use Cancel to leave without assigning it.

Cockpit animation (experimental)
Remove artificial steering corrections reduces twitch in the original wheel and hand animation. Off by default. Desktop requires DX11. Select cockpit view yourself. Handling and force feedback stay the same. For full wheel travel, use Match cockpit wheel 1:1 under Configure driving controls → Wheel rotation…. Save and relaunch to apply.

Steering comparison
Use the same car/event for three runs: main option off; main option on with Observe only checked; then Observe only unchecked. Observe only keeps the original animation values while running the diagnostic hooks. Enable Settings → diagnostic logging to record the last two runs. Hold centre, turn slowly left/right, then drive over rough ground. Save and relaunch between runs. Diagnostics are bounded and do not enable logging by themselves.

Deadzone resets
Enabled launcher assignments and calibration reapply on every launch. The editor shows dead zone and saturation beside each controller assignment. Newly bound wheel, pedal and Xbox trigger axes start at 0% dead zone; Xbox thumbsticks start at 20%. To retain zero steering deadzone on older assignments with launcher bindings, set Calibration to 0% for both Steer Left and Steer Right, then Save driving controls. Alternatively, disable launcher bindings and use the game's saved controls. If a reset persists with overrides disabled, report the wheel model, launch mode and whether the game's Save Profile action retains the setting across two launches.
Force feedback → Keep on is on by default. For wheels DiRT 2 doesn't recognise, such as the Logitech G920, its force feedback option is off again at every launch; Keep on switches it back on at the start of each race in Normal, Direct and LAN sessions (DX11). To keep it off, turn Keep on off. Save and relaunch.

Analogue capture
Leave axes at rest before starting, then move the requested axis deliberately. Small movements are ignored. Follow the wizard prompts for steering directions and pedals.

Applying changes
Save settings and start a new session. Resizing the launcher keeps unsaved assignments and an active capture intact.",
        "XLLN (In-game LAN) — HOST
Choose Desktop or VR, then create a lobby in the game's Multiplayer / LAN menu. The launcher lists this PC while its HOST game runs; that status does not confirm an open lobby or a player count.

JOIN
Select an available host and choose Desktop or VR. Finish joining in the game's Multiplayer / LAN menu.

Direct (Experimental builds only)
Select an existing career on Profile. Direct caches shared files and adds tracks and cars as needed. Allow about 12 GB per PC for the full stock catalog. Open Drive → Multiplayer → Direct, or Multiplayer → Direct in Classic. The lobby is inline. For LAN, choose HOST on one PC. On the other PCs choose JOIN, then select a host or enter its private IPv4 address. The selected grid allows up to eight drivers, including the host. Drivers can choose the same model or mix car classes. Use matching custom packs and the same build on every PC. Each driver can select Launch in VR on this PC.

For Internet play, hosts select HOST and Internet. The host needs a public IPv4 address and TCP 39823 forwarded to this PC. Choose a public nickname and leave the password blank for an open lobby. Use a unique game password to restrict browser access.

On JOIN, select Internet and Refresh. Choose a room, enter the password only if asked and choose Join lobby. Alternatively, paste the private room code on JOIN and choose Join by code. The code finds the room and admits you without the password. Keep codes private. Only play with trusted drivers. The host carries the race traffic. Internet racing across separate networks still needs testing.

Everyone starts together by default. To try a late join or replacement, select Mid-race driving on every PC before hosting or joining. Use a two-lap stock Rallycross event and stock cars. The host can allow a guest to drive now or wait for the next race. If an eight-driver race has two vacant cars, choose Queue for this race for the second guest while the first is joining. If a replacement disconnects after joining, the host can offer that car again once all remaining games confirm it is free. Each new driver starts with zero laps while the race clock keeps running.

Mark everyone ready and choose Start race. Enable In-game chat before starting to use Enter to type and Enter to send. Esc cancels. Quit the game to return to the same lobby. Earlier builds were driven on two PCs. Mid-race driving, larger grids and automatic return have been tested on one PC. They still need testing across separate PCs. In-game chat and VR also need live checks.

Network and career
All PCs need the same local network. Allow DiRT 2 on the Windows Private network if prompted. LAN uses the career selected on Profile. Current game career uses your normal save; no import is needed. Graphics settings stay shared.

Startup movies
LAN ignores Skip startup logo movies to preserve the original multiplayer content checks. The separate Skip introduction option can bypass the opening tutorial while preserving profile setup.

Compatibility
Desktop two-PC racing through results has been confirmed. Broader multiplayer VR and wheel hardware coverage still need testing.",
        "Restore original files
Close the game, then choose Restore original files. Interrupted sessions are recovered before the next managed launch. Unexpected file edits are preserved and reported as conflicts.

Read-only files
The launcher temporarily handles read-only game files and restores their original protection afterward. If recovery reports a file in use, close the application using it and retry. Other access-denied errors identify the affected file; Windows folder permissions are not changed automatically.

Diagnostic logging
Off by default. Enable it in Settings and save before troubleshooting, then turn it off afterward. Open logs shows the log folder. Failed custom-track and car builds save custom-build-error.json with the build identity and error details; the error message includes its location. Cancelled builds do not create failure reports. Recovery records remain available even when logging is off.

Moving built packs: select a custom track or car, then Manage → Export pack ZIP… with DiRT 2 closed. Track ZIPs include all installed layouts. On the destination PC, close the game and drop the ZIP on an up-to-date launcher, or choose Install ZIP… in CUSTOM tracks; no rebuilding is needed. Supported packs keep their normal categories and external packs remain External. Compatibility checks and mode limits still apply. Settings and careers are not exported.

Guided headset tests
When a test card is shown, press Enter to type a reply, then Enter again to save it locally for the tester to read. Escape cancels. Keep the game focused and the car stopped while typing; the race continues. Replies are available only in explicitly enabled test sessions.

Updates
About shows the installed version, Stable/Experimental channel, build and GitHub update controls. Include experimental releases is off by default and saved immediately; it controls both startup notices and manual checks. Enabling it includes newer experimental and normal releases. Disabling it does not replace the installed build. Experimental builds offer Return to stable…: this asks before installing the latest normal release, even if older, and disables experimental updates. Launcher settings and bindings are backed up under updates/rollback-preferences in the installation user-data folder; your career is not reset. Close the game before updating. Downloads are verified before setup opens; settings are retained. Windows may ask for administrator approval. ZIP installs become installer-managed when updated through setup.

The launcher checks temporary files at most daily while idle: older installers (keeping the newest and recent downloads), abandoned track builds older than one day, and logs older than 30 days (keeping the latest 10 sessions). Settings, bindings, profiles, presets, installed tracks and recovery backups are kept. Cleanup skips active operations and never asks for administrator approval.

Documentation
The installed README covers setup and links to the player guides in the DiRT2VR\guide folder: controls, graphics, custom tracks, recovery and current limitations. GitHub Releases contains published installers and ZIP packages.",
        "Large Address Aware (Experimental)
Advanced → Memory → Large Address Aware (LAA) lets DiRT 2 use up to 4 GB of address space on 64-bit Windows. VR sessions with VR rendering → Particles on apply it too, even when this option is off. It may help crashes when loading another race, but does not fix every crash or increase VRAM. Off by default. Save settings and launch again to apply to desktop or VR.

The launcher backs up the supported executable and restores it after the session. After an interrupted session, close the game and use Restore original files. An exact LAA patch installed separately is left unchanged. Compatibility with every setup is not established; turn this option off if it causes problems.

3D beyond the cockpit (Experimental)
Advanced → VR graphics → 3D beyond the cockpit adds headset 3D and head tracking to supported bonnet, bumper and chase cameras. Off by default; save and relaunch VR to apply. Use the game's Change camera control to switch views. Toggle VR still returns to the virtual screen. Desktop play is unchanged.

Trailer menus and replay 3D have their own switches. Loading screens, dialogs and movies stay on the virtual screen. Seat adjustments apply only inside the cockpit and are retained when you change cameras. Chase cameras retain the game's movement and may be less comfortable than the cockpit.

3D menus (Experimental)
Advanced → VR graphics → 3D menus adds stereo depth and head tracking to the interactive trailer interior and exterior. It is off by default and independent of the driving and replay 3D options. Save and relaunch VR to apply. Use the usual game controls to navigate; Toggle VR (F9 by default) returns to the flat screen. Loading screens, movies, pause screens and unsupported views stay flat. Seat positions and racing HUD masks do not affect the trailer. If the title screen blurs after Press Start, use Toggle VR (F9 by default) to read the Autosaving prompt on the flat screen. Choose OK, then toggle back. Menu camera animations still move the view, so turn this option off if uncomfortable. Interior and exterior menus, text readability and window reflections have been checked in VDXR. Returning from a race still needs acceptance.

Extended grass distance
Advanced → Graphics → Extended grass distance lets dense grass reach its normal distance instead of stopping abruptly near the camera. It is on by default for desktop and VR and uses some extra memory. Turn it off and relaunch to use DiRT 2's original grass budget if you notice stuttering or crashes.

Paddock zoom (VR)
With 3D menus on, Advanced → VR graphics → Paddock zoom lets you scroll the mouse wheel forward, or push the Xbox right stick up, in the paddock outside the RV to move your view closer to your car, up to 3 m; scroll back or pull the stick down to return. It resets when the game cuts to another shot. Off by default; save and relaunch VR.

FPS + GPU usage (VR)
Advanced → VR graphics → FPS + GPU usage shows a small panel below your view in the headset, updated once a second. FPS counts frames the game submits, not headset refresh or reprojection. GPU usage is the busiest engine on the game's graphics card, including other apps; N/A means Windows could not provide a reading. Off by default; save and relaunch VR. Desktop play ignores it.

3D chase replays (Experimental)
Enable Advanced → VR graphics → 3D chase replays, save and relaunch VR. Chase, driver (cockpit), hood and bumper views have stereo depth and head tracking. Switch views with F8/F7 or Xbox RB/LB by default. Replays start in near chase.

3D cinematic replays (Experimental)
Turn on 3D cinematic replays as well to start on the cinematic shots and see them in 3D. Turn your head to follow cars from trackside. Cameras on the car move with it. This option is unavailable in LAN. Toggle VR returns to the flat screen.

Enable Controls → General → Chase camera → Free look for replay orbit and zoom on desktop or in VR. The existing mouse/stick settings apply. Xbox left-stick up/down zooms chase replays; Page Up/Page Down and the mouse wheel also work. Configure playback and custom zoom bindings under Controls → Replay. Custom zoom supports keyboard and Xbox inputs; native playback controls also support wheels. Save and relaunch to apply. Paused playback holds your angle; game menus and loss of focus suspend input. Normal Launch retains the game's replays. Full Replay in the direct-launch finish menu uses the same 3D chase replays option.

Background play (Experimental)
Advanced → Gameplay → Keep running when unfocused targets automatic pauses when switching to another app, including replays. Off by default; save and relaunch. You can still pause manually. Use windowed or desktop borderless mode; exclusive fullscreen may suspend rendering when minimized. Desktop replay playback and manual pause have been checked; driving and VR background behavior still need acceptance.

Experimental rewind
Advanced → Frame-rate-independent rewind → On (Experimental) is off by default. Save settings and launch a new session to apply it. It works in single-player Normal Launch, Direct practice and Race, for desktop and VR. LAN ignores this setting. Desktop play requires DirectX 11.

What it does
At high frame rates, the original game fills its rewind buffer faster. This option records up to 60 snapshots per second while the game continues at its normal frame rate. It does not cap gameplay FPS or change headset refresh rate, and it does not need diagnostic logging.

Rewind duration
The available duration still depends on the game's buffer and event; this does not provide unlimited rewind. Full-race recording has a separate switch under Launcher → Replays. Turning that switch off does not disable instant replay or rewind.

If something looks wrong
Turn the option off, save and relaunch. Report the event, car and whether the problem happened during rewind or after resuming. The game executable on disk is unchanged.",
        "Adjusting your seat (Experimental)
Press Tab in the cockpit to open Seat position. In single player, the panel pauses the race in VR and in desktop Direct practice and Race. Look for Race paused on the panel. Save or cancel to resume. Multiplayer keeps running. Stop the car before adjusting if the pause indicator is absent. The VR panel stays where you opened it and works even with the racing HUD hidden.

Keyboard and Xbox
Up/Down raises or lowers the seat. Left/Right moves back or forward. Hold Shift (Xbox X) to move sideways instead. Enter (A) saves; Escape (B) cancels. Tab saves and closes. Recenter keeps your seat position.

Wheels
Bind Open seat adjustment in Controls. Your wheel POV hat navigates the panel, and the wheel's Menu Select and Menu Back buttons from Configure driving controls save and cancel unless you assign Panel save and Panel cancel; assign Panel sideways modifier to a wheel button. Keyboard controls remain available. Assigned seat shortcut buttons are reserved in cockpit VR, including both parts of a pair. Panel navigation buttons are reserved while the panel is open; unrelated driving controls keep working.

Universal or per-car positions
Graphics → Cockpit seat provides Height, Forward/back and Left/right sliders, plus Reset seat position for the selected car. Positions for switches between VR and Desktop: each keeps its own positions. Desktop positions move the desktop cockpit view (DX9 or DX11, LAN games included), and in Desktop mode Field of view (desktop) also sets the cockpit view angle for every car: DiRT 2 uses 52°. In desktop Direct practice and Race, the seat panel shortcut (Tab) also opens the seat panel in the cockpit view: arrows move the seat, Page Up/Page Down change the view angle, Enter saves. With a controller, bind Open seat adjustment under Controls → Seat; the D-pad moves the seat and RB/LB change the view angle. Save settings before launching. Positions are saved per car, including cars selected through the normal game menus. Enable Use universal seat position for one shared position in every car. The car picker is disabled; launcher sliders/reset and in-game adjustments then change the shared position. Your individual car positions stay saved and resume when you turn the toggle off. Mode changes apply on the next launch. Positive values mean up, forward and right. Adjustment is limited to 50 cm each way; extreme positions can expose missing cockpit geometry.

Separate shortcuts
Controls also provides six optional seat movement bindings. These are unassigned by default and save automatically when movement stops. In the panel, Save keeps the preview; Cancel, leaving cockpit VR or changing cars discards it. In per-car mode, adjustment is disabled if the car cannot be identified. Universal mode does not need a car identity.

Current testing
Seat adjustment is experimental. Start with small changes and recenter from your normal seated position before adjusting further.",
        "Custom cars (Experimental)
Check CUSTOM cars beside either Car selector to list supported conversions. It works independently of CUSTOM tracks. Ferrari F2004 is the first supported profile, built from your local Assetto Corsa car folder. Close DiRT 2, then choose Build/import. The launcher detects the source folder; Manage provides Choose source folder for another location. Conversion generates the car and V10 audio locally and preserves the source assets. Stop build cancels conversion before installation begins.

Play
Choose Direct practice or Race on a compatible installed track, then Launch for desktop or Launch VR for headset play. Race supports one to seven opponents, subject to the track's grid limit and AI paths. Custom tracks must support the selected mode. AI handling and VR remain experimental; headset acceptance is pending. Hover over a disabled launch button for the reason. Turn CUSTOM cars off to restore your previous stock-car selection. Manage provides rebuilding, installation rechecking and uninstalling. Installed assets work offline without Assetto Corsa. Ferrari best laps are separate from stock-car history.

After updating the launcher, use Manage → Rebuild from source beside the car selector to apply the revised engine tones, LCD, steering and tyre tuning. Updating the launcher alone does not regenerate an installed car.

The F2004 uses sequential shifting for its session without changing the game's saved transmission setting. Use your Gear Up/Down bindings (A/Z with the default keyboard preset). Controls → Configure driving controls also offers experimental combined sequential and H-pattern inputs for manual cars. The latest shift button or moved shifter takes control. H-pattern supports gears 1–6 and reverse; use sequential shifts for seventh. Combined shifts need a manual transmission, selected in-game or with Transmission in the same window; hardware acceptance is pending.

Current limitations
Handling, suspension, cockpit motion and audio calibration remain experimental. The steering-wheel LCD shows RPM, gear and speed in the game-selected units; the stock HUD RPM dial is not calibrated for the F2004. AI opponents currently retain donor engine audio. The native driver is fitted to the F2004 seat with moving steering grips; its appearance and animation remain experimental. The normal handbrake control can hold the car on the grid (Space with default keyboard controls; A with the Xbox preset). Body paint uses a matte approximation. Mirrors are static; damage and distant detail levels use approximations. LAN, career and saved full-replay playback are unavailable for this car. If an installed car file changes outside the launcher, it and recovery backups are preserved; resolve the reported conflict before rebuilding.",
        "Custom tracks (Experimental)
Misty Loch: select Daylight, Evening or Morning Fog under Conditions. Manage → Rebuild from source builds all three presets together with mountain sun occlusion and 10% default road sheen. Build with high quality assets is optional and off by default: it adds more faithful materials and denser, longer-distance grass, retaining source texture resolution. It can use more GPU and memory and requires rebuilding. Installed quality is shown separately from the pending build selection; uncheck the option and rebuild to return to Standard. Course and replay identities are retained. Morning Fog's corrected cockpit appearance has passed a headset check; final HQ headset and repeated in-game restart checks remain pending.

Close DiRT 2. On Launcher, check CUSTOM tracks, choose a Track pack, then Build and install…. Select the detected source game folder for the chosen pack, paste its path, or use Browse. Check the layouts you want to build, using Select all or Select none as needed. Choose Build and install to check the source files and convert only the checked layouts. Unchecked layouts already installed are kept; your choices are remembered for each location. Manage → Rebuild from source uses the same checkboxes, so you can update or add individual layouts. Conversion tools are included with DiRT2VR; no extra download, SDK or separate .NET installation is needed. No game assets are distributed.

Play
For any Aspen or Smelter layout, choose Direct practice or Race and any installed Car. Choose Launch for desktop play or Launch VR with your selected runtime and headset ready. Practice is solo; Race supports same-car, mixed or same-class opponents. Use the sliders to choose opponents and 1–20 laps. Rallycross/Landrush allow up to seven AI opponents; Head-to-head courses allow one. Broader AI racing and headset rendering still need gameplay validation, especially duel-course timing. LAN and knockout Head-to-head rules are unavailable. Current installed tracks need no rebuild for these options; very old Aspen installs may request an AI-path update. Conversion happens before installation, never during game loading.

Buttermilk snow lighting
Buttermilk Climb and Descent use Lower exposure (default) to retain bright-snow detail. Climb has been visually checked; Descent still needs a check. The abrupt brightness border remains unresolved. No track rebuild is needed for installed layouts. Snow lighting also offers Original exposure (reference) and Bloom off (diagnostic). Exit between comparison sessions; changing layout or reopening the launcher returns to lower exposure. Original effects are restored after exit, and other tracks keep their existing exposure.

Additional Aspen layouts
All ten Aspen layouts offer Direct practice and Race, any installed car, and desktop or VR play. Rallycross and Landrush support 1–7 AI opponents; Buttermilk Climb/Descent have two-car grids and allow one AI. Your larger-grid opponent count is kept when switching layouts. The Buttermilk courses use separate starting lanes: AI timing and finishes still need testing, and knockout Head-to-head rules are unavailable. Current installed layouts do not need rebuilding for these options. Eagle Hill uses night lighting, Brush Creek evening sun, and Buttermilk overcast snow lighting. Broader AI, car and headset checks remain pending.

Smelter
All ten Smelter layouts offer Direct practice and Race with any installed car, in desktop or VR. Dredger Duel and Furnace Duel allow one AI opponent; other courses allow up to seven. Race timing on the separate-lane duel courses needs testing; knockout Head-to-head rules are unavailable. Current installations need no rebuild to unlock modes/cars. Use Manage → Rebuild from source to add missing layouts or apply conversion fixes. Conditions follow source defaults, without active rain. Expanded AI racing and headset rendering still need gameplay checks.

Aspen layouts
Lakeside: night. Lake View: morning sun. Snowmass Sprint: evening sun. Snowmass Loop: overcast. These are Rallycross layouts. Ski-lift animation, full snowfall and deformable snow remain unsupported.

Nordschleife
Nordschleife uses your installed Assetto Corsa standard circuit. Select CUSTOM tracks → Nordschleife → Build and install…, then choose the Assetto Corsa folder containing `content\tracks\ks_nordschleife`. Choose Daylight, Overcast or Evening, an installed car, and Direct practice or Race. Race supports one to twenty laps on desktop or in VR, one to seven AI opponents, car choices and difficulty settings. Direct practice uses one lap. Existing solo installations need Manage… → Rebuild from source… for the separated race grid; Direct practice and previous best laps are retained. These are fixed dry lighting presets. Eight timing checkpoints divide the circuit into roughly 2.3 km sectors. Best lap shows your fastest completed Direct practice time and its car for the layout, across all lighting presets; Race results appear in game. The full trackside scenery and distant landscape are included. A complete evening practice lap has been player-tested; AI races are experimental, and lighting and visibility/LODs remain in development. For native VR, start your selected headset software, connect your headset and choose Launch VR. Nordschleife VR is experimental; full-course headset rendering and performance still need player testing. Existing packs need no rebuild to enable VR.

Mizu Mountain
Build the full 10.4 km daylight route from your own GRID 2 installation: CUSTOM tracks → Mizu Mountain → Build and install…. Select the GRID 2 game folder, then Launch or Launch VR for Direct practice or experimental Race. Race supports one to seven opponents, opponent-car choices and difficulty. Existing installations need Manage → Rebuild from source for the starting grid and the MIZU pre-race label. Each session goes from start to finish once, with three timing checkpoints. Choose any installed compatible car. VR is experimental; LAN is unavailable. Some materials and lighting are approximations; movable props and soft vegetation are visual-only, and crowds and some dynamic effects are omitted. Stop build safely cancels conversion. Vehicle setup applies here too; see Getting started.

Installed tracks work offline; keep GRID 2 available for rebuilds.

Pikes Peak
Choose CUSTOM tracks → Source: DiRT Rally → Pikes Peak → Build and install…, then select your DiRT Rally folder. Check Tarmac · Daylight, or Gravel with Daylight, Lower sun or Overcast lighting. Direct practice, Rally with up to three AI opponents and Grid race with up to seven are available on desktop or in VR. Every session runs from start to finish once. Enable Record full replays under Replays for finish-menu playback and saved replays. The Depth of field option is under Graphics → Main → Supported track effects. Uneven crowd lighting remains a known issue.

Conversion tools are bundled; original game assets are read from your games. Manage → Rebuild from source can add or update selected layouts. Installed tracks work offline. Existing prepared Pikes packs and their saved replays remain separate under Source → External.


Spa-Francorchamps
Choose CUSTOM tracks → Source: GRID 2 → Spa-Francorchamps → Build and install…, then select your GRID 2 installation with the Spa-Francorchamps DLC installed. The full 7 km GP circuit supports Direct practice and Race on desktop or in VR, with one to twenty laps, three timing sectors and replay cameras. Race supports one to seven opponents, car choices and difficulty settings. Existing Spa packs need Manage → Rebuild from source once to add the separated starting grid for Race; VR practice needs no rebuild. VR and AI races are experimental and awaiting driving/headset acceptance. Track assets are built locally from your games and are not included in the installer.

Offline and original tracks
The list has two groups: Built from source games for the packs you build from another game, and External downloads for ready-made packs you install. Click a heading to collapse or expand its group, or move to it with the arrow keys and press Space, Enter, Left or Right. Collapsing a group keeps your chosen track, and the heading then names it. In a narrow Classic window the tracks are in one dropdown instead, with external ones marked.

Use the Source dropdown above CUSTOM tracks to check one or more source games, or choose All source games. Installed tracks only hides uninstalled layouts and source games with no installed packs. Converted tracks remain listed even if their source game has been removed; tracks needing repair stay visible. Filtering keeps your saved selection. If it becomes hidden, choose a visible track or Show all tracks before launching. Save settings remembers these filters for this installation.

Tracks and cars from a ZIP: drop the file anywhere on the launcher window, or choose Install ZIP… next to External folders…. The launcher shows what is in it, asks, and installs it in the right folder. Close DiRT 2 first. Drops from File Explorer do not arrive while the launcher runs as administrator; use Install ZIP… then.

Prepared external tracks by hand: choose External folders… → Open external tracks folder, copy a complete prepared DiRT2VR pack into its own folder, then Refresh. The folder is DiRT2VR/custom-tracks/external/<pack-id> inside the game installation. External packs appear under External downloads; incomplete packs stay visible with an explanation. Raw source-game files still need conversion. Only the pack's declared Direct practice, Race, VR and replay modes are available; career and LAN are not supported. Original files return after the session. Keep the pack while playing and close the game before replacing or removing it. Cache cleanup never removes these packs. Complete supported conversions retain their usual locations and categories. External folders also opens DiRT2VR/custom-cars/external. Prepared car packs appear in CUSTOM cars after Manage… → Refresh external packs. External cars use their declared stock donor’s class and audio; both the car and track must support the selected mode. Saved replays require the same pack identity, version and contents.

Installed tracks work offline without the source game. Keep the source installation for rebuilds and updates. Each pack keeps its own layout, car, race, difficulty and lap settings, separately from stock tracks. Race difficulty uses Easy, Casual, Serious, Savage, Extreme and Hardcore, as in DiRT 2. Use game setting keeps the saved game choice. It applies to stock and custom Race launches, without changing career or multiplayer difficulty. Turning CUSTOM tracks off restores your original event, track and car selections. Opening the list or selecting a layout does not download anything. Successful file checks are remembered while the launcher stays open; installed-file changes trigger a new check. Manage → Verify installed files always checks again.

Manage and recover
Manage offers file verification, rebuilding from source and uninstalling the selected pack. Unsupported source files are named: choose the correct folder or verify original files in Steam. The green status message shows checking and building progress. Stop build cancels these steps safely and keeps installed tracks. Stop is disabled during final installation; wait for it to finish. External edits are preserved; move them aside before retrying. After an interrupted session, close DiRT 2 and choose Restore original files.",
        "Modern interface
Modern is the default. Drive includes Quick drive, Race setup, Multiplayer and Profile. Media includes Replays and Photos. Edit vehicle settings in Drive, filter presets in Graphics → Filters and wheel bindings in Controls → Driving. Choose Settings → General → Launcher interface → Classic to use the previous Modern layout. In Classic, turn on Launcher interface under Settings → Appearance to switch back. Save settings and restart the launcher.

Window size
The launcher remembers its size and maximized state when closed, without saving other settings edits. It fits within the current screen and adapts to display scaling when reopened.

Controls
Click a keyboard cell to change it. Click a controller assignment to replace it. Modern has Bind controller and Remove buttons. In Classic, use + to add a binding and × to remove one. Assignments work the same in either layout.

Seat adjustment
Open seat adjustment is recommended instead of six separate movement bindings. Expand Individual seat bindings (optional) for all six directions and Panel sideways modifier, Panel save and Panel cancel. Fixed panel keyboard shortcuts are read-only. Collapsing that section or changing appearance cancels active binding capture.",
        "Choose a career
Profile lists Current game career and careers created in DiRT2VR. Select a row, then Use this profile. Selection is saved immediately, separately from Save settings, and applies to Normal Launch, Practice, Race and LAN in Desktop or VR. Return to menus keeps the same career. Close the game before switching or creating profiles.

Create a new career
Choose Create new profile, enter a name, then Fresh career or 100% completed career. Use 1–24 letters (A–Z) or numbers (0–9), without spaces or symbols. Creation finishes in the launcher and automatically makes the new career active. The active row is green and marked Active. Use this profile switches to an existing career. Existing names stay unchanged. There is no unlock option for an existing career.

Single-word names also appear on in-game surname displays. This works with existing launcher profiles and does not rewrite their saves.

Delete a career
Select a launcher-created career and Delete profile. Confirm its name before permanently deleting its saves from this Windows account. Choose another career for launching first. Current game career cannot be deleted here.

Completed careers
Includes stock career wins, cars, liveries, rewards, All-Star upgrades and teammate relationships. Achievements, personal-best times and external content are not included.

Save locations
Your current game career stays where it is. New careers are stored under %LOCALAPPDATA%\DiRT2VR\profiles and are shared between DiRT2VR installations on this Windows account. Each installation remembers its own selection. Normal launches outside DiRT2VR still use your original game career. Graphics settings and launcher bindings are shared between careers.

Details and recovery
Refresh reads the latest saved data. Unreadable details show Unavailable; intermediate completion percentages and the garage count are not yet supported. When the original game has several saved careers, choose between them inside its Load Profile menu. An unavailable selected career blocks launching until you explicitly select a valid one. Keep backups of your saves."
}
End Module

Public Class InstructionsView
    Inherits UserControl
    Private ReadOnly topics As New ListBox With {.BorderStyle = BorderStyle.None, .Name = "InstructionTopics"}
    Private ReadOnly picker As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Name = "InstructionTopicPicker", .AccessibleName = "Instruction topic"}
    Private ReadOnly article As New RichTextBox With {.ReadOnly = True, .BorderStyle = BorderStyle.None, .WordWrap = True, .ScrollBars = RichTextBoxScrollBars.Vertical, .DetectUrls = False, .Name = "InstructionArticle", .AccessibleName = "Instructions"}
    Private updating As Boolean
    Public Sub New()
        Dock = DockStyle.Fill
        Controls.AddRange({topics, picker, article})
        topics.Items.AddRange(Titles) : picker.Items.AddRange(Titles)
        AddHandler topics.SelectedIndexChanged, Sub() SelectPage(topics.SelectedIndex)
        AddHandler picker.SelectedIndexChanged, Sub() SelectPage(picker.SelectedIndex)
        SelectPage(0)
    End Sub
    Public Sub ShowTopic(title As String)
        SelectPage(Math.Max(0, Array.IndexOf(Titles, title)))
    End Sub
    Private Sub SelectPage(index As Integer)
        If updating OrElse index < 0 Then Return
        updating = True
        Try
            topics.SelectedIndex = index : picker.SelectedIndex = index
            article.Text = Titles(index) & vbLf & vbLf & Pages(index).Replace(vbCrLf, vbLf)
            article.SelectAll() : article.SelectionFont = Font : article.SelectionColor = ForeColor
            Dim offset = 0
            For Each paragraph In article.Text.Split({vbLf & vbLf}, StringSplitOptions.None)
                Dim firstLine = paragraph.Split(vbLf)(0).TrimEnd(ChrW(13))
                If offset = 0 OrElse paragraph.Contains(vbLf) Then
                    article.Select(offset, firstLine.Length)
                    Using heading As New Font(Font, FontStyle.Bold)
                        article.SelectionFont = heading
                    End Using
                End If
                offset += paragraph.Length + 2
            Next
            article.Select(0, 0) : article.ScrollToCaret()
        Finally
            updating = False
        End Try
    End Sub
    Protected Overrides Sub OnBackColorChanged(e As EventArgs)
        MyBase.OnBackColorChanged(e)
        If article Is Nothing Then Return
        For Each control As Control In New Control() {topics, picker, article}
            control.BackColor = BackColor : control.ForeColor = ForeColor
        Next
    End Sub
    Protected Overrides Sub OnForeColorChanged(e As EventArgs)
        MyBase.OnForeColorChanged(e)
        If article Is Nothing Then Return
        For Each control As Control In New Control() {topics, picker, article}
            control.ForeColor = ForeColor
        Next
    End Sub
    Protected Overrides Sub OnLayout(e As LayoutEventArgs)
        MyBase.OnLayout(e)
        If article Is Nothing Then Return
        Dim narrow = Width < Px(Me, 720), gap = Px(Me, 20)
        topics.Visible = Not narrow : picker.Visible = narrow
        If narrow Then
            picker.SetBounds(0, 0, Width, picker.PreferredHeight)
            article.SetBounds(0, picker.Bottom + gap, Width, Math.Max(1, Height - picker.Bottom - gap))
        Else
            topics.SetBounds(0, 0, Px(Me, 185), Height)
            article.SetBounds(topics.Right + gap, 0, Math.Max(1, Width - topics.Right - gap), Height)
        End If
    End Sub
End Class
