# WinSwitch Repository Maintenance Guide

This document is for repository maintainers. It covers building, testing, publishing, architecture, and routine maintenance tasks. For end-user usage see [USAGE.md](USAGE.md); for AI agent guidance see [AGENTS.md](AGENTS.md). A Chinese translation is available at [MAINTENANCE.zh-CN.md](MAINTENANCE.zh-CN.md).

---

## 1. Project Overview

WinSwitch is a Windows window switcher that replicates the macOS Cmd+Tab experience:

- Intercepts Alt+Tab to show an icon-row overlay (sorted by most-recently-used)
- Alt+\` cycles through windows of the foreground application
- Two switcher styles: Icon Row, and Icon Row + Thumbnails
- Supports English/Chinese UI, light/dark theme, and auto-start on login

Tech stack: .NET 8 / WPF / WinForms / Win32 P-Invoke

---

## 2. Development Environment

| Dependency | Requirement |
|------------|-------------|
| .NET SDK | 8.0 or later |
| OS | Windows 10 (1903+) or Windows 11 |
| IDE | Visual Studio 2022 or VS Code + C# Dev Kit |

Verify installation:

```bash
dotnet --version
```

---

## 3. Repository Structure

```
win-switch/
├── src/
│   ├── WinSwitch.Core/              # Pure logic (net8.0), no Windows dependency
│   │   ├── Models/                 # Data models (AppSettings, AppEntry, ...)
│   │   ├── Mru/                    # Most-recently-used ordering (MruStore)
│   │   ├── Switcher/               # Switcher state machine (SwitcherState)
│   │   └── Windows/               # Window filtering/grouping (pure statics)
│   └── WinSwitch/                   # Application layer (net8.0-windows)
│       ├── Interop/                # Win32 P-Invoke (User32, Shell32, ...)
│       ├── Services/               # Business services (hook, enumeration, ...)
│       ├── ViewModels/             # MVVM
│       └── Views/                   # WPF windows (overlay, settings, help)
├── tests/
│   ├── WinSwitch.Core.Tests/        # Core unit tests (net8.0)
│   └── WinSwitch.App.Tests/        # App integration tests (net8.0-windows)
├── publish/                         # Self-contained build output (gitignored)
├── screenshots/                     # Documentation images
├── *.ps1                            # Helper scripts (icon generation, debugging)
├── WinSwitch.sln                    # Solution file
├── Directory.Build.props            # Global build properties
└── AGENTS.md / USAGE.md / MAINTENANCE.md
```

---

## 4. Build & Test

### 4.1 Build

```bash
dotnet build WinSwitch.sln
```

### 4.2 Run all tests

```bash
dotnet test WinSwitch.sln
```

### 4.3 Run Core unit tests only (cross-platform)

```bash
dotnet test tests/WinSwitch.Core.Tests/WinSwitch.Core.Tests.csproj
```

### 4.4 Test conventions and caveats

- Framework: xunit + FluentAssertions
- `WinSwitch.App.Tests` targets `net8.0-windows` and **can only run on Windows**
- Integration tests are tagged `[Trait("Category", "Integration")]` — they enumerate real desktop windows and will fail in headless/CI environments without an interactive session
- Skip integration tests:

```bash
dotnet test WinSwitch.sln --filter "Category!=Integration"
```

- Test method names use underscore style (e.g., `Promote_moves_existing_key_to_front_and_dedupes`) — keep this convention

### 4.5 Run locally for debugging

```bash
dotnet run --project src/WinSwitch/WinSwitch.csproj
```

> Note: the app registers a global keyboard hook on startup that intercepts Alt+Tab. To restore the native Windows Alt+Tab during debugging, close the app process first.

---

## 5. Publishing

There is no publish profile. Use the CLI. The three target architectures map to directory names under `publish/`:

```bash
# x64 (64-bit)
dotnet publish src/WinSwitch/WinSwitch.csproj -c Release -r win-x64 --self-contained

# x86 (32-bit)
dotnet publish src/WinSwitch/WinSwitch.csproj -c Release -r win-x86 --self-contained

# ARM64
dotnet publish src/WinSwitch/WinSwitch.csproj -c Release -r win-arm64 --self-contained
```

The output is a self-contained exe (~145MB) — users do not need to install the .NET runtime.

The `publish/` directory is gitignored; do not commit build artifacts. For distribution, attach binaries to a GitHub Release.

Auto publishing script: publish.ps1
usage：
```
# Publish all 3 platforms          
\publish.ps1   

# Publish only one platform  
\publish.ps1 -Rid win-x64

