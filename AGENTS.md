# AGENTS.md

This file provides guidance to the AI agent when working with code in this repository.

## Build & Test

```bash
dotnet build WinSwitch.sln
dotnet test WinSwitch.sln
```

Tests use xunit + FluentAssertions. `WinSwitch.App.Tests` targets `net8.0-windows` and can only run on Windows. Integration tests tagged `[Trait("Category", "Integration")]` enumerate real desktop windows — they will fail in headless/CI environments without an interactive session.

## Publish (self-contained)

No publish profile exists. Reproduce the checked-in builds with:

```bash
dotnet publish src/WinSwitch/WinSwitch.csproj -c Release -r win-x64 --self-contained
# RIDs: win-x64, win-x86, win-arm64
```

## Architecture

Two-project split is intentional and must be preserved:

- **WinSwitch.Core** (`net8.0`) — pure logic, no Windows dependencies: `SwitcherState`, `MruStore`, `WindowFilter`, `WindowGrouper`, models. Unit-testable on any platform.
- **WinSwitch** (`net8.0-windows`, WPF+WinForms) — app shell, `Services/`, `Interop/` (P/Invoke), `Views/`. Depends on Core.

Put new logic that needs testing into Core. Put Windows-API-dependent code into the App project. The App.Tests project references both Core and the WPF app, so it can test services that call Win32.

`SwitcherState` is pure state (open/cycle/close with wrap); `SwitcherController` orchestrates enumeration + MRU sort + activation. `WindowFilter`/`WindowGrouper` are pure statics — extend them for new filtering/grouping rules.

## Requirements & Invariants

The switcher emulates macOS Cmd+Tab, not Windows Alt+Tab. These are hard requirements — do not "fix" or regress them. They encode lessons from past bugs; violating them reintroduces fixed defects.

**Behavior (user-visible):**

- On open, the initial selection is index 1 (the **previous** app), not index 0 (the current app). The current app sits dimmed at position 0.
- Icon order is MRU-based: `SwitcherController.Show` promotes the foreground process name in `MruStore` *before* enumerating, so the current app sorts to index 0. The initial index is `apps.Count >= 2 ? 1 : 0` — do not change to 0.
- Alt+\` cycles windows of the foreground app only when it has 2+ windows.
- Alt+Left / Alt+Right cycle the switcher (Left = backward, Right = forward); no Shift required. Both key-down and key-up are suppressed so arrows never reach the foreground app.
- The overlay background is always dark (`#CC1C1C1E`) regardless of the theme setting.
- After any switch, the Alt key must never appear stuck and the foreground app's menu bar must not activate.
- Activating a target window must not change its size.

**Implementation (load-bearing — do not remove):**

- Alt-up is a two-part mechanism: `KeyboardSequenceDetector._suppressAltUp` suppresses the real Alt-up (`e.Handled = true`), then `ForegroundActivator.ReleaseStuckModifiers()` injects an Alt-up/Shift-up via `keybd_event` to clear the OS global key state. Both halves are required.
- In `KeyboardSequenceDetector.OnKeyUp`, Alt (and Shift) key-ups with `e.IsInjected == true` (the `LLKHF_INJECTED` 0x10 flag from `User32.cs`) return early — they clear OS state only and must not reset `_altDown`/`_shiftDown` or dismiss the switcher. This prevents the race where injected Alt-ups reset state after the next real Alt-down (symptom: Alt+Tab intermittently falls through to the Windows switcher).
- `ForegroundActivator.Activate` calls `ShowWindow(SW_RESTORE)` only when `IsIconic(hwnd)` is true (never `SW_SHOWNORMAL`/`SW_SHOW` on an already-normal window — that resizes it), and falls back to `AttachThreadInput` + `BringWindowToTop` when `SetForegroundWindow` is blocked. Keep both.
- The tray icon uses `System.Windows.Forms.NotifyIcon` with `System.Drawing.Icon` — do **not** reintroduce H.NotifyIcon.Wpf (it crashes on ImageSource conversion). `<UseWindowsForms>true</UseWindowsForms>` in `WinSwitch.csproj` and `using Application = System.Windows.Application;` in `App.xaml.cs` are both required to resolve the WPF/WinForms `Application` ambiguity. If the tray icon ever disappears, first check the output directory for leftover `H.NotifyIcon.*` DLLs before changing code.
- Same-app switching (`SameAppSwitcherController.StartCycle`) enumerates windows by process **name** via `EnumerateWindowsForProcessName(name)` (with `public` `GetProcessInfo`), not by PID — PowerShell and similar apps run each top-level window in a separate process.
- ARM64 builds are published but cannot be runtime-tested on an x64 host; build verification is sufficient. Do not block a release on ARM runtime tests when no ARM environment is available.

After any switcher change: build, run `dotnet test WinSwitch.sln`, then manually verify Alt+Tab (open/cycle/dismiss), Alt+\` (same-app), Alt+arrows, and that the tray icon appears.

## Runtime Files

- Settings: `%LocalAppData%\WinSwitch\settings.json` (camelCase JSON via `System.Text.Json`)
- Debug log: `%LocalAppData%\WinSwitch\debug.log`
- Auto-start: registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WinSwitch`

## Code Style

C# with `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<LangVersion>latest</LangVersion>` (set in `Directory.Build.props`). File-scoped namespaces. XML doc comments on public APIs in Core.
