#!/usr/bin/env python3
"""Baut Orm als zwei Blockbench-Projekte. Körper und Maße wie bei Brom (brom.py), damit Wege, Zonen und Aufstehen für alle gelten.
Eigen sind Farben, Schlafanzug und der Kopf mit der Schlafmütze. „orm_ruecken“ enthält nur die Teile, die nach dem Umdrehen anders aussehen.
Eigener Code, keine KI-Modelle.

    py -3 tools/modelle/orm.py <zielordner>
    py -3 tools/modelle/ausgeben.py <ordner> game/assets/modelle orm orm_ruecken
"""
import math
import sys
from pathlib import Path

import numpy as np

import brom as m
from brom import AUGE_R, AUGE_U, KOPF, R, U, Z, bahn, einfach, farben, glocke, rauschen, stufe, zapfen, zufall

m.REIHEN |= {
    "haut": farben("1a202a", "2a3441", "40505f", "5a6d7b", "788b96", "9aabb1", "c0cdcc"),
    "rosig": farben("2a2032", "443049", "684661", "8a5e76", "a97e8d", "c6a2a9", "dfc8c6"),
    "moos": farben("29110f", "491d19", "6e2e23", "934430", "b26244", "cb8a64", "e3b691"),
    "hose": farben("3a3630", "5b554b", "80786a", "a39a88", "c0b8a4", "d8d1be", "ece7d8"),
    "band": farben("141c38", "1f2d55", "2e4275", "435c94", "6279ae", "8b9dc6", "b9c5de"),
    "bart": farben("2e3138", "4b5058", "6f757c", "969b9f", "b8bcbd", "d5d7d4", "efeee6"),
    "kristall": farben("0f3a52", "17608a", "2389bd", "3fb2e0", "74d3f2", "aee9fb", "e2fbff"),
}


def streifen(k, wo, breite=0.30):
    """Schlafanzugstoff: helle und blaue Streifen quer zu „wo“."""
    return ((wo / breite) % 1) < 0.42


def hose(k, flicken=()):
    reihe, hell = ROH_HOSE(k, ())
    blau = streifen(k, k.p[..., 0] + 0.10 * (rauschen(k.p, 1.3) - 0.5)) & (reihe == "hose")
    reihe[blau] = "band"
    return reihe, hell


def gesicht(k):
    reihe, hell = m.haut(k, 0, 0.72)
    d = k.p - KOPF
    r, u, z = d @ R, d @ U, d[..., 2]
    a, vorn = abs(r), z > 0.35
    n = rauschen(k.p, 5) - 0.5
    reihe[vorn & (glocke(a, u, 0.92, -0.25, 0.36, 0.26) + 0.4 * n > 0.5)] = "rosig"
    hoehle = np.hypot((a - AUGE_R) / 0.60, (u - AUGE_U) / 0.52)
    hell = np.where(vorn, hell - 0.24 * (1 - stufe(hoehle, 0.6, 1.1)), hell)  # tiefe Ringe, er träumt viel
    # Offener Mund, er schnarcht
    mund = vorn & (np.hypot(r / 0.40, (u + 0.98) / 0.17) < 1)
    reihe[mund] = "rosig"
    hell = np.where(mund, 0.04 + 0.2 * (u < -1.04), hell)
    return reihe, hell


def muetze_farbe(k):
    d = k.p - KOPF
    reihe = np.full(k.p.shape[:-1], "hose", object)
    hell = m.grund(k) + 0.05 * (((k.ij[0] + k.ij[1]) % 3 == 0) * 1.0 - 0.3)
    reihe[streifen(k, d @ U, 0.42)] = "band"
    return reihe, hell


def zipfel_farbe(k):
    reihe = np.full(k.p.shape[:-1], "hose", object)
    reihe[(k.v * 6) % 1 < 0.42] = "band"
    return reihe, m.grund(k)