# Use existing build output (skip dotnet publish)       
.\publish.ps1 -SkipBuild 
```

### Versioning

The version is centralized in `Directory.Build.props` under `<Version>`. Update it before a release:

```xml
<Version>1.0.0</Version>
```

---

## 6. Architecture Principles

### 6.1 Core / App layering

This is the most critical architectural constraint and must be preserved:

| Project | Framework | Responsibility | Testability |
|---------|-----------|----------------|-------------|
| `WinSwitch.Core` | net8.0 | Pure logic, data models, state machines | Cross-platform unit testing |
| `WinSwitch` | net8.0-windows | App shell, Win32 interop, WPF UI | Windows only |

**Rule:** logic that needs testing goes into Core; code that depends on Windows APIs goes into App. Core must not reference any Windows namespaces.

### 6.2 Key component responsibilities

| Component | Location | Responsibility |
|-----------|----------|----------------|
| `SwitcherState` | Core | Pure state machine: open / cycle / close with wrap |
| `MruStore` | Core | Most-recently-used ordering, capacity capped at 64 |
| `WindowFilter` | Core | Pure static: decides whether a window is switchable |
| `WindowGrouper` | Core | Pure static: groups windows into AppEntry by process |
| `SwitcherController` | App | Orchestrates enumeration + MRU sort + activation |
| `LowLevelKeyboardHook` | App | Global keyboard hook (WH_KEYBOARD_LL) |
| `KeyboardSequenceDetector` | App | Detects Alt+Tab / Alt+\` sequences |
| `WindowEnumerationService` | App | Enumerates windows via Win32 |
| `SettingsService` | App | Reads/writes settings.json |

### 6.3 Behavior & implementation requirements

The switcher emulates macOS Cmd+Tab, not Windows Alt+Tab. The items below are hard requirements — do not "fix" or regress them. They encode lessons from past bugs; violating them reintroduces fixed defects.

**Behavior (user-visible):**

- On open, the initial selection is index 1 (the **previous** app), not index 0 (the current app). The current app sits dimmed at position 0.
- Icon order is MRU-based: `SwitcherController.Show` promotes the foreground process name in `MruStore` *before* enumerating, so the current app sorts to index 0. The initial index is `apps.Count >= 2 ? 1 : 0` — do not change to 0.
- Alt+\` only works when the foreground app has 2+ windows.
- Alt+Left / Alt+Right cycle the switcher (Left = backward, Right = forward); no Shift required. Both the key-down and key-up are suppressed (`e.Handled = true`) so arrows never reach the foreground app.
- The overlay background is always dark (`#CC1C1C1E`) regardless of the theme setting.
- After any switch, the Alt key must never appear stuck and the foreground app's menu bar must not activate.
- Activating a target window must not change its size.

**Implementation (load-bearing — removing these reintroduces fixed bugs):**

- Alt-up is a two-part mechanism: `KeyboardSequenceDetector._suppressAltUp` suppresses the real Alt-up (`e.Handled = true`) to stop menu-bar activation, then `ForegroundActivator.ReleaseStuckModifiers()` injects an Alt-up/Shift-up via `keybd_event` to clear the OS global key state. Both halves are required — removing either reintroduces the stuck Alt or the menu-bar flash.
- In `KeyboardSequenceDetector.OnKeyUp`, Alt (and Shift) key-ups with `e.IsInjected == true` (the `LLKHF_INJECTED` 0x10 flag from `User32.cs`) return early — they clear OS state only and must not reset `_altDown`/`_shiftDown` or dismiss the switcher. Removing this guard reintroduces the race where injected Alt-ups reset state after the next real Alt-down (symptom: Alt+Tab intermittently falls through to the Windows switcher).
- `ForegroundActivator.Activate` calls `ShowWindow(SW_RESTORE)` only when `IsIconic(hwnd)` is true — never `SW_SHOWNORMAL`/`SW_SHOW` on an already-normal window, which resizes it. It falls back to `AttachThreadInput` + `BringWindowToTop` when `SetForegroundWindow` is blocked; keep the fallback or intermittent activation failures return.
- The tray icon uses `System.Windows.Forms.NotifyIcon` with `System.Drawing.Icon` — do **not** reintroduce H.NotifyIcon.Wpf (it crashes on ImageSource conversion). `<UseWindowsForms>true</UseWindowsForms>` in `WinSwitch.csproj` and `using Application = System.Windows.Application;` in `App.xaml.cs` are both required to resolve the WPF/WinForms `Application` ambiguity. If the tray icon ever disappears, first check the output directory for leftover `H.NotifyIcon.*` DLLs before changing code.
- Same-app switching (`SameAppSwitcherController.StartCycle`) enumerates windows by process **name** via `EnumerateWindowsForProcessName(name)` (with `public` `GetProcessInfo`), not by PID — PowerShell and similar apps run each top-level window in a separate process, so a PID query finds only one window.
- ARM64 builds are published but cannot be runtime-tested on an x64 host; build verification is sufficient. Do not block a release on ARM runtime tests when no ARM environment is available.

