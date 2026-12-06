[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | **Deutsch** | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

# ClickShow++ 2.7.1

Mausklick-Wellen-Tool für Windows. Jeder Links-, Mittel-, Rechts-, X1- und X2-Klick entfaltet eine farbige Welle direkt am Cursor.

![Wellen-Demo](https://user-images.githubusercontent.com/1972649/122925974-f17ead00-d399-11eb-9c57-9b2f14dd5973.gif)

<p align="center">
  <img src="docs/screenshot-settings-light.png" width="49%" alt="Helles Design">
  <img src="docs/screenshot-settings-dark.png" width="49%" alt="Dunkles Design">
</p>

> Moderne Neufassung von [cuiliang/ClickShow](https://github.com/cuiliang/clickshow) (basierend auf 1.4.1). Dank an den Originalautor. Oberfläche und Funktionen vollständig neu geschrieben; nur Windows 10/11.

## Im Vergleich zum Original

Das ist keine reine Oberflächenkosmetik. Gegenüber ClickShow 1.4.1 gibt es vor allem diese direkt spürbaren Verbesserungen:

- Vollständige Windows-11-Fluent-Design-/Mica-Oberfläche mit 10 Sprachen;
- Farben pro Maustaste, helle/dunkle Profile, 8 Designs und Fluent-Farbwähler;
- Halte-/Ziehfeedback, 5 Ausbreitungskurven, einstellbare Dauer und adaptive Bildrate;
- Vollbild- und Programmstummschaltung, Mauspunkt, Taskleisten-Schalter und Autostart;
- In-App-Updates, Import/Export, Installer/Portable-Versionen und Per-Monitor-V2-DPI.

## Funktionen

### Klick-Welle
- Farbe und Ein/Aus unabhängig für alle fünf Tasten (Links/Mitte/Rechts/X1/X2), mit Farbwähler und Hex-Eingabe;
- **8 Farbthemen**: Klassik / Neon-Nacht / Bonbon / Ozean / Sonnenuntergang / Wald / Beere / Macaron — mit einem Klick;


- **Wellengröße** einstellbar über 200–600 ms;
- **Bildrate**: automatisch am aktuellen Monitor ausrichten oder auf 30 / 60 / 90 / 120 fps festlegen;
- **Haltefeedback**: Beim Halten oder Ziehen folgt ein atmender Ring dem Cursor und dehnt sich beim Loslassen aus;
- **5 Ausbreitungsstile**: linear / abbremsen (natürlich) / stark abbremsen (Wasser) / leicht überschwingen / elastisch;
- Vorschau auf hellem und dunklem Hintergrund — Effekt sofort testbar.

### Scroll-Feedback
- Zeigt beim Scrollen die Richtung neben dem Cursor; Startpunkte nach oben/unten und der gemeinsame Weg sind einstellbar;
- Enthält eine verlangsamte Vorschau der echten Animation zum Feinabstimmen.

### Helle und dunkle Profile
Helles und dunkles Aussehen werden getrennt gespeichert (Größe, Farben, Dauer, Stil); folgen automatisch dem Systemthema oder lassen sich festlegen.

### Mauspunkt
Kreisförmiger Indikator, der dem Cursor folgt; Größe und Farbe einstellbar, eigene Ein/Aus-Schaltung.

### Stumm
- **Automatisch im Vollbild ausblenden**: kein Effekt, wenn das Vordergrundfenster den Bildschirm füllt — Spiele und Videos bleiben sauber;
- **Stumm pro Programm**: Programme der Liste (tippen, auswählen oder Vordergrund erfassen) blenden den Effekt immer aus.

### Oberflächensprache
简体中文 / English / 日本語 / 한국어 / Español / Français / Deutsch / Português (Brasil) / Русский / Italiano. Folgt beim ersten Start der Systemsprache; in den Einstellungen änderbar.

### Taskleiste
- Linksklick auf das Symbol öffnet die Einstellungen;
- Kontextmenü: Einstellungen öffnen / Wellen anzeigen / Mauszeigerpunkt / Beenden;
- Wellen und Mauszeigerpunkt lassen sich sofort ein- und ausschalten, ohne ihre Einstellungen zu ändern.

## Systemanforderungen

Windows 10 1809+ oder Windows 11 (x64). Laufzeit integriert — **keine .NET-Installation nötig**.

## Installation

**Version wählen**: `ClickShow-Setup-2.7.1.exe` enthält die .NET-Laufzeit (~63 MB) und läuft unter jedem Windows 10/11; `ClickShow-Setup-2.7.1-lite.exe` ist nur ~2.3 MB groß, **benötigt aber die .NET 8 Desktop Runtime (x64)** – ohne sie startet die App nicht (das Setup erkennt das und bietet den Download an). Im Zweifel die vollständige Version nehmen.

Portable gibt es ebenfalls in zwei Varianten: `ClickShowPlusPlus-Portable-2.7.1.zip` (vollständig, ~63 MB) und `ClickShowPlusPlus-Portable-2.7.1-lite.zip` (Lite, ~0,26 MB, gleiche Voraussetzung).

1. ClickShow-Setup-2.7.1.exe von der Releases-Seite dieses Repositories herunterladen;
2. Assistent ausführen: benutzerdefinierter Installationspfad unterstützt (Wahl eines Laufwerksstammverzeichnisses ergänzt automatisch einen Ordner); Desktop- und Startmenü-Verknüpfungen optional;
3. Läuft eine ältere Version, bittet das Setup sie zu schließen.

Portable Version: ClickShowPlusPlus-Portable-2.7.1.zip herunterladen, entpacken und starten — keine Installation; Einstellungen liegen in %APPDATA%/ClickShow.

## Upgrade von 1.x

- Alte Einstellungen (`Dokumente/ClickShow.setting`) werden beim ersten Start automatisch nach `%APPDATA%/ClickShow/setting.json` migriert — Farben und Optionen bleiben erhalten;
- Helle und dunkle Profile starten mit gleichen Werten;
- Überschreibende Installation behält alle Einstellungen und den Autostart-Eintrag.

## Build

```
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Installer: `installer/ClickShow.iss` mit [Inno Setup 6](https://jrsoftware.org/isinfo.php) kompilieren.

## FAQ

- **Keine Welle im Vollbild?** „Automatisch im Vollbild ausblenden" arbeitet — in den Einstellungen deaktivieren;
- **„Welle pausieren" in der Taskleiste ist grau?** Der Maus-Hook konnte nicht installiert werden (selten) — App neu starten;
- **Autostart-Eintrag nach der Deinstallation defekt?** Der Deinstaller räumt den Registrierungseintrag automatisch auf.

## Versionshistorie

### 2.7.1 (2026-12)
- Die Atemanimation des Halte-Rings wird nach dem ersten Zyklus nicht mehr angehalten;
- Größe, Linienstärke und Atemtransparenz von Vorschau und echtem Effekt vereinheitlicht; der Ring startet wieder bei 55 % und bleibt etwas dicker;
- Der Halte-Ring wird beim Wechsel zwischen Monitoren mit unterschiedlicher DPI wieder korrekt skaliert und neu gezeichnet; neue DPI- und Atemtests.

### 2.7.0 (2026-12)
- Die Hintergrundlaufzeit ist vom Einstellungsfenster entkoppelt: der stille Start im Infobereich ist schneller und verbraucht im Leerlauf weniger Ressourcen;
- Klickwellen, Halte-Ringe, Mauspunkt und Scrollhinweis nutzen nun native Overlay-Oberflächen und folgen auf Displays mit hoher Bildwiederholrate flüssiger;
- Einstellungen werden atomar mit Backup gespeichert; die Updateprüfung bietet Zeitlimit, Abbruch, Editionsauswahl und SHA-256-Prüfung;
- Automatisierte Tests, Diagnoseprotokolle und globale Ausnahmebehandlung verbessern Stabilität und Wartbarkeit.

### 2.6.2 (2026-12)
- Die komplett weiße Einstellungsoberfläche aus 2.6.1 wurde behoben;
- Die gemischte WinForms/WPF-Tray-Anbindung wurde durch ein dediziertes WPF-TaskbarIcon ersetzt; Fluent-Menü, erster Rechtsklick, Balloons und Taskleisten-Neustart funktionieren zuverlässiger.

### 2.6.1 (2026-12)
- Benachrichtigungssymbole werden nicht mehr wiederholt aktualisiert oder flackern, wenn das Scroll-Feedback über der Taskleiste oder dem Infobereich ausgelöst wird;
- Der erste Rechtsklick auf das Tray-Symbol nach einem stillen Start reagiert jetzt zuverlässig.

### 2.6.0 (2026-12)
- Benutzerdefinierte Akzentfarbe zusätzlich zu den acht Voreinstellungen, sofort auf die gesamte Oberfläche angewendet;
- Die Farbe des Scroll-Feedbacks kann jetzt einer beliebigen Maustaste folgen oder individuell festgelegt werden;
- Scroll-Feedback ist bei Neuinstallationen standardmäßig aktiviert; bestehende Konfigurationen behalten ihren bisherigen Zustand;
- Die Zeigerverfolgung wurde überarbeitet: flüssiger bei schneller Mausbewegung, ohne Zittern, Nachziehen oder zurückbleibende Hinweise;
- Kompatibilität beim Import/Export der Konfiguration und Abdeckung der zehn Sprachen verbessert.

### 2.5.0 (2026-12)
- Scroll-Richtungsfeedback mit einstellbaren Startpunkten, gemeinsamem Weg und echter Animationsvorschau;
- Programm-Icons in der Stummliste; Standardskalen an Schiebereglern mit Klick zum Zurücksetzen;
- Dezenterer statischer Scrollbalken und robustere schmale Fenster, Platzhalter und Lokalisierung.

### 2.4.0 (2026-12)
- Proaktive Update-Hinweise über Tray-Benachrichtigung, Punkt in der Navigation und Tray-Menü;
- Acht Akzentpaletten sowie System-/Hell-/Dunkel-Design;
- Karten, Segmentschalter, Schalter, Farbfelder und Menüs mit konsistenteren Schatten und Zuständen; einheitliche Systemschrift;
- Farbwähler, Zeitstempel für Konfigurationsexporte und Lebenszyklus des Haltering verbessert.

### 2.3.0 (2026-12)
- Halte-/Ziehfeedback mit optionaler Atemanimation und Textauswahl-Ausblendung;
- Automatische bzw. feste Bildrate 30/60/90/120 fps mit Monitoranpassung;
- Vorschauanimationen auf eine separate Kompositionsebene verschoben;
- Prozessbereinigung beim Tray-Beenden, Einzelinstanz-Wiederöffnung und Abonnement-Lecks behoben.

### 2.2.0 (2026-11)
- Einstellungs-UI nach Windows 11 Fluent Design / Mica neu aufgebaut; Titelleiste, Navigation und Inhalt bilden eine durchgehende Oberfläche.
- Segmentauswahl, Schalter, Schieberegler, Farbzeilen, Designvorlagen und Tray-Menü neu gestaltet.
- Farbwähler mit Tastaturbedienung, Transparenzvorschau und klarer Validierung neu umgesetzt.
- Alle 10 UI-Sprachen und responsive Layouts geprüft; abgeschnittene Texte beseitigt.
- Per-Monitor-V2-DPI-Unterstützung sowie helles/dunkles Rendering verbessert.

### 2.1.8 (2026-11)
- Abgerundete Fensterecken mit 1-px-Rahmen, passend zu den Karten;
- Die Karte „Eigene“ zeigt die fünf aktuellen Farben live;
- Der Update-Knopf wird nur bei verfügbarem Update farblich hervorgehoben.

### 2.1.7 (2026-11)
- Vollständige Maus-Symbole mit hervorgehobener Taste; X1/X2 nutzen die beiden linken Seitentasten;
- Der Mauspunkt zeigt ein Kreis-Symbol in der aktuellen Farbe;
- Die Karte „Eigene“ zeigt die fünf aktuellen Farben live;
- Überflüssige „Schließen“-Schaltflächen in den Seiten entfernt.

### 2.1.6 (2026-11)
- Selbst gezeichnete Titelleiste: Fensterknöpfe integriert oben rechts, Maximieren ohne schwarze Ränder;
- Farbthemen als Karten mit allen fünf Tastenfarbe;
- Maus-Symbole für links, Mitte, rechts, X1, X2 und den Punkt;
- Farbwähler neu: SV-Fläche, Farbton, Deckkraft, HEX/RGB und Farbfelder.

### 2.1.5 (2026-11)
- Alle acht Farbthemen sind wieder da (Wald, Beere und Macaron fehlten nach dem 2.1-Umbau);
- Die Hex-Felder übernehmen sofort die Farbe aus Preset oder Farbwähler.

### 2.1.4 (2026-11)
- Die Update-Karte übernimmt sofort die neue Sprache, wenn die Oberflächensprache gewechselt wird;
- Der gepunktete Fokusrahmen wurde durch eine weiche abgerundete Kontur ersetzt.

### 2.1.3 (2026-11)
- „Download fehlgeschlagen“ nach vollständigem Download im integrierten Update behoben (Datei war bei der Prüfung noch geöffnet);
- Der Fortschrittsbalken zeigt jetzt echten Fortschritt, Prozent und Größe stehen in einer eigenen Zeile;
- Versionsauswertung im Fallback der Update-Prüfung korrigiert.

### 2.1.2 (2026-11)
- Verzögertes Nachlaufen des Mauspunkts bei schnellen Bewegungen behoben;
- Absturz beim Öffnen des Farbwählers behoben; das Hex-Feld wird nicht mehr abgeschnitten;
- Neue Seitenleisten-Symbole (Aussehen, Stille, Wellen, Punkt); das Punkt-Symbol zeigt die aktuelle Farbe live.

### 2.1.1 (2026-10)
- Oberfläche neu geschrieben: Einzelfenster-Einstellungen, helles/dunkles Thema folgt dem System, 10 Oberflächensprachen;
- Wellen-Rendering neu: Scale-Transform-Animation (volle Bildrate auf High-Refresh-Displays), Vektor-Antialiasing, Dauer und Ausbreitungsstil einstellbar;
- 8 Farbthemen, getrennte helle/dunkle Profile;
- Vollbild-Ausblendung und Stumm pro Programm;
- Farbwähler + Hex-Eingabe; Pause über die Taskleiste; Konfigurationsimport/-export;
- .NET Framework 4.7.2 → .NET 8 (einzeldatei, selbstständig), Inno-Setup-Installer.

### 1.4.1 und älter
Siehe die [Releases des Originalprojekts](https://github.com/cuiliang/clickshow/releases).

## Lizenz
Wie das Originalprojekt (siehe LICENSE). Dank an [cuiliang](https://github.com/cuiliang) für das ursprüngliche ClickShow.
