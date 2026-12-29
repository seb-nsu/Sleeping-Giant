#!/usr/bin/env python3
# Kopie aus der Spiele-Basis (werkzeuge/pruefen) vom 29.12.2026, unverändert bis auf diese Zeile.
"""Spieltests eines Godot-Projekts ohne Aufsicht laufen lassen.

    python spieltests.py --projekt PFAD                 # alle eingetragenen Tests, ohne Fenster
    python spieltests.py --projekt PFAD menue netz      # nur diese
    python spieltests.py --projekt PFAD --fenster bild  # mit echtem Bild (unter Linux über xvfb-run)

Das Spiel trägt seine Tests mit Spieltest.Register ein (werkzeuge/bausteine/dotnet, Testing/Spieltest.cs) und
antwortet auf diese Schalter hinter „--“:
    --spieltest-liste    gibt „SPIELTESTS name1 name2 …“ aus
    --spieltest=name     endet mit „SPIELTEST name OK“ oder „SPIELTEST name FEHLER: …“
Ein GDScript-Spiel kann dieselben zwei Schalter selbst auswerten. Ein Test gilt nur dann als bestanden, wenn die
OK-Zeile kam, der Exit-Code 0 ist und im Protokoll kein SCRIPT ERROR und keine unbehandelte Ausnahme steht.

Godot: --godot, sonst die Umgebungsvariablen SPIEL_GODOT und GODOT_BIN, sonst „godot“ im Suchpfad.
C#-Projekte vorher bauen (dotnet build) und jedes Projekt einmal importieren (--import).
"""
from __future__ import annotations

import argparse
import os
import re
import shutil
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

FEHLERZEILE = re.compile(r"SCRIPT ERROR|Unhandled exception|System\.\w*Exception:")


def godot_finden(angabe: str | None) -> str:
    for kandidat in (angabe, os.environ.get("SPIEL_GODOT"), os.environ.get("GODOT_BIN"), "godot"):
        if kandidat and (gefunden := shutil.which(kandidat)):
            return gefunden
    sys.exit("Godot nicht gefunden: --godot angeben oder SPIEL_GODOT setzen")


def starten(godot: str, projekt: Path, schalter: list[str], fenster: bool, zeit: float,
            godot_schalter: tuple[str, ...] = ()) -> tuple[int | None, str]:
    """(Exit-Code oder None bei Zeitüberschreitung, Ausgabe)."""
    befehl = [godot, "--path", str(projekt), *godot_schalter]
    if not fenster:
        befehl.insert(1, "--headless")
    elif sys.platform.startswith("linux") and not os.environ.get("DISPLAY"):
        if not shutil.which("xvfb-run"):
            sys.exit("Kein Bildschirm und kein xvfb-run: Tests mit Bild gehen hier nicht")
        befehl = ["xvfb-run", "-a", "-s", "-screen 0 1920x1080x24", *befehl, "--rendering-driver", "opengl3"]
    # Eigene Prozessgruppe, damit beim Abbruch auch Godot hinter xvfb-run endet
    p = subprocess.Popen(befehl + ["--", *schalter], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                         text=True, encoding="utf-8", errors="replace", start_new_session=os.name != "nt")
    try:
        aus, _ = p.communicate(timeout=zeit)
        return p.returncode, aus
    except subprocess.TimeoutExpired:
        if os.name == "nt":
            p.kill()
        else:
            import signal
            os.killpg(p.pid, signal.SIGKILL)
        aus, _ = p.communicate()
        return None, aus or ""


def urteil(name: str, code: int | None, aus: str) -> str:
    """Leerer Text = bestanden, sonst der Grund."""
    if code is None:
        return "Zeitüberschreitung"
    zeile = next((z for z in aus.splitlines() if z.startswith(f"SPIELTEST {name} ")), "")
    if "FEHLER" in zeile:
        return zeile.split("FEHLER", 1)[1].lstrip(": ") or "Fehler ohne Text"
    if not zeile.startswith(f"SPIELTEST {name} OK"):
        return f"keine Ergebniszeile (Exit-Code {code})"
    if code != 0:
        return f"Exit-Code {code}"
    if treffer := next((z for z in aus.splitlines() if FEHLERZEILE.search(z)), None):
        return treffer.strip()
    return ""


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("namen", nargs="*", help="Tests; ohne Angabe alle aus --spieltest-liste")
    ap.add_argument("--projekt", type=Path, default=Path("."), help="Ordner mit project.godot")
    ap.add_argument("--godot")
    ap.add_argument("--zeit", type=float, default=180, help="Sekunden je Test")
    ap.add_argument("--fenster", action="store_true", help="mit Bild statt headless")
    ap.add_argument("--parallel", type=int, default=1,
                    help="gleichzeitige Läufe; nur für Tests, die sich user:// und Ports nicht teilen")
    ap.add_argument("--protokolle", type=Path, help="Ordner für die Ausgabe jedes Laufs")
    a = ap.parse_args()
    if not (a.projekt / "project.godot").is_file():
        sys.exit(f"{a.projekt}: keine project.godot")
    godot = godot_finden(a.godot)

    namen = a.namen
    if not namen:
        code, aus = starten(godot, a.projekt, ["--spieltest-liste"], False, 60)
        zeile = next((z for z in aus.splitlines() if z.startswith("SPIELTESTS")), None)
        if zeile is None:
            sys.exit(f"Das Projekt beantwortet --spieltest-liste nicht (Exit-Code {code}):\n{aus[-2000:]}")
        namen = zeile.split()[1:]
        if not namen:
            sys.exit("Keine Tests eingetragen")
    if a.protokolle:
        a.protokolle.mkdir(parents=True, exist_ok=True)

    def lauf(name: str) -> tuple[str, str, float, str]:
        start = time.monotonic()
        code, aus = starten(godot, a.projekt, [f"--spieltest={name}"], a.fenster, a.zeit)
        if a.protokolle:
            (a.protokolle / f"{name}.log").write_text(aus, encoding="utf-8")
        return name, urteil(name, code, aus), time.monotonic() - start, aus

    fehler = 0
    with ThreadPoolExecutor(max(1, a.parallel)) as pool:
        for name, grund, dauer, aus in pool.map(lauf, namen):
            print(f"{'FEHLER' if grund else 'ok    '} {name:24} {dauer:6.1f} s  {grund}", flush=True)
            if grund:
                fehler += 1
                if not a.protokolle:
                    print("       | " + "\n       | ".join(aus.splitlines()[-15:]))
    print(f"{len(namen)} Tests, {fehler} Fehler")
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
