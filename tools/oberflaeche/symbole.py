#!/usr/bin/env python3
"""Rendert die Symbole der Oberfläche aus denselben gemalten Formen wie die Modelle. Eigener Code, keine KI-Bilder.

    py -3 tools/oberflaeche/symbole.py [name ...]

Schreibt game/assets/oberflaeche/symbol_<name>.png. Jeder gemalte Bildpunkt ist zwei Bildpunkte groß, wie im Spiel.
Achsen wie in tools/modelle/brom.py: y nach oben, z zur Kamera.
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

WURZEL = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(WURZEL / "tools" / "modelle"))
import brom
import maschinen as m
from brom import BAYER, REIHEN, Flaeche, bahn, einfach, fein, normalen
from maschinen import DICHTE, ball, dreh, prisma, quader, zylinder

ZIEL = WURZEL / "game" / "assets" / "oberflaeche"
REIHEN["kristall"] = brom.farben("0f2a3a", "15506a", "1f7f9c", "37b0c8", "6bd8e4", "a8f0f2", "e8fdfb")
FEIN = 4  # Unterteilung je Bildpunkt beim Rendern
LICHT = np.array([-0.55, 0.65, 0.52])


def rendern(flaechen, blick=(18, -28, 0), groesse=36, rand=1):
    """Formen von vorn, mit Licht von links oben und dunklem Umriss. Liefert ein RGBA-Bild."""
    d = dreh(*blick)
    orte = [f.p @ d.T for f in flaechen]
    alle = np.concatenate([o.reshape(-1, 3) for o in orte])
    lo, hi = alle[:, :2].min(0), alle[:, :2].max(0)
    innen = (groesse - 2 - 2 * rand) * FEIN
    mass = innen / (hi - lo).max()
    n = groesse * FEIN
    tiefe, hell, reihe = np.full((n, n), -1e9), np.zeros((n, n)), np.full((n, n), "", object)
    for f, o in zip(flaechen, orte):
        lang = np.linalg.norm(np.diff(o, axis=0), axis=-1).sum(0).max()
        um = np.linalg.norm(np.diff(o, axis=1), axis=-1).sum(1).max()
        h, b = max(8, int(lang * mass * 1.8)), max(8, int(um * mass * 1.8))
        k = brom.Kontext()
        k.p = fein(f.p, h, b)
        nn = fein(normalen(f.p), h, b)
        k.n = nn / np.maximum(np.linalg.norm(nn, axis=-1, keepdims=True), 1e-9)
        k.ao, k.ij = np.full((h, b), 0.62), np.indices((h, b))
        k.v = ((np.arange(h) + 0.5) / h)[:, None] * np.ones((1, b))
        r, s = f.malen(k)
        s = s + 0.40 * (k.n @ d.T @ LICHT) - 0.04
        q = fein(o, h, b)
        x = ((q[..., 0] - (lo[0] + hi[0]) / 2) * mass + n / 2).astype(int).ravel()
        y = (n / 2 - (q[..., 1] - (lo[1] + hi[1]) / 2) * mass).astype(int).ravel()
        folge = np.argsort(q[..., 2].ravel(), kind="stable")  # vorn zuletzt
        x, y, z = x[folge].clip(0, n - 1), y[folge].clip(0, n - 1), q[..., 2].ravel()[folge]
        vorn = z > tiefe[y, x]
        x, y, folge, z = x[vorn], y[vorn], folge[vorn], z[vorn]
        tiefe[y, x], hell[y, x], reihe[y, x] = z, s.ravel()[folge], r.ravel()[folge]
    bild = np.zeros((groesse, groesse, 4), np.uint8)
    for j in range(groesse):
        for i in range(groesse):
            feld = np.s_[j * FEIN:(j + 1) * FEIN, i * FEIN:(i + 1) * FEIN]
            namen = reihe[feld].ravel()
            da = namen != ""
            if da.sum() < FEIN * FEIN * 0.45:
                continue
            art, zahl = np.unique(namen[da].astype(str), return_counts=True)
            haupt = art[zahl.argmax()]
            wert = hell[feld].ravel()[namen == haupt].mean()
            stufe = int(np.clip(np.clip(wert, 0, 0.999) * 6 + BAYER[j % 4, i % 4] * 0.5 + 0.25, 0, 6))
            bild[j, i] = (*REIHEN[haupt][stufe], 255)
    return umriss(bild)


def umriss(bild, farbe=(18, 11, 9)):
    da = np.pad(bild[..., 3] > 0, 1)
    nah = da[:-2, 1:-1] | da[2:, 1:-1] | da[1:-1, :-2] | da[1:-1, 2:]
    bild[nah & (bild[..., 3] == 0)] = (*farbe, 255)
    return bild


def aus(modell, *namen):
    return [f for t in modell for f in t[3] if not namen or t[0] in namen]


def ring(radius, dick, malen, mitte=(0, 0, 0), punkte=20, von=0.0, bis=360.0):
    """Reifen oder Bogen in der Bildebene."""
    p = [[(mitte[0] + (radius + dick * math.cos(b)) * math.cos(a), mitte[1] + (radius + dick * math.cos(b)) * math.sin(a), mitte[2] + dick * math.sin(b))
          for b in np.linspace(0, 2 * math.pi, 9)] for a in np.radians(np.linspace(von, bis, punkte))]
    return Flaeche(p, malen, DICHTE)


def rad(mantel, dick=0.16, speichen="holz"):
    f = [ring(0.5, dick, mantel), zylinder((0, 0, -0.10), (0, 0, 0.16), 0.13, einfach("messing", 0.7), 9)]
    for a in np.radians((0, 60, 120)):
        c, s = 0.46 * math.cos(a), 0.46 * math.sin(a)
        f.append(zylinder((-c, -s, 0), (c, s, 0), 0.055, einfach(speichen, 0.6), 6))
    return f


# ---------- Symbole ----------

def seilbahn():
    """Voller Kübel am schrägen Seil."""
    return [Flaeche(f.p, f.malen, DICHTE) for f in aus(m.gondel())] + [zylinder((-0.62, -0.16, 0), (0.62, 0.16, 0), 0.035, einfach("wolle", 0.75), 6)]


def glocke():
    profil = [(0.62, 0.10), (0.58, 0.22), (0.40, 0.30), (0.05, 0.36), (-0.20, 0.46), (-0.32, 0.60), (-0.40, 0.62)]
    return [prisma([((0, y, 0), r, r) for y, r in profil], einfach("messing", 0.62), 14), ball((0, -0.44, 0.10), (0.13, 0.13, 0.13), einfach("eisen", 0.6)),
            ring(0.13, 0.05, einfach("eisen", 0.6), (0, 0.70, 0), 12), prisma([((0, -0.13, 0), 0.47, 0.47), ((0, -0.19, 0), 0.50, 0.50)], einfach("messing", 0.95), 14)]


def spieluhr():
    """Offenes Kästchen mit Stiftwalze, Kurbel und einem tanzenden Goldvogel."""
    f = [quader((0, -0.10, 0), (1.10, 0.36, 0.70), einfach("rot", 0.5)), quader((0, 0.30, -0.42), (1.10, 0.50, 0.06), einfach("rot", 0.42), dreh(x=-20)),
         zylinder((-0.42, 0.14, 0.06), (0.42, 0.14, 0.06), 0.20, einfach("messing", 0.72), 12), zylinder((0.5, 0.0, 0.1), (0.74, 0.0, 0.1), 0.05, einfach("eisen", 0.6), 6),
         zylinder((0.72, 0.0, 0.1), (0.72, 0.34, 0.1), 0.05, einfach("eisen", 0.7), 6), ball((0.72, 0.42, 0.1), (0.11, 0.11, 0.11), einfach("holz", 0.8))]
    f += [quader((x, -0.10, 0.0), (0.09, 0.42, 0.76), einfach("messing", 0.65)) for x in (-0.52, 0.52)] + [quader((0, -0.31, 0), (1.2, 0.08, 0.80), einfach("holz", 0.55))]
    f += [ball((x, 0.14 + 0.16 * math.sin(i * 1.3 + 0.7), 0.06 + 0.17), (0.045, 0.045, 0.06), einfach("leder", 0.1), 4, 6) for i, x in enumerate(np.linspace(-0.32, 0.32, 5))]
    return f + [zylinder((-0.05, 0.3, 0.0), (-0.05, 0.52, 0.0), 0.035, einfach("eisen", 0.7), 5), ball((-0.05, 0.62, 0.0), (0.20, 0.13, 0.12), einfach("gold", 0.7)), ball((-0.22, 0.76, 0.02), (0.10, 0.10, 0.10), einfach("gold", 0.75)),
                bahn([((-0.30, 0.76, 0.02), 0.045, 0.045), ((-0.42, 0.74, 0.02), 0.01, 0.01)], einfach("rot", 0.7), 5, DICHTE), bahn([((0.10, 0.64, 0.0), 0.07, 0.10), ((0.34, 0.80, 0.0), 0.04, 0.12)], einfach("gold", 0.6), 6, DICHTE)]


def kletterseil():
    """Aufgerolltes Seil mit Wurfhaken."""
    seil = einfach("holz", 0.85)
    f = [ring(0.40 - 0.02 * i, 0.075, seil, (0.03 * i - 0.12, -0.22 + 0.04 * i, 0.11 * i - 0.16), 20) for i in range(4)]
    f.append(bahn([((0.24, -0.10, 0.2), 0.07, 0.07), ((0.34, 0.20, 0.16), 0.07, 0.07), ((0.36, 0.42, 0.1), 0.07, 0.07)], seil, 7, DICHTE))
    f.append(zylinder((0.36, 0.36, 0.1), (0.36, 0.78, 0.1), 0.06, einfach("eisen", 0.7), 6))
    return f + [bahn([((0.36, 0.76, 0.1), 0.055, 0.055), ((0.36 + 0.24 * s, 0.80, 0.1), 0.055, 0.055), ((0.36 + 0.34 * s, 0.56, 0.1), 0.015, 0.015)], einfach("eisen", 0.75), 6, DICHTE) for s in (-1, 1)]


def bohrkopf():
    return [prisma([((0, 0.30, 0), 0.30, 0.30), ((0, 0.05, 0), 0.31, 0.31), ((0, -0.45, 0), 0.17, 0.17), ((0, -0.80, 0), 0.02, 0.02)], m.gewinde, 12),
            prisma([((0, 0.30, 0), 0.38, 0.38), ((0, 0.46, 0), 0.38, 0.38)], einfach("messing", 0.75), 10), zylinder((0, 0.46, 0), (0, 0.72, 0), 0.17, einfach("eisen", 0.5), 8)]


def oel():
    return [prisma([((0, -0.45, 0), 0.40, 0.40), ((0, 0.05, 0), 0.40, 0.40), ((0, 0.30, 0), 0.10, 0.10)], einfach("rot", 0.6), 12),
            *[prisma([((0, y, 0), 0.425, 0.425), ((0, y + 0.07, 0), 0.425, 0.425)], einfach("messing", 0.75), 12) for y in (-0.46, -0.02)],
            bahn([((0, 0.25, 0), 0.08, 0.08), ((-0.10, 0.52, 0), 0.06, 0.06), ((-0.45, 0.74, 0), 0.035, 0.035)], einfach("messing", 0.7), 7, DICHTE),
            ring(0.24, 0.05, einfach("messing", 0.6), (0.40, -0.12, 0), 14, -100, 100), ball((-0.62, 0.52, 0), (0.07, 0.12, 0.07), einfach("auge", 0.7))]


def handschuhe():
    leder, stulpe = einfach("holz", 0.68), einfach("rot", 0.6)
    f = [quader((0, 0, 0), (0.62, 0.62, 0.26), leder), prisma([((0, -0.34, 0), 0.20, 0.31), ((0, -0.72, 0), 0.24, 0.42)], stulpe, 10), quader((0, -0.38, 0), (0.70, 0.10, 0.34), einfach("messing", 0.7))]
    f += [bahn([((x, 0.22, 0), 0.10, 0.075), ((x * 1.45, 0.22 + lang, 0.02), 0.095, 0.075)], leder, 8, DICHTE) for x, lang in ((-0.235, 0.36), (-0.08, 0.46), (0.08, 0.43), (0.235, 0.32))]
    return f + [bahn([((0.24, -0.14, 0.04), 0.13, 0.12), ((0.46, 0.06, 0.08), 0.11, 0.10), ((0.52, 0.28, 0.08), 0.09, 0.08)], leder, 8, DICHTE)]


def netze():
    seil = einfach("wolle", 0.75)
    f = [zylinder((x, -0.62, 0), (x, 0.62, 0), 0.075, einfach("holz", 0.6), 7) for x in (-0.6, 0.6)]
    for t in np.linspace(-0.45, 0.45, 4):
        for a, b in (((-0.58, t), (0.58, t)), ((t, 0.50), (t, -0.50))):
            mitte = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 - (0.16 if a[1] == b[1] else 0), 0.10)
            f.append(bahn([((*a, 0), 0.032, 0.032), (mitte, 0.032, 0.032), ((*b, 0), 0.032, 0.032)], seil, 5, DICHTE))
    return f + [ball(o, (0.17, 0.14, 0.15), m.gold, 4, 6, 0.5) for o in ((-0.14, -0.16, 0.20), (0.20, -0.22, 0.20), (0.03, 0.06, 0.22))]


def vorahnung():
    iris = [ball((0, 0, 0.0), (0.62, 0.52, 0.40), einfach("auge", 0.75), 8, 14), ball((0, 0, 0.32), (0.27, 0.29, 0.14), einfach("gold", 0.6), 6, 12), ball((0, 0, 0.44), (0.10, 0.20, 0.06), einfach("leder", 0.0), 5, 9),
            ball((-0.11, 0.13, 0.47), (0.055, 0.055, 0.03), einfach("wolle", 1.0), 4, 6)]
    lid = einfach("haut", 0.55)
    return iris + [bahn([((-0.80, -0.02 * s, 0.05), 0.05, 0.10), ((-0.45, 0.36 * s, 0.24), 0.13, 0.20), ((0, 0.50 * s, 0.30), 0.16, 0.22), ((0.45, 0.36 * s, 0.24), 0.13, 0.20), ((0.80, -0.02 * s, 0.05), 0.05, 0.10)], lid, 8, DICHTE) for s in (1, -0.9)]


def seufzer():
    """Hörrohr aus Messing."""
    weg = [((-0.62, -0.50), 0.05), ((-0.40, -0.52), 0.06), ((-0.12, -0.40), 0.09), ((0.10, -0.12), 0.14), ((0.28, 0.20), 0.24), ((0.42, 0.44), 0.40)]
    return [bahn([((x, y, 0), d, d) for (x, y), d in weg], einfach("messing", 0.66), 12, DICHTE, spitze=(True, False)), prisma([((0.40, 0.41, 0), 0.43, 0.43), ((0.45, 0.50, 0), 0.43, 0.43)], einfach("messing", 0.95), 14),
            prisma([((0.451, 0.502, 0), 0.34, 0.34), ((0.455, 0.51, 0), 0.34, 0.34)], einfach("leder", 0.05), 14), ball((-0.68, -0.48, 0), (0.11, 0.09, 0.09), einfach("horn", 0.8))]


def zweite_spieluhr():
    """Spiralfeder mit Aufziehschlüssel."""
    w = np.linspace(0, 5.5 * math.pi, 46)
    feder = bahn([(((0.16 + 0.030 * a) * math.cos(a), (0.16 + 0.030 * a) * math.sin(a), 0), 0.05, 0.10) for a in w], einfach("eisen", 0.72), 6, DICHTE)
    return [feder, zylinder((0, 0, -0.1), (0, 0, 0.32), 0.10, einfach("messing", 0.7), 8), quader((0, 0, 0.38), (0.50, 0.14, 0.10), einfach("messing", 0.8), dreh(z=35)),
            *[ball((0.25 * s * math.cos(0.61), 0.25 * s * math.sin(0.61), 0.38), (0.13, 0.13, 0.07), einfach("messing", 0.85)) for s in (-1, 1)]]


def muenze():
    return [zylinder((0, 0, -0.08), (0, 0, 0.08), 0.5, einfach("gold", 0.42), 18), prisma([((0, 0, 0.08), 0.36, 0.36), ((0, 0, 0.10), 0.36, 0.36)], einfach("gold", 0.62), 18), quader((0, 0, 0.12), (0.12, 0.38, 0.05), einfach("gold", 0.18))]


def schloss():
    return [quader((0, -0.18, 0), (0.86, 0.66, 0.30), einfach("messing", 0.6)), ring(0.28, 0.08, einfach("eisen", 0.6), (0, 0.18, 0), 14, 0, 180), ball((0, -0.12, 0.17), (0.10, 0.10, 0.03), einfach("leder", 0)), quader((0, -0.28, 0.16), (0.09, 0.22, 0.03), einfach("leder", 0))]


def haken():
    return [zylinder((-0.42, 0.02, 0), (-0.12, -0.32, 0), 0.13, einfach("moos", 0.85), 6), zylinder((-0.14, -0.34, 0), (0.46, 0.40, 0), 0.13, einfach("moos", 0.85), 6)]


def rueckzug():
    """Laterne: Zeichen zum Abrücken."""
    return [prisma([((0, -0.55, 0), 0.34, 0.34), ((0, -0.42, 0), 0.34, 0.34)], einfach("eisen", 0.5), 8), prisma([((0, -0.42, 0), 0.25, 0.25), ((0, 0.10, 0), 0.25, 0.25)], m.leuchtet("gold", 0.72), 8),
            prisma([((0, 0.10, 0), 0.36, 0.36), ((0, 0.24, 0), 0.30, 0.30), ((0, 0.42, 0), 0.08, 0.08)], einfach("eisen", 0.5), 8), ring(0.17, 0.04, einfach("eisen", 0.7), (0, 0.55, 0), 14),
            *[zylinder((0.27 * math.cos(a), -0.42, 0.27 * math.sin(a)), (0.27 * math.cos(a), 0.10, 0.27 * math.sin(a)), 0.035, einfach("eisen", 0.5), 5) for a in (0.6, 1.57 + 0.6, 3.74, 5.31)]]


def kristall():
    """Drei Kristallspitzen."""
    return [prisma([((x, -0.5, z), d, d), ((x + n * 0.6, -0.5 + h * 0.72, z), d * 1.05, d * 1.05), ((x + n, -0.5 + h, z), 0.02, 0.02)], einfach("kristall", 0.62), 6)
            for x, z, d, h, n in ((0, 0, 0.21, 1.15, 0.04), (0.27, 0.08, 0.15, 0.75, 0.20), (-0.27, 0.10, 0.16, 0.80, -0.18))]


# ---------- Symbole des fertigen Spiels ----------

def versetzt(flaechen, mass=1.0, weg=(0, 0, 0), drehung=(0, 0, 0)):
    return [Flaeche(f.p @ dreh(*drehung).T * mass + weg, f.malen, DICHTE) for f in flaechen]


def schlafmittel():
    """Bauchiges Fläschchen mit Mohnblüte auf dem Schild."""
    glas = [(0.36, -0.55), (0.46, -0.40), (0.46, -0.05), (0.30, 0.18), (0.14, 0.28), (0.14, 0.44)]
    f = [prisma([((0, y, 0), r, r) for r, y in glas], einfach("kristall", 0.42), 14), prisma([((0, 0.42, 0), 0.19, 0.19), ((0, 0.49, 0), 0.19, 0.19)], einfach("messing", 0.75), 12),
         zylinder((0, 0.49, 0), (0, 0.70, 0), 0.12, einfach("holz", 0.75), 8), quader((0, -0.22, 0.44), (0.44, 0.36, 0.06), einfach("wolle", 0.85))]
    return f + [ball((0.09 * math.cos(a), -0.22 + 0.09 * math.sin(a), 0.49), (0.075, 0.075, 0.03), einfach("rot", 0.7), 4, 7) for a in np.radians((45, 135, 225, 315))] + [ball((0, -0.22, 0.52), (0.04, 0.04, 0.03), einfach("leder", 0), 4, 6)]


def feder(farbe="wolle"):
    fahne = [((-0.02, -0.38, 0), 0.03, 0.02), ((0.02, -0.18, 0), 0.17, 0.05), ((0.03, 0.12, 0), 0.24, 0.05), ((-0.02, 0.45, 0), 0.20, 0.05), ((-0.16, 0.76, 0), 0.02, 0.01)]
    kiel = [((0.06, -0.80, 0.04), 0.022, 0.022), ((0.02, -0.18, 0.07), 0.028, 0.028), ((0.0, 0.40, 0.07), 0.02, 0.02), ((-0.13, 0.70, 0.04), 0.01, 0.01)]
    return [bahn(fahne, einfach(farbe, 0.8, 0.35), 8, DICHTE), bahn(kiel, einfach("holz", 0.6), 5, DICHTE)]


def zweite_hacke():
    pickel = [f for t in m.hacke() if t[0] == "Pickel" for f in t[3][2:]]
    mitte = versetzt(pickel, 1, (-0.22, -0.46, -0.06))
    return versetzt(mitte, 1, (0, 0, -0.06), (0, 0, 38)) + versetzt(mitte, 1, (0, 0, 0.10), (0, 0, -38))


def kristallmeissel():
    stiel = [zylinder((0, 0.20, 0), (0, 0.72, 0), 0.13, einfach("holz", 0.65), 8), zylinder((0, 0.14, 0), (0, 0.24, 0), 0.17, einfach("messing", 0.75), 8), quader((0, -0.20, 0), (0.26, 0.70, 0.09), einfach("eisen", 0.72), oben=0.6)]
    return versetzt(stiel, 1, (0.22, 0.12, 0.1), (0, 0, -35)) + versetzt(kristall(), 0.75, (-0.32, -0.30, 0))


def filzmantel():
    return [prisma([((0, -0.18, 0), 0.24, 0.24), ((0, -0.48, 0), 0.15, 0.15), ((0, -0.82, 0), 0.02, 0.02)], m.gewinde, 12), prisma([((0, -0.20, 0), 0.40, 0.40), ((0, 0.10, 0), 0.44, 0.44), ((0, 0.46, 0), 0.40, 0.40)], einfach("wolle", 0.7, 0.4), 12),
            *[prisma([((0, y, 0), 0.45, 0.45), ((0, y + 0.08, 0), 0.45, 0.45)], einfach("leder", 0.5), 12) for y in (-0.10, 0.28)], quader((0, -0.06, 0.45), (0.14, 0.13, 0.05), einfach("messing", 0.85)), zylinder((0, 0.46, 0), (0, 0.70, 0), 0.15, einfach("eisen", 0.5), 8)]


def taktgeber():
    """Metronom."""
    return [quader((0, -0.02, 0), (0.86, 1.10, 0.60), einfach("holz", 0.55), oben=0.42), quader((0, -0.60, 0), (0.98, 0.12, 0.72), einfach("messing", 0.65)), quader((0, 0.0, 0.225), (0.30, 0.86, 0.10), einfach("leder", 0.15), dreh(x=-9)),
            zylinder((0, -0.42, 0.34), (0.42, 0.66, 0.30), 0.035, einfach("messing", 0.85), 6), ball((0.27, 0.28, 0.33), (0.13, 0.13, 0.08), einfach("rot", 0.75))]


def aderlampe():
    """Grubenhelm mit einer Lampe, die Kristalle leuchten lässt."""
    return [ball((0, 0, 0), (0.56, 0.44, 0.60), einfach("gold", 0.62), 8, 14), zylinder((0, -0.10, 0), (0, -0.02, 0), 0.72, einfach("gold", 0.45), 16), ball((0, -0.12, 0), (0.60, 0.10, 0.62), einfach("leder", 0.3), 5, 12),
            zylinder((0, 0.20, 0.50), (0, 0.20, 0.72), 0.24, einfach("eisen", 0.55), 12), ball((0, 0.20, 0.72), (0.20, 0.20, 0.10), m.leuchtet("kristall", 1.0), 5, 12)]


def diamantkopf():
    spitzen = [prisma([((r * math.cos(a), y, r * math.sin(a)), 0.09, 0.09), ((1.5 * r * math.cos(a), y - 0.08, 1.5 * r * math.sin(a)), 0.01, 0.01)], einfach("kristall", 0.75), 5) for y, r, n in ((-0.02, 0.29, 7), (-0.30, 0.21, 5)) for a in np.linspace(0.3, 0.3 + 2 * math.pi, n, endpoint=False)]
    return [prisma([((0, 0.30, 0), 0.32, 0.32), ((0, 0.05, 0), 0.32, 0.32), ((0, -0.42, 0), 0.18, 0.18)], einfach("eisen", 0.5), 12), prisma([((0, -0.38, 0), 0.20, 0.20), ((0, -0.56, 0), 0.15, 0.15), ((0, -0.84, 0), 0.02, 0.02)], einfach("kristall", 0.72), 7),
            prisma([((0, 0.30, 0), 0.38, 0.38), ((0, 0.46, 0), 0.38, 0.38)], einfach("gold", 0.6), 10), zylinder((0, 0.46, 0), (0, 0.72, 0), 0.17, einfach("eisen", 0.5), 8), *spitzen]


def tiefe_kaesten():
    f = [quader((0, 0, 0), (0.86, 1.0, 0.66), m.latten(achse=1, breite=0.16), oben=1.15)] + [quader((0, y, 0), (0.92 + 0.10 * i, 0.10, 0.72 + 0.08 * i), einfach("eisen", 0.55)) for i, y in enumerate((-0.40, 0.06, 0.46))]
    return f + [ball((0.20 * x, 0.55, 0.14 * z), (0.18, 0.13, 0.15), m.gold, 4, 6, 0.5, m=dreh(40 * x, 50 * z, 30)) for x in (-1, 0, 1) for z in (-1, 1)]


def atemtakt_raeder():
    """Rad, das der Atem anschiebt."""
    wind = einfach("wolle", 0.95)
    return versetzt(rad(einfach("messing", 0.6), 0.13), 0.9, (0.20, -0.10, 0)) + [bahn([((-0.95, y, 0.2), 0.02, 0.02), ((-0.55, y + 0.06, 0.2), 0.06, 0.06), ((x, y, 0.2), 0.05, 0.05), ((x + 0.10, y + 0.14, 0.2), 0.02, 0.02)], wind, 6, DICHTE) for y, x in ((0.50, 0.05), (0.18, -0.38), (-0.16, -0.48))]


def doppelseil():
    """Umlenkrad mit zwei Seilen."""
    f = [ring(0.40, 0.09, einfach("eisen", 0.65), (0, 0.22, 0)), zylinder((0, 0.22, -0.12), (0, 0.22, 0.16), 0.13, einfach("messing", 0.75), 9), quader((0, 0.52, -0.16), (0.16, 0.72, 0.10), einfach("holz", 0.6))]
    f += [zylinder((0.38 * math.cos(a), 0.22 + 0.38 * math.sin(a), 0), (-0.38 * math.cos(a), 0.22 - 0.38 * math.sin(a), 0), 0.045, einfach("holz", 0.6), 6) for a in np.radians((30, 90, 150))]
    return f + [zylinder((x, 0.22, z), (x, -0.80, z), 0.05, einfach("wolle", 0.85, 0.4), 6) for x in (-0.44, 0.44) for z in (-0.02, 0.16)] + [quader((x, -0.72, 0.07), (0.26, 0.20, 0.34), einfach("holz", 0.5)) for x in (-0.44, 0.44)]


def sammelkorb():
    f = [bahn([((0, -0.50, 0), 0.34, 0.34), ((0, 0.0, 0), 0.46, 0.46), ((0, 0.34, 0), 0.56, 0.56)], m.latten(achse=0, breite=0.14, basis=0.65), 12, DICHTE, spitze=(True, False))] + [ring(0.44, 0.05, einfach("holz", 0.45), (0, 0.32, 0), 16, 0, 180)]
    return f + [Flaeche(ring(0.56, 0.06, einfach("holz", 0.8)).p @ dreh(x=90).T + (0, 0.34, 0), einfach("holz", 0.8), DICHTE)] + [ball((0.24 * x, 0.40 + 0.06 * (z == 0), 0.22 * z), (0.22, 0.16, 0.20), m.gold, 4, 6, 0.5, m=dreh(40 * x, 50 * z, 30)) for x in (-1, 0, 1) for z in (-1, 0, 1)]


def fangtuch():
    f = [zylinder((x, -0.62, z), (x, 0.42, z), 0.06, einfach("holz", 0.6), 7) for x in (-0.66, 0.66) for z in (-0.30, 0.30)]
    tuch = [[(x, 0.36 - 0.46 * (1 - (x / 0.66) ** 2) * (1 - 0.35 * abs(z) / 0.30) + dy, z) for z, dy in ((-0.34, 0), (0.34, 0), (0.34, -0.05), (-0.34, -0.05), (-0.34, 0))] for x in np.linspace(-0.66, 0.66, 13)]
    return f + [Flaeche(tuch, m.streifen("rot", "wolle", 0, 0.22), DICHTE)] + [ball(o, (0.17, 0.14, 0.15), m.gold, 4, 6, 0.5) for o in ((-0.16, 0.06, 0.10), (0.18, 0.06, 0.08), (0.0, 0.22, 0.06))]


def hebewerk():
    """Zahnrad mit Kette und Haken."""
    zahn = [quader((0.50 * math.cos(a) - 0.16, 0.50 * math.sin(a) + 0.26, 0), (0.20, 0.17, 0.20), einfach("messing", 0.72), dreh(z=math.degrees(a))) for a in np.linspace(0, 2 * math.pi, 10, endpoint=False)]
    f = [Flaeche(prisma([((0, 0, 0), 0.44, 0.44), ((0, 0.18, 0), 0.44, 0.44)], einfach("messing", 0.6), 18).p @ dreh(x=90).T + (-0.16, 0.26, -0.09), einfach("messing", 0.6), DICHTE), zylinder((-0.16, 0.26, 0.08), (-0.16, 0.26, 0.20), 0.15, einfach("eisen", 0.7), 9)]
    kette = [ring(0.075, 0.03, einfach("eisen", 0.8), (0.42, 0.28 - 0.16 * i, 0.05), 10) for i in range(5)]
    return f + zahn + kette + [bahn([((0.42, -0.44, 0.05), 0.06, 0.06), ((0.42, -0.62, 0.05), 0.07, 0.07), ((0.28, -0.80, 0.05), 0.07, 0.07), ((0.12, -0.66, 0.05), 0.02, 0.02)], einfach("eisen", 0.7), 7, DICHTE)]


def herz(mitte, breite, tiefe, malen):
    return [Flaeche(f.p, f.malen, DICHTE) for f in m.herz(mitte, breite, tiefe, malen)]


def herzsteinsuche():
    """Lupe über einem Herzstein."""
    return [ring(0.44, 0.075, einfach("messing", 0.75), (-0.12, 0.16, 0.1)), zylinder((0.20, -0.16, 0.1), (0.62, -0.58, 0.1), 0.10, einfach("holz", 0.6), 8), *herz((-0.12, 0.16, 0), 0.56, 0.12, m.leuchtet("herz", 0.65))]


def daunen():
    return [ball((0, 0, 0), (0.74, 0.46, 0.26), einfach("wolle", 0.72), 10, 16, form=0.55), *[quader((x, 0, 0), (0.05, 0.86, 0.50), einfach("flicken", 0.7)) for x in (-0.42, 0.42)]] + versetzt(feder("wolle"), 0.55, (0.10, 0.46, 0.34), (0, 0, -50))


def starker_sud():
    """Kessel über dem Feuer."""
    f = [ball((0, 0, 0), (0.56, 0.46, 0.56), einfach("eisen", 0.4), 10, 16), prisma([((0, 0.28, 0), 0.50, 0.50), ((0, 0.40, 0), 0.56, 0.56)], einfach("eisen", 0.6), 14), prisma([((0, 0.40, 0), 0.46, 0.46), ((0, 0.42, 0), 0.46, 0.46)], m.leuchtet("kristall", 0.75), 14)]
    f += [ball(o, (d, d, d), m.leuchtet("kristall", 0.95), 4, 7) for o, d in (((-0.16, 0.48, 0.2), 0.10), ((0.18, 0.52, 0.1), 0.13), ((0.02, 0.72, 0.1), 0.07))]
    return f + [bahn([((x, -0.72, 0.1), 0.13, 0.13), ((x * 1.15, -0.50, 0.12), 0.09, 0.09), ((x * 0.8, -0.32, 0.4), 0.01, 0.01)], einfach("gold", 0.8), 6, DICHTE) for x in (-0.34, 0.0, 0.34)]


def federbuendel():
    return [f for i, (w, farbe) in enumerate(((32, "flicken"), (-30, "rot"), (0, "wolle"))) for f in versetzt(versetzt(feder(farbe), 1, (0, 0.62, 0)), 1, (0, -0.62, 0.12 * i), (0, 0, w))] + [zylinder((-0.17, -0.60, 0.16), (0.17, -0.60, 0.16), 0.11, einfach("messing", 0.7), 8)]


def laternen():
    return versetzt(rueckzug(), 0.72, (-0.34, 0.14, -0.1)) + versetzt(rueckzug(), 0.72, (0.34, -0.22, 0.1))


def vorhaenge():
    f = [zylinder((-0.80, 0.62, 0), (0.80, 0.62, 0), 0.055, einfach("messing", 0.75), 8)] + [ball((x, 0.62, 0), (0.10, 0.10, 0.10), einfach("messing", 0.85)) for x in (-0.82, 0.82)]
    for s in (-1, 1):
        f += [bahn([((s * (0.12 + 0.17 * i), 0.60, 0.02), 0.10, 0.09), ((s * (0.20 + 0.15 * i), 0.0, 0.04), 0.10, 0.10), ((s * (0.36 + 0.09 * i), -0.25, 0.06), 0.075, 0.08), ((s * (0.30 + 0.14 * i), -0.72, 0.04), 0.11, 0.10)], einfach("rot", 0.62 - 0.12 * (i % 2)), 8, DICHTE) for i in range(4)]
        f.append(quader((s * 0.50, -0.25, 0.10), (0.46, 0.08, 0.20), einfach("gold", 0.6)))
    return f + [ball((0, 0.18, -0.2), (0.15, 0.15, 0.05), einfach("wolle", 0.95), 6, 10)]


def traumfaenger():
    f = [ring(0.46, 0.055, einfach("holz", 0.6), (0, 0.28, 0))]
    ecken = [(0.45 * math.cos(a), 0.28 + 0.45 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 7, endpoint=False)]
    f += [zylinder(ecken[i], ecken[(i + 3) % 7], 0.022, einfach("wolle", 0.9), 5) for i in range(7)] + [ball((0, 0.28, 0.05), (0.09, 0.09, 0.07), einfach("kristall", 0.75))]
    return f + [g for x, y, farbe in ((-0.32, -0.38, "flicken"), (0, -0.52, "wolle"), (0.32, -0.38, "rot")) for g in versetzt(feder(farbe), 0.45, (x, y, 0.05), (0, 0, 180)) + [zylinder((x, y + 0.30, 0), (x, -0.10 if x else -0.18, 0), 0.02, einfach("wolle", 0.8), 5)]]


def kissen():
    """Dickes Kissen mit Zipfeln, quer darüber zwei Streifen."""
    stoff, streifen = einfach("wolle", 0.68), einfach("rot", 0.55)
    f = [ball((0, 0, 0), (0.72, 0.34, 0.52), stoff, 9, 16)]
    f += [brom.zapfen((0.42 * x, 0.02, 0.28 * z), (0.80 * x, 0.10, 0.56 * z), 0.17, stoff, 7, (0, 0, 0), 30, 0.8) for x in (-1, 1) for z in (-1, 1)]
    return f + [ball((x, 0.015, 0), (0.07, 0.345, 0.515), streifen, 9, 10) for x in (-0.26, 0.26)]


def wachposten():
    """Pfahl mit Glocke und Laterne: Von hier aus sieht man, wenn er Schwung holt."""
    holz = einfach("holz", 0.55, 0.3)
    return [zylinder((-0.42, -0.85, 0), (-0.42, 0.80, 0), 0.09, holz, 7), zylinder((-0.52, 0.62, 0), (0.50, 0.62, 0), 0.07, holz, 7), zylinder((-0.42, 0.20, 0), (0.05, 0.60, 0), 0.05, holz, 6)] \
        + versetzt(glocke(), 0.62, (0.28, 0.08, 0)) + [ball((-0.42, -0.10, 0.16), (0.13, 0.17, 0.10), einfach("gold", 0.92), 6, 10)]


def horn():
    """Großes gebogenes Horn mit goldenem Rand und Trageriemen."""
    bein, gold = einfach("wolle", 0.6), einfach("gold", 0.7)
    f = [bahn([((-0.66, 0.42, 0), 0.05, 0.05), ((-0.52, 0.08, 0), 0.10, 0.10), ((-0.20, -0.20, 0), 0.17, 0.17), ((0.20, -0.20, 0.04), 0.25, 0.25), ((0.50, 0.10, 0.10), 0.34, 0.34), ((0.60, 0.42, 0.16), 0.42, 0.42)], bein, 12, DICHTE)]
    f += [bahn([((0.585, 0.34, 0.15), 0.43, 0.43), ((0.615, 0.46, 0.17), 0.45, 0.45)], gold, 12, DICHTE), ball((0.62, 0.48, 0.17), (0.36, 0.05, 0.36), einfach("leder", 0.05), 5, 12)]
    f += [bahn([((-0.24, -0.17, 0), 0.19, 0.19), ((-0.14, -0.22, 0), 0.20, 0.20)], gold, 10, DICHTE), ball((-0.67, 0.46, 0), (0.08, 0.08, 0.08), gold, 6, 8)]
    return f + [bahn([((-0.50, 0.10, 0), 0.03, 0.03), ((-0.20, 0.55, 0.05), 0.03, 0.03), ((0.24, 0.36, 0.2), 0.03, 0.03)], einfach("rot", 0.55), 5, DICHTE)]


def vergoldet(modell):
    """Dasselbe Modell ganz aus Gold, die Teile abwechselnd heller und dunkler."""
    return [Flaeche(f.p, einfach("gold", 0.5 + 0.12 * (i % 4)), DICHTE) for i, f in enumerate(aus(modell))]


def unruhe(stufe):
    """Mondsichel, darunter je Stufe ein roter Tropfen."""
    winkel = np.radians(np.linspace(55, 305, 40))
    dicke = 0.04 + 0.17 * np.sin(np.linspace(0, math.pi, 40))
    f = [ball((0.08 + 0.46 * math.cos(w), 0.20 + 0.46 * math.sin(w), 0), (d, d, d), einfach("gold", 0.75), 5, 8) for w, d in zip(winkel, dicke)]
    return f + [ball(((i - (stufe - 1) / 2) * 0.30, -0.62, 0.1), (0.125, 0.125, 0.125), einfach("rot", 0.75)) for i in range(stufe)]


def elster():
    """Elster von der Seite: dunkel, weißer Bauch, langer Schwanz, Münze im Schnabel."""
    dunkel, hell = einfach("eisen", 0.16), einfach("wolle", 0.95)
    return [ball((0, 0, 0), (0.42, 0.30, 0.28), dunkel), ball((-0.05, -0.10, 0.12), (0.30, 0.20, 0.22), hell), ball((-0.38, 0.28, 0.02), (0.21, 0.20, 0.19), dunkel),
            bahn([((-0.54, 0.28, 0.02), 0.07, 0.07), ((-0.78, 0.22, 0.02), 0.02, 0.02)], einfach("eisen", 0.45), 6, DICHTE), ball((-0.84, 0.16, 0.05), (0.13, 0.13, 0.05), einfach("gold", 0.85)),
            bahn([((0.30, 0.06, 0), 0.13, 0.07), ((0.88, 0.40, 0), 0.05, 0.04)], dunkel, 7, DICHTE), bahn([((-0.10, 0.12, 0.24), 0.05, 0.14), ((0.42, 0.10, 0.20), 0.03, 0.05)], einfach("eisen", 0.4), 6, DICHTE),
            ball((-0.45, 0.33, 0.19), (0.045, 0.045, 0.03), hell, 4, 6), zylinder((-0.04, -0.26, 0), (-0.04, -0.52, 0), 0.03, einfach("eisen", 0.5), 5), zylinder((0.10, -0.26, 0), (0.10, -0.52, 0), 0.03, einfach("eisen", 0.5), 5)]


def medaille(reihe):
    """Runde Medaille mit Stern am roten Band."""
    f = [zylinder((0, -0.22, -0.07), (0, -0.22, 0.07), 0.48, einfach(reihe, 0.45), 18), ring(0.44, 0.06, einfach(reihe, 0.75), (0, -0.22, 0.08), 20)]
    f += [bahn([((0, -0.22, 0.10), 0.10, 0.04), ((0.32 * math.sin(a), -0.22 + 0.32 * math.cos(a), 0.10), 0.015, 0.02)], einfach(reihe, 0.95), 5, DICHTE) for a in np.radians((0, 72, 144, 216, 288))]
    return f + [quader((0.24 * s, 0.46, -0.10), (0.24, 0.66, 0.05), einfach("rot", 0.55), dreh(z=-28 * s)) for s in (-1, 1)]


def zone_bart():
    """Strähnen wie am Kiefer, in der Mitte die längsten."""
    return [brom.zapfen((0.17 * i, 0.42 - 0.03 * i * i, 0.03 * (i % 2)), (0.21 * i, -0.62 + 0.09 * i * i, 0.05), 0.17, einfach("bart", 0.55, 0.4), 6, (0.04 * i, 0, 0), 30, 0.8) for i in (-3, 3, -2, 2, -1, 1, 0)]


def zone_zopf():
    """Geflochtener Zopf mit rotem Band."""
    wolle = einfach("wolle", 0.62, 0.5)
    knoten = [ball((0.30 * math.sin(i * math.pi), 0.62 - 0.27 * i, 0), (0.30 - 0.02 * i, 0.20, 0.24), wolle, 7, 12) for i in range(4)]
    seiten = [ball(((0.13 if i % 2 else -0.13), 0.62 - 0.27 * i, 0.10), (0.24 - 0.015 * i, 0.19, 0.20), wolle, 7, 12) for i in range(4)]
    return knoten + seiten + [zylinder((0, -0.38, 0), (0, -0.50, 0), 0.20, einfach("rot", 0.6), 10)] + [brom.zapfen((0, -0.48, 0), (0.10 * i, -0.88, 0.02), 0.13, wolle, 6, (0, 0, 0), 30, 1.0) for i in (-1.6, 1.6, 0)]


def zone_ohr():
    return [brom.zapfen((-0.05, -0.55, 0), (0.12, 0.72, 0), 0.34, einfach("haut", 0.55), 8, (0.14, 0, 0), 30, 0.7), brom.zapfen((-0.03, -0.40, 0.22), (0.10, 0.45, 0.14), 0.19, einfach("rot", 0.35), 8, (0.10, 0, 0), 30, 0.7),
            ball((-0.02, -0.28, 0.40), (0.10, 0.10, 0.08), einfach("kristall", 0.8))]


def zone_augen():
    """Offenes Auge mit Kristallen darüber und darunter."""
    return versetzt(vorahnung(), 0.85, (0, -0.05, 0)) + versetzt(kristall(), 0.5, (0.48, 0.48, 0.3)) + versetzt(kristall(), 0.36, (-0.52, -0.46, 0.3))


def zone_herz():
    """Herz unter der Brust: die Haut mit Moos, darin schlägt es."""
    return BROM["Brustkorb"] + BROM["Rumpf"][:1] + herz((1.2, 1.55, 2.6), 1.5, 0.5, einfach("herz", 0.62))


BROM = {t[0]: t[3] for t in brom.teile()}
KOPF = BROM["Gesicht"]

SYMBOLE = {
    "hacke": (lambda: aus(m.hacke()), (8, -22, 0)), "bohrer": (lambda: aus(m.bohrer()), (12, -30, 0)), "wagen": (lambda: aus(m.wagen()), (22, -30, 0)), "daempfer": (lambda: aus(m.daempfer()), (18, -28, 0)),
    "kletterseil": (kletterseil, (10, -20, 0)), "seilbahn": (seilbahn, (14, -24, 0)),
    "glocke": (glocke, (8, 0, -10)), "spieluhr": (spieluhr, (20, -20, 0)), "bohrkopf": (bohrkopf, (10, 0, -38)), "oel": (oel, (12, 0, 0)), "handschuhe": (handschuhe, (4, -14, 12)),
    "grosse_wagen": (lambda: aus(m.wagen(), "Kasten") + [ball((0.17 * x, 0.44 + 0.15 * y, 0.10 * z), (0.13, 0.11, 0.12), m.gold, 4, 6, 0.5, m=dreh(20 * x + 50 * y, 40 * z, 30)) for y in range(4) for x in range(-2 + y // 2, 3 - y // 2) for z in ((-1, 1) if y < 2 else (0,))], (16, -30, 0)),
    "leise_raeder": (lambda: rad(m.streifen("wolle", "flicken", 0, 0.22), 0.20), (6, -30, 0)), "schnelle_raeder": (lambda: rad(einfach("gold", 0.62), 0.11, "rot"), (6, -30, 0)),
    "netze": (netze, (6, -12, 0)), "vorahnung": (vorahnung, (0, -8, 0)), "seufzer": (seufzer, (0, -24, 0)), "zweite_spieluhr": (zweite_spieluhr, (8, -22, 0)),
    "zone_kopf": (lambda: list(KOPF), (0, 0, 60)), "zone_hand": (lambda: BROM["Hand"] + BROM["Finger"], (52, 0, -90)),
    "zone_schulter": (lambda: BROM["Schulter"], (0, 0, 0)), "zone_brustkorb": (lambda: BROM["Brustkorb"] + BROM["Rumpf"][:1], (0, 0, 0)), "zone_bein": (lambda: BROM["Beine"][:7], (0, -35, 0)),
    "zone_bart": (zone_bart, (0, 0, 0)), "zone_zopf": (zone_zopf, (0, 0, 18)), "zone_ohr": (zone_ohr, (0, -14, -8)), "zone_augen": (zone_augen, (0, 0, 0)), "zone_herz": (zone_herz, (0, 0, 0)),
    "sammler": (lambda: aus(m.sammler()), (12, 150, 0)), "taktbohrer": (lambda: aus(m.taktbohrer()), (12, -26, 0)), "klemmkeil": (lambda: aus(m.klemmkeil()), (14, -28, 0)),
    "schlafmittel": (schlafmittel, (8, -14, 8)), "feder": (feder, (0, -10, -32)), "zweite_hacke": (zweite_hacke, (0, 0, 0)), "kristallmeissel": (kristallmeissel, (6, -14, 0)), "filzmantel": (filzmantel, (10, 0, -30)),
    "taktgeber": (taktgeber, (8, -22, 0)), "aderlampe": (aderlampe, (10, -28, 0)), "tiefe_adern": (lambda: aus(m.ader()), (50, 0, 0)), "diamantkopf": (diamantkopf, (10, 0, -38)), "tiefe_kaesten": (tiefe_kaesten, (22, -30, 0)),
    "atemtakt_raeder": (atemtakt_raeder, (4, -20, 0)), "doppelseil": (doppelseil, (6, -26, 0)), "sammelkorb": (sammelkorb, (24, -14, 0)), "fangtuch": (fangtuch, (24, -16, 0)), "hebewerk": (hebewerk, (4, -18, 0)),
    "herzsteinsuche": (herzsteinsuche, (0, -8, 0)), "daunen": (daunen, (10, -14, -8)), "starker_sud": (starker_sud, (20, 0, 0)), "federbuendel": (federbuendel, (0, -8, 0)), "laternen": (laternen, (6, 0, 4)),
    "horn": (horn, (14, -10, 0)), "kissen": (kissen, (28, -24, 0)), "wachposten": (wachposten, (4, -16, 0)), "vorhaenge": (vorhaenge, (0, 0, 0)), "traumfaenger": (traumfaenger, (0, -10, 0)),
    "goldene_wagen": (lambda: vergoldet(m.wagen()), (22, -30, 0)), "goldene_bohrer": (lambda: vergoldet(m.bohrer()), (12, -30, 0)), "goldenes_lager": (lambda: vergoldet(m.lager()), (16, -28, 0)),
    "elster": (elster, (6, -14, 0)), **{f"unruhe_{i}": (lambda i=i: unruhe(i), (0, -10, 0)) for i in range(1, 6)},
    "medaille_gold": (lambda: medaille("gold"), (0, 0, 0)), "medaille_silber": (lambda: medaille("eisen"), (0, 0, 0)), "medaille_bronze": (lambda: medaille("bart"), (0, 0, 0)),
    "gold": (lambda: aus(m.haufen()), (20, 0, 0)), "rueckzug": (rueckzug, (6, 0, 8)),
}
KLEIN = {"muenze": (muenze, (0, -18, 0)), "herzstein": (lambda: herz((0, 0, 0), 1.0, 0.3, einfach("herz", 0.62)), (0, -12, 0)), "kristall": (kristall, (8, -12, 0)), "schloss": (schloss, (4, -10, 0)), "haken": (haken, (0, 0, 0))}


def lidschatten():
    """Geschlossene Augen für das Gesicht, sonst wären dort Löcher."""
    f = []
    for s in (-1, 1):
        ort = brom.im_gesicht(brom.AUGE_R * s, brom.AUGE_U, brom.AUGE_Z - 0.24)
        f.append(ball(ort, (0.46, 0.46, 0.46), einfach("haut", 0.42), 8, 14))
    return f


def programmsymbol():
    """Broms Kopf mit einem offenen Auge vor der Nacht. Wird zum Symbol von Fenster und Programmdatei."""
    auge = brom.im_gesicht(-brom.AUGE_R, brom.AUGE_U, brom.AUGE_Z - 0.24)
    pupille = (auge[0], auge[1], auge[2] + 0.48)
    kopf = rendern(list(KOPF) + lidschatten() + [ball(auge, (0.52, 0.52, 0.52), einfach("gold", 0.75), 10, 18), ball(pupille, (0.09, 0.36, 0.12), einfach("leder", 0), 6, 10)], (0, 0, 60), 58, 0)
    grund = np.zeros((64, 64, 4), np.uint8)
    y, x = np.mgrid[:64, :64]
    ecke = np.hypot(np.maximum(np.abs(x - 31.5) - 21.5, 0), np.maximum(np.abs(y - 31.5) - 21.5, 0)) <= 10
    grund[ecke] = (24, 30, 62, 255)
    bild = Image.fromarray(grund)
    bild.alpha_composite(Image.fromarray(kopf), (3, 3))
    bild.resize((256, 256), Image.NEAREST).save(WURZEL / "game" / "icon.png", optimize=True)


def ilse_symbol():
    """Ilses Kopf. Sie hat eigene Farbreihen, deshalb wird sie zuletzt gemalt."""
    import ilse
    bild = rendern(ilse.kopf(), (0, 0, 60), 36)
    Image.fromarray(bild).resize((72, 72), Image.NEAREST).save(ZIEL / "symbol_ilse.png", optimize=True)


def orm_symbole():
    """Orms Kopf und sein Rücken, ebenfalls mit eigenen Farbreihen. brom.py beginnt dafür noch einmal von vorn."""
    import importlib
    importlib.reload(brom)
    import orm
    REIHEN.update(brom.REIHEN)
    hinten = {t[0]: t[3] for t in orm.von_hinten()}
    for name, form, blick in (("orm", orm.kopf(), (0, 0, 60)), ("zone_ruecken", hinten["Brustkorb"], (14, 0, 0))):
        Image.fromarray(rendern(form, blick, 36)).resize((72, 72), Image.NEAREST).save(ZIEL / f"symbol_{name}.png", optimize=True)


def main():
    wahl = sys.argv[1:]
    ZIEL.mkdir(parents=True, exist_ok=True)
    if not wahl or "programm" in wahl:
        programmsymbol()
    for menge, groesse in ((SYMBOLE, 36), (KLEIN, 16)):
        for name, (form, blick) in menge.items():
            if wahl and name not in wahl:
                continue
            flaechen = form() + (lidschatten() if name == "zone_kopf" else [])
            bild = rendern(flaechen, blick, groesse)
            Image.fromarray(bild).resize((groesse * 2,) * 2, Image.NEAREST).save(ZIEL / f"symbol_{name}.png", optimize=True)
    if not wahl or "ilse" in wahl:
        ilse_symbol()
    if not wahl or "orm" in wahl:
        orm_symbole()


if __name__ == "__main__":
    main()
