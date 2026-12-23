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
WAHL = {"seufzer": ([1], -11), "muenze": ([1, 2, 4], -17), "hacke": ([2, 1, 4], -20), "einschlag": ([2, 4], -10), "gebruell": ([2], -9),
        "bohrer": ([2], -16)}


def main() -> None:
    ordner = Path(sys.argv[1])
    ZIEL.mkdir(parents=True, exist_ok=True)
    genommen = {}
    for name, (fassungen, ziel_db) in WAHL.items():
        for i, fassung in enumerate(fassungen, 1):
            quelle = ordner / f"{name}_{fassung}.flac"
            roh = subprocess.run(["ffmpeg", "-v", "error", "-i", str(quelle), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
                                 capture_output=True, check=True).stdout
            ton = np.frombuffer(roh, dtype=np.float32)
            fenster = np.convolve(ton ** 2, np.full(RATE // 10, 10 / RATE), "same")
            faktor = 10 ** (ziel_db / 20) / np.sqrt(fenster.max())
            datei = ZIEL / f"{name}_{i}.ogg"
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                            "-af", "alimiter=limit=0.9:level=false", "-c:a", "libvorbis", "-q:a", "4", str(datei)],
                           input=(ton * faktor).astype("<f4").tobytes(), check=True)
            genommen[quelle.stem] = datei.relative_to(WURZEL).as_posix()
            print(f"{quelle.stem} -> {datei.name}, {len(ton) / RATE:.1f} s")

    alt = PROTOKOLL.read_text(encoding="utf-8")
    with PROTOKOLL.open("a", encoding="utf-8", newline="") as f:
        zeilen = csv.writer(f, delimiter=";", lineterminator="\n")
        for info in sorted(ordner.glob("*_?.json")):
            d = json.loads(info.read_text(encoding="utf-8"))
            datei = genommen.get(info.stem)
            ort = datei or f"assets/sleeping-giant/generiert/stable-audio/{ordner.name}/{info.stem}.flac"
            if ort not in alt:
                zeilen.writerow([d["datum"][:16].replace("T", " "), "Stable Audio 3 Small SFX (lokal, ComfyUI)", f"{d['text']} | Seed {d['seed']}, Fassung {d['fassung']}",
                                 "", ort, "ok" if datei else "verworfen", 0, "", "Lautheit (tools/ton/geraeusche.py)" if datei else "", ""])


if __name__ == "__main__":
    main()
