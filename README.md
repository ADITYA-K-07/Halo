# Halo

An assistive-touch style floating assistant for Windows. A small dot floats over
your other windows; clicking it opens a round wheel of tools (focus timer, to-do,
clipboard history, calming sounds, screen time and shortcuts), each in a frosted
glass panel. Everything runs offline; no accounts, servers, telemetry or ads.

See [`prd.md`](prd.md) for the full product spec and [`built.md`](built.md) for
the build plan split into issues.

## Requirements

- Windows 10 or 11 (WPF; the app does not build or run a GUI under WSL).
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (LTS). The
  Windows Desktop runtime ships with the SDK on Windows.

## Solution layout

| Project | Target | Purpose |
|---|---|---|
| `src/Halo.App` | `net10.0-windows` (WPF) | App startup, windows, views, view models, styles. References Core and Windows. |
| `src/Halo.Core` | `net10.0` | Timer, to-do, clipboard rules, usage accounting, settings. No UI or Win32. |
| `src/Halo.Windows` | `net10.0-windows` | Win32 interop (DPI, hotkeys, clipboard, foreground tracking). References Core. |
| `tests/Halo.Tests` | `net10.0` (xUnit) | Unit tests for Core. |

## Build, test, run

From the repository root:

```powershell
dotnet build
dotnet test
dotnet run --project src/Halo.App
```

`dotnet build` and `dotnet test` must succeed before each issue is considered
done. `dotnet run` currently starts and exits cleanly — there is no window yet;
the floating dot is added in a later issue.
