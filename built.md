# Halo: build issues

This file splits the build of Halo into small issues. `prd.md` is the source of truth for what to build. This file says in what order and in what pieces.

## How to use this file (read first in every new chat)

You are Claude Code, starting a fresh chat with `prd.md` and `built.md` attached. Do this:

1. Read `prd.md` in full, including section 12 (Decisions log) and Appendix A (design prototype).
2. The owner names one issue, for example "Do H-07". If they don't, take the first issue in the table below whose status is `todo` and whose dependencies are all `done`.
3. Check that every issue in its **Depends on** list is `done`. If one isn't, stop and tell the owner.
4. Look at the code that exists (`git log`, the solution tree) before writing anything. Earlier issues were built in other chats; reuse their types and names instead of inventing new ones.
5. Build only that issue. Stay inside its **Scope**. Anything listed under **Not in this issue** belongs to a later issue.
6. Build and run on native Windows (`dotnet build`, `dotnet test`, `dotnet run --project src/Halo.App`). WPF will not run under WSL.
7. Check every **Done when** item yourself where you can. Then tell the owner exactly what to test by hand (the **Test by hand** list).
8. Once it builds, tests pass and the app runs: set the issue's status in the table below to `done`, add a short line under **Notes from builds** at the bottom if you made a choice the next issues need to know, and commit locally to `main` with a message starting with the issue id (for example `H-07: wheel layout`). Do not push.
9. If the issue is the last in its milestone, say so: the owner reviews the whole milestone before the next one starts.

General rules (from `prd.md` section 0): no accounts, servers, telemetry, ads or AI. Use current stable NuGet packages and check their docs before using them. Never log clipboard contents. Store times in UTC; group "today" by the local date.

## Status

| Id | Title | Milestone | Depends on | Status |
|---|---|---|---|---|
| H-01 | Solution scaffold | M1 | – | done |
| H-02 | Settings store | M1 | H-01 | done |
| H-03 | Dot window: look and idle fade | M1 | H-01 | done |
| H-04 | Dot drag and edge snap | M1 | H-02, H-03 | done |
| H-05 | Monitor changes and topmost | M1 | H-04 | done |
| H-06 | Tray icon and single instance | M1 | H-03 | done |
| H-07 | Theme: tokens, fonts, icons | M2 | H-01 | done |
| H-08 | Wheel layout and tooltips | M2 | H-07 | done |
| H-09 | Wheel open/close and dot-to-✕ animation | M2 | H-04, H-08 | done |
| H-10 | Wheel input: outside click, Esc, keyboard nav | M2 | H-09 | done |
| H-11 | Global hotkey | M2 | H-09, H-02 | done |
| H-12 | Panel window shell | M2 | H-10 | done |
| H-13 | Glass background capture | M2 | H-12 | done |
| H-14 | SQLite foundation | M3 | H-01 | done |
| H-15 | Focus timer engine (Core) | M3 | H-01 | done |
| H-16 | Sleep and lock detection | M3 | H-15 | done |
| H-17 | Focus persistence and totals | M3 | H-14, H-15 | done |
| H-18 | Focus panel, dot arc, notification, chime | M3 | H-12, H-16, H-17 | done |
| H-19 | To-do core and storage | M4 | H-14 | todo |
| H-20 | To-do panel | M4 | H-12, H-19 | todo |
| H-21 | Pin a task to a focus session | M4 | H-18, H-20 | todo |
| H-22 | Clipboard rules (Core) | M5 | H-01 | todo |
| H-23 | Clipboard listener and privacy | M5 | H-22 | todo |
| H-24 | Pinned clips storage | M5 | H-14, H-22 | todo |
| H-25 | Clipboard panel | M5 | H-12, H-23, H-24 | todo |
| H-26 | Paste back | M5 | H-25 | todo |
| H-27 | Sound mixer service | M6 | H-01 | todo |
| H-28 | Sounds panel | M6 | H-12, H-27 | todo |
| H-29 | Saved mixes, sleep timer, focus link | M6 | H-28, H-18 | todo |
| H-30 | Usage tracker | M7 | H-14, H-16 | todo |
| H-31 | Wellbeing panel | M7 | H-12, H-30 | todo |
| H-32 | Shortcut actions engine | M7 | H-02 | todo |
| H-33 | Shortcut picker and slot icons | M7 | H-08, H-12, H-32 | todo |
| H-34 | Full-screen auto-hide | M7 | H-05 | todo |
| H-35 | Settings panel | M7 | H-11, H-23, H-29, H-34 | todo |
| H-36 | Start with Windows and first-run tour | M7 | H-35 | todo |
| H-37 | DPI, multi-monitor and accessibility pass | M8 | all M1–M7 | todo |
| H-38 | Performance and robustness pass | M8 | all M1–M7 | todo |
| H-39 | MSIX packaging | M8 | H-36 | todo |
| H-40 | Store listing | M8 | H-39 | todo |

Milestones end at H-06, H-13, H-18, H-21, H-26, H-29, H-36 and H-40. Stop for the owner's review after each of these.

---

## M1: Floating dot

### H-01: Solution scaffold
**PRD:** 6, 7
**Scope**
- `Halo.sln` with `src/Halo.App` (WPF, `net10.0-windows`), `src/Halo.Core` (class library, no WPF or Win32 references), `src/Halo.Windows` (class library, `net10.0-windows`, Win32 interop), `tests/Halo.Tests` (xUnit, references Core).
- References: App → Core, Windows. Windows → Core. Core → nothing.
- Add CommunityToolkit.Mvvm to App. (Other packages are added by the issues that need them.)
- App manifest declaring Per-Monitor V2 DPI awareness.
- A single place for converting between screen pixels and WPF units (for example `Halo.Windows/Dpi/DpiHelper.cs`), with per-monitor DPI lookup (`GetDpiForMonitor`).
- `AppPaths` in Core giving `%LOCALAPPDATA%\Halo` and creating it on first use.
- `.gitignore` for .NET (bin, obj, .vs, *.user).
- `README.md`: how to build, test and run.
- An empty `App.xaml` that starts with no main window shown yet (a later issue adds the dot).

**Done when**
- `dotnet build` and `dotnet test` succeed (one trivial test is fine).
- `dotnet run --project src/Halo.App` starts and exits cleanly.

**Not in this issue:** any window, tray icon or settings.

### H-02: Settings store
**PRD:** 8, 4.7
**Scope**
- `HaloSettings` model in Core with defaults for everything in prd 8 and 4.7: dot position per monitor (keyed by a stable monitor id, plus the edge and the offset along it), hotkey (`Ctrl+Alt+Space`), idle opacity (0.5) and delay (4 s), hide over full screen (true), timer lengths (25/5/15, long break every 4th), clipboard paused (false) and history size (20), sleep-timer default, slots[3] (empty), sound mixes, scene levels, start with Windows, first run done, flags.
- `SettingsStore`: load from `settings.json` in `AppPaths`; save atomically (write a temp file, then `File.Replace`/move). A missing or corrupt file gives defaults, and a corrupt file is renamed to `settings.corrupt-<timestamp>.json`. It must never throw at startup.
- Debounced save (for example 500 ms) so dragging doesn't write constantly.
- Unit tests: defaults, round trip, corrupt file falls back, unknown fields ignored.

**Done when:** the tests pass.

### H-03: Dot window: look and idle fade
**PRD:** 2.1, 7 (Windows)
**Scope**
- `DotWindow`: `WindowStyle=None`, `AllowsTransparency=True`, `Topmost=True`, `ShowInTaskbar=False`; after the handle exists, set `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW` (helper in Halo.Windows).
- Draw the dot: 60 px, concentric circles `#202831` r=1, `#5D6367` r=0.75, `#91959C` r=0.65, white r=0.50 (as fractions of the outer radius), 1 px white border at 28%, soft shadow (0 10 26 rgba(5,8,22,.55)). The window is slightly larger than 60 px so the shadow isn't clipped.
- Idle fade: 50% opacity after 4 s without the pointer over it; 100% on hover, animated about 150 ms. Read both values from settings (H-02 if done, else constants that H-04 wires up).
- Show it at a temporary position (right edge, vertical middle of the primary monitor).

