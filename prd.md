# Halo: product requirements document

A Windows-only floating assist button, like AssistiveTouch on iPhone. This file holds the whole spec: product, behaviour, design, architecture and build plan. "Halo" is a working name.

## 0. Instructions for Claude Code

- Build in the milestone order in section 10. Each milestone must compile and run before the next starts.
- Stop after each milestone, say what to test, and wait for the owner's review.
- This file is the source of truth. Appendix A is the design prototype. Where the prose and the prototype differ, follow the prose.
- Section 12 records decisions made after the first draft. They are already written into the sections above; section 12 is the summary.
- The work is split into issues in `built.md`. Work on one issue per chat, in order, and update its status there when done.
- Build and run on native Windows. WPF does not build or run a GUI inside Ubuntu on WSL.
- Do not add accounts, servers, telemetry, ads or AI features.
- Use current stable NuGet packages and check their documentation before using them.

## 1. Product

**Problem.** Small tools used while working (focus timer, to-do, clipboard history, calming sounds, screen time, shortcuts) sit in different places.

**Solution.** A small dot floats over other windows. Clicking it opens a round wheel of tools. Each tool opens in a glass panel beside the wheel.

**User.** A Windows 10 or 11 user who studies or works at a PC, such as a student.

**Goals**
- Every tool is at most two clicks away (dot, then tool).
- Never steal keyboard focus from the current app unless the user types into a panel.
- Work fully offline. All data stays on the PC.
- Look calm, classy and spacious: frosted glass on deep navy.

**Non-goals for version 1:** accounts, sync, macOS or mobile, per-website tracking, sub-menus, AI.

**Price:** free.

## 2. Window behaviour

### 2.1 Resting dot
- Concentric rings: outer `#202831`, then `#5D6367`, `#91959C`, white centre. Radii as a share of the outer radius: 1, 0.75, 0.65, 0.50.
- 60 px (device-independent) with a 1 px white border at 28% and a soft shadow.
- Fades to 50% opacity when idle (default after 4 s without the pointer over it); full opacity on hover. Both values adjustable in settings.
- Draggable. Snaps to the nearest of the four edges (left, right, top, bottom) on release. Snapping uses the monitor's work area, not its full bounds, so the dot never covers the taskbar. The snapped dot sits 8 px inside the edge, fully visible. Position is remembered per monitor.
- A drag of more than 4 px is a drag, otherwise a click.
- If a monitor is removed or the resolution changes, move the dot back on screen.
- During a focus session a thin `#9FD0FF` arc around it shows progress.

### 2.2 Wheel
- Opens centred on the dot, shifted inward so it is fully on screen.
- Grows from the dot in about 200 ms. At the same time the dot slides to the wheel's centre and turns into the ✕. On close it slides back to its edge position.
- While open, the dot becomes a bare white ✕ (no circle around it) at the wheel centre. Clicking it closes the wheel and panel, and the dot returns.
- Also closes on Esc or a click outside (see 2.3).
- `Ctrl+Alt+Space` opens or closes it from anywhere. It opens at the dot, exactly as a click on the dot does. If registration fails, tell the user and let them choose another.
- Buttons show icons only. The name appears as a tooltip on hover or keyboard focus.
- Keyboard: while the wheel is open, a low-level keyboard hook captures arrows, Tab, Enter and Esc for Halo, and the app underneath does not receive them. Every other key passes through. The wheel never takes focus. The hook exists only while the wheel is open.
- Every open starts with the wheel alone, never with the last panel.

### 2.3 Panel
- Opens beside the wheel, on whichever side has room.
- Only one panel at a time. Choosing another tool swaps the content.
- Closing a panel never stops the timer, sounds, clipboard watcher or screen-time tracker.
- A click outside both the wheel and the panel closes both. The click still reaches the app underneath. A click inside the panel never closes anything.
- The panel opens without taking focus. It activates only when the user clicks into one of its text fields. The previous foreground window is remembered and gets focus back when the panel closes.
- After a clipboard item is pasted, the wheel and panel close.

### 2.4 Tray and system
- Tray menu: show or hide dot, settings, quit.
- Option to start with Windows (on by default after asking at first run).
- First run: a short guided tour of three or four glass cards pointing at the dot, the wheel, a panel and the hotkey. Its last step asks "Start with Windows?" with the switch on. The tour can be skipped and does not show again.
- Single instance only.
- Hide the dot over full-screen video or presentations (setting, on by default). Full screen is the only automatic hide condition.

### 2.5 Known limits (expected, not bugs)
| Situation | What happens |
|---|---|
| Lock screen, admin permission prompts | Dot cannot appear |
| Exclusive full-screen games | May be hidden |
| Start menu, some system panels | May cover the dot |
| Apps running as administrator | Dot shows; pasting into them is blocked |

## 3. Wheel layout

Eight slots, evenly spaced at 45°, clockwise from the top.

| # | Slot | Icon (SVG path, 24×24 viewbox, stroke 1.6) |
|---|---|---|
| 1 | Focus | circle cx 12 cy 13 r 8, plus `M12 9v4l3 2M9 2h6` |
| 2 | To-do | `M4 7l2 2 3-3M4 16l2 2 3-3M12 8h8M12 17h8` |
| 3 | Clipboard | rect x 6 y 5 w 12 h 16 rx 3, plus `M9 5V3h6v2M9 11h6M9 15h4` |
| 4 | Sounds | `M4 10v4M8 6v12M12 3v18M16 7v10M20 10v4` |
| 5 | Wellbeing | `M5 20v-7M12 20V4M19 20v-11` |
| 6–8 | Your shortcuts | `+` (34 px) until assigned |
| centre | Close | `M6 6l12 12M18 6L6 18`, stroke 2, 40 px, round caps |

| Measure | Value (px) |
|---|---|
| Wheel plate diameter | 390 |
| Slot button diameter | 90 |
| Distance from wheel centre to slot centre | 137 |
| Icon size | 42 |

Keep visible gaps between buttons and an open centre. The layout should feel spacious.

## 4. Features

