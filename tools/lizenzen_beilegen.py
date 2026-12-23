#!/usr/bin/env python3
"""Lizenztexte neben einen fertigen Build legen und für einen Lizenzen-Reiter im Spiel bereitstellen.

Übernommen am 10.12.2026 aus Max against the world (tools/lizenzen_beilegen.py, Codex-Review 05.12.2026).
Godot (MIT), Schriften (SIL OFL) und Addons, die im Export stecken, verlangen, dass ihr Lizenztext mit dem
Spiel weitergegeben wird. Entwicklungs-Addons (GdUnit4, Aseprite Wizard, godot-ai) sind nicht im Export und
gehören nicht in die Liste.

Was beigelegt wird, steht in licenses/liste.csv (Spalten datei;wofuer). Für jede neue Schrift oder jedes
Laufzeit-Addon den Lizenztext nach licenses/ legen und eine Zeile ergänzen; KI-Werkzeuge mit Hinweispflicht
ebenso (z. B. ki-werkzeuge.txt).

Aufruf aus der Projekt-Wurzel:
  python tools/lizenzen_beilegen.py build/web [build/windows ...]   Ordner „lizenzen“ in jeden Build
  python tools/lizenzen_beilegen.py                                 game/data/lizenzen.json fürs Spiel schreiben
  python tools/lizenzen_beilegen.py --pruefen                       nur melden, ob game/data/lizenzen.json veraltet ist
game/data/lizenzen.json ist erzeugt, nie von Hand bearbeiten. Im Spiel: JSON laden, „teile“ (name, text) anzeigen.
"""
import csv
import json
import re
import shutil
import sys
from pathlib import Path

WURZEL = Path(__file__).resolve().parent.parent
QUELLE = WURZEL / "licenses"
LISTE = QUELLE / "liste.csv"
IM_SPIEL_JSON = WURZEL / "game" / "data" / "lizenzen.json"


def spielname() -> str:
    m = re.search(r'^config/name="([^"]*)"', (WURZEL / "game" / "project.godot").read_text(encoding="utf-8"), re.M)
    return m.group(1) if m else WURZEL.name


def liste() -> dict:
    with LISTE.open(encoding="utf-8-sig") as f:
        return {z["datei"].strip(): z["wofuer"].strip() for z in csv.DictReader(f, delimiter=";") if z.get("datei")}


def beilegen(ziel: Path, teile: dict) -> None:
    ordner = ziel / "lizenzen"
    ordner.mkdir(parents=True, exist_ok=True)
    zeilen = [f"{spielname()} – Lizenzen der mitgelieferten Fremdteile", ""]
    for datei, wofuer in teile.items():
        shutil.copy2(QUELLE / datei, ordner / datei)
        zeilen.append(f"{datei}: {wofuer}")
    (ordner / "LIESMICH.txt").write_text("\n".join(zeilen) + "\n", encoding="utf-8")


def spiel_daten(teile: dict) -> str:
    return json.dumps({"teile": [
        {"datei": d, "name": w, "text": (QUELLE / d).read_text(encoding="utf-8").replace("\r\n", "\n").strip()}
        for d, w in teile.items()]}, ensure_ascii=False, indent=1) + "\n"


def main() -> int:
    if not LISTE.exists():
        print("licenses/liste.csv fehlt")
        return 1
    teile = liste()
    fehlt = [d for d in teile if not (QUELLE / d).exists()]
    if fehlt:
        print("Lizenztext fehlt in licenses/: " + ", ".join(fehlt))
        return 1
    ordner = [a for a in sys.argv[1:] if not a.startswith("--")]
    if ordner:
        for arg in ordner:
            beilegen(Path(arg), teile)
            print(f"Lizenzen beigelegt: {arg}/lizenzen")
        return 0
    inhalt = spiel_daten(teile)
    alt = IM_SPIEL_JSON.read_text(encoding="utf-8") if IM_SPIEL_JSON.exists() else ""
    if "--pruefen" in sys.argv:
        if alt != inhalt:
            print("game/data/lizenzen.json veraltet: python tools/lizenzen_beilegen.py")
            return 1
        return 0
    if alt != inhalt:
        IM_SPIEL_JSON.parent.mkdir(parents=True, exist_ok=True)
        IM_SPIEL_JSON.write_text(inhalt, encoding="utf-8", newline="\n")
    print(f"geschrieben: {IM_SPIEL_JSON.relative_to(WURZEL)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
