<h1 align="center">Window2Desktop Tray Controller</h1>

<p align="center">Fenster unter Windows per Ziehen oder Tastenkürzel auf einen anderen virtuellen Desktop schicken – ohne Umweg über Win + Tab.</p>

<p align="center">Kurz <b>W2D Tray Controller</b> · Schwester-Tool des <a href="https://github.com/xandi2072/av-tray-controller">AV Tray Controller</a></p>

> **English summary:** A small Windows tray tool (UI in English and German) to move windows to another virtual desktop: drag a window by its title bar, hold a key and drop it on one of the desktop tiles – or use reassignable shortcuts. Left-click the tray icon to switch, add or close desktops. Optional on-screen messages for moves and desktop switches, a modern light/dark UI and a tray icon that can show the current desktop number. No runtime installation needed – .NET Framework 4.x ships with Windows.

---

## Funktionen

- **Ziehen:** Fenster an der Titelleiste ziehen und **Strg** halten – die Desktops erscheinen als Kacheln. Über einem Desktop loslassen, das Fenster landet dort an seiner alten Position (auch maximiert). Kachel „+“ legt einen neuen Desktop an.
- **Desktop-Auswahl erscheint** solange die Taste gedrückt ist, nach einmal Antippen oder immer beim Ziehen – vier Größen von der schmalen Leiste bis groß, Position 3 × 3 oder am Mauszeiger.
- **Zum Ziel-Desktop wechseln oder hier bleiben:** einfach per Schalter oder im Expertenmodus mit zwei Tasten.
- **Tastenkürzel** (Standard Strg + Umschalt + → / ←, alle frei belegbar, auch „auf Desktop 1–9“). Nach „hier bleiben“ lässt sich das Fenster auf Wunsch gleich weiter schieben oder zurückholen.
- **Desktop-Panel** per Linksklick aufs Tray-Symbol: Desktop wechseln, mit „+“ anlegen, per Rechtsklick schließen (Fenster wandern zum Nachbarn).
- **Schnellmenü** per Rechtsklick: Art der Desktop-Auswahl, Tastenkürzel und Benachrichtigungen schalten.
- **Benachrichtigungen:** Statusmeldung nach dem Verschieben und Meldung bei jedem Desktop-Wechsel – Position, Größe (XS–L) und Dauer einstellbar, wahlweise mit allen Desktops als Leiste.
- **Tray-Symbol** wahlweise mit der Nummer des aktuellen Desktops, schlicht wie Windows oder farbig – Windows-Akzentfarbe oder eigene Farbe.
- **Hell-/Dunkelmodus** wie Windows oder fest eingestellt, **Deutsch und Englisch** – weitere Sprachen über einfache Sprachdateien.

Hinweis FancyZones: Strg + Umschalt beim Ziehen beißt sich mit FancyZones (Umschalt blendet dort die Zonen ein) – die Einstellungen warnen bei bekannten Konflikten.

## Screenshots

Hell oder dunkel – je nach Darstellung von GitHub.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/picker-calculator.png"><img src="docs/screenshots/picker-calculator-light.png" width="720" alt="Desktop-Auswahl beim Ziehen eines Fensters"></picture>
</p>
<p align="center"><em>Desktop-Auswahl beim Ziehen – über einem Desktop loslassen, das Fenster wandert dorthin</em></p>

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/menu-advanced.png"><img src="docs/screenshots/menu-advanced-light.png" width="346" alt="Schnellmenü (Rechtsklick)"></picture>
  &nbsp;
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/panel.png"><img src="docs/screenshots/panel-light.png" width="443" alt="Desktop-Panel (Linksklick)"></picture>
</p>
<p align="center"><em>Schnellmenü (Rechtsklick aufs Tray-Symbol) und Desktop-Panel (Linksklick)</em></p>

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/message-status-2.png"><img src="docs/screenshots/message-status-2-light.png" width="373" alt="Statusmeldung nach dem Verschieben"></picture>
  &nbsp;
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/switch-bar-2.png"><img src="docs/screenshots/switch-bar-2-light.png" width="402" alt="Meldung beim Desktop-Wechsel als Leiste"></picture>
</p>
<p align="center"><em>Statusmeldung nach dem Verschieben und Meldung beim Desktop-Wechsel (hier als Leiste mit allen Desktops)</em></p>

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/settings-general.png"><img src="docs/screenshots/settings-general-light.png" width="345" alt="Einstellungen: General"></picture>
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/settings-dragging-advanced.png"><img src="docs/screenshots/settings-dragging-advanced-light.png" width="345" alt="Einstellungen: Dragging"></picture>
  <br>
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/settings-shortcuts-advanced.png"><img src="docs/screenshots/settings-shortcuts-advanced-light.png" width="345" alt="Einstellungen: Shortcuts"></picture>
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/settings-notifications.png"><img src="docs/screenshots/settings-notifications-light.png" width="345" alt="Einstellungen: Notifications"></picture>
</p>
<p align="center"><em>Einstellungen: General, Dragging, Shortcuts, Notifications</em></p>

## Installation

Unter [Releases](https://github.com/xandi2072/w2d-tray-controller/releases) den Installer `W2DTrayController-Setup-x.y.z.exe` laden (Installation pro Benutzer, ohne Admin-Rechte) – oder nur `W2DTrayController.exe` irgendwo ablegen und starten. Die Dateien sind nicht signiert, Windows SmartScreen kann deshalb beim ersten Start warnen.

## Build

`build.bat` → `dist\W2DTrayController.exe` und – falls [Inno Setup](https://jrsoftware.org/isinfo.php) 6 oder 7 installiert ist – der Installer. Nutzt das in Windows enthaltene `csc.exe` (.NET Framework 4.x), kein SDK nötig. Fehlt `assets\app.ico`, erzeugt das Programm sein Symbol beim Build selbst (`--write-icon`).

Eingebettet: `assets/FluentIcons.ttf` (Auszug aus Fluent UI System Icons, MIT, siehe `THIRD-PARTY-NOTICES.txt`, neu erzeugen mit `tools/make_icon_font.py`), `LICENSE`, Sprachdateien `lang/*.lang` (weitere Sprachen: Datei kopieren, übersetzen, in `lang\` neben die EXE legen).

GitHub Actions baut bei jedem Push EXE und Installer, ein Tag `vX.Y.Z` erstellt ein Release.

## Technik / Grenzen

- Windows hat keine offizielle Schnittstelle, um fremde Fenster zwischen Desktops zu verschieben; das Tool nutzt – wie alle Tools dieser Art – die internen Shell-Schnittstellen. Unterstützt: Windows 10 (ab 2004), Windows 11 ab 23H2 (inkl. 24H2/25H2). Nach großen Windows-Updates kann eine Anpassung nötig sein; das Info-Fenster zeigt die erkannte Schnittstelle.
- Erkennt nur Fenster, die über das normale Windows-Ziehen bewegt werden (Titelleiste). Programme mit eigenem Zieh-Mechanismus bleiben außen vor – dafür gibt es die Tastenkürzel.

Lizenz: MIT © 2026 Andreas Stegmann
