#!/usr/bin/env python3
# Kopie aus der Spiele-Basis (werkzeuge/pruefen) vom 29.12.2026, hier ergänzt: --aufloesung, --gpu-index und --zusatz.
"""Leistungsmessung über mehrere Fälle (Level, Biome, Gegnerzahlen) mit einer Vergleichstabelle.

    python leistung.py --projekt PFAD --faelle strand,hafen,vulkan [--sekunden 20] [--csv leistung.csv]
    python leistung.py --projekt PFAD --faelle strand --vergleich alt.csv
    python leistung.py --projekt PFAD --faelle strand --effekte alle        # oder ssao,glow,schatten

Startet je Fall das Spiel mit Fenster und „-- --spieltest=leistung --fall=… --csv=… --sekunden=…“ (Baustein
Testing/Leistungsmessung.cs). Das Spiel stellt den Fall selbst her. Headless wird nichts gezeichnet, darum immer mit
Fenster und ohne VSync. Es zählt die Messung auf dem Zielrechner; Software-Grafik (Cloud, CI) taugt nur für Zahlen
wie Zeichenaufrufe und für Vergleiche auf derselben Maschine.

gpu_ms ist die Zeit der Grafikkarte für ein Bild, zeichnen_cpu_ms die Vorbereitung auf der CPU. Liegt gpu_ms nahe an
bild_ms, bremst die Grafikkarte, sonst Spiellogik oder Zeichenaufrufe.

--effekte misst jeden Fall danach je Effekt noch einmal ohne ihn und zeigt, wie viel Zeit der Grafikkarte er kostet.
Die Namen stehen in Leistungsmessung.EffektNamen, dazu kommen eigene des Spiels. Zum Schluss läuft der Fall noch einmal
mit allem: Der Abstand zum ersten Durchgang ist die Schwankung, kleinere Ersparnisse sagen nichts. Einzelne Kosten
lassen sich nicht einfach zusammenzählen (ein Projektor etwa braucht den Schatten seines Lichts).

--vergleich hält eine frühere Tabelle daneben und meldet jeden Wert, der um mehr als --grenze Prozent gestiegen ist
(bei Spalten mit „fps“ im Namen: gefallen ist). Dann ist der Exit-Code 1.
"""
from __future__ import annotations

import argparse
import csv
import sys
from datetime import datetime
from pathlib import Path

from spieltests import godot_finden, starten, urteil


def lesen(pfad: Path) -> tuple[list[str], list[dict[str, str]]]:
    with pfad.open(encoding="utf-8-sig", newline="") as f:
        kopf = f.readline()
        f.seek(0)
        leser = csv.DictReader(f, delimiter=";" if ";" in kopf else ",")
        zeilen = list(leser)
        return list(leser.fieldnames or []), zeilen


def zahl(text: str | None) -> float | None:
    try:
        return float((text or "").replace(",", "."))
    except ValueError:
        return None


