#!/usr/bin/env python3
"""Baut die Kulisse um Brom (Bäume, Felsen, Pflanzen, Laterne, Berge) als Blockbench-Projekte, gemalt wie er. Eigener Code, keine KI-Modelle.

    py -3 tools/modelle/kulisse.py <zielordner> [name ...]

Danach jedes Projekt in Blockbench öffnen und als glTF (binär, Texturen eingebettet, Maßstab 16) nach game/assets/modelle/ ausgeben.
Der Boden ist nur ein Bild: "boden" schreibt boden.png, das kommt so nach game/assets/modelle/.
Bäume sind 1 m hoch, game/src/Scenery.cs verkleinert und streut sie. Achsen wie in brom.py.
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

from brom import BAYER, REIHEN, Flaeche, bahn, bauen, bemoost, einfach, farben, pilz_hut, rauschen, stufe, zellen, zufall
from maschinen import ball, dreh, leuchtet, quader, teil, zylinder

REIHEN["ferne"] = farben("171a28", "1f2434", "293042", "353d50", "434c5f", "535d70", "667082")
REIHEN["schnee"] = farben("454f62", "586377", "6d798c", "848fa0", "9ca6b4", "b5bdc7", "ced4da")
REIHEN["wiese"] = farben("0f1c15", "152619", "1b301c", "233c20", "2d4a25", "3a5c2c", "4b7135")
REIHEN["erde"] = farben("16110d", "211911", "2d2217", "3a2c1d", "4a3925", "5c4830", "715a3d")
BODEN = (48, 20, -9, 26)  # Breite und Tiefe in Metern, hintere Kante, Bildpunkte je Meter


# ---------- Bäume ----------

def kranz(y, hoch, rad, zacken, start, hell):
    """Nadelkranz: Zacken hängen nach unten, dazwischen liegt Schatten."""
    w = np.radians(start) + np.arange(2 * zacken + 1) * math.pi / zacken
    spitze = np.arange(2 * zacken + 1) % 2 == 0
    lang = np.where(spitze, 1.0, 0.68) * (1 + 0.16 * np.sin(np.arange(2 * zacken + 1) * 2.4 + start))
    lang[-1] = lang[0]

    def ring(r, dy, zackig):
        r = rad * r * np.where(zackig, lang, 1)
        return np.stack([r * np.cos(w), np.full(w.shape, y + dy) - np.where(zackig & spitze, 0.16 * hoch, 0), r * np.sin(w)], -1)
    p = np.stack([ring(0.0, 0.10 * hoch, False), ring(1.0, 0, True), ring(0.55, 0.42 * hoch, True), ring(0.0, hoch, False)])

    def malen(k):
        reihe = np.full(k.p.shape[:-1], "nadel", object)
        r = np.hypot(k.p[..., 0], k.p[..., 2]) / rad
        strich = zufall(np.stack([k.ij[1], k.ij[0] // 3, 0 * k.ij[0]], -1))
        h = hell + 0.30 * (r - 0.5) + 0.26 * (strich - 0.5) + 0.12 * k.n[..., 1]
        unten = k.v < 0.30
        return reihe, np.where(unten, 0.06, h)
    return Flaeche(p, malen, 40)


def nadelbaum(breit, kraenze, neigung=0.0, unten=0.16):
    f = [bahn([((0, 0, 0), 0.045, 0.045), ((0, 0.5, 0), 0.025, 0.025)], einfach("holz", 0.35, 0.3), 5, 40, spitze=(False, False))]
    for i in range(kraenze):
        t = i / (kraenze - 1)
        y = unten + (0.80 - unten) * t
        f.append(kranz(y, 0.34 - 0.13 * t, breit * (1 - 0.72 * t), 6 if t < 0.7 else 5, 31 * i, 0.44 + 0.20 * t))
    for g in f:
        g.p = g.p + np.stack([neigung * g.p[..., 1] ** 2, 0 * g.p[..., 0], 0 * g.p[..., 0]], -1)
    return f


def tanne():
    return [teil("Tanne", nadelbaum(0.31, 5))]


def fichte():
    """Schmal und leicht schief."""
    return [teil("Fichte", nadelbaum(0.20, 6, 0.07, 0.12))]


def stumpf():
    """Abgestorbener Baum mit wenigen Ästen."""
    rinde = einfach("holz", 0.42, 0.45)
    f = [bahn([((0, 0, 0), 0.10, 0.10), ((0.01, 0.08, 0), 0.060, 0.060), ((0.02, 0.45, 0.01), 0.045, 0.045), ((-0.02, 0.72, 0), 0.028, 0.028), ((0.02, 0.92, 0), 0.006, 0.006)], rinde, 6, 40)]
    for y, w, l, h in ((0.36, 0.4, 0.24, 0.16), (0.50, 2.9, 0.26, 0.10), (0.62, 5.2, 0.17, 0.14), (0.70, 1.7, 0.13, 0.12)):
        c, s = math.cos(w), math.sin(w)
        f.append(bahn([((0, y, 0), 0.024, 0.024), ((l * 0.6 * c, y + h * 0.4, l * 0.6 * s), 0.016, 0.016), ((l * c, y + h, l * s), 0.004, 0.004)], rinde, 5, 40))
    return [teil("Stumpf", f)]


# ---------- Boden ----------

def felsfarbe(k):
    reihe = np.full(k.p.shape[:-1], "stein", object)
    hell = 0.46 + 0.34 * (k.ao - 0.55) + 0.18 * k.n[..., 1] + 0.26 * (rauschen(k.p, 7) - 0.5)
    hell = np.where(zellen(k.p, 5) < 0.06, hell - 0.22, hell)
    return reihe, bemoost(k, reihe, hell, 0.78)


def fels():
    return [teil("Fels", [ball((0, 0.12, 0), (0.34, 0.27, 0.26), felsfarbe, 6, 9, 0.55, 0.72, dreh(8, 20, 10)),
                          ball((0.31, 0.05, 0.09), (0.18, 0.15, 0.15), felsfarbe, 5, 7, 0.6, 0.72, dreh(0, 50, -8)),
                          ball((-0.25, 0.03, 0.19), (0.11, 0.09, 0.10), felsfarbe, 4, 6, 0.6, 0.75)])]


def halme(anzahl, weit, hoch):
    f = []
    for i in range(anzahl):
        w, r = i * 2.4, weit * math.sqrt((i + 0.5) / anzahl)
        c, s, h = math.cos(w), math.sin(w), hoch * (0.7 + 0.5 * ((i * 7) % 5) / 4)
        f.append(bahn([((r * c, -0.01, r * s), 0.016, 0.016), ((r * c * 1.3, h * 0.6, r * s * 1.3), 0.012, 0.012), ((r * c * 1.3 + 0.05 * c, h, r * s * 1.3 + 0.03 * s), 0.002, 0.002)],
                      einfach("moos", 0.42 + 0.10 * (i % 3)), 3, 40))
    return f


def gras():
    return [teil("Gras", halme(11, 0.11, 0.21))]


def blumen():
    """Grasbüschel mit kleinen hellen Blüten."""
    f = halme(6, 0.10, 0.15)
    for i in range(4):
        w = i * 1.7 + 0.5
        x, z, h = 0.12 * math.cos(w), 0.10 * math.sin(w), 0.17 + 0.04 * (i % 3)
        f += [zylinder((x, 0, z), (x, h, z), 0.007, einfach("moos", 0.5), 3), ball((x, h, z), (0.036, 0.022, 0.036), einfach("flicken" if i % 2 else "wolle", 0.95), 4, 6),
              ball((x, h + 0.016, z), (0.013, 0.012, 0.013), einfach("gold", 0.8), 3, 4)]
    return [teil("Blumen", f)]


def pilze():
    f = halme(4, 0.13, 0.10)
    for x, z, g in ((0, 0, 1.0), (0.13, 0.05, 0.65), (-0.09, 0.09, 0.5)):
        f += [bahn([((x, 0, z), 0.035 * g, 0.035 * g), ((x, 0.15 * g, z), 0.026 * g, 0.026 * g)], einfach("horn", 0.7), 6, 40, spitze=(False, False)),
              bahn([((x, 0.11 * g, z), 0.105 * g, 0.105 * g), ((x, 0.17 * g, z), 0.085 * g, 0.085 * g), ((x, 0.215 * g, z), 0.025 * g, 0.025 * g)], pilz_hut, 9, 44)]
    return [teil("Pilze", f)]


def laterne():
    """Pfahl mit Grubenlampe, 1 m hoch. Das Licht selbst setzt Scenery.cs."""
    holz, eisen = einfach("holz", 0.55, 0.35), einfach("eisen", 0.55)
    f = [zylinder((0, 0, 0), (0.02, 1.0, 0), 0.035, holz, 5), zylinder((-0.05, 0.93, 0), (0.27, 0.95, 0), 0.026, holz, 4), zylinder((0.02, 0.76, 0), (0.17, 0.93, 0), 0.018, holz, 4),
         zylinder((0.22, 0.94, 0), (0.22, 0.86, 0), 0.008, eisen, 4), quader((0.22, 0.845, 0), (0.12, 0.035, 0.12), eisen, oben=0.4), quader((0.22, 0.675, 0), (0.12, 0.03, 0.12), eisen),
         ball((0, 0.02, 0), (0.09, 0.05, 0.08), felsfarbe, 4, 6, 0.5)]
    f += [quader((0.22 + 0.045 * a, 0.76, 0.045 * b), (0.014, 0.15, 0.014), eisen) for a in (-1, 1) for b in (-1, 1)]
    return [teil("Pfahl", f), teil("Licht", [quader((0.22, 0.755, 0), (0.07, 0.12, 0.07), leuchtet("gold", 0.72))])]


# ---------- Berge ----------

def berg(x, z, hoch, breit, nummer, dunst):
    """Schroffer Kegel: Grate laufen vom Gipfel herab, oben liegt Schnee."""
    zeilen, spalten = 13, 26
    w = np.linspace(0, 2 * math.pi, spalten + 1)
    p = []
    for t in np.linspace(0, 1, zeilen):
        q = np.stack([np.cos(w) * 1.6, np.full(w.shape, t * 0.9 + nummer * 5.3), np.sin(w) * 1.6], -1)
        grat = 1 + (0.55 * (rauschen(q, 1.5) - 0.5) + 0.30 * (rauschen(q, 3.6) - 0.5)) * min(1, 2.2 * (1 - t))
        r = (1 - t) ** 1.15 * grat
        dy = 0.16 * hoch * (rauschen(q + 20, 2.3) - 0.5) * math.sin(math.pi * t)
        ring = np.stack([x + breit * r * np.cos(w) + 0.12 * breit * t * math.sin(nummer * 2.1), hoch * t + dy - 0.05, z + 0.45 * r * np.sin(w)], -1)
        ring[-1] = ring[0]
        p.append(ring)

    def malen(k):
        reihe = np.full(k.p.shape[:-1], "ferne", object)
        # Licht vom Mond rechts oben: Hänge nach rechts sind heller.
        hell = 0.36 + dunst + 0.38 * k.n[..., 0] + 0.14 * k.n[..., 1] + 0.24 * (rauschen(k.p, 4.5) - 0.5) + 0.16 * (rauschen(k.p * (3, 1, 1), 7) - 0.5)
        grenze = 0.66 * hoch + 0.30 * (rauschen(k.p * (1, 0.4, 1), 6) - 0.5) + 0.10 * (rauschen(k.p, 15) - 0.5)
        schnee = (k.p[..., 1] > grenze) & (hoch > 1.35)
        reihe[schnee] = "schnee"
        hell = np.where(schnee, 0.42 + 0.42 * k.n[..., 0] + 0.2 * (rauschen(k.p, 8) - 0.5), hell)
        fuss = 1 - stufe(k.p[..., 1], 0.0, 0.55)  # Nebel am Fuß
        return reihe, np.where(schnee, hell, hell * (1 - 0.5 * fuss) + 0.5 * fuss * (0.42 + dunst))
    return Flaeche(p, malen, 13)


def berge():
    """Zwei Ketten hintereinander, die hintere heller im Dunst. Rechts der Mitte bleibt der Mond frei."""
    hinten = [1.7, 2.5, 1.9, 2.9, 2.0, 2.6, 1.5, 1.6, 2.4, 3.0, 2.0, 2.7, 1.8]
    vorn = [1.1, 0.8, 1.5, 1.0, 1.3, 0.9, 1.4, 1.0, 0.8, 1.2, 1.5, 0.9, 1.3, 1.0, 1.2]
    f = [berg((i - 6) * 3.7 + 0.5 * math.sin(i * 3), -0.6, h, 2.5, i, 0.16) for i, h in enumerate(hinten)]
    f += [berg((i - 7) * 3.1 + 0.6 * math.sin(i * 5), 0.25, h, 2.0, i + 20, 0.0) for i, h in enumerate(vorn)]
    return [teil("Berge", f)]


def boden(ziel):
    """Wiese mit Trampelpfaden. Bild von oben, links hinten beginnt es."""
    breit, tief, hinten, dichte = BODEN
    j, i = np.meshgrid(np.arange(breit * dichte), np.arange(tief * dichte))
    x, z = (j + 0.5) / dichte - breit / 2, (i + 0.5) / dichte + hinten
    p = np.stack([x, 0 * x, z], -1)
    grob, mittel, feinkorn = rauschen(p, 0.45) - 0.5, rauschen(p, 1.9) - 0.5, rauschen(p * (1, 1, 0.5), 9) - 0.5
    hell = 0.40 + 0.55 * grob + 0.30 * mittel + 0.30 * feinkorn
    hell = np.where(zufall(p * 13 + 7) > 0.972, hell + 0.22, hell)
    reihe = np.full(x.shape, "wiese", object)

    def strecke(ax, az, bx, bz):
        t = np.clip(((x - ax) * (bx - ax) + (z - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2), 0, 1)
        return np.hypot(x - ax - t * (bx - ax), z - az - t * (bz - az))
    # Festgetreten: um das Lager, längs der Gleise, zu den Türmen und Leitern, ein Pfad nach vorn aus dem Bild.
    weg = np.minimum(strecke(-2.9, 3.95, -2.2, 3.9) - 0.35, strecke(-4.6, 3.42, 2.7, 3.42) - 0.16)
    for a in ((0.45, 2.9, 0.45, 3.4, 0.10), (2.35, 2.6, 2.35, 3.4, 0.10), (1.55, 2.8, 1.6, 3.4, 0.05), (4.2, 2.0, 2.7, 3.4, 0.02), (-4.45, 1.8, -4.5, 3.4, 0.08), (-2.6, 4.2, -1.4, 6.0, 0.08), (-1.4, 6.0, -1.8, 11, 0.12)):
        weg = np.minimum(weg, strecke(*a[:4]) - a[4])
    weg = weg + 0.50 * mittel + 0.16 * feinkorn
    erde = weg < 0.05
    # Unter den Bäumen hinten liegt dunkler Waldboden.
    wald = (1 - stufe(z + 1.2 * mittel, -5.2, -3.4))
    hell = hell - 0.22 * wald - 0.10 * ((weg >= 0.05) & (weg < 0.14))
    reihe[erde] = "erde"
    hell = np.where(erde, 0.44 + 0.35 * mittel + 0.35 * feinkorn - 0.5 * np.clip(weg, -0.3, 0) * 0.5, hell)
    kiesel = erde & (zufall(p * 11) > 0.975)
    reihe[kiesel] = "stein"
    hell = np.where(kiesel, 0.6, hell)
    stufen = np.clip(np.floor(np.clip(hell, 0, 0.999) * 6 + BAYER[i % 4, j % 4] * 0.6 + 0.2), 0, 6).astype(int)
    bild = np.zeros((*x.shape, 3))
    for name in set(reihe.ravel()):
        wo = reihe == name
        bild[wo] = REIHEN[name][stufen[wo]]
    Image.fromarray(bild.astype(np.uint8)).quantize(64, dither=Image.Dither.NONE).save(ziel, optimize=True)
    print(f"{ziel}: {bild.shape[1]} × {bild.shape[0]}")


MODELLE = (tanne, fichte, stumpf, fels, gras, blumen, pilze, laterne, berge)

if __name__ == "__main__":
    ordner, wahl = Path(sys.argv[1]), sys.argv[2:]
    for modell in MODELLE:
        if not wahl or modell.__name__ in wahl:
            bauen(ordner / f"{modell.__name__}.bbmodel", modell.__name__, modell(), [(64, 64), (128, 64), (128, 128), (256, 128), (256, 256), (512, 256), (512, 512), (1024, 512), (1024, 1024)], glatt=False)
    if not wahl or "boden" in wahl:
        boden(ordner / "boden.png")
