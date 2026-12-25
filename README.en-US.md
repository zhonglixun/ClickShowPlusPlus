<h1 align="center">ClickShow++ — Windows Mouse Effects & Visual Feedback</h1>
<p align="center"><strong>Refined mouse feedback for Windows: five-button click ripples, hold rings, scroll cues, hover markers and an optional comet trail.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++ Windows mouse effects demo with click ripples, hold rings, scroll cues and hover markers"></p>

[简体中文](README.md) | **English** | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** adds coloured ripples, hold rings and scroll cues to Windows without replacing your cursor.

[Download for Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Release notes](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Report an issue](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## See it in motion

> The animations are captured from the native 3.0.1 effects at real speed and scaled up evenly for legibility; the backdrop and pointer are illustrative. High-speed trail is off by default and is enabled only for its own demo.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Colour-coded ripples for five mouse buttons" width="100%"><br><strong>Five buttons, five colours.</strong> Give each button its own colour, switch the whole set between Glow and Classic, or start from one of eight palettes.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="A ring follows a drag and expands on release" width="100%"><br><strong>Hold and drag.</strong> The ring follows your pointer and breathes softly, then opens with your chosen release style. Turn breathing off or hide the ring while selecting text.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Push and Double Arc scroll cues appear above and below the pointer" width="100%"><br><strong>Scroll cues.</strong> Choose the restrained Push or Double Arc style. Up and down cues appear above and below the pointer, with adjustable colour, start and travel.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="A coloured marker follows the pointer" width="100%"><br><strong>Keep the pointer in view.</strong> Pick a solid or hollow marker and its glow independently, then tune colour and size. Silence effects in fullscreen or selected apps.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="A fast-moving pointer melts into a streak of light and returns as the original cursor when it stops" width="100%"><br><strong>High-speed trail and pointer morphing (optional, off by default).</strong> Move quickly and your pointer melts into a streak of light; stop and your own Windows cursor returns. Enable and tune it in settings. Motion and trail algorithms are inspired by <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> by lyfiiu. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">MIT licence and copyright</a></td>
</tr>
</table>

## Make it yours

Light and dark profiles switch with Windows, and you can pin either one. Try each effect in Settings. Close the window to keep ClickShow++ in the tray; right-click its icon to quit.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-en.png"><img src="docs/demo/settings-light-en.png" width="100%" alt="Appearance settings with a light and dark preview"></picture>

## Install

Windows 10 1809+ or Windows 11 · x64. **Choose Setup if unsure.** Portable runs after extraction. Both share settings in `%APPDATA%\ClickShow\setting.json`.

| Stable 3.1.0 | Setup | Portable |
| --- | --- | --- |
| Full · .NET included | [63.9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0.exe) | [63.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0.zip) |
| Lite · requires [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2.3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0-lite.exe) | [403 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0-lite.zip) |

<details>
<summary>Build from source</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Compile `installer/ClickShow.iss` with Inno Setup to create the installer.

</details>

Based on [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow). ClickShow++ adds press-and-hold and scroll feedback, per-app silence, dual light/dark profiles, switchable Classic/Glow effects and an optional cursor trail. [MIT](LICENSE).
