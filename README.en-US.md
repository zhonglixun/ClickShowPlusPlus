[简体中文](README.md) | **English** | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

# ClickShow++ 2.7.1

Mouse-click ripple beautifier for Windows. Every left, middle, right, X1 and X2 click spreads a colored ripple right at the cursor.

![Ripple demo](https://user-images.githubusercontent.com/1972649/122925974-f17ead00-d399-11eb-9c57-9b2f14dd5973.gif)

<p align="center">
  <img src="docs/screenshot-settings-light.png" width="49%" alt="Light theme">
  <img src="docs/screenshot-settings-dark.png" width="49%" alt="Dark theme">
</p>

> A modernized rewrite of [cuiliang/ClickShow](https://github.com/cuiliang/clickshow) (based on 1.4.1). Many thanks to the original author. UI and features fully rewritten; Windows 10/11 only.

## Compared with the original

This is not a reskin. Compared with upstream ClickShow 1.4.1, the main user-facing upgrades are:

- A complete Windows 11 Fluent Design / Mica settings UI with 10 interface languages;
- Per-button colors, light/dark profiles, 8 themes, and a Fluent color picker;
- Hold/drag feedback, 5 spread curves, adjustable duration, and adaptive frame rate;
- Fullscreen and per-app silence, mouse dot, tray toggles, and launch-at-login;
- In-app updates, config import/export, installer/portable builds, and Per-Monitor V2 DPI support.

## Features

### Click ripple
- Independent color and on/off toggle for all five buttons (left/middle/right/X1/X2), with a color picker and hex input;
- **8 color preset themes**: Classic / Neon night / Candy / Ocean / Sunset / Forest / Berry / Macaron — one-click apply;


- **Animation duration** adjustable from 200–600 ms;
- **Frame rate**: follow the current display automatically, or lock to 30 / 60 / 90 / 120 fps;
- **Hold feedback**: a breathing ring follows the cursor while holding or dragging, then expands on release;
- **5 spread styles**: linear / decelerate (natural) / strong ease-out (water) / slight overshoot / elastic;
- Dual-background preview: try the effect on light and dark scenes instantly.

### Scroll feedback
- Shows a direction cue beside the cursor while scrolling, with adjustable up/down start points and shared travel;
- Includes a slowed-down real-animation preview for tuning.

### Light & dark profiles
Light and dark looks are saved independently (size, colors, duration, style), switch automatically with the system theme, or lock to one.

### Mouse dot
A circular indicator that follows the cursor, with adjustable size and color and its own toggle.

### Silence
- **Auto-hide in fullscreen**: no effect when the foreground window fills a monitor — games and videos stay clean;
- **Per-program silence**: add programs (type, browse, or capture the foreground) to always hide the effect while they are in the foreground.

### UI language
简体中文 / English / 日本語 / 한국어 / Español / Français / Deutsch / Português (Brasil) / Русский / Italiano. Follows the system language on first run; changeable in Settings.

### Tray
- Left-click the tray icon to open Settings;
- Right-click menu: open settings / show ripples / mouse dot / exit;
- Ripple and mouse-dot visibility toggle instantly without changing their settings.

## Requirements

Windows 10 1809+ or Windows 11 (x64). Self-contained runtime — **no .NET install needed**.

## Install

**Choose a build**: `ClickShow-Setup-2.7.1.exe` bundles the .NET runtime (~63 MB) and works on any Windows 10/11; `ClickShow-Setup-2.7.1-lite.exe` is only ~2.3 MB but **requires the .NET 8 Desktop Runtime (x64)** — without it the app cannot start (the installer checks and offers the download). Pick the full build if unsure.

Portable zips come in both flavours too: `ClickShowPlusPlus-Portable-2.7.1.zip` (full, ~63 MB) and `ClickShowPlusPlus-Portable-2.7.1-lite.zip` (lite, ~0.35 MB, same runtime requirement).

1. Download ClickShow-Setup-2.7.1.exe from the Releases page of this repository;
2. Run the wizard: custom install path supported (choosing a drive root automatically adds a folder); desktop and Start Menu shortcuts are optional;
3. If an older version is running, the installer will ask to close it first.

Portable: download ClickShowPlusPlus-Portable-2.7.1.zip, unzip and run — no installation needed; settings live in %APPDATA%/ClickShow.

## Upgrading from 1.x

- Your old settings (`Documents/ClickShow.setting`) migrate automatically on first launch to `%APPDATA%/ClickShow/setting.json` — colors and options are preserved;
- Light and dark profiles start as identical copies;
- Overwriting an install keeps all settings and the autostart entry.

## Build

```
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Installer: compile `installer/ClickShow.iss` with [Inno Setup 6](https://jrsoftware.org/isinfo.php).

## FAQ

- **No ripple in fullscreen?** "Auto-hide in fullscreen" is doing its job — turn it off in Settings;
- **"Pause ripple" in the tray is grayed out?** The mouse hook failed to install (rare) — restart the app;
- **Broken autostart entry after uninstalling?** The uninstaller cleans up the autostart registry entry automatically.

## Changelog

### 2.7.1 (2026-12)
- Fixed hold breathing stopping after a single cycle;
- Unified preview and desktop effect size, stroke and breathing opacity; the hold ring is back to its 55% initial scale and remains slightly thicker;
- Fixed the hold ring not resizing or repainting when moving across monitors with different DPI, with new DPI and breathing regression tests.

### 2.7.0 (2026-12)
- Decoupled the background runtime from the settings window: silent tray startup is faster and uses fewer idle resources;
- Moved click ripples, hold rings, the mouse dot and scroll feedback to native overlay surfaces for smoother high-refresh-rate tracking;
- Settings now use atomic saves with backup recovery, and update checks add timeout, cancellation, distribution matching and SHA-256 verification;
- Added automated tests, diagnostic logs and global exception handling for better stability and maintainability.

### 2.6.2 (2026-12)
- Fixed the all-white settings window regression introduced in 2.6.1;
- Replaced the mixed WinForms/WPF tray bridge with a dedicated WPF TaskbarIcon, preserving the Fluent menu and improving first right-click, balloon notifications, and taskbar-restart recovery.

### 2.6.1 (2026-12)
- Fixed notification icons refreshing or flickering when scroll feedback was triggered over the taskbar or notification area;
- Fixed the first right-click on the tray icon occasionally doing nothing after a silent startup.

### 2.6.0 (2026-12)
- Added a custom accent color alongside the eight presets, applied immediately across the UI;
- Scroll feedback can now follow any mouse-button color or use a custom color;
- Scroll feedback is enabled by default for new installs while existing configurations keep their previous state;
- Reworked pointer tracking so scroll feedback stays smooth during fast mouse movement without jitter, trailing, or leftover cues;
- Improved configuration import/export compatibility and localization coverage.

### 2.5.0 (2026-12)
- Added wheel-direction feedback with adjustable up/down starts, shared travel, and a real-animation preview;
- The silence list now shows app icons; sliders gained default markers with click-to-restore;
- Reduced the static scrollbar presence and improved narrow-window, placeholder, and localization layouts.

### 2.4.0 (2026-12)
- Added proactive update prompts: tray notification, General navigation badge, and tray menu entry;
- Added eight accent palettes and System / Light / Dark UI theme modes;
- Refined elevation and state styling for cards, segmented controls, switches, swatches, and menus, with one unified system UI font;
- Polished the color picker, timestamped config exports, and hold-ring lifecycle robustness.

### 2.3.0 (2026-12)
- Added hold/drag feedback with optional breathing and text-selection suppression;
- Added Auto / 30 / 60 / 90 / 120 fps selection with per-display adaptation;
- Moved preview animations to an isolated composition layer;
- Fixed process cleanup on tray exit, single-instance reopening, and settings subscription leaks.

### 2.2.0 (2026-11)
- Rebuilt the entire settings UI around Windows 11 Fluent Design / Mica, with one continuous surface across the title bar, navigation, and content.
- Redesigned segmented controls, switches, sliders, color rows, theme presets, and the tray menu.
- Rebuilt the color picker with keyboard support, alpha preview, validation, and clearer interaction states.
- Audited all 10 UI languages and responsive layouts to eliminate clipped or overflowing text.
- Added Per-Monitor V2 DPI awareness and refined light/dark rendering.

### 2.1.8 (2026-11)
- Rounded window corners with a hairline border, matching the inner card radius;
- The Custom preset card mirrors your five current colours live;
- The update button turns into the accent style when a new build is available.

### 2.1.7 (2026-11)
- New full mouse outline icons with the matching button highlighted; X1/X2 share the two left side buttons;
- The mouse dot row uses a dot icon that shows the current colour;
- The Custom preset card mirrors your five current colours live;
- Removed the redundant in-page Close buttons.

### 2.1.6 (2026-11)
- Custom title bar: window buttons sit inside the layout, maximise fills the work area without black edges;
- Theme presets are now visual cards showing all five button colours;
- Mouse icons for left, middle, right, X1, X2 and the mouse dot;
- Rebuilt colour picker: SV square, hue bar, alpha, HEX (6/8 digits) and RGB inputs, swatches.

### 2.1.5 (2026-11)
- Restored all eight theme presets (Forest, Berry and Macaron were lost in the 2.1 UI rewrite);
- The hex fields now update immediately after choosing a preset or a colour from the picker.

### 2.1.4 (2026-11)
- The update card now switches language immediately when you change the interface language;
- Replaced the dotted focus rectangle with a soft rounded outline that still shows keyboard focus.

### 2.1.3 (2026-11)
- Fixed "download failed" after the in-app updater finished downloading (the file handle was still open during verification);
- The progress bar now shows real progress, with percentage and size on their own line instead of overlapping the hint;
- Fixed version parsing in the update-check API fallback.

### 2.1.2 (2026-11)
- Fixed the mouse dot lagging far behind fast cursor movement;
- Fixed a crash when opening the color picker; the hex field no longer clips its text;
- New sidebar icons for appearance, silence, ripples and the mouse dot, which now shows the current color live.

### 2.1.1 (2026-10)
- Fully rewritten UI: single-window settings, system-following light/dark themes, 10 UI languages;
- Ripple rendering redone: scale-transform animation (full frame rate on high-refresh displays), vector anti-aliasing, adjustable duration and spread styles;
- 8 color preset themes, independent light & dark profiles;
- Fullscreen auto-hide and per-program silence;
- Color picker + hex input; tray pause; config import/export;
- .NET Framework 4.7.2 → .NET 8 (self-contained single file), Inno Setup installer.

### 1.4.1 and earlier
See the [original project releases](https://github.com/cuiliang/clickshow/releases).

## License

Same license as the original project (see LICENSE). Thanks to [cuiliang](https://github.com/cuiliang) for the original ClickShow.
