#!/usr/bin/env python3
"""Baut Ilse als Blockbench-Projekt. Körper und Maße wie bei Brom (brom.py), damit Wege, Zonen und Aufstehen für beide gelten.
Eigen sind Farben, Goldadern, Zeichen und der Kopf mit dem Zopf. Eigener Code, keine KI-Modelle.

    py -3 tools/modelle/ilse.py <ziel.bbmodel>
    py -3 tools/modelle/ausgeben.py <ordner> game/assets/modelle ilse
"""
import math
import sys
from pathlib import Path

import numpy as np

import brom as m
from brom import AUGE_R, AUGE_U, KOPF, R, U, Z, bahn, einfach, farben, glocke, rauschen, stufe, zapfen, zellen, zufall

m.REIHEN |= {
    "haut": farben("2b1c1c", "46302b", "664839", "876149", "a57d5e", "c09a77", "d8ba98"),
    "rosig": farben("33181c", "57292c", "7e3f3d", "a35a50", "bf7a68", "d59c85", "e8bfa6"),
    "moos": farben("191a2b", "2b2a47", "443a66", "655088", "8b6aa8", "b38cc4", "dab8dd"),
    "hose": farben("0f1a22", "182b35", "24404a", "33585f", "487376", "658f8c", "8aada5"),
    "flicken": farben("33200e", "573715", "80531d", "a87428", "c8963b", "deb75e", "efd691"),
    "bart": farben("2a2a38", "444558", "666878", "8b8e9a", "aeb1b8", "cdcfd1", "e9e9e4"),
    "hemd": farben("2a2420", "463b32", "645646", "82735d", "a09177", "bbae92", "d5cbb1"),
    "band": farben("3a0f18", "601a24", "8a2a30", "b0423d", "cd6350", "e28a6c", "f2b594"),
}


def haut(k, moos=0.72, risse=0.5):
    """Wie Broms Haut, aber in den Rissen steht Gold: Bei ihr liegen viele Adern frei."""
    reihe = np.full(k.p.shape[:-1], "haut", object)
    hell = m.grund(k)
    z = zellen(k.p + 0.25 * rauschen(k.p, 2)[..., None], 1.3)
    wo = rauschen(k.p + 5, 0.9)
    hell = hell - np.where((z < 0.085) & (wo > risse), 0.18, 0)
    ader = (z < 0.045) & (wo > risse + 0.04)
    hell = np.where(ader, 0.5 + 0.7 * (rauschen(k.p, 6) - 0.4), hell)
    fleck = zufall(k.p * 13)
    hell = hell + np.where(fleck > 0.965, -0.12, 0) + np.where(fleck < 0.02, 0.1, 0)
    hell = m.bemoost(k, reihe, hell, moos) if moos else hell
    reihe[ader & (reihe == "haut")] = "gold"
    return reihe, hell


def hemd(k):
    """Leinenhemd, von Heide überwachsen. Durch die Risse sieht man Haut und Goldadern."""
    reihe, hell = haut(k, 0, 0.36)
    x, y, z = np.moveaxis(k.p, -1, 0)
    riss = rauschen(k.p * [1.0, 1.5, 1.0] + 3, 1.25) + 0.10 * (rauschen(k.p, 7) - 0.5)
    stoff = riss < 0.72
    falte = np.sin(x * 4 + 3 * rauschen(k.p, 1.1) + y * 1.4)
    tuch = m.grund(k) + 0.04 * (((k.ij[0] + k.ij[1]) % 2 == 0) * 1.0 - 0.5) + 0.09 * stufe(falte, 0.5, 1) - 0.09 * stufe(-falte, 0.6, 1)
    reihe[stoff] = "hemd"
    hell = np.where(stoff, tuch, hell - 0.04)
    hell = np.where((riss >= 0.70) & stoff, 0.14, hell)
    return reihe, m.bemoost(k, reihe, hell, 0.80)


def rumpf(k):
    reihe, hell = ROH(k)
    r2, h2 = hemd(k)
    x = k.p[..., 0]
    oben = (x > -1.6) & (x < 2.5)
    reihe[oben] = r2[oben]
    return reihe, np.where(oben, h2, hell)


def arm(k):
    """Auf dem Oberarm eine Blüte statt Broms Spirale."""
    reihe, hell = haut(k, 0.80)
    d = k.p - np.array([3.25, 1.05, 1.9])
    r, w = np.hypot(d[..., 0], d[..., 1]), np.arctan2(d[..., 1], d[..., 0])
    rand = 0.30 + 0.20 * abs(np.cos(2.5 * w))
    da = (k.n[..., 2] > 0.2) & ((abs(r - rand) < 0.035) | (abs(r - 0.12) < 0.03) | ((r > 0.16) & (r < rand) & (abs(np.cos(2.5 * w)) > 0.985)))
    reihe[da] = "band"
    return reihe, np.where(da, 0.30, hell)