### 4.1 Focus timer
- 25 min work, 5 min break, every fourth break 15 min. All adjustable.
- Start, Pause, Reset. Total focused time today and this week.
- End of a session: Windows notification and soft chime.
- When a work session ends, the break starts on its own. When a break ends, the next work session waits for the user to press Start.
- Sleep or lock pauses the timer; that time is not counted. On return the timer stays paused until the user presses Resume.
- A to-do task can be pinned to a session, to record time spent on it.
- Panel: heading, 200 px progress ring (8 px thick) with the time left in Cormorant Garamond 58 px inside, Pause and Reset buttons (130×44, pill), a "Focused today" row.

### 4.2 To-do list
- Add by Enter or the + button. Ignore empty text.
- New tasks go to the end of the list; drag to reorder. The number shown is the task's current position in the open list (1, 2, 3 from the top) and changes after a drag. Done tasks show no number.
- Tick to complete: green fill, strikethrough, 60% opacity, moved to a Done group.
- Delete with ×, with a short Undo.
- Unfinished tasks carry over to the next day.
- The Done group shows only tasks finished today (local date). At midnight older done tasks are hidden but kept in the database, so focus history can still link to them. The "1 of 3 done" pill counts open tasks plus tasks done today.
- Panel: heading with "1 of 3 done" pill; 6 px progress bar (gradient `#6CB4FF` to `#5EE6A8`); task rows (round 24 px tick, title, small meta line such as "Today", ×); input with + button at the bottom. The list scrolls.
- Empty state: "No tasks yet. Add one below."

### 4.3 Clipboard history
- Keep the last 20 unpinned copied items. Pinned items do not count toward the 20 and are never dropped. Text first; images later.
- Copying text that is already in the history removes the old entry and adds it again as newest, keeping its pin. The history never shows duplicates.
- Types: Link (URL), Code (simple heuristic), Text.
- Click an item: it is pasted into the app that was in front before the panel, and the wheel and panel close. If pasting is blocked (for example the target runs as administrator), leave it on the clipboard, keep the panel open and show "Copied" on the row.
- Pin items; pinned items sort first. Only pinned items are saved to disk. The rest lives in memory and is gone on restart.
- "Clear unpinned" button. Pause switch that stops recording (put it in the panel footer and settings).
- Skip content marked private: respect the clipboard formats `ExcludeClipboardContentFromMonitorProcessing` and `CanIncludeInClipboardHistory` = 0.
- Never log clipboard contents.
- Panel: heading with "Clear unpinned"; search box; filter chips All, Links, Text, Code; rows with a coloured 34 px type tile (`↗`, `</>`, `Aa`), one-line text with ellipsis, meta ("Link · 2 min ago"), pin button; footer "Click an item to paste it".

### 4.4 Calming sounds
| Scene | Layers |
|---|---|
| Rainfall | Thunder, Wind, Drops, Umbrella |
| Beach | Waves, Seagulls, Wind |
| Forest | Birds, Stream, Leaves |
| Night | Crickets, Campfire, Owl |

- Each layer is a seamless loop with its own volume, plus a master volume.
- One scene plays at a time. Switching scene while playing crossfades over about 1 s. Each scene remembers its own layer levels.
- Play and pause. Saved mixes, sleep timer, option to start and stop with focus mode.
- Panel: scene name with a round 36 px play/pause button; four scene chips; one row per layer (icon tile, name, percentage, slider in the layer colour); master slider at the bottom. Layer colours in order: `#C4B0FF`, `#7FF0BD`, `#8CC4FF`, `#FFB3D6`.
- Audio files are not included. Claude builds the mixer with clearly named placeholder files and writes `assets/sounds/NEEDED.md` listing all 13 files (name, format, length, loop requirements). The owner sources the real recordings. Ship only recordings whose licence allows bundling, and record each licence in `CREDITS.md`.

### 4.5 Digital wellbeing
- Time per app, today and over the past 7 days.
- Track the foreground window's process (`SetWinEventHook`, `GetForegroundWindow`).
- Stop counting after 5 minutes without input (`GetLastInputInfo`), and on sleep or lock. Watching long video is a known gap.
- Chrome counts as one app. Records only while Halo is running.
- An app is identified by its executable path. The name shown is the file's FileDescription (for example "Google Chrome"), falling back to the exe name. Store (UWP) apps hosted by ApplicationFrameHost are resolved to the real app.
- Time in Halo's own panel counts like any other app.
- Stores app name and duration only. No window titles or URLs.
- Daily totals are kept for 45 days, then deleted. The panel shows today and the past 7 days.
- Panel: total in large type; one combined bar split by app; then one row per app with colour dot, name, time and bar. Top four apps plus "Others". Colours by rank: `#6CB4FF`, `#A78BFA`, `#5EE6A8`, `#F49AC8`, others `#AAB2D0`.

### 4.6 Your three shortcuts
Clicking an empty `+` opens a picker (no mockup; use the panel style):
- Open an app, folder, file or website
- Screenshot, mute volume, lock screen, show desktop
- Voice typing, magnifier, on-screen keyboard, night light settings
- A recorded keyboard shortcut, such as `Ctrl+Shift+Esc`

An assigned slot shows its own icon and tooltip. Right-click to change or remove it.

Slot icons: an app, file or folder shows its real coloured Windows icon. A website shows its favicon, fetched once when assigned and cached locally; if that fails or the PC is offline, it shows a white globe line icon. System actions and recorded keys use white line icons in the wheel's style.

### 4.7 Settings (no mockup; use the panel style)
Start with Windows, hotkey, idle opacity and delay, hide over full screen, timer lengths, clipboard pause and history size, sleep-timer default, clear all data.

## 5. Visual design

**Fonts** (bundle both; SIL Open Font License): Cormorant Garamond 500/600 for headings and big numbers (lining numerals); Manrope 400/500/600 for everything else.

**Colours**
| Token | Value |
|---|---|
| Navy | `#161C38` |
| Ink (on light) | `#141A33` |
| Accent light blue | `#9FD0FF` |
| Text | `#FFFFFF` |
| Muted text | `#C3C8E4` |
| Wheel plate | `rgba(18,23,48,0.62)` over blur |
| Slot | fill white 9%, border white 18% |
| Slot selected | fill `#FFFFFF`, icon `#141A33` |
| Panel glass | white gradient 16% to 6% at 160°, border white 22%, shadow `0 24 60 rgba(5,8,22,.45)`, inner top highlight white 25% |
| Tooltip | `rgba(10,14,34,.94)`, border white 22%, 12 px semibold, radius 10 |

