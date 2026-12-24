<h1 align="center">ClickShow++ — Mauseffekte für Windows</h1>
<p align="center"><strong>Ausgereiftes Mausfeedback für Windows: Wellen für fünf Tasten, Halte-Ringe, Scrollhinweise, Zeigermarkierungen und eine optionale Leuchtspur.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++ Demo der Windows-Mauseffekte: Klickwellen, Halte-Ringe, Scrollhinweise und Zeigermarkierungen"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | **Deutsch** | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** bringt unter Windows Farbe ins Klicken, Ziehen und Scrollen. Dein Mauszeiger bleibt, wie er ist.

[Für Windows x64 herunterladen](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Versionshinweise](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Problem melden](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## Die Effekte in Aktion

> Die Animationen wurden von den nativen Effekten in 3.0.1 in Echtzeit aufgenommen und zur besseren Sichtbarkeit gleichmäßig vergrößert; Hintergrund und Zeiger sind nur illustrativ. Die Hochgeschwindigkeits-Leuchtspur ist standardmäßig aus und wird nur in ihrer eigenen Demo aktiviert.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Farbige Wellen für die fünf Maustasten" width="100%"><br><strong>Fünf Tasten, fünf Farben.</strong> Gib jeder Taste eine eigene Farbe, wechsle das ganze Set zwischen „Leuchten“ und „Klassisch“ oder starte mit einer der acht Paletten.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="Ein Ring folgt dem Mauszeiger beim Ziehen und weitet sich beim Loslassen" width="100%"><br><strong>Gedrückt halten und ziehen.</strong> Der Ring folgt dem Mauszeiger, atmet sanft und öffnet sich beim Loslassen im gewählten Stil. Du kannst die Atemanimation ausschalten oder den Ring beim Textauswählen ausblenden.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Richtungshinweise erscheinen beim Scrollen über und unter dem Zeiger" width="100%"><br><strong>Scrollrichtung anzeigen.</strong> Wähle den zurückhaltenden Stil „Schub“ oder „Doppelbogen“. Hinweise nach oben und unten erscheinen über und unter dem Zeiger; Farbe, Start und Weg sind einstellbar.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Ein farbiger Markierungspunkt folgt dem Mauszeiger" width="100%"><br><strong>Mauszeiger im Blick behalten.</strong> Wähle gefüllten oder hohlen Marker und den Leuchteffekt getrennt und passe Farbe sowie Größe an. In Vollbild- oder ausgewählten Apps werden die Effekte ausgeblendet.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Ein schnell bewegter Zeiger geht in eine Leuchtspur über und wird beim Anhalten wieder zum ursprünglichen Cursor" width="100%"><br><strong>Hochgeschwindigkeits-Leuchtspur und Zeigerverwandlung (optional, standardmäßig aus).</strong> Bei schneller Bewegung geht der Zeiger in eine Leuchtspur über; beim Anhalten erscheint dein ursprünglicher Windows-Zeiger wieder. Aktiviere und justiere sie in den Einstellungen. Die Algorithmen für Bewegung und Spur orientieren sich an <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> von lyfiiu. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">MIT-Lizenz und Urheberrecht</a></td>
</tr>
</table>

## Nach deinen Wünschen

Das helle und das dunkle Profil wechseln mit dem Windows-Design. In den Einstellungen kannst du jeden Effekt ausprobieren. Wenn du das Fenster schließt, läuft ClickShow++ im Infobereich weiter. Zum Beenden klickst du mit der rechten Maustaste auf das Symbol und wählst „Beenden“.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-de-DE.png"><img src="docs/demo/settings-light-de-DE.png" width="100%" alt="ClickShow++ mit den Einstellungen für die Darstellung der Mauseffekte"></picture>

## Installation

Windows 10 ab Version 1809 oder Windows 11 · x64. **Im Zweifel wähle das Setup.** Die portable Version kannst du nach dem Entpacken direkt starten. Beide Varianten verwenden dieselbe Konfigurationsdatei `%APPDATA%\ClickShow\setting.json`.

| Stabile Version 3.0.1 | Setup | Portabel |
| --- | --- | --- |
| Vollversion · .NET enthalten | [63,9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1.exe) | [63,4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1.zip) |
| Lite · benötigt [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1-lite.exe) | [369 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1-lite.zip) |

<details>
<summary>Aus dem Quellcode kompilieren</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Kompiliere `installer/ClickShow.iss` mit Inno Setup, um das Installationsprogramm zu erstellen.

</details>

Basiert auf [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow). ClickShow++ ergänzt Halte- und Scroll-Feedback, app-spezifisches Ausblenden, getrennte helle/dunkle Profile, umschaltbare Stile „Klassisch/Leuchten“ und eine optionale Zeigerspur. [MIT](LICENSE).
