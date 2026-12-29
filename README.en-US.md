<h1 align="center">ClickShow++ — Mouse click effects for Windows</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: a blue ring follows a drag and ripples outward on release"></p>

[简体中文](README.md) | **English** | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Download for Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Release notes](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Report an issue](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download for Windows

**Not sure which file to get? Choose the Full installer.** It includes .NET. If you already have the [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0), Lite saves space and has the same features.

| 3.4.0 · Windows x64 | Installer (.exe) | Portable (.zip) |
| --- | :---: | :---: |
| Full · .NET included | **[64.1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63.6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite · .NET not included | [2.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **The Lite installer** checks for the runtime. If it’s missing, click **Yes** to open the download page. Install the runtime, then run the installer again.
- **Prefer a ZIP?** Extract it and run `ClickShow.exe`. Both the installed and portable versions use `%APPDATA%\ClickShow\setting.json`.

Windows 10 version 1809 or later, or Windows 11 (x64).

## Your first few clicks

1. **Choose your effects.** The four-step guide lets you pick Classic or Glow, set the app colors, adjust ripple size and timing, and turn on extra effects. Already using ClickShow++? Go to **General → Configuration → Run setup guide again**.
2. **Try a palette.** In **Appearance**, hover over any of eight presets to preview all five buttons. Click to apply, then click, drag, and scroll in the preview area above.
3. **Close Settings, not the effects.** Right-click the ClickShow++ icon in the system tray to reopen Settings or quit.

> [!TIP]
> I’d try the guide before skipping to the recommended settings. The default ripple size of **150** comes from the original ClickShow. Pick a size and speed that feel right to you. You can fine-tune the rest later.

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
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="A silver ring gathers around the pointer, follows it briefly and expands outward" width="100%"><br><strong>Pointer spotlight (off by default)</strong><br>Turn it on in Scenes and double-tap left Ctrl. A silver ring follows the pointer until you click or keep the mouse still for 6 seconds.</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="Merge · Bloom · Lens" width="100%"><br><strong>Double-click echo (off by default)</strong><br>Choose what happens on the second click under Appearance → Click ripple. From left to right: Merge, Bloom and Lens.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="A fast-moving pointer melts into a streak of light and returns as the original cursor when it stops" width="100%"><br><strong>High-speed cursor trail (off by default)</strong><br>Fast movements leave a streak of light. With pointer morphing enabled, the pointer blends into the trail and returns when you stop.</td>
</tr>
</table>

> To match the click animation, choose **Glow**, set the ripple size to **150** and duration to **550 ms**, then select **Decelerate (natural)**.
>
> ClickShow++ rendered these GIFs using scripted mouse input. The pointer paths and backgrounds are examples.

On a large display, try **Dim the entire screen** (off by default). Only the display with the pointer dims, and the area inside the ring stays clear.

You can also trigger Pointer spotlight by double-tapping right Ctrl, shaking the mouse or using a custom shortcut. These four ways of finding your pointer were inspired by [Find My Mouse in Microsoft PowerToys](https://learn.microsoft.com/en-us/windows/powertoys/mouse-utilities#find-my-mouse).

> [!WARNING]
> If PowerToys uses the same gesture, both rings may appear at once. Choose different gestures or leave the pointer finder enabled in just one app.

## Find and fine-tune settings

Press <kbd>Ctrl+F</kbd> or <kbd>/</kbd> to search Settings. Select a result to jump to the highlighted setting.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-en.png">
  <img src="docs/demo/settings-light-en.png" width="100%" alt="Appearance settings with a light and dark preview">
</picture>

> The screenshot shows the solid background of an inactive window. On supported Windows 11 PCs with transparency effects enabled, Mica brings your wallpaper colors into the active window.

- **Show what you’re doing.** By default, <kbd>Ctrl+Alt+2</kbd> toggles **Presentation mode**. It shows mouse buttons, double-clicks, drags and scroll direction by the pointer. Press it again to restore your usual look.
- **Keep effects out of recordings.** In Scenes, turn off “Show effects in screenshots and screen recordings”. You’ll still see effects, but compatible capture apps will leave them out. Requires Windows 10 version 2004 or later.
- **Pause effects.** By default, <kbd>Ctrl+Alt+1</kbd> toggles **All effects**. To pause for just 10 or 30 minutes, use **Scenes → Temporary silence** instead.
- **Use just the presentation screen.** With multiple monitors, select the ones you want under **Scenes → Where to show effects**. You can also save a different look for each app.
- **Hide the dot when you stop.** The **Adaptive dot** appears as you move, fades when you stop and makes room for click ripples.
- **Light and dark profiles.** Under **Profiles → Follow system**, switch between **Light profile** and **Dark profile** to edit button colors without changing Windows themes. Classic or Glow applies globally. Ripple settings and effect switches you change in the guide apply to both profiles.
- **Color previews.** Swatches show your chosen style. The picker keeps colors you confirm under **Recently used** until you quit. The scroll and trail menus show color samples and let you match the left button’s color.
- **Reset only what you need.** Click a slider’s default marker to reset one value, or restore a single card. After importing settings or resetting everything, you have 10 seconds to select **Undo**.
- **Side buttons.** The diagram shows X2 above X1. If the ripple colors are reversed, swap X1 and X2. If your mouse driver remaps a button, record the button or shortcut and save a rule for that app.
- **Fullscreen exceptions.** Hide effects in fullscreen, borderless fullscreen, or selected apps. Add your presentation app to the allowlist to keep effects visible even in fullscreen.
- **Desktop notifications.** Use **General** to turn alerts for updates, unbound side buttons, and errors on or off. Pop-ups stay hidden in fullscreen or when Windows blocks notifications. In-app messages still appear in Settings.
- **Troubleshoot slowdowns.** Go to General → Troubleshooting, turn on Detailed diagnostics, reproduce the slowdown and export the report. Recording stops after 5 minutes. The report stays on your device and is never uploaded automatically.

<details>
<summary>Build from source</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

After the tests pass, find the Full and Lite installers, portable ZIPs and checksums in `release-assets/windows-*/packages/`. This command does not sign or publish anything.

</details>

---

[Privacy policy](docs/privacy.md#english)

Based on [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), licensed under [MIT](LICENSE). The comet trail’s motion and distance-field rendering draw on [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Third-party MIT license and copyright](ClickShow/THIRD-PARTY-NOTICES.txt)