The blue circles and waves in the prototype stand for the user's desktop. They are not part of the app. The "Halo" title and the captions are presentation only.

**Panel sizes.** The prototype draws the panel at 380×456 and scales it by 1.12. In WPF, build it at the final size:

| Element | Final size (px) |
|---|---|
| Panel | 426×511, corner radius 34, padding 31 |
| Gap between sections | 16 |
| Heading | 40 |
| Body text | 14.5 |
| Meta text | 12.3 |
| List row height | 53–58 |
| Input and + button height | 47 |

Every other size in Appendix A inside the panel is also multiplied by 1.12.

**Glass in WPF.** Transparent WPF windows do not blur what is behind them. For version 1, capture the screen area behind the wheel and panel just before showing them, blur it, and use it as the background under the tint. Moving content will look frozen while open. Windows 11 acrylic (`DWMWA_SYSTEMBACKDROP_TYPE`) is an optional later improvement for the rectangular panel. If capture fails, fall back to solid navy at 92%.

**Readability.** Keep a darker tint behind text when the background is bright.

**Accessibility.** Keyboard navigation around the wheel (arrows, Enter, Esc), visible focus, automation names on every icon button, respect the Windows "reduce animations" setting.

## 6. Tech stack

| Need | Choice |
|---|---|
| Language and UI | C#, .NET 10 (LTS), WPF |
| Pattern | MVVM with CommunityToolkit.Mvvm |
| Tray icon | H.NotifyIcon |
| Audio | NAudio |
| Data | SQLite (Microsoft.Data.Sqlite) and a JSON settings file |
| Notifications | Windows toast notifications |
| Installer | MSIX, for the Microsoft Store. Milestones 1–7 run unpackaged (`dotnet run`); MSIX is added in milestone 8 |
| Start with Windows | Behind an `IStartupRegistration` interface: registry `HKCU\...\Run` while unpackaged, MSIX `StartupTask` once packaged |
| Unit tests | xUnit |
| Tools | Visual Studio Community or `dotnet` CLI, Git, GitHub |

## 7. Architecture

```
Halo.sln
  src/Halo.App        App startup, windows, views, view models, styles, fonts, icons, sounds
  src/Halo.Core       Timer, to-do, clipboard rules, usage accounting, settings (no UI or Win32)
  src/Halo.Windows    Win32 interop, hotkey, clipboard listener, foreground tracking, paste, capture
  tests/Halo.Tests    Unit tests for Core
```

**Windows**
- `DotWindow` and `WheelWindow`: `WindowStyle=None`, `AllowsTransparency=True`, `Topmost=True`, `ShowInTaskbar=False`, extended styles `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`.
- `PanelWindow`: same look, but it must be able to take focus so the user can type. Remember the previous foreground window before it activates, and restore it before pasting.
- Non-activating windows get no key events. Handle Esc and outside clicks with a temporary hotkey or low-level hook that exists only while the wheel is open.
- Declare Per-Monitor V2 DPI awareness. Convert between screen pixels and WPF units in one place.
- Re-assert topmost when the foreground window changes.

**Win32:** `RegisterHotKey`, `SendInput`, `AddClipboardFormatListener`, `SetWinEventHook`, `GetForegroundWindow`, `GetLastInputInfo`.

**Services** run for the life of the app, independent of the panels: timer, clipboard watcher, sound mixer, usage tracker, shortcut launcher.

## 8. Data (in `%LOCALAPPDATA%\Halo`)

```
tasks(id, text, position, created_at, done_at)
focus_sessions(id, task_id, started_at, seconds, completed)
usage_daily(day, app, seconds)           -- primary key (day, app); rows older than 45 days are pruned
pinned_clips(id, kind, content, created_at)
settings.json: dot position per monitor, hotkey, timer lengths, opacity, slots[3], sound mixes, flags
```

Store times in UTC; group "today" by local date. Write settings atomically. A corrupt settings file must not stop the app from starting.

## 9. Quality targets

These are targets to measure, not promises.
- Wheel visible within 200 ms of a click.
- Idle CPU close to 0%; no polling faster than once a second.
- Idle memory under about 150 MB.
- No crash when monitors change, the PC sleeps, or an audio device is unplugged.
- Unit tests for timer states, task ordering, clipboard rules and usage accounting.

## 10. Build order

| # | Milestone | Done when |
|---|---|---|
| 1 | Floating dot | Drags, snaps, remembers position, stays over a browser and a second monitor without taking focus; tray icon works |
| 2 | Wheel | Opens and closes by dot, ✕, Esc, outside click and hotkey; stays on screen at every edge; tooltips show |
| 3 | Focus timer | Full cycle with ring and notification; sleep not counted |
| 4 | To-do | Add, tick, reorder, delete; survives restart |
| 5 | Clipboard | History, search, filters, pin, paste back, private items skipped |
| 6 | Sounds | Rainfall with four layers, then other scenes |
| 7 | Slots, settings, wellbeing | Three shortcuts work; screen time matches a manual check |
| 8 | Polish and ship | DPI scaling, performance, MSIX, Store listing |

Milestones 1 to 4 make a usable first version.

Each milestone is split into smaller issues in `built.md`. Git: commit locally to `main` after each issue that compiles and runs. Stop for the owner's review at the end of each milestone. The owner pushes.

## 11. Open choices

| Choice | Assumed |
|---|---|
| Name | Halo (placeholder) |
| Windows versions | 10 and 11 |
| Slots | 8, one level |
| Sync or accounts | None |
| Sound recordings | Still to be sourced by the owner |

## 12. Decisions log (2026-12-27)

These were settled in a review after the first draft. Each is already written into the section shown.