def effekte_zeigen(zeilen: list[dict[str, str]]) -> None:
    """Je Fall, was die Grafikkarte ohne den Effekt spart."""
    gpu = {z["fall"]: zahl(z.get("gpu_ms")) for z in zeilen}
    for fall in [f for f in gpu if f"{f}-ende" in gpu]:
        basis, ende = gpu[fall], gpu[f"{fall}-ende"]
        if not basis or ende is None:
            print(f"{fall}: keine Zeit der Grafikkarte gemessen")
            continue
        schwankung = abs(ende - basis)
        print(f"{fall}: Grafikkarte {basis:.3f} ms, Schwankung {schwankung:.3f} ms")
        anfang = f"{fall}-ohne-"
        ersparnis = {f[len(anfang):]: (basis + ende) / 2 - w for f, w in gpu.items() if f.startswith(anfang) and w is not None}
        for name, ms in sorted(ersparnis.items(), key=lambda e: -e[1]):
            hinweis = "" if abs(ms) > schwankung else "  (innerhalb der Schwankung)"
            print(f"  {name:14} {ms:7.3f} ms  {ms / basis * 100:5.1f} %{hinweis}")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--projekt", type=Path, default=Path("."))
    ap.add_argument("--godot")
    ap.add_argument("--faelle", required=True, help="Namen, mit Komma getrennt")
    ap.add_argument("--sekunden", type=float, default=20)
    ap.add_argument("--effekte", help="alle oder Namen mit Komma: je Effekt ein Durchgang ohne ihn")
    ap.add_argument("--aufloesung", help="Fenstergröße, z. B. 1920x1080; ohne Angabe die aus project.godot")
    ap.add_argument("--gpu-index", type=int, help="Grafikkarte, wenn der Rechner mehrere hat; welche es war, steht in der Ausgabe")
    ap.add_argument("--zusatz", action="append", default=[], help="weiterer Schalter für das Spiel, z. B. --zusatz=--stimmung=alle")
    ap.add_argument("--csv", type=Path, default=Path(f"leistung-{datetime.now():%Y-%m-%d_%H%M}.csv"))
    ap.add_argument("--vergleich", type=Path)
    ap.add_argument("--grenze", type=float, default=10, help="erlaubte Verschlechterung in Prozent")
    a = ap.parse_args()
    if a.csv.exists():
        sys.exit(f"{a.csv} gibt es schon, bitte anderen Namen wählen")
    godot = godot_finden(a.godot)
    fehler = 0
    for fall in a.faelle.split(","):
        schalter = ["--spieltest=leistung", f"--fall={fall}", f"--csv={a.csv.resolve()}", f"--sekunden={a.sekunden:g}", *a.zusatz]
        zeit = a.sekunden + 120
        if a.effekte:
            schalter.append(f"--effekte={a.effekte}")
            # höchstens 13 eingebaute und einige eigene Effekte, dazu Anfang, Ende und je Durchgang 2 s Anlauf
            durchgaenge = 20 if "alle" in a.effekte.split(",") else len(a.effekte.split(",")) + 2
            zeit = (a.sekunden + 2) * durchgaenge + 120
        engine = ["--disable-vsync"]
        if a.aufloesung:
            engine += ["--resolution", a.aufloesung]
        if a.gpu_index is not None:
            engine += ["--gpu-index", str(a.gpu_index)]
        code, aus = starten(godot, a.projekt, schalter, True, zeit, tuple(engine))
        print(next((z.strip() for z in aus.splitlines() if "Using Device" in z), "Grafikkarte unbekannt"), a.aufloesung or "")
        grund = urteil("leistung", code, aus)
        print(f"{'FEHLER' if grund else 'ok    '} {fall}  {grund}", flush=True)
        fehler += bool(grund)
    if not a.csv.exists():
        return 1
    kopf, zeilen = lesen(a.csv)
    breite = {k: max(len(k), *(len(z[k] or "") for z in zeilen)) for k in kopf}
    for z in [dict(zip(kopf, kopf)), *zeilen]:
        print("  ".join((z[k] or "").rjust(breite[k]) for k in kopf))
    if a.effekte:
        effekte_zeigen(zeilen)
    print(f"Tabelle: {a.csv}")
    if a.vergleich:
        _, alt = lesen(a.vergleich)
        schluessel = next((k for k in kopf if k.lower() == "fall"), kopf[0])
        frueher = {z[schluessel]: z for z in alt}
        schlechter = 0
        for z in zeilen:
            for k in kopf:
                neu, war = zahl(z[k]), zahl(frueher.get(z[schluessel], {}).get(k))
                if k == schluessel or neu is None or not war:
                    continue
                p = (neu / war - 1) * 100 * (-1 if "fps" in k.lower() else 1)
                if p > a.grenze:
                    schlechter += 1
                    print(f"SCHLECHTER {z[schluessel]} {k}: {war:g} auf {neu:g}")
        if not schlechter:
            print(f"Kein Wert um mehr als {a.grenze:g} % schlechter als in {a.vergleich}")
        fehler += schlechter
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
