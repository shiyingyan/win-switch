# WinSwitch

> Windows 窗口切换器，完美复刻 macOS Cmd+Tab / Cmd+` 体验。

WinSwitch brings the macOS-style app switching experience to Windows 10/11. It intercepts Alt+Tab to show a clean icon-row overlay (like Cmd+Tab on Mac), and provides Alt+\` to cycle through windows of the same application.

[中文文档](README.zh-CN.md) | English

---

## Table of Contents

0. [Screenshot](#0-screenshot)
1. [App Switcher (Alt+Tab)](#1-app-switcher-alttab)
2. [Same-App Window Switcher (Alt+\`)](#2-same-app-window-switcher-alt)
3. [Switcher Style](#3-switcher-style)
4. [Intercept Alt+Tab Toggle](#4-intercept-alttab-toggle)
5. [Same-App Window Switcher Toggle](#5-same-app-window-switcher-toggle)
6. [Run at Windows Startup](#6-run-at-windows-startup)
7. [Display Language](#7-display-language)
8. [Display Theme](#8-display-theme)
9. [Tray Icon](#9-tray-icon)
10. [Troubleshooting](#10-troubleshooting)
11. [System Requirements](#system-requirements)
12. [File Locations](#file-locations)

---

## 0. Screenshot

- Style ![style](screenshots/style.png)
- Settings ![settings](screenshots/settings.png)
- Guide ![guide](screenshots/guide.png)

## 1. App Switcher (Alt+Tab)

**Purpose:** Switch between different applications.

**How to use:**
1. Hold **Alt** and press **Tab** to open the switcher overlay.
2. The overlay shows app icons in a horizontal row, ordered by most recently used.
3. Press **Tab** repeatedly (while holding Alt) to cycle forward through apps.
4. Press **Shift+Tab** to cycle backward.
5. Release **Alt** to switch to the highlighted app.

**macOS behavior:** The first Tab press selects the *previous* app (not the current one), exactly like Cmd+Tab on macOS. The list wraps around when you reach the end.

**Example scenario:**
- You're in Chrome → press Alt+Tab → overlay appears with Chrome (dimmed, position 0) and Explorer (highlighted, position 1).
- Release Alt → switches to Explorer.
- Press Alt+Tab+Tab → highlights the 3rd app. Release Alt → switches to it.

---

## 2. Same-App Window Switcher (Alt+\`)

**Purpose:** Cycle through windows of the foreground application (like Cmd+\` on macOS).

**How to use:**
1. Hold **Alt** and press **\`** (backtick, usually above the Tab key) to switch to the next window.
2. Press **\`** repeatedly (while holding Alt) to keep cycling.
3. Release **Alt** to stop.

**Important:** This only works when the foreground app has **2 or more windows**. If the app has only one window, nothing happens.

**Example scenario:**
- You have 3 Chrome windows open. Chrome is in the foreground.
- Press Alt+\` → switches to Chrome window #2.
- Press \` again (Alt still held) → switches to Chrome window #3.
- Press \` again → wraps back to Chrome window #1.
- Release Alt → stays on the current window.

---

## 3. Switcher Style

**Purpose:** Choose the visual style of the Alt+Tab overlay.

### Icon Row (default)
- Shows app icons in a horizontal bar with the selected app name below.
- **Resource usage:** Very low — ~20MB memory, ~0% CPU when idle.
- **Best for:** Users who want the fastest, most macOS-like experience.

### Icon Row + Thumbnails
- Same icon row, plus a live thumbnail preview of the selected app's window.
- **Resource usage:** Slightly higher CPU/memory due to window capture (PrintWindow).
- **Best for:** Users who want visual confirmation of which window they're switching to.

**How to change:**
1. Right-click the tray icon → **Settings...**
2. Under **Switcher** section, select the desired style.
3. Click **OK**. Changes take effect immediately.

---

## 4. Intercept Alt+Tab Toggle

**Setting name:** `Intercept Alt+Tab`

**Purpose:** Controls whether WinSwitch replaces the Windows Alt+Tab switcher with its own overlay.

| State | Effect | Impact |
|-------|--------|--------|
| **ON** (default) | WinSwitch intercepts Alt+Tab globally and shows the macOS-style overlay. The native Windows switcher is completely suppressed. | You get the macOS experience. Alt+Tab never reaches other apps or the OS. |
| **OFF** | WinSwitch does not intercept Alt+Tab. The native Windows switcher is used unchanged. | Alt+Tab works as normal Windows behavior. WinSwitch's overlay is not shown. The same-app switcher (Alt+\`) still works if enabled. |

**When to turn OFF:**
- If you need to use the Windows switcher temporarily (e.g., for virtual desktop switching).
- If another app conflicts with WinSwitch's Alt+Tab interception.
- For debugging purposes.

---

## 5. Same-App Window Switcher Toggle

**Setting name:** `Same-app window switcher (Alt+\`)`

**Purpose:** Controls whether Alt+\` cycles through windows of the foreground application.

| State | Effect | Impact |
|-------|--------|--------|
| **ON** (default) | Alt+\` is intercepted by WinSwitch and cycles through same-app windows. | You get the macOS Cmd+\` experience. Alt+\` never reaches the active app. |
| **OFF** | Alt+\` is passed through to the active application. | Alt+\` works as the app defines it (e.g., in some editors it opens the console). WinSwitch does not interfere. |

**When to turn OFF:**
- If an application uses Alt+\` for its own shortcut (e.g., opening a console/terminal in some games or editors).
- If you don't need same-app window cycling.

---

## 6. Run at Windows Startup

**Setting name:** `Run at Windows startup`

**Purpose:** Controls whether WinSwitch starts automatically when you log in.

| State | Effect | Impact |
|-------|--------|--------|
| **ON** | WinSwitch launches on every login. Alt+Tab is always intercepted (if enabled). | WinSwitch is always available. No manual launch needed. |
| **OFF** (default) | WinSwitch does not auto-start. You must launch it manually. | When not running, Alt+Tab uses the native Windows switcher. |

**Implementation:** Uses the Windows registry key `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` with a "WinSwitch" entry.

---

## 7. Display Language

**Setting name:** `Display language`

**Purpose:** Choose the UI language for the settings window, help page, and tray notifications.

| Option | Effect |
|--------|--------|
| **English** | All UI text is displayed in English. |
| **中文 (简体)** | All UI text is displayed in Simplified Chinese. |

**Note:** Changes take effect immediately after clicking OK. The Alt+Tab overlay is not affected (it uses icons and app names, not localized text).

---

## 8. Display Theme

**Setting name:** `Theme`

**Purpose:** Choose the visual theme for the settings window and help page.

| Option | Effect |
|--------|--------|
| **Follow System** (default) | Automatically matches your Windows light/dark mode setting. Changes when you change the Windows theme. |
| **Light** | Forces light theme for WinSwitch's windows, regardless of system setting. |
| **Dark** | Forces dark theme for WinSwitch's windows, regardless of system setting. |

**Note:** The Alt+Tab overlay always uses a dark semi-transparent background (`#CC1C1C1E`) for readability, regardless of the theme setting. This matches macOS behavior where the Cmd+Tab switcher is always dark.

---

## 9. Tray Icon

WinSwitch runs in the system tray (notification area). Right-click the tray icon for:

- **Settings...** — Opens the settings window.
- **Exit** — Quits WinSwitch. Alt+Tab reverts to the native Windows switcher.

The tray icon uses the WinSwitch application icon.

---

## 10. Troubleshooting

### Alt+Tab doesn't show the overlay
- Make sure WinSwitch is running (check the system tray).
- Make sure **Intercept Alt+Tab** is ON in settings.
- Try restarting WinSwitch (right-click tray → Exit, then launch again).
- Check that no other app is intercepting Alt+Tab (e.g., PowerToys, other switcher tools).

### The overlay appears but doesn't switch apps
- Make sure there are at least 2 running apps with visible windows.
- Minimized or cloaked windows are filtered out. Unminimize at least 2 apps.

### Alt+\` doesn't cycle windows
- Make sure the foreground app has 2+ windows open.
- Make sure **Same-app window switcher** is ON in settings.
- Some apps (e.g., UWP apps) may not respond to the activation method. Try Alt+Tab instead.

### WinSwitch uses too much memory
- Switch to **Icon Row** mode (instead of Icon Row + Thumbnails).
- Thumbnails mode captures window bitmaps on each selection change, which uses more memory.

### WinSwitch doesn't start on login
- Make sure **Run at Windows startup** is ON in settings.
- Check the registry: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` should have a "WinSwitch" entry.

### The overlay is slow to appear
- The first Alt+Tab after launch may take ~300ms (cold icon cache). Subsequent uses are ~10ms.
- In thumbnails mode, the thumbnail capture adds ~50-100ms per selection change.
- If performance is consistently slow, try switching to **Icon Row** mode.

---

## System Requirements

- **OS:** Windows 10 (version 1903+) or Windows 11
- **Architecture:** x86 (32-bit), x64 (64-bit), or ARM64
- **Runtime:** .NET 8 Desktop Runtime (bundled in self-contained builds)
- **Memory:** ~20MB (icon row mode), ~30MB (thumbnails mode)
- **CPU:** ~0% idle, <1% during overlay display

---

## File Locations

- **Settings:** `%LocalAppData%\WinSwitch\settings.json`
- **Debug log:** `%LocalAppData%\WinSwitch\debug.log`
- **Startup registry:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WinSwitch`
