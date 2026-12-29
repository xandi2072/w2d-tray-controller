# Changelog

## 1.1.0 – 29.12.2026
- Desktop-Panel bleibt beim Wechseln offen (an derselben Stelle, auf dem neuen Desktop); die Meldung beim Desktop-Wechsel entfällt dann
- Verschieben und wechseln ohne kurzes Verschwinden des Fensters: es wird für den Wechsel an alle Desktops angeheftet und danach auf dem Ziel-Desktop abgelegt
- Meldung beim Desktop-Wechsel als Leiste: Desktops anklickbar – Klick wechselt dorthin; solange die Maus über der Leiste ist, bleibt sie sichtbar, die Fläche unter der Maus wird hervorgehoben

## 1.0.1 – 28.12.2026
- Installer mit Option „Mit Windows starten“ (wie beim AV Tray Controller). Ohne Installer schaltet das Programm den Autostart beim ersten Start weiterhin selbst ein

## 1.0.0 – 27.12.2026 (erstes öffentliches Release)
- Tastenkürzel: Schalter „Nach „hier bleiben“ Fokus beim verschobenen Fenster lassen“ (Standard an) – die Kürzel rechnen vom Desktop des Fensters aus, es lässt sich so weiter schieben oder zurückholen; aus = oberstes Fenster hier wird aktiv. Nach dem Ziehen mit „hier bleiben“ wird immer das oberste Fenster hier aktiv
- Meldung beim Desktop-Wechsel: Optionen „Namen des Desktops anzeigen“ und „Alle Desktops als Leiste zeigen“
- Desktop-Panel: „+“ legt einen neuen Desktop an, man bleibt aber auf dem aktuellen (Panel bleibt offen) – wie die Taskansicht
- Reiter „Meldungen“ heißt jetzt „Benachrichtigungen“ („Notifications“)
- Statusmeldung: S/M/L wie AV Tray Controller, XS kleiner; Symbol zeigt die Richtung ([→|] nach rechts, [|←] nach links verschoben)
- Meldung beim Desktop-Wechsel in allen Größen: oben Desktop-Fläche (App-Farbe, Zahl, Strich), darunter Name
- Desktop-Panel: Zahnrad rechts unten öffnet die Einstellungen
- Meldungen in vier Größen: XS / S (Einzeiler, bei beiden Meldungen gleich), M / L (Statusmeldung größerer Einzeiler, Meldung beim Desktop-Wechsel großer Zweizeiler); bisherige Einstellungen werden übernommen
- Hauptsymbol: Pfeil 1 Rasterpixel nach links
- Linksklick aufs Tray-Symbol öffnet ein Desktop-Panel: Klick auf eine Kachel wechselt den Desktop, „+“ legt einen neuen an, Rechtsklick auf eine Kachel schließt den Desktop (Fenster wandern zum Nachbarn); Rechtsklick öffnet das Menü
- Tray-Menü nur noch mit Schnelleinstellungen: Art der Desktop-Auswahl (gedrückt halten / antippen / immer beim Ziehen) mit Taste, „Danach zum Ziel-Desktop wechseln“, Tastenkürzel an/aus mit → / ←, Meldungen; „Neuer Desktop“, „Tastenkürzel bearbeiten“, „Mit Windows starten“ und „Über …“ nur noch in den Einstellungen
- Einheitliche Begriffe: „zum Ziel-Desktop wechseln“ / „hier bleiben“ statt „mitwechseln“; „Meldung beim Desktop-Wechsel“; Beschreibung im Info-Fenster ohne feste Taste
- Position der Desktop-Auswahl: 3 × 3-Feld wie bei den Meldungen oder „Am Mauszeiger“ mit Abstand (nah / mittel / weit / sehr weit); bisherige Einstellung wird übernommen
- Desktop-Auswahl: Ziel-Kacheln (auch „Neuer Desktop“) mit Rahmen in der App-Farbe und leichter Füllung; aktueller Desktop vertieft grau, Strich in der App-Farbe
- „Sehr klein (Leiste)“: mehr Rand, größere Kacheln, Desktop-Nummer in der Kachel
- Tray-Nummer: neuer Satz „Bildschirm mit Nummer (invers)“ (ausgefüllt, Zahl ausgestanzt)
- Tray-Symbol bei kleinen Größen ungestreckt aus der passenden Fluent-Variante, auf ganzen Pixeln (scharfe 1-px-Linien)
- Einstellungen „Ziehen“ in drei Blöcken (Desktop-Auswahl / Tasten beim Ziehen / Fenster beim Ziehen), Abstände auf allen Reitern einheitlich
- Desktop-Auswahl in „Sehr klein (Leiste)“: schmale Leiste, unbeschriftete Kacheln, eine Textzeile (Art bzw. Ziel)
- „Immer beim Ziehen“: Taste für „mitwechseln“ ausgegraut (nicht nötig), „hier bleiben“ bleibt aktiv
- Desktop-Nummer im Tray mit zwei Symbolsätzen: Satz 1 „Bildschirm“ (Rahmen mit Querstrich, Zahl darin), Satz 2 „Flächen mit Nachbarn“ (bisherige Form) – Auswahl in den Einstellungen
- Desktop-Auswahl: Kachel des aktuellen Desktops ist kein Ziel mehr (gedämpft, Loslassen darüber = normales Ablegen statt Zurückspringen)
- Schärfere Schrift in Desktop-Auswahl, Statusmeldung und Wechsel-Anzeige (ClearType auf voll deckender Karte)
- Neuer Name: **Window2Desktop Tray Controller**, kurz **W2D Tray Controller** (vorher „Desktop-Werfer“) – EXE `W2DTrayController.exe`,
  Registry `HKCU\Software\W2DTrayController`; Einstellungen und Autostart werden beim ersten Start übernommen