After any switcher change: build, run `dotnet test WinSwitch.sln`, then manually verify Alt+Tab (open/cycle/dismiss), Alt+\` (same-app), Alt+arrows, and that the tray icon appears.

---

## 7. Code Conventions

Configured centrally in `Directory.Build.props`:

- `<Nullable>enable</Nullable>` — nullable reference types
- `<ImplicitUsings>enable</ImplicitUsings>` — implicit usings
- `<LangVersion>latest</LangVersion>` — latest C# language version
- `<TreatWarningsAsErrors>false</TreatWarningsAsErrors>` — warnings are not errors

### Coding style

- File-scoped namespaces (`namespace Foo;`)
- XML doc comments on public APIs in Core
- P-Invoke declarations go in `Interop/`, split by API module
- Settings serialization uses `System.Text.Json` + camelCase (see `SettingsService`)

### Checklist for new features

1. Is the logic testable? Put it in Core, not App, if possible
2. Does it need a new Win32 API? Add the declaration to the matching file in `Interop/`
3. Does it involve a user-configurable option? Extend `AppSettings` and add UI in `SettingsWindow`
4. Does it affect Alt+Tab behavior? Verify it does not violate the §6.3 macOS invariants
5. Does it need localization? Provide both English and Chinese in the `Strings` service

---

## 8. Runtime Files

The app reads and writes the following paths at runtime — check these first when debugging:

| Purpose | Path |
|---------|------|
| Settings file | `%LocalAppData%\WinSwitch\settings.json` |
| Debug log | `%LocalAppData%\WinSwitch\debug.log` |
| Auto-start | Registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WinSwitch` |

`debug.log` is written by `DebugLog` (defined in `LowLevelKeyboardHook.cs`), enabled by default, and records hook events and switcher state changes.

---

## 9. Version Control

### 9.1 Branches and commits

- Main branch: `main`
- There is currently no strict commit convention; Conventional Commits is recommended:
  ```
  feat: add thumbnail cache
  fix: correct Alt+Tab offset on multi-monitor
  refactor: extract window enumeration into a dedicated service
  test: add MruStore edge cases
  docs: update maintenance guide
  ```

### 9.2 Ignored content

`.gitignore` ignores only `publish/`. `bin/` and `obj/` are ignored by .NET defaults. **Do not commit**:

- Build artifacts under `publish/`
- `bin/` and `obj/` directories
- A user's personal `settings.json`

---

## 10. Common Maintenance Tasks

### 10.1 Add a new configurable setting

1. Add the property to `src/WinSwitch.Core/Models/AppSettings.cs` with a default value
2. Update the round-trip test in `tests/WinSwitch.App.Tests/SettingsServiceTests.cs`
3. Add a UI control in `src/WinSwitch/Views/SettingsWindow.xaml`
4. Apply the new setting in `OpenSettings` within `src/WinSwitch/App.xaml.cs`

### 10.2 Add a new window filter rule

Modify the `IsSwitchable` method in `src/WinSwitch.Core/Windows/WindowFilter.cs` and add test cases in `tests/WinSwitch.Core.Tests/WindowFilterTests.cs`.

### 10.3 Add a new Win32 API call

Add the `[DllImport]` declaration to the matching file in `src/WinSwitch/Interop/` (e.g., `User32.cs`). Keep signatures consistent with the Windows SDK.

### 10.4 Add a localized UI string

Add both English and Chinese text in `src/WinSwitch/Services/Strings.cs`, using the `Strings.Get(en, zh)` pattern.

### 10.5 Update debug scripts

Several PowerShell scripts at the repo root are used for manual testing:

| Script | Purpose |
|--------|---------|
| `test-overlay.ps1` | Test overlay display |
| `test-sameapp.ps1` | Test same-app window switching |
| `find-overlay.ps1` | Locate the overlay window |
| `make-icon.ps1` | Generate application icons |
| `install-dotnet.ps1` | Install .NET SDK |

---

## 11. Troubleshooting

| Symptom | Investigation |
|---------|--------------|
| Tests fail in CI | Check if they are Integration tests — they fail without a desktop session; skip with `--filter Category!=Integration` |
| Build error: type not found | Verify logic was not mistakenly placed in Core (Core has no Windows references) |
| Alt+Tab not working | Check that `interceptAltTab` is `true` in `settings.json`; review `debug.log` |
| App fails to start | Check if an instance is already running (`SingleInstanceGuard`); review `debug.log` |
| Settings not taking effect | Confirm the new setting is applied in `OpenSettings` within `App.xaml.cs` |
| High memory usage | Check if thumbnail mode (`IconRowWithThumbnails`) is enabled — it captures window bitmaps |
| `MSB4018 GenerateBundle: WinSwitch.exe is being used by another process` | A running app instance is locking the output file. Kill it with `taskkill //F //IM WinSwitch.exe` before publishing. Runtime single-instance is enforced by `SingleInstanceGuard`; a stale `H.NotifyIcon.*` DLL in the output dir can also cause tray-icon issues — clean `publish/` and rebuild |
