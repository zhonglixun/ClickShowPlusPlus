<h1 align="center">ClickShow++ — Mausklicks und Mauszeiger in Windows hervorheben</h1>
<p align="center"><strong>Für Bildschirmaufnahmen, Schulungen und Live-Demos: Farbige Wellen zeigen den Klick, ein Ring folgt dem Mauszeiger beim Ziehen und Pfeile zeigen die Scrollrichtung.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: Ein blauer Ring folgt dem Zeiger beim Ziehen und breitet sich beim Loslassen aus"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | **Deutsch** | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Für Windows x64 herunterladen](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Versionshinweise](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Problem melden](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download und Installation

Windows 10 ab Version 1809 oder Windows 11 (x64). **Zum Einstieg empfiehlt sich das Setup der Vollversion.** Es enthält bereits .NET. Für die portable Version entpackst du die ZIP-Datei und startest `ClickShow.exe`. Beide Varianten nutzen `%APPDATA%\ClickShow\setting.json`.

| Stabile Version 3.2.0 | Setup | Portabel |
| --- | --- | --- |
| Vollversion · .NET enthalten | [64,0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite · benötigt [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## Die ersten Schritte

1. **Einstellungen öffnen.** Bei der Ersteinrichtung führt dich ein Assistent durch vier Schritte: Klassisch oder Leuchten, Design und Akzentfarbe der App, Größe und Tempo der Wellen sowie zusätzliche Effekte. Überspringe ihn für die empfohlenen Einstellungen. Du findest ihn unter **Allgemein → Konfiguration → Einrichtungsassistent erneut starten** wieder.
2. **Farben ausprobieren.** Bewege den Zeiger unter **Darstellung** über eine der acht Paletten. Du siehst die Wellen aller fünf Tasten, bevor du die Palette per Klick übernimmst. Probiere in der Vorschau oben Klicken, Ziehen und Scrollen aus.
3. **Einstellungen schließen.** Die Effekte bleiben aktiv. Mit einem Rechtsklick auf das ClickShow++-Symbol im Infobereich öffnest du die Einstellungen erneut oder beendest die App.

## Mauseffekte in Aktion

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Farbige Wellen für die fünf Maustasten" width="100%"><br><strong>Fünf Tasten, fünf Farben</strong><br>Gib der linken, mittleren und rechten Maustaste sowie den Seitentasten X1 und X2 je eine Farbe. So ist jeder Klick zu erkennen.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="Ein Ring folgt dem Mauszeiger beim Ziehen und weitet sich beim Loslassen" width="100%"><br><strong>Gedrückt halten und ziehen</strong><br>Auch beim schnellen Verschieben von Fenstern folgt der Ring dem Zeiger genauer. Er breitet sich beim Loslassen an dieser Stelle aus. Du kannst die Bewegungsträgheit abschalten oder den Ring bei der Textauswahl ausblenden.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Richtungshinweise erscheinen beim Scrollen über und unter dem Zeiger" width="100%"><br><strong>Scrollrichtung</strong><br>Wähle „Sanfter Schub“ oder „Doppelbogen“. Den Startabstand stellst du für oben und unten getrennt ein. Die Strecke ist für beide Richtungen gleich.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Ein farbiger Markierungspunkt folgt dem Mauszeiger" width="100%"><br><strong>Mauszeiger hervorheben</strong><br>Ein ausgefüllter Kreis oder ein Ring macht den Zeiger besser sichtbar. Passe Farbe, Größe und Leuchten an den Hintergrund an.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Ein schnell bewegter Zeiger geht in eine Leuchtspur über und wird beim Anhalten wieder zum ursprünglichen Cursor" width="100%"><br><strong>Leuchtspur bei schnellen Bewegungen</strong><br>Schaltest du „Mauszeiger verwandeln“ ein, geht der Zeiger bei schnellen Bewegungen in der Leuchtspur auf. Sobald du anhältst, erscheint er wieder in seiner gewohnten Form.</td>
</tr>
</table>

> Alle sechs GIFs stammen aus dem nativen Renderer von ClickShow++ 3.2.0. Ein Skript gibt die Zeigerbewegungen vor, die Hintergründe dienen der Veranschaulichung. Für die Wellen der fünf Tasten: Größe **150**, Dauer **550 ms**, **Abbremsen (natürlich)**. **Die Leuchtspur ist standardmäßig aus.**

## Einstellungen schnell finden

Drücke in den Einstellungen <kbd>Ctrl+F</kbd> (Strg+F) und suche nach „Scroll“. Wähle mit ↑ oder ↓ einen Treffer. Mit <kbd>Enter</kbd> springst du zur Einstellung, die kurz hervorgehoben wird.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-de-DE.png"><img src="docs/demo/settings-light-de-DE.png" width="100%" alt="ClickShow++ mit den Einstellungen für die Darstellung der Mauseffekte"></picture>

> Der Screenshot zeigt den einfarbigen Hintergrund des inaktiven Fensters. Auf unterstützten Windows-11-Geräten übernimmt Mica bei eingeschalteten Transparenzeffekten die Farben des Desktopbilds für das aktive Fenster.

- **Helles und dunkles Profil.** Unter **Profile → System folgen** kannst du für **Helles Profil** und **Dunkles Profil** die Tastenfarben getrennt bearbeiten, ohne das Windows-Design zu ändern. Klassisch oder Leuchten gilt für beide Profile. Auch Änderungen an Wellen und Effektschaltern im Assistenten gelten für beide.
- **Farbvorschau.** Die Farbmuster zeigen den gewählten Stil. Bestätigte Farben findest du bis zum Beenden der App unter „Zuletzt verwendet“. Die Menüs für Scrollen und Leuchtspur zeigen Farbmuster und bieten die Farbe der linken Maustaste an.
- **Gezielt zurücksetzen.** Klicke auf die Standardmarkierung eines Schiebereglers oder setze eine einzelne Karte zurück. Nach einem Import oder dem Zurücksetzen aller Einstellungen hast du 10 Sekunden Zeit für **Rückgängig**.
- **Seitentasten.** In der Abbildung liegt X2 oben und X1 unten. Sind die Farben der Wellen vertauscht, tausche X1 und X2. Hat der Treiber eine Taste umbelegt, zeichne die Taste oder Tastenkombination auf und speichere eine Regel für die jeweilige App.
- **Ausnahmen im Vollbild.** Blende Effekte im Vollbild, im randlosen Vollbild oder in bestimmten Apps aus. Setze deine Präsentationssoftware auf die Ausnahmeliste, damit die Effekte dort sichtbar bleiben.
- **Desktop-Benachrichtigungen.** Unter **Allgemein** schaltest du Hinweise zu Updates, nicht zugewiesenen Seitentasten und Fehlern ein oder aus. Im Vollbild oder wenn Windows Benachrichtigungen blockiert, erscheinen keine Pop-ups. Hinweise im Einstellungsfenster bleiben sichtbar.

<details>
<summary>Aus dem Quellcode kompilieren</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Kompiliere `installer/ClickShow.iss` mit Inno Setup, um das Installationsprogramm zu erstellen.

</details>

---

Basiert auf [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) und steht unter der [MIT-Lizenz](LICENSE). Bewegung und Distanzfeld-Rendering der Leuchtspur orientieren sich an [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [MIT-Lizenz und Urheberrechtshinweise für Drittsoftware](ClickShow/THIRD-PARTY-NOTICES.txt)