- Desktop-Nummer im Tray zeigt Nachbarn: Rahmen mit Nummer, links/rechts ragt der Rand eines weiteren Rahmens hinein, wenn es dort einen Desktop gibt („[ 1 ] [“, „] [ 2 ] [“, „] [ 3 ]“); alle gefüllt, die Zahl im mittleren ausgestanzt

## 0.4.1 – 25.12.2026
- „Desktop-Auswahl erscheint“: solange die Taste gedrückt ist / Taste antippen (umschalten) / immer beim Ziehen (ohne Taste, erst wenn das Fenster wirklich bewegt wird, nicht beim Größe-Ändern)
- Größe der Desktop-Auswahl einstellbar (klein / mittel / groß)
- Option: Tray-Symbol zeigt die Nummer des aktuellen Desktops (Bildschirm mit Zahl); Tooltip nennt den aktuellen Desktop
- Tray-Symbol und Logo nach den tatsächlichen Umrissen skaliert (Tray füllt die Fläche, Logo ~2/3 der Kachel); Tray-Menü mit 12 px Abstand zu Taskleiste und Rand
- Neues Symbol „zwei Desktops mit Pfeil“ (Fluent panel_right_contract, „Pfeil in Fenster“) in Meldungen, Desktop-Auswahl, Programmsymbol und Tray
- Standard-Tastenkürzel: Strg + Umschalt + →/← (mitwechseln), Strg + Alt + Umschalt + →/← (hier bleiben), Desktop 1–9 frei
- Einfacher Modus als Standard (eine Kombination + Schalter „mitwechseln“), zwei Varianten als „für Fortgeschrittene“ – getrennt für Ziehen und Tastenkürzel
- Jedes Aufnahme-Feld mit ✕ zum Löschen; unten neben „Schließen“ ein Zurücksetzen-Button je Reiter (Darstellung / Ziehen / Tastenkürzel / Meldungen; Sprache und Autostart bleiben)
- Desktop-Auswahl nur, solange die Taste gedrückt ist: Maus über einem Desktop loslassen = ablegen, Taste zuerst loslassen = Auswahl weg, normal weiterziehen (150 ms Toleranz)
- Reihenfolge: „Nach rechts“ vor „Nach links“; Vorschau-Buttons entfernt (Änderung bzw. erneuter Klick zeigt die Vorschau); mehr Abstand an der Trennlinie bei Meldungen

