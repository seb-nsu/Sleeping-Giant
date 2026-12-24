#!/usr/bin/env python3
"""Macht aus den ACE-Step-Rohlingen die Musikschleifen des Spiels (game/assets/musik/*.ogg).

    py -3 tools/ton/musik.py <ordner mit rohlingen> [--nur-messen]

Je Schicht liegen dort mehrere Fassungen (<schicht>-<seed>.flac). Genommen wird die gleichmäßigste, weil die Schichten
unter Herz und Atem liegen. Feste Wahl: Eintrag in WAHL. Die Tiefen unter 150 Hz gehören dem Herzschlag und werden
weggefiltert, die Naht wird fünf Sekunden lang überblendet. Braucht numpy und ffmpeg.
"""
import re
import subprocess
import sys
from pathlib import Path

import numpy as np

RATE = 44100
NAHT = 5 * RATE
SCHICHTEN = {"tief": -27, "unruhig": -25, "traum": -25, "schwelle": -23, "werkstatt": -22}  # Lautheit in LUFS
WAHL: dict[str, str] = {}
ZIEL = Path(__file__).resolve().parents[2] / "game" / "assets" / "musik"


def lesen(pfad: Path) -> np.ndarray:
    roh = subprocess.run(["ffmpeg", "-v", "error", "-i", str(pfad), "-af", "highpass=f=150", "-ac", "2", "-ar", str(RATE),
                          "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(roh, dtype=np.float32).reshape(-1, 2)


def pegel(ton: np.ndarray) -> np.ndarray:
    """Lautheit je halbe Sekunde in dB."""
    n = RATE // 2
    stuecke = ton[: len(ton) // n * n].reshape(-1, n * 2)
    return 20 * np.log10(np.sqrt((stuecke ** 2).mean(axis=1)) + 1e-6)


def kern(ton: np.ndarray) -> np.ndarray:
    """Schneidet Einblendung und Ausklang ab: alles, was am Rand mehr als 9 dB unter der Mitte liegt."""
    p = pegel(ton)
    laut = np.flatnonzero(p > np.median(p) - 9)
    return ton[laut[0] * RATE // 2: (laut[-1] + 1) * RATE // 2]


def schleife(ton: np.ndarray) -> np.ndarray:
    w = np.linspace(0, 1, NAHT, dtype=np.float32)[:, None]
    aus = ton[:-NAHT].copy()
    aus[:NAHT] = aus[:NAHT] * np.sqrt(w) + ton[-NAHT:] * np.sqrt(1 - w)
    return aus


def schreiben(ton: np.ndarray, ziel: Path, lufs: float) -> None:
    eingang = ["ffmpeg", "-hide_banner", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", "-"]
    daten = ton.astype("<f4").tobytes()
    text = subprocess.run([*eingang, "-af", "loudnorm=print_format=json", "-f", "null", "-"], input=daten, capture_output=True).stderr
    ist = float(re.search(rb'"input_i" : "([-\d.]+)"', text).group(1))
    # Nur ein fester Faktor, kein Regler: So passen Anfang und Ende der Schleife weiter zusammen.
    subprocess.run([*eingang, "-af", f"volume={lufs - ist:.2f}dB,alimiter=limit=0.8:level=false", "-c:a", "libvorbis", "-q:a", "4", str(ziel)],
                   input=daten, capture_output=True, check=True)


def main() -> None:
    ordner = Path(sys.argv[1])
    ZIEL.mkdir(parents=True, exist_ok=True)
    for schicht, lufs in SCHICHTEN.items():
        fassungen = {}
        for pfad in sorted(ordner.glob(f"{schicht}-*.flac")):
            ton = kern(lesen(pfad))
            p = pegel(ton)
            fassungen[pfad.stem] = (float(p.std() + 0.5 * np.abs(np.diff(p)).max()), ton)
            print(f"{pfad.stem}: {len(ton) / RATE:.0f} s, Unruhe {fassungen[pfad.stem][0]:.1f}, leiseste Stelle {p.min() - np.median(p):.0f} dB")
        if not fassungen:
            continue
        name = WAHL.get(schicht) or min(fassungen, key=lambda f: fassungen[f][0])
        print(f"  -> {name}")
        if "--nur-messen" not in sys.argv:
            schreiben(schleife(fassungen[name][1]), ZIEL / f"{schicht}.ogg", lufs)


if __name__ == "__main__":
    main()
