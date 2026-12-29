# Window2Desktop Tray Controller (W2D Tray Controller) – Übergabe

Windows-Tray-Tool (C# WinForms, .NET Framework 4.x): Fenster beim Ziehen per Taste auf einen anderen virtuellen
Desktop werfen (Kachel-Einblendung) + Tastenkürzel. Angelegt 25.12.2026 (als „Desktop-Werfer“) auf Andis Wunsch („wie FancyZones, nur für Desktops“).

## Build
- `build.bat` → `dist\W2DTrayController.exe`, Windows-eigenes `csc.exe` (**nur C# 5**: kein `$""`, `?.`, `nameof`, Auto-Property-Initialisierer, Expression-bodied Members)
- Linux-Testbuild: .NET SDK (z. B. in den Scratchpad via dotnet-install.sh) + SDK-csproj mit `net45`, `LangVersion 5`,
  `EnableDefaultCompileItems=false`, Compile-Include auf `src/W2DTrayController.cs`, Referenzen System.Windows.Forms/Drawing, EmbeddedResource mit LogicalName wie in build.bat
- Zeilenenden: Quellen LF, `.bat` CRLF (`.gitattributes`)

## Optik
- Wie AV Tray Controller (Andi, 25.12.2026): Palette, Theme, ModernRenderer (Schalter/Auswahl/Überschriften), FontMetrics,
  HeaderMenuItem, ModernForm, ModernControl, ModernButton, Dialogs.Info, FluentIcons und Statuskarte von dort übernommen –
  bei Änderungen dort ggf. hier nachziehen. Eingebettet: `assets/FluentIcons.ttf` (Auszug aus AV), LICENSE, THIRD-PARTY-NOTICES.txt
- Tray-Symbol: Glyphe U+E7C4 (Task View) aus „Segoe Fluent Icons“/„Segoe MDL2 Assets“ per GDI (wie AV-Traysymbole)
- Symbole nur aus der Fluent-Schrift, keine selbst gezeichneten oder zusammengesetzten Symbole (Andi, 25.12.2026: „sauberste Darstellung“; Entwürfe mit Katapult-/Tempo-Motiv verworfen, siehe _design/). Symbol „zwei Desktops mit Pfeil“ = Fluent `panel_right_contract` („Pfeil in Fenster“; Andi: erst Nr. 3, dann Nr. 5, am 26.12.2026 B aus seiner Segoe-Zeichentabelle). Tray: volle Fläche (16×13 bei 16 px) statt Originalraster (12×10), Name zentral in `FluentIcons.DesktopGlyph` für `Glyph.Desktops`: Meldungen, Desktop-Auswahl, Farb-Vorschau, Logo. auf Andis Wunsch auch fürs Tray (per GDI in der Variante 16/20/24/32 px wie bei AV; Ersatz GDI+, dann Segoe U+E7C4). AV-Erfahrung: Fluent ohne Hinting kann bei 100 % weicher wirken als die Windows-Symbole
- Desktop-Nummer im Tray: `Settings.TrayNumberStyle` = off / monitor (**Satz 1**) / tiles (**Satz 2**); alter Schalter `TrayNumber`=1 wird als Satz 2 gelesen. **Satz 1** „Bildschirm“ (`DrawMonitorIcon`): Rahmen im Aussehen von Fluent `tv` (fertige Glyphe lässt bei 16 px innen nur 6 px – zu klein), pixelgenau nach Andis Photoshop-Entwurf: Rahmen volle Breite (16×14 bei 16 px), 1 px Linie (ab 24 px 2), 1 px Abstand, Querstrich 10 px (62,5 %); Zahl ausgefüllt (`Stamp`), 10 px bei 16 px (0,83 × Innenhöhe), unter 24 px Segoe UI Semibold mit AntiAlias – Regular/AntiAliasGridFit war ein halb deckender 1-px-Strich, ungeglättet zu eckig. **Satz 2** nach **Andis Pixel-Entwurf** (16 × 16, 26.12.2026) gezeichnet, nicht aus dem Icon-Set – gestreckte Fluent-Form und ungehintete Zahl waren bei 100 % unscharf. Mitte gefüllt (Rundung ~8 %, Kanten auf ganzen Pixeln via PixelOffsetMode.Half), Zahl Segoe UI Regular, Größe 0,92 × Flächenhöhe (Andis Entwurf: 11 pt in Photoshop = 11 px bei 16 px – 1,22 × war zu groß), mit `TextRenderingHint.AntiAliasGridFit` als Maske, nach sichtbarem Umriss mittig, ausgestanzt (`KnockOut`); Nachbarn als angeschnittener gefüllter Rand (2 px, ab 20 px 3 px, 1 px Abstand), Höhe ~78 % wie AV-Symbol. Bei 16 px exakt wie Andis Zeichnung (Rand 2, Abstand 1, Mitte 10 × 12). Anzahl ~1×/s nachgeprüft (`countChanged`); Desktop-Erkennung (`OnWatch`) läuft dafür auch ohne Wechsel-Anzeige.
- `tools/make_icon_font.py` (aus AV) erzeugt `assets/FluentIcons.ttf`; Quellschriften in `tools/_fluent/` (nicht im Repo), braucht fontTools
- Programmsymbol (Logo): silberne Kachel wie AV mit dem Pfeil-Symbol; noch keine .ico für die EXE

## Sprachen
- `L` aus AV: `lang/de.lang`, `lang/en.lang` eingebettet (`lang.<code>.lang`), externe Dateien in `lang\` neben der EXE überschreiben
- Jeder UI-Text als Key in **beiden** Dateien; nach Änderungen Key-Parität und „alle L.T-Keys vorhanden“ prüfen
- Aktionsnamen der Tastenkürzel: `HotkeyAction.Name` = Key, optional `key:arg` (→ `Label`)

## Struktur (`src/W2DTrayController.cs`, eine Datei)
- **VDSession**: interne Shell-COM-Schnittstellen roh über die vtable (keine ComImport-Interfaces, alles IntPtr).
  ImmersiveShell → IServiceProvider → IApplicationViewCollection (GetViewForHwnd = Slot 6) und
  IVirtualDesktopManagerInternal (IID je Windows-Version, Tabelle `Variants`; Slots 3–9 überall gleich,
  CreateDesktop 11 bei 24H2, sonst 10). Pro Aktion neue Sitzung (übersteht Explorer-Neustart).
  Desktop-Namen aus Registry `Explorer\VirtualDesktops\Desktops\{GUID}\Name`.
- **Zwei Varianten** (Andis Idee, 25.12.2026): Ziehen und Tastenkürzel je „mitwechseln“ und „hier bleiben“. Andi fand das danach „eher Expertenmodus“ → Standard ist der **einfache Modus** (eine Kombination = `DragFollow` bzw. `HK.<id>`, Schalter `FollowDrag`/`FollowKeys`), zwei Varianten per `DragExpert`/`KeysExpert`. Im einfachen Modus werden `.stay`-Kürzel nicht angemeldet
- **DragCombo**: Zieh-Tasten als Bitmaske (Strg 1, Alt 2, Umschalt 4, Win 8, rechte 16, mittlere 32, X1 64, X2 128), `Settings.DragFollow` (Standard Strg – Andi: „nur Strg funktioniert gut“) / `DragStay` (Strg + Alt). `TrayApp.OnPoll`: es zählt die gerade gedrückte Kombination (Strg → Strg+Alt → Strg wechselt hin und zurück; Andi 25.12.2026). Auswahl nur, solange die Kombination gedrückt ist (Andi: Variante A, 25.12.2026) – Loslassen blendet nach 150 ms Toleranz aus (gleichzeitiges Loslassen von Maus und Taste zählt als Ablegen), Esc unterdrückt bis zum Loslassen. `DragKeyBox` nimmt per 15-ms-Abfrage auf (Vereinigung bis alles losgelassen). `DragCombo.Conflict`: FancyZones (Prozess PowerToys.FancyZones), Sprachumschaltung, Win/Startmenü
- **Auswahl erscheint** (`Settings.PickerTrigger`, Andi 26.12.2026): `PollHold` (Standard, gerade gedrückte Kombination), `PollToggle` (Griff-Logik mit Vereinigung, nochmal = aus), `PollAuto` (ohne Taste; Bewegung vs. Größenänderung über GetWindowRect – maximierte Fenster gelten als Bewegung; erst nach 24 px Mausweg; Esc = für diesen Zug aus). `Settings.PickerSize` xs/s/m/l: xs = Leiste (`compact`: Kacheln 72×44 unbeschriftet, Schrift wie s = Faktor 0,8, kein Kopf, Fußzeile = Art bzw. Ziel), s = Faktor 0,8 nur Zahl ohne Namen, m/l = 1/1,25 mit Namen. App-Symbol im Farbfeld per DrawFit (nach Umrissen, wie Über-Fenster). Bei „immer“ ist die Mitwechseln-Taste in den Einstellungen ausgegraut
- **TrayApp**: WinEventHook EVENT_SYSTEM_MOVESIZESTART/END; während des Ziehens 15-ms-Timer prüft Auslösetaste
  (`Trigger`), Esc, Mauszeiger. Beim Loslassen über Kachel: 80 ms warten (Snap/FancyZones), WINDOWPLACEMENT vom
  Zieh-Beginn zurücksetzen, dann MoveViewToDesktop (+ optional SwitchDesktop).
- **PickerOverlay**: NativeWindow, Layered Window (UpdateLayeredWindow); Karten (Auswahl, Statusmeldung, Wechsel-Anzeige) voll deckend + `ClearTypeGridFit`, Textfelder auf ganzen Pixeln (Andi: Schrift unscharf), im Pro-Monitor-DPI-Thread-Kontext erzeugt
  und bedient (`Dpi.EnterPerMonitor`); Prozess selbst ist System-DPI (Menü).
- **Hotkeys/HotkeyAction**: frei belegbar, je Aktion `<id>` (mitwechseln) und `<id>.stay` (Code +100); Standard (Andi 25.12.2026): nur rechts/links – Strg+Umschalt bzw. Strg+Alt+Umschalt, Desktop 1–9 frei. Hinweis gegeben: Strg+Umschalt+←/→ blockiert wortweises Markieren; Registry `HK.<id>` = "mods:vk" (mods = MOD_ALT 1/CONTROL 2/SHIFT 4/WIN 8), "" = nicht belegt. Test: Kürzel bei vorderem Einstellungen-Fenster → `SettingsForm.HotkeyPressed` (grüner Haken), belegt → `HotkeyBox.Taken` (oranges „!“)
- **HotkeyBox** (aus AV, + Win über GetAsyncKeyState, Entf löscht); während der Aufnahme `RecordingChanged` → App meldet eigene Kürzel ab
- **SettingsForm** (Reiter Allgemein/Ziehen/Tastenkürzel/Meldungen), **AboutForm** + `Dialogs.Info` (Lizenz) wie AV
- **SwitchBanner**: große Anzeige bei Desktop-Wechsel, Position/Größe/Dauer wie Statusmeldung (`LayeredCard.Place`); Erkennung per 120-ms-Timer mit dauerhafter VDSession (`CurrentId`), bei Fehler neu verbinden
- **DragGhost**: Verkleinern-Effekt – PrintWindow(PW_RENDERFULLCONTENT)-Standbild (Ausschnitt DWMWA_EXTENDED_FRAME_BOUNDS), echtes Fenster per WS_EX_LAYERED + Alpha 0 unsichtbar, Standbild schrumpft (160 ms) am Mauszeiger; beim Ablegen erst nach MoveWindow wieder sichtbar (`DetachHidden`/`Reveal`). Fenster mit eigener Per-Pixel-Transparenz und Admin-Fenster werden nicht angefasst
- **Farben**: `Settings.Color` ("accent"/#RRGGBB) → `Palette.AppColor` (Meldungen, Auswahl, Banner) bzw. `AppColorUi`; Steuerelemente bleiben in der Windows-Akzentfarbe (wie AV). Farbiges Tray-Symbol: `ColorMath.Tint/GlossAt/Adapt` aus AV
- **HotkeyWindow**: RegisterHotKey je Aktion (Strg+Win+Umschalt+Zahl ist bei Windows „als Admin öffnen“,
  Win+Alt+Zahl = Sprungliste, Alt+Umschalt = Sprachumschaltung → bewusst vermieden)
- **Settings**: `HKCU\Software\W2DTrayController` (frühere Schlüssel `W2DController`, `DesktopWerfer` – `Settings.MigrateOldName` übernimmt Werte und Autostart), Autostart-Wert `W2DTrayController` unter `...\CurrentVersion\Run`
- **IconArt**: Tray-Symbol selbst gezeichnet (zwei gestaffelte Desktops + Pfeil), hell/dunkel nach Taskleiste

## Voreinstellungen (von Andi per Screenshots bestätigt, 25.12.2026)
- Allgemein: Sprache/Darstellung wie Windows, Farbe Akzentfarbe (eigene leer), Tray-Symbol schlicht, mit Windows starten an (beim ersten Start gesetzt)
- Ziehen: einfacher Modus, mitwechseln an, Strg, Auswahl Mitte, verkleinern „erst über einem Desktop“ und „sehr klein“ (170 px), Kachel „Neuer Desktop“ an
- Tastenkürzel: an, einfacher Modus, mitwechseln an, rechts/links Strg+Umschalt (Expertenspalte Strg+Alt+Umschalt), Desktop 1–9 frei
- Meldungen: Statusmeldung an, Mitte, klein, 2,0 s; Desktop-Wechsel an, Mitte, klein, 1,0 s

## Stand / offen
- 0.1.0 von Andi getestet: läuft, Strg + Umschalt kollidierte mit FancyZones
- 0.2.0: Optik wie AV; Andi: Schnellmenü „sehr gut“ → so lassen
- 0.3.0 von Andi getestet: Farbe unklar, Verkleinern flackert, Banner ohne Position/Größe → 0.4.0
- 0.4.0: zwei Varianten, freie Zieh-Tasten, Konflikt-Test, Farb-Vorschau, Banner-Einstellungen, Verkleinern überarbeitet – nicht auf Windows getestet
- 0.3.0: Einstellungen, freie Tastenkürzel, Sprachen, Farben, Desktop-Wechsel-Anzeige, Auswahl-Position, Verkleinern-Effekt, Über/Lizenz – unter Linux kompiliert, noch nicht auf Windows getestet
- Unsicher bis zum Test: Verkleinern-Effekt (PrintWindow während des Ziehens, Alpha auf fremdem Fenster), Erkennung des Desktop-Wechsels, IID/Slot-Tabelle für 23H2, CreateDesktop-Slot, Verhalten von SetWindowPlacement bei maximierten Fenstern
- **Name** (Andi, 26.12.2026): **Window2Desktop Tray Controller**, kurz **W2D Tray Controller** (`Program.Name` / `ShortName` / `Id`) – Familie mit AV Tray Controller; Open Source auf GitHub wie AV (Repo-Name `w2d-tray-controller`), keine Domain nötig. Kurz zuvor „WindowToDesktop Controller“. Vorher „Desktop-Werfer“; verworfen: DeskBeam, DeskDrop (belegt), Drop2Desk, Deskapult („checkt man nicht“), WinToDesk/Win2Desktop („Win“ = Windows, WinToUSB), Send2Desk, VirtualDesktop Controller (Begriff zu belegt), W2D allein (Autodesk-Format, Win2D). Marken (DPMA/EUIPO) nicht geprüft
- Ideen: Vorschaubilder der Desktops in den Kacheln, Programmsymbol (.ico), Installer
- 0.5.0 (26.12.2026): Linksklick-Desktop-Panel (wie Leiste „Sehr klein“, Rechtsklick schließt Desktop), Tray-Menü nur Schnelleinstellungen
  (Art der Auswahl, Expertenmodus, „Danach zum Ziel-Desktop wechseln“ ausgegraut im Expertenmodus, Tasten als eingerückte Legende),
  Meldungsgrößen XS/S/M/L, Positionsfeld 3 × 3 / am Mauszeiger, App-Symbol invers, Tray-Symbol gehintet auf allen Skalierungen
- **Offen für 27.12.2026 (Andi):**
  1. ~~Design der Meldungen~~ erledigt 27.12. (Andi: „alles rund“)
  2. ~~Expertenmodus im Rechtsklick-Menü~~ erledigt 27.12.: nur Hinweis „Expertenmodus“ in der Überschrift, umschalten nur in den Einstellungen
- Info-Fenster: Zeile „Interface: …“ (erkannte Desktop-Schnittstelle + Build) bleibt so (Andi 26.12.2026)
- Tray-Symbol-Schärfe (27.12.2026, nach vielen Runden): Fluent-Varianten 16/20 nur um ganze Faktoren bzw. „gehintet“
  (DrawHinted) skalieren; Umrisse 16-fach groß holen (AddGlyph); GDI+-Kantenglättung ist bei 16 px asymmetrisch –
  Tray-Hauptsymbol deshalb 8-fach zeichnen und selbst mitteln (IconArt.Supersampled). Andi: „jetzt ist es gut“
- **1.0.0** (27.12.2026): erstes öffentliches Release (Andi: „die App ist fertig“). GitHub: `xandi2072/w2d-tray-controller`,
  Push über Deploy-Key `~/.ssh/github_w2d_tray` (SSH-Alias `github-w2dtray`, Remote `origin`) – wie AV: Push auf `main` = Build,
  Tag `v*` = Release (EXE + Installer). Release v1.0.0 am 27.12.2026, v1.0.1 (Installer-Option Autostart) am 28.12.2026. Nächstes Tag nur nach Andis Okay. Programmsymbol `assets/app.ico` erzeugt das Programm selbst (`--write-icon`)
- **Offen (Andi 27.12.2026):** kleine Kurzanleitung/Hilfe – in einer eigenen Session gemeinsam für AV Tray Controller und W2D Tray Controller (gleicher Aufbau). Vorschlag aus der W2D-Session: eigenes Fenster im Stil des Info-Fensters, kurze Abschnitte mit den aktuell eingestellten Tasten, Button „Hilfe“ in den Einstellungen neben „Über …“, einmal nach dem ersten Start
- **xandi.org-Projektseite** (28.12.2026, lokal fertig, NICHT hochgeladen): `xampp/xandi/w2d-tray-controller(-de).html`, erzeugt von
  `_werkzeuge/projektseiten.php` (Eintrag `w2d-tray-controller`, Bilderstrecke kann jetzt Videos `video:<name>`). Strecke: Video
  `w2d-video-demo` (Ziehen + Panel/Menü, aus Andis Aufnahme 0:16–0:27 + 0:01–0:14, zugeschnitten 2000×1250 → 1600×1000),
  Standbilder w2d-01/03/04 (zugeschnitten 16:10), w2d-08 … 11, Statusmeldung w2d-06 am Ende (`_werkzeuge/w2d-bilder.php`; w2d-02/05/07 liegen noch im
  Ordner, werden nicht verwendet). Offen: Startseiten-Kachel (`_entwuerfe/w2d-startseite.html`, Hochformat-Bild fehlt), evtl.
  Standbilder 16:10 zuschneiden, Freisteller-Serie von Andi. Upload nur nach Andis Okay (geänderte AV-/Courtfinder-Seiten mit)
- **Screenshots/Freisteller** (28.12.2026): `_screenshots/Freisteller` (nicht im Repo) – 19 Motive je dunkel (ohne Zusatz) und hell
  (`-light`), freigestellt aus Weiß-/Schwarz-Paaren bei 225 % (hell: `Set Weiss NEU` + `Set Schwarz NEU2`, dunkel: `Set Weiss Dark Mode` +
  erste Hälfte von `Set Schwarz Dark Mode`). Alpha = 255 − (Weiß − Schwarz), Kartenflächen innen voll deckend, Menü-Versatz
  ausgeglichen. Auswahl davon auf 200 % verkleinert in `docs/screenshots` fürs README. xandi.org macht Andi in einer eigenen Session
- **1.1.0 veröffentlicht** (29.12.2026, Tag v1.1.0): Desktop-Panel bleibt beim Wechseln offen, Zahlen Panel/Leiste abgestimmt; Wechsel-Leiste anklickbar (bleibt unter der Maus sichtbar).
  Desktop-Wechsel mit Animation (Strg + Win + Pfeil nachgespielt, Tastatur-Mitleser, Umschalt/Alt umgemeldet) und das Anheften
  beim Mitwechseln (gegen kurzes Verschwinden des Fensters) wurden ausprobiert und am 29.12. auf Andis Wunsch zurückgerollt
  („wir verbasteln uns“) – Stand Code = Commit f0db63b. Ideen dazu: Animation nur, falls Windows eine Schnittstelle anbietet;
  Anheften (IVirtualDesktopPinnedApps PinView/UnpinView, Slots 6–8) danach ohne Animation wieder eingebaut (`FollowMove`), weil es nur auf Andis PC flackerte (Laptop nicht, alle Versionen gleich)
