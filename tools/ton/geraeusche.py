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
        "bohrer": ([2, 1], -16), "grollen": ([3], -12), "knarren": ([1, 3, 4], -16), "griff": ([4], -11),
        "bohrertief": ([3], -16), "elster": ([1], -15), "muecke": ([3], -22), "donner": ([1], -9), "regen": ([2], -20), "wind": ([2], -16), "voegel": ([4], -14),
        "singen": ([2], -15), "ilseseufzer": ([3], -11), "ilsegebruell": ([2], -9), "ormseufzer": ([3], -11), "ormgebruell": ([1], -9)}
SCHLEIFEN = ("bohrer", "muecke", "regen", "singen")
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
    pegel = np.sqrt(np.convolve(ton ** 2, np.full(RATE // 20, 20 / RATE), "same"))
    if name.startswith(SCHLEIFEN):
        # Neuere Rohlinge blenden am Rand aus, das gehört nicht in die Schleife.
        laut = np.flatnonzero(pegel > np.median(pegel) * 0.4)
        return schleife(ton[laut[0]:laut[-1]])
    laut = np.flatnonzero(pegel > pegel.max() * 0.004)  # Stille am Ende weg
    return ton[:laut[-1]]


def schleife(ton: np.ndarray) -> np.ndarray:
    """Sucht im Bohrer die Stelle und Länge, bei der Ende und Anfang am besten zusammenpassen, und blendet die Naht kurz über."""
    blende = RATE // 10
    beste = (0.0, 0, 0)
    for start in range(0, RATE * 3 // 2, RATE // 20):
        kopf, rest = ton[start:start + blende], ton[start + 3 * RATE:]
        n = 1 << (len(rest) + blende).bit_length()
        treffer = np.fft.irfft(np.fft.rfft(rest, n) * np.conj(np.fft.rfft(kopf, n)), n)[:len(rest) - blende]
        summe = np.cumsum(np.r_[0, rest.astype(np.float64) ** 2])
        treffer = treffer / np.sqrt((summe[blende:len(rest)] - summe[:len(rest) - blende]) * float(kopf @ kopf) + 1e-9)
        i = int(treffer.argmax())
        beste = max(beste, (float(treffer[i]), start, 3 * RATE + i))
    guete, start, laenge = beste
    print(f"  Schleife ab {start / RATE:.2f} s, {laenge / RATE:.2f} s lang, Naht passt zu {guete:.2f}")
    w = np.linspace(0, 1, blende, dtype=np.float32)
    aus = ton[start:start + laenge].copy()
    aus[:blende] = aus[:blende] * w + ton[start + laenge:start + laenge + blende] * (1 - w)
    return aus


def main() -> None:
    ordner = Path(sys.argv[1])
    ZIEL.mkdir(parents=True, exist_ok=True)
    genommen = {}
    for name, (fassungen, ziel_db) in WAHL.items():
        for i, fassung in enumerate(fassungen, 1):
            quelle = ordner / f"{name}_{fassung}.flac"
            if not quelle.exists():  # Jeder Ordner enthält nur einen Teil der Geräusche.
                continue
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
