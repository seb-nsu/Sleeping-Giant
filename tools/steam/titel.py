#!/usr/bin/env python3
"""Setzt den Titel auf die Motive aus tools/steam/kapsel.py. Der Titel ist noch offen (E-01), deshalb ist er ein Argument.

    py -3 tools/steam/titel.py <ordner mit motiven> <zielordner> "ONE|MORE|CART"

Der senkrechte Strich trennt Zeilen. Dazu entsteht library_logo.png mit durchsichtigem Grund.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

SCHRIFT = Path(__file__).resolve().parents[2] / "game" / "assets" / "schriften" / "nunito-black.ttf"
OBEN, MITTE, UNTEN, KANTE = (255, 240, 160), (247, 197, 60), (201, 122, 24), (28, 14, 10)
# Name: Feld für den Titel als Anteil des Bilds (links, oben, rechts, unten), Zeilen zusammenziehen
FELDER = {
    "main_capsule": ((0.035, 0.07, 0.42, 0.74), False),
    "header_capsule": ((0.03, 0.06, 0.42, 0.74), False),
    "small_capsule": ((0.02, 0.05, 0.60, 0.95), False),
    "vertical_capsule": ((0.05, 0.80, 0.95, 0.98), True),
    "library_capsule": ((0.05, 0.79, 0.95, 0.96), True),
}


def schriftzug(zeilen, breit, hoch):
    """Goldener Schriftzug mit dunkler Kontur, so groß wie das Feld erlaubt."""
    gross = 400
    f = ImageFont.truetype(str(SCHRIFT), gross)
    rand = gross // 9
    masse = [f.getbbox(z, stroke_width=rand) for z in zeilen]
    abstand = int(gross * 0.80)
    b, h = max(m[2] - m[0] for m in masse), abstand * (len(zeilen) - 1) + int(gross * 0.74) + 2 * rand + gross // 14
    kontur, fuellung = Image.new("L", (b, h)), Image.new("L", (b, h))
    farbe = np.zeros((h, b, 3), float)
    kappe = -f.getbbox("H", anchor="ls")[1]
    for i, (z, m) in enumerate(zip(zeilen, masse)):
        x, grund = (b - (m[2] - m[0])) // 2 - m[0], rand + kappe + i * abstand
        for tief in range(0, gross // 14, 4):
            ImageDraw.Draw(kontur).text((x, grund + tief), z, 255, f, anchor="ls", stroke_width=rand)
        ImageDraw.Draw(fuellung).text((x, grund), z, 255, f, anchor="ls")
        t = np.clip((np.arange(h) - (grund - kappe)) / kappe, 0, 1)[:, None]
        verlauf = np.where(t < 0.5, np.array(OBEN) + (np.array(MITTE) - OBEN) * t * 2, np.array(MITTE) + (np.array(UNTEN) - MITTE) * (t * 2 - 1))
        von, bis = max(0, grund - kappe - rand // 2), min(h, grund + rand)
        farbe[von:bis] = verlauf[von:bis, None, :]
    bild = Image.new("RGBA", (b, h), (*KANTE, 0))
    bild.putalpha(kontur)
    bild.paste(Image.fromarray(farbe.astype(np.uint8)), (0, 0), fuellung)
    mal = min(breit / b, hoch / h)
    return bild.resize((round(b * mal), round(h * mal)), Image.LANCZOS)


def main():
    quelle, ziel, zeilen = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3].split("|")
    ziel.mkdir(parents=True, exist_ok=True)
    for name, ((l, o, r, u), breit) in FELDER.items():
        bild = Image.open(quelle / f"{name}.png").convert("RGBA")
        b, h = bild.size
        feld = (round((r - l) * b), round((u - o) * h))
        # Im Hochformat ist wenig Höhe da: alles in eine Zeile oder auf zwei verteilt, je nachdem, was größer wird.
        wahl = [[" ".join(zeilen)], [" ".join(zeilen[:-1]), zeilen[-1]]] if breit and len(zeilen) > 1 else [zeilen]
        zug = max((schriftzug(z, *feld) for z in wahl), key=lambda s: s.size[1] / len(wahl[0]) if len(wahl) == 1 else s.size[0] * s.size[1])
        ort = (round(l * b + (feld[0] - zug.width) / 2), round(o * h + (feld[1] - zug.height) / 2))
        schatten = Image.new("RGBA", bild.size)
        schatten.paste((8, 8, 20, 170), ort, zug.getchannel("A"))
        bild.alpha_composite(schatten.filter(ImageFilter.GaussianBlur(h / 45)))
        bild.alpha_composite(zug, ort)
        bild.convert("RGB").save(ziel / f"{name}.png", optimize=True)
    Image.open(ziel / "header_capsule.png").save(ziel / "library_header.png", optimize=True)
    zug = schriftzug(zeilen, 1280, 720)
    zug.save(ziel / "library_logo.png", optimize=True)


main()
