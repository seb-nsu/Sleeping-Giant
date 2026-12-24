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
    "gold": (lambda: aus(m.haufen()), (20, 0, 0)), "rueckzug": (rueckzug, (6, 0, 8)),
}
KLEIN = {"muenze": (muenze, (0, -18, 0)), "kristall": (kristall, (8, -12, 0)), "schloss": (schloss, (4, -10, 0)), "haken": (haken, (0, 0, 0))}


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


if __name__ == "__main__":
    main()