## 0.4.0 – 25.12.2026
- Ziehen und Tastenkürzel je in zwei Varianten: „verschieben und mitwechseln“ und „verschieben, hier bleiben“ (ersetzt den Schalter „mitwechseln“); Standard Ziehen Strg / Strg + Alt, Kürzel Strg + Win + Alt / zusätzlich Umschalt
- Tasten beim Ziehen frei aufnehmbar (Strg, Alt, Umschalt, Win, rechte/mittlere Maustaste, Maustaste 4/5 – auch kombiniert); bei offener Auswahl wechselt die andere Kombination die Art, die Überschrift zeigt sie
- Konflikte in den Einstellungen: Tastenkürzel zeigen ein oranges „!“, wenn Windows oder ein anderes Programm sie belegt; Kürzel im Einstellungen-Fenster drücken = grüner Haken (Test); Zieh-Tasten warnen vor FancyZones, Sprachumschaltung, Startmenü
- Farbe: Vorschau, wofür sie gilt (Tray-Symbol, Desktop-Auswahl, Meldungen, Desktop-Wechsel); „Start“ nach unten
- Desktop-Wechsel-Anzeige mit Position, Größe und Dauer (wie Statusmeldungen), beide mit „Vorschau“
- Verkleinern: kein Flackern mehr (Reihenfolge der Fenster nur alle 300 ms statt jeden Takt, Standbild vorab verkleinert, kurzes Einblenden statt Schrumpfen aus voller Größe, über der Auswahl halbdurchsichtig, kein Hin und Her zwischen den Kacheln)
- Schnellmenü: zeigt beide Zieh-Tasten, „Tastenkürzel bearbeiten …“, Schalter „Desktop-Wechsel anzeigen“

## 0.3.0 – 25.12.2026
- Eigenes Einstellungen-Fenster wie im AV Tray Controller (Reiter Allgemein · Ziehen · Tastenkürzel · Meldungen)
- Alle Tastenkürzel frei belegbar (Aufnahme-Feld, auch mit Win; Entf löscht; Hinweis „belegt“); doppelte Belegung wird bei der anderen Aktion entfernt
- Sprachauswahl (Deutsch/Englisch, „Wie Windows“); weitere Sprachen als lang\<code>.lang neben der EXE
- Farbeinstellungen wie AV: Darstellung (Wie Windows/Hell/Dunkel), Symbolstil (schlicht/farbig/Glanz), Farbe (Akzentfarbe oder eigene)
- Große Anzeige bei jedem Desktop-Wechsel (Nummer, Name, Punkte), abschaltbar, Dauer einstellbar
- Position der Desktop-Auswahl: oben, Mitte, unten oder am Mauszeiger (mit Vorschau)
- Fenster beim Ziehen verkleinern (Standbild schrumpft am Mauszeiger): aus / sobald die Auswahl erscheint / erst über einem Desktop
- Statusmeldungen: Position (3×3), Größe und Dauer wie im AV Tray Controller
- Weitere Zieh-Tasten: Alt, mittlere Maustaste
- „Über“-Fenster mit Lizenzanzeige; Schnellmenü bleibt, mit „Einstellungen …“ und „Über“

## 0.2.0 – 25.12.2026
- Optik wie AV Tray Controller: Menü im Windows-11-Stil mit Schaltern, Auswahl mit Akzentstrich und Überschriften;
  Statuskarten statt Windows-Sprechblasen; „So geht’s“-Fenster wie „Über“ im AV Tray Controller; silbernes Programmsymbol
- Tray-Symbol aus der Windows-Symbolschrift („Aktive Anwendungen“/Task View)
- Desktop-Auswahl im Stil der Statuskarte, Kacheln wie im AV-Panel; bleibt vor FancyZones-Zonen
- Taste beim Ziehen jetzt standardmäßig **Strg** (Strg + Umschalt beißt sich mit FancyZones)
- Meldung „Auf Desktop N verschoben“, wenn man nicht mitwechselt (abschaltbar)

## 0.1.0 – 25.12.2026
- Erster Wurf: Fenster beim Ziehen per Taste auf einen anderen Desktop werfen, Tastenkürzel Strg + Win + Alt + ←/→/1–9
