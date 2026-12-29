#!/usr/bin/env python3
"""Prüft die Tests: baut absichtlich Fehler in die Spielregeln ein und sieht nach, ob ein Test sie bemerkt.

    py -3 tools/mutanten.py                alle Fehler aus tools/mutanten.json, je Fehler nur der zuständige Test
    py -3 tools/mutanten.py --nur bonus    nur Fehler, deren Name so beginnt
    py -3 tools/mutanten.py --alle-tests   je Fehler alle Tests, zeigt auch, welche sonst noch anschlagen

Jeder Fehler ist eine Ersetzung im Quelltext und entsteht in einer Kopie außerhalb des Repos. Hier wird nichts geändert, also gibt es auch
nichts zurückzunehmen. Zuerst müssen alle zuständigen Tests ohne Fehler grün sein. Danach zählt ein Fehler nur dann als bemerkt, wenn sein Test
wirklich rot wird. Baut die Kopie nicht oder findet sich die Stelle nicht genau einmal, ist das ein Fehler der Tabelle. Rückgabe 0 nur, wenn
jeder Fehler bemerkt wurde.

Gedanke nach tools/mutants aus https://github.com/cranebeaker/coop-anything (MIT, Commit 0d47b39), hier neu geschrieben: Dort stehen die
Fehler hinter einem Schalter im Code, hier bleibt der Code des Spiels davon frei.
"""
from __future__ import annotations

import argparse
import json
import re
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

WURZEL = Path(__file__).resolve().parent.parent
ORDNER = ("core", "giant-core", "tests", "game/data")


def kopie(ziel: Path) -> None:
    for ordner in ORDNER:
        shutil.copytree(WURZEL / ordner, ziel / ordner, ignore=shutil.ignore_patterns("bin", "obj", "TestResults"))
    shutil.copy(WURZEL / "Directory.Build.props", ziel)


def testen(ziel: Path, tests: list[str]) -> tuple[str, set[str], str]:
    """(gruen, rot oder kaputt), Namen der roten Tests, Ausgabe. Ohne Tests laufen alle."""
    rot, text, gelaufen = set(), "", 0
    for projekt in ("GiantCore.Tests", "SleepingGiant.Core.Tests"):
        pfad = ziel / "tests" / projekt
        if tests and not any(f" {t}(" in datei.read_text(encoding="utf-8") for datei in pfad.glob("*.cs") for t in tests):
            continue
        gebaut = subprocess.run(["dotnet", "build", str(pfad), "-v", "q", "--nologo", "-nodeReuse:false"], capture_output=True, text=True, encoding="utf-8", errors="replace")
        if gebaut.returncode:
            return "kaputt", rot, gebaut.stdout
        befehl = ["dotnet", "test", str(pfad), "--no-build", "--nologo", "--logger", "trx;LogFileName=lauf.trx"]
        if tests:
            befehl += ["--filter", "|".join(f"FullyQualifiedName~.{t}" for t in tests)]
        lauf = subprocess.run(befehl, capture_output=True, text=True, encoding="utf-8", errors="replace")
        text += lauf.stdout
        bericht = pfad / "TestResults" / "lauf.trx"
        if bericht.exists():
            faelle = re.findall(r'<UnitTestResult [^>]*?testName="([^"]+)"[^>]*?outcome="(\w+)"', bericht.read_text(encoding="utf-8"))
            gelaufen += len(faelle)
            rot |= {re.sub(r"\(.*", "", name).split(".")[-1] for name, ergebnis in faelle if ergebnis == "Failed"}
            bericht.unlink()
        elif lauf.returncode:
            return "kaputt", rot, text
    return ("rot" if rot else "gruen" if gelaufen else "kaputt"), rot, text or "kein Test gelaufen"


def pruefen(mutant: dict, alle: bool) -> tuple[bool, str]:
    with tempfile.TemporaryDirectory(prefix="mutant-") as ordner:
        ziel = Path(ordner)
        kopie(ziel)
        datei = ziel / mutant["datei"]
        text = datei.read_text(encoding="utf-8")
        if text.count(mutant["suche"]) != 1:
            return False, f"TABELLE  Stelle {text.count(mutant['suche'])}-mal gefunden"
        datei.write_text(text.replace(mutant["suche"], mutant["fehler"]), encoding="utf-8", newline="\n")
        stand, rot, ausgabe = testen(ziel, [] if alle else [mutant["test"]])
    if stand == "kaputt":
        return False, "TABELLE  baut oder startet nicht: " + next((z.strip() for z in ausgabe.splitlines() if "error" in z), ausgabe[-200:])
    if mutant["test"] in rot:
        return True, "bemerkt  " + (", ".join(sorted(rot)) if alle else mutant["test"])
    return False, "UEBERSEHEN" + (f", rot nur: {', '.join(sorted(rot))}" if rot else "")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--nur", default="")
    ap.add_argument("--alle-tests", action="store_true")
    ap.add_argument("--parallel", type=int, default=4)
    a = ap.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    mutanten = [m for m in json.loads((WURZEL / "tools" / "mutanten.json").read_text(encoding="utf-8")) if m["name"].startswith(a.nur)]
    if not mutanten:
        sys.exit("kein Fehler mit diesem Namen")

    with tempfile.TemporaryDirectory(prefix="mutant-") as ordner:
        kopie(Path(ordner))
        stand, rot, ausgabe = testen(Path(ordner), [] if a.alle_tests else sorted({m["test"] for m in mutanten}))
    if stand != "gruen":
        print(ausgabe[-3000:])
        sys.exit(f"Schon ohne eingebaute Fehler nicht grün: {stand} {', '.join(sorted(rot))}")

    schlecht = 0
    with ThreadPoolExecutor(a.parallel) as pool:
        for m, (ok, text) in zip(mutanten, pool.map(lambda m: pruefen(m, a.alle_tests), mutanten)):
            print(f"{'ok    ' if ok else 'FEHLER'} {m['name']:28} {text}", flush=True)
            schlecht += not ok
    print(f"{len(mutanten) - schlecht} von {len(mutanten)} Fehlern bemerkt")
    return 1 if schlecht else 0


if __name__ == "__main__":
    sys.exit(main())