**Done when**
- The dot shows over a browser, and clicking it does not take focus from the browser (the browser's caret keeps blinking and typing still goes to it).
- It is not in the taskbar or Alt+Tab.

### H-04: Dot drag and edge snap
**PRD:** 2.1 (D15, D16)
**Scope**
- Mouse down on the dot, then a move of more than 4 px, is a drag; otherwise release is a click (raise a `Clicked` event; the wheel uses it later).
- Drag moves the dot freely, across monitors too.
- On release, snap to the nearest of the four edges of that monitor's **work area**, 8 px inside it, animated about 200 ms (no animation if Windows "reduce animations" is on: `SystemParameters.ClientAreaAnimation` / `SPI_GETCLIENTAREAANIMATION`).
- Save the position per monitor in settings: monitor id, edge, offset along the edge as a fraction 0–1. On start, restore it on the monitor it was on; if that monitor is gone, use the primary.
- Do the pixel/DIP maths through the H-01 DPI helper.

**Done when**
- Dragging and releasing near each edge snaps to that edge; a short click doesn't move it.
- Restarting the app puts the dot back where it was, on the same monitor.
- Snapping never covers the taskbar, wherever it is docked.

### H-05: Monitor changes and topmost
**PRD:** 2.1, 7, 9
**Scope**
- Listen for display changes (`SystemEvents.DisplaySettingsChanged` and `WM_DISPLAYCHANGE`/`WM_DPICHANGED`). Re-resolve the dot's monitor; if it is gone or the dot is off screen, move it back on screen on the nearest monitor and snap.
- Re-assert topmost when the foreground window changes (`SetWinEventHook(EVENT_SYSTEM_FOREGROUND)`), using `SetWindowPos(HWND_TOPMOST, … SWP_NOACTIVATE)`. Put the hook in Halo.Windows as a reusable `ForegroundWatcher` (H-30 and H-26 reuse it).
- No polling.

**Done when**
- Unplugging a second monitor with the dot on it brings the dot to the remaining monitor.
- Changing resolution or scale keeps the dot on screen and at the edge.
- The dot stays on top after switching between several apps.

### H-06: Tray icon and single instance
**PRD:** 2.4
**Scope**
- Single instance via a named mutex. A second launch tells the first to show the dot (for example through a named pipe or a registered window message), then exits.
- H.NotifyIcon tray icon with a simple Halo icon (`.ico` drawn from the dot rings). Menu: Show dot / Hide dot (toggle text), Settings (disabled until H-35), Quit.
- Quit saves settings and exits cleanly.

**Done when**
- The tray icon appears; hide/show and quit work; a second launch doesn't start a second dot.
- **End of M1.** Owner tests: drag, snap, remember position, stays over a browser and a second monitor without taking focus, tray works.

---

## M2: Wheel

### H-07: Theme: tokens, fonts, icons
**PRD:** 3, 5
**Scope**
- `Themes/Tokens.xaml` resource dictionary with every colour token in prd 5 (navy, ink, accent, text, muted, wheel plate, slot, slot selected, panel glass gradient and border, tooltip).
- Fonts: Cormorant Garamond 500/600 and Manrope 400/500/600 as embedded resources, with `FontFamily` resources `HeadingFont` and `BodyFont`. Lining numerals for Cormorant (Typography.NumeralStyle="Lining"). The font files come from Google Fonts (SIL OFL). **Ask the owner before downloading them**, or ask them to put the `.ttf` files in `src/Halo.App/Assets/Fonts/`. Add the OFL text and the source to `CREDITS.md`.
- `Themes/Icons.xaml`: every icon from prd 3 and Appendix A as `Geometry` resources (24×24 viewbox, used with stroke 1.6): focus, to-do, clipboard, sounds, wellbeing, close, plus, pin, play, pause, volume, the sound-layer icons, delete, tick.
- Base styles: `GlassPanel` border, `Pill`, `Chip` (normal and selected), `Field` (text box with placeholder), `PrimaryButton` (pill, accent fill), `SecondaryButton` (pill, outline), `Row`, `TypeTile`, `Tooltip`, and a `Slider` styled with an accent colour that can be overridden per use. Sizes as in prd 5 "Panel sizes" (already multiplied by 1.12).
- A hidden debug window (opened with a command-line flag such as `--gallery`) that shows every style and icon, for checking by eye.

**Done when:** `dotnet run --project src/Halo.App -- --gallery` shows every token, font, icon and control style, and they match Appendix A.

### H-08: Wheel layout and tooltips
**PRD:** 2.2, 3
**Scope**
- `WheelWindow` (same window flags as the dot, non-activating) containing a 390 px round plate (`rgba(18,23,48,0.62)` for now; the glass comes in H-13).
- Eight 90 px slot buttons at radius 137 from the centre, at 45° steps clockwise from the top: Focus, To-do, Clipboard, Sounds, Wellbeing, then three `+` shortcut slots (34 px `+`). 42 px icons.
- Centre: bare white ✕ (40 px, stroke 2, round caps), no circle.
- Hover/focus: brightness up and tooltip above the slot (prd 5 tooltip style). Selected slot: white fill, ink icon.
- `WheelViewModel` with commands for each slot and an `ActiveTool` property.
- Automation names on every button.

**Done when:** opening the wheel from a temporary debug trigger shows the layout matching Appendix A, with tooltips on hover.

### H-09: Wheel open/close and dot-to-✕ animation
**PRD:** 2.2 (D1, D17, D20)
**Scope**
- Clicking the dot opens the wheel. Position: centred on the dot, then shifted inward so the whole 390 px plate is inside the work area of the dot's monitor.
- Animation, about 200 ms: the plate grows from the dot's position; the dot slides to the wheel centre and turns into the ✕ (the rings fade out, the ✕ fades in). Closing reverses it: the ✕ turns back into the dot and slides back to its edge. With "reduce animations" on, jump straight to the end state.
- Clicking the ✕ closes the wheel (and the panel, once H-12 exists).
- Every open starts with no panel and no selected slot.
- An `OverlayController` (App) owns open/close state for the dot, wheel and later the panel. Every close path goes through it.
- Target: wheel visible within 200 ms of the click (keep the window created and hidden instead of creating it each time).

**Done when:** opening and closing at each of the four edges and in the corners keeps the wheel fully on screen and the animation looks right.

### H-10: Wheel input: outside click, Esc, keyboard nav
**PRD:** 2.2, 2.3, 7 (D2, D18)
**Scope**
- In Halo.Windows: a low-level mouse hook (`WH_MOUSE_LL`) and keyboard hook (`WH_KEYBOARD_LL`) that are installed when the wheel opens and removed when it closes. Keep the hook callbacks fast and pass every event on unless stated.
- Mouse: a button-down outside the wheel's and panel's rectangles closes everything, and the click is **not** swallowed (it reaches the app underneath).
- Keyboard while open: Esc closes; Left/Right/Up/Down and Tab/Shift+Tab move focus around the slots in clockwise or anticlockwise order (Up/Down may move the same way); Enter activates the focused slot. These keys are swallowed. Every other key passes through.
- When the panel has keyboard focus (H-12), the hook stops swallowing keys so typing works, but Esc still closes.
- Keyboard focus is shown with a visible ring on the slot, and its tooltip shows.

**Done when:** each close path works; arrow keys don't scroll the browser underneath while the wheel is open; the browser still gets typed letters.

### H-11: Global hotkey
**PRD:** 2.2 (D17)
**Scope**
- `RegisterHotKey` wrapper in Halo.Windows with a message-only window.
- `Ctrl+Alt+Space` (from settings) toggles the wheel, opening at the dot just like a click.
- If registration fails, show a small glass dialog (or a toast with an action that opens it) saying the shortcut is taken, with a key-capture box to choose another; save it in settings and register it.
- A hotkey-picker control that H-35 reuses.

**Done when:** the hotkey opens and closes the wheel from any app; taking the shortcut in another app first triggers the "choose another" flow.

### H-12: Panel window shell
**PRD:** 2.3, 5, 7 (D2, D19)
**Scope**
- `PanelWindow`, 426×511, radius 34, padding 31, glass style from H-07 (solid tint for now; H-13 adds the blur).
- Opens beside the wheel on whichever side has room (right first, then left, then below or above), aligned to the wheel's vertical centre and kept inside the work area.
- Selecting a slot opens the panel with that tool's view; another slot swaps the content (one panel only). The selected slot shows white fill.
- A placeholder view per tool (heading only) until each feature issue fills it in.
- Focus: the panel is shown without activating. When the user clicks into a `TextBox` in it, remember the current foreground window (`GetForegroundWindow`), then activate the panel. On close, give focus back to the remembered window. Expose `PreviousForegroundWindow` for paste (H-26).
- Outside-click and Esc close both wheel and panel through `OverlayController` (H-10). Clicks inside the panel never close anything.
- Panel content is hosted in a `ContentControl` bound to a view model per tool, using DataTemplates.

**Done when:** each tool opens its placeholder panel on the side with room, at every edge; clicking into a test text box lets the user type; closing gives focus back to the previous app.

### H-13: Glass background capture
**PRD:** 5 (Glass in WPF, Readability)
**Scope**
- Just before showing the wheel (and the panel), capture the screen area behind it with `BitBlt` from the desktop DC, at the monitor's real pixels. Hide Halo's own windows from the capture (capture before showing them, or use `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` on Halo windows).
- Blur it (Gaussian, about 26 px radius in DIPs, plus a little saturation), and use it as the background of the wheel plate and the panel, under the tint and gradient. The blur must be fast enough to keep the 200 ms target: blur a downscaled copy.
- Readability: measure the average brightness of the captured area; if it is bright, increase the tint opacity behind the text.
- If capture fails, fall back to solid navy at 92%.
- Settle the panel's capture when it opens (it can open after the wheel).

**Done when:** over a bright window and a dark window the wheel and panel look frosted and the text stays readable; open time stays near 200 ms.
- **End of M2.** Owner tests: opens and closes by dot, ✕, Esc, outside click and hotkey; stays on screen at every edge; tooltips show.

---

## M3: Focus timer

### H-14: SQLite foundation
**PRD:** 6, 8
**Scope**
- Microsoft.Data.Sqlite. One database `halo.db` in `AppPaths`.
- A small migrations runner (a `schema_version` table plus ordered SQL scripts) creating every table in prd 8: `tasks`, `focus_sessions`, `usage_daily`, `pinned_clips`.
- A connection factory and simple repository base. Repositories live in Core behind interfaces, with the SQLite implementation in Core too (it has no UI or Win32 dependency).
- A `IClock` abstraction (UTC now, local today) used by every feature for testability.
- Tests run against a temporary database file.

**Done when:** a fresh start creates the database with all tables; running again is a no-op; the tests pass.

### H-15: Focus timer engine (Core)
**PRD:** 4.1 (D4, D5)
**Scope**
- A `FocusTimer` state machine in Core: phases Work, ShortBreak, LongBreak; states Idle, Running, Paused. Lengths from settings; a long break after every 4th work session.
- Start, Pause, Resume, Reset. When Work ends, the break starts by itself. When a break ends, go to Idle with the next Work ready; it waits for Start.
- `SuspendForSystem()` / `ResumeFromSystem()`: a suspend pauses (time while suspended is not counted); resume leaves it **paused** until the user presses Resume.
- Ticks driven by an injected clock and a 1 s timer (no faster polling). Remaining time computed from timestamps, not by counting ticks.
- Events: PhaseCompleted (with phase and seconds focused), StateChanged, Tick.
- Unit tests for every transition, long-break counting, pause maths and suspend/resume.

**Done when:** the tests pass.

### H-16: Sleep and lock detection
**PRD:** 4.1, 4.5, 9
**Scope**
- In Halo.Windows: a `SessionMonitor` raising `Suspending`, `Resumed`, `Locked`, `Unlocked`. Use `SystemEvents.PowerModeChanged` and `WTSRegisterSessionNotification` (`WM_WTSSESSION_CHANGE`).
- Wire it to the timer: suspend or lock → `SuspendForSystem`; resume or unlock → `ResumeFromSystem` (stays paused).
- H-30 reuses this monitor.

**Done when:** locking with Win+L during a running session pauses it, and after unlocking it is still paused with the same time left.

### H-17: Focus persistence and totals
**PRD:** 4.1, 8
**Scope**
- On every completed or reset Work phase, write a `focus_sessions` row (task_id null for now, started_at UTC, seconds actually focused, completed flag).
- Queries: focused seconds today (local date) and this week (Monday start, local).
- Unit tests for the day and week boundaries around midnight and time zones.

**Done when:** the tests pass and totals survive a restart.

### H-18: Focus panel, dot arc, notification, chime
**PRD:** 4.1, 2.1
**Scope**
- Focus panel view per prd 4.1 and Appendix A: heading "Focus", a 200 px ring 8 px thick in `#9FD0FF` over white 14%, time left in Cormorant 58 px with "until your break" (or "of your break" / "ready to start") underneath, Start/Pause and Reset buttons 130×44 (primary and secondary pill), and a "Focused today" row ("1 h 22 min" format).
- The dot shows a thin `#9FD0FF` progress arc around it during a running or paused session (work and breaks).
- On phase end: a Windows toast notification ("Time for a break" / "Break's over") and a soft chime. Toasts for an unpackaged app need an AUMID and a Start-menu shortcut, or use `Microsoft.Toolkit.Uwp.Notifications`/`Microsoft.Windows.AppNotifications` per its current docs; pick what works unpackaged now and under MSIX later, and note the choice. The chime is a short bundled `.wav` (generate a soft sine chime or use a CC0 file, recorded in `CREDITS.md`).
- The timer keeps running when the panel or wheel closes.

**Done when:** a full cycle with short test lengths (for example 1 min work / 30 s break) shows the ring moving, the dot arc, a toast and the chime, and the break starts on its own while the next work waits.
- **End of M3.** Owner tests: full cycle with ring and notification; sleep not counted.

---

## M4: To-do

### H-19: To-do core and storage
**PRD:** 4.2 (D6, D7)
**Scope**
- `TodoService` in Core over a `tasks` repository: Add (trimmed; empty ignored; goes to the end), Toggle done (sets or clears `done_at`), Delete (returns an undo token; Undo within about 5 s restores it at its old position), Reorder (move task to index, rewriting `position`).
- Views: open tasks ordered by `position`, with display numbers 1..n; done tasks whose `done_at` is today (local), newest first, no number. Older done tasks are hidden but kept.
- Count for the pill: done today and total (open + done today).
- Meta line: "Today" if created today, "Added yesterday", or "Added <weekday/date>"; "Done" for done tasks.
- Unit tests: ordering after add/reorder/delete/undo, carryover across midnight, hiding of old done, counts.

**Done when:** the tests pass.

### H-20: To-do panel
**PRD:** 4.2, Appendix A
**Scope**
- Panel per prd 4.2 and Appendix A: heading "To-do" with the "1 of 3 done" pill; 6 px progress bar with a `#6CB4FF`→`#5EE6A8` gradient; a scrolling list of rows (24 px round tick, "1. Title" in one line with ellipsis, meta line, × delete); a Done group header; input "Add a task" with a 47 px + button at the bottom.
- Enter or + adds. Ticked rows: green fill, strikethrough, 60% opacity, moved to Done.
- Drag to reorder open tasks (drag handle is the row itself; show an insertion line). Keyboard alternative: Alt+Up/Alt+Down on a focused row.
- Delete shows a short "Task deleted · Undo" bar for about 5 s.
- Empty state: "No tasks yet. Add one below."
- Clicking into the input activates the panel (H-12 behaviour).

**Done when:** add, tick, reorder and delete work and the list survives a restart.

### H-21: Pin a task to a focus session
**PRD:** 4.1, 4.2
**Scope**
- In the Focus panel, a small "Working on" selector (row under the ring) listing open tasks, with "No task".
- The chosen task id is saved on the `focus_sessions` row.
- In the To-do row's meta line, show time focused on it when > 0 (for example "Today · 50 min focused").

**Done when:** pinning a task and finishing a session shows its focused time on the to-do row.
- **End of M4.** Owner tests: add, tick, reorder, delete; survives restart. Milestones 1–4 make the first usable version.

---

## M5: Clipboard

### H-22: Clipboard rules (Core)
**PRD:** 4.3 (D8, D9)
**Scope**
- `ClipboardHistory` in Core: an in-memory list of `ClipItem` (id, kind, text, copied_at UTC, pinned).
- Classify: Link if the trimmed text is a single http(s)/www URL; Code by a simple heuristic (for example several lines with `;`/`{}`/indentation, or starting with common keywords like `SELECT`, `def`, `function`, `const`, `import`, `<`); otherwise Text.
- Add: ignore empty or whitespace-only; if the same text exists, remove it and add it again as newest, keeping its pin; keep at most N unpinned (N from settings, default 20); pinned never dropped.
- Order: pinned first, then newest first. Search (case-insensitive contains) and filter (All, Links, Text, Code).
- Clear unpinned. Pause flag: while paused, Add does nothing.
- Relative time text ("2 min ago", "1 h ago") for the meta line.
- Unit tests for all of the above. Never log clip text, even in tests' output.

**Done when:** the tests pass.

### H-23: Clipboard listener and privacy
**PRD:** 4.3
**Scope**
- In Halo.Windows: `AddClipboardFormatListener` on a message-only window; on `WM_CLIPBOARDUPDATE`, read text (retry briefly if the clipboard is locked).
- Skip the item if the clipboard has `ExcludeClipboardContentFromMonitorProcessing`, or `CanIncludeInClipboardHistory` with value 0 (also respect `CanUploadToCloudClipboard` = 0 only as a signal, not a skip).
- Skip copies that Halo itself makes during paste back (mark them, or ignore updates while Halo is writing).
- Feed `ClipboardHistory.Add`. Text only for now.

**Done when:** copying text in any app adds it; copying a password from a password manager that sets the exclusion format (for example KeePass, Bitwarden, 1Password) does not.

### H-24: Pinned clips storage
**PRD:** 4.3, 8
**Scope**
- Save pinned items to `pinned_clips`; delete the row when unpinned. Load pinned items on start. Unpinned items are never written to disk.
- Tests.

**Done when:** pinned items survive a restart and unpinned ones don't.

### H-25: Clipboard panel
**PRD:** 4.3, Appendix A
**Scope**
- Panel per prd 4.3 and Appendix A: heading "Clipboard" with a "Clear unpinned" text button; search box "Search copied items"; filter chips All, Links, Text, Code; rows (34 px coloured type tile `↗` / `</>` / `Aa` with the colours from Appendix A, one-line text with ellipsis, meta "Link · 2 min ago" or "Text · pinned", pin button); footer "Click an item to paste it" with a Pause switch.
- Empty state: "Nothing copied yet." (or "Recording paused." when paused).
- The list updates live while the panel is open.

**Done when:** history, search, filters, pin and clear work.

### H-26: Paste back
**PRD:** 4.3, 2.3, 2.5 (D3)
**Scope**
- Clicking a row: put its text on the clipboard (marked as Halo's own, per H-23), close the wheel and panel, restore the previous foreground window (`PreviousForegroundWindow` from H-12, or the window that was in front when the wheel opened if the panel never took focus), wait for it to become foreground, then send Ctrl+V with `SendInput`.
- If the target runs elevated and Halo does not (check the target process's integrity level), or `SetForegroundWindow` fails, don't send keys: keep the panel open and show "Copied" on the row for about 2 s.
- The clicked item moves to the top (the H-22 dedupe rule).

**Done when:** pasting into Notepad, a browser text field and VS Code works; pasting into an admin Command Prompt shows "Copied".
- **End of M5.** Owner tests: history, search, filters, pin, paste back, private items skipped.

---

## M6: Sounds

### H-27: Sound mixer service
**PRD:** 4.4 (D10, D11)
**Scope**
- NAudio mixer service in App (or a `Halo.Audio` folder): one output device, a `MixingSampleProvider`, one looping reader per layer with its own volume, and a master volume.
- Scenes and layers exactly as prd 4.4. One scene plays at a time; switching scene while playing crossfades about 1 s. Each scene remembers its layer levels (saved in settings). Default levels from Appendix A.
- Seamless loops (loop by sample position; no gap).
- Survive an audio device being unplugged: catch the playback-stopped error, pause, and reopen on the new default device when the user presses play again.
- Placeholder files in `src/Halo.App/Assets/Sounds/` with names such as `rain-thunder.ogg` (short generated noise or silence so the app runs). Use a format NAudio can read without extra native codecs (WAV or MP3; if OGG is wanted, add NAudio.Vorbis and say so).
- `assets/sounds/NEEDED.md`: all 13 files, file name, format, sample rate, target length (for example 60–120 s), "must loop seamlessly", suggested search terms, and that the licence must allow bundling (CC0 preferred). Start `CREDITS.md` entries for sounds.

**Done when:** Rainfall plays four layers with independent volumes and master; switching scenes crossfades; unplugging headphones doesn't crash.

### H-28: Sounds panel
**PRD:** 4.4, Appendix A
**Scope**
- Panel per prd 4.4 and Appendix A: scene name heading with a 36 px round play/pause button; four scene chips; one row per layer (30 px icon tile in the layer colour, name, percentage, slider in the layer colour `#C4B0FF`, `#7FF0BD`, `#8CC4FF`, `#FFB3D6` in order); master slider with volume icon and percentage at the bottom.
- Sound keeps playing when the panel closes.

**Done when:** every control drives the mixer and the levels survive a restart.

### H-29: Saved mixes, sleep timer, focus link
**PRD:** 4.4, 4.7
**Scope**
- Saved mixes: save the current scene and levels under a name; list, apply and delete them (a small row or menu in the Sounds panel). Stored in settings.
- Sleep timer: off / 15 / 30 / 60 min / custom; fades out over about 10 s at the end. Default from settings.
- Option "Play with focus sessions": sounds start when a Work phase starts and stop when it ends.

**Done when:** each works, and the focus link follows the timer.
- **End of M6.** Owner tests: Rainfall with four layers, then the other scenes.

---

## M7: Slots, settings, wellbeing

### H-30: Usage tracker
**PRD:** 4.5 (D12, D13)
**Scope**
- In Halo.Windows: on `EVENT_SYSTEM_FOREGROUND` (reuse `ForegroundWatcher` from H-05), get the foreground window's process. If it is `ApplicationFrameHost.exe`, find the real child app window's process. App identity is the exe path; display name from `FileVersionInfo.FileDescription`, falling back to the exe name.
- In Core: a `UsageAccountant` that accrues seconds to the current app between foreground changes, and stops counting after 5 minutes without input (`GetLastInputInfo`, checked once a second at most, or once a minute while idle) and on sleep or lock (H-16). Idle time is not counted (back-date to the last input).
- Flush to `usage_daily(day, app, seconds)` (local date, upsert) every minute and on exit. Split time correctly across midnight.
- Halo itself counts like any app.
- Prune rows older than 45 days at start and once a day.
- Store only app name and seconds. No titles or URLs.
- Unit tests for accounting: switches, idle cut-off, lock, midnight split, prune.

**Done when:** the tests pass and, after 15 minutes of normal use, totals match a stopwatch check within a minute.

### H-31: Wellbeing panel
**PRD:** 4.5, Appendix A
**Scope**
- Panel per prd 4.5 and Appendix A: heading "Digital wellbeing"; total "5 h 12 min" in Cormorant 46 px with "screen time today"; one 10 px combined bar split by app; one row per app (colour dot, name, time, 5 px bar relative to the top app). Top four plus "Others". Colours by rank `#6CB4FF`, `#A78BFA`, `#5EE6A8`, `#F49AC8`, others `#AAB2D0`.
- A Today / 7 days toggle (chips) showing the same layout for the past 7 days.
- Empty state: "No screen time recorded yet today."

**Done when:** the numbers match the database and update while open.

### H-32: Shortcut actions engine
**PRD:** 4.6
**Scope**
- In Core: a `ShortcutAction` model (kind + data) saved in settings `slots[3]`. Kinds: OpenPath (app, folder or file), OpenUrl, System (Screenshot, MuteVolume, LockScreen, ShowDesktop, VoiceTyping, Magnifier, OnScreenKeyboard, NightLightSettings), KeyCombo (recorded keys).
- In Halo.Windows: a `ShortcutLauncher` that runs each kind. Screenshot = `Win+Shift+S`; Mute = `VK_VOLUME_MUTE`; Lock = `LockWorkStation`; Show desktop = `Win+D`; Voice typing = `Win+H`; Magnifier = `magnify.exe`; On-screen keyboard = `osk.exe`; Night light = `ms-settings:nightlight`. OpenPath/OpenUrl via `Process.Start` with `UseShellExecute`.
- KeyCombo: close the wheel, restore the previous foreground window, then `SendInput` the recorded keys.
- Unit tests for serialisation.

**Done when:** each action works from a temporary debug trigger.

### H-33: Shortcut picker and slot icons
**PRD:** 4.6 (D21)
**Scope**
- Clicking an empty `+` slot opens a picker in the panel style with four groups: Open (app, folder, file via file dialog; website via URL box), System actions, Accessibility (voice typing, magnifier, on-screen keyboard, night light settings), Keyboard shortcut (a key-recorder box; reuse the H-11 hotkey picker).
- An assigned slot shows its icon and a tooltip with its name. Apps, files, folders: the real coloured shell icon (`SHGetFileInfo`/`IShellItemImageFactory`), cached as PNG in `AppPaths`. Websites: fetch `https://<host>/favicon.ico` once when assigned, cache it; on failure or offline, a white globe line icon. System and key actions: white line icons in the wheel style.
- Clicking an assigned slot runs it and closes the wheel. Right-click (or Shift+F10 / the context-menu key) shows Change / Remove.

**Done when:** three shortcuts can be assigned, run, changed and removed, and survive a restart.

### H-34: Full-screen auto-hide
**PRD:** 2.4 (D22)
**Scope**
- Hide the dot (and close the wheel) when the foreground window covers its whole monitor or `SHQueryUserNotificationState` reports full screen, presentation or busy; show it again when that ends. Event-driven from `ForegroundWatcher` plus location changes of the foreground window; no fast polling.
- Respect the "hide over full screen" setting.

**Done when:** the dot hides over full-screen YouTube and a PowerPoint slideshow, and comes back afterwards.

### H-35: Settings panel
**PRD:** 4.7
**Scope**
- A Settings view in the panel style, opened from the tray menu (enable it now). If the wheel is closed, show it as a standalone panel near the dot.
- Sections: General (start with Windows, hotkey picker, idle opacity slider, idle delay, hide over full screen), Focus (work, short break, long break lengths, long break every N), Clipboard (pause recording, history size), Sounds (sleep-timer default, play with focus sessions), Data (Clear all data with a confirmation; it deletes the database and settings, then restarts).
- Changes apply at once and save to settings.
- The list scrolls inside the 426×511 panel.

- The start-with-Windows switch is shown and saved here, but registering with Windows is wired up in H-36.

**Done when:** every setting changes behaviour without a restart.

### H-36: Start with Windows and first-run tour
**PRD:** 2.4, 6 (D14, D23)
**Scope**
- `IStartupRegistration` in Core; `RunKeyStartupRegistration` in Halo.Windows using `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (H-39 adds the MSIX version).
- First run (flag in settings): a short guided tour of 3–4 glass cards: (1) the dot: drag it anywhere, it snaps to an edge; (2) click it to open the wheel; (3) each tool opens a panel; (4) `Ctrl+Alt+Space` from anywhere, plus "Start with Windows?" switch (on) and a Done button. Next / Skip on every card. Cards point at the real dot and wheel.
- The tour never shows again once finished or skipped.

**Done when:** deleting `settings.json` and starting shows the tour; finishing it with the switch on adds the Run key; restarting Windows starts Halo.
- **End of M7.** Owner tests: three shortcuts work; screen time matches a manual check; settings; first run.

---

## M8: Polish and ship

### H-37: DPI, multi-monitor and accessibility pass
**PRD:** 5 (Accessibility), 7, 9
**Scope**
- Test at 100%, 125%, 150% and 200% scaling, and with two monitors at different scales; fix any blurry, misplaced or wrongly sized window.
- Check every icon button has an automation name, focus is visible everywhere, Tab order in each panel makes sense, and "reduce animations" is respected everywhere.
- Check high contrast mode doesn't make text unreadable (fall back to solid navy).
- Write `docs/manual-test.md`: a checklist covering every "Done when" from M1–M7.

**Done when:** the checklist passes on the owner's PC.

### H-38: Performance and robustness pass
**PRD:** 9
**Scope**
- Measure and record in `docs/performance.md`: wheel open time, idle CPU, idle memory (target under about 150 MB), with the method used.
- Find and remove any polling faster than once a second.
- Global exception handling: log errors (never clipboard content) to `%LOCALAPPDATA%\Halo\logs`, rotate logs, and keep the app alive where possible.
- Check sleep/resume, monitor unplug and audio device unplug don't crash.
- Unit test coverage for timer states, task ordering, clipboard rules and usage accounting is complete.

**Done when:** the targets are met or the gaps are listed with reasons.

### H-39: MSIX packaging
**PRD:** 6 (D14)
**Scope**
- Add MSIX packaging (a Windows Application Packaging Project, or single-project MSIX if it works for WPF on .NET 10; check current docs).
- `StartupTaskRegistration` implementing `IStartupRegistration` with the MSIX `StartupTask` extension; choose the implementation at runtime by checking whether the app is packaged.
- Toast notifications work packaged.
- Logos and tile assets from the dot design.
- Data paths work packaged (`%LOCALAPPDATA%` is virtualised; check settings and the database still land where expected or document where).
- A local signed test build the owner can install.

**Done when:** the MSIX installs, runs, starts with Windows, and every M1–M7 feature still works.

### H-40: Store listing
**PRD:** 1, 6
**Scope**
- `store/listing.md`: name, short and long description, feature list, keywords, category, privacy statement ("all data stays on your PC; no accounts, no telemetry"), age rating notes, and a screenshot list (which screens to capture, at what size).
- Check `CREDITS.md` covers fonts, sounds and chime with their licences.
- A release checklist for the owner's Partner Center submission (the owner submits).

**Done when:** the owner has everything needed to submit.
- **End of M8.**

---

## Notes from builds

- H-11 through H-13 use WheelShortcut and HotkeyPicker, PanelWindow with per-tool templates, and Glass.Capture. The owner confirmed the default global shortcut opens the wheel in a normal Windows launch. A restricted launch returned Windows error 5 for every shortcut, so the picker now reports that error distinctly from a real shortcut conflict. **M2 accepted by the owner (2026-12-27):** hotkey + conflict picker, panel placement at every edge, tool switching, text-field focus and restoration (via the placeholder test input), outside-click and Esc with a panel open, and glass readability over bright and dark windows all pass. H-11..H-13 marked done; **End of M2**.

- **M3 accepted by the owner (2026-12-27):** the owner ran the app and confirmed the focus timer works end to end — the Focus panel (ring, time, Start/Pause/Resume, Reset, "Focused today"), the dot progress arc, the Win+L lock pause (stays paused on unlock), and the end-of-phase toast + chime with the break auto-starting while the next work waits. H-14..H-18 marked done; **End of M3**.

Add one line per decision a later issue needs to know (type names, file locations, packages chosen). Newest last.

- H-01: TFMs are `net10.0` for Halo.Core and Halo.Tests, `net10.0-windows` for Halo.App (WPF) and Halo.Windows. Reuse these; don't retarget.
- H-01: Solution is a classic `Halo.sln` (the SDK defaults to `.slnx`; generated with `dotnet new sln --format sln`). Build/test/run verified on .NET SDK 10.0.405 + WindowsDesktop runtime 10.0.16. CommunityToolkit.Mvvm 8.4.2.
- H-01: `Halo.Core.AppPaths` — `Root` (pure, no side effect), `Ensure()`, `GetFilePath(name)`; creates `%LOCALAPPDATA%\Halo` on first file use. Use this for every data path.
- H-01: `Halo.Windows.Dpi.DpiHelper` (static) — `GetDpiForPoint`/`GetDpiForWindow` (per-monitor, fall back to 96), `ScaleFromDpi`, `PixelsToDips`, `DipsToPixels`. All pixel/DIP maths goes through here (H-04 needs it).
- H-01: `App.xaml` has no `StartupUri`; `App.OnStartup` calls `Shutdown()` so the empty scaffold exits cleanly. H-03/H-06 must remove that `Shutdown()` call when they show the dot/tray. DPI awareness is set in `src/Halo.App/app.manifest` (PerMonitorV2).
- H-02: Settings live in namespace `Halo.Core.Settings`. `HaloSettings` (POCO graph) + nested `FocusSettings`, `ClipboardSettings`, `SoundSettings`, `SoundMix`, `DotPosition` (`DotEdge` enum + `Offset` fraction), `ShortcutAction` (`Kind` + `Data`). `DotPositions` is a `Dictionary<string monitorId, DotPosition>` — H-04 writes it. Reuse these types.
- H-02: `SettingsStore(filePath? , debounceInterval?)` — `Current` (mutate it), `Load()`, `Save()`, `Save(settings)`, `RequestSave()` (debounced, 500 ms default), `Dispose()` flushes a pending save. Atomic write (temp + `File.Replace`/`Move`); missing/empty/corrupt → defaults, corrupt file moved to `settings.corrupt-<utc-timestamp>.json`; never throws on load. Default path is `AppPaths.GetFilePath("settings.json")`.
- H-02: JSON via System.Text.Json, indented, enums as strings (`JsonStringEnumConverter`), unknown members ignored by default. Placeholders to extend, not replace: `ShortcutAction` (H-32), `SoundMix` (H-29). `SoundSettings.SceneLevels` is an empty dict by default — per-layer Appendix A defaults belong to the mixer (H-27), keyed `"Scene/Layer"`.
- H-03: `Halo.Windows.Interop.WindowInterop.MakeNonActivatingToolWindow(hwnd)` adds `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW` (x64 `*Ptr` entry points). Call from `OnSourceInitialized`. Reuse for `WheelWindow` (H-08) and any other non-activating window.
- H-03: `Halo.App.Windows.DotWindow` (`src/Halo.App/Windows/`) — 140×140 transparent layered window with the 60 px dot centred (rings + shadow in XAML; transparent padding is click-through). Ctor takes `HaloSettings` (idle opacity/delay); idle fade = `DispatcherTimer` + 150 ms `DoubleAnimation` on `Window.Opacity`, driven by `MouseEnter`/`MouseLeave`. Geometry consts: `WindowSize 140`, `DotSize 60`, `ShadowPadding 40`, `EdgeInset 8`.
- H-03: `App` now loads a `SettingsStore` and shows the `DotWindow` (the H-01 `Shutdown()` placeholder is gone), so the app stays running — there is still no tray/Quit, so it runs until the process is ended (H-06 adds that). Temp dot position uses `SystemParameters.WorkArea` (primary, DIPs); H-04 replaces it with the saved per-monitor snapped position via `DpiHelper`, and adds the drag + `Clicked` event the wheel uses.
- H-04: Monitor layer `Halo.Windows.Display` — `MonitorLayout.GetAll/GetPrimary/FromPoint/FromId`, `MonitorInfo` (stable `Id` from the monitor's device-interface name via `EnumDisplayDevices`, `Bounds`/`WorkArea` as `PixelRect` in physical px, `Dpi`, `Scale`, `Handle`), `PixelRect` (readonly record struct). Reuse in H-05/H-30. `DpiHelper.GetDpiForMonitorHandle(hMonitor)` is now public.
- H-04: `Halo.Windows.Interop.WindowPlacement` — `GetBounds(hwnd)`, `Move(hwnd,x,y)` (physical px, `SetWindowPos` NOSIZE|NOZORDER|NOACTIVATE), `GetCursorPosition()`. The dot is positioned in **physical pixels**, never WPF `Left/Top`, so placement is correct across mixed-DPI monitors.
- H-04: `DotWindow` drag — move > 4 DIP = drag, else fires `Clicked` (H-09 subscribes). On release, snaps to the nearest work-area edge, 8 DIP inside, over a 200 ms ease-out tween driven by `CompositionTarget.Rendering` (skipped when `SystemParameters.ClientAreaAnimation` is false). Snap and restore share `ComputePlacement`. Position saved immediately via `_settings.Save()` (not debounced) so restart restores reliably before a clean Quit exists; writes `DotPositions[monId]=(edge,offset)` + new `HaloSettings.ActiveDotMonitorId`. Restore runs in `OnSourceInitialized`; missing monitor → primary.
- H-05: `Halo.Windows.Interop.ForegroundWatcher` (IDisposable) raises `ForegroundChanged` from `SetWinEventHook(EVENT_SYSTEM_FOREGROUND, OUTOFCONTEXT|SKIPOWNPROCESS)` — create on the UI thread (it owns the delegate so the GC can't collect it). Reused by H-30/H-34/H-26. `WindowPlacement.SetTopmost(hwnd)` re-asserts `HWND_TOPMOST` (NOMOVE|NOSIZE|NOACTIVATE). `App` wires the watcher to `DotWindow.ReassertTopmost()`.
- H-05: `DotWindow` handles display changes via `SystemEvents.DisplaySettingsChanged` + an `HwndSource` hook for `WM_DISPLAYCHANGE`/`WM_DPICHANGED`, both marshalled to the UI thread → `ReconcileDisplay()`: re-places at the saved edge/offset (jump, no animation); if the dot's monitor is gone it moves to the nearest remaining monitor and updates/saves `ActiveDotMonitorId`. Hooks are removed on `Closed`.
- H-06: `SingleInstance` (App) — named `Mutex` (ownership) + named `EventWaitHandle`. First instance `StartListening()` on a background thread; a later launch `SignalFirstInstance()` (sets the event) then `Shutdown()`s, and the first instance shows its dot on `ShowRequested`. Instance name `Halo.SingleInstance.v1`.
- H-06: `HaloTrayIcon` (App/Tray) wraps H.NotifyIcon.Wpf `TaskbarIcon` (2.4.1), created in code with `ForceCreate()`. Menu: Show/Hide dot (header toggles via `SetDotVisible`), Settings (disabled until H-35), Quit. Icon loaded as `System.Drawing.Icon` from `Assets/halo.ico` — a 9-frame .ico generated from the dot rings; also set as `<ApplicationIcon>` and included as `<Resource>`.
- H-06: `App.ShutdownMode = OnExplicitShutdown` — only the tray's **Quit** exits (it calls `_settings.Save()` first); hiding or closing the dot never ends the app. Tray, `ForegroundWatcher`, `SingleInstance` and the settings store are disposed in `OnExit`. **End of M1.**
- H-07: Theme lives in `src/Halo.App/Themes/` as three merged `ResourceDictionary` files. `Tokens.xaml` — every PRD-5 colour as a `SolidColorBrush`/`LinearGradientBrush` (keys like `AccentBrush`, `WheelPlateBrush`, `PanelGlassBrush`, `Rank1Brush`, `TileCodeBrush`, `Layer1Brush`…), the two `FontFamily` resources, and sizes as `sys:Double` (`PanelWidth`=426, `PanelHeight`=511, `PanelRadius`=34, `HeadingSize`=40, `BodySize`=14.5, `MetaSize`=12.3, `RowHeight`=56, `InputHeight`=47, `WheelPlateDiameter`=390, `SlotDiameter`=90, `SlotRadius`=137, `WheelIconSize`=42). `Icons.xaml` — every icon as a `Geometry` resource (`IconFocus`, `IconTodo`, `IconClipboard`, `IconSounds`, `IconWellbeing`, `IconClose`, `IconPlus`, `IconPin`, `IconPlay`, `IconPause`, `IconVolume`, `IconDelete`, `IconTick`, plus layer icons `IconWaves/Wind/Leaf/Drop/Thunder/Umbrella/Bird/Campfire/Owl`); 24×24 view box, draw stroked at 1.6 except `IconPlay`/`IconPause` which are filled. `Styles.xaml` merges `Tokens.xaml` and holds the base styles (keys: `GlassPanel`, `Pill`, `Chip` [ToggleButton; IsChecked = selected], `Field` [TextBox, set `Tag` = placeholder], `PrimaryButton`, `SecondaryButton`, `Row`, `TypeTile`, `AccentSlider` [override `Foreground` for the layer colour], text styles `HeadingText`/`BigNumberText`/`BodyText`/`MetaText`, and an unkeyed `ToolTip` style). Reuse these keys; don't invent new ones.
- H-07: `App.xaml` merges `Themes/Styles.xaml` then `Themes/Icons.xaml` (Styles pulls in Tokens), so every token/style/icon is app-wide. Fonts are **Cormorant Garamond** (Medium 500 / SemiBold 600, `.otf`) and **Manrope** (Regular 400 / Medium 500 / SemiBold 600, `.ttf`) in `src/Halo.App/Assets/Fonts/`, included via `<Resource Include="Assets\Fonts\*.ttf/*.otf"/>`; reference them as `{StaticResource HeadingFont}` / `{StaticResource BodyFont}` (URIs `/Assets/Fonts/#Cormorant Garamond` and `#Manrope`) and pick weight with `FontWeight`. Both are SIL OFL, recorded in `CREDITS.md`.
- H-08: `WheelWindow` (`src/Halo.App/Windows/`) — same flags as the dot (transparent, topmost, `ShowActivated=False`, `MakeNonActivatingToolWindow` in `OnSourceInitialized`). Built at the **PRD 3 base sizes** (480 canvas, 390 plate, slots 90 at R137, icons 42/34, ✕ 40) and **shrunk by one `Scale` constant** (0.65, owner asked for a smaller wheel): the ctor sets a `RootScale` `ScaleTransform` on the Root canvas and the window size to `BaseWindow*Scale`. Change `Scale` alone to resize. Eight slots placed in code at 45° clockwise from the top (`Center + R·sinθ, Center − R·cosθ`), order Focus/To-do/Clipboard/Sounds/Wellbeing + three `+` shortcut slots, bare ✕ (`IconClose`) at the centre. **Plate colour is a local `WheelGlassBrush`** — a solid dark navy `#E6232B54` (90% opaque) chosen from the owner's reference, not the `WheelPlateBrush` token (owner iterated through whitish/pastel and settled on this). Real backdrop blur is H-13.
- H-08: `WheelSlotButton : Button` (DPs `Icon` [Geometry], `Label`, `IconSize` [42 tool / 34 shortcut, base], `IsSelected`, and debug-only `ShowTip`) is the slot; its visual (round plate via `CornerRadius=999`, centred **white** icon, dark-glass tooltip above on hover/keyboard-focus [`FontSize=20` to stay readable under the 0.65 scale], hover brightening, selected = white fill + ink icon) is the `TargetType` style in `WheelWindow.xaml`. Slot size comes from the button's `Width`/`Height` (set in code). **Every icon is drawn in a fixed 24×24 frame (`Path Width=24 Height=24 Stretch=None` inside a Viewbox)** so all icons share one coordinate space and sit at the same optical centre — don't go back to letting the Viewbox fit each icon's own bounds. H-09/H-10 add open/close + the input hooks.
- H-08: `WheelViewModel` (`src/Halo.App/ViewModels/`, CommunityToolkit.Mvvm) — `ActiveTool` (`WheelTool` enum: None/Focus/Todo/Clipboard/Sounds/Wellbeing), `SelectToolCommand(WheelTool)`, `AddShortcutCommand(int slot)` (placeholder for H-33), `CloseCommand` (raises `CloseRequested`). Tool slots bind `IsSelected` to `ActiveTool` via `ToolSelectedConverter`; the window subscribes `CloseRequested → Close()`. Reuse the VM; H-12 wires the panel off `ActiveTool`, H-09 the open/close off the dot's `Clicked`.
- H-08: temporary debug triggers in `App.OnStartup` — `--wheel` shows the wheel centred on the primary monitor (H-09 replaces it with dot-open); `--wheel-shot <path>` renders the wheel to a PNG offscreen (`WheelWindow.RenderToPng`) for verification — it paints a split white/dark backdrop (to check the plate reads on both), selects Focus, and forces a tooltip via `WheelWindow.DebugForceTooltip` + the `ShowTip` DP. Both exit on close. Verified: clean build, 10 tests pass, wheel renders matching the owner's reference. Owner reviewed each change via rendered PNG + live `--wheel` and approved the final look.
- H-09: `Halo.App.OverlayController` (`src/Halo.App/OverlayController.cs`) owns overlay open/close state for the dot, wheel and (later) the panel — every open/close path goes through it. Ctor takes `(DotWindow, WheelWindow)`, subscribes `DotWindow.Clicked` → `Open()` and `WheelWindow.CloseRequested` → `Close()`; exposes `Open()`, `Close()`, `Toggle()` (H-11 hotkey reuses `Toggle`), `IsOpen`, `Dispose()`. A `_closing` guard blocks re-entry during the ~200 ms close. `App` creates it after the dot and disposes it in `OnExit`.
- H-09: `WheelWindow` is **created once at startup and kept hidden** (`new WindowInteropHelper(_wheel).EnsureHandle()` then `Hide()`), so opens are instant (the 200 ms target); `ShowFromDot`/`HideToDot` reposition + `Show()`/`Hide()` it, never `Close()`. New public API: `ShowFromDot(int dotCx,int dotCy)`, `HideToDot(Action onComplete)`, and event `CloseRequested` (the ✕ raises it via the VM; H-10/H-11 will raise it for Esc/outside-click/hotkey). The VM's `CloseRequested` is now forwarded to the window's `CloseRequested` event instead of calling `Close()`.
- H-09: Wheel positioning — `PositionForDot` centres the window on the dot (physical px via `WindowPlacement.Move`), then shifts inward so the whole 390-base plate is inside the dot monitor's work area (`MonitorLayout.FromPoint`). `base unit → px` factor is `Scale * dpi/96`; `PlateMargin = (480-390)/2 = 45` base. It records `_offsetBaseX/Y` = where the dot sits relative to the wheel centre, in base canvas units, for the animation.
- H-09: Dot-to-✕ morph is done **inside the wheel** in two Canvas layers (WheelWindow.xaml): `GrowLayer` (plate + 8 slots + ✕ `CloseButton`) scales 0→1 from the dot point via `GrowScale` (a `ScaleTransform` whose `CenterX/Y` = `Center + _offsetBase`); `MorphDot` (a replica of the dot's concentric rings, sized `MorphDotBase = 60/Scale` base so it renders at the real 60 DIP dot — seamless swap) slides from the dot point to centre via `MorphTranslate` and fades out as the ✕ fades in. On open, `App`/controller shows the wheel then hides the real dot; on close the reverse, then re-shows the dot. Slots are now added to `GrowLayer.Children` (not `Root`); `DebugForceTooltip` iterates `GrowLayer`. `RenderToPng`/`--wheel-shot`/`--gallery` unaffected (GrowScale defaults to 1, MorphDot `Collapsed`).
- H-09: Animations use `DoubleAnimation` + `CubicEase` over `OpenDuration` 200 ms (ease-out open, ease-in close), `FillBehavior.HoldEnd`; `ClearAnimations()` (`BeginAnimation(prop,null)`) is called before setting each phase's start state so a held animation doesn't mask it. `SystemParameters.ClientAreaAnimation` false (reduce-animations) → jump straight to the end state, no tween. Verified: clean build, 10 tests pass, app launches without crashing; owner reviewed the live open/close animation and edge positioning and approved.
- H-07: `GalleryWindow` (`src/Halo.App/Windows/`) is the `--gallery` debug window (wired in `App.OnStartup`: if args contain `--gallery`, it prints the resolved font families to stdout, shows the gallery, and `Shutdown()`s on close — the normal dot/tray flow is skipped). Run with `dotnet run --project src/Halo.App -- --gallery`. Verified: clean build (0 warnings), 10 tests pass, both embedded font families resolve, gallery renders fonts/tokens/icons/controls.
- H-10: `Halo.Windows.Input.GlobalInputHooks` owns temporary `WH_MOUSE_LL` + `WH_KEYBOARD_LL` hooks; `OverlayController` installs them before showing the wheel and removes them after close. Outside button-down queues `Close()` but always passes through; Esc/arrows/Tab/Enter are swallowed and dispatched to the wheel while other keys pass through. `OverlayController.ConfigurePanelInput(boundsProvider, keyboardFocusProvider)` is the H-12 seam for inside-panel clicks and text entry. Because the wheel is non-activating, `WheelSlotButton.IsKeyboardNavigated` drives the visible ring + tooltip; `WheelWindow.MoveKeyboardFocus` wraps around all eight slots and Enter raises the focused slot click. Verified: sequential clean build (0 warnings), 10 tests pass, native app launches; owner hand-check remains for foreground-browser input behavior.
- M2 acceptance (H-11..H-13): the placeholder panels (`PanelWindow.xaml` DataTemplates) each now carry one test `TextBox` (`Field` style, "Test input — click to type") so panel activation and focus-restoration (PRD 2.3 / D19) can be exercised before the real panels exist; the M3+ feature issues replace these templates. Code review of the three issues found no defects: hotkey modifier mapping (WPF `ModifierKeys` → Win32 `MOD_*`) is 1:1 and `MOD_NOREPEAT` is set; the wheel/panel glass is captured before the window is shown and the dot is hidden first, so Halo's own windows never appear in the sample; the panel is always placed beside/above/below the wheel's square bounds, so its capture never includes the wheel. Verified here: clean build (0 warnings), 10/10 tests, app runs. Status left at `implemented` pending the owner's live hand-test (shortcut-conflict picker, placement at each edge, panel focus/restore, outside-click/Esc with a panel open, glass readability over bright/dark windows, open-speed feel). Build note: a GUI launch holds `Halo.App.dll`; stop any running `Halo.App.exe` before `dotnet build`/`test` or the copy step fails (MSB3021) — not a code fault.
- H-14: data layer lives in `Halo.Core.Data`, time abstraction in `Halo.Core.Time`. **Microsoft.Data.Sqlite 11.0.1** on Halo.Core (Core still has no WPF/Win32 dep; the package flows transitively to Halo.Tests via the project reference, so tests can use `SqliteConnection` directly). Reuse all of the following; don't reinvent.
- H-14: `Halo.Core.Time.IClock` — `DateTime UtcNow` (Utc kind), `DateTimeOffset LocalNow`, `DateOnly LocalToday`. `SystemClock.Instance` is the real one. Every feature (timer H-15, totals H-17, usage H-30) takes an `IClock` for testability. Tests use `Halo.Tests.TestClock` (ctor takes a `DateTimeOffset localNow`, or a default fixed time; settable `LocalNow`; `Advance(TimeSpan)`).
- H-14: `Halo.Core.Data.HaloDatabase(string? path = null)` is the app's DB handle — `.Factory` (a `SqliteConnectionFactory`) and `.Initialize()` (creates/migrates, returns schema version; idempotent, safe every launch). Default file is `halo.db` via `AppPaths.GetFilePath`. `App.OnStartup` constructs it after the settings store and calls `Initialize()` (field `_database`), so `halo.db` exists before features load.
- H-14: `SqliteConnectionFactory(dbPath)` → `.Open()` returns an **open** `SqliteConnection` with `PRAGMA foreign_keys=ON; journal_mode=WAL; busy_timeout=5000` already applied (so WAL writes `halo.db-wal`/`-shm` beside the db). Caller disposes the connection. `DatabasePath` exposes the path.
- H-14: `DatabaseMigrator(factory).Migrate()` applies append-only migrations newer than the recorded version, each in its own transaction, recording each in a `schema_version(version PK, applied_at)` table; `DatabaseMigrator.LatestVersion` is the newest. **Never edit a shipped migration — add the next version.** Migration 1 creates the full PRD-8 schema: `tasks(id,text,position,created_at,done_at)`, `focus_sessions(id,task_id,started_at,seconds,completed)` with `FK task_id → tasks(id) ON DELETE SET NULL`, `usage_daily(day,app,seconds)` PK`(day,app)`, `pinned_clips(id,kind,content,created_at)`, plus indexes on `tasks.position`, `tasks.done_at`, `focus_sessions.started_at`, `focus_sessions.task_id`, `usage_daily.day`. All `id` columns are `INTEGER PRIMARY KEY AUTOINCREMENT`; all instants are TEXT.
- H-14: `Halo.Core.Data.DbTime` is the one place that formats time for SQLite — `ToText(DateTime)` / `FromText(string)` for instants (round-trip UTC ISO-8601 "O", any input kind normalised to UTC), `DayKey(DateOnly)` / `DayFromKey(string)` for the `yyyy-MM-dd` local-day keys used by `usage_daily.day` and done-task grouping. Use it everywhere; don't hand-format timestamps.
- H-15: focus engine lives in `Halo.Core.Focus`. `FocusTimer(IFocusDurations durations, IClock clock)` is **pure logic with no real timer** — a 1 s driver calls `Tick()` (H-18 wires a WPF DispatcherTimer on the UI thread). `Remaining`/`Elapsed` are always computed from timestamps via the clock, so sleep, lock and irregular ticks stay accurate; never count ticks. Reuse this; don't add a self-running timer to Core.
- H-15: enums `TimerPhase {Work, ShortBreak, LongBreak}`, `TimerState {Idle, Running, Paused}`. Read-only state: `CurrentPhase`, `State`, `CompletedWorkSessions`, `PausedBySystem`, `PhaseDuration`, `Elapsed`, `Remaining` (never negative), `RemainingSeconds` (ceil, so the countdown shows the full starting value first). Methods: `Start()` (Idle→Running only), `Pause()`, `Resume()`, `Reset()`, `Tick()`, `SuspendForSystem()`, `ResumeFromSystem()`. Start/Pause/Resume are no-ops from the wrong state.
- H-15: behaviour (D4/D5) — when Work ends the break **auto-starts** (stays Running); when a break ends it goes to **Idle** with Work ready and waits for `Start()`. A long break replaces the short one when `CompletedWorkSessions % LongBreakEvery == 0`. `Reset()` from a Work phase with time on it raises `PhaseCompleted(Work, seconds, completed:false)` then returns to Idle Work and **keeps** the completed-work count (cadence survives a reset); Reset with no elapsed time records nothing. `SuspendForSystem()` pauses a running timer (sets `PausedBySystem`) and the gap isn't counted; `ResumeFromSystem()` deliberately leaves it Paused until the user presses Resume.
- H-15: events `StateChanged`, `Ticked`, and `PhaseCompleted` (`PhaseCompletedEventArgs {TimerPhase Phase, int SecondsFocused, bool Completed}`), fired for every phase end incl. breaks. **H-17** subscribes `PhaseCompleted`, filters `Phase == TimerPhase.Work`, and writes a `focus_sessions` row (uses `Completed`). **H-18** uses it for the toast/chime and refreshes the ring/arc on `Ticked`/`StateChanged`.
- H-15: `IFocusDurations` (`Work`/`ShortBreak`/`LongBreak` as `TimeSpan` + `LongBreakEvery`) is read live. `SettingsFocusDurations(FocusSettings)` adapts the whole-minute settings. For H-18's short manual test (e.g. 1 min work / 30 s break), pass a custom `IFocusDurations` (settings are whole minutes only), not fake settings.
- H-18: `Halo.App.ViewModels.FocusViewModel(FocusService)` drives the Focus panel — `RingGeometry` (accent arc = **remaining** fraction, clockwise from top; matches the Appendix A conic), `RingFraction`, `TimeText` (mm:ss), `Subtitle` ("ready to start"/"until your break"/"of your break"), `PrimaryLabel` (Start/Pause/Resume), `PrimaryCommand`/`ResetCommand`, `FocusedTodayText` (static `FormatDuration(seconds)` → "1 h 22 min" / "45 min"; reusable by H-21). It raises `OnPropertyChanged("")` on every `Ticked`/`StateChanged`/`PhaseCompleted` to refresh all bindings. The timer keeps running regardless of the panel.
- H-18: `Halo.App.Views.FocusView` (UserControl, `src/Halo.App/Views/`) is the panel content: "Focus" heading, a 200 px ring (track `FocusRingTrackBrush` #24FFFFFF 8 px + accent `Path` bound to `RingGeometry`), `BigNumberText` time + `MetaText` subtitle centred, 130×44 `PrimaryButton`/`SecondaryButton`, and a `Row` "Focused today". Mapped by a `DataTemplate DataType="{x:Type vm:FocusViewModel}"` in `PanelWindow.xaml` (replaces the Focus placeholder; the `FocusPanel` marker is gone). `PanelWindow.FocusViewModel` is set by `OverlayController(dot, wheel, focusVm)`; `Present` uses it for `WheelTool.Focus`.
- H-18: dot arc — `DotWindow.SetFocusProgress(fraction, active)` draws a thin #9FD0FF arc (`FocusArc` Path, r=35 around the 60 px dot in the 140 px window, `IsHitTestVisible=False`), hidden when Idle. `App` subscribes `_focus.Timer.Ticked`/`StateChanged` → `UpdateDotFocusArc` (same remaining-fraction as the ring).
- H-18: notifications/chime — `Halo.App.Focus.FocusNotifier(FocusTimer, HaloTrayIcon)` handles `PhaseCompleted` (only when `Completed`, so Reset is silent): Work→"Time for a break", break→"Break's over", via `HaloTrayIcon.ShowNotification(title,message)` → `TaskbarIcon.ShowNotification(..., NotificationIcon.Info, sound:false)`. **Toast via the existing H.NotifyIcon tray balloon** (Shell_NotifyIcon) — chosen because it needs no AUMID/Start-menu shortcut, works unpackaged now and under MSIX later, and adds no package or TFM retarget. Chime = bundled `Assets/Sounds/chime.wav` (self-made CC0, in `CREDITS.md`), played with `System.Media.SoundPlayer`; `sound:false` on the toast so only the chime sounds. App creates the notifier after the tray; disposes `_focusNotifier`/`_focusVm` in `OnExit`.
- H-18: debug flags — `--focus-shot <path>` renders the Focus panel offscreen to PNG (used to verify layout/bindings; matches Appendix A). `--focus-test` (H-16) still drives a short real cycle. Verified: build clean (0 warnings), 43 tests pass, app launches (~132 MB), panel render matches Appendix A. **The live hand-tests — full cycle with the ring depleting, dot arc, toast + chime, and the break auto-starting while the next work waits (plus the H-16 Win+L pause) — are the owner's at the M3 review. End of M3.**
- H-17: `Halo.Core.Focus.IFocusSessionRepository` / `FocusSessionRepository(SqliteConnectionFactory, IClock)` (extends `RepositoryBase`). `Add(startedAtUtc, seconds, completed, taskId = null)` inserts a `focus_sessions` row and returns the rowid (`task_id` stays null until H-21). `FocusedSecondsToday()` / `FocusedSecondsThisWeek()` sum `seconds` by the **local date of start** — local midnights are converted to a UTC range using the clock's current offset (a within-window DST change isn't modelled), and the range is a text comparison since `started_at` is fixed-width sortable UTC. Week starts Monday. Totals include reset (partial) sessions, not only completed ones.
- H-17: **`PhaseCompletedEventArgs` now also carries `DateTime StartedAtUtc`** (the phase's true start, unaffected by later pauses); `FocusTimer` tracks `_phaseStartUtc` (set on Start and when a break auto-starts, not on Resume). `FocusService` subscribes `Timer.PhaseCompleted`, and for `Phase == Work` calls `_sessions.Add(e.StartedAtUtc, e.SecondsFocused, e.Completed)`. `FocusService` now takes an optional `IFocusSessionRepository` (2nd ctor arg) and exposes `FocusedSecondsToday()`/`FocusedSecondsThisWeek()` passthroughs (0 when no repo); `App.OnStartup` passes `new FocusSessionRepository(_database.Factory, SystemClock.Instance)`. The `--focus-test` window passes no repo (no persistence).
- H-16: `Halo.Windows.Interop.SessionMonitor` (IDisposable) raises `Suspending`/`Resumed` (via `SystemEvents.PowerModeChanged`) and `Locked`/`Unlocked` (via `WTSRegisterSessionNotification` + `WM_WTSSESSION_CHANGE` on a raw `HWND_MESSAGE` window it creates). **Create it on the UI thread**: it captures `SynchronizationContext.Current` and raises every event back on it (power events fire on a background thread, so this keeps handlers on the UI thread). Reused by H-30. Added **Microsoft.Win32.SystemEvents 11.0.1** to Halo.Windows (it has no WPF to bring SystemEvents in, so the package is explicit).
- H-16: `Halo.App.Focus.FocusService` (`src/Halo.App/Focus/`, IDisposable) is the app-level owner of the timer. It holds the `FocusTimer`, a 1 s `DispatcherTimer` driver that runs **only while Running** (idle CPU stays ~0), and a `SessionMonitor` wired so suspend/lock → `SuspendForSystem()` and resume/unlock → `ResumeFromSystem()`. `.Timer` exposes the `FocusTimer`; **H-17** subscribes `Timer.PhaseCompleted` for persistence and **H-18** binds the panel/dot-arc/toast/chime and calls Start/Pause/Resume/Reset on `.Timer`. `App.OnStartup` creates it after the DB (field `_focus`) and disposes it in `OnExit`; it runs for the app's life, independent of the panel.
- H-16: `Halo.Core.Focus.FixedFocusDurations` (settable `TimeSpan` props) added for short test lengths. Debug flag **`--focus-test`** (`App.ShowFocusTestWindow`) runs a 60 s / 20 s / 40 s session in a tiny always-on-top window showing live phase/state/time, for the Win+L lock/sleep hand-test; H-18's panel replaces it. App startup verified no-crash (~131 MB). The actual lock/unlock and sleep hand-tests are the owner's, done at the M3 review (end of H-18).
- H-14: `RepositoryBase(SqliteConnectionFactory, IClock)` is the base for the SQLite repositories (H-17/H-19/H-24) — protected `Factory`, `Clock`, `Open()`, and `WithConnection(...)` helpers. Repos open a connection per unit of work and dispose it; the concrete feature repositories are added by their own issues. Tests clean up with `SqliteConnection.ClearAllPools()` before deleting the temp dir (pooling otherwise keeps the file handle open).
