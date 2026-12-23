#!/usr/bin/env python3
"""Eine Prüfdatei für alles: führt lokal dieselben Prüfungen aus wie die CI. Vor jedem Commit aufrufen.

Übernommen am 10.12.2026 als Gerüst aus Max against the world (tools/alles_pruefen.py). Dort war die CI
mehrmals rot, nur weil erzeugte Dateien veraltet waren; seit es diese eine Datei gibt, nicht mehr.

Regel für eigene Werkzeuge: Jedes Werkzeug, das Dateien erzeugt, kennt --pruefen (nur melden, ob die
erzeugte Datei veraltet ist, Rückgabe 1) und wird unten mit erzeugt=True eingetragen. Reine Prüfungen
stehen mit erzeugt=False. Fehlt ein Werkzeug (noch) im Projekt, wird es übersprungen.

Aufruf aus der Projekt-Wurzel:
  python tools/alles_pruefen.py             nur prüfen, Rückgabe 1 bei einem Fehler
  python tools/alles_pruefen.py --erzeugen  erzeugte Dateien vorher neu schreiben
"""
import os
import subprocess
import sys
from pathlib import Path

WURZEL = Path(__file__).resolve().parent.parent
PY = sys.executable

# (Werkzeug in tools/, erzeugt Dateien und kennt --pruefen, Zusatzargumente)
SCHRITTE = [
    ("lizenzen_beilegen.py", True, []),     # game/data/lizenzen.json für den Lizenzen-Reiter
    # Lippensync: werkzeuge/skripte/mund_kurve.py nach tools/ kopieren (die CI hat keine Spiele-Basis), dann
    # ("mund_kurve.py", True, ["<ogg-ordner>", "<ziel.json>"]),  # mit --pruefen: fehlende/übrige Kurven
    # ("gd_pruefen.py", False, ["--streng"]),  # GDScript-Stil (gdtoolkit), Muster in Max
    # ("godot_tests.py", False, []),        # Godot-Tests headless wie in der CI, Muster in Max
]


def main() -> int:
    erzeugen = "--erzeugen" in sys.argv
    umgebung = dict(os.environ, PYTHONIOENCODING="utf-8")
    fehler, gelaufen = [], 0
    for werkzeug, erzeugt, extra in SCHRITTE:
        if not (WURZEL / "tools" / werkzeug).exists():
            print(f"fehlt   {werkzeug} (übersprungen)")
            continue
        if erzeugen and erzeugt:
            subprocess.run([PY, f"tools/{werkzeug}"] + extra, cwd=WURZEL, env=umgebung, stdout=subprocess.DEVNULL)
        befehl = [PY, f"tools/{werkzeug}"] + (["--pruefen"] if erzeugt else []) + extra
        r = subprocess.run(befehl, cwd=WURZEL, env=umgebung, capture_output=True, text=True,
                           encoding="utf-8", errors="replace")
        gelaufen += 1
        print(f"{'ok' if r.returncode == 0 else 'FEHLER':7} {werkzeug}")
        if r.returncode != 0:
            fehler.append(werkzeug)
            print("\n".join((r.stdout + r.stderr).strip().splitlines()[-15:]))
    print(f"\n{len(fehler)} von {gelaufen} Prüfungen fehlgeschlagen" if fehler else "\nAlle Prüfungen bestanden")
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