def kopf():
    f = [m.Flaeche(m.kopf_form(), gesicht, 40)]
    g = m.im_gesicht
    # Lange Nase, die beim Schlafen zur Seite hängt
    f.append(bahn([(g(0, 0.62, 1.22), 0.17, 0.14), (g(0, 0.30, 1.38), 0.21, 0.19), (g(0.03, -0.02, 1.58), 0.27, 0.27), (g(0.08, -0.34, 1.74), 0.33, 0.36), (g(0.12, -0.58, 1.66), 0.27, 0.32), (g(0.12, -0.68, 1.52), 0.12, 0.18)],
                  m.nase_farbe, 12, 44))
    for s in (-1, 1):
        for i in range(5):  # buschige Brauen
            t = i / 4
            f.append(zapfen(g((0.18 + 0.74 * t) * s, 0.66 + 0.16 * math.sin(t * 3), 1.42 - 0.34 * t), g((0.50 + 0.80 * t) * s, 0.80 - 0.10 * t, 1.56 - 0.44 * t), 0.17,
                            einfach("bart", 0.60, 0.35), 6, 0.05 * Z, 34, 0.9))
        for i in range(4):  # Schnurrbart, fällt über die Mundwinkel
            f.append(zapfen(g((0.10 + 0.13 * i) * s, -0.70 + 0.02 * i, 1.50 - 0.09 * i), g((0.62 + 0.24 * i) * s, -1.36 + 0.17 * i, 1.32 - 0.12 * i), 0.19,
                            einfach("bart", 0.60, 0.40), 6, 0.12 * Z, 32, 0.9))
        lang = 1.0 if s < 0 else 0.62
        f.append(bahn([(g(1.15 * s, 0.00, 0.10), 0.20, 0.36), (g(1.45 * s, -0.02, 0.22), 0.14, 0.58), (g((1.45 + 0.28 * lang) * s, -0.02, 0.26), 0.11, 0.62), (g((1.45 + 0.52 * lang) * s, 0.02, 0.20), 0.09, 0.46),
                       (g((1.45 + 0.68 * lang) * s, 0.06, 0.08), 0.05, 0.18)], m.ohr_farbe, 8, 40, start=0))
    # Schlafmütze: Hülle um den Oberkopf, umgeschlagener Rand, der Zipfel fällt hinter dem Scheitel zu Boden
    raster = []
    for ring in m.kopf_form(26, 34):
        d = np.array(ring) - KOPF
        u, z = d @ U, d[:, 2]
        dick = stufe(u - (0.98 - 0.35 * stufe(-z, -0.2, 0.6)), -0.05, 0.12)
        raster.append(KOPF + d * (0.93 + 0.20 * dick)[:, None])
    f.append(m.Flaeche(raster, muetze_farbe, 34))
    rand = []
    for w in np.linspace(0, 2 * math.pi, 21):
        r, z = 1.30 * math.cos(w), 1.12 * math.sin(w)
        rand.append((g(r, 0.98 - 0.35 * float(stufe(np.array(-z), -0.2, 0.6)), z), 0.15, 0.15))
    f.append(bahn(rand, einfach("hose", 0.72), 7, 34, spitze=(False, False)))
    f.append(bahn([(g(-0.05, 1.30, 0), 0.95, 0.95), (g(-0.15, 1.95, 0.05), 0.74, 0.74), ((8.25, 2.45, 0.25), 0.50, 0.50), ((8.62, 1.85, 0.55), 0.36, 0.36), ((8.62, 1.20, 0.85), 0.26, 0.26), ((8.45, 0.62, 1.10), 0.18, 0.18)],
                  zipfel_farbe, 14, 30))
    bommel = m.halbkugel(0.36, einfach("bart", 0.72, 0.3), 8, 12, voll=True)
    bommel.p = bommel.p + np.array([8.40, 0.36, 1.16])
    return f + [bommel]


def ruecken(k):
    """Rücken: Wirbel in der Mitte, Schulterblätter, viel Herbstlaub."""
    reihe, hell = m.haut(k, 0.90)
    x, y, z = np.moveaxis(k.p, -1, 0)
    for blatt in ((2.55, 0.75), (2.55, -1.05)):
        d = np.hypot((x - blatt[0]) / 0.75, (z - blatt[1]) / 0.42)
        hell = np.where((k.n[..., 1] > 0.3) & (abs(d - 1) < 0.10), hell - 0.2, hell)
    rippe = (k.n[..., 2] > 0.35) & (abs(((x + 0.25 * y) / 0.52) % 1 - 0.5) < 0.07) & (x > -0.5) & (x < 2.6)
    return reihe, np.where(rippe, hell - 0.13, hell)


def wirbel(hoehe_bei):
    """Steinplatten auf dem Rückgrat, dazwischen Kristalle. Sie stehen hinter den Plätzen der Maschinen."""
    f = []
    for i in range(10):
        x = -0.75 + 0.46 * i
        y = hoehe_bei(x, -0.62) - 0.08
        hoch = 0.40 + 0.20 * math.sin(math.pi * i / 9) + 0.05 * (i % 2)
        f.append(bahn([((x, y, -0.62), 0.26, 0.13), ((x + 0.05, y + hoch * 0.6, -0.64), 0.19, 0.10), ((x + 0.16, y + hoch, -0.66), 0.05, 0.03)], einfach("haut", 0.62, 0.3), 5, 28))
        if i % 3 == 1:
            for dx, dz, h in ((0.20, 0.10, 0.34), (0.30, -0.02, 0.24)):
                f.append(bahn([((x + dx, y, -0.55 + dz), 0.07, 0.07), ((x + dx + 0.04, y + h, -0.53 + dz), 0.06, 0.06), ((x + dx + 0.06, y + h + 0.12, -0.52 + dz), 0.005, 0.005)], einfach("kristall", 0.62, 0.2), 5, 34))
    return f


def von_hinten():
    """Rumpf, Beine und Brustkorb, wenn er auf dem Bauch liegt. Die Schnalle fehlt, die Zehen zeigen nach unten."""
    vorn = m.brust
    m.brust = ruecken
    teile = [t for t in m.teile() if t[0] in ("Rumpf", "Beine", "Brustkorb")]
    m.brust = vorn
    ergebnis = []
    for name, dreh, winkel, flaechen, gruppe in teile:
        if name == "Rumpf":
            flaechen = [f for f in flaechen if not (f.p[..., 0].max() < -1.2 and f.p[..., 0].min() > -2.6 and f.p[..., 2].min() > 0.3)]
        if name == "Beine":
            for f in flaechen:
                if f.p[..., 0].max() < -8.05:
                    f.p[..., 1] = 2.10 - f.p[..., 1]
                    f.p = f.p[:, ::-1]
        if name == "Brustkorb":
            flaechen = flaechen + wirbel(m.hoehe(flaechen))
        ergebnis.append((name, dreh, winkel, flaechen, gruppe))
    return ergebnis


ROH_HOSE = m.hose
m.hose, m.kopf = hose, kopf

if __name__ == "__main__":
    ordner = Path(sys.argv[1])
    m.bauen(ordner / "orm.bbmodel", "orm", m.teile(), [m.ATLAS, (1024, 1024)], ("Kopf", (4.6, 0.8, -0.3)))
    m.bauen(ordner / "orm_ruecken.bbmodel", "orm_ruecken", von_hinten(), [(1024, 256), m.ATLAS, (1024, 1024)])