| # | Topic | Decision | Section |
|---|---|---|---|
| D1 | ✕ position | The dot slides to the wheel centre and becomes the ✕; it slides back on close | 2.2 |
| D2 | Outside click | Closes wheel and panel; the click still reaches the app underneath | 2.3 |
| D3 | After paste | Wheel and panel close; "Copied" shows only when pasting is blocked | 2.3, 4.3 |
| D4 | Timer after sleep or lock | Stays paused until Resume | 4.1 |
| D5 | Phase advance | Breaks start on their own; work waits for Start | 4.1 |
| D6 | Old done tasks | Hidden at midnight, kept in the database | 4.2 |
| D7 | Task numbers | Current position in the open list; done tasks unnumbered | 4.2 |
| D8 | Clipboard duplicates | Move to top, keep pin | 4.3 |
| D9 | Pins and the limit | Pins don't count toward 20 | 4.3 |
| D10 | Audio | Placeholders plus `NEEDED.md`; the owner sources recordings | 4.4 |
| D11 | Scene switch | Crossfade about 1 s, one scene at a time, levels remembered per scene | 4.4 |
| D12 | App identity | Exe path, FileDescription name, UWP resolved | 4.5 |
| D13 | Usage scope | Halo counts; keep 45 days | 4.5, 8 |
| D14 | Packaging | Unpackaged in M1–7, MSIX in M8, startup behind an interface | 6 |
| D15 | Snap edges | All four edges of the work area | 2.1 |
| D16 | Edge inset | 8 px | 2.1 |
| D17 | Hotkey position | Opens at the dot | 2.2 |
| D18 | Wheel keyboard | Low-level hook captures arrows, Tab, Enter, Esc while open | 2.2 |
| D19 | Panel focus | Only when the user clicks into a text field | 2.3 |
| D20 | Reopen | Wheel only, never the last panel | 2.2 |
| D21 | Slot icons | Real app icon or favicon; globe fallback | 4.6 |
| D22 | Auto-hide | Full screen only; idle fade 50% after 4 s as before | 2.1, 2.4 |
| D23 | First run | Short guided tour ending with "Start with Windows?" | 2.4 |
| D24 | Git | Commit locally per issue; review per milestone; the owner pushes | 10 |

## Appendix A: design prototype

This is the source of the interactive mockup: HTML, inline SVG and a small script in a design-canvas template syntax (`{{ value }}`, `<sc-if>`, `<sc-for>`). It will not run by itself in a browser. Read it for layout, icons, colours, states and sample data, and rebuild it in WPF XAML. Do not embed a web view.

