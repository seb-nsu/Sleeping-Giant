#!/usr/bin/env python3
"""Malt Holztafeln, Knöpfe, Schilder und Regler der Oberfläche in den Farben der Modelle. Eigener Code, keine KI-Bilder.

    py -3 tools/oberflaeche/rahmen.py

Schreibt game/assets/oberflaeche/*.png. Die meisten Bilder werden im Spiel als Rahmen gestreckt: Der Rand (siehe game/src/Style.cs)
bleibt stehen, die Mitte wird gekachelt. Deshalb wiederholt sich das Holz in der Mitte nahtlos.
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

WURZEL = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(WURZEL / "tools" / "modelle"))
from brom import BAYER, REIHEN, rauschen, zufall

ZIEL = WURZEL / "game" / "assets" / "oberflaeche"
MITTE = 48  # Breite und Höhe des gekachelten Teils


class Tafel:
    """Kleine Leinwand: je Bildpunkt Farbreihe, Helligkeit und Deckkraft."""

    def __init__(self, h, b, reihe="holz", hell=0.5, alpha=255):
        self.h, self.b = h, b
        self.reihe = np.full((h, b), reihe, object)
        self.hell = np.full((h, b), float(hell))
        self.alpha = np.full((h, b), alpha)
        self.y, self.x = np.indices((h, b))
        self.rand = np.minimum.reduce([self.x, self.y, b - 1 - self.x, h - 1 - self.y])

    def setze(self, wo, reihe, hell):
        self.reihe[wo] = reihe
        self.hell = np.where(wo, hell, self.hell)
        return self

    def ecken(self, r=2):
        """Schneidet die Ecken stufig ab und zieht einen dunklen Umriss."""
        dx, dy = np.minimum(self.x, self.b - 1 - self.x), np.minimum(self.y, self.h - 1 - self.y)
        weg = dx + dy < r
        self.alpha[weg] = 0
        return self.setze((self.rand == 0) | (dx + dy == r), "leder", 0.0)

    def bild(self, name, mal=2):
        s = np.clip(np.clip(self.hell, 0, 0.999) * 6 + BAYER[self.y % 4, self.x % 4] * 0.5 + 0.25, 0, 6).astype(int)
        aus = np.zeros((self.h, self.b, 4), np.uint8)
        for r in set(self.reihe.ravel()):
            wo = self.reihe == r
            aus[wo, :3] = REIHEN[r][s[wo]]
        aus[..., 3] = self.alpha
        Image.fromarray(aus).resize((self.b * mal, self.h * mal), Image.NEAREST).save(ZIEL / f"{name}.png", optimize=True)


def maserung(t, x0, brett=12, zug=1.0):
    """Holz längs, alle MITTE Punkte nahtlos."""
    w = (t.x - x0) / MITTE * 2 * math.pi
    zeile = np.floor((t.y - x0) / brett)
    r = MITTE / (2 * math.pi) * 0.06
    p = np.stack([r * np.cos(w) + zeile * 7.7, r * np.sin(w), (t.y - x0) % MITTE * 0.55], -1)
    return zug * (0.30 * (rauschen(p, 1.0) - 0.5) + 0.22 * (rauschen(p * (2.2, 2.2, 1.7), 1.0) - 0.5)), zeile


def bretter(t, rand, basis, brett=12, zug=1.0, fuge=0.24):
    m, zeile = maserung(t, rand, brett, zug)
    ton = 0.14 * (zufall(np.stack([zeile % (MITTE / brett), zeile * 0 + 4, zeile * 0], -1)) - 0.5)
    lage = (t.y - rand) % brett
    hell = basis + m + ton
    hell = np.where(lage == 0, hell - fuge, np.where(lage == 1, hell + 0.10, hell))
    return hell


def nagel(t, x, y, reihe="messing"):
    t.setze((abs(t.x - x) + abs(t.y - y) <= 1), reihe, 0.45)
    t.setze((t.x == x) & (t.y == y), reihe, 0.95)


def beschlag(t, lang=9, dick=5, reihe="messing"):
    """Winkel aus Messing an allen Ecken."""
    dx, dy = np.minimum(t.x, t.b - 1 - t.x), np.minimum(t.y, t.h - 1 - t.y)
    wo = ((dx < lang) & (dy < dick) | (dy < lang) & (dx < dick)) & (dx + dy >= 2)
    oben = t.y < t.h / 2
    rand = wo & ((dx == 0) | (dy == 0) | (dx + dy == 2) | (dx == lang - 1) | (dy == lang - 1) | ((dx == dick - 1) & (dy >= dick - 1)) | ((dy == dick - 1) & (dx >= dick - 1)))
    t.setze(wo, reihe, np.where(oben, 0.72, 0.52) + 0.12 * (zufall(np.stack([t.x, t.y, t.x * 0], -1)) - 0.5))
    t.setze(wo & (np.minimum(dx, dy) == 1), reihe, np.where(oben, 0.95, 0.66))
    t.setze(rand, "leder", 0.0)
    for x in (3, t.b - 4):
        for y in (3, t.h - 4):
            t.setze((abs(t.x - x) + abs(t.y - y) <= 0), "leder", 0.2)


def tafel(name, basis=0.27, balken=0.55, alpha=255):
    """Große Holztafel: Balkenrahmen, dunkle Bretter, Messingecken. Rand 12."""
    n = MITTE + 24
    t = Tafel(n, n, alpha=alpha)
    t.setze(t.rand >= 0, "holz", bretter(t, 12, basis, 12, 0.42, 0.16))
    # Schlagschatten des Balkens
    for tiefe, dunkel in ((5, 0.22), (6, 0.13), (7, 0.06)):
        t.hell = np.where((t.rand == tiefe) & (t.y < n / 2 + n), t.hell - dunkel, t.hell)
    m, _ = maserung(t, 12, 48)
    quer = np.minimum(t.x, t.b - 1 - t.x) < 5
    m2 = np.where(quer, m.T, m)
    licht = np.where(t.rand == 1, 0.20, np.where(t.rand == 4, -0.24, 0.0))
    t.setze(t.rand < 5, "holz", balken + m2 + licht + np.where(t.y > n - 6, -0.12, 0))
    t.ecken()
    beschlag(t)
    t.bild(name)


def knopf(name, reihe, basis, dy=0, kante="messing", hell_kante=0.6, zug=0.6, gross=False):
    """Knopf mit Kante unten. dy schiebt die Platte nach unten, wenn er gedrückt ist. Rand 6, unten 9."""
    h, b = 15 + 24, MITTE + 12
    t = Tafel(h, b)
    fuss = 4 - dy
    t.setze(t.y >= 0, "leder", 0.12)
    platte = (t.y >= dy) & (t.y < h - fuss)
    ab = np.minimum.reduce([t.x, t.y - dy, b - 1 - t.x, h - fuss - 1 - t.y])
    m, _ = maserung(t, 6, 48, zug)
    t.setze(platte, reihe, basis + m * (1 if reihe in ("holz", "leder") else 0.6) + 0.10 * (1 - (t.y - dy) / (h - fuss) * 2))
    t.setze(platte & (ab == 1), kante, hell_kante + np.where(t.y - dy < 4, 0.22, np.where(t.y > h - fuss - 4, -0.18, 0)))
    t.setze(platte & (ab == 2), reihe, basis - 0.20)
    t.setze(platte & (ab == 0), "leder", 0.0)
    if fuss:
        t.setze(t.y >= h - fuss, reihe, basis - 0.30)
    if dy:
        t.alpha[t.y < dy] = 0
    dx, oben, unten = np.minimum(t.x, b - 1 - t.x), t.y - dy, h - 1 - t.y
    t.alpha[(dx + np.minimum(oben, unten) < 2)] = 0
    t.setze((t.alpha > 0) & ((dx == 0) | (oben == 0) | (unten == 0) | (dx + np.minimum(oben, unten) == 2)), "leder", 0.0)
    t.bild(name)


def feld(name, reihe, basis, rahmen, rahmen_hell, innen=0.0):
    """Fach für ein Symbol. Rand 6."""
    n = 40
    t = Tafel(n, n)
    mitte = np.hypot(t.x - n / 2 + 0.5, t.y - n / 2 + 0.5) / (n / 2)
    t.setze(t.rand >= 0, reihe, basis - 0.20 * mitte + 0.10 * (rauschen(np.stack([t.x, t.y, t.x * 0], -1), 0.5) - 0.5) + innen * np.clip(1 - mitte, 0, 1))
    t.setze(t.rand < 4, rahmen, rahmen_hell + np.where((t.y < 4) | (t.x < 4), 0.12, -0.10))
    t.setze(t.rand == 3, "leder", 0.05)
    t.ecken()
    t.bild(name)


def schild(name, links, reihe="holz", basis=0.50, kante=0.60):
    """Wegweiser mit Spitze. Höhe 26 Punkte, gestreckt wird nur die Mitte."""
    h, b = 28, 76
    t = Tafel(h, b)
    spitz = 11
    m, _ = maserung(t, 12, 48)
    t.setze(t.x >= 0, reihe, basis + m * 0.9 + 0.10 * (1 - t.y / h * 2))
    halb = (h - 1) / 2
    schnitt = np.abs(t.y - halb) / halb * spitz
    ab = np.minimum.reduce([t.x - schnitt, t.y * 1.0, h - 1.0 - t.y, b - 1.0 - t.x])
    t.setze((ab < 3) & (ab >= 1), "messing" if reihe != "holz" else "holz", kante + np.where(t.y < h / 2, 0.15, -0.12))
    t.setze((ab < 4) & (ab >= 3), reihe, basis - 0.22)
    t.setze(ab < 1, "leder", 0.0)
    t.alpha[ab < 0] = 0
    nagel(t, b - 7, 6)
    nagel(t, b - 7, h - 7)
    if not links:
        for a in ("reihe", "hell", "alpha"):
            setattr(t, a, getattr(t, a)[:, ::-1])
    t.bild(name)


def pergament(name):
    """Zettel mit ausgefransten Rändern. Rand 8."""
    n = MITTE + 16
    t = Tafel(n, n, "wolle", 0.8)
    p = np.stack([np.cos(t.x / MITTE * 2 * math.pi) * 2, np.sin(t.x / MITTE * 2 * math.pi) * 2 + t.y * 0.05, t.y * 0.12], -1)
    t.hell = 0.80 + 0.12 * (rauschen(p, 1.0) - 0.5) - 0.22 * np.clip(1 - t.rand / 5, 0, 1)
    t.ecken(3)
    t.setze((t.rand == 0) & (t.alpha > 0), "holz", 0.2)
    t.bild(name)


def leiste(name, h, reihe, basis, b=24):
    """Schmaler Balken für Regler und Fortschritt. Rand 3."""
    t = Tafel(h, b)
    t.setze(t.rand >= 0, reihe, basis + 0.22 * (0.5 - t.y / h))
    t.setze(t.rand == 1, reihe, basis + np.where(t.y < h / 2, 0.16, -0.14))
    t.ecken(1)
    t.bild(name)


def rund(name, d, reihe, basis, glanz=True, mal=2):
    """Knauf, Mond oder Sonne."""
    t = Tafel(d, d)
    dx, dy = t.x - (d - 1) / 2, t.y - (d - 1) / 2
    r = np.hypot(dx, dy) / (d / 2)
    t.setze(r < 2, reihe, basis - 0.28 * (dx + dy) / d * (1.6 if glanz else 0.6))
    t.alpha[r > 1.02] = 0
    t.setze((r <= 1.02) & (r > 1.02 - 2.2 / d), "leder", 0.0)
    if name == "mond":
        for x, y, k in ((-2, -2, 1.6), (2, 1, 2.0), (-1, 3, 1.1)):
            t.setze(np.hypot(dx - x, dy - y) < k, reihe, basis - 0.22)
    t.bild(name, mal)


def sonne():
    """Aufgehende Sonne hinter einem Hügel, Ziel der Nachtleiste."""
    n = 18
    t = Tafel(n, n)
    dx, dy = t.x - (n - 1) / 2, t.y - 10.5
    r, w = np.hypot(dx, dy), np.arctan2(dy, dx)
    strahl = (np.cos(w * 8) > 0.35) & (r < 8.8) & (r > 6)
    da = (r < 5) | strahl
    t.alpha[:] = 0
    t.alpha[da & (t.y < 13)] = 255
    t.setze(r < 5, "gold", 0.78)
    t.setze(strahl, "gold", 0.55)
    boden = (t.y >= 12) & (t.y <= 14)
    t.alpha[boden] = 255
    t.setze(boden, "moos", 0.55 - 0.15 * (t.y - 12))
    t.bild("sonne")


def verlauf():
    """Himmel der Nachtleiste: von tiefer Nacht zum Morgenrot, mit Sternen."""
    b, h = 200, 9
    farben = np.array([(20, 24, 52), (30, 38, 82), (58, 56, 108), (128, 78, 104), (214, 122, 82), (250, 196, 104)], float)
    t = np.linspace(0, len(farben) - 1, b)
    aus = np.zeros((h, b, 3))
    for y in range(h):
        q = t + (BAYER[y % 4, np.arange(b) % 4] - 0.5) * 0.35
        q = np.round(np.clip(q, 0, len(farben) - 1) * 4) / 4
        i = np.minimum(q.astype(int), len(farben) - 2)
        aus[y] = farben[i] + (farben[i + 1] - farben[i]) * (q - i)[:, None]
    for i in range(26):
        x, y = int(b * 0.62 * zufall(np.array([i, 3, 1]))), int(1 + (h - 2) * zufall(np.array([i, 9, 4])))
        aus[y, x] = (190, 200, 230)
    Image.fromarray(aus.astype(np.uint8)).resize((b * 2, h * 2), Image.NEAREST).save(ZIEL / "nacht.png", optimize=True)


def schalter(name, an):
    t = Tafel(14, 28)
    t.setze(t.rand >= 0, "moos" if an else "eisen", (0.50 if an else 0.18) + 0.1 * (0.5 - t.y / 14))
    t.ecken(3)
    x0 = 20 if an else 7
    knauf = (abs(t.x - x0) <= 5) & (t.rand >= 1)
    t.setze(knauf, "messing", 0.62 + np.where(t.y < 5, 0.2, 0) - np.where(t.y > 10, 0.2, 0))
    t.setze((abs(t.x - x0) == 6) & (t.rand >= 1), "leder", 0.0)
    t.bild(name)


def main():
    ZIEL.mkdir(parents=True, exist_ok=True)
    tafel("tafel")
    tafel("tafel_dunkel", 0.12, 0.34)
    knopf("knopf", "holz", 0.42)
    knopf("knopf_hell", "holz", 0.55, hell_kante=0.8)
    knopf("knopf_tief", "holz", 0.36, 3)
    knopf("knopf_aus", "leder", 0.24, 0, "leder", 0.42, 0.4)
    knopf("knopf_gold", "messing", 0.52, 0, "gold", 0.72)
    knopf("knopf_gold_hell", "messing", 0.66, 0, "gold", 0.92)
    knopf("knopf_gold_tief", "messing", 0.46, 3, "gold", 0.6)
    knopf("knopf_rot", "rot", 0.38, 0, "messing", 0.62)
    knopf("knopf_rot_hell", "rot", 0.52, 0, "messing", 0.82)
    knopf("knopf_rot_tief", "rot", 0.32, 3, "messing", 0.55)
    knopf("knopf_moos", "moos", 0.24, 0, "moos", 0.55)
    feld("feld", "leder", 0.34, "holz", 0.50, 0.14)
    feld("feld_hell", "leder", 0.44, "messing", 0.62, 0.25)
    feld("feld_aktiv", "messing", 0.26, "gold", 0.74, 0.30)
    feld("feld_aus", "leder", 0.10, "leder", 0.36)
    for links in (True, False):
        ende = "links" if links else "rechts"
        schild(f"schild_{ende}", links)
        schild(f"schild_{ende}_hell", links, "holz", 0.64, 0.8)
        schild(f"schild_{ende}_gold", links, "rot", 0.50, 0.75)
    pergament("pergament")
    leiste("rinne", 9, "leder", 0.12)
    leiste("fuellung", 9, "gold", 0.55)
    leiste("taste", 12, "wolle", 0.72, 16)
    rund("knauf", 13, "messing", 0.62)
    rund("knauf_hell", 13, "gold", 0.74)
    rund("mond", 13, "wolle", 0.86, False)
    rund("marke", 12, "rot", 0.5)
    sonne()
    verlauf()
    schalter("schalter_an", True)
    schalter("schalter_aus", False)


if __name__ == "__main__":
    main()