def gesicht(k):
    reihe, hell = haut(k, 0, 0.70)
    d = k.p - KOPF
    r, u, z = d @ R, d @ U, d[..., 2]
    a, vorn = abs(r), z > 0.35
    n = rauschen(k.p, 5) - 0.5
    reihe[vorn & (glocke(a, u, 0.88, -0.28, 0.40, 0.28) + 0.4 * n > 0.42)] = "rosig"
    hoehle = np.hypot((a - AUGE_R) / 0.58, (u - AUGE_U) / 0.50)
    hell = np.where(vorn, hell - 0.18 * (1 - stufe(hoehle, 0.6, 1.1)), hell)
    # Sommersprossen
    hell = np.where(vorn & (abs(u + 0.12) < 0.2) & (a < 1.0) & (zufall(k.p * 17) > 0.9), hell - 0.2, hell)
    # Voller Mund, im Schlaf leicht nach oben gezogen
    linie = u - (-0.80 + 0.22 * r ** 2 + 0.03 * np.cos(r * 12))
    voll = np.sqrt(np.clip(1 - (a / 0.46) ** 2, 0, 1))
    lippe = vorn & (linie < 0.085 * voll) & (linie > -0.135 * voll)
    reihe[lippe] = "rosig"
    hell = np.where(lippe, 0.40 + 0.3 * n - 0.4 * np.minimum(linie, 0), hell)
    hell = np.where(vorn & (a < 0.50) & (abs(linie) < 0.028), 0.05, hell)
    # Drei gemalte Punkte auf der Stirn
    for i in (-1, 0, 1):
        punkt = vorn & (np.hypot(r - 0.24 * i, u - 0.98 - 0.05 * (i == 0)) < 0.065)
        reihe[punkt] = "band"
        hell = np.where(punkt, 0.4, hell)
    return reihe, hell


def zopf_farbe(k):
    """Geflochten: schräge Strähnen, die von beiden Seiten in die Mitte laufen."""
    reihe = np.full(k.p.shape[:-1], "bart", object)
    h = k.ij[1] / k.ij[1].max()
    s = (k.v * 13 + 1.6 * abs(((h * 4) % 2) - 1)) % 1
    return reihe, 0.26 + 0.45 * np.sin(s * math.pi) + 0.25 * (k.ao - 0.6) + 0.12 * k.n[..., 1] + 0.18 * (rauschen(k.p, 11) - 0.5)


def haar_farbe(k):
    """Strähnen vom Scheitel nach außen, in der Mitte der Scheitel."""
    reihe = np.full(k.p.shape[:-1], "bart", object)
    r = (k.p - KOPF) @ R
    z = k.p[..., 2]
    straehne = zufall(np.stack([np.floor((k.p - KOPF) @ U * 13 + 1.5 * rauschen(k.p, 2) + 5 * abs(r)), 0 * r, 0 * r], -1))
    hell = 0.50 + 0.42 * (straehne - 0.5) + 0.3 * (k.ao - 0.6) + 0.14 * k.n[..., 1] + 0.12 * (rauschen(k.p, 9) - 0.5)
    return reihe, np.where((abs(r + 0.10) < 0.03) & (z > -0.4), 0.05, hell)


def haube():
    """Haare als Hülle um den Kopf. Unter dem Haaransatz liegt sie im Kopf und ist nicht zu sehen."""
    raster = []
    for ring in m.kopf_form(26, 34):
        d = np.array(ring) - KOPF
        r, u, z = d @ R, d @ U, d[:, 2]
        ansatz = 0.86 - 0.55 * stufe(abs(r), 0.35, 1.15) - 1.6 * stufe(-z, -0.35, 0.35)
        dick = stufe(u - ansatz, -0.05, 0.16)
        welle = 0.025 * np.sin(u * 16 + 6 * abs(r))
        raster.append(KOPF + d * (0.93 + (0.19 + welle) * dick)[:, None])
    return m.Flaeche(raster, haar_farbe, 34)


