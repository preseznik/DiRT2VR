# Changelog

Notable changes to DiRT2VR are recorded here, newest first. Release channels identify normal and opt-in experimental builds; individual features may still have documented limitations. Older dated entries are development milestones. Headset checks refer to Quest 3 through SteamVR unless stated otherwise.

Version headings identify distribution builds; published packages include a GitHub release link. Earlier local-build experiments and validation observations are retained as development notes within the release that included them; later entries supersede those observations.

## Unreleased

## 0.19.28 — 2027-01-01 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.28)

- **Distance blur, much gentler and off in menus:** the blur on far scenery (Graphics → Main → Desktop) was too strong, and it also made the pause menu hard to read. It is now less than half as strong at every level and starts farther away: Strong is about what Slight used to be. It shows only while you drive or watch a replay, never while the game is paused or in its menus. Checked with automated tests and in a test copy of the game with automated cars on Strong, where the pause menu and the menu after the finish are sharp.

## 0.19.27 — 2027-01-01 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.27)

- **The sound no longer goes silent after a crash:** when cars collide, a part that comes loose can lose its position. The sound of that one part then silenced the whole game for as long as it lasted, often until the end of the race, and the saved replay fell silent at the same moment. DiRT2VR now leaves out such a sound and everything else plays on, with any car: on the desktop with DirectX 11, in VR and in Direct multiplayer. Replays you saved earlier have their sound again. So far this was only seen with the Meteorette car pack. Checked with automated tests and in the game with automated cars: a saved replay that fell silent after 72 seconds keeps its sound, and sounds broken on purpose no longer silence a race, on the desktop and with a simulated headset. Not yet checked by a person or with a real headset.

## 0.19.26 — 2026-12-31 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.26)

- **Warm-up arena, ram each other for points:** a list at the left now shows every driver with a health bar and points, on the desktop and in VR. Driving into another car earns points, twice as many for hitting its side with your front. Every crash costs the car that is hit health, and yours a little; the wrecking balls cost health too. With no health left your car is a wreck: you lose a tenth of your points, and about two seconds later you are back on a free starting place with full health. Points stay until the race starts, also when you leave the arena and come back. Nothing in there counts for the race. In the arena, damage to your car is only visible, so it always drives; dents and lost parts stay. All PCs need this version. Checked with three automated cars on one PC on the desktop and with a simulated headset, not yet by a person, between separate PCs or with a real headset.
- **Add-on cars on add-on tracks at night:** an add-on car can now be driven on an add-on track's night version. The launcher stopped with "This track needs the original game file: database/database.bin".
- **A game that has ended but is stuck:** when a driver on the PC hangs, a closed DiRT 2 can stay in Windows' list of programs. The launcher and the Direct lobby then kept saying "Close DiRT 2" and could not start or restore anything. After five seconds such a game no longer counts as running.

## 0.19.24 — 2026-12-31 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.24)

- **Leaderboards, medals for the first three:** with one track chosen, places 1 to 3 now have a gold, silver or bronze medal with a ribbon, and coloured text, for every combination of car, grade, and desktop or VR. **You only** shows them for your best time with each car, by your place with that car, **This PC** for your three fastest saved times. In Modern and Classic. Checked with automated tests.
- **Online leaderboards, sent times show at once:** after sending your first times, the list of all tracks could say "No online times yet" for up to five minutes. Sent times now appear there right away, and a deleted time makes room for the next one right away. This is a change in the online service, so it also helps launcher 0.19.23. The launcher also no longer keeps the line "Nothing has been sent yet" after you have sent times. Checked with automated tests.
- **VR from the Direct lobby starts in the cockpit:** races and the warm-up arena started from the lobby in VR opened in the chase view, by default on the flat virtual screen. They now start in the cockpit in 3D, like VR races started from the launcher. **Remove artificial steering corrections** now also works in those races. Checked on one PC with a simulated headset, not yet with a real one.

## 0.19.23 — 2026-12-31 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.23)

- **Online leaderboards:** compare your best times from Direct practice with other players, per track, car and grade, on desktop or in VR. The new **Leaderboards** page, in Modern and Classic, shows everybody's times, only yours, or those saved on this PC, with **Find me**. It is off until you switch it on, there or in **Best times…**, and while it is off nothing is sent. To take part you choose a nickname; there is no account and no password. You can share new best times by themselves, or pick from a list of saved times, including the game's own best laps from a career. The launcher never sends your save file, and you can delete single times or everything. Unusually fast times wait for a check. The **Leaderboards…** button now opens this page. See the [leaderboard guide](guide/leaderboards.md) for what exactly is sent. Checked with automated tests in both looks against a local copy of the service, and joining, sending a lap and deleting everything once on the real one. Not yet used by players over the Internet, and the career's best laps have only been read from made-up examples.
- **Quit the warm-up arena from a menu:** press Esc, or Start on an Xbox controller, and choose **Quit to the lobby**. DiRT 2 closes and you stay in the lobby. When the host quits, the arena closes for everyone and the lobby stays open. Until now neither key did anything there.
- **Warm-up arena with an underpass and high walls:** the deck in the middle now has an underpass from east to west below the jump, and at each end of it the bowl's bank rises to a curved wall about 21 m high, almost vertical at the top. The two ramps that stood in the way are gone. The arena has to be downloaded again (18.9 MB), and everyone in a lobby needs the same version. The menu and the arena have been checked with automated drivers on one PC on the desktop, not yet by a person, with a real controller, between separate PCs or with a real headset.

## 0.19.21 — 2026-12-30 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.21)

- **Join the warm-up arena while others are driving:** newcomers now get into the running arena beside the drivers who are already there, also when the host was alone in it, and several can come at the same time. Until now the arena closed and opened again for everyone. A newcomer drives the host's car model there; the car chosen for the race stays as it is. For those already inside, DiRT 2's list of positions doesn't add the newcomers. The arena still closes and opens again after someone has left it, when a driver in there has a car from a car pack, or when a game doesn't accept the newcomer. All PCs need this version. Checked so far with up to four automated drivers on one PC on the desktop, not yet between separate PCs or with a headset.

## 0.19.20 — 2026-12-29 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.20)

- **The host can drive in the warm-up arena alone:** the arena now opens as soon as the host chooses **Warm up**, also when nobody else is in the lobby or no guest wants to warm up. Until now it needed a second driver. The host sees in the arena when someone joins the lobby, and when the first guest joins the warm-up, the arena closes after a 15-second notice and opens again for both. The race itself still needs at least two drivers. All PCs need this version.

- **Direct multiplayer, DiRT 2 closing while it loads:** the check that removes NVIDIA's shader cache for DiRT 2 once it has grown too large (512 MB) now also runs before Direct races and the warm-up arena. So far only the other launches had it. If DiRT 2 crashes while a Direct game starts, the lobby now says so, with the error code and the folder of the logs. Until now it said only that DiRT 2 did not reach the race start or, with a second DiRT 2 open on the same PC, asked you to close DiRT 2 before changing custom tracks. Checked with automated tests and in the game on one PC.

- **Safer multiplayer on the desktop:** the DiRT community warns of a security fault in DiRT 2's own LAN play that a malicious player could misuse. The details aren't public, so this version doesn't fix it, but it makes misuse harder: during desktop LAN and Direct multiplayer, Windows now stops DiRT 2 from starting other programs. VR isn't changed, because headset software can need to start its own. Before an Internet lobby without a password is listed, the launcher now warns that strangers can join. Only play with people you trust: see **Play safely** in the multiplayer guide. Checked in the game on one PC: desktop Direct races with two players' games side by side, and starting a LAN host. DiRT 2 never tried to start another program there. Not yet played between separate PCs with this change.

## 0.19.19 — 2026-12-29 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.19)

- **Car packs can dress their driver:** a car pack can now bring its own suit and gloves for the driver, with colours for each livery, for example a Martian's green hands and space suit. In a race with other cars, their drivers wear the same suit cut, each in their own colours, because the game has one suit for everybody. The game's own files are restored after the session. Such a pack needs this launcher version or later; all other packs look as before. Direct multiplayer keeps the game's own suits. Pack makers: see [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md). Checked with automated tests, and in the game on the desktop with DirectX 11 in practice, races and a replay; not yet checked in VR or in Direct multiplayer.
- **Warm-up arena for a host still alone:** in 0.19.18, a host saw nothing of the warm-up arena until another driver had joined the lobby. The arena is now offered as soon as the lobby is open, in Modern and Classic, so you can download it and choose **Warm up** while you wait. It still opens only when a second driver joins the warm-up. If this PC's setup keeps the button grey, the lobby now also says why while you are alone. Checked with automated tests.

## 0.19.18 — 2026-12-29 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.18)

