#!/usr/bin/env python3
"""Macht aus den Stable-Audio-Rohlingen die Geräusche des Spiels (game/assets/geraeusche/*.ogg) und trägt sie ins KI-Protokoll ein.

    py -3 tools/ton/geraeusche.py <ordner mit rohlingen>

WAHL nennt je Geräusch die Fassungen (mehrere wechseln sich im Spiel ab) und die Lautheit der lautesten Zehntelsekunde
in dB, passend zu den berechneten Tönen in game/src/SynthAudio.cs. Braucht numpy und ffmpeg.
"""
import csv
import json
import subprocess
import sys
from pathlib import Path

import numpy as np

RATE = 44100
WURZEL = Path(__file__).resolve().parents[2]
ZIEL = WURZEL / "game" / "assets" / "geraeusche"
PROTOKOLL = WURZEL / "docs" / "ki-protokoll.csv"
WAHL = {"seufzer": ([1], -11), "muenze": ([1, 2, 4], -17), "hacke": ([1, 3, 4], -20), "einschlag": ([2, 4], -10), "gebruell": ([2], -9),
        "bohrer": ([2], -16), "grollen": ([3], -12), "knarren": ([1, 3, 4], -16), "griff": ([4], -11)}
# Ausschnitt je Rohling in Sekunden (von, bis). Bei der Hacke kam nach einer halben Sekunde ein zweiter Schlag.
SCHNITT = {"hacke_1": (0, 0.42), "hacke_3": (0, 0.42), "hacke_4": (0, 0.42), "knarren_1": (0.12, 0.72), "knarren_3": (0.48, 1.08), "knarren_4": (0.10, 0.72),
           "griff_4": (0.96, 1.49)}


def schneiden(name: str, ton: np.ndarray) -> np.ndarray:
    if name in SCHNITT:
        von, bis = (int(s * RATE) for s in SCHNITT[name])
        ton = ton[von:bis].copy()
        auf, ab = RATE // 500, len(ton) * 2 // 5
        ton[:auf] *= np.linspace(0, 1, auf, dtype=np.float32)
        ton[-ab:] *= np.linspace(1, 0, ab, dtype=np.float32) ** 2
    if name.startswith("grollen"):  # Schwillt an, bis der Körper zuckt.
        ton = ton * np.minimum(1, np.arange(len(ton)) / (0.85 * len(ton))).astype(np.float32)
        ton[-RATE // 10:] *= np.linspace(1, 0, RATE // 10, dtype=np.float32)
    return schleife(ton) if name.startswith("bohrer") else ton


def schleife(ton: np.ndarray) -> np.ndarray:
    """Kürzt den Bohrer auf ganze Hübe und blendet die Naht über. Gesucht ist die Länge, bei der Ende und Anfang am besten zusammenpassen."""
    blende = RATE * 3 // 10
    kopf = ton[:blende]
    def passt(n: int) -> float:
        ende = ton[n:n + blende]
        return float(kopf @ ende / np.sqrt((kopf @ kopf) * (ende @ ende) + 1e-9))
    laenge = max(range(RATE * 3, len(ton) - blende, 8), key=passt)
    laenge = max(range(laenge - 8, min(laenge + 9, len(ton) - blende)), key=passt)
    print(f"  Schleife {laenge / RATE:.2f} s, Naht passt zu {passt(laenge):.2f}")
    w = np.linspace(0, 1, blende, dtype=np.float32)
    aus = ton[:laenge].copy()
    # Bei gleichen Wellen genügt eine gerade Blende, bei fremden bleibt nur so die Lautheit gleich.
    form = (lambda x: x) if passt(laenge) > 0.5 else np.sqrt
    aus[:blende] = kopf * form(w) + ton[laenge:laenge + blende] * form(1 - w)
    return aus


def main() -> None:
    ordner = Path(sys.argv[1])
    ZIEL.mkdir(parents=True, exist_ok=True)
    genommen = {}
    for name, (fassungen, ziel_db) in WAHL.items():
        for i, fassung in enumerate(fassungen, 1):
            quelle = ordner / f"{name}_{fassung}.flac"
            roh = subprocess.run(["ffmpeg", "-v", "error", "-i", str(quelle), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
                                 capture_output=True, check=True).stdout
            ton = schneiden(quelle.stem, np.frombuffer(roh, dtype=np.float32))
            fenster = np.convolve(ton ** 2, np.full(RATE // 10, 10 / RATE), "same")
            faktor = 10 ** (ziel_db / 20) / np.sqrt(fenster.max())
            datei = ZIEL / f"{name}_{i}.ogg"
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                            "-af", "alimiter=limit=0.9:level=false", "-c:a", "libvorbis", "-q:a", "4", str(datei)],
                           input=(ton * faktor).astype("<f4").tobytes(), check=True)
            genommen[quelle.stem] = datei.relative_to(WURZEL).as_posix()
            print(f"{quelle.stem} -> {datei.name}, {len(ton) / RATE:.1f} s")

    protokollieren(ordner, genommen)


def protokollieren(ordner: Path, genommen: dict[str, str]) -> None:
    """Eine Zeile je Rohling. Wer schon drinsteht, bekommt nur seinen neuen Stand."""
    with PROTOKOLL.open(encoding="utf-8", newline="") as f:
        zeilen = list(csv.reader(f, delimiter=";"))
    bekannt = {z[2]: z for z in zeilen}
    for info in sorted(ordner.glob("*_?.json")):
        d = json.loads(info.read_text(encoding="utf-8"))
        prompt = f"{d['text']} | Seed {d['seed']}, Fassung {d['fassung']}"
        if prompt not in bekannt:
            bekannt[prompt] = [d["datum"][:16].replace("T", " "), "Stable Audio 3 Small SFX (lokal, ComfyUI)", prompt, "", "", "", "0", "", "", ""]
            zeilen.append(bekannt[prompt])
        datei = genommen.get(info.stem)
        zeile = bekannt[prompt]
        zeile[4] = datei or f"assets/sleeping-giant/generiert/stable-audio/{ordner.name}/{info.stem}.flac"
        zeile[5], zeile[8] = ("ok", "Schnitt, Lautheit (tools/ton/geraeusche.py)") if datei else ("verworfen", "")
    with PROTOKOLL.open("w", encoding="utf-8", newline="") as f:
        csv.writer(f, delimiter=";", lineterminator="\n").writerows(zeilen)


if __name__ == "__main__":
    main()