def kopf():
    f = [m.Flaeche(m.kopf_form(), gesicht, 40)]
    g = m.im_gesicht
    # Kleinere, runde Nase
    f.append(bahn([(g(0, 0.55, 1.20), 0.12, 0.11), (g(0, 0.25, 1.32), 0.15, 0.14), (g(0, 0.0, 1.46), 0.21, 0.21), (g(0, -0.20, 1.54), 0.27, 0.29), (g(0, -0.36, 1.46), 0.20, 0.25), (g(0, -0.43, 1.36), 0.10, 0.16)],
                  m.nase_farbe, 12, 44))
    for s in (-1, 1):
        for i in range(4):
            t = i / 3
            f.append(zapfen(g((0.16 + 0.70 * t) * s, 0.70 + 0.14 * math.sin(t * 3), 1.40 - 0.34 * t), g((0.50 + 0.70 * t) * s, 0.78 + 0.08 * t, 1.42 - 0.44 * t), 0.12 - 0.012 * i,
                            einfach("bart", 0.55, 0.35), 6, 0.04 * Z, 34, 0.9))
    for s, lang in ((-1, 0.85), (1, 0.5)):
        f.append(bahn([(g(1.15 * s, 0.00, 0.10), 0.20, 0.34), (g(1.42 * s, 0.05, 0.22), 0.13, 0.50), (g((1.42 + 0.28 * lang) * s, 0.12, 0.26), 0.10, 0.52), (g((1.42 + 0.55 * lang) * s, 0.24, 0.20), 0.08, 0.38),
                       (g((1.42 + 0.80 * lang) * s, 0.40, 0.08), 0.05, 0.18), (g((1.42 + 0.92 * lang) * s, 0.48, 0.0), 0.02, 0.05)], m.ohr_farbe, 8, 40, start=0))
        # Ohrring
        mitte = g(1.36 * s, -0.52, 0.42)
        f.append(bahn([(mitte + 0.17 * (math.cos(w) * U + math.sin(w) * R), 0.045, 0.045) for w in np.linspace(0, 2 * math.pi, 9)], einfach("messing", 0.75), 5, 40, spitze=(False, False)))
    f.append(haube())
    # Der Zopf fällt an der unteren Seite zum Boden und liegt davor. Dort stehen die Maschinen.
    weg = [((7.35, 1.05, 0.55), 0.34), ((7.55, 0.62, 1.15), 0.38), ((7.40, 0.40, 1.80), 0.42), ((6.95, 0.38, 2.25), 0.43), ((6.35, 0.38, 2.42), 0.43), ((5.75, 0.37, 2.45), 0.42),
           ((5.30, 0.36, 2.43), 0.40), ((5.0, 0.34, 2.38), 0.36)]
    ringe = []
    for (a, da), (b, db) in zip(weg, weg[1:]):  # Knoten: abwechselnd dick und dünn
        a, b = np.array(a), np.array(b)
        ringe += [(a, da, da * 1.1), (a * 0.5 + b * 0.5, (da + db) * 0.43, (da + db) * 0.47)]
    ringe.append((np.array(weg[-1][0]), 0.30, 0.32))
    f.append(bahn(ringe, zopf_farbe, 12, 34, form=2.3))
    f.append(bahn([((4.97, 0.33, 2.38), 0.36, 0.38), ((4.80, 0.32, 2.37), 0.35, 0.37)], einfach("band", 0.55), 10, 34))
    for i in range(5):
        w = math.radians(72 * i)
        f.append(zapfen((4.82, 0.30, 2.37), (4.42, 0.22 + 0.13 * math.sin(w), 2.40 + 0.24 * math.cos(w)), 0.15, einfach("bart", 0.5, 0.4), 5, (0, 0, 0), 30, 1.0))
    # Heideblüten im Haar
    for r, u, z in ((-0.80, 1.12, 0.95), (-1.08, 0.80, 0.80), (-0.48, 1.38, 0.86)):
        ort = g(r, u, z)
        for i in range(5):
            w = math.radians(72 * i)
            f.append(zapfen(ort, ort + 0.24 * (math.cos(w) * U + math.sin(w) * R) + 0.10 * Z, 0.075, einfach("moos", 0.85), 5, (0, 0, 0), 36, 1.3))
        f.append(m.halbkugel(0.08, einfach("gold", 0.8), 3, 6))
        f[-1].p = f[-1].p + ort + 0.08 * Z
    return f


ROH = m.rumpf_farbe
m.haut, m.brust, m.arm, m.kopf, m.rumpf_farbe = haut, hemd, arm, kopf, rumpf

if __name__ == "__main__":
    m.bauen(Path(sys.argv[1]), "ilse", m.teile(), [m.ATLAS, (1024, 1024)], ("Kopf", (4.6, 0.8, -0.3)))
