<h1 align="center">ClickShow++ — Mausklick-Effekte für Windows</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: Ein blauer Ring folgt dem Zeiger beim Ziehen und breitet sich beim Loslassen aus"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | **Deutsch** | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Für Windows x64 herunterladen](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Versionshinweise](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Problem melden](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Download und Installation

**Unsicher, welche Datei du brauchst? Nimm das Setup der Vollversion.** .NET ist schon dabei. Ist die [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) bereits installiert, sparst du mit Lite Platz. Die Funktionen sind identisch.

| 3.4.0 · Windows x64 | Setup (.exe) | Portabel (.zip) |
| --- | :---: | :---: |
| Vollversion · .NET enthalten | **[64,1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63,6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite · ohne .NET | [2,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **Das Lite-Setup** prüft, ob die Laufzeitumgebung vorhanden ist. Falls nicht, öffne mit **Ja** die Downloadseite, installiere sie und starte das Setup erneut.
- **Ohne Setup:** Entpacke die ZIP-Datei und starte `ClickShow.exe`. Beide Varianten verwenden dieselbe Datei: `%APPDATA%\ClickShow\setting.json`.

Windows 10 ab Version 1809 oder Windows 11 (x64).

## Die ersten Schritte

1. **Effekte auswählen.** Beim ersten Öffnen führt dich der Assistent in vier Schritten durch Stil (Klassisch oder Leuchten), Farben der App, Größe und Tempo der Wellen und weitere Effekte. Erneut starten kannst du ihn unter **Allgemein → Konfiguration → Einrichtungsassistent erneut starten**.
2. **Farben ausprobieren.** Bewege den Zeiger unter **Darstellung** über eine der acht Paletten. Du siehst die Wellen aller fünf Tasten, bevor du die Palette per Klick übernimmst. Probiere in der Vorschau oben Klicken, Ziehen und Scrollen aus.
3. **Einstellungen schließen.** Die Effekte bleiben aktiv. Mit einem Rechtsklick auf das ClickShow++-Symbol im Infobereich öffnest du die Einstellungen erneut oder beendest die App.

> [!TIP]
> Ich würde den Assistenten einmal durchgehen, statt gleich die empfohlenen Einstellungen zu übernehmen. Die Wellengröße **150** stammt noch aus dem ursprünglichen ClickShow. Wähle zuerst eine Größe und ein Tempo, die dir gefallen. Den Rest kannst du später anpassen.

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
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="Ein silberweißer Ring zieht sich um den Zeiger zusammen, folgt ihm kurz und breitet sich aus" width="100%"><br><strong>Zeigerlicht (standardmäßig aus)</strong><br>Schalte das Zeigerlicht unter „Szenen“ ein und drücke zweimal die linke Strg-Taste. Ein silberweißer Ring folgt dem Zeiger. Bei einem Klick oder nach 6 Sekunden Stillstand breitet er sich aus und verschwindet.</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="Fusion · Blüte · Linse" width="100%"><br><strong>Doppelklick-Echo (standardmäßig aus)</strong><br>Unter „Darstellung → Klick-Welle“ wählst du den Effekt für den zweiten Klick. Von links nach rechts: Fusion, Blüte und Linse.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Ein schnell bewegter Zeiger geht in eine Leuchtspur über und wird beim Anhalten wieder zum ursprünglichen Cursor" width="100%"><br><strong>Leuchtspur bei schnellen Bewegungen (standardmäßig aus)</strong><br>Schaltest du „Mauszeiger verwandeln“ ein, geht der Zeiger bei schnellen Bewegungen in der Leuchtspur auf. Sobald du anhältst, erscheint er wieder in seiner gewohnten Form.</td>
</tr>
</table>

> Für den gezeigten Klick-Effekt wähle **Leuchten**, Größe **150**, Dauer **550 ms** und **Abbremsen (natürlich)**.
>
> Die GIFs wurden mit ClickShow++ gerendert. Die Mausbewegungen folgen einem Skript, die Hintergründe sind Beispiele.

Auf großen Monitoren hilft „Ganzen Bildschirm abdunkeln“ (standardmäßig aus). Nur der Bildschirm mit dem Zeiger wird abgedunkelt, der Bereich im Ring bleibt hell.

Für das Zeigerlicht kannst du auch zweimal die rechte Strg-Taste drücken, die Maus schütteln oder ein eigenes Tastenkürzel festlegen. Vorbild für die vier Optionen ist [Find My Mouse in Microsoft PowerToys](https://learn.microsoft.com/de-de/windows/powertoys/mouse-utilities#find-my-mouse).

> [!WARNING]
> Ist in PowerToys dieselbe Geste eingestellt, können beide Ringe gleichzeitig erscheinen. Wähle unterschiedliche Gesten oder aktiviere die Zeigersuche nur in einer der beiden Apps.

## Einstellungen schnell finden

Suche in den Einstellungen mit <kbd>Ctrl+F</kbd> (Strg+F) oder <kbd>/</kbd>. Wählst du einen Treffer, springst du zur kurz hervorgehobenen Einstellung.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-de-DE.png">
  <img src="docs/demo/settings-light-de-DE.png" width="100%" alt="ClickShow++ mit den Einstellungen für die Darstellung der Mauseffekte">
</picture>

> Der Screenshot zeigt den einfarbigen Hintergrund des inaktiven Fensters. Auf unterstützten Windows-11-Geräten übernimmt Mica bei eingeschalteten Transparenzeffekten die Farben des Desktopbilds für das aktive Fenster.

- **Aktionen zeigen.** Standardmäßig schaltet <kbd>Ctrl+Alt+2</kbd> den **Präsentationsmodus** ein. Maustasten, Doppelklicks, Ziehen und Scrollrichtung erscheinen am Zeiger. Erneutes Drücken stellt die gewohnte Ansicht wieder her.
- **Effekte nur auf dem eigenen Bildschirm sehen.** Unter „Szenen“ die Option „Effekte in Screenshots und Bildschirmaufnahmen anzeigen“ ausschalten. Die Effekte bleiben sichtbar, werden aber von kompatiblen Apps nicht erfasst. Ab Windows 10, Version 2004.
- **Effekte pausieren.** Mit <kbd>Ctrl+Alt+1</kbd> schaltest du standardmäßig alle Effekte ein oder aus. Für eine automatische Fortsetzung wähle unter **Szenen → Vorübergehend stumm** 10 oder 30 Minuten.
- **Nur auf dem Präsentationsbildschirm.** Bei mehreren Monitoren wählst du die gewünschten unter **Szenen → Monitore für Effekte** aus. Du kannst auch für jede App eine eigene Darstellung speichern.
- **Weniger Ablenkung.** Die Option **Adaptiver Mauspunkt** zeigt den Punkt bei Bewegung. Im Stillstand blendet er aus, beim Klicken macht er der Welle Platz.
- **Helles und dunkles Profil.** Unter **Profile → System folgen** kannst du für **Helles Profil** und **Dunkles Profil** die Tastenfarben getrennt bearbeiten, ohne das Windows-Design zu ändern. Klassisch oder Leuchten gilt für beide Profile. Auch Änderungen an Wellen und Effektschaltern im Assistenten gelten für beide.
- **Farbvorschau.** Die Farbmuster zeigen den gewählten Stil. Bestätigte Farben findest du bis zum Beenden der App unter „Zuletzt verwendet“. Die Menüs für Scrollen und Leuchtspur zeigen Farbmuster und bieten die Farbe der linken Maustaste an.
- **Gezielt zurücksetzen.** Klicke auf die Standardmarkierung eines Schiebereglers oder setze eine einzelne Karte zurück. Nach einem Import oder dem Zurücksetzen aller Einstellungen hast du 10 Sekunden Zeit für **Rückgängig**.
- **Seitentasten.** In der Abbildung liegt X2 oben und X1 unten. Sind die Farben der Wellen vertauscht, tausche X1 und X2. Hat der Treiber eine Taste umbelegt, zeichne die Taste oder Tastenkombination auf und speichere eine Regel für die jeweilige App.
- **Ausnahmen im Vollbild.** Blende Effekte im Vollbild, im randlosen Vollbild oder in bestimmten Apps aus. Setze deine Präsentationssoftware auf die Ausnahmeliste, damit die Effekte dort sichtbar bleiben.
- **Desktop-Benachrichtigungen.** Unter **Allgemein** schaltest du Hinweise zu Updates, nicht zugewiesenen Seitentasten und Fehlern ein oder aus. Im Vollbild oder wenn Windows Benachrichtigungen blockiert, erscheinen keine Pop-ups. Hinweise im Einstellungsfenster bleiben sichtbar.
- **Ruckler untersuchen.** Unter „Allgemein → Fehlerdiagnose“ die „Erweiterte Diagnose“ einschalten, das Problem nachstellen und den Bericht exportieren. Die Erfassung dauert höchstens 5 Minuten. Der Bericht bleibt lokal und wird nicht automatisch hochgeladen.

<details>
<summary>Aus dem Quellcode kompilieren</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

Nach erfolgreichen Tests liegen die Installationsprogramme, portablen ZIP-Dateien und Prüfsummen für die Vollversion und Lite unter `release-assets/windows-*/packages/`. Der Befehl signiert und veröffentlicht nichts.

</details>

---

[Datenschutz](docs/privacy.md#english) (English / 中文)

Basiert auf [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) und steht unter der [MIT-Lizenz](LICENSE). Bewegung und Distanzfeld-Rendering der Leuchtspur orientieren sich an [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [MIT-Lizenz und Urheberrechtshinweise für Drittsoftware](ClickShow/THIRD-PARTY-NOTICES.txt)
