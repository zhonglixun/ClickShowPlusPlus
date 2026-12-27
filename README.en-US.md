<h1 align="center">ClickShow++ — Mouse Click Effects and Cursor Highlighter for Windows</h1>
<p align="center"><strong>Show every click, drag, and scroll with colored ripples, a hold ring, and arrows. Built for tutorials, screen recordings, and live demos.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: a blue ring follows a drag and ripples outward on release"></p>

[简体中文](README.md) | **English** | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Download for Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Release notes](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Report an issue](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download for Windows

Windows 10 version 1809 or later, or Windows 11 (x64). **Choose Full → Setup** if you’re new to ClickShow++. It includes .NET. For Portable, unzip the archive and run `ClickShow.exe`. Both use `%APPDATA%\ClickShow\setting.json`.

| Stable 3.2.0 | Setup | Portable |
| --- | --- | --- |
| Full · .NET included | [64.0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite · requires [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2.4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## Your first few clicks

1. **Open Settings.** New users get a four-step guide to Classic or Glow, the app theme and accent color, ripple size and timing, and optional effects. Skip it to use the recommended settings. To revisit the guide, select **General → Configuration → Run setup guide again**.
2. **Try a palette.** In **Appearance**, hover over any of eight presets to preview all five buttons. Click to apply, then click, drag, and scroll in the preview area above.
3. **Close Settings, not the effects.** Right-click the ClickShow++ icon in the system tray to reopen Settings or quit.

## Mouse effects in action

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Color-coded ripples for five mouse buttons" width="100%"><br><strong>Five buttons, five colors</strong><br>Give left, middle, right, X1, and X2 their own ripple colors so viewers can tell which button you pressed.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="A ring follows a drag and expands on release" width="100%"><br><strong>Hold and drag</strong><br>The ring follows the pointer more closely as you drag a window and expands where you release the button. You can turn off motion inertia or hide the ring while selecting text.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Nudge and Double arc scroll cues appear above and below the pointer" width="100%"><br><strong>Scroll direction</strong><br>Choose Nudge or Double arc. Up and down cues start above and below the pointer. Set each starting distance separately. Both cues travel the same distance.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="A colored marker follows the pointer" width="100%"><br><strong>Cursor highlight</strong><br>Choose a filled circle or an outline, then adjust the color, size, and glow to keep the pointer visible against your background.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="A fast-moving pointer melts into a streak of light and returns as the original cursor when it stops" width="100%"><br><strong>High-speed cursor trail</strong><br>Fast movements leave a streak of light. With pointer morphing enabled, the pointer blends into the trail and returns when you stop.</td>
</tr>
</table>

> All six GIFs use the native ClickShow++ 3.2.0 renderer with scripted pointer paths and illustrative backgrounds. For the timing of the five-button demo, use size **150**, duration **550 ms** and **Decelerate (natural)**. **The trail is off by default.**

## Find and fine-tune settings

In Settings, press <kbd>Ctrl+F</kbd> and search for `scroll`. Select a result with ↑ or ↓, then press <kbd>Enter</kbd> to jump to the control and briefly highlight it.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-en.png"><img src="docs/demo/settings-light-en.png" width="100%" alt="Appearance settings with a light and dark preview"></picture>

> The screenshot shows the solid background of an inactive window. On supported Windows 11 PCs with transparency effects enabled, Mica brings your wallpaper colors into the active window.

- **Light and dark profiles.** Under **Profiles → Follow system**, switch between **Light profile** and **Dark profile** to edit button colors without changing Windows themes. Classic or Glow applies globally. Ripple settings and effect switches you change in the guide apply to both profiles.
- **Color previews.** Swatches show your chosen style. The picker keeps colors you confirm under **Recently used** until you quit. The scroll and trail menus show color samples and let you match the left button’s color.
- **Reset only what you need.** Click a slider’s default marker to reset one value, or restore a single card. After importing settings or resetting everything, you have 10 seconds to select **Undo**.
- **Side buttons.** The diagram shows X2 above X1. If the ripple colors are reversed, swap X1 and X2. If your mouse driver remaps a button, record the button or shortcut and save a rule for that app.
- **Fullscreen exceptions.** Hide effects in fullscreen, borderless fullscreen, or selected apps. Add your presentation app to the allowlist to keep effects visible even in fullscreen.
- **Desktop notifications.** Use **General** to turn alerts for updates, unbound side buttons, and errors on or off. Pop-ups stay hidden in fullscreen or when Windows blocks notifications. In-app messages still appear in Settings.

<details>
<summary>Build from source</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Compile `installer/ClickShow.iss` with Inno Setup to create the installer.

</details>

---

Based on [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), licensed under [MIT](LICENSE). The comet trail’s motion and distance-field rendering draw on [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Third-party MIT license and copyright](ClickShow/THIRD-PARTY-NOTICES.txt)