```html
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>Glass wheel and tool panel</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Cormorant+Garamond:wght@500;600&amp;family=Manrope:wght@400;500;600&amp;display=swap">
<style>
body{margin:0}
a{color:#9fd0ff}a:hover{color:#fff}
.glass{background:linear-gradient(160deg,rgba(255,255,255,.16),rgba(255,255,255,.06));backdrop-filter:blur(26px) saturate(150%);-webkit-backdrop-filter:blur(26px) saturate(150%);border:1px solid rgba(255,255,255,.22);box-shadow:0 24px 60px rgba(5,8,22,.45),inset 0 1px 0 rgba(255,255,255,.25)}
.slot{position:absolute;width:90px;height:90px;border-radius:50%;border:1px solid rgba(255,255,255,.18);background:rgba(255,255,255,.09);color:#fff;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:5px;font:600 11px Manrope,sans-serif;cursor:pointer;padding:0}
.slot svg{width:42px;height:42px}
.slot:hover,.slot:focus-visible{filter:brightness(1.15);z-index:5}
.slot::after{content:attr(data-tip);position:absolute;bottom:calc(100% + 8px);left:50%;transform:translateX(-50%);padding:6px 12px;border-radius:10px;background:rgba(10,14,34,.94);border:1px solid rgba(255,255,255,.22);color:#fff;font:600 12px Manrope,sans-serif;white-space:nowrap;opacity:0;pointer-events:none;transition:opacity .15s}
.slot:hover::after,.slot:focus-visible::after{opacity:1}
.row{display:flex;align-items:center;gap:12px;padding:0 12px;border-radius:14px;background:rgba(255,255,255,.08);border:1px solid rgba(255,255,255,.1);font-size:13px;min-height:52px;box-sizing:border-box}
.head{display:flex;align-items:center;justify-content:space-between;height:44px;flex:none}
.head h2{margin:0;font:600 36px 'Cormorant Garamond',serif}
.pill{font:600 12px Manrope,sans-serif;padding:6px 12px;border-radius:14px;background:rgba(159,208,255,.16);color:#cfe6ff;border:1px solid rgba(159,208,255,.35)}
.btn{cursor:pointer;border:0;font:600 12px Manrope,sans-serif;color:#fff;background:transparent;padding:0;display:flex;align-items:center;justify-content:center}
.field{height:42px;border-radius:14px;border:1px solid rgba(255,255,255,.22);background:rgba(10,14,34,.35);color:#fff;padding:0 14px;font:13px Manrope,sans-serif;box-sizing:border-box;min-width:0}
.field::placeholder{color:#c3c8e4}
.chip{cursor:pointer;font:600 12px Manrope,sans-serif;height:30px;padding:0 14px;border-radius:15px;border:1px solid rgba(255,255,255,.14);background:rgba(255,255,255,.08);color:#fff}
.ico{width:34px;height:34px;border-radius:11px;flex:none;display:flex;align-items:center;justify-content:center}
.one{white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
input[type=range]{width:100%;accent-color:#9fd0ff;margin:0;height:14px}
</style>
</helmet>
<div style="width:1280px;height:800px;position:relative;overflow:hidden;background:#141a33;color:#fff;font-family:Manrope,system-ui,sans-serif">
<svg width="1280" height="800" viewBox="0 0 1280 800" aria-hidden="true" style="position:absolute;inset:0">
<rect width="1280" height="800" fill="#161c38"></rect>
<circle cx="520" cy="300" r="190" fill="#4f86d9"></circle>
<circle cx="980" cy="150" r="70" fill="#9fd0ff"></circle>
<path d="M0 470C220 360 420 560 700 470S1080 330 1280 420V800H0Z" fill="#4a4a7c"></path>
<path d="M0 600C260 500 480 690 760 590S1120 520 1280 580V800H0Z" fill="#2b3360"></path>
<path d="M0 700C300 620 600 780 900 700S1180 670 1280 690V800H0Z" fill="#10152c"></path>
</svg>
<div style="position:absolute;left:56px;top:48px">
<h1 style="margin:0;font:600 54px 'Cormorant Garamond',serif">Halo</h1>
<div style="font-size:17px;line-height:1.45;width:310px;color:#dfe2f2">Working name · everything you need, one tap away</div>
</div>

<sc-if value="{{ isOpen }}" hint-placeholder-val="{{ true }}">
<div class="glass" style="position:absolute;left:205px;top:225px;width:390px;height:390px;border-radius:50%;background:rgba(18,23,48,.62)"></div>
<button class="slot" aria-label="Focus" data-tip="Focus" onClick="{{ goFocus }}" style="left:355px;top:238px;background:{{ bgFocus }};color:{{ fgFocus }}"><svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" aria-hidden="true"><circle cx="12" cy="13" r="8"></circle><path d="M12 9v4l3 2M9 2h6"></path></svg></button>
<button class="slot" aria-label="To-do" data-tip="To-do" onClick="{{ goTodo }}" style="left:452px;top:278px;background:{{ bgTodo }};color:{{ fgTodo }}"><svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" aria-hidden="true"><path d="M4 7l2 2 3-3M4 16l2 2 3-3M12 8h8M12 17h8"></path></svg></button>
<button class="slot" aria-label="Clipboard" data-tip="Clipboard" onClick="{{ goClip }}" style="left:492px;top:375px;background:{{ bgClip }};color:{{ fgClip }}"><svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" aria-hidden="true"><rect x="6" y="5" width="12" height="16" rx="3"></rect><path d="M9 5V3h6v2M9 11h6M9 15h4"></path></svg></button>
<button class="slot" aria-label="Sounds" data-tip="Sounds" onClick="{{ goSound }}" style="left:452px;top:472px;background:{{ bgSound }};color:{{ fgSound }}"><svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" aria-hidden="true"><path d="M4 10v4M8 6v12M12 3v18M16 7v10M20 10v4"></path></svg></button>
<button class="slot" aria-label="Wellbeing" data-tip="Wellbeing" onClick="{{ goWell }}" style="left: 355px; top: 512px; color: {{ fgWell }}; background: {{ bgWell }}"><svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" aria-hidden="true"><path d="M5 20v-7M12 20V4M19 20v-11"></path></svg></button>
<button class="slot" aria-label="Add shortcut 2" data-tip="Add shortcut" style="left:258px;top:472px;font-size:34px;font-weight:400">+</button>
<button class="slot" aria-label="Add shortcut 3" data-tip="Add shortcut" style="left:218px;top:375px;font-size:34px;font-weight:400">+</button>
<button class="slot" aria-label="Add shortcut 4" data-tip="Add shortcut" style="left:258px;top:278px;font-size:34px;font-weight:400">+</button>
<button aria-label="Close wheel" onClick="{{ closeWheel }}" style="position:absolute;left:368px;top:388px;width:64px;height:64px;border-radius:50%;border:0;background:transparent;color:#fff;display:flex;align-items:center;justify-content:center;cursor:pointer;padding:0"><svg width="40" height="40" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18"></path></svg></button>
</sc-if>
<sc-if value="{{ isClosed }}" hint-placeholder-val="{{ false }}">
<button aria-label="Open wheel" onClick="{{ openWheel }}" style="position:absolute;left:368px;top:388px;width:64px;height:64px;border-radius:50%;border:0;background:transparent;cursor:pointer;padding:0"><svg width="64" height="64" viewBox="0 0 426 426" aria-hidden="true" style="display:block;border-radius:50%;box-shadow:0 0 0 1px rgba(255,255,255,.28),0 10px 26px rgba(5,8,22,.55)"><circle cx="213" cy="213" r="213" fill="#202831"></circle><circle cx="213" cy="213" r="160" fill="#5d6367"></circle><circle cx="213" cy="213" r="138" fill="#91959c"></circle><circle cx="213" cy="213" r="107" fill="#fff"></circle></svg></button>
</sc-if>
<sc-if value="{{ isOpen }}" hint-placeholder-val="{{ true }}">

<div class="glass" style="position:absolute;left:680px;top:202px;width:380px;height:456px;transform:scale(1.12);transform-origin:left center;border-radius:30px;box-sizing:border-box;padding:28px;display:flex;flex-direction:column;gap:14px">
<sc-if value="{{ isFocus }}" hint-placeholder-val="{{ true }}">
<h2 style="margin:0;font:600 36px 'Cormorant Garamond',serif">Focus</h2>
<div style="align-self:center;width:200px;height:200px;border-radius:50%;background:conic-gradient(#9fd0ff 0 72%,rgba(255,255,255,.14) 72%);display:flex;align-items:center;justify-content:center"><div style="width:184px;height:184px;border-radius:50%;background:#2c3157;display:flex;flex-direction:column;align-items:center;justify-content:center"><span style="font:500 58px 'Cormorant Garamond',serif;font-variant-numeric:lining-nums">18:00</span><span style="font-size:12px;color:#d5d8ec">until your break</span></div></div>
<div style="display:flex;gap:12px;justify-content:center"><button style="height:44px;width:130px;border-radius:22px;border:0;background:#9fd0ff;color:#1a1f3a;font:600 14px Manrope,sans-serif">Pause</button><button style="height:44px;width:130px;border-radius:22px;border:1px solid rgba(255,255,255,.3);background:transparent;color:#fff;font:600 14px Manrope,sans-serif">Reset</button></div>
<div class="row" style="justify-content:space-between"><span>Focused today</span><strong>1 h 22 min</strong></div>
</sc-if>
<sc-if value="{{ isTodo }}" hint-placeholder-val="{{ false }}">
<div class="head"><h2>To-do</h2><span class="pill">{{ doneText }}</span></div>
<div style="height:6px;border-radius:3px;background:rgba(255,255,255,.14);flex:none"><div style="height:6px;border-radius:3px;background:linear-gradient(90deg,#6cb4ff,#5ee6a8);width:{{ progress }}"></div></div>
<div style="display:flex;flex-direction:column;gap:8px;overflow:auto;min-height:0;flex:1">
<sc-for list="{{ todos }}" as="t" hint-placeholder-count="4">
<div class="row" style="flex:none">
<button class="btn" aria-label="Toggle task" onClick="{{ t.toggle }}" style="width:24px;height:24px;border-radius:50%;flex:none;border:2px solid {{ t.ring }};background:{{ t.fill }};color:{{ t.tick }}"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 12l5 5 9-10"></path></svg></button>
<div style="flex:1;min-width:0"><div class="one" style="font-weight:600;text-decoration:{{ t.line }};opacity:{{ t.fade }}">{{ t.text }}</div><div style="font-size:11px;color:#c3c8e4">{{ t.meta }}</div></div>
<button class="btn" aria-label="Delete task" onClick="{{ t.remove }}" style="width:24px;height:24px;color:#c3c8e4"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M7 7l10 10M17 7L7 17"></path></svg></button>
</div>
</sc-for>
</div>
<div style="display:flex;gap:8px"><input class="field" style="flex:1" aria-label="New task" placeholder="Add a task" value="{{ draft }}" onChange="{{ typeDraft }}" onKeyDown="{{ keyDraft }}"><button class="btn" aria-label="Add task" onClick="{{ addTodo }}" style="width:42px;height:42px;border-radius:14px;background:#9fd0ff;color:#141a33"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg></button></div>
</sc-if>
<sc-if value="{{ isClip }}" hint-placeholder-val="{{ false }}">
<div class="head"><h2>Clipboard</h2><button class="btn" onClick="{{ clearClips }}" style="color:#cfe6ff">Clear unpinned</button></div>
<input class="field" style="flex:none;height:38px" aria-label="Search clipboard" placeholder="Search copied items" value="{{ query }}" onChange="{{ typeQuery }}">
<div style="display:flex;gap:6px"><sc-for list="{{ filters }}" as="f" hint-placeholder-count="4"><button class="chip" onClick="{{ f.pick }}" style="background:{{ f.bg }};color:{{ f.fg }}">{{ f.name }}</button></sc-for></div>
<div style="display:flex;flex-direction:column;gap:6px;overflow:auto;min-height:0;flex:1">
<sc-for list="{{ clips }}" as="c" hint-placeholder-count="4">
<div class="row" style="flex:none;gap:10px;padding:0 8px 0 10px;min-height:47px">
<div class="ico" style="background:{{ c.tint }};color:{{ c.color }};font:700 12px Manrope,sans-serif">{{ c.badge }}</div>
<button class="btn" onClick="{{ c.copy }}" style="flex:1;min-width:0;display:block;text-align:left"><div class="one" style="font-size:13px">{{ c.text }}</div><div style="font-size:11px;font-weight:400;color:#c3c8e4">{{ c.meta }}</div></button>
<button class="btn" aria-label="Pin item" onClick="{{ c.pin }}" style="width:30px;height:30px;border-radius:10px;background:{{ c.pinBg }};color:{{ c.pinFg }}"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M9 4h6l-1 6 3 3H7l3-3zM12 13v7"></path></svg></button>
</div>
</sc-for>
</div>
<div style="font-size:11px;color:#c3c8e4;text-align:center">Click an item to paste it</div>
</sc-if>
<sc-if value="{{ isSound }}" hint-placeholder-val="{{ false }}">
<div class="head"><h2>{{ sceneTitle }}</h2><button class="btn" aria-label="{{ playLabel }}" onClick="{{ togglePlay }}" style="width:36px;height:36px;border-radius:50%;background:#9fd0ff;color:#141a33"><svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="{{ playPath }}"></path></svg></button></div>
<div style="display:flex;gap:6px"><sc-for list="{{ scenes }}" as="sc" hint-placeholder-count="4"><button class="chip" onClick="{{ sc.pick }}" style="flex:1;padding:0;background:{{ sc.bg }};color:{{ sc.fg }}">{{ sc.name }}</button></sc-for></div>
<div style="display:flex;flex-direction:column;gap:8px">
<sc-for list="{{ layers }}" as="l" hint-placeholder-count="4">
<div class="row" style="min-height:48px;gap:12px">
<div class="ico" style="width:30px;height:30px;background:{{ l.tint }};color:{{ l.color }}"><svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="{{ l.path }}"></path></svg></div>
<div style="flex:1"><div style="display:flex;justify-content:space-between;font-size:12px"><span style="font-weight:600">{{ l.name }}</span><span style="color:#c3c8e4">{{ l.pct }}</span></div><input type="range" aria-label="{{ l.name }} volume" value="{{ l.value }}" onChange="{{ l.set }}" style="accent-color:{{ l.color }}"></div>
</div>
</sc-for>
</div>
<div style="margin-top:auto;display:flex;align-items:center;gap:12px;padding:0 4px"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9v6h4l5 4V5L8 9zM16 9a4 4 0 010 6M19 6a8 8 0 010 12"></path></svg><input type="range" aria-label="Master volume" value="{{ master }}" onChange="{{ setMaster }}"><span style="font-size:12px;width:34px;text-align:right">{{ masterPct }}</span></div>
</sc-if>
<sc-if value="{{ isWell }}" hint-placeholder-val="{{ false }}">
<h2 style="margin:0;font:600 36px 'Cormorant Garamond',serif">Digital wellbeing</h2>
<div><span style="font:500 46px 'Cormorant Garamond',serif;font-variant-numeric:lining-nums">5 h 12 min</span><div style="font-size:12px;color:#d5d8ec">screen time today · sample data</div></div>
<div style="display:flex;gap:3px;height:10px;border-radius:5px;overflow:hidden;flex:none"><div style="flex:134;background:#6cb4ff"></div><div style="flex:96;background:#a78bfa"></div><div style="flex:38;background:#5ee6a8"></div><div style="flex:26;background:#f49ac8"></div><div style="flex:18;background:#aab2d0"></div></div>
<div style="display:flex;flex-direction:column;gap:6px;font-size:13px"><div style="display:flex;justify-content:space-between;align-items:center"><span style="display:flex;align-items:center;gap:8px"><span style="width:9px;height:9px;border-radius:50%;background:#6cb4ff"></span>Chrome</span><strong>2 h 14 min</strong></div><div style="height:5px;border-radius:3px;background:rgba(255,255,255,.12)"><div style="height:5px;border-radius:3px;width:100%;background:#6cb4ff"></div></div></div>
<div style="display:flex;flex-direction:column;gap:6px;font-size:13px"><div style="display:flex;justify-content:space-between;align-items:center"><span style="display:flex;align-items:center;gap:8px"><span style="width:9px;height:9px;border-radius:50%;background:#a78bfa"></span>VS Code</span><strong>1 h 36 min</strong></div><div style="height:5px;border-radius:3px;background:rgba(255,255,255,.12)"><div style="height:5px;border-radius:3px;width:72%;background:#a78bfa"></div></div></div>
<div style="display:flex;flex-direction:column;gap:6px;font-size:13px"><div style="display:flex;justify-content:space-between;align-items:center"><span style="display:flex;align-items:center;gap:8px"><span style="width:9px;height:9px;border-radius:50%;background:#5ee6a8"></span>WhatsApp</span><strong>38 min</strong></div><div style="height:5px;border-radius:3px;background:rgba(255,255,255,.12)"><div style="height:5px;border-radius:3px;width:28%;background:#5ee6a8"></div></div></div>
<div style="display:flex;flex-direction:column;gap:6px;font-size:13px"><div style="display:flex;justify-content:space-between;align-items:center"><span style="display:flex;align-items:center;gap:8px"><span style="width:9px;height:9px;border-radius:50%;background:#f49ac8"></span>Spotify</span><strong>26 min</strong></div><div style="height:5px;border-radius:3px;background:rgba(255,255,255,.12)"><div style="height:5px;border-radius:3px;width:19%;background:#f49ac8"></div></div></div>
<div style="display:flex;flex-direction:column;gap:6px;font-size:13px"><div style="display:flex;justify-content:space-between;align-items:center"><span style="display:flex;align-items:center;gap:8px"><span style="width:9px;height:9px;border-radius:50%;background:#aab2d0"></span>Others</span><strong>18 min</strong></div><div style="height:5px;border-radius:3px;background:rgba(255,255,255,.12)"><div style="height:5px;border-radius:3px;width:13%;background:#aab2d0"></div></div></div>
</sc-if>
</div>
</sc-if>

<div style="position:absolute;right:28px;top:300px;width:60px;height:60px"><svg width="60" height="60" viewBox="0 0 426 426" aria-hidden="true" style="display:block;border-radius:50%;box-shadow:0 0 0 1px rgba(255,255,255,.28),0 10px 26px rgba(5,8,22,.55)"><circle cx="213" cy="213" r="213" fill="#202831"></circle><circle cx="213" cy="213" r="160" fill="#5d6367"></circle><circle cx="213" cy="213" r="138" fill="#91959c"></circle><circle cx="213" cy="213" r="107" fill="#fff"></circle></svg></div>
<div style="position:absolute;right:20px;top:370px;width:76px;text-align:center;font-size:12px;color:#e4e6f4">Resting dot</div>
<div style="position:absolute;right:23px;top:415px;width:70px;height:70px;border-radius:50%;background:conic-gradient(#9fd0ff 0 72%,rgba(255,255,255,.2) 72%);display:flex;align-items:center;justify-content:center"><div style="width:64px;height:64px;border-radius:50%;background:#161c38;display:flex;align-items:center;justify-content:center"><svg width="58" height="58" viewBox="0 0 426 426" aria-hidden="true" style="display:block;border-radius:50%;box-shadow:0 0 0 1px rgba(255,255,255,.28),0 10px 26px rgba(5,8,22,.55)"><circle cx="213" cy="213" r="213" fill="#202831"></circle><circle cx="213" cy="213" r="160" fill="#5d6367"></circle><circle cx="213" cy="213" r="138" fill="#91959c"></circle><circle cx="213" cy="213" r="107" fill="#fff"></circle></svg></div></div>
<div style="position:absolute;right:20px;top:495px;width:76px;text-align:center;font-size:12px;color:#e4e6f4">In focus</div>
<div style="position:absolute;left:56px;bottom:32px;font-size:13px;color:#dfe2f2">Press a tool on the wheel to open its panel</div>
</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{"$preview":{"width":1280,"height":800}}'>
class Component extends DCLogic {
state = {
tab: 'well', open: true, draft: '', query: '', filter: 'All', copied: null, playing: true, scene: 'Rain', master: 60, levels: {},
todos: [
{ id: 1, text: 'Finish DS assignment', meta: 'Today', done: true },
{ id: 2, text: 'Reply to team messages', meta: 'Today', done: false },
{ id: 3, text: 'Practise two SQL questions', meta: 'Added yesterday', done: false }
],
clips: [
{ id: 1, type: 'Links', text: 'https://github.com/your-name/halo', age: '2 min ago', pinned: false },
{ id: 2, type: 'Text', text: 'Meeting moved to 4 pm', age: '10 min ago', pinned: false },
{ id: 3, type: 'Code', text: 'SELECT name FROM students;', age: '25 min ago', pinned: false },
{ id: 4, type: 'Text', text: 'you@example.com', age: '1 h ago', pinned: true }
]
};
addTodo() {
const text = this.state.draft.trim();
if (!text) return;
this.setState({ draft: '', todos: [...this.state.todos, { id: Date.now(), text, meta: 'Just added', done: false }] });
}
renderVals() {
const t = this.state.tab, on = '#ffffff', off = 'rgba(255,255,255,.09)';
const go = (tab) => () => this.setState({ tab });
const st = this.state;
const todos = st.todos.map((x, n) => ({
text: (n + 1) + '. ' + x.text, meta: x.done ? 'Done' : x.meta,
line: x.done ? 'line-through' : 'none', fade: x.done ? 0.6 : 1,
ring: x.done ? '#5ee6a8' : 'rgba(255,255,255,.45)', fill: x.done ? '#5ee6a8' : 'transparent', tick: x.done ? '#141a33' : 'transparent',
toggle: () => this.setState({ todos: st.todos.map(y => y.id === x.id ? { ...y, done: !y.done } : y) }),
remove: () => this.setState({ todos: st.todos.filter(y => y.id !== x.id) })
}));
const done = st.todos.filter(x => x.done).length;
const kinds = { Links: ['Link', '↗', '#8cc4ff', 'rgba(108,180,255,.2)'], Text: ['Text', 'Aa', '#c4b0ff', 'rgba(167,139,250,.22)'], Code: ['Code', '</>', '#7ff0bd', 'rgba(94,230,168,.18)'] };
const clips = st.clips
.filter(c => (st.filter === 'All' || c.type === st.filter) && c.text.toLowerCase().includes(st.query.toLowerCase()))
.sort((a, b) => b.pinned - a.pinned)
.map(c => ({
text: c.text, meta: st.copied === c.id ? 'Copied' : kinds[c.type][0] + ' · ' + (c.pinned ? 'pinned' : c.age),
badge: kinds[c.type][1], color: kinds[c.type][2], tint: kinds[c.type][3],
pinBg: c.pinned ? '#9fd0ff' : 'transparent', pinFg: c.pinned ? '#141a33' : '#c3c8e4',
copy: () => this.setState({ copied: c.id }),
pin: () => this.setState({ clips: st.clips.map(y => y.id === c.id ? { ...y, pinned: !y.pinned } : y) })
}));
const filters = ['All', 'Links', 'Text', 'Code'].map(name => ({ name, bg: st.filter === name ? '#9fd0ff' : 'rgba(255,255,255,.08)', fg: st.filter === name ? '#141a33' : '#fff', pick: () => this.setState({ filter: name }) }));
const waves = 'M3 9c3-3 6 3 9 0s6-3 9 0M3 15c3-3 6 3 9 0s6-3 9 0';
const wind = 'M3 9h11a3 3 0 10-3-3M3 15h15a3 3 0 11-3 3M3 12h7';
const leaf = 'M5 19C5 9 11 5 20 5c0 9-5 14-13 13M5 19l8-8';
const drop = 'M12 4c4 5 6 8 6 10a6 6 0 01-12 0c0-2 2-5 6-10z';
const bolt = 'M13 3L5 14h6l-1 7 8-11h-6z';
const umbrella = 'M3 12a9 9 0 0118 0zM12 12v6a2 2 0 004 0';
const sets = {
Rain: ['Rainfall', [['Thunder', bolt, 30], ['Wind', wind, 45], ['Drops', drop, 75], ['Umbrella', umbrella, 50]]],
Beach: ['Beach', [['Waves', waves, 70], ['Seagulls', 'M3 10q4-4 9 2q5-6 9-2', 25], ['Wind', wind, 40]]],
Forest: ['Forest', [['Birds', 'M3 10q4-4 9 2q5-6 9-2', 55], ['Stream', waves, 60], ['Leaves', leaf, 35]]],
Night: ['Night', [['Crickets', leaf, 50], ['Campfire', 'M12 3c1 5 6 6 6 11a6 6 0 01-12 0c0-3 2-4 3-6 0 2 1 3 2 3 1-3 0-5 1-8z', 65], ['Owl', 'M6 8a6 6 0 0112 0v7a6 6 0 01-12 0zM9 10h.01M15 10h.01', 20]]]
};
const colors = [['#c4b0ff', 'rgba(167,139,250,.22)'], ['#7ff0bd', 'rgba(94,230,168,.18)'], ['#8cc4ff', 'rgba(108,180,255,.2)'], ['#ffb3d6', 'rgba(244,154,200,.2)']];
const layers = sets[st.scene][1].map(([name, path, def], n) => {
const key = st.scene + name, value = st.levels[key] ?? def;
return { name, path, value, pct: value + '%', color: colors[n][0], tint: colors[n][1], set: (e) => this.setState({ levels: { ...st.levels, [key]: Number(e.target.value) } }) };
});
const scenes = Object.keys(sets).map(name => ({ name, bg: st.scene === name ? '#9fd0ff' : 'rgba(255,255,255,.08)', fg: st.scene === name ? '#141a33' : '#fff', pick: () => this.setState({ scene: name }) }));
return {
todos, clips, filters, layers, scenes,
doneText: done + ' of ' + st.todos.length + ' done', progress: (st.todos.length ? Math.round(done / st.todos.length * 100) : 0) + '%',
draft: st.draft, typeDraft: (e) => this.setState({ draft: e.target.value }), keyDraft: (e) => { if (e.key === 'Enter') this.addTodo(); }, addTodo: () => this.addTodo(),
query: st.query, typeQuery: (e) => this.setState({ query: e.target.value }), clearClips: () => this.setState({ clips: st.clips.filter(c => c.pinned) }),
sceneTitle: sets[st.scene][0], playLabel: st.playing ? 'Pause sounds' : 'Play sounds', playPath: st.playing ? 'M7 5h4v14H7zM13 5h4v14h-4z' : 'M8 5l11 7-11 7z', togglePlay: () => this.setState({ playing: !st.playing }),
master: st.master, masterPct: st.master + '%', setMaster: (e) => this.setState({ master: Number(e.target.value) }),
isFocus: t === 'focus', isTodo: t === 'todo', isClip: t === 'clip', isSound: t === 'sound', isWell: t === 'well', bgWell: t === 'well' ? on : off, fgWell: t === 'well' ? '#141a33' : '#fff',
bgFocus: t === 'focus' ? on : off, bgTodo: t === 'todo' ? on : off, bgClip: t === 'clip' ? on : off, bgSound: t === 'sound' ? on : off,
fgFocus: t === 'focus' ? '#141a33' : '#fff', fgTodo: t === 'todo' ? '#141a33' : '#fff', fgClip: t === 'clip' ? '#141a33' : '#fff', fgSound: t === 'sound' ? '#141a33' : '#fff',
isOpen: this.state.open, isClosed: !this.state.open,
closeWheel: () => this.setState({ open: false }), openWheel: () => this.setState({ open: true }),
goFocus: go('focus'), goTodo: go('todo'), goClip: go('clip'), goSound: go('sound'), goWell: go('well')
};
}
}
</script>
</body>
</html>
```
