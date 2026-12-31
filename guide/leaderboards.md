# Online leaderboards (experimental)

Compare your best times from Direct practice with other players, per track, car and grade. Online leaderboards are **off** until you switch them on. While they are off, the launcher contacts no leaderboard service and sends nothing.

Open **Leaderboards** (in Modern under **Drive**, in Classic as a tab of its own). The **Leaderboards…** button beside the best time opens the same page.

## Look at the boards

1. Switch on **Online leaderboards**. The same switch is in **Best times…**; the two always agree.
2. **All tracks** lists the tracks that have online times, with the fastest driver. Select one and choose **Open**, or pick a **Track** from the list.
3. Narrow the board with **Car**, **Grade** and **Driven in** (desktop or VR). Each driver appears once, with their best time for those filters.

- **Online** shows everybody, 50 drivers a page. **Find me** opens the page with your own line, which is shown in bold.
- **You only** lists your online times, with your place among drivers of the same car on that track. Here you can also delete single times.
- **This PC** shows the times saved on this PC. It works without the Internet and without the switch.

From **Best times…** beside a track, **Open the online leaderboard** goes straight to that track and car.

With one track chosen, the first three places have a gold, silver or bronze medal and coloured text, for whatever car, grade or view you filter by. Under **You only** the medal is for your best time with each car, by your place with that car, and under **This PC** for your three fastest saved times. Lists of all tracks have no medals.

Each version of a custom track has a board of its own, because times from different versions don't compare. You don't have to join to look.

## Join

Under **Your driver**, enter a nickname and choose **Join**. There is no account, email address or password: Windows keeps a key for you on this PC. Joining sends no times.

To use the same driver on another PC, choose **Get a code for another PC** and enter the code there within a day. It works once. Link a second PC if you want to be safe: without a linked PC, you can't change or delete your online times yourself any more, for example after installing Windows again. In that case, ask for their removal in a [GitHub issue](https://github.com/preseznik/DiRT2VR/issues).

You can change your nickname once a day.

## Share your times

Joining alone shares nothing. There are two ways, and you can use both:

- **Share new best times by themselves** sends each new personal best from Direct practice, from the moment you switch it on. The launcher sends them once DiRT 2 is closed, never while you drive. Older times are not sent.
- **Send saved times:** choose **List my times**. The launcher lists what it could send. Untick what you want to keep to yourself, then choose **Send**. With **Include best laps from the career selected under Profile**, the list also has the game's own best laps from that career: one per stock track and car class, marked **Career** and without a date.

**Include External tracks and cars** covers content from track and car packs. It is off at first, because the names of those packs then appear online. Leave it off if you test a pack that isn't public yet.

Race and multiplayer times are not saved by the launcher, so they can't be shared.

## What is sent

| Shown to everyone | Sent, not shown |
| --- | --- |
| Nickname | When exactly you drove the lap, and which lap of the session it was |
| Track and car, with pack versions | Launcher version |
| Grade, desktop or VR | Fingerprints of the game file, the mod and the track and car pack |
| Lap or stage time, and the day | The time to the microsecond, and the public half of your key |

Never sent: your save file, Windows name, email address or details of your PC. The service runs on Cloudflare, which sees your IP address like every website does. The leaderboards use it to limit the number of requests and don't store it.

## Delete your times or leave

- **You only → Delete online time…** removes one time.
- **Unlink this PC…** ends the link with this PC and keeps your online times. Your last linked PC can't be unlinked, only leave.
- **Leave and delete everything…** deletes your nickname and all your online times at once, and unlinks every PC. Backups at Cloudflare can hold older data for up to 30 days.

Times saved on your PC are never changed. Switching **Online leaderboards** off also stops the sharing, but leaves your online times in place.

## Fair times

Times are measured on each player's own PC, so nobody can prove that every time is real. The service refuses impossible entries and holds unusually fast times back until they have been checked; you see those as **Waiting for a check**. Drivers who cheat or use offensive names can be removed.

## If something doesn't work

- **No answer from the leaderboards:** check your Internet connection. Everything else in the launcher works without it. New times are sent later by themselves.
- **A time is missing online:** only personal bests per track, car and grade are saved, on desktop and in VR together. A VR time that is slower than your desktop time with the same car isn't saved, so it can't be shared.
- **Times show no desktop or VR:** they were driven with an older launcher version, or come from a career.
