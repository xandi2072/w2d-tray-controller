"""Erzeugt assets/FluentIcons.ttf – einen Auszug aus "Fluent UI System Icons" (Microsoft, MIT-Lizenz)
mit genau den Symbolen, die Window2Desktop Tray Controller braucht (übernommen aus AV Tray Controller), und gibt die Codepunkt-Tabelle für
FluentIcons.Table in src/W2DTrayController.cs aus.

Benötigt: Python 3 und fontTools (pip install fonttools).
Aufruf:   python tools/make_icon_font.py
Neue Symbole: Namen unten in NAMES (Umriss) bzw. FILLED (ausgefüllt, Tabellenname mit "_filled") ergänzen,
Skript laufen lassen, Tabelle in den Code übernehmen.
Namen nachschlagen: https://github.com/microsoft/fluentui-system-icons (Ordner assets/)
"""
import json, os, re, urllib.request
from fontTools import subset
from fontTools.ttLib import TTFont

BASE = "https://raw.githubusercontent.com/microsoft/fluentui-system-icons/main/fonts/"
NAMES = ["checkmark", "arrow_flow_square_multiple", "slide_multiple_arrow_right", "panel_right_contract", "panel_left_contract", "square", "dismiss", "settings"]   # dismiss: (früher) Desktop schließen; settings: Zahnrad im Desktop-Panel (27.12.2026)
FILLED = ["important", "square", "caret_right", "caret_left"]   # caret: Pfeiltasten als Dreieck (27.12.2026);   # Hinweis-Symbol ausgefüllt (Andi, 23.12.2026); gefüllter Rahmen für die Desktop-Nummer (26.12.2026)
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "assets", "FluentIcons.ttf")
TMP = os.path.join(HERE, "_fluent")


def fetch(name):
    os.makedirs(TMP, exist_ok=True)
    path = os.path.join(TMP, name)
    if not os.path.exists(path):
        urllib.request.urlretrieve(BASE + name, path)
    return path


def sizes(style, names):
    codes = json.load(open(fetch("FluentSystemIcons-%s.json" % style.capitalize()), encoding="utf-8"))
    out = {}
    for n in names:
        for key, cp in codes.items():
            m = re.fullmatch(r"ic_fluent_%s_(\d+)_%s" % (n, style), key)
            if m and int(m.group(1)) <= 48:
                out.setdefault(n, {})[int(m.group(1))] = cp
    return out


def part(style, table):
    opts = subset.Options()
    opts.layout_features = []
    opts.name_IDs = ["*"]
    opts.notdef_outline = True
    font = subset.load_font(fetch("FluentSystemIcons-%s.ttf" % style.capitalize()), opts)
    sub = subset.Subsetter(opts)
    sub.populate(unicodes=sorted({cp for t in table.values() for cp in t.values()}))
    sub.subset(font)
    path = os.path.join(TMP, "part-%s.ttf" % style)
    subset.save_font(font, path, opts)
    return path


regular = sizes("regular", NAMES)
filled = sizes("filled", FILLED)
# ausgefüllte Glyphen in den Regular-Auszug kopieren (gleiches Raster 500/545; Codepunkte überschneiden sich nicht).
# Bewusst nicht fontTools.merge: das berechnet die Umrissgrenzen neu, lässt aber die Vorbreiten (lsb) stehen –
# dann rutschen unter Windows alle Symbole nach links. Daher Glyphen unverändert übernehmen, nichts neu berechnen.
assert not ({cp for t in regular.values() for cp in t.values()} & {cp for t in filled.values() for cp in t.values()})
merged = TTFont(part("regular", regular), recalcBBoxes=False, recalcTimestamp=False)
src = TTFont(part("filled", filled), recalcBBoxes=False)
order = merged.getGlyphOrder()
for cp, gname in src.getBestCmap().items():
    new = "filled_" + gname
    order.append(new)
    merged["glyf"].glyphs[new] = src["glyf"][gname]
    merged["hmtx"].metrics[new] = src["hmtx"].metrics[gname]
    for t in merged["cmap"].tables:
        if t.isUnicode() and (cp <= 0xFFFF or t.format in (12, 13)):   # Format 4 kann nur 16 Bit
            t.cmap[cp] = new
merged.setGlyphOrder(order)
merged["glyf"].glyphOrder = order
merged["maxp"].numGlyphs = len(order)
merged.save(OUT)
table = dict(regular)
for n, t in filled.items():
    table[n + "_filled"] = t
print("geschrieben:", os.path.normpath(OUT), os.path.getsize(OUT), "Bytes")
print("Tabelle für FluentIcons.Table:")
for n in NAMES + [f + "_filled" for f in FILLED]:
    t = table[n]
    print('    "%s:%s",' % (n, ",".join("%d=%X" % (s, t[s]) for s in sorted(t))))
