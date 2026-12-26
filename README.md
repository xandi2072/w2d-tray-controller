# Window2Desktop Tray Controller

Kurz **W2D Tray Controller** (früher „Desktop-Werfer“) – Schwester-Tool des [AV Tray Controller](https://github.com/xandi2072/av-tray-controller).

Kleines Windows-Tray-Tool: Fenster per Ziehen oder Tastenkürzel auf einen anderen virtuellen Desktop werfen –
ohne Umweg über Win+Tab.

## Bedienung

**Ziehen:** Fenster an der Titelleiste ziehen, dabei **Strg** drücken → die Desktops erscheinen als
Kacheln. Über einem Desktop loslassen – das Fenster landet dort an seiner alten Position (auch maximiert).
Esc oder Loslassen neben den Kacheln bricht ab. Kachel „+ Neuer Desktop“ legt einen Desktop an und wirft das
Fenster dorthin.

**Tastatur (aktives Fenster):**

| Kürzel | Wirkung |
|---|---|
| Strg + Umschalt + → / ← | Fenster einen Desktop nach rechts / links (Standard, frei belegbar) |

**Tray-Menü** (Links- oder Rechtsklick, Optik wie AV Tray Controller): Schnelleinstellungen als Schalter,
dazu „Einstellungen …“ und „Über“.

**Einstellungen:** Sprache, Darstellung, Symbolstil und Farbe · Taste beim Ziehen, Position der Desktop-Auswahl
(oben/Mitte/unten/am Mauszeiger), Fenster beim Ziehen verkleinern · alle Tastenkürzel frei belegbar ·
Statusmeldungen (Position, Größe, Dauer) und große Anzeige bei jedem Desktop-Wechsel.

Hinweis FancyZones: Strg + Umschalt beißt sich mit FancyZones (Umschalt blendet dort die Zonen ein).

## Build

`build.bat` → `dist\W2DTrayController.exe`. Nutzt das in Windows enthaltene `csc.exe` (.NET Framework 4.x) –
kein SDK, keine Installation, keine weiteren Dateien. Eingebettet: `assets/FluentIcons.ttf`
(Auszug aus Fluent UI System Icons, MIT, siehe `THIRD-PARTY-NOTICES.txt`), `LICENSE`, Sprachdateien `lang/*.lang` (weitere Sprachen: Datei kopieren, übersetzen, in `lang\` neben die EXE legen).

## Technik / Grenzen

- Windows hat keine offizielle Schnittstelle, um fremde Fenster zwischen Desktops zu verschieben; das Tool nutzt –
  wie alle Tools dieser Art – die internen Shell-Schnittstellen. Unterstützt: Windows 10 (ab 2004), Windows 11 ab
  23H2 (inkl. 24H2/25H2). Nach großen Windows-Updates kann eine Anpassung nötig sein; „So geht’s …“ im Menü zeigt
  die erkannte Schnittstelle.
- Erkennt nur Fenster, die über das normale Windows-Ziehen bewegt werden (Titelleiste). Programme mit eigenem
  Zieh-Mechanismus bleiben außen vor – dafür gibt es die Tastenkürzel.

Lizenz: MIT © 2026 Andreas Stegmann