- **Install tracks and cars from their ZIP files:** drop a downloaded track or car ZIP anywhere on the launcher window, or choose the new **Install ZIP…** button next to **External folders…** in CUSTOM tracks. The launcher looks into the ZIP, shows what is in it, asks, extracts it to the right folder with a progress bar and a **Stop** button, and offers to select it. Several ZIPs can go in one drop. It recognizes an update, an older version and a pack you already have, and explains why a ZIP can't be installed: an incomplete download, a mod that isn't a DiRT2VR pack, or a pack for a newer launcher. ZIPs from **Export pack ZIP…** work too. A pack is replaced only when the new one is complete and undamaged. In Modern and Classic. Checked with automated tests, with released track ZIPs, exported packs and deliberately damaged files; not yet tried by hand with File Explorer, or in a game folder that needs administrator approval. See the [custom track guide](guide/custom-tracks.md#installing-from-a-zip).
- **Warm-up arena for Direct multiplayer:** drivers can now meet in an arena while the lobby fills up: a scrapyard bowl with obstacles and swinging wrecking balls that knock cars away. Cars stay solid there, also when they are slow, so you can ram each other. The arena is an optional download: choose **Download arena (18.6 MB)** in the lobby once, then **Warm up**, in Modern or Classic. Only the host and the drivers who want to warm up need it; the others stay in the launcher, and the host can go on setting up the race. **Start race** closes the arena and takes every connected driver to the grid, from the arena and from the launcher. The host can also type `/start` in the arena's chat. The arena opens for the host and at least one guest; when someone joins later, it closes and opens again for everyone. All PCs need this version. So far checked only by automated runs, with up to three players' games on one PC and alone with a simulated headset; not yet driven by people, between separate PCs, over the Internet or with a real headset. See the [multiplayer guide](guide/multiplayer.md#warm-up-arena-experimental).
- **Pack makers, sounds for a hit:** a pack sound with `"Every": -1` plays when one of the track's wrecking balls hits a car. See [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md).
- **Direct races over 11 to 20 laps:** a Direct multiplayer race with more than 10 laps never started, although the lobby offers up to 20. The game itself passes on no more than 10 laps, so every PC refused the race. DiRT2VR now raises that limit in the game for Direct races. All PCs need this version. Races with 10 laps or fewer are as before. Checked with automated tests and in the game, with two players' games on one PC: races over 12 and 20 laps started, and a 12-lap race driven by the game's AI ran to the finish with both results. Not yet raced between separate PCs, over the Internet or with a headset.

## 0.19.17 — 2026-12-28 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.17)

- **Two groups in the custom track list:** CUSTOM tracks now lists **Built from source games** and **External downloads** under separate headings, in Modern and Classic. Click a heading to collapse or expand its group, or move to it with the arrow keys and press Space, Enter, Left or Right. Collapsing a group keeps your chosen track, and the heading then names it. The launcher remembers collapsed groups. The source filter, **Installed tracks only** and **Refresh** work as before; a group without matching tracks isn't shown. In a narrow Classic window the tracks stay in one dropdown, where external ones are now marked. Checked with automated tests and in pictures of both looks.

## 0.19.16 — 2026-12-27 — Experimental

- **Grass over smoke on custom tracks:** on a track pack with smoke, fire or explosions of its own, a meadow or a grassy bank behind the smoke was painted over it, so the smoke looked cut off. The game draws its grass after such smoke. DiRT2VR now has it drawn before, on the desktop with DirectX 11 and in VR: smoke hides the grass behind it, and grass in front still hides the smoke. The game's own tracks and packs without such smoke are drawn as before. Direct multiplayer on the desktop doesn't have this fix. Checked with automated tests and in the game, driven by the game's AI: on the desktop, at dusk and at night, and with a simulated headset. Not yet tried with a real headset.

## 0.19.15 — 2026-12-26 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.15)

- **Separate sounds for a lighting choice:** a lighting choice of a custom track pack can now have sounds of its own, for example an owl at night instead of birdsong. They are played instead of the track's usual sounds. Such a pack needs this launcher version or later; all other packs sound as before. Pack makers: see [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md). Checked with automated tests and in a night drive in Direct practice, where a recording of the game's sound has the owl. Nobody has heard it in the game yet.
- **Packs made for a newer launcher:** when a custom track or car pack needs a newer DiRT2VR, the launcher now always asks you to update. Until now it showed a technical error message instead if the pack used something your version didn't know. The second line of that message is also no longer cut off in the Classic look. Checked with automated tests and in both looks of the launcher.
- **Car packs with a driver on foot:** a car pack can now be a car without pedals whose driver runs it on foot. The driver's feet run on the road under the car at the pace of the revs, run on the spot when you rev before a start, stand while the car stands, and dig in with the heels when you brake. You see it on your own car in every view that shows its driver, and in replays. The drivers of the pack's other cars sit still. With **Match cockpit wheel 1:1 (hide driver)** on, no driver is shown, so no feet either. Only packs made for it change. Pack makers: see [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md). Checked with automated tests and in the game on the desktop, with the game's AI driving in practice, races and replays. Driven by hand on the desktop, not yet with a wheel or in VR.
- **Game closing at the start of a race:** DiRT 2 could close at the moment a race appeared if its picture had changed size while the race was loading, for example because you had dragged the window larger. This is a fault in the game itself. DiRT2VR now prevents it, on the desktop with DirectX 11 and in VR. Direct multiplayer on the desktop is unchanged. Checked with automated tests and in the game, on the desktop and with a simulated headset: when the fault was provoked on purpose, the game closed without this change and raced on with it. Not yet tried with a real headset or in VR LAN.
- **VR picture turning small and blurry:** after a pause of several seconds, as can happen while a race loads, or a click on the title bar of the game's window, the VR picture could drop to the resolution of that window and stay blurry until you restarted the game. The game could also close, as described above. Fixed: in VR the picture now keeps its own resolution, whatever happens to the window. Checked with automated tests and with a simulated headset. Not yet tried with a real headset or in VR LAN.

## 0.19.14 — 2026-12-26 — Experimental

- **Desktop resolution:** Graphics → Main → Desktop has a **Resolution** list, in Modern and Classic. It sets the window's size when the game runs in a window, or the screen mode in exclusive fullscreen, without opening the game's own menus. **Game setting** is the default and keeps the resolution chosen in DiRT 2. The list has your main monitor's sizes up to the desktop resolution. **Borderless fullscreen** still uses the desktop resolution. VR and Direct lobbies are not affected. Checked with automated tests and in the game: in a window at 1920 × 1080 and 2560 × 1440, and in exclusive fullscreen at 1920 × 1080. In exclusive fullscreen with DirectX 11 the game itself still asks for 60 Hz.
- **Track packs can bring their own sounds:** a custom track pack can now have sounds that belong to a place, such as a fire, a helicopter that circles the track or shells that burst beside the road. The game's own audio plays them in Direct practice, races and replays, on desktop and in VR: they follow your effects volume, get quieter with distance and pause with the game's other sounds. Stock tracks and packs without sounds stay as they were. Such a pack needs this launcher version or later. Pack makers: see [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md). Tried on a test track in Direct practice, in a race with the replay after it and in a race with a simulated headset, where recordings of the game's sound have the helicopter and the shell bursts at the right place and time. A saved replay with a simulated headset played them to its end too; there only the log was checked, not the sound. Heard in the game on the desktop, driving by hand; not yet tried with a real headset.
- **Smoke and fire in track packs:** smoke, fire and explosions of a custom track pack can now turn to face you, and the farthest are drawn first, so smoke in the distance no longer shows through smoke in front of it. In Direct multiplayer on the desktop, where a pack's scenery stands still, they face the road instead. In VR, moving scenery such as trains and wind turbines now stands at the same moment for both eyes. Stock tracks are unchanged, and so are packs until they are rebuilt with such smoke. Checked with automated tests, in the game on the desktop and with a simulated headset. Not yet tried in multiplayer or with a real headset.
- **VR sounds stay in place when you turn your head:** a car on your left is now heard straight ahead once you look at it. Before, every sound turned along with your head. This covers all of the game's sounds that have a place in the world, including track packs' own sounds and the echoes from walls, in every view, in replays and with the flat screen. The co-driver, wind, HUD sounds and race music are unchanged. It is on by default, which is right for headphones and the headset's own earphones. **If you listen through loudspeakers in the room, turn it off** under Graphics → Main → VR sound → **Sounds stay in place**. Checked with automated tests and in recordings of the game from the driver's seat with a simulated headset: whichever way the head was turned, every test sound came from where it should. Not yet tried in replays, the other views or on the flat screen, and nobody has heard it in a real headset yet.
- **Saved replays of staggered races on track packs:** a saved replay of a race with staggered starts on a custom track pack didn't start, on the desktop or in VR: the launcher stopped with "Invalid saved replay race start format." Fixed. Checked with automated tests and by playing one such replay on the desktop and with a simulated headset. Not yet tried with a real headset.
- **Saved practice replays in VR:** a saved replay of a Direct practice drive didn't start with **Play in VR**: the launcher stopped with "Choose between one and seven race opponents." Fixed. Replays of races, and practice replays on the desktop, were not affected. Checked with automated tests and by playing one such replay with a simulated headset. Not yet tried with a real headset.
- **Saved replays on Nordschleife and of Pikes Peak races:** saved replays on Nordschleife, and of races on the Pikes Peak built from DiRT Rally, didn't start in VR, or on the desktop with DirectX 11: the launcher stopped with "Custom-track file is missing or changed" and asked for a rebuild, although the track was fine. Fixed, and there is no need to rebuild. Checked with automated tests, not yet in the game.
- **Saved replays in VR with the 3D options off:** with **3D beyond the cockpit** and **3D chase replays** both off, as they are at first, **Play in VR** closed the game the moment a saved replay began. Fixed. The recordings were never damaged and play again. If a saved replay really can't be played, for example because a mod changed the car's cameras after it was recorded, the game still closes, but the launcher now tells you why. Checked with automated tests and by playing saved replays with a simulated headset and on the desktop. Not yet tried with a real headset.
- **Starts with a car from a car pack:** a start could stop with "Unknown practice car" after Windows' administrator prompt, although the car was fine. It happened when another program, such as a virus scanner, had one of the game's files open for a moment. Fixed: the launcher waits up to 1.5 seconds for such a file, and the second attempt with administrator rights begins again from the original files. A car pack also stays in the list after a start that was cut off. Checked with automated tests.
- **Launcher stuck at "Running":** in rare cases the launcher stopped working while the game ran. It then stayed at "Running" after DiRT 2 had closed and didn't put your original files back. This could happen since 0.19.8, in VR and on the desktop. Fixed. It was seen once, on a PC under heavy load. Checked with automated tests that recreate the fault, not yet in the game.

## 0.19.13 — 2026-12-23 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.13)

- The **Wheel rotation** dialog now puts both steering sliders together and explains that **In-game steering range** works with **Match cockpit wheel 1:1 (hide driver)** on or off. It shows how far to turn left or right for full lock in both Modern and Classic.

## 0.19.12 — 2026-12-22 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.12)

- Direct hosts can turn **Player collisions** off for a non-contact race in Modern and Classic. New lobbies start with collisions on.
- Direct multiplayer now uses each driver's lobby name on the in-game leaderboard. Long names are shortened to fit the game's 15-byte limit.

## 0.19.11 — 2026-12-22 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.11)

- Both launchers now show incompatible Direct lobbies in grey on LAN and Internet. The lobby status shows the host’s required version when available, and joining stays disabled until the builds match.

## 0.19.10 — 2026-12-21 — Experimental

- Fixed Direct multiplayer being disabled when CUSTOM tracks or cars were enabled in Race setup. Modern and Classic now keep those choices separate from the lobby.

## 0.19.9 — 2026-12-21 — Experimental

- Direct now shows LAN and Internet lobbies in a full-width list. In Modern you can filter by host or track. Joining by room code is still separate.
- The track picker shows the discipline. Point-to-point stages show **One run**. Returning to a circuit restores the host’s previous lap count (1–20).
- Guests can mark themselves **Ready** once. **Start race** launches everyone when all guests are ready. **Force start** includes guests who haven’t marked themselves ready. Both still check each PC’s setup and race files.
- **Disqualify stationary drivers** is a host option, off by default. With it off, a stopped driver can resume and finish the race.
- Direct multiplayer now displays the race timer, route, progress and gauges according to your HUD settings. Fixed loading graphics covering the timer and gear indicator.

## 0.19.8 — 2026-12-21 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.8)

- In Modern, Windows accessibility controls now open the selected tab and update vehicle setup, the multiplayer mode, Internet options and the VR launch choice.

## 0.19.7 — 2026-12-21 — Experimental

[GitHub release when published](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.7)

- Modern now opens the launcher and its specialist editors in native WPF windows, including driving and replay bindings, calibration, wheel rotation, VR setup, track builds, filters, profiles and the photo viewer. Only Classic uses Windows Forms. Both interfaces keep your saved choices.
- Wheel rotation and calibration now have separate Apply and Cancel buttons. Selected text stays readable in Modern's input fields.
- Modern stays selected when Windows high contrast is on. [Choose Classic](guide/settings-and-updates.md) for Windows high contrast colours.

## 0.19.6 — 2026-12-21 — Experimental

[GitHub release when published](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.6)

- Modern now opens with a WPF launcher in DiRT2VR’s charcoal and lime colors, with Quick drive, grouped navigation and an inline multiplayer lobby. Classic keeps the former Modern layout. The older Classic interface is retired. [Switching interfaces](guide/settings-and-updates.md)
- Modern uses WPF for vehicle setup, custom tracks and cars, profiles, graphics and filters, controls and calibration, VR compatibility, replays and photos. The two interfaces share saved settings and bindings.
- Direct has separate JOIN and HOST tabs. Join an open Internet lobby directly from the list, or enter its password if the host set one. A private room code finds the room and admits its holder without the password. LAN stays private by default. [Multiplayer guide](guide/multiplayer.md)
- Internet admission has changed since the local 0.19.5 build. Use matching builds on every PC. Racing across separate networks still needs testing.

## 0.19.5 — 2026-12-21 — Experimental

[GitHub release when published](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.5)

- Added an opt-in **Internet** browser for Direct multiplayer. Hosts list a room and share its code privately. Guests can find compatible rooms and see the track, open seats and whether a race is in progress. The host needs a reachable public IPv4 address and TCP port 39823. [Internet setup and limitations](guide/multiplayer.md#internet-lobbies-experimental).
- The host relays race traffic over encrypted connections. Guests confirm each Internet race on their PC. LAN remains the default. Internet races across separate networks still need testing.

## 0.19.4 — 2026-12-21 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.4)

### Direct multiplayer (Experimental)

- Host a room for two to eight drivers, up to the track’s grid limit. LAN search shows open seats and races in progress. Everyone needs the same Experimental build.
- Fixed a startup failure when hosting Landrush. Direct now applies the selected event and round count separately and records the actual event and vehicle class in race logs.
- The host can approve guests during a race. Guests can follow laps, chat and see results, then drive in the next race without reconnecting. Optional in-game chat uses Enter to type and send, and Esc to cancel.
- To drive mid-race, everyone selects **Mid-race driving** before connecting. Choose a **two-lap stock Rallycross** event and stock cars. New drivers start with zero laps on the running race clock.
- In an eight-driver race with two vacancies, approve the first replacement and choose **Queue for this race** for the second. If the first guest disconnects during registration, the queued guest can take that car automatically once all six remaining games confirm it is free. If both attempts fail, the host can approve another guest after the car is free again.
- When a guest disconnects, their car leaves the track and the others keep racing. If a replacement leaves after joining, the host can offer the car again once the remaining games confirm the vacancy. If the host leaves, the other launchers ask their games to close.
- During startup, the lobby can continue with fewer drivers after a disconnect or game crash. Games already loading may restart. A failed start keeps the lobby, chat and event settings open for another attempt.
- Direct checks your configuration and career before launch. It recognizes a supported system-link configuration, skips unrelated files beside your save and identifies missing or unreadable records. Choose **Check again** after correcting a problem.
- Direct prepares shared files, the selected stock track and the grid’s cars on demand. A first two-car Battersea race needs about 4 GB of stock files. Existing caches are reused. The launcher shows file and loading progress.
- Guests retry the LAN search once if it comes back empty or the number of open seats changes while joining. Larger groups get more time while loading progresses. The host can shorten car selection when the grid matches. Car loading and logging avoid unnecessary disk writes.
- Rally and Trailblazer standings use each driver's elapsed time, even when staggered starts change the order across the line. If one game misses a crossing, another can confirm the finish alongside the driver's own time.
- Multi-lap circuit totals and splits use the host's start when both games report their start times. A delayed green no longer makes a guest's race look shorter. Fixed an extra lap being counted when a remote car rolled across the line and snapped back to the grid.
- The lobby compares grids and reports laps, final laps, totals and finish order. Disconnected drivers and DNFs receive no place. If a game misses a crossing, independent timing evidence can still confirm the order. Conflicting results stay unconfirmed.
- **Save race logs…** now includes startup and timing problems, car registrations, withdrawals and finish records. See the [multiplayer guide](guide/multiplayer.md) for limitations and reporting instructions.
- The [separate-PC checklist](guide/multiplayer.md#testing-direct-on-separate-pcs) covers repeat races, guest departures and late joins. Larger grids and mid-race driving across PCs, in-game chat and headset driving still need testing.

### Other changes

- **Match cockpit wheel 1:1 (hide driver)** in **Configure driving controls → Wheel rotation…** lets the cockpit wheel follow the full rotation of your wheel in VR and desktop DX11. The option starts off. It hides the driver in cockpit view and keeps your steering sensitivity and force feedback unchanged. Physical wheel testing is pending.
- **Seat position** pauses single-player driving while the panel is open. Look for **Race paused** and save or cancel to resume. Multiplayer continues while you adjust the seat.
- In-game LAN (XLLN) can reuse the host port after a guest times out. Rehosting still needs live testing.

## 0.19.0 — 2026-12-12 — Stable

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.19.0)

**Highlights since 0.18.0 Stable**

- **VR replays and photos.** Watch from the cockpit, hood, bumper or trackside in 3D with head tracking. Follow other cars, pause a replay for Photo Mode and view stereo photos from the launcher.
- **VR graphics.** Adjust render scale with one slider, check FPS and GPU usage, zoom in on your car in the paddock and optionally bring back dust and water splashes.
- **Driving controls.** Save and load presets, set wheel rotation and transmission, keep wheel force feedback on, adjust controller rumble and keep separate desktop and VR seat positions.
- **Racing and custom content.** Choose the next event from the pause or finish menu, track best times and select liveries. External packs can offer more lighting and weather choices.

**Multiplayer.** Use **HOST** and **JOIN** for in-game LAN. The Direct multiplayer lobby remains exclusive to Experimental builds.

**Changes since 0.18.55 Experimental** first appeared in the unpublished 0.18.56 candidate.

- **Advanced → VR graphics** groups the VR camera, replay, menu, paddock zoom and performance options in one collapsible section. Extended grass distance stays under **Graphics** because it affects desktop and VR.
- **Wheel and controller setup** now shows a reminder when you bind **Pause** without **Menu Start Button** on the same device. Your bindings stay unchanged. If the title screen ignores the button, press **Enter**.
- **3D menu startup help** now covers a hidden **Autosaving** prompt. If the title screen blurs after Press Start, use **Toggle VR** (**F9** by default), choose **OK** on the flat screen, then toggle back.
- **Replay and multiplayer help** now explains how to select the driver, hood and bumper views in 3D, when to enable cinematic replays, and how to race different car classes together in the Experimental Direct lobby.

## 0.18.55 — 2026-12-09 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.55)

Changes since 0.18.54, the last published release.

- **VR replays: the last cinematic shot in 3D:** with **3D cinematic replays** on, one cinematic shot still showed on the flat screen: a follow camera behind and to the side of the car that the game uses about once a lap. It now rides with the car in 3D like the other cinematic cameras on the car. Checked with automated tests; in a fake-headset replay every other cinematic shot showed in 3D, but the game did not pick this camera there. Not yet checked in a real headset.

## 0.18.54 — 2026-12-08 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.54)

Changes since 0.18.53, the last published release.

- **LAN host list keeps your pick:** on the **Multiplayer** tab, the LAN host list refreshes itself every few seconds. A host you clicked while a search was running was deselected when it finished, so **Join** was hard to reach. The host you picked now stays selected. Checked with automated launcher tests; not yet checked with a second PC.
- **Clearer message when a mod replaced a game file:** building a custom track needs DiRT 2's original files, such as `database/database.bin`. When a mod such as **DiRT 2 Director's Cut** has replaced one, the launcher now says so and how to restore the original (Steam's **Verify integrity of game files**), instead of calling the file missing or unsupported. See [Custom tracks](guide/custom-tracks.md).
- **"new" marks last until the next Stable:** a launcher setting added since the last Stable release, 0.18.0, keeps its green **new** mark in every build until the first Experimental after the next Stable, and Stable builds show them too. Before, a mark lasted only one release and only in Experimental builds.

## 0.18.53 — 2026-12-08 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.53)

Changes since 0.18.52, which was not published; together with 0.18.52's below, the changes since 0.18.50, the last published release.

- **VR replays: hood, bumper and driver views in 3D:** with **3D chase replays** on, the hood, bumper and driver views you pick in a replay with **RB**/**LB** (F8/F7) stayed on the flat screen. They now ride with the car in 3D, with head tracking, like the cockpit view when driving and the cinematic cameras on the car. Checked with automated tests and with a fake headset, in a saved replay and in a race's Full Replay; not yet checked in a real headset.
- **"Quit game" instead of "Quit":** the pause, finish and replay pause menus DiRT2VR adds now say **Quit game**. In the replay pause menu, **Quit** sat right below **Exit replay**, and choosing it closed the game when a player meant to leave the replay.

## 0.18.52 — 2026-12-07 — Experimental

Changes since 0.18.50, the last published release.

- **Direct lobby: any two cars on any track:** the Direct (Super Experimental) lobby only started a race when both cars shared a class the track's race type takes, so for example a Rally car couldn't race a Rallycross car, and Rallycross cars, stock or custom such as the Sensy 16i RX, couldn't race on external Landrush circuits such as Cava Bianca, Bahía Roja and Salto Colorado. Now any two cars can race on any stock or custom track in the lobby. When their classes differ, the race puts them in one class the track takes: the host car's, else the guest car's, else Rallycross on a circuit. Each car keeps its own handling; only the event's grouping changes, in the private game copy, and it is undone after the race. Checked with automated tests on stock tracks and all 13 installed external layouts and lighting choices, the Sensy 16i RX included; not yet raced on two PCs.
- **Wheel forces stop when you quit:** after quitting DiRT 2, a force feedback wheel could keep its last forces, still turning or staying heavy, because the game left its effects playing. DiRT2VR now stops all of the wheel's effects and releases it as the game exits. A crash still leaves them on. Not yet checked with a wheel or in the game.

## 0.18.50 — 2026-12-05 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.50)

Changes since 0.18.43, the last published release.

- **Track packs: a lighting choice can bring its own files:** a custom track pack can now ship its own version of some of a track's files for one lighting choice, for example the ground's far shadows drawn for an evening sun, and the launcher puts that version in the game for that choice's sessions. Such a pack asks for this launcher version or later; older launchers say to update. Pack makers: see [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md). Checked with automated tests and, without starting the game, with a two-layout pack: every lighting choice's desktop and VR session put the right version in the game. On the desktop the game then ran that pack in day, evening and night sessions, and each showed its own version. Not yet run in VR.
- **Smaller track packs with several layouts:** a custom track pack whose layouts use the same files, such as two courses through one venue, can now ship those files once instead of once per layout. Such a pack asks for this launcher version or later; older launchers say to update. Pack makers: see [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md). Checked with automated tests and with a two-layout pack: 143 MB instead of 200 MB, and every session put the same files in the game as the full pack. One desktop practice session ran from such a pack, on the layout that takes the shared files; not yet raced or driven in VR from such a pack.
- **VR photos as JPEG:** VR photos used to be saved as large PNGs. The new **Launcher → Photos → Save as JPEG (100% quality)** option is on by default and saves Photo Mode's side-by-side VR photos as **-SBS.jpg**, about half the size: a 5884 × 2206 photo went from 14.1 MB to 7.6 MB. Turn it off to save PNGs as before. Desktop photos stay PNG. **Launcher → Photos** and **View in VR** show both kinds. Checked with automated tests.
- **No replay HUD in VR photos:** in VR Photo Mode during a replay, the replay's on-screen marker and controls were drawn at the same place in both eyes, so they sat at the wrong depth and appeared in photos. They are now hidden in VR Photo Mode, as on the desktop. Not yet checked in a headset.
- **Wider VR photos:** each eye in a side-by-side photo showed only what that eye sees, so each outer edge had a strip that only one eye saw. When you save, DiRT2VR now renders each eye once more, turned outward, and adds that strip to its side, so each eye covers everything both eyes see in the headset. Sun glare and other screen effects differ between the two renders, so each eye fades into its added strip over the strip's width instead of meeting it at a hard join. How much wider depends on how much the headset's two eye views differ. Filters, vignette and letterbox cover the wider picture, and **View in VR** shows it at its real size. Saving may cause a short hitch. The added width and the stitched picture are checked with automated tests. In a first headset photo the join showed where the sun glare differed; the fade is checked with automated tests, not yet in a headset.
- **Opening Photo Mode with A no longer saves a photo:** choosing **PHOTO MODE** with the controller's **A** button also saved a photo straight away, because the same press counted as **A** (save) in Photo Mode. Now A saves only once you release it and press it again. Not yet checked in the game.
- **No controller rumble in replays:** with **Controller rumble** on, replays rumbled the controller as if you were driving. Replays are now quiet, the game's own rumble included, and rumble returns when you drive again. Not yet checked with a controller.
- **VR replays start in 3D:** with **3D chase replays** on, a replay in VR started on the game's cinematic angles, which stay on the flat screen, so it showed in 3D only after you pressed **RB** (F8) to reach a chase view. Replays now start in the near chase view instead; RB and LB (F8/F7) then go through the other views and back to the cinematic angles as before. With 3D chase replays off, or on the desktop, replays start as before. Checked with a fake headset: a saved replay played with **Play in VR** started in the near chase view in 3D. Full Replay after a race, and RB/LB after the start, are not yet checked.
- **3D cinematic replays (Experimental):** the game's cinematic replay angles stayed on the flat screen in VR, because they zoom, turn and cut in ways a headset can't follow. The new **Advanced → Graphics → 3D cinematic replays** option, below 3D chase replays, shows them in 3D with head tracking. The trackside camera angles become places to stand: you stand where the camera is, level, facing the way it looked when the shot began, and turn your head to follow the cars. Each cut takes you to the next place. The replay cameras mounted on the car, such as the in-car view, ride along with the car like the cockpit view when driving, so switching between angles no longer drops to the flat screen. With it on, VR replays start on the cinematic angles as the game intends, instead of in the near chase view. It needs 3D chase replays, works only in VR and not in LAN sessions, and starts off. These sessions use Large Address Aware: in a fake-headset replay without it, starting on the cinematic angles left the 32-bit game a 23 MB largest free block and the graphics card hung once. The trackside angles were checked with a fake headset at one stadium track (LAA on, 16 places, level 3D views with cars and scenery) and in a headset (first packaged in 0.18.46 as 3D trackside replays). The cameras on the car were checked in a headset too.
- **Cross-eyed VR photos:** the new **Launcher → Photos → Save cross-eyed** option saves VR photos for cross-eyed viewing, the way many people prefer to look at them without a headset: the right eye's picture on the left, with names ending **-CROSS** instead of **-SBS**. It starts off. **Launcher → Photos** marks these photos **CROSS**, and the viewer's choices now mean the same for both kinds: **Side by side** always shows the left eye on the left, **Cross-eyed (swapped)** the right eye on the left. **View in VR** shows them in 3D like other VR photos. Both photo options (Save as JPEG and Save cross-eyed) are under **Launcher → Photos**, beside the photos they make. Checked with automated tests (the saved picture, its name and the viewers) and in the game: a photo saved cross-eyed was named -CROSS and View in VR showed it in 3D.
- **View in VR uses the photo viewer's choice:** **Left eye**, **Right eye** and **Cross-eyed (swapped)** in the photo viewer used to change only the desktop picture: View in VR always showed side by side. View in VR from the viewer now shows what you chose there: one eye's picture to both eyes (flat), or each eye the other's picture (near and far reversed). From the photo list it still shows side by side. Checked with automated tests; not yet checked in a headset.

## 0.18.43 — 2026-12-04 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.43)

Changes since 0.18.42, the last published release.

- **D-BOX motion seats keep moving with controller rumble on:** since 0.18.42, Engine or Braking rumble sent the game's motion output to DiRT2VR instead of D-BOX's software, so a D-BOX seat got no motion in launcher sessions. With D-BOX's software installed and the game's motion output set to D-BOX (`ip="dbox"`), the launcher now leaves that setting alone: the seat keeps moving, and there is no engine or braking rumble in that session; the session log says why. Strength still works. Without D-BOX's software nothing changes. Checked with automated tests; not checked with a D-BOX seat.

## 0.18.42 — 2026-12-04 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.42)

Changes since 0.18.40, the last published release. These changes were first packaged as 0.18.41, which was not published.

- **Controller rumble (experimental):** **Controls → Driving → Controller rumble** makes DiRT 2's weak Xbox controller rumble stronger (**Strength**, default 300%). It also adds rumble the game doesn't have: **Engine** on the light motor, rising with the revs and pulsing at the limiter, and **Braking** on the heavy motor, pulsing when a wheel locks. Engine and braking rumble come from the game's motion telemetry, which stays on this PC. If you already send telemetry with `extradata="3"` (SimHub and the like), it is read and still sent. Only a controller you drive with rumbles: DiRT 2 keeps rumbling the controller while you drive with a keyboard or wheel, and one left untouched for 20 seconds now stays quiet, the game's own rumble included. A D-BOX motion seat gets no motion while Engine or Braking is on. Works in Normal Launch, Practice, Race and HOST/JOIN, desktop (DX11) and VR. See [Controls](guide/controls.md#controller-rumble-experimental). Checked with automated tests, lab runs and drives with an Xbox controller: engine and braking rumble felt right, and the controller went quiet 20 seconds after switching to the keyboard.
- **Normal Launch hides Best times:** since 0.18.40, Normal Launch hides the car choices, but it still showed **Best times…** for the track and car picked for Direct practice and Race, which Normal Launch doesn't use. That button is now hidden in Normal Launch too and returns in Direct practice and Race. **Leaderboards…** still shows every saved time. Checked with automated launcher checks and by hand in the launcher.

## 0.18.40 — 2026-12-02 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.40)

Changes since 0.18.38, the last published release. These changes were first packaged as 0.18.39, which was not published.

- **Flat screens shaking in the headset:** after the SteamVR 2.19 update, menus, loading screens and other flat pictures on the virtual screen shook inside their panel when you moved your head, even when the picture was still. 3D scenes were not affected. DiRT2VR now draws the virtual screen into the headset picture itself, the same way it draws 3D scenes, instead of handing SteamVR a separate panel. The screen keeps its place and size. Checked in a headset (HP Reverb G2, SteamVR 2.19.6): the shaking is gone.

- **Normal Launch and CUSTOM cars:** choosing **Normal Launch** with **CUSTOM cars** on left **Launch** greyed out, because CUSTOM cars only work in Direct practice and Race. Normal Launch now switches CUSTOM cars off and hides the car class, car, livery and CUSTOM cars rows, since the game's own menus choose the car. Direct practice and Race show them again; turn CUSTOM cars back on there if you want them. The CUSTOM tracks panel keeps its own car choice. Checked with automated launcher checks; not yet checked by hand.

- **External tracks: night conditions.** One of an external track's lighting conditions can now be a night: with `"Night": true` that choice's sessions run in DiRT 2's own night mode, with the cars' headlights and tail lights on and the track's night lighting and floodlights, while the layout's other choices stay day sessions. The pack supplies the night files, usually borrowed from a venue that has a night route, and needs this launcher version or later. Details for pack authors are in [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md). Checked in the launcher's own tests (the session's database and night lighting) and, with a development build of the launcher and a shareable pack of a track in development, in desktop practice and an eight-car AI race in a lab copy of the game: headlights, tail lights, the night lighting and the pack's own floodlight map all appeared, and the session closed and restored cleanly. Not yet checked in a headset.

## 0.18.38 — 2026-12-01 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.38)

Changes since 0.18.37, the last published release.

- **Blur outside the RV with Particles on:** with 3D menus and VR **Particles** on, the view outside the RV was smeared sideways again whenever the heat haze of the fire barrels or barbecues was in view, for example looking toward the car table. The heat haze makes the game use another version of the menus' final pass, which the 0.18.4 fix for this blur did not recognise. The fix now covers every version of that pass, including the heat-haze ones. Checked with automated tests; not yet checked in a headset.

## 0.18.37 — 2026-11-30 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.37)

Changes since 0.18.36, the last published release.

### VR particles

- **Particles (experimental)** under **Graphics → Main → VR rendering** brings dust, kick-up, sparks and the water splashing over the windscreen back to VR, at the game's High particle quality. VR has had no particles so far; the option starts off, so nothing changes until you turn it on. Desktop play is unchanged, and the original graphics settings return after play.
- Particles need more memory than DiRT 2 normally has, so a VR session with particles also applies **Large Address Aware**, even when **Advanced → Memory → Large Address Aware** is off. The original game program is restored after play.
- Checked in a headset at Baja – Ensenada: the windscreen splashes work in both eyes. In fake-headset races at Malaysia – Tanamera with three AI trucks, both eyes drew the same particles in every frame and the frame rate held at 120. Two of those races with particles but without Large Address Aware crashed (once mid-race, once at the finish menu); two with it ran cleanly.
- **Known issue:** in the headset check at Baja – Ensenada, with particles and crowds on, the picture went dark for a few seconds when the fireworks went off, first in the right eye, then in both. It happened twice in one lap and not in a later lap; the cause is still being investigated. If it happens, turn **Particles** off.
- Not yet checked in a VR LAN race.

## 0.18.36 — 2026-11-28 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.36)

Changes since 0.18.31, the last published release. The cleanup was first packaged as 0.18.32 to 0.18.35, which were not published. After an upgrade, 0.18.32 waited up to a day because the older launcher's daily check still counted. 0.18.33 waited an hour because setup was still running when it opened the launcher. 0.18.34 removed only about one large log session per minute. 0.18.35 kept small old sessions while large recent ones filled the budget.

### Disk space

- The launcher now cleans up after itself in `%LOCALAPPDATA%\DiRT2VR`:
  - Diagnostic logs stay within about 2 GB per installation. The five newest sessions are always kept; older sessions go after 30 days, or after a day once the logs pass 2 GB. Sessions less than a day old count toward the 2 GB even though they stay.
  - The Direct multiplayer game copy (about 10 GB) is removed after two weeks without a Direct race; the next race prepares it again.
  - Folders left by other or removed DiRT 2 installations get the same log, Direct, download and build cleanup. Folders with a pending recovery are left alone.
  - A large backlog is cleared a few seconds at a time, every minute while the launcher is open, and cleanup steps aside when you launch. A folder is claimed by renaming it, which Windows refuses while any file inside is in use, instead of opening every file first (about 2 ms per file, mostly antivirus scanning). Three real 2,500-file sessions (1.6 GB) went in one second; one such session used to take a whole 5-second pass. A folder whose removal is interrupted is finished on a later pass.
  - Uninstalling (or `--remove-proxy`) removes that installation's logs, Direct game copy, downloaded updates and build leftovers. Settings, profiles, saved replays and lap times stay.
  - The first cleanup runs as soon as the upgraded launcher opens, even if an older version already checked that day. When cleanup has to wait (a game, DiRT2VR's setup or a track build is running), it tries again a minute later. Other programs' installers no longer hold it off.
  - Checked with the launcher against test folders (logs, Direct copies, a 60,000-file backlog, recovery-pending and non-install folders, uninstall), and by updating a development PC through setup: about 91 GB of logs and Direct copies across many installation folders went down to 15 GB within about seven minutes, with settings, replays and lap times intact. Not yet run through the real uninstaller.
- Development screenshot captures no longer save raw GPU textures (tens of MB each, about 0.5 GB per session); they stay available to developers through a separate switch. Normal play and normal diagnostic logging never saved them.

## 0.18.31 — 2026-11-27 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.31)

Changes since 0.18.30, the last published release.

### Direct practice and Race

- AI cars in a Race now wear varied liveries; until now every AI car wore its car's first livery. AI cars driving your model wear its other liveries, never yours, and with Mixed or Same class opponents each car gets a random livery of its own. The liveries are picked anew for each event (Restart keeps them), External car packs with several liveries included. Saved replays keep the AI liveries they were recorded with; replays saved before this still show every AI car in its first livery. Not yet checked in game.
- Direct practice on Rally and Trailblazer stages is now introduced as a rally or trailblazer event: the intro and loading screen said "RAID" with the country (for example "RAID SLOVENIA"), because Direct sessions start from the game's demo route, whose event type is the first in the game's list, Raid. Practice now takes the stage's own discipline, as Rally (staggered) races already did, and keeps its usual start. Other tracks are unchanged. Checked in the lab with desktop practice on an External rally stage: the intro now reads "RALLY SLOVENIA" and the stage starts as before. Not yet checked in a headset.

### External tracks

- External track packs can ship lighter versions of some of their files for VR only, for example sparser grass, while desktop launches keep the full version (`VrSession`, see EXTERNAL_PACKS.md; needs launcher 0.18.31 or later). Checked with launcher tests (desktop sessions keep the original) and in the lab with a simulated headset (the VR session installed the VR file). Not yet checked in a headset.

## 0.18.30 — 2026-11-27 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.30)

Changes since 0.18.20, the last published release. Distance blur was first tried in the Experimental test build 0.18.21, external cars' own engine sounds in the test builds 0.18.22 and 0.18.23, the livery choice in the test builds 0.18.24 to 0.18.26, the seat position fix in the test build 0.18.27, the VR photo fix in the test build 0.18.28, and the remembered CUSTOM car and External track lighting conditions in the test build 0.18.29; none of these was published.

### Photo Mode

- VR photos now save on headsets with high eye resolutions: A (or P) in VR Photo Mode could fail with "photo capture failed: memory" in the log, because both eyes were copied into one large block of memory that the 32-bit game often no longer has (seen with 3072×3264 eyes, about 150 MB largest free block while driving). Photos are now read and written as PNG in small strips, on desktop too, and a failed save also shows a message on the headset layer. Checked with a standalone test of the save code: a 6144×3264 side-by-side photo saved correctly with no free block over 14 MB, where the previous code failed with 70 MB. Not yet checked in the game or in a headset.

### Direct practice and Race

- Livery choice for stock cars, on desktop and in VR: **Livery**, directly under the car picker, lists the car's liveries by their in-game names, in the game's order; the CUSTOM cars switch, its status and its buttons now follow below it, in both car pickers. It paints your car only; AI opponents keep the game's liveries, also in Same as driver grids. Each car remembers its own choice, which saves immediately and starts at the livery Direct starts have always used (the car's first livery; for the Subaru Impreza WRX STI and STI Group N that is not the career default). Saved replays keep the livery they were recorded with. External car packs can bring several liveries for it (see Custom cars); the Ferrari F2004 keeps its own, and Normal Launch, LAN and career are unchanged. The special-event X Games liveries are not offered, as they belong to separate vehicle entries with their own handling. Checked in the lab with the Subaru Impreza WRX STI: desktop Direct practice showed the Ken Block and Skyjacker liveries; desktop races against seven AI Subarus put Ken Block or Eibach on your car while the AI cars kept the default livery; saved replays of those races played back in their recorded livery while the other one was chosen; a simulated-headset VR practice applied the chosen livery. Not yet checked by a player in a headset.

### Custom cars

- The launcher now remembers your CUSTOM car. With CUSTOM cars on, the car picker came back on the Ferrari F2004 at every start and saved it over your choice, because the launcher reapplied its stock-car selection to the picker after the picker had restored your car. Your last CUSTOM or External car now stays selected after a restart, with its livery, in both car pickers. If its pack has been removed, the picker shows it as missing and launching waits until you restore the pack or choose another car, instead of switching to the Ferrari F2004. Checked with launcher tests that reopen the launcher with the Ferrari F2004, with an External car that has several liveries, and with that car's pack removed and restored. Not yet checked in a player's game.

- Best times now include External cars. Completed Direct practice runs with an External car are saved with the car's pack and pack version, shown under the car picker as that car's best time, and listed in **Best times…** and **Leaderboards…** by pack name; another version of the pack, or another pack using the same car code, keeps its own times. They are stored in their own file, so the files older launchers read keep exactly the same contents. Before, the launcher showed "Best times are not recorded for External cars". Checked with launcher tests (saving, personal bests per grade, separate pack versions, leaderboard grouping, invalid data refused, existing files unchanged) and in the lab: an AI-driven Sensy 16i practice on an External track was saved with its pack and pack version while the stock time files stayed byte-identical. Not yet checked by a player.

- External car packs can bring several liveries: the pack names them in its manifest (`Liveries`, see EXTERNAL_PACKS.md), and the **Livery** picker in Direct practice and Race offers them for your car, on desktop and in VR. Each car remembers its choice, and saved replays keep the livery they were recorded with. AI opponents keep the pack's first livery. If a changed or removed pack no longer has the chosen livery, the car falls back to the pack's first. Packs with several liveries need 0.18.25 or later. Checked in the lab with GoRacer Kestrel test packs carrying eight liveries each: desktop Direct practice showed two liveries on the rally car and one on the rallycross car; in a desktop race against seven AI Kestrels only your car wore the chosen livery, and the saved replay played back in that livery while another one was chosen; a simulated-headset VR practice applied the chosen livery. Not yet checked by a player in a headset.
- External car packs can bring their own engine sound: an optional `Audio` entry in the car's manifest, with a ramp-engine sound bank and engine INI under `payload/audio/` (see EXTERNAL_PACKS.md). The launcher registers them for the player's car for the session and restores the shared audio files afterwards; gear, exhaust and AI car sounds stay the donor's. The sound follows the engine revs: DiRT2VR selects the game's legacy engine controller for that car, as for the converted F2004 (0.18.22 played the sweep without following the revs); build each sweep with its pitch rising in proportion to the revs. Checked with the GoRacer Kestrel packs: in desktop lab practice the engine's firing tone stayed within 5 % of the frequency the revs give in 85 % of frames (13 % with 0.18.22) and it sounded right by ear; lab races and replays recorded, played back and restored the audio setup files; in a simulated-headset VR race the controller was active, every frame was shown and memory matched the previous pack. Not yet heard in a real headset.

### Seat position

- The seat position panel now works in CUSTOM and External cars, in VR and on desktop: it showed "Car not identified" and refused adjustments, because only stock cars were in its car list (seen in the GoRacer Kestrel). The car of the current session is now added, and its position is saved under its own car code. The launcher's **Cockpit seat** car list still shows stock cars only. Checked in the lab with the GoRacer Kestrel rally pack: in desktop and simulated-headset Direct practice the seat adjustment recognised the car, which it did not before; opening the panel and saving a moved seat were not tried there, and the CUSTOM Ferrari F2004 was not run. Not yet checked by a player in a headset.

### Custom tracks

- External track packs can offer several lighting conditions (for example Day, Evening, Overcast) from one installation: the pack lists them per layout (`Conditions`, see EXTERNAL_PACKS.md), each condition appears as its own layout entry such as "Katarina Climb · Evening" with its own best times and replays, and the launcher sets the condition's values in the player's own borrowed venue lighting for the session, restoring everything afterwards as usual. A condition can also take a borrowed file such as the sky from another original track, for example a cloudy sky for Overcast. Packs using it need 0.18.29 or later. Checked with launcher tests on a real stock Croatia Rally lighting file (values set, everything else unchanged, recovery removes the file, invalid values and unknown parameters refused). Checked in the lab on desktop with a Polhov Gradec test build offering Day, Evening, Overcast (with Malaysia Rally's cloudy sky) and Morning mist: each condition loaded with its own lighting and sky, and the original files were restored after every session. Not yet checked in a headset, in races or replays, or by a player.

- External track packs can ship a file with an original block left blank and have the launcher fill it from the player's own game file for the session: a layout's optional `Splice` list gives the byte range and its pinned source (see EXTERNAL_PACKS.md). Used for the grass type library inside a track's `grass.grs`. Checked in a desktop lab launch of a lab Polhov Gradec pack: the assembled grass file matched the previously shipped one byte for byte and grass drew normally.
- External track packs can register their layout in the player's own game files instead of shipping modified copies of the game database, language files and tree settings: a layout's optional `Registration` describes the location, track and track model to clone from stock rows, the names to add and an optional tree budget style (see EXTERNAL_PACKS.md). The launcher applies it for the session and restores the original files afterwards; External cars, Direct multiplayer and the launcher's world-record display use the registered database. Checked in desktop lab launches of a lab Polhov Gradec pack (practice and a Rally (staggered) race): the registered database matched the previously shipped copy byte for byte and the original files were restored. Not yet checked in VR, with an External car, or in Direct multiplayer.
- External track packs can borrow original venue files instead of shipping copies: a layout's optional `Borrow` list names files from the player's own game (pinned in `Dependencies`) to copy into its track folder for the session; they are removed afterwards with the rest of the track (see EXTERNAL_PACKS.md). This keeps packs from redistributing game assets and makes them smaller. Checked in desktop lab launches of a lab Polhov Gradec pack (practice and a Rally (staggered) race; Full Replay recording on): the borrowed files were in place during the session and removed afterwards. Not yet checked in VR.

### Graphics

- Distance blur (Experimental, desktop): Graphics → Main → Desktop → Distance blur softens far scenery and the sky while you drive, at Slight, Medium or Strong; the road, cars, near landscape and HUD stay sharp. It uses the same depth as Photo Mode's depth of field, so it needs DX11 and in-game shadows. Off by default; not in VR.

### Compatibility

- NVIDIA shader cache: DiRT 2 closed while loading, with no error, once NVIDIA's shader cache file for the game reached 512 MB. The driver maps the whole file into the 32-bit game, leaving no room for the sound engine. The launcher now removes an oversized DiRT 2 cache file before each launch (other programs' caches are left alone), and the first minutes after that can stutter while the cache rebuilds. Verified in a desktop lab launch: with the 512 MB file put back, the launcher removed it and the game loaded normally. Not yet checked with a VR launch or on AMD/Intel graphics (they keep their caches elsewhere and are not checked).

## 0.18.20 — 2026-11-22 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.20)

Changes since 0.18.11, the last published release. They were tried in the Experimental test builds 0.18.12 to 0.18.19, which were not published; their entries are combined here, and later fixes replace earlier observations.

### Photo Mode

- Camera controls on desktop: zoom (mouse wheel, Page Up/Page Down or D-pad up/down), tilt (Z/C, the keys either side of X, or D-pad left/right), slow precise movement (Ctrl or LB), back to the starting view (R or Y) and clear zoom and tilt (middle mouse button or right-stick click). Looking slows down while zoomed in, the camera eases in and out of movement, and choosing Photo Mode again during the same pause resumes the last shot. Zoom, tilt and easing are desktop-only.
- Saving photos: P (or A) saves the picture as a PNG in Pictures\DiRT2VR, never with the panel or messages. On desktop it is the full rendering resolution; in VR both eyes are saved side by side (left eye on the left) in one PNG ending -SBS, with a small -SBS.json beside it holding each eye's field of view and the eye distance for the 3D viewer.
- Photo panel: a settings list (camera, depth of field, look and, when set up, DLSS 5) chosen with the arrow keys or the D-pad and changed with left/right, with the shortcut keys beside each setting and a bar of the main controls along the bottom. H (or View) hides it. X toggles depth of field and the D-pad zooms and tilts while the panel is hidden. In VR the panel, the controls bar and messages are shown on a layer in front of you (never in the photos), with Move speed, Jump to car, Filter, Brightness and Letterbox.
- Depth of field on desktop: F (or X), autofocus on the picture centre (right mouse button or left-stick click), manual focus (1/2) and blur 1–10 (3/4). It reads distances from the game's shadow pass, so it needs in-game shadows. It is not available in VR: in the lab no depth was found there, also with VR shadows on.
- Looks: nine built-in filters (Off, Vivid, Warm, Cool, Black & white, Sepia, Film, Noir, Cinematic), your own filter presets from Graphics → Filters (their colour settings, approximated on the picture), brightness (5/6), 2.39:1 and 1.85:1 letterbox (L) and a rule-of-thirds grid (T, desktop, on screen only). Filters, brightness and letterbox are in the photos, also in VR, where they apply to both eyes.
- Photo Mode in replays: Esc while watching a replay — from Launcher → Replays, Full Replay after a race, or a race replay after a normal launch (game menus) — opens a replay menu with PHOTO MODE. The replay freezes, the camera starts from the view you were watching (trackside cameras included) and the replay controls are hidden on screen and in photos. Continue plays on from the same moment; after a normal launch, Exit replay leaves it as before.
- Jump to car puts the camera behind a car, in replays and in a paused race (the cars seen while driving are kept through the pause).

### Following cars in replays

- F6 and F5 follow the next or previous car with a chase camera; past the last car the replay's own cameras return, and a short message says which car you follow. Cars are numbered in the order they are first seen, so switching always goes through them in the same order, also in VR. With 3D chase replays on, VR shows the followed car in 3D with head tracking.
- Cars are found from what the game draws (about 0.05 ms of CPU per frame on desktop, about 0.12 ms in VR while driving). Smaller moving objects and parked look-alikes do not count; a car that comes back into view keeps its number; a car out of sight is remembered for a while, and one behind another car is found again along that car's path. A car far ahead that has not been on screen for a while can be chosen again once it is seen.
- Lab checks: a desktop replay of a two-car race switched car 1, car 2, replay cameras twice in the same order; a fake-headset VR replay kept exactly two cars and stayed in 3D while following. Replays with many cars, real headsets and the controller are not covered.

### Launcher → Photos

- A Photos tab next to Replays lists your photos with thumbnails, newest first. View opens a viewer (previous/next, full screen); VR photos can be shown side by side, as either eye, or swapped for cross-eyed viewing. Open, Show in folder, Copy and Delete… (to the Recycle Bin, with a VR photo's view file) manage them.
- View in VR shows photos in the headset with a small viewer (photo_viewer.exe in the package), using the VR runtime chosen in Settings: side-by-side photos give each eye its own picture with the field of view it was taken with, so they are seen in 3D at their real size; other photos appear on a large screen. VR photos saved before their view was stored are shown at 90°. A fake-headset lab run showed all three kinds and stepped between them; a real headset is not covered.

### DLSS 5 Neural Rendering (desktop, optional)

- With your own copy of NVIDIA's DLSS 5 Neural Rendering runtime (not included or downloaded; set its folder under Graphics → DLSS 5 neural rendering), Photo Mode can use it for a neural-rendered look (N), and it can apply while driving (Also while driving, experimental) with the HUD kept sharp. DiRT2VR ships only a small 64-bit helper that loads your runtime and the NVIDIA driver's NGX core. Needs an NVIDIA RTX card.
- Options in the launcher, the Photo panel and, while driving, an F8 panel: Style (Natural, Standard, Cinematic), Strength, Local tone, Local detail, Passes (1–3), Mix with original, Resolution (50–100%) and a full-resolution foveated centre. Driving with it adds one frame of delay.
- A slight flicker across the picture is fixed: Photo Mode reuses the processed picture while the camera stands still, and while driving the effect is averaged over a few frames wherever the picture is not moving.
- Checked in scripted desktop lab runs on an RTX 4080 SUPER with a community runtime; other GPUs, runtimes and the controller are not covered.

### Tracks

- External tracks can include moving scenery: wind-turbine rotors that turn and trains that run along their own railway, in every view including shadows, when the track pack marks these parts. A desktop lab session moved all parts of a Bahía Roja test build; headset and multiplayer checks are pending.

## 0.18.11 — 2026-11-09 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.11)

- Direct now requests the game's race HUD on each PC after the native race start, respecting the saved overall HUD preference. In-game timing, lap, position and gauge visibility still need the queued two-PC check.

- The Direct lobby now lists all 41 stock Race/Practice layouts and 50 stock cars. It also lists installed Mizu Mountain and Pikes Peak layouts, the imported Ferrari F2004 and compatible external car and track packs. Hosts can prepare a point-to-point route as a single run. The host and guest race workers now use the selected layout, multiplayer discipline and both drivers' cars. Two-PC driving on the expanded selection is pending.
- Both PCs check the selected custom car files and the Direct lobby shows which player needs a matching pack.
- Direct checks imported packs in the mod installation and their required original files in the stock game folder you choose. The track list follows the active installation when switching between game copies.
- Private Direct races prepare both players' installed car packs and the selected layout together. Aspen and Smelter Landrush circuits also accept Rallycross cars. External tracks require a race-capable standing grid.

- Direct hosts can set the track, their car and **Laps** before a guest joins. The guest receives the prepared grid; circuits offer 1–20 laps and point-to-point routes use one run. Changing laps clears both ready marks. The selected distance is passed to both native race workers and finish handling. A live race with a changed lap count remains unverified.

- Private Direct race preparation now uses the Landrush event and checks both cars against the selected track. Landrush driving support is still in development.

- Direct keeps both car choices when players pick at the same time. Changing a car clears both ready marks and keeps an already verified custom track ready to use.

- Saved Direct race logs now include front-end update counts to help diagnose a missing race HUD.

- Direct now checks that both PCs have the same lobby build when joining. Older launchers with different race-start behavior could previously enter the same room.

- Each Direct lobby player can choose **Launch in VR on this PC** before a race. Desktop is the default. Two-PC driving with one or two headsets still needs verification.

- The Direct lobby opens with more room for chat. It remembers the last host you joined, saves favorite IPs and finds open local lobbies on opening or when you click **Refresh**. Both players can select the same car.

- Direct now checks administrator launch consent on each PC before preparing a race. Either player can cancel and stay in the same lobby.

- Elevated launches offer a warning with **OK** to continue and **Cancel** selected by default, instead of refusing to start. Acceptance applies only to that launch; DiRT 2 and its loaded mods inherit administrator access. Quiet command-line launches require explicit `--allow-elevated` consent. No game run has been performed for this change.

- Direct practice retains personal-best improvements per car and grade. **Best times…** opens a selected track's history with a car filter; **Launcher → Leaderboards…** shows saved bests with track and car filters. Existing saved times are kept; previously unsaved laps cannot be recovered. These are local results, with track and car conversion versions kept separate.

- Experimental desktop Direct practice shows the selected track and car class's world record in the game's **TARGET** time box, below the lap or stage time. Tracks without a matching record show no target. VR and replay playback retain their existing HUD. This integration still needs an in-game check.

- Experimental builds add **Multiplayer → Direct (Super Experimental)** for two players on the same LAN. Two desktop players verified driving Battersea Air together and starting another race in the same lobby after quitting. The lobby shows recorded laps and times and offers **Save race logs…** for reporting early AI takeover. XLLN remains the default.

- The Experimental Direct lobby adds **Spa-Francorchamps (custom)** for players with matching race packs. Both PCs check their circuit files before enabling a start. Private game preparation and switching back to Battersea have been verified offline. A live two-PC Spa race remains unverified.

- Direct checks a previously prepared game folder faster. It still verifies the SHA-256 of every required file before starting the race.

- **Save race logs…** in the Experimental Direct lobby now records which cars the game's race clock counted as finished. This helps investigate the reported first-lap AI takeover when the other car stays parked.

- The host can finish all three laps of Battersea Air with the guest parked, as confirmed on two PCs. The Direct lobby now reads the game's finish list even when the final lap time is missing. Automatic return with a finisher and a parked, disqualified driver passed a local launcher replay. Verification in a live two-PC race remains open.

- **Apply bindings always visible:** after **Bind device…** on one control, the binding window's review step was taller than the window, so **Apply bindings** and **Cancel** sat below the visible area and were easy to miss. The buttons now stay at the bottom of the binding window on every step, outside the part that scrolls. Checked with automated launcher checks; not yet checked by hand.
- **Scrolling no longer changes settings:** in the launcher, scrolling the mouse wheel over a slider, a drop-down list or a number box changed its value instead of scrolling the long settings page, which made it easy to change a setting without noticing. The wheel now always scrolls the page there, in every launcher window; drag a slider, click a list or use the keyboard to change a value, and an open drop-down list still scrolls with the wheel. Checked with automated launcher checks on the main and driving controls windows; not yet checked by hand.
- **Complete LAN source archive:** the LAN source archives for 0.18.6 to 0.18.10 lacked `tools/lan/filecheck.cpp` and `filecheck.h`, which the LAN library has been built with since 0.18.6. Both files are in the repository at each of those version tags, and `source-archives/lan` now also has a complete archive for each of those versions (`DiRT2VR-<version>-LAN-source-complete.zip`). From the next build the archive includes them, and packaging now stops if a file the LAN library compiles, or a header those files include, is missing from the archive.
- **Visual settings in LAN games:** graphics filters, **Bloom** off, the desktop cockpit seat and field of view, and the experimental Large Address Aware patch were switched off in LAN games, because DiRT 2's race-start check might reject the changed files. That check covers 56 car, track and core files, none of which these settings change, so they now apply in LAN too, on desktop and in VR. **Skip startup logo movies** stays off in LAN, since the check does cover that file. Checked in a desktop LAN race between two PCs with a filter, Bloom off, Large Address Aware and a custom field of view on the host; not yet checked in VR LAN.
- **3D menus after a race:** with **3D menus** on, the level badge in the RV's corner could be drawn separately into each eye after you came back from a race, instead of on the menu panel with the rest of the menu, which broke the 3D effect. It now stays on the menu panel. Checked with SteamVR's virtual headset after ending a time trial and returning to the RV; not yet checked in a headset or after finishing a race.
## 0.18.10 — 2026-11-03 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.10)

- **Wheel buttons in Next event and the seat panel:** on a wheel such as the Logitech G920, only the D-pad worked in the **Next event** panel and the seat panel; **A** didn't confirm, because a wheel had no save or cancel button unless you assigned seat panel buttons. A wheel now uses the buttons you assigned to **Menu Select** and **Menu Back** in **Configure driving controls**, as Xbox controllers use **A** and **B**. Seat panel buttons you assigned yourself still take precedence. Not yet checked on a real wheel.
- **Wheel D-pad binds with a shifter gear engaged:** with a gear engaged on an H-shifter, the binding wizard could take the shifter's gear button (for example "Button 15") instead of a light D-pad press and then keep waiting for it. Menu, gear, view, horn and pause actions now take the D-pad over a button that changes with it, and a D-pad press replaces a button the wizard is still waiting on. Not yet checked on a real wheel.
- **Desktop puddle flicker:** on desktop, water puddles could flicker or shift briefly when you first reached them, the same game bug that 0.17.158 fixed in VR: the game's first update of its water ripple textures uploads only one of the three. The fix now applies on desktop too. Not yet checked while driving on desktop.
- **VR trackside prop shadows no longer switch on and off:** with a **Shadow distance** shared through **Also apply in VR** or a longer **Detailed distance**, shadows of banners, tents, gantries and other trackside props could still switch on and off as you drove or looked around, most visibly around the Tanamera Falls start line. Like tree shadows in 0.18.9, the game draws them from a fixed number of props per shadow map: Tanamera's start area needs about 560 in a 640 m map, but the game allows 200. VR now raises those budgets in the same way (up to 6,000 props per map), which uses well under 1 MB more memory. At the default 14 m and Game distances nothing changes. Not yet checked in a headset.

**After updating:** no track rebuild is needed. Existing settings and best laps are kept.

Please report any problems.

## 0.18.9 — 2026-11-03 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.9)

- **VR runtimes that name no graphics card:** DiRT2VR refused an OpenXR runtime that reports an all-zero graphics adapter, as SteamVR's built-in virtual test headset does, with "Required graphics adapter not found". It now uses the game's own graphics card in that case. Runtimes that name a card, including every real headset, still need that exact card. This lets development tests run VR sessions without a headset.
- **VR tree shadows no longer switch on and off:** with **Detailed distance** above about 50 m, or a **Shadow distance** shared through **Also apply in VR**, whole tree and palm shadows could switch on and off as you drove or looked around, especially in dense forest such as Tanamera Falls. DiRT 2 draws tree shadows from a fixed number of tree billboards per shadow map, sized for its own 14 m and 80 m ranges. Longer ranges cover many more trees, so the game kept changing which ones got a shadow. VR now raises those budgets in proportion to the area each map covers (up to 12,000 tree billboards per tree type and map). At the default 14 m and Game distances nothing changes; at 60 m and 640 m it uses about 10–20 MB more memory. Not yet checked in a headset.
- **Force feedback Keep on, second try:** in 0.18.7 and 0.18.8, **Keep on** never took effect in Direct practice: it waited for a race-start step that Direct practice skips (it only runs when you leave the pause menu, which is why switching force feedback in Options mid-race worked). DiRT 2 also turns the setting off whenever a wheel it doesn't recognise, such as the Logitech G920, becomes the active controller, and the wheel only gets the setting at race start. Keep on now switches the setting back on after that reset and turns the wheel's force feedback on as soon as you start driving. The game log shows a "force feedback: live driving" line with what it found. Checked in a desktop Direct practice without a wheel, including a lab run that turned the setting off before the start; not yet checked on a wheel.
- **Wheel D-pad binds with "All connected devices":** with **Automatic input**, a Logitech G920's D-pad wasn't picked up for **Menu Up/Down/Left/Right** unless the wheel was selected first, and a firm press bound an axis such as "Axis Y" instead. The D-pad no longer waits for the wheel's other buttons to settle, and menu, gear, view, horn and pause actions now prefer a button or D-pad over an axis that moves with the press. Steering and pedals still prefer the axis. Not yet checked on a real wheel.
- **One VR render scale:** **Graphics → VR rendering** now has a single **VR render scale** (50–300%) instead of **Render resolution** and **Headset texture scale**, as in GRID2VR and DIRT3VR. 100% gives the game image as many pixels as your headset's recommended eye image, read at each VR launch; the image stays 4:3 because DiRT 2 also shows its menus on it in VR. The picture sent to the headset always uses its recommended size. Graphics shows the size it will render and your headset's size. Scales that would go over the game's 4800 × 3600 limit use the largest size that fits, and the launcher says so. Your previous Render resolution and Headset texture scale aren't carried over: VR render scale starts at 100%. Not yet checked in a headset.

**After updating:** no track rebuild is needed. Existing settings and best laps are kept, except that VR render scale starts at 100%.

Please report any problems.

## 0.18.8 — 2026-11-03 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.8)

- **Steadier VR shadows:** in VR, shadow edges on walls, scenery and the road could crawl and flicker as you moved, especially with **Detailed distance** above 14 m or a **Shadow distance** shared through **Also apply in VR**. The game re-centres its shadow maps on the camera every frame without lining them up with the maps' pixels, and longer ranges spread each shadow pixel over more ground, so the jumps became visible. VR shadows, and desktop shadows with a **Shadow distance** override, now stay on a fixed grid, so their edges hold still while you drive and look around. Longer ranges are still less sharp. Not yet checked in a headset.
- **Launch no longer fails while the game starts:** a launch could stop with "Object reference not set to an instance of an object. DiRT 2 is still running…" when the launcher checked the game in the instant it was starting. The launcher now keeps waiting for the game window instead.
- **Sharper VR above 150% render resolution:** when **Render resolution** made the game image larger than the headset's eye image (for example 200–300% on a Valve Index at SteamVR's 100% resolution), DiRT2VR shrank it with one sample per pixel, which skipped detail and shimmered, so it looked lower resolution than 150% ([#5](https://github.com/preseznik/DiRT2VR/issues/5)). The image is now averaged over each eye pixel when it's shrunk; at or below the eye size nothing changes. Not yet checked in a headset.
- **Launcher opens with collapsed sections:** since 0.18.5, collapsing a section such as **Graphics → Desktop** could stop the launcher opening on the next start with "Object reference not set to an instance of an object". Remembered collapsed sections now open normally. If you saw this error, delete `collapsed-sections.json` in the launcher's settings folder under `%LOCALAPPDATA%\DiRT2VR`, or update.

**After updating:** no track rebuild is needed. Existing settings and best laps are kept.

Please report any problems.

## 0.18.7 — 2026-11-03 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.7)

- **Force feedback stays on:** for wheels DiRT 2 doesn't recognise, such as the Logitech G920, its force feedback option is off again at every launch. So force feedback was off in Direct practice, Race and LAN, and turning it on in Options didn't last. New **Controls → Driving → Force feedback → Keep on** (on by default) switches it back on at the start of each race, in desktop and VR (DX11). To keep it off, turn Keep on off. Not yet checked on a wheel.
- **VR LAN with 3D beyond the cockpit:** in a LAN race with **3D beyond the cockpit** on, every view, the cockpit included, stayed on the flat theatre screen. VR used the game's flashback recording to tell live driving from replays, and LAN races never record flashbacks. LAN races now count as live driving, which also lets **Remove artificial steering corrections** and chase free look work in LAN. Steering corrections were checked in a desktop LAN race's cockpit; VR LAN with 3D beyond the cockpit is not yet checked in a headset. Until then, VR LAN shows the 3D cockpit with **3D beyond the cockpit** off.
- **VR trees beside and behind you:** in VR, trees you could still see out of a side window, or when looking back, could disappear as you drove past (reported at a custom track's water crossing). The game culls trees against its own narrower camera view, separately from the rest of the scenery that VR already keeps in every direction. VR now gives the main view's trees the same all-round visibility, with their usual draw distance. Shadows, reflections, mirrors and desktop play are unchanged. Not yet checked in a headset.

**After updating:** no track rebuild is needed. Existing settings and best laps are kept.

Please report any problems.

## 0.18.6 — 2026-11-03 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.6)

- **Fixed LAN disconnects at the race start:** a player using DiRT2VR features (always in VR; on desktop with features such as steering corrections, chase free look, extended grass, anisotropic filtering or launcher driving controls) was dropped with "You lost your connection to the session" right as the race began. DiRT 2 checks at each LAN race start that its program code is unchanged, and DiRT2VR's features change it in memory. The LAN support now judges only the game files at that check; a player whose car, track or core data files differ is still refused. Confirmed in a desktop race between two PCs with features on; VR LAN is not yet checked.
- **VR LAN camera shake and motion blur:** on PCs where Windows loads the game at a different address, VR LAN skipped its in-memory removal of camera shake and motion blur ("unexpected code at RVA 66ad20" in the log). It now applies there too. This does not fix the reported VR LAN disconnect at the race start, which is still being investigated.
- **Fixed Transmission having no effect:** in 0.18.4 and 0.18.5, choosing Automatic, Manual sequential, Manual H-pattern or Manual H-pattern + clutch under **Configure driving controls** was saved but never reached the game, so your career's saved transmission stayed in use. The choice now applies at launch. Not yet checked in the game.
- **Wheel D-pads can be bound:** the binding wizard and **Bind device…** now detect a wheel's D-pad (POV hat), for example on a Logitech G920, so **Menu Up/Down/Left/Right** and other button actions can use it. Press straight up, down, left or right. Not yet checked on a real wheel.
- **Live input highlights bindings:** in **Configure driving controls**, pressing a button, the D-pad or moving an axis on the device shown under **Live device input** lights up the bound action's row in the launcher's accent colour.
- **0% dead zone for new wheel and pedal bindings:** newly bound wheel, pedal and Xbox trigger axes start at 0% instead of 3%; Xbox thumbsticks keep 20% so a resting stick doesn't drift. Existing assignments keep their saved values.
- **Next event in Direct practice and Race (experimental):** the pause and finish menus have a new **Next event** row. It opens a panel, over the menu on desktop and in front of you in VR, where you choose Practice or Race, discipline, track, car, opponents and laps with the arrow keys or D-pad. **Start event** closes the game and starts that event directly instead of reopening the game menus; **Cancel**, **Esc** or **B** goes back to the menu. It offers the stock tracks and cars the launcher lists; car grade, opponent cars, difficulty and race start keep the launcher's choices, and a staggered start becomes Automatic on tracks that can't stagger. The launcher's own selection is unchanged. Not yet checked in the game or headset.

**After updating:** no track rebuild is needed. Existing settings and best laps are kept.

Please report any problems.

## 0.18.5 — 2026-11-02 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.5)

- **VR LAN keeps game files unchanged (experimental):** a reported VR LAN race still ended right after the countdown with matching 3D options on both PCs, so the camera-file change in 0.18.4 was not the cause; the game appears to check the files a VR session edits. In LAN, VR no longer edits `cameras.xml` or `postprocess/effects.xml`: motion blur and head camera shake are removed in memory instead, and graphics filters, Bloom off and the experimental Large Address Aware patch are not applied in LAN (desktop or VR). Builds and launcher checks pass; a VR LAN race on two PCs still needs to confirm it.
- **In-game desktop seat panel (experimental):** in desktop Direct practice and Race, the seat panel shortcut (**Tab** by default) now opens the seat panel in the desktop cockpit view too. Arrow keys move the seat (hold **Shift** for sideways), **Page Up/Page Down** change the view angle, and the view follows immediately; **Enter** saves to the desktop seat positions and **Field of view (desktop)**. While the panel is open, its keys no longer reach the car; this also fixes the VR seat panel, whose arrow keys could steer because the game's keyboard was opened before DiRT2VR's input filter. Controllers work too: bind **Open seat adjustment** under **Controls → Seat**; the D-pad moves the seat and **RB/LB** change the view angle (controller use not yet checked by a player). Not in Game menus mode or LAN. Keyboard use checked by a player on desktop (STI, Direct practice).
- **Collapsible sections:** launcher section titles are now buttons, as in GRID2VR: click a title (▾) to collapse its section and click again to expand it. The launcher remembers which sections you collapsed.
- **Separate VR and desktop seats:** **Graphics → Cockpit seat** has a new **Positions for: VR / Desktop** switch. VR and desktop now keep their own seat positions, per car or universal, so a VR seat set to match your real head no longer moves the desktop cockpit view. Positions you saved before stay with VR; desktop starts at the game's position. **Field of view (desktop)** shows in Desktop mode. Launcher checks pass; not yet checked in the game.

- **Fixed External tracks on desktop with a cockpit seat or field of view:** in 0.18.4, desktop Direct practice and Race on an External track stopped before the game started with "Unknown practice track" when a seat offset or a desktop cockpit field of view was set. The same check could stop the depth-of-field step on the External Pikes Peak layouts.
- **External tracks can set their own tree budgets:** an External pack may now include a session copy of `tracks/tree_system_settings.xml`, as it already could for `tracks/ornament_system_settings.xml`. The launcher applies it only while that track runs and restores your original file afterwards. A track with more trees than DiRT 2's built-in styles allow can add its own style, so its trees no longer flicker in VR or wide camera views. See [EXTERNAL_PACKS.md](EXTERNAL_PACKS.md).

**After updating:** no track rebuild is needed. Seats you saved before stay with VR; the desktop seat starts at the game's position.

Please report any problems.

## 0.18.4 — 2026-11-02 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.4)

Also covers the 0.18.1, 0.18.2 and 0.18.3 packages, which were not published.

- **Extended grass distance:** grass no longer stops abruptly a short way from the camera on tracks with dense grass. The grass budget rises from 10,000 to 131,072 clumps on desktop and from 50,000 to 262,144 in VR, so grass fills its normal draw range and fades out there. **Advanced → Graphics → Extended grass distance** is on by default; turn it off to return to the original grass budget if you notice stuttering or crashes. Desktop frame times stayed within about 0.2 ms in tests on Ladang Long and a custom track; one VR headset session on Ladang Long and a custom track ran, with slight hitching noted on Ladang Long.
- **Best times on every track:** shows your best Direct practice time on every track, not only Nordschleife: stock DiRT 2 routes, converted CUSTOM tracks and External tracks. Every completed practice lap counts; point-to-point routes record the full run. The launcher shows the time with its car and grade, plus the game's world record for your car's class. Converted CUSTOM tracks have no world records, so none is shown; External packs can include their own. Existing Nordschleife best laps are kept, and older launchers can still read them. The in-race HUD does not show the world record during practice.
- **Sharper 3D menus in VR:** fixes the blurry, sideways-smeared view outside the RV with 3D menus in VR. The menus' motion blur compared each eye with the other eye's camera; headset eyes now render it without motion. Desktop menus and racing are unchanged. Checked outside the RV on Quest 3 through Virtual Desktop.
- Line up the car Class filter with the other launcher choices: Class now has its own row with its label on the left, and the Car dropdown aligns with Launch mode, Event and Track. Shrinking the launcher window no longer lets **Vehicle setup…** cover the grade buttons or the CUSTOM cars option.
- Shorten the README to download, requirements, installation, a first VR launch and help. Detailed instructions, with their wording kept, move into seven player guides (Playing, Custom tracks, Graphics, Controls, LAN multiplayer, Settings and updates, Troubleshooting), linked from the README. The guides are installed with the launcher in `DiRT2VR/guide`, and the launcher's Instructions page points to them.
- **Driving control presets:** **Controls → Driving → Configure driving controls…** now has **Save preset…** and **Load preset…**, like GRID2VR. A preset keeps your bindings, calibration and both driving checkboxes, so you can switch between, for example, a wheel setup and a controller setup. Loading a preset changes the editor only until you choose **Save driving controls**. Presets are shared by your DiRT2VR installations on this Windows account. Saving and loading are covered by automated checks; switching presets with physical wheels has not been tested.
- **Wheel rotation:** **Configure driving controls… → Wheel rotation…** sets how far you turn your wheel for full steering lock. Enter your wheel's rotation (from its software, or SEN on Fanatec wheelbases; Logitech and Thrustmaster wheels with a fixed range get their maximum suggested) and the rotation you want in DiRT 2, for example 540° on a 1080° wheel. The launcher sets the steering saturation to match and remembers your wheel's rotation, including in presets. This also helps the cockpit wheel keep up with your hands, within each car's animation range. Automated checks pass; it has not yet been driven with a physical wheel.
- **Transmission choice (experimental):** **Configure driving controls…** has a **Transmission** dropdown, like GRID2VR: **Use game setting**, **Automatic**, **Manual sequential**, **Manual H-pattern** or **Manual H-pattern + clutch**. It applies to your car in every launcher mode, on desktop or in VR (DX11), without changing the transmission saved in your career; opponents and the Ferrari F2004, which always uses sequential, are unaffected. Each choice uses the same setting as the matching in-game option. Presets keep the choice. Launcher checks and the native build pass; driving with each choice still needs a player check.
- **FPS + GPU usage in VR (experimental):** **Advanced → Graphics → FPS + GPU usage (VR)** shows a small panel below your view in the headset with the game's submitted frame rate and GPU usage, updated once a second, like GRID2VR's performance display. It starts off and has no effect on desktop play. It is a separate headset layer, so the game's picture and HUD are unchanged. Launcher and native checks pass; it has not yet been checked in a headset.
- **Paddock zoom in VR (experimental):** with 3D menus on, **Advanced → Graphics → Paddock zoom (wheel or stick)** lets you scroll the mouse wheel forward, or push the Xbox right stick up, in the paddock outside the RV to move your view up to 3 m closer to your car, along the game's own camera; scroll back or pull the stick down to return. It resets when the game cuts to another shot. It starts off and only moves the headset view; the game's camera and menus are unchanged. Launcher and native checks pass; it has not yet been checked in a headset.
- **"new" marks (Experimental builds):** settings added since the last published release (0.18.0) show a small green **new** beside them: Extended grass distance, FPS + GPU usage and Paddock zoom under Advanced, and Transmission, Wheel rotation…, Save preset… and Load preset… in Configure driving controls. They disappear once a newer release is published. Stable builds never show them.
- **VR LAN:** every PC now prepares the same game camera file for a VR LAN session, whatever its own **3D beyond the cockpit** and **3D chase replays** choices. In a reported VR LAN disconnect at the race countdown, the host had those options on and the client had them off, and the host's game ended the session at the start. Whether this resolves the disconnect still needs a two-PC VR retest; until then, use the same **Advanced → Graphics** 3D options on both PCs.
- **Desktop seat position and field of view (experimental):** the seat positions under **Graphics → Cockpit seat** (formerly VR cockpit), per car or universal, now also move the desktop cockpit view. The new **Field of view (desktop)** slider sets that view's vertical angle for every car, from 40° to 90°; DiRT 2 uses 52°. The launcher writes both into each car's cockpit camera for the session and restores the original files when the game closes. VR keeps its own seat handling and headset field of view. LAN games are left unchanged, because every PC needs identical camera files. Launcher checks pass; the desktop seat and field of view have not yet been checked in the game.

**After updating:** no track rebuild is needed. Existing settings and best laps are kept. Extended grass distance is on; the FPS panel and paddock zoom start off, the desktop field of view starts at 52°, and **Transmission** starts at **Use game setting**.

Please report any problems.

## 0.18.0 — 2026-10-27 — Stable

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.18.0)

**0.18.0 brings the 0.17.158 build to the Stable channel, replacing 0.16.0. There are no new gameplay changes compared with 0.17.158.**

Highlights since 0.16.0:

- **More ways to race:** direct practice and AI races, selectable car grades and classes, staggered rally starts, saved replays and more chase-camera control.
- **More VR options:** choose SteamVR or system OpenXR, adjust seats for individual cars, use additional 3D camera views and optional 3D menus, with fixes for grass, lighting and water reflections.
- **Custom tracks and cars:** build supported tracks and the Ferrari F2004 from your own source-game files, including Pikes Peak, Nordschleife and Misty Loch. Source games are required; their assets are not included.
- **Photo Mode:** explore a paused offline race with a free camera using keyboard/mouse or an Xbox controller, including stereo depth and head tracking in VR.
- **Easier setup and troubleshooting:** separate career profiles, more graphics and control options, launch progress and help with supported OpenXR add-ons that block startup.

**Updating:** 0.16 users will be offered this Stable update without enabling experimental releases. Install over your existing DiRT2VR installation to retain settings and installed content. Users already on 0.17.158 do not need to rebuild tracks or cars for this promotion.

Optional features and custom content retain their documented experimental limitations. Intermittent Pikes Peak VR startup hangs remain unresolved. The latest Pikes Peak Performance refinements still need headset and longer driving checks; rebuild selected layouts with **Build performance version** enabled to apply those refinements.

## 0.17.158 — 2026-10-26 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.158)

- **VR water fix:** fixes the brief reflection shift when first approaching puddles or crossing water. Confirmed resolved in headset tests on Ensenada and Novigrad.
- **Lighter Pikes Peak Performance builds:** simplifies distant scenery, reduces distant tree shadows and fades out some faraway trees to ease graphics-card load. Nearby trees, roads and mountain views are preserved.
- **Better water diagnostics:** more useful logs when reporting water-rendering problems.

**After updating:** no track rebuild is needed for the water fix. For the Pikes Peak improvements, use **Manage… → Rebuild from source…** for your selected layouts with **Build performance version** enabled.

The latest Pikes Peak refinements still need headset and longer driving checks. Intermittent VR startup hangs remain unresolved. Please report any problems.

## 0.17.153 — 2026-10-26 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.153)

- **Pikes Peak build fix:** fixes “Access to the path is denied” errors caused by read-only DiRT 2 files. Applies to both Standard and Performance builds.

**After updating:** retry the failed build. Already installed layouts remain usable, and your original game files are left unchanged.

## 0.17.152 — 2026-10-26 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.152)

- **Better Pikes Peak performance:** rebuilt tracks use less memory and reduce rendering load without removing scenery.
- **Optional Performance build:** the new **Build performance version** option keeps the full forest and nearby detail, while using simpler distant trees and smaller scenery textures. Available for all four layouts on desktop and in VR. Installed layouts are labelled **Standard** or **Performance**.
- **More useful diagnostic logs:** record graphics-card memory use to help investigate slowdowns and graphics errors.

**After updating:** use **Manage… → Rebuild from source…** for the Pikes Peak layouts you want to update. Check **Build performance version** for the optional changes. Existing layouts remain usable until rebuilt, and unselected layouts are preserved.

Broader driving, gravel VR and 4 GB graphics cards still need testing. Intermittent VR startup hangs remain unresolved. Please report any problems.

## 0.17.151 — 2026-10-25 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.151)

- **Photo Mode (experimental):** pause an offline race or practice session and choose **PHOTO MODE** to explore the frozen scene with a free camera. Use keyboard/mouse or an Xbox controller, with stereo depth and head tracking in VR. Press **Esc**, **B** or **Start** to return to the pause menu, then Continue to resume driving.
- **Help with VR startup problems:** if a supported add-on such as ReShade or OpenXR OBS Mirror blocks VR startup, the launcher identifies it and offers **Disable and retry**. You can remember a successful choice and undo it under **Settings → VR compatibility**. Other applications keep their settings.
- **Clearer launch progress:** see the current startup step and elapsed time until the game window opens. Hiding the progress window lets startup continue. If the game closes before opening its window, the launcher now reports an error.
- **Direct launch fix:** prevent Direct practice and Race closing during startup when Photo Mode is enabled, on desktop and in VR.

Photo Mode requires DX11 and is unavailable in multiplayer and replay playback. Broader track coverage and the new VR startup/recovery flow still need testing. Please report any problems.

**No track or car rebuild is required.**

## 0.17.147 — 2026-10-25 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.147)

- Fix Pikes Peak VR launches being blocked by a misleading LAN/profile configuration error, including Grid races.
- Fix Pikes Peak tracks built from your own DiRT Rally installation failing to launch in VR with an “original game file: postprocess/effects.xml” error.

**Update DiRT2VR and launch again—your installed Pikes Peak layouts do not need rebuilding.**

## 0.17.145 — 2026-10-24 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.145)

- Add Pikes Peak to Build and install using your own DiRT Rally files: tarmac and three gravel lighting conditions, with selective rebuild and removal. Carry over the prepared pack's scenery corrections, collisions, summit introductions, replay cameras and desktop/VR practice, Rally and Grid race modes. Existing prepared packs and their replays are preserved.

- Enable native VR practice, Rally and Grid race on all four prepared Pikes Peak layouts with pack 1.0.8.

## 0.17.143 — 2026-10-23 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.143)

- Enable Full Replay recording, finish-menu playback and saved replays for Pikes Peak pack 1.0.7, with cameras positioned for the course. Report unsupported external-pack replay settings before preparing game files.

- Add desktop support for prepared Pikes Peak tarmac and gravel packs in the normal game folder, with Direct practice, Rally (up to three AI) and Grid race (up to seven AI). Retain the approved scenery, lighting, collisions and summit introductions. Track assets are installed separately; uneven crowd lighting remains a known issue.
- Add a Depth of field checkbox under Graphics → Main → Supported track effects for Pikes Peak. Its camera effects and graphics changes are restored after each session. Other tracks keep their existing effects.

- Add an optional Keep camera angle checkbox beside Free look under Controls → General. Retain the chosen angle relative to the car while driving and in chase replays; automatic return remains the default. Save and relaunch to apply.

- Add Maximum zoom out under Controls → General → Chase camera: 180–1000% of normal distance in 10% steps, defaulting to the original 180%. Mouse-wheel and replay stick/key zoom share the limit. Save and relaunch to apply; the range above 500% still needs player testing.

- Add a Class filter to both stock-car pickers, with All and all seven stock classes. Keep the selected grade when filtering; CUSTOM cars retain their separate list.

- Include all seven previously omitted stock prize cars in both car pickers, opponent selection and per-car VR seat settings. Direct launches retain Rookie, Pro and All-Star selection without changing career unlocks. MG Metro seat movement, saving and relaunch passed a headset check; the other added cars still need headset acceptance.

- Fix seat adjustment becoming unavailable during VR startup when OpenXR creates an additional graphics device.

## 0.17.135 — 2026-10-18 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.135)

- Stop F2004 rear upper suspension arms spinning with the wheels. Rebuild the car from source to apply the correction.

- Restore F2004 RPM-following engine audio and sequential shifting in VR Direct practice and Race by passing its car identity to the renderer.

- Correct remaining VR sun drift on Misty Loch by using the world sunlight direction. Misty Loch Daylight passed a player headset check with bloom off.

- Fix excessive road shaking on Misty Loch by using smooth dry asphalt physics for its roads and pit areas. Rebuild the track from source to apply it; older saved replays need their original track build. Original road geometry is unchanged.

## 0.17.131 — 2026-10-18 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.131)

- Fix distant grass popping in early in dense VR sections by correcting its cache and visibility budgets. The Novigrad crest and chase-camera zoom retest passed a player headset check. Performance impact has not been measured.

- Add an optional Also apply in VR checkbox beside Desktop Shadow distance. Share the selected 160–640 m outer range with VR while keeping Detailed distance separate. Defaults off, requires VR Shadows to be on, and applies after saving and relaunching. Higher ranges can reduce sharpness and performance; headset appearance and performance still need player testing.

- Extend the desktop Shadow distance slider to 640 m, keeping the existing choices and adding 400, 480, 560 and 640 m. Hover over the setting for a short description and the performance/sharpness tradeoff. Save and relaunch to apply; Game remains the default.
- Add an optional desktop shadow distance: Game (default), 160 m, 240 m or 320 m, extending tree shadows farther along the road. Requires DX11 and enabled game shadows; save and relaunch to apply. VR settings remain independent. Short desktop checks confirm extended shadows; broader driving, restart and performance acceptance remain pending. Longer ranges can cost performance and reduce distant sharpness.
- Keep distribution packaging on the 0.17.x version line unless the user explicitly approves the exact version outside that line. Reject unapproved changes before reserving a version or starting a build.
- Select Rookie, Pro or All-Star beside the stock-car picker in Direct practice and Race, applying the grade to the whole grid on desktop or in VR. Custom cars retain their own specification. Saved replays retain the selected grade and new best-lap records show it; existing settings default to Rookie. Broader gameplay and headset acceptance remain pending.

- Allow Ferrari F2004 in experimental grid races on compatible tracks, retaining each track's opponent and AI-path limits. Disabled Launch, Launch VR and LAN buttons explain their restrictions on hover. AI opponents currently retain donor engine audio.
- Retain RPM on the F2004 steering-wheel LCD and add gear and speed in the game's selected units. Replace the player's recorded engine sweeps with steady, source-derived tones, restore RPM-based playback and prevent samples restarting from their beginning. Shorten the inherited buggy clutch timing so shifts produce the expected RPM drop or rise. Rebuild an existing F2004 import to apply these changes. Desktop shift audio passed a player check.
- Select sequential shifting for F2004 sessions without changing the saved game transmission setting. Add an experimental option in driving controls to combine sequential and H-pattern inputs for manual cars, with the latest shift input taking control. Physical shifter and headset acceptance is pending.
- Fix intermittent custom-car preparation failures caused by a database schema file remaining open during cleanup.

- Correct a further source of VR sun drift as the car moves, exposed by Nordschleife Evening. Sun-disc stability and terrain occlusion passed a headset check with bloom off.

- Correct HQ Nordschleife road graffiti, painted lines and tyre marks using glass reflections instead of terrain decal lighting. Rebuild the HQ track after updating. Evening in-game appearance still needs a retest.

- Fix the VR sky sun following the driving camera. Sun movement, terrain occlusion and glare alignment passed Novigrad Raid headset checks with bloom off and on.

## 0.17.120 — 2026-10-16 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.120)

- Add Race start choices: Automatic uses native staggered starts on stock Rally and Trailblazer stages; Grid race keeps the simultaneous start available. Custom tracks retain grid starts. The desktop Spillway Short countdown, timing, finish menu, Full Replay and Restart passed a player check; other stages and VR need acceptance.
- Preserve particle effects when loading newly saved replays in a fresh game process. Older recordings that lack the required effect data stop with an error instead of crashing; those runs must be recorded again.

- Add Quit to the direct-launch finish menu, including when Full Replay recording is off or unavailable. It exits the game without reopening the menus.

- Add Advanced → Graphics → 3D menus (Experimental), off by default. The interactive trailer uses stereo depth and head tracking, with its window imagery following the scene correctly. Loading screens and unsupported views stay flat. Save and relaunch VR to apply. Interior, exterior, menu navigation and the window-reflection correction passed a VDXR headset check; returning from a race still needs acceptance.

## 0.17.118 — 2026-10-16 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.118)

- Fix the CUSTOM car Manage menu throwing a disposed-object error when selecting Rebuild from source or another action.

- Show a concise latest-release summary at the top of the installer, followed by clearly separated older highlights grouped by version.

- Preserve the native distant-scenery visibility range in VR, preventing mountain sections from disappearing on Mizu Mountain. The player approved the 0.17.115 headset retest.

- Correct Ferrari F2004 engine pitch through gear shifts and throttle changes. Rebuild an existing F2004 import after updating to apply the audio fix.

- Add an opt-in Nordschleife high quality conversion with source ambient shading when a supported local CSP patch is available, authored material lighting, RGB normal maps, layered ground surfaces and scenery shadows. Standard builds and course identities remain available. Desktop rendering checks pass for all three lighting presets, and the player approved the 0.17.114 HQ test build.

## 0.17.113 — 2026-10-15 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.113)

- Require DiRT2VR 0.17.113 or later for Misty Loch high quality packs, matching the first supporting Experimental release.

- Make Ferrari F2004 gamepad steering more progressive, with quicker centering relative to turn-in and a lower high-speed steering range. Widen its tyre slip window to make grip loss less abrupt. Full low-speed steering lock, peak grip and engine power are unchanged. Rebuild an existing F2004 import after updating to apply the new tuning.

- Set rebuilt Misty Loch's default road sheen to the same response as the 10% slider setting in Daylight, Evening and Morning Fog, retaining mountain sun occlusion.

- Correct Misty Loch's camera-distance mountain lighting, overly bright grass in shade and blocky road-sheen gaps. Rebuilt tracks retain static sun occlusion, grass receives local ambient shading, and the road visibility mask keeps the same shape at every viewing distance. Standard/HQ desktop checks, a full lap and paired-eye checks pass; the player accepted the visual result. Final HQ headset and repeated in-game restart checks remain pending.

- Import Misty Loch's source baked ambient shading and authored material lighting strengths in HQ builds. Extend the existing Desktop/VR road-sheen control to rebuilt Misty Loch layouts, using the Nordschleife reflection response while retaining mountain sun occlusion. Matched desktop views, a two-lap AI race and paired-eye checks pass; final HQ headset checks remain pending.

- Restore missing Misty Loch scenery shadows in Standard and high quality builds, including buildings, alpha-cutout trees and fences. Desktop and paired-eye rendering checks pass across all three lighting presets; real-headset acceptance remains pending.

- Add an optional Misty Loch high quality asset build with original RGB normal maps, restored material channels and denser roadside vegetation. One selection applies to Daylight, Evening and Morning Fog; the launcher distinguishes installed quality from the next build selection. Standard remains the default. Desktop appearance is accepted; final HQ headset and repeated in-game restart checks remain pending.

## 0.17.112 — 2026-10-14 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.112)

- Refresh the in-app Instructions for VR startup, vehicle setup, replay bindings and recording, Quit, built-in filter presets, road sheen and anisotropic filtering. Remove outdated test-machine notes and update Misty Loch headset status.

- Keep the launcher visible while VR starts, then show and raise the actual game window instead of targeting the temporary loading window. Mouse movement while loading no longer cancels the handoff. The player confirmed DiRT 2 appears in front automatically with VDXR.

- Request focus for the initial VR game window when it starts in the background, including VDXR. Keep the startup window-replacement handoff and stop requesting focus if the player switches to another app. The player confirmed that VDXR inputs worked without clicking the game window in the candidate check.

- Correct VR cockpit exposure that can wash out Misty Loch's Morning Fog. Retain the car's original exposure reference while using the headset's field of view, including with shadows disabled. Stereo rendering checks pass, and the player approved the Morning Fog headset retest.

- Add Spa-Francorchamps to the custom-track catalogue and clarify the six built-in packs, custom-car mode limits and prepared community packs.

## 0.17.109 — 2026-10-14 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.109)

- Improve VR startup centering: wait for active headset tracking and recenter once when cockpit view first begins. The VDXR headset check confirmed the correct starting height without manual recentering.

- Restore the first eight original GRID 2 Spa starting-grid positions, including their staggered spacing and headings. Set spawn heights from the converted road and preserve the approved AI braking. Offline placement and road-support checks pass; the race-start driving retest is pending.

- Restore Spa's 14 authored AI braking sections using DiRT 2-compatible speed holds. Preserve the racing line, scenery and collision. Offline checks pass, and the player approves the Evo X Trailblazer driving retest.

- Add Quit to the custom driving and replay pause menus. It exits the game without reopening Normal Launch; the launcher restores session files afterward.

- Add separate Desktop and VR anisotropic-filtering choices under Graphics → Main: Game, Off, 2×, 4×, 8× and 16×. Game remains the default; DX11 overrides apply to repeating surface textures on the next launch. In-game appearance and performance validation are pending.

- Fix launches getting stuck on recovery without an error when a background file worker hangs while initializing the Windows colour theme.

- Choose OpenXR (system default, including VDXR) or SteamVR on the first VR launch, optionally remember the choice, and change it later under Settings → VR runtime. Desktop launches need no runtime choice. VDXR is experimental; headset rendering and gameplay validation remain pending.

- Add Morning Fog to Misty Loch alongside Daylight and Evening. Rebuild from source for all three presets and subtle road highlights with static mountain occlusion. Preserve the black-band fix and existing course/replay identities. Full-lap and headset acceptance of Morning Fog remain pending.

- Add Natural, Vivid and Muted starter presets under Graphics → Filters, with Day and Night adjustments for Desktop or VR. Use Save as to customize them; Original and existing selections remain unchanged. In-game visual tuning is pending.

- Add experimental Road sheen controls under Graphics → Main, with separate Desktop and VR strengths for Nordschleife. Keep the installed track default, or choose 0–100% for the next launch without rebuilding. Other surfaces remain unchanged.

- Correct overly shiny Nordschleife asphalt in Daylight, Overcast and Evening while preserving its original colour and detail. Rebuild the track with the updated converter to apply the correction.
- Add an Evening lighting option for Misty Loch alongside Daylight. Rebuild the track from Manage to add both presets; existing Daylight installs remain usable. Keep the dry road shading and black-band fix in both presets. Evening gameplay and headset acceptance remain pending.

- Correct Ferrari cockpit lighting normals to fix flickering on the steering wheel and cockpit surfaces. Rebuild the car from Manage after updating.

- Let the CUSTOM track list grow with the launcher window, scrolling only when the available height is filled.

- Add Spa-Francorchamps under CUSTOM tracks → GRID 2. Build the full GP circuit from your installed Spa DLC for Direct practice and Race on desktop or in VR, including timing sectors and replay cameras. Race supports 1–7 opponents and 1–20 laps; rebuild existing Spa packs once for the separated starting grid. VR and AI driving acceptance remain pending.

- Fix Ferrari steering-wheel surface shimmer and improve cockpit texture filtering. Rebuild the car from Manage after updating.

- Allow Ferrari F2004 Direct practice on all compatible stock and custom tracks, in desktop and VR. Preserve track mode checks and combine external-track registration safely. Expanded track and headset acceptance remain pending.

- Keep custom-track descriptions and build instructions fully visible when an error appears, including in narrow windows and with larger text.
- Export installed custom tracks and cars as ZIP packs from Manage, then extract them into another DiRT2VR game folder without rebuilding. Include complete installed layouts and verify pack files while exporting; cancellation keeps existing archives intact.
- Save failed custom-track and car build reports when diagnostic logging is enabled, with the log location included in the error details.
- Discover prepared external track packs from a separate external folder, with Refresh, an External source category and clear explanations for incomplete packs. Original files return after play; saved replays require the same pack version and contents. Prepared external cars appear in CUSTOM cars and can be combined with supported tracks when their capabilities allow it. Missing or changed replay packs are reported before launching.
- Keep intact saved replays visible when their external packs are missing, and fix a playback failure affecting recordings with empty animation-name tables.

- Filter CUSTOM tracks by source game using a dropdown with checkmarks. Show only installed layouts, keep tracks needing repair visible, and remember the filters with Save settings. Hidden selections cannot be launched accidentally.
- Add **CUSTOM cars (Experimental)** beside both Car selectors. Import Ferrari F2004 from your local Assetto Corsa installation; stock cars remain available.
- Drive the Ferrari in desktop Direct practice on Battersea Air and Nordschleife Daylight, with its body and cockpit, fitted driver, V10 audio, live cockpit RPM display and handbrake.
- Reduce Ferrari cockpit shake while preserving physics and right-stick look. Correct suspension animation, body shading and contact shadows.
- Add cancellable builds, source-folder selection, installation checks, rebuilding and uninstalling. Ferrari best laps are kept separately; custom-track and car changes restore together after play.
- Ferrari handling and some visual details remain approximations. AI races, LAN, career and saved full-replay playback are not supported for this car yet. Car assets are generated locally and are not included in downloads.

## 0.17.88 — 2026-10-11 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.88)

- Full-race recording is now opt-in: use the ON/OFF slider in Launcher → Replays before launching. Off by default, including after updating. Instant replay, rewind and existing saved-replay playback remain available; Auto-save requires recording to be on.

- Fix flickering black bands on Misty Loch's road at certain viewing angles while retaining its surface detail. After updating, rebuild Misty Loch from Manage to apply the fix.

## 0.17.86 — 2026-10-11 — Experimental

- Add an optional Large Address Aware setting under Advanced → Memory. It gives DiRT 2 more address space on 64-bit Windows and may help crashes when changing races. Off by default; the original executable is restored after each launcher session. This is experimental, not a confirmed fix for all reported crashes.

## 0.17.85 — 2026-10-11 — Experimental

- Fix Aspen night layouts being blocked at launch by an unnecessary shadow-map requirement. Existing track builds do not need rebuilding.
- Add Controls → Replay for playback and camera bindings. Xbox left-stick up/down now zooms chase replays by default; keyboard Page Up/Page Down and mouse-wheel zoom remain available.
- Include memory availability at track transitions in diagnostic logs to help investigate reported multi-race crashes. This does not claim to fix those crashes.

## 0.17.84 — 2026-10-10 — Experimental

- Fix custom tracks incorrectly requesting another rebuild when launching with visual filters or Bloom disabled. Already rebuilt tracks can be launched without rebuilding again.

## 0.17.83 — 2026-10-10 — Experimental

- Make required custom-track rebuilds stand out above the launch settings with a bold green message and a gentle pulse. Reduced-animation and high-contrast settings retain a steady message.

## 0.17.82 — 2026-10-10 — Experimental

- Misty Loch now offers native VR practice and experimental desktop/VR races with 1–7 AI opponents and 1–20 laps. Rebuild an existing Misty Loch pack to add its eight-car starting grid; existing practice installs remain usable.

- Add a custom-track catalogue with source games, course descriptions, all Aspen and Smelter layouts, supported play modes and current limitations; link it from the README.

- Keep Full Replay motion smooth when frame-rate-independent rewind is enabled.

- Add Launcher → Main / Replays, with Save last replay, optional auto-save, compressed storage and desktop/VR playback. Check the recorded cars and track before launching. This experimental library supports locally recorded direct-launch sessions; replay sharing is not supported yet.

- Automatically clear old update installers, abandoned track-build files and older diagnostic logs while the launcher is idle. Keep recent downloads, the latest log sessions, user settings and recovery backups.

- Remove outdated Subaru-only guidance from the setup and cockpit instructions.

- Watch a completed Direct practice or Race run with Full Replay. Esc or controller B opens a replay pause menu; press again or choose Continue to resume from the same point. Full Replay starts over; Exit replay returns to the finish menu. Incomplete recordings are unavailable.
- Add an experimental Keep running when unfocused option under Advanced → Gameplay. It is off by default and targets automatic Alt+Tab pauses; manual pause remains available. Desktop replay playback and manual pause checked; driving and VR background behavior remain unverified.

## 0.17.79 — 2026-10-09 — Experimental

- Add a Vehicle setup popup for stock and CUSTOM direct launches, with the game’s five-position gear ratio, downforce, suspension, ride height, differential and brake-bias controls. Save one setup for Practice and Race on desktop or in VR, or leave the game’s setup in use.

## 0.17.78 — 2026-10-09 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.78)

- Correct automatic Assetto Corsa folder detection for custom-track builds.
- Add Misty Loch from Assetto Corsa as a full 6.45 km circuit for one-lap desktop Direct practice. Conversion uses only the player's DiRT 2 files and Misty Loch 1.4 folder.
- Preserve Misty Loch's layered road and terrain textures, add roadside grass from its own plant sheet, and animate the waterfall, lake and floating boats. Lighting and some source effects remain approximations.
- Show Misty Loch on the loading intro and raise its camera above the start straight.

## 0.17.76 — 2026-10-09 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.76)

- Fix wheels and pedals missing from Driving controls → Live device input even when the binding wizard detects them.

## 0.17.75 — 2026-10-09 — Experimental

- Fix typing in headset reply cards triggering game controls, including C changing camera; checked in the headset.
- Fix missing trackside shadows and close-range shadow pop-in in cockpit VR, confirmed at Baja Spillway Long. Shadows remain experimental and off by default.
- Add VR shadow quality and a detailed-distance slider under Graphics → Main. The recommended 14-metre default retains the tested appearance. Longer distances remain experimental and may cause shadow flicker on walls and scenery; a warning appears when increasing the range.
- Add optional diagnostic timing to help investigate sudden VR slowdowns.

## 0.17.74 — 2026-10-09 — Experimental

- Improve coarse and flickering trackside shadows in cockpit VR, including Baja Spillway. Shadows remain optional and experimental; some shadow-detail pop-in remains while driving.
- Reply directly to guided headset-test cards: press Enter to type, Enter again to send, or Escape to cancel. You can send follow-up replies without pausing the game or returning to the desktop chat.

## 0.17.72 — 2026-10-09 — Experimental

- Add an optional Crowds switch under Graphics → Main → VR rendering. It starts off; enabling it shows spectators using the game's saved crowd quality on the next VR launch. Desktop settings are unchanged. Crowd rendering remains experimental.

## 0.17.71 — 2026-10-09 — Experimental

- Add optional 3D chase replays in Advanced → Graphics, with head tracking during playback and while paused. Cinematic replay angles remain on the flat screen.
- Extend chase-camera free look and zoom to replays, using your existing mouse and controller settings. Use the game's replay camera buttons to select chase or cinematic views.
- Keep the native near chase camera available when expanded VR views or 3D chase replays are enabled.

## 0.17.70 — 2026-10-08 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.70)

- Improve preparation, recovery and cleanup when game files are read-only, including menus, graphics settings and offline profiles. Retain original file protection after interrupted sessions and report locked files more clearly.
- Allow updates and removal of read-only launcher package files without changing permissions on the game folder.

## 0.17.68 — 2026-10-08 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.68)

- Applying the Xbox preset now also fills missing keyboard controls with the game's default keys, while keeping your custom keyboard bindings. Apply the preset again and save if an earlier preset left keyboard controls blank.
- Fix VR preparation failing on read-only camera and effect files. Original file contents and read-only flags are preserved through recovery.

## 0.17.67 — 2026-10-08 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.67)

- Refresh the README with current custom tracks, Filters and chase-camera controls. Clarify desktop/headset requirements, saved Experimental update preferences, track rebuild instructions and remaining headset limitations.

- Hide the Windows mouse pointer over the game picture while chase-camera Free look is active. Restore it for pause, menus, other camera views and switching apps; window borders keep their usual cursor.

- Scroll the mouse wheel to move the experimental chase camera closer or farther away, without holding a button. Zoom retains the field of view and native obstruction checks. Desktop zoom is player-approved; headset validation remains pending.

- Choose Hold left, Hold right or Always on for chase-camera mouse look using the mouse-icon buttons in Controls → General. Existing settings keep Hold right. Save settings and relaunch to apply.

- Hold the right stick pressed in to look behind the car with chase-camera Free look enabled. Releasing returns to the normal chase view, including while stopped.
- Remember the launcher's window size and maximized state automatically. Reopening adapts to the current screen and display scaling; closing never saves uncommitted game-setting edits.

- Organize Controls into General, VR, Driving and Seat tabs. General contains cockpit animation and the new experimental chase-camera free look, with separate mouse/stick sensitivity and an Invert vertical switch.
- Orbit the chase camera with the right stick or by holding the right mouse button. Keep your chosen angle while stopped and return behind the car when moving. Free look defaults off; desktop testing is approved, while VR validation remains pending.

- Enable experimental VR for Mizu Mountain Direct practice and Race. Change its pre-race location label to MIZU; rebuild an existing Mizu pack to update the label.

- Add desktop Race to Mizu Mountain with up to seven AI opponents, your choice of opponent cars and race difficulty. Existing Mizu installations need Manage → Rebuild from source once. Each race covers the full route once; LAN remains unavailable.
- Add Mizu Mountain to CUSTOM tracks. Build the full 10.4 km daylight route from your own GRID 2 installation and launch Direct practice or experimental Race.

- Choosing a preset in the Filters editor now also selects it for Desktop and VR. New, imported and copied presets become selected too; Save settings and relaunch to apply. The two launch selectors can still be changed separately.

- Add Graphics → Filters with separate Desktop and VR presets, Day/Night adjustments, and import/export. Keep Original or create your own colour, bloom and exposure settings; save and relaunch to apply. Main retains the existing graphics controls and Bloom master switches. Initial desktop use is player-approved; headset and differing-preset LAN comparisons remain unverified.
- Restore filter changes after play or an interrupted launch while preserving custom-track lighting and external file edits.

## 0.17.56 — 2026-10-07 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.56)

- Add separate Bloom switches under Graphics → Desktop and VR rendering. Turn off the soft glow around bright areas while retaining colour grading, exposure and shadows. Both default to On; save and relaunch to apply. Original effects are restored after play.

## 0.17.55 — 2026-10-07 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.55)

- Correct the Nordschleife player progress marker in Direct practice and Race while retaining all eight timing checkpoints. One-lap sessions show checkpoint ticks; multi-lap Race uses the game's lap divisions. Existing packs need no rebuild; the launcher applies and restores the circuit route for each desktop or VR session.

- Fix Nordschleife Build and install rejecting a converted pack made with the accepted alternate DiRT 2 light-animation file. Check the receipt against the actual verified sources while retaining version and layout checks.

- Show one Nordschleife best practice lap and its car across Daylight, Overcast and Evening. Retain the fastest existing saved lap when changing lighting presets.

- Fix Nordschleife builds rejecting the compatible LF-only variant of DiRT 2's Battersea light-animation file. Keep validation strict for other source files and record the actual accepted source hashes.

## 0.17.52 — 2026-10-06 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.52)

- Enable experimental native VR for Nordschleife Direct practice and Race in Daylight, Overcast and Evening. Use the existing stereo/OpenXR launch path and retain the one-to-twenty Race lap selection. Existing packs need no rebuild; full-course headset rendering and performance still need player testing.

- Allow one to twenty laps in Nordschleife desktop Race, matching the other circuit events. Remember the selected race lap count when switching conditions, locations or Direct practice. Existing race packs need no rebuild; full multi-lap AI race completion remains experimental.

- Add desktop Race to all three Nordschleife lighting presets, with one lap, one to seven AI opponents, car selection and race difficulty. Rebuilding older solo packs adds eight separated road-supported starting slots. Retain previous best laps because the timed course is unchanged. AI race completion remains experimental.

- Restore the complete ten-layout Aspen and ten-layout Smelter locations and their existing launcher, conversion and session features alongside Nordschleife. Correct the 0.17.47 package regression. Keep the Nordschleife best-lap row beside its location details after switching packs.

- Add Nordschleife under CUSTOM, built locally from your installed Assetto Corsa standard circuit. Include the full course, trackside scenery and distant landscape, Daylight/Overcast/Evening presets, GPS outline, eight timing checkpoints and best completed lap with its car for each preset. Correct road recovery near 11.8 km and restore the asphalt detail layer. A complete evening desktop lap is player-tested; lighting, visibility/LOD refinement and VR remain pending.

- Include effective DiRT2VR settings, driving calibration, initial seat positions and build details in each diagnostic session folder. VR traces now identify observed track/route loads and player cars, including changes between events; the career series title is not yet available. Logging remains opt-in, and in-game transition testing is still pending.

- Fix Up/Down navigation in the pause and finish menus for Direct practice and Race. Their vertical choices no longer require Left/Right.

- Fix a direct Race startup crash introduced by the opponent-name correction in 0.17.43.

- Give direct Race opponents distinct driver names instead of repeating Travis Pastrana across the grid.
- Correct single-word launcher profile names on compact leaderboards and profile displays, including existing profiles. Saves and career progress are unchanged.

- Make CUSTOM-track checking and building progress larger and green, with a nearby **Stop build** button. Stopping safely keeps installed tracks; final installation finishes without interruption.
- Choose the game’s six difficulty levels for stock and CUSTOM-track Race launches. Each custom location remembers its own choice; existing settings keep the game’s difficulty.
- See live controller, wheel and pedal input in Driving controls, including axes, buttons and POV hats, without changing bindings.
- Carry forward Up/Down navigation for the direct-session pause and finish menus.

- Enable Direct practice, Race, desktop/VR and any installed car across all Aspen and Smelter layouts. The four Head-to-head courses allow one AI opponent to match their two-car grids; other layouts allow up to seven. Current tracks need no rebuild. Expanded AI/VR coverage and duel-course timing still need testing; knockout Head-to-head rules are not included.

- Lower Buttermilk exposure by default to retain detail in bright snow. Climb's improvement is confirmed in desktop testing; Descent still needs a check, and the abrupt brightness border remains. No track rebuild is needed. Original-exposure and bloom-off comparisons remain available; other tracks keep their existing exposure.

- Switching between custom-track locations reuses successful file checks during the current launcher session. Installation changes trigger a new check; Manage → Verify installed files always checks again.

- Choose which Aspen or Smelter layouts to build or rebuild, with Select all / Select none and remembered choices for each location. Only selected layouts are converted; other installed layouts are kept.

- Restore normal colours after the Buttermilk diagnostic and test restored road-shading detail on Climb and Descent. Rebuild Aspen from Manage after updating; the abrupt snow brightness boundary remains unresolved in the latest driving test.

- Test a shared scenery-format correction for Smelter, including log and timber piles, while preserving breakable objects. Remove the unsuccessful whole-venue visibility experiment. Rebuild Smelter from Manage after updating; general Maple Woods flicker has improved in testing, but log piles remain missing.

- Add Aspen’s four Landrush and two Head-to-head courses with source lighting defaults. Use Manage → Rebuild from source to add missing layouts. New courses still need broader gameplay checks.

- Add the remaining nine Smelter layouts with layout-specific conditions. Use Manage → Rebuild from source to add missing layouts. Active rain remains unavailable; new layouts still need broader gameplay checks.

- Fix missing County Loop lake and puddle water. Retain the extended scenery visibility ranges. Rebuild Smelter from Manage after updating.
- Test a compatibility correction for missing County Loop concrete barriers. Rendering still needs confirmation on the gaming PC.

- Keep Experimental patch updates in their existing version series.
- Add a local Smelter County Loop test, built from your own DiRT 3 files. This first layout supports desktop Direct practice in the Subaru STI; rendering and driving still need playtesting. Other Smelter layouts, Race and VR follow later.
- Organize CUSTOM tracks by pack, with separate saved settings and a Manage menu for verification, rebuilding and removal. Existing Aspen installations and choices are preserved.
- Fix recovery after an interrupted rebuild of an unchanged custom-track version.

## 0.17.23 — 2026-10-04 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.23)

- Mark the previously reported PC1060 VR launch crash resolved after the user could no longer reproduce it in 0.17.22 (4 October 2026). This supersedes the earlier PC1060 crash warning; no additional crash fix was introduced.

- Reduce short-range VR detail changes for trackside props such as tire stacks, flags and scaffolding, and allow more of them to remain visible. The user tested 0.17.23 and approved the solution for the reported Hammada Circuit pop-in. Performance impact has not been measured. Desktop rendering is unchanged.

## 0.17.22 — 2026-10-02 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.22)

- Fix the remaining cockpit wheel judder in VR by keeping experimental steering correction active between frames, following the confirmed desktop fix in 0.17.21. The PC3080 headset check confirmed that the remaining judder is gone. Enable Remove artificial steering corrections and leave Observe only unchecked, then save and relaunch.
- On PC1060, VR launches succeed with steering correction off but can crash with it enabled. Keep this experimental option off on affected setups while the cause is investigated.

## 0.17.21 — 2026-10-02 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.21)

- Extend experimental cockpit steering correction to desktop DX11 play, including Normal Launch, Practice, Race and LAN. It stays off by default and does not force the desktop camera into cockpit view.
- Add Observe only to compare the original animation with hooks active but no correction. Optional diagnostic logging now records wheel-animation positions and hand-blend weights alongside steering input. Desktop testing confirmed that correction removes the wheel judder. VR verification, including the earlier missing-hands/static-wheel report, remains pending.

## 0.17.20 — 2026-10-02 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.20)

- Check account sign-in before loading a career for Direct practice and Race. Already-signed-in accounts skip the prompt; players who need it can sign in through GFWL before the event. Normal Launch and Direct practice passed the PC3080 sign-in check.
- End a direct launch cleanly if sign-in is canceled or the game reports a career-load error, restoring temporary files and showing an explanation instead of continuing into the event. Existing saves are unchanged.
- Include early work on cockpit wheel judder under Controls → Cockpit animation → Remove artificial steering corrections (Experimental), off by default. It does not resolve the issue yet; keep it off for normal play.

## 0.17.19 — 2026-10-02 — Experimental (local diagnostic build)

Local test build; included in 0.17.20.

- Extend optional direct-launch logging to show profile enumeration outcomes and automatic career-load status. This investigates the remaining freeze with Current game career; it is not a confirmed freeze fix. Fresh-profile Practice and Return to menus passed the PC3080 check in 0.17.18.

## 0.17.18 — 2026-10-02 — Experimental (local test build)

Local test build; included in 0.17.20.

- Add opt-in, bounded startup and steering diagnostics for the reported direct-launch freeze and cockpit wheel jitter. Both issues remain under investigation; existing careers and the default logging-off setting are preserved.
- Correct GFWL compatibility initialization for desktop Practice/Race when optional rewind and driving overrides are off. PC3080 startup-freeze validation remains pending.
- Keep monitoring the game when optional window inspection is denied; show saved launch errors as previous failures instead of claiming a closed game is still running. Diagnostic logging now retains the exception details in the existing session report.

## 0.17.17 — 2026-10-02 — Experimental (local test build)

Local test build; included in 0.17.20.

- Add Controls → Cockpit animation → Remove artificial steering corrections (Experimental), off by default. This candidate targets extra wheel/hand twitch in cockpit VR while keeping the original rotation range. Driving and headset validation are pending; it does not provide full 540°/900° wheel matching.

## 0.17.15 — 2026-10-01 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.15)

- Add optional experimental VR shadows under Graphics → VR rendering, off by default. Save and relaunch to apply. Shadows may still produce incorrect brightness or excessive bloom; turn them off if the picture looks wrong.
- Add Advanced → Graphics → 3D beyond the cockpit (Experimental), off by default. Try bonnet, bumper and chase views with stereo depth and head tracking; menus, dialogs and replays stay on the virtual screen. Seat adjustments remain cockpit-only. The external views passed the user headset check; some camera switches briefly show the virtual screen during the transition.
- Reduce unintended brightness changes when experimental VR shadows are enabled. Shadows remain optional and experimental.
- Add lower, fixed in-headset instructions and capture status for guided troubleshooting. Normal play is unchanged.

## 0.17.14 — 2026-09-30 — Experimental (local build)

Local test build; its shadow changes are included in 0.17.15.

- Add Shadows (experimental) under Graphics → VR rendering, off by default. Try shadows at your saved game quality; desktop play is unchanged.
- Correct sunlight-shadow placement for off-centre VR eye views.

## 0.17.13 — 2026-09-30 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.13)

- Fix recentering while tilting your head: the cockpit, menu screen and fixed HUD retain a level reference. Live head movement and saved seat adjustments are preserved. The recenter fix passed the user headset check.
- Default Headset texture scale to 100% for new settings and Reset graphics defaults, preserving existing saved choices.

## 0.17.12 — 2026-09-30 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.12)

- Add a Profile tab to create separate fresh or 100% completed careers and choose which one to play. Your existing career stays unchanged; completed careers include stock cars, liveries, rewards, All-Star upgrades and teammate relationships.
- Use the selected career for desktop and VR launches, including LAN and Return to menus. Graphics settings and launcher bindings remain shared.
- Limit new profile names to letters and numbers, and add confirmed deletion for launcher-created careers. The current game career is protected.
- Show saved career details; unreadable values, garage counts and intermediate completion percentages show Unavailable. Existing careers cannot be unlocked by this feature.

- Automatically use a newly created profile for your next launch.
- Highlight the active profile in green and label it Active, separately from the row you are browsing.

## 0.17.11 — 2026-09-30 — Experimental

Local test build; included in 0.17.12.

- Limit new profile names to letters (A–Z) and numbers (0–9) to avoid broken names in the game's menus. Existing profiles remain usable.
- Add Delete profile for launcher-created careers, with confirmation. Your current game career is protected.

## 0.17.10 — 2026-09-30 — Experimental

Local test build; included in 0.17.12.

- Add a Profile tab to create separate fresh or 100% completed careers and choose which one to play. Your existing career stays unchanged.
- Use your selected career in desktop and VR launches, including LAN and Return to menus. Completed careers include All-Star upgrades and teammate relationships.
- View saved career details in the launcher. Details that cannot yet be read reliably show Unavailable.


## 0.17.9 — 2026-09-30 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.9)

- Fix Aspen launch preparation failing when original game files are read-only. Restore their original contents and read-only flags after play; file errors now identify the affected path.

## 0.17.8 — 2026-09-30 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.8)

- Add **Settings → Appearance → Modern interface** for a compact launcher with clearer binding cells. Classic remains available; existing installations keep their familiar look.
- Add **Use universal seat position** under Graphics → VR cockpit. Adjust one shared position for every car, or turn it off to return to saved per-car positions.
- Keep all nine optional seat and panel bindings inside one collapsed section. **Open seat adjustment** remains the recommended way to move your seat.
- Improve dark-theme readability, tighten Graphics rows and mark the recommended 150% render resolution with a green notch.
- Reduce VR pop-in for terrain, trackside objects, grass and trees, and improve detail on nearby cars.
- Add car selection, Practice/Race and desktop/VR launch options for Aspen. Choose **Rebuild Aspen** once to enable AI opponents on existing installations. These options remain experimental; custom-track LAN is unavailable.
- Add Pause and menu actions to driving bindings and the Xbox preset. Keyboard capture also accepts Escape.
- Show these release highlights in a scrollable **What's new** page during installation and updating.

## 0.17.6 — 2026-09-29 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.6)

- Fix Aspen track building failing with "Access to the path is denied" when original game files are read-only. Original files stay unchanged, and cancelled builds can clean up their temporary files.
- Reduce download sizes compared with 0.17.4: Setup is about 47% smaller and the ZIP about 39% smaller. A fresh installation also takes about 19% less space.
- Keep existing Aspen tracks usable without rebuilding. Building new tracks still works offline and supports cancellation.

## 0.17.4 — 2026-09-29 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.4)

- Added an experimental CUSTOM tracks launcher flow for locally building Aspen's four Rallycross layouts from the player's own DiRT 3 Complete Edition and DiRT 2 installations. Installation is explicit; installed layouts can be verified and launched offline.
- Added source fingerprints, verified bundled conversion tools, staged installation and recovery of shared track files. Aspen remains restricted to desktop solo Subaru STI practice with its layout-specific lighting. Ice has less grip than packed snow in the user's comparison; exact DiRT 3 handling is not claimed.
- Keep Aspen tower glows and lit lamp faces in a persistent terrain layer. As a limited fallback for the remaining flicker, omit only the 12 decorative ski-hillside beams on Snowmass Sprint; preserve its other beams, towers, lamp faces and lighting, and leave the other layouts unchanged. The rebuilt candidate passed the user's hillside, timed-lap, reset and restart check.
- Preserve reconstructed Aspen snow surfaces and opaque depth in the distant terrain layer. The converter now includes Snowmass Sprint's accepted terrain-distance settings, resolving the reported ground colour transition and hillside tower disappearance in the tested view. Other layouts retain their existing distance settings.

- Recommend the seat-adjustment panel in Controls and tuck the six optional movement bindings into a section that starts collapsed.

## 0.17.3 — 2026-09-28 — Experimental

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.17.3)

- Adjust your VR seat height, depth and sideways position separately for each car. Use **Graphics → VR cockpit**, or press **Tab** while stopped in cockpit VR to open the adjustment panel.
- Use the arrow keys or controller D-pad to move, hold **Shift / Xbox X** for sideways movement, **Enter / A** to save or **Escape / B** to cancel. Add optional movement and panel bindings in Controls. Saved positions survive recentering and relaunching.
- Add **Advanced → Frame-rate-independent rewind (Experimental)**, off by default. Keep more rewind history at high FPS without limiting gameplay. Initial Subaru/Velebit desktop checks passed; broader event and VR rewind testing remain pending.
- Seat-panel movement, save/cancel and persistence passed the reported headset check. Physical wheel navigation and broader rendering checks with adjusted seats remain unverified. Extreme positions can reveal missing interior geometry.
- Available through the launcher only with **? → About → Include experimental releases** enabled. Use **Return to stable…** in About to go back if needed.

## 0.16.0 — 2026-09-28

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.16.0)

- Introduce optional experimental builds for smaller changes and early testing. This lets regular releases focus on more substantial improvements, with fewer update prompts. To try experimental builds, enable **Include experimental releases** in **? → About**; it is off by default.

- Save the experimental-update preference for automatic and manual checks; label experimental builds and offer a confirmed return to the latest stable release with a settings backup.

- Trim internal diagnostics, analysis utilities and legacy test kits from the public repository; retain pinned dependency setup and all build/package inputs.

- Keep development notes and tests out of the public source tree; builds no longer require them. Preserve matching LAN source and license notices.

## 0.15.8 — 2026-09-28

Local test build; included in 0.16.0.

- Add short hover explanations to launcher settings, including what Headset texture scale does and how it differs from Render resolution.

- Add an optional Patreon support link to the README; the mod will remain free forever.

- Make `main` the default branch for tested code and releases; keep unfinished custom-track development separate and retire obsolete branches.


## 0.15.7 — 2026-09-28

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.15.7)

- Higher VR render resolution now increases scene detail instead of falling back to 720p. At full field of view, 150% renders at 2400 × 1800 and 200% at 3200 × 2400.
- Stop sliders and dropdowns flashing when changing settings in the Launcher and Graphics tabs.
- Keep the Graphics resolution readout stable while still updating it when measurements change.

## 0.15.6 — 2026-09-27

Local test build; included in 0.15.7.

- Fix VR resolution falling back to 720p at higher render scales.
- Stop Launcher controls flashing when changing sliders or opponent choices.

## 0.15.5 — 2026-09-27

Internal packaging candidate, superseded by 0.15.6 before deployment.

## 0.15.4 — 2026-09-27

Local test build; not yet published to GitHub.

- Keep Graphics slider changes local to their value/readout controls instead of resizing neighbouring sliders and dropdowns. Confirm that unsupported render sizes can fall back to 1280 × 720; check measured resolution before increasing headset texture scale. The game-side resolution fallback is not fixed yet.

## 0.15.3 — 2026-09-27

Local test build; not yet published to GitHub.

- Stop the Graphics resolution readout from resetting every second when its measurements have not changed. Keep live updates and stable missing/unavailable states. Restore the compact borderless caption within the Desktop group.

## 0.15.2 — 2026-09-27

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.15.2)

- Show requested and measured VR resolution in Graphics to help diagnose blurry output. Clarify that borderless fullscreen applies only to desktop play. The reported resolution issue still needs affected-headset testing.
- Show saved dead zone and saturation beside driving bindings, and refresh them after calibration. Clarify that enabled launcher assignments reapply on launch. The reported wheel dead-zone reset remains unverified; controller defaults are unchanged.

## 0.15.1 — 2026-09-27

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.15.1)

- Extend VR render resolution to 300%, with a native notch and “150% recommended” label. Preserve saved values and the 100% default. High-resolution headset and memory acceptance remain pending.

## 0.15.0 — 2026-09-27

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.15.0)

- Keep release assets to the installer, player ZIP and checksums. Move matching LAN source archives into the repository and remove standalone diagnostic downloads from past and future releases; retain installed licenses and source references.

- Add a VR anti-aliasing slider (Off/2×/4×/8×), defaulting to 2× with high-memory warnings at 4× and 8×. Restore the original desktop MSAA after play.
- Size the HUD's OpenXR texture independently of the eyes, using the source image capped at 2048 pixels on its longest edge. HUD distance and apparent size remain unchanged.
- Add bounded, opt-in graphics failure reports with HRESULT/device-removal status and virtual-address-space snapshots around VR allocations. LAA remains unchanged; PC3/PC4 crash and headset-readability validation are still pending.

## 0.14.4 — 2026-09-27

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.14.4)

- Correct VR startup ordering so the automatic cockpit hook is recorded by the GFWL compatibility layer even without launcher driving overrides. This addresses a concrete regression candidate for PC3/PC4 VR crashes; affected-PC gameplay confirmation remains pending.
- Report file-worker failures with the affected path, exception/HRESULT, exit code and administrator-retry stage. Keep one `worker-error.json` with both attempts, preserve recovery backups, and expand the optional crash collector with preparation diagnostics.

## 0.14.3 — 2026-09-25

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.14.3)

- Distribute matching LAN library source as a separate versioned release ZIP instead of installing `lan-source`. Retain LGPL notices and a source-download link with its checksum under `DiRT2VR/licenses`.

## 0.14.2 — 2026-09-25

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.14.2)

- Exclude developer `/docs` from installer and ZIP packages. Keep the end-user README, changelog, licenses and in-app Instructions; packaged technical-document links point to the matching GitHub release source.

## 0.14.1 — 2026-09-25

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.14.1)

- Add a separate desktop VSync toggle, on by default, independent of borderless. Desktop launches temporarily apply the choice and restore original settings after play; VR retains its own timing setup.
- Reorganize Graphics into compact Desktop, VR rendering and VR HUD groups. Move detailed guidance into the offline ? → Instructions tab.
- Adapt Launcher, Multiplayer, Graphics, Controls, Settings and Help to wide, portrait and compact windows. Groups reflow, bindings stack and LAN rows become tiles at narrow widths; action buttons remain outside scrolling content. Resize checks preserve unsaved settings and keyboard capture.

- Add optional desktop borderless fullscreen under Graphics, off by default. Desktop launches use the primary monitor's native desktop size and the separate VSync preference; display overrides recover after play. VR is unchanged. Desktop borderless display, Alt+Tab and Return to menus passed a local 0.13.0 check; frame-rate comparison is recorded in the launcher implementation notes.
- Correct release history: assign shipped changes to their published versions and dates; retain only unpublished work here.

## 0.12.5 — 2026-09-24

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.12.5)

- Use the working DirectInput wheel reader for Toggle VR and Recenter capture and background session input. Preserve existing Xbox/HID assignments, ignore held switches during capture, and require fresh presses after connection or reconnection. Physical Fanatec shortcut acceptance remains pending.
- VR launches request the real cockpit camera when the game restores its starting view, and start with cockpit VR enabled. Menus and pause screens retain their flat-screen handling; desktop launches retain their saved camera. Headset startup acceptance remains pending.

## 0.12.3 — 2026-09-24

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.12.3)

- Fix driving capture for wheel drivers with nonstandard native offsets or read-only axis ranges. Learn each axis independently so pedal noise cannot block steering. Use modest steering rotation, but require a larger pedal press (45% of full endpoint-resting DirectInput travel) and ignore smaller movement. Game driving sensitivity is unchanged; physical Fanatec validation remains pending.

## 0.12.2 — 2026-09-23

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.12.2)

- Simplify the driving-binding wizard with a large bold action title, action pictograms, a separate step counter and short capture prompts. Binding behavior is unchanged.
- Replace driving-input capture with a guided binding wizard: learn a stable resting position, capture deliberate travel or a button press, and require release before advancing. Walk through all actions, skip/back/review without saving partial changes, detect separate devices automatically, and offer axis/button filters. Constant high handbrake axes and held switches no longer appear as newly engaged controls. Physical Fanatec validation remains pending.
- Add a stock Xbox driving preset and reject identical left/right steering directions or inverted Xbox triggers when enabling overrides. Prevent capturing Xbox stick/trigger return motion as the intended direction; use the game's standard 20% Xbox stick dead zone. Regression tests cover the reported configuration and resting/inverted inputs.
- Direct practice and Race now load the existing profile through the game's native loader before starting the selected event, so saved driving controls can be applied. Local isolated-profile loading succeeds; PC3/Fanatec acceptance is deferred. No extra end-user career or encrypted-save editing is introduced.
- Add Controls → Configure driving controls with optional keyboard, Xbox and DirectInput wheel/pedal assignments, separate-device support, clutch/H-pattern actions and calibration sliders. Overrides apply through the native action parser in DX11 launcher sessions, including desktop launches without OpenXR. Actual-game parsing, native input-helper interop and launcher tests pass; physical wheel and combined LAN/VR acceptance remain pending.
- PC3's user reports no crashes so far with 0.10.2. This is encouraging follow-up evidence; longer-session coverage remains pending.

## 0.10.2 — 2026-09-23

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.10.2)

- Add a candidate VR compatibility fix for Microsoft GFWL 3.5.95.0: its in-memory checksum accounts for intact, recorded mod hooks while retaining checks on other bytes and preserving the original profile APIs. No Windows DLL or career files are replaced. Native checksum/hook tests pass; PC3 crash acceptance remains pending.

### Earlier development and validation notes

- Add opt-in PC3 crash evidence tools and document repeated faults in the system GFWL DLL. Full-dump capture is temporary, limited to the game, and separate from normal diagnostic logging. The underlying VR crash and direct-event wheel-binding issue remain under investigation; no fix is claimed.

## 0.10.0 — 2026-09-23

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.10.0)

- Graphics: add Tree detail and Object detail sliders using the game's native quality presets. Default to the existing game settings, apply only during VR sessions, and restore original values after play. Higher detail can reduce scenery pop-in; track-specific distance limits and headset performance still need comparison.
- Direct practice and Race: stop at a finish menu instead of automatically repeating. Add Restart and Return to menus to the pause menu too. Return to menus closes the direct session, restores temporary files and relaunches Normal Launch in the same Desktop/VR mode; Alt+F4 and ordinary quits do not relaunch. The desktop return path has been tested; headset validation is pending. Custom sessions remain separate from career rewards/results.
- Fixed the tested Ensenada Sprint puddle reflection mismatch by rendering the reflected camera separately for each VR eye while retaining the original reflection draw lists. Water remains visible. Identical-camera/asymmetric desktop benchmarks pass, and the user confirms the reflections look good in Quest 3. Enabled for normal VR launches; desktop rendering is unchanged. Broader tracks, reflection visibility when looking behind, and performance still need coverage.
- Changed fresh/default HUD settings to **1 metre** with **Speedometer / gear / revs** off. Restore graphics defaults uses the same settings; other HUD areas remain enabled. Explicitly saved preferences are preserved on upgrade. Apparent text size is unchanged.

### Earlier development and validation notes

- Added a **HUD distance** slider on Graphics: 1–20 metres in 0.5 m steps, default 4 m. It preserves apparent HUD size, as requested, and supports fixed and follow-view placement. Save and relaunch VR to apply; graphics defaults restore 4 m. Launcher, camera-math and OpenXR submission tests cover the setting. The user's 20 m check did not show an obvious distance change; added a one-time placement receipt when diagnostic logging is enabled. Perceptual headset acceptance remains unresolved.
- The user confirms water no longer appears to pop in with the partial filter removed, but reflections still differ between eyes. Requested input captures reproduce a shared original-camera reflection sampled using different eye projections. A separate per-eye reflection prototype lost vehicle batches in the second view even with identical cameras, so it was removed; no reflection fix is claimed. Normal play produces no capture files.
- Added five visibility toggles below **HUD follows view** for the cockpit HUD's gauges, lap/time, race position, route map and stage progress areas. All start enabled and reset with graphics defaults. These mask the standard HUD layout, including any other overlay sharing a hidden area; menus, virtual-screen and desktop HUDs are unchanged. Desktop captures and all 32 GPU-tested combinations pass; headset and alternative-layout checks remain pending.
- Stopped enabling the legacy two-shader water filter on normal VR launches. It hid some water variants while leaving others visible, a candidate cause of distance-dependent appearance. An unfiltered same-camera inner-scene replay now has matching draw lists. Water remains visible as requested; this is not a verified fix for stereo puddle reflections or straight-line scenery pop-in.
- Added a transparent cockpit HUD layer about four metres ahead, fixed relative to the car by default. Graphics → **HUD follows view** optionally follows head movement; Recenter repositions the fixed layer. HUD drawing is captured once per frame and composed for both eyes, separately from the scene. Desktop captures verify separation of the Baja lap/time, position, route map and speedometer from scenery; GPU, OpenXR lifecycle and launcher tests cover the implementation. Headset readability, placement, follow mode and broader event coverage remain unverified; the user deferred headset testing.

## 0.7.2 — 2026-09-23

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.7.2)

- Fixed the identified LAN race-loading disconnect caused by startup logo skipping. Live 0.7.0 captures identified modified `system\states.bin` as the failed validation record; disabling logo skipping on both PCs allowed both players to drive, finish Battersea and reach results. LAN launches now preserve that file even when the preference is enabled. HOST/JOIN preflight rejects altered definitions, and preparation guards prevent combining LAN and movie edits. Single-player logo skipping and LAN's separate introduction skip remain available. All 378 launcher checks pass; LAN VR remains unverified.
- HOST and JOIN now ask for Desktop or VR on every launch, with Cancel available. LAN VR uses the existing SteamVR preflight, graphics/controls settings and combined recovery of VR assets, graphics, startup movies and the LAN DLL. The shared career and HOST/JOIN endpoint are preserved. Launcher tests pass; multiplayer headset testing is deferred. The loading disconnect is addressed by the startup-definition fix above.

### Earlier development and validation notes

- The 0.6.10 host diagnostic captured the game's session teardown path, but the two-PC loading disconnect persists. The next investigation targets the preceding session-state change; further gameplay testing is deferred.
- Two-PC 0.6.9 testing still disconnects during Battersea loading: PC1 first, PC2 later. Extended opt-in host diagnostics with bounded game-code stack candidates and session API errors to investigate the game's teardown decision. All six native tests pass; this diagnostic change does not claim to fix multiplayer behavior.

## 0.6.9 — 2026-09-22

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.6.9)

- Corrected generated LAN peer addresses so different PCs have distinct, nonzero machine identities. The actual-DLL regression fails on 0.6.8 and passes with the correction; all six native checks pass. Both PCs must update for the next test. Whether this resolves the Battersea race-loading disconnect still requires two-PC confirmation.
- Extended opt-in LAN diagnostics with game-facing send/receive sizes and checksums, plus socket-close call sites. Paired Battersea traces show the host closing its sockets while transport acknowledgements are still flowing; the later client timeout is a consequence. The cause of the host's closure remains under investigation.

## 0.6.7 — 2026-09-22

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.6.7)

- Added opt-in LAN network traces through Settings → Enable diagnostic logging. Each session keeps at most two 4 MiB files containing socket, packet-header, acknowledgement and timeout metadata, without packet payloads. Logging remains off by default. Native logging/transport and launcher tests pass. The two-PC follow-up reached race loading but disconnected at Battersea Rallycross before the grid; that failure remains under investigation.

## 0.6.6 — 2026-09-22

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.6.6)

- Fixed a LAN transport keepalive defect that could time out an otherwise reachable idle peer. Receiving a probe now schedules an acknowledgement through the existing protocol. A regression against the actual DLL fails on the released build and passes with the fix, including ordered data, selective acknowledgements, bounded replies and disconnected-peer timeout. Two-PC lobby/race confirmation is pending.
- Added a read-only LAN startup report tool for ordinal/DLL-loading failures. It records running game/launcher paths, relevant loaded DLLs, file hashes and recovery state without reading saves or changing the installation. The reported client ordinal-43 failure remains under investigation.

### Earlier development and validation notes

- Client startup investigation: the supplied alternate wrapper and its two companions successfully reached regular menus in an authorized separate local test with the unchanged LAN shim. Both client variants are retained. PC2's ordinal-43 failure remains unresolved; a system GFWL identity-library dependency is now a concrete lead. Expanded the read-only report to capture companion files, compatibility settings and mapped DLLs even before normal loader initialization. No compatibility fix or new release is claimed.
- PC2's ordinal-43 report confirms correct game/shim files and an active recovery journal, with a different startup wrapper from the working PC. A direct-start candidate reached LAN initialization but failed the local game check; it was reverted and package 0.6.5 was not released. The client startup issue remains under investigation.

## 0.6.4 — 2026-09-22

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.6.4)

- Fixed blocking updater work after download: verification, recovery and installer startup now run off the window thread, with separate status messages. Recovery retains the session guard and checksum checks; cancellation or recovery errors prevent setup. Older installed launchers need a manual installer update if their updater freezes.

## 0.6.3 — 2026-09-22

[GitHub release](https://github.com/preseznik/DiRT2VR/releases/tag/v0.6.3)

- Enlarged the launcher's initial window and fitted Settings content to the display's working area; smaller monitors retain scrolling.
- Moved multiplayer out of the Launcher mode list into a neighboring **Multiplayer** tab with **HOST**, **JOIN**, **Refresh** and a LAN server browser. HOST retains the native-menu launch flow and advertises a **HOST game running** entry, without claiming a lobby or player count. JOIN adds the selected LAN PC to the game's network peers; players finish joining through the game's Multiplayer / LAN menu. Both PCs need the updated package. Automatic lobby entry remains unfinished. Native/launcher tests and loopback UDP checks cover discovery, expiry and peer setup; two-PC browser/JOIN acceptance is pending.
- LAN now uses the same normal career and graphics settings as desktop/VR play, with the game's Documents lookup unchanged. Removed the temporary import/profile-copy workflow and its controls. Old copy selections are ignored on upgrade; existing copies are left untouched. LAN identity and startup status remain in AppData. Shared-career native and launcher tests pass. The tester confirmed a change saved with the game's **Save Profile** action persisted from LAN into Normal Launch; automatic saving was not established. Post-exit checks confirmed original game-file restoration.
- Added **Skip startup logo movies (all launch modes)**, off by default. Temporarily replaces only the four logo-video states with immediate transitions; legal, attract, first-race and other video states remain intact. Uses guarded, journaled recovery through the normal file worker. Structural/restoration tests pass, and the tester confirmed the logos were skipped during LAN startup. Post-exit checks confirmed original game files restored and all 61 original career files unchanged.
- Added an optional **Skip introduction** checkbox, initially in the separate LAN test kit, off by default. It bypasses the first-run movie and career tutorial decision in process memory, with executable/asset guards; it does not change game files or grant progression. Native guard and settings tests pass. The tester confirmed reaching LAN from a fresh profile without the movie or forced race. This option is now integrated into the launcher as described above.
- Adopt plain `major.minor.patch` versions starting from `0.1.0`, without alpha suffixes. Packaging increments patch for each distribution build; entirely new features increment minor and reset patch, and major changes require an explicit user request. Existing alpha release history is preserved.

### Earlier development and validation notes

- Integrated desktop LAN multiplayer into the normal launcher, installer and ZIP. Select **LAN multiplayer (desktop)** and use **Launch**; the intro-skip checkbox is now under **Settings**. Native host/join/event selection still use the game's LAN menus; launcher lobbies/browser and LAN VR remain unfinished. Persistent LAN profiles live in AppData, and the launcher session manager/file worker perform journaled shim restoration, including recovery of older kit journals. New launcher transaction, settings and offscreen UI tests pass; integrated gameplay acceptance is pending.
- LAN test update: the tester confirmed hosting on PC1, joining on PC2 and both driving/seeing each other in the same race. Race completion and results remain untested. Post-exit checks confirmed exact `xlive.dll` restoration and unchanged existing career files.
- Added a separate `0.2.0` desktop LAN test kit using pinned XLiveLessNess, a fresh process-isolated profile, opt-in launch and journaled restoration of `xlive.dll`. Native profile isolation and eight recovery checks pass; local startup created only isolated save/settings files and left existing career files unchanged. Two-PC race acceptance is pending. Launcher multiplayer lobbies, LAN browser and automatic race startup are not yet implemented.
- Added a LAN multiplayer feasibility plan covering XLiveLessNess reuse, launcher host/join and discovery, native race-start integration, profile/DLL recovery and staged acceptance. The separate native test kit described above implements the first stage; launcher multiplayer integration remains planned.

## 0.1.0-alpha.5 — 2026-09-22

- Numeric launcher settings now use sliders with visible values and one-step arrow-key adjustment, including Graphics, AI opponents and circuit laps. Renamed the Game menus launch mode to **Normal Launch**; existing preferences remain compatible.
- Race adds **Same as driver**, **Mixed** (all installed classes), and **Same class** opponent car choices. Mixed/class grids retain the chosen player car and randomize other installed models, repeating small pools as needed. Solo practice stays solo. The tester confirmed the mixed-grid desktop race works correctly. Same-class grids pass configuration tests; same-class gameplay and crowded-grid VR acceptance remain pending.

- Diagnostic logging toggle in Settings, off by default for new and existing preferences. Disables preflight log files, native trace/CSV/binary output and captures while preserving recovery journals and a single latest headset refresh summary. Existing logs are not deleted. Native logging-on/off and launcher preference tests pass; desktop tests created or changed zero diagnostic files. VR gameplay with logging disabled still needs a headset check.
- Launcher minimizes after starting desktop or VR play and does not restore itself during session-status updates. A focus trace identified DiRT 2 replacing its startup window and leaving another app active. Added a single startup focus handoff to the replacement game window; switching away from the existing game window with new input or a 30-second timeout cancels it. The tester confirmed an acceptable brief focus drop followed by immediate return on desktop. VR focus acceptance remains pending.

## 0.1.0-alpha.3 — 2026-09-21

First public experimental package, including the development changes below.

### Added

- Automatic, nonblocking update check when the launcher window opens, with a clickable **New version available** indicator beside Help / About. Alpha builds include experimental releases; stable builds check stable releases only. Offline checks stay quiet, and downloads/installation remain user-initiated. Package version is `0.1.0-alpha.3`.
- Help / About (`?` or F1) with installed version, build revision/date, Bohloney developer credit and documentation/issues/release links. Launcher package version is now `0.1.0-alpha.2`.
- User-initiated GitHub Release checks with stable/experimental selection, verified installer downloads and an assisted setup handoff for the current game folder. Existing recovery and installer safeguards apply; preferences survive. No silent background updates. ZIP installations can switch to installer-managed updates. Public release-to-release installation remains pending until packaged releases are published.
- Fixed the initial lap override targeting an unused route setup path. A guarded hook now supplies the selected count to the actual demo route descriptor for both Race and Practice. Solo/eight-car desktop diagnostics confirmed three laps in the copied descriptor; the tester confirmed the three-lap HUD and continuation into lap 2 at Baja – Ensenada Sprint. Complete multi-lap finishes and VR acceptance remain pending.
- Configurable 1–20 circuit laps for Direct practice and Race. Point-to-point stages remain one run, identified from the installed game's route metadata. Original executable and database files stay untouched.
- Experimental Race mode beside Direct practice, with 1–7 AI opponents using the selected car, for desktop and VR launch. Solo practice remains unchanged. Retains the repeating direct-start session and Continue-only pause menu; difficulty and normal results flow are not exposed. Desktop player control and seven AI opponents were tester-confirmed at Baja with the Subaru; crowded-grid VR acceptance remains pending.
- Regular desktop Launch beside Launch VR, with both buttons on the left and utility buttons aligned right. Both launch modes support menus and Direct practice; desktop play skips SteamVR and VR graphics/camera overrides. Desktop practice requires DX11 and enables only the human-control change, with a config-only recovery journal. Added `--launch --desktop --no-ui` while keeping the existing quick-launch script in VR mode.
- Fixed direct practice falling back to Croatia: the installed launch path shortened the long generated config argument. The session now uses the verified short `DiRT2VR/p.xml` path, refuses existing-file conflicts and retains recovery of old version 2 journals. Desktop engine reads matched selected Baja and London routes/cars; headset acceptance remains pending.
- Experimental Direct practice on the Launcher tab with event-category, installed-track and car selectors. Uses the game's direct-start path with a guarded, memory-only change restoring human control. Desktop driving, pause/resume and finishing were tester-confirmed at Baja; the session loops afterward and the pause menu only has Continue. Packaged VR and other cars remain unverified.
- Direct-practice preparation journals the selected car camera and a short generated race configuration. Recovery supports existing Subaru journals, preserves external edits and removes only the recorded configuration.
- Graphics tab with scene render resolution, headset texture scale, optional field-of-view cropping, mirror overrides and restoration of defaults. Existing graphics defaults remain unchanged; nondefault values and cropping await headset acceptance.
- Optional headset refresh-rate reporting during preflight; Graphics displays the last reported rate without changing SteamVR/headset settings.
- New DiRT 2 VR rally/headset icon for the launcher executable, window, shortcuts and installer.
- Launcher light/dark appearance follows the Windows app theme at startup on Windows 11. Reopen after a theme change; contrast themes retain the system appearance.
- Visual Basic .NET Windows Forms launcher with a bundled runtime, SteamVR preflight, configurable keyboard shortcuts and Xbox / standard HID button bindings.
- In-place installer and ZIP packaging. Game copying is now a developer failure-testing workflow, not an end-user requirement. Packages contain mod files only.
- A background session manager shared by the GUI and quick-launch script, with original-file backups, durable recovery journals, proxy ownership checks and narrowly scoped file-worker elevation.
- Per-installation settings and logs under Local AppData; restoration preserves unrelated graphics-settings changes and refuses unexpected asset changes.
- Inactive proxy forwarding for normal desktop launches, without VR hooks, XR initialization or diagnostics.

### Validation

- The tester confirmed that the launcher detected the Xbox-compatible controller, captured bindings, launched the game, and supported Toggle VR and Recenter during play.
- Native tests, launcher transaction/input tests and installer install/upgrade/conflict/uninstall checks passed in isolated fixtures. Protected-folder, interruption and broader hardware acceptance remain incomplete.
- Following the reported power outage, inspection found the previous session already restored both original game assets with no pending recovery journal; this does not establish recovery from a power loss during an active write.

### Fixed

- Novigrad road rubble now renders in both eyes by preserving the matching ground-cover instance counts through the second eye. Rubble remains enabled; the tester confirmed the fix in the headset. Other ground-cover shader variants still need coverage.
- Paused cockpit menus and confirmation dialogs now use the virtual screen, preserving the selected VR mode for resume. The tester confirmed the Load Preset Controls dialog is readable and resuming returns to cockpit VR.

### Documentation

- Replaced developer-copy setup instructions with packaged in-place installation, launcher controls, recovery, upgrade and removal instructions.
- Replaced the root README with end-user setup, play instructions, controls, limitations and troubleshooting.
- Moved the previous technical README to `docs/development.md` and added explicit interrupted-run recovery instructions.
- Added this changelog and repository guidance to maintain it alongside future changes.

### Changed

- Fixed a background-session startup crash that could make Launch VR appear to do nothing: Windows Forms text rendering is now configured before theme initialization can create a hidden window.
- Moved game location, runtime selection and setup instructions into Settings. Launcher now holds launch mode and practice selection; saved selections also apply to quick launch.
- Fixed light areas left by native themed TabPages in dark mode and explicitly themed practice dropdown text. Offscreen light/dark rendering checks cover all four tabs.
- Settings version 3 preserves existing graphics and bindings while adding launch mode, track and car preferences. Normal game-menu launch remains the default.
- Split the launcher into Launch, Graphics and Controls tabs. Controls groups each action with its keyboard shortcut and controller/wheel assignments, retaining multiple-device bindings and disconnected assignments.
- Settings migrate from version 1 to version 2 with existing bindings intact. Graphics changes share the existing temporary-file journal and quick-launch lifecycle.

## 2026-09-21 — Development prototype

### Added

- Geometry stereo cockpit rendering with headset-driven eye poses, projections and turning/leaning support.
- `Start-DiRT2VR.cmd` for interactive play using a separate game copy, with temporary settings restored on normal exit.
- A stationary virtual screen for menus and videos, F9 screen/cockpit switching and F10 recentering.
- A reduced-effects Subaru STI camera setup for the current test baseline.
- Frame timing, stereo integrity and memory diagnostics for investigating performance and compatibility.

### Changed

- Disabled expensive capture diagnostics by default during interactive play to reduce diagnostic stalls.
- Enabled scenery visibility in every direction for eligible VR cockpit views. The tester confirmed scenery remained visible when looking left, right and behind. The original visibility behavior is available with `-WideVisibility:$false` for comparisons.

### Fixed

- Recognized trailer/exterior cameras now stay on the virtual screen when cockpit VR is requested.
- F10 recentering no longer freezes the game until a second press.
- Headlights no longer follow the headset view in the tested Subaru Impreza STI Group N night event at Battersea Bridge.
- Trackside scenery, vegetation and buildings no longer disappear on side/rear head turns in the tested scene.

### Known limitations

- No packaged installer or PSVR2 hardware validation yet.
- Broader car/stage coverage, occasional hitching, HUD/mirrors, complete menu/replay transitions, controller bindings for VR shortcuts and headset reconnection remain unfinished.
- Several visual effects remain reduced or disabled. Current tests do not establish full-race timing integrity or a guaranteed headset frame rate.

## 2026-09-16 — Initial investigation

### Added

- Guarded DX11 instrumentation for the supported 32-bit DiRT 2 executable.
- A standalone OpenXR stereo cube diagnostic, seen in Quest 3 through SteamVR. This validated headset presentation, not game VR.
- Scene replay diagnostics that identified missing work when rendering the entire outer scene twice, motivating the later prepared-scene approach.
