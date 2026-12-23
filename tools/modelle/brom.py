#!/usr/bin/env python3
"""Baut Brom als Blockbench-Projekt: Form aus Ringen, Textur Bildpunkt für Bildpunkt gemalt. Eigener Code, keine KI-Modelle.

    py -3 tools/modelle/brom.py <ziel.bbmodel>

Danach in Blockbench öffnen, nach Belieben nachbearbeiten und als glTF (binär, Texturen eingebettet) nach
game/assets/modelle/brom.glb ausgeben. Achtung: Ein neuer Lauf überschreibt Änderungen, die in Blockbench gemacht wurden.

Maße in Metern, Achsen wie in Godot: x nach rechts zum Kopf, y nach oben, z zur Kamera. Brom liegt auf dem Rücken und dreht
das Gesicht zur Kamera. Bewegliche Teile sind eigene Netze mit passendem Drehpunkt, siehe game/src/GiantView.cs.
Braucht numpy und Pillow.
"""
import base64
import io
import json
import math
import sys
import uuid
from pathlib import Path

import numpy as np
from PIL import Image

EINHEIT = 16  # Blockbench-Einheiten je Meter
ATLAS = (1024, 512)
RNG = np.random.default_rng(7)


def farben(*hexe):
    return np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in hexe], float)


# Farbreihen von dunkel nach hell. Gemalt wird nur mit diesen Farben.
REIHEN = {
    "haut": farben("232a2b", "36413f", "4b5a53", "647466", "808f78", "9da88a", "b9bf9f"),
    "rosig": farben("2c2627", "4a3636", "6b4a45", "8a6257", "a67d6b", "bf9a83", "d3b59c"),
    "moos": farben("16241a", "22381f", "325027", "476b2e", "608739", "7fa348", "a0bd60"),
    "hose": farben("1c1513", "2f221c", "443127", "5b4333", "735741", "8c6e52", "a58865"),
    "flicken": farben("141b26", "202c3b", "2f4153", "43596b", "5a7382", "758d97", "93a8ab"),
    "leder": farben("120c0a", "1f1410", "311f17", "452d1f", "5c3e2a", "755239", "8f6a4b"),
    "eisen": farben("15181d", "252a31", "3a414a", "535c66", "707a83", "929ba1", "b7bebf"),
    "bart": farben("2b1510", "4a2418", "6e3820", "934f2a", "b36a38", "cd8a50", "e2ae78"),
    "messing": farben("2a1c0c", "4f3712", "7a581c", "a67c2a", "cda03c", "e8c25c", "f8e39a"),
    "horn": farben("3a3025", "5b4c38", "7d6b4e", "a08d69", "bfae88", "d9cba6", "ece2c3"),
    "auge": farben("4a3a24", "7a6236", "ab8f52", "d0b878", "e6d59c", "f2e7bd", "faf4da"),
    "nadel": farben("0c1a18", "12271f", "1a3728", "254a32", "33603d", "467849", "5f9058"),
    "rot": farben("2a0f10", "4c1715", "74231b", "9c3524", "bf5030", "d87848", "eda877"),
    "gold": farben("5a3208", "8a5410", "b97a18", "e0a024", "f7c53c", "ffe070", "fff6bd"),
    "holz": farben("24140c", "3c2314", "583620", "774c2c", "956740", "b18557", "cda878"),
    "stein": farben("1d2126", "31373d", "485057", "616a70", "7d868a", "9ba2a3", "bcc0bd"),
    "wolle": farben("4a4038", "6b5f52", "8c7e6c", "aa9c86", "c5b8a0", "ddd2bb", "f0e8d6"),
    "gesicht": farben("4a2418", "743c28", "9c5a3e", "c07c58", "d99a74", "ebb893", "f8d5b6"),
    "pilz": farben("35100c", "571a12", "7c281a", "a03a24", "bf5233", "d87a55", "edb394"),
}
BAYER = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + 0.5) / 16


# ---------- Rauschen ----------

def zufall(p):
    p = np.floor(p).astype(np.int64)
    h = (p[..., 0] * 374761393 + p[..., 1] * 668265263 + p[..., 2] * 2147483647) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF) / 65535


def rauschen(p, dichte):
    p = np.asarray(p) * dichte + 91.7
    i, f = np.floor(p), p - np.floor(p)
    f = f * f * (3 - 2 * f)
    s = 0
    for e in np.ndindex(2, 2, 2):
        e = np.array(e)
        s = s + zufall(i + e) * np.prod(np.where(e == 1, f, 1 - f), axis=-1)
    return s


def zellen(p, dichte):
    """Abstand zur nächsten Zellgrenze: kleine Werte sind Risse."""
    p = np.asarray(p) * dichte + 37.3
    i = np.floor(p)
    a = np.full(p.shape[:-1], 9.0)
    b = a.copy()
    for e in np.ndindex(3, 3, 3):
        z = i + np.array(e) - 1
        ort = z + np.stack([zufall(z + v) for v in (0, 17, 43)], -1)
        d = np.linalg.norm(p - ort, axis=-1)
        b = np.where(d < a, a, np.minimum(b, d))
        a = np.minimum(a, d)
    return b - a


def stufe(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---------- Formen ----------

class Flaeche:
    """Raster aus Punkten (Zeilen × Spalten × 3) mit einer Malweise. Spalten laufen einmal herum."""

    def __init__(self, punkte, malen, dichte=26):
        self.p = np.asarray(punkte, float)
        self.malen, self.dichte = malen, dichte
        # Flächen müssen nach außen zeigen, egal in welcher Richtung die Form gebaut wurde.
        if (normalen(self.p) * (self.p - self.p.mean(1, keepdims=True))).sum() < 0:
            self.p = self.p[:, ::-1]


def bahn(ringe, malen, ecken=14, dichte=26, start=270, form=2.0, spitze=(True, True), beule=0.0):
    """Schlauch durch Ringe (Mitte, Halbmesser hoch, Halbmesser breit). form > 2 macht den Querschnitt kantiger."""
    mitten = np.array([r[0] for r in ringe], float)
    ringe = [(m, *r[1:]) for m, r in zip(mitten, ringe)]
    zeilen = []
    for i, (m, hoch, breit) in enumerate(ringe):
        t = mitten[min(i + 1, len(ringe) - 1)] - mitten[max(i - 1, 0)]
        t /= np.linalg.norm(t)
        hilfe = np.array([0, 1, 0]) if abs(t[1]) < 0.9 else np.array([-1, 0, 0])
        seite = np.cross(t, hilfe)
        seite /= np.linalg.norm(seite)
        oben = np.cross(seite, t)
        w = np.radians(start + np.arange(ecken + 1) * 360 / ecken)
        c, s = np.cos(w), np.sin(w)
        c, s = np.sign(c) * abs(c) ** (2 / form), np.sign(s) * abs(s) ** (2 / form)
        ring = m + np.outer(c * breit, seite) + np.outer(s * hoch, oben)
        if beule:
            n = rauschen(ring, 1.7)[:, None] - 0.5
            ring = ring + (ring - m) * n * beule
            ring[-1] = ring[0]
        zeilen.append(ring)
    if spitze[0]:
        zeilen.insert(0, np.repeat(mitten[:1], ecken + 1, 0) + 0.25 * min(ringe[0][1:]) * (mitten[0] - mitten[1]) / np.linalg.norm(mitten[0] - mitten[1]))
    if spitze[1]:
        zeilen.append(np.repeat(mitten[-1:], ecken + 1, 0) + 0.25 * min(ringe[-1][1:]) * (mitten[-1] - mitten[-2]) / np.linalg.norm(mitten[-1] - mitten[-2]))
    return Flaeche(zeilen, malen, dichte)


def zapfen(von, nach, dick, malen, ecken=6, biegen=(0, 0, 0), dichte=26, mitte=0.75):
    von, nach, biegen = map(lambda v: np.array(v, float), (von, nach, biegen))
    m = (von + nach) / 2 + biegen
    return bahn([(von, dick, dick), (m, dick * mitte, dick * mitte), (nach, dick * 0.18, dick * 0.18)], malen, ecken, dichte)


def halbkugel(r, malen, zeilen=6, spalten=12, voll=False, dichte=40):
    """Um den Ursprung, Pol zeigt zur Kamera (+z)."""
    ende = math.pi if voll else math.pi / 2
    p = [[(r * math.sin(a) * math.cos(b), r * math.sin(a) * math.sin(b), r * math.cos(a))
          for b in np.linspace(0, 2 * math.pi, spalten + 1)] for a in np.linspace(0.0, ende, zeilen + 1)]
    return Flaeche(p, malen, dichte)


# ---------- Malweisen: liefern je Bildpunkt Farbreihe und Helligkeit 0..1 ----------

def grund(k):
    return 0.50 + 0.34 * (k.ao - 0.55) + 0.13 * k.n[..., 1] + 0.22 * (rauschen(k.p, 1.1) - 0.5) + 0.16 * (rauschen(k.p, 5) - 0.5)


def bemoost(k, reihe, hell, ab=0.72, menge=1.0):
    """Moos auf allem, was nach oben zeigt, mit ausgefranstem, dunklem Rand."""
    m = k.n[..., 1] + 0.55 * (rauschen(k.p, 1.6) - 0.5) + 0.35 * (rauschen(k.p, 7) - 0.5)
    ab = ab + (1 - menge)
    reihe[m > ab] = "moos"
    hell = np.where(m > ab, 0.42 + 0.5 * (rauschen(k.p, 9) - 0.5) + 0.35 * (rauschen(k.p, 2.2) - 0.5) + 0.1 * k.ao, hell)
    return np.where((m <= ab) & (m > ab - 0.09), hell - 0.16, hell)


def haut(k, moos=0.72, risse=0.5):
    reihe = np.full(k.p.shape[:-1], "haut", object)
    hell = grund(k)
    z = zellen(k.p + 0.25 * rauschen(k.p, 2)[..., None], 1.5)
    wo = rauschen(k.p + 5, 0.9)
    hell = hell - np.where((z < 0.055) & (wo > risse), 0.2, 0) + np.where((z > 0.055) & (z < 0.12) & (wo > risse), 0.07, 0)
    fleck = zufall(k.p * 13)
    hell = hell + np.where(fleck > 0.965, -0.13, 0) + np.where(fleck < 0.02, 0.1, 0)
    return reihe, bemoost(k, reihe, hell, moos) if moos else hell


def brust(k):
    reihe, hell = haut(k, 0.80)
    # Alte Narbe quer über die Seite, mit Stichen.
    x, y, z = np.moveaxis(k.p, -1, 0)
    linie = y - (1.25 + 0.35 * (x - 1.6) + 0.06 * np.sin(x * 7))
    da = (x > 0.3) & (x < 1.9) & (z > 0.5)
    hell = np.where(da & (abs(linie) < 0.035), 0.12, hell)
    reihe[da & (abs(linie) < 0.15) & (abs(linie) >= 0.035)] = "rosig"
    hell = np.where(da & (abs(linie) < 0.17) & ((x * 4.2) % 1 < 0.16), 0.16, hell)
    return reihe, hell


def arm(k):
    reihe, hell = haut(k, 0.80)
    # Verwittertes Zeichen auf dem Oberarm: eine Spirale, wie in Stein geritzt.
    d = k.p - np.array([3.25, 1.05, 1.9])
    r = np.hypot(d[..., 0], d[..., 1])
    w = np.arctan2(d[..., 1], d[..., 0])
    spirale = (r / 0.17 - w / (2 * math.pi)) % 1
    da = (r < 0.52) & (r > 0.05) & (k.n[..., 2] > 0.2)
    hell = np.where(da & (spirale < 0.36), 0.12, hell)
    reihe[da & (spirale < 0.36)] = "flicken"
    # Rötlicher Ellenbogen und dunkle Falte in der Beuge
    e = np.linalg.norm(k.p - np.array([1.75, 0.2, 1.95]), axis=-1)
    reihe[(e < 0.5) & (rauschen(k.p, 6) > 0.35) & (reihe == "haut")] = "rosig"
    return reihe, hell


def innenhand(k):
    reihe, hell = haut(k, 0, 0.8)
    x, y, z = np.moveaxis(k.p, -1, 0)
    oben = k.n[..., 1] > 0.3
    reihe[oben & (rauschen(k.p, 4) > 0.38)] = "rosig"
    for a, b, c in ((-1.05, 0.35, 2.15), (-1.35, -0.25, 2.1)):
        hell = np.where(oben & (abs(x - a - b * (z - c) - 0.05 * np.sin(z * 6)) < 0.022), hell - 0.2, hell)
    return reihe, hell + 0.05


def finger_farbe(k):
    reihe, hell = haut(k, 0, 0.9)
    oben = k.n[..., 1] > 0.2
    reihe[oben & (rauschen(k.p, 5) > 0.42)] = "rosig"
    for f in (0.36, 0.66):
        hell = np.where(abs(k.v - f) < 0.018, hell - 0.2, hell)
    nagel = (k.v > 0.78) & (k.v < 0.95) & (k.n[..., 1] < -0.45)
    reihe[nagel] = "horn"
    return reihe, hell + 0.04


def hose(k, flicken=()):
    reihe = np.full(k.p.shape[:-1], "hose", object)
    x, y, z = np.moveaxis(k.p, -1, 0)
    hell = grund(k) + 0.05 * (((k.ij[0] + k.ij[1]) % 3 == 0) * 1.0 - 0.3)
    falte = np.sin(x * 5 + 3 * rauschen(k.p, 1.2) + z * 1.5)
    hell = hell + 0.09 * stufe(falte, 0.55, 1) - 0.09 * stufe(-falte, 0.6, 1)
    for mitte, bx, by, dreh in flicken:
        d = k.p - np.array(mitte)
        a = d[..., 0] * math.cos(dreh) + d[..., 1] * math.sin(dreh)
        b = d[..., 1] * math.cos(dreh) - d[..., 0] * math.sin(dreh)
        in_ = (abs(a) < bx) & (abs(b) < by) & (d[..., 2] > -0.45)
        rand = in_ & ((abs(a) > bx - 0.05) | (abs(b) > by - 0.05))
        reihe[in_] = "flicken"
        hell = np.where(in_, hell + 0.05, hell)
        hell = np.where(rand, 0.15, hell)
        naht = (abs(abs(a) - bx) < 0.07) & ((b * 7) % 1 < 0.4) & (abs(b) < by) | (abs(abs(b) - by) < 0.07) & ((a * 7) % 1 < 0.4) & (abs(a) < bx)
        naht &= d[..., 2] > -0.45
        reihe[naht] = "horn"
        hell = np.where(naht, 0.8, hell)
    return reihe, bemoost(k, reihe, hell, 0.90)


def rumpf_farbe(k):
    reihe, hell = hose(k, [((-2.75, 0.75, 1.3), 0.32, 0.27, 0.15)])
    r2, h2 = haut(k, 0.84)
    x, y, z = np.moveaxis(k.p, -1, 0)
    bauch = x > -1.72
    reihe[bauch] = r2[bauch]
    hell = np.where(bauch, h2, hell)
    gurt = abs(x + 1.85) < 0.17
    reihe[gurt] = "leder"
    hell = np.where(gurt, 0.38 + 0.35 * (k.ao - 0.5) + 0.2 * (rauschen(k.p, 8) - 0.5), hell)
    hell = np.where(abs(abs(x + 1.85) - 0.15) < 0.022, 0.72, hell)
    return reihe, np.where((x > -1.68) & (x < -1.6), hell - 0.15, hell)


def bein(knie):
    def malen(k):
        reihe, hell = hose(k, [(knie, 0.40, 0.33, 0.2)])
        x = k.p[..., 0]
        saum = -6.95 + 0.14 * (rauschen(k.p, 5) - 0.5)
        r2, h2 = haut(k, 0.92)
        nackt = x < saum
        reihe[nackt] = r2[nackt]
        hell = np.where(nackt, h2, hell)
        hell = np.where(abs(x - saum - 0.03) < 0.035, 0.10, hell)
        return reihe, np.where((x < saum) & (x > saum - 0.14), hell - 0.18, hell)
    return malen


def fuss(k):
    reihe, hell = haut(k, 0, 0.35)
    reihe[(k.n[..., 0] < -0.3) & (rauschen(k.p, 3) > 0.33)] = "rosig"
    hell = np.where(k.n[..., 0] < -0.5, hell - 0.08 + 0.12 * (rauschen(k.p, 7) - 0.5), hell)
    return reihe, hell


def zeh(k):
    reihe, hell = haut(k, 0, 0.95)
    reihe[(k.n[..., 0] < 0.1) & (rauschen(k.p, 5) > 0.3)] = "rosig"
    nagel = (k.v > 0.58) & (k.v < 0.9) & (k.n[..., 0] > 0.42)
    reihe[nagel] = "horn"
    return reihe, np.where(nagel, 0.55 + 0.2 * (rauschen(k.p, 9) - 0.5), hell)


def einfach(name, basis=0.5, streifen=0.0):
    def malen(k):
        reihe = np.full(k.p.shape[:-1], name, object)
        hell = basis + 0.3 * (k.ao - 0.6) + 0.14 * k.n[..., 1] + 0.22 * (rauschen(k.p, 9) - 0.5)
        if streifen:
            hell = hell + streifen * (zufall(np.stack([k.ij[1], k.ij[0] // 9, 0 * k.ij[0]], -1)) - 0.5) + 0.16 * (k.v - 0.5)
        return reihe, hell
    return malen


def pilz_hut(k):
    reihe, hell = einfach("pilz", 0.55)(k)
    punkt = zufall(k.p * 16) > 0.86
    reihe[punkt] = "horn"
    return reihe, np.where(punkt, 0.9, hell)


# ---------- Gesicht ----------
# Eigene Achsen: r nach rechts im Gesicht, u zum Scheitel, z zur Kamera. Im Liegen ist der Kopf um 30 Grad aufgestützt.
KIPP = math.radians(30)
U = np.array([math.cos(KIPP), math.sin(KIPP), 0])
R = np.array([math.sin(KIPP), -math.cos(KIPP), 0])
Z = np.array([0, 0, 1.0])
KOPF = np.array([6.25, 1.72, -0.05])
AUGE_R, AUGE_U, AUGE_Z = 0.60, 0.26, 1.02


def im_gesicht(r, u, z):
    return KOPF + np.multiply.outer(r, R) + np.multiply.outer(u, U) + np.multiply.outer(z, Z)


def glocke(r, u, r0, u0, br, bu):
    return np.exp(-((r - r0) / br) ** 2 - ((u - u0) / bu) ** 2)


def kopf_form(zeilen=20, spalten=30):
    raster = []
    for a in np.linspace(0, math.pi, zeilen + 1):  # vom Kinn zum Scheitel
        b = np.radians(90) + np.linspace(0, 2 * math.pi, spalten + 1) + math.pi  # Naht hinten
        u = -1.72 * math.cos(a)
        weite = math.sin(a) ** 0.8
        kiefer = 1.40 + 0.16 * math.exp(-((u + 0.75) / 0.55) ** 2) - 0.16 * stufe(u, 0.3, 1.6)
        r, z = kiefer * weite * np.cos(b), 1.28 * weite * np.sin(b)
        vorn = stufe(z, 0.05, 0.75)
        m = abs(r)
        dz = 0.34 * glocke(m, u, 0.42, 0.72, 0.62, 0.20)          # Braue
        dz -= 0.30 * glocke(m, u, AUGE_R, AUGE_U, 0.38, 0.30)      # Augenhöhle
        dz += 0.20 * glocke(m, u, 0.92, -0.20, 0.36, 0.30)         # Wangen
        dz += 0.26 * glocke(r, u, 0, -0.72, 0.62, 0.34)            # Maul
        dz += 0.24 * glocke(r, u, 0, -1.28, 0.50, 0.26)            # Kinn
        dz -= 0.13 * glocke(r, u, 0, -0.98, 0.80, 0.09)            # Falte unter der Lippe
        raster.append(im_gesicht(r, np.full_like(r, u), z + dz * vorn))
    return raster


def gesicht(k):
    reihe, hell = haut(k, 0, 0.62)
    d = k.p - KOPF
    r, u, z = d @ R, d @ U, d[..., 2]
    m, vorn = abs(r), z > 0.35
    n = rauschen(k.p, 5) - 0.5
    # Rote Wangen, dunkle Höhlen, Tränensäcke
    reihe[vorn & (glocke(m, u, 0.95, -0.22, 0.42, 0.30) + 0.5 * n > 0.45)] = "rosig"
    hoehle = np.hypot((m - AUGE_R) / 0.60, (u - AUGE_U) / 0.50)
    hell = np.where(vorn, hell - 0.26 * (1 - stufe(hoehle, 0.6, 1.1)), hell)
    for ab, tief in ((0.50, 0.17), (0.64, 0.12)):
        bogen = u - (AUGE_U - ab + 0.55 * (m - AUGE_R) ** 2)
        hell = np.where(vorn & (abs(bogen) < 0.024) & (abs(m - AUGE_R) < 0.36), hell - tief, hell)
        hell = np.where(vorn & (bogen > 0.024) & (bogen < 0.07) & (abs(m - AUGE_R) < 0.32), hell + 0.08, hell)
    # Mund: breite Linie, die an den Enden nach unten zieht, darunter die helle Unterlippe
    linie = u - (-0.74 - 0.16 * m ** 2 + 0.02 * np.sin(r * 9))
    im_mund = vorn & (m < 0.78)
    reihe[im_mund & (linie < 0.03) & (linie > -0.17)] = "rosig"
    hell = np.where(im_mund & (linie < -0.03) & (linie > -0.15), hell + 0.08, hell)
    hell = np.where(im_mund & (abs(linie) < 0.038), 0.04, hell)
    # Falten von der Nase zum Mundwinkel und auf der Stirn
    falte = m - (0.42 + 0.42 * stufe(-u, 0.15, 0.85))
    hell = np.where(vorn & (u < -0.12) & (u > -0.82) & (abs(falte) < 0.026), hell - 0.2, hell)
    for h in (0.98, 1.14):
        hell = np.where(vorn & (m < 0.62) & (abs(u - h - 0.05 * np.cos(r * 5)) < 0.02), hell - 0.16, hell)
    # Moos wächst nur auf der Kopfseite, die im Liegen oben ist, und am Scheitel
    welt = k.n[..., 1] + 0.5 * (rauschen(k.p, 2) - 0.5) + 0.3 * n
    moos = (welt > 0.72) & (hoehle > 1.25)
    reihe[moos] = "moos"
    return reihe, np.where(moos, 0.42 + 0.5 * n + 0.3 * (rauschen(k.p, 9) - 0.5), hell)


def nase_farbe(k):
    reihe, hell = haut(k, 0, 0.9)
    d = k.p - KOPF
    r, u, z = d @ R, d @ U, d[..., 2]
    reihe[(u < 0.12) & (rauschen(k.p, 5) > 0.30)] = "rosig"
    hell = np.where((np.hypot((abs(r) - 0.17) / 0.11, (u + 0.47) / 0.08) < 1), 0.05, hell)
    hell = hell + 0.22 * (np.hypot((r + 0.12) / 0.12, (u + 0.05) / 0.10) < 1)
    return reihe, hell + 0.04


def ohr_farbe(k):
    reihe, hell = haut(k, 0, 0.95)
    innen = (k.n[..., 2] > 0.35) & (k.v > 0.25) & (k.v < 0.8)
    reihe[innen] = "rosig"
    return reihe, np.where(innen, hell - 0.2 + 0.1 * np.sin(k.v * 25), hell)


def augapfel(k):
    reihe = np.full(k.p.shape[:-1], "auge", object)
    x, y, z = np.moveaxis(k.p, -1, 0)
    r = np.hypot(x, y)
    hell = 0.86 - 0.5 * stufe(r, 0.18, 0.44) + 0.06 * (rauschen(k.p, 20) - 0.5)
    w = np.arctan2(y, x)
    adern = (abs(np.sin(w * 4.5 + 5 * rauschen(k.p, 9))) < 0.13) & (r > 0.24)
    reihe[adern] = "pilz"
    hell = np.where(adern, 0.62, hell)
    vorn = z > 0
    iris = vorn & (r < 0.215)
    reihe[iris] = "iris"
    hell = np.where(iris, 0.35 + 0.5 * stufe(r, 0.03, 0.17) + 0.25 * (abs(np.sin(w * 9)) - 0.5), hell)
    hell = np.where(vorn & (r > 0.185) & (r < 0.225), 0.02, hell)
    hell = np.where(vorn & ((x / 0.06) ** 2 + (y / 0.165) ** 2 < 1), 0.0, hell)
    glanz = vorn & (np.hypot(x + 0.09, y - 0.10) < 0.04)
    reihe[glanz] = "auge"
    return reihe, np.where(glanz, 1.0, hell)


REIHEN["iris"] = farben("0a0504", "4a1606", "8a2f08", "c2560c", "e8861a", "ffb63a", "ffe07a")


def lid_farbe(k):
    reihe = np.full(k.p.shape[:-1], "haut", object)
    x, y, z = np.moveaxis(k.p, -1, 0)
    hell = 0.56 + 0.22 * y + 0.18 * (rauschen(k.p, 9) - 0.5)
    schluss = y - (-0.20 + 0.5 * x ** 2)
    reihe[(abs(schluss) < 0.12) & (schluss < 0) & (rauschen(k.p, 7) > 0.3)] = "rosig"
    hell = np.where(abs(schluss) < 0.026, 0.02, hell)
    wimper = (schluss < 0) & (schluss > -0.09) & ((x * 11) % 1 < 0.34) & (abs(x) < 0.36)
    hell = np.where(wimper, 0.05, hell)
    for h in (0.12, 0.23):
        hell = np.where(abs(y - h + 0.5 * x ** 2) < 0.017, hell - 0.2, hell)
    return reihe, hell


# ---------- Teile ----------

def baeume(orte, hoehe_bei):
    teile = []
    for x, z, h in orte:
        y = hoehe_bei(x, z) - 0.05
        teile.append(bahn([((x, y, z), 0.05 * h, 0.05 * h), ((x, y + 0.3 * h, z), 0.04 * h, 0.04 * h)], einfach("leder"), 4, 16, spitze=(False, False)))
        for i in range(3):
            von = y + (0.18 + 0.24 * i) * h
            rad = (0.30 - 0.07 * i) * h
            teile.append(bahn([((x, von, z), rad, rad), ((x, von + 0.36 * h, z), 0.01, 0.01)], einfach("nadel", 0.62, 0.25), 6, 18, start=25 * i, spitze=(True, False)))
    return teile


def pilze(orte, hoehe_bei):
    teile = []
    for x, z in orte:
        y = hoehe_bei(x, z) - 0.02
        teile.append(bahn([((x, y, z), 0.03, 0.03), ((x, y + 0.13, z), 0.025, 0.025)], einfach("horn", 0.7), 5, 24, spitze=(False, False)))
        teile.append(bahn([((x, y + 0.10, z), 0.10, 0.10), ((x, y + 0.15, z), 0.08, 0.08), ((x, y + 0.19, z), 0.02, 0.02)], pilz_hut, 7, 40))
    return teile


def hoehe(flaechen):
    ecken = np.concatenate([dreiecke(f.p) for f in flaechen])

    def bei(x, z):
        a, b, c = ecken[:, 0], ecken[:, 1], ecken[:, 2]
        n = (b[:, 0] - a[:, 0]) * (c[:, 2] - a[:, 2]) - (c[:, 0] - a[:, 0]) * (b[:, 2] - a[:, 2])
        n = np.where(abs(n) < 1e-9, 1e-9, n)
        s = ((x - a[:, 0]) * (c[:, 2] - a[:, 2]) - (c[:, 0] - a[:, 0]) * (z - a[:, 2])) / n
        t = ((b[:, 0] - a[:, 0]) * (z - a[:, 2]) - (x - a[:, 0]) * (b[:, 2] - a[:, 2])) / n
        drin = (s >= -1e-6) & (t >= -1e-6) & (s + t <= 1 + 1e-6)
        assert drin.any(), f"nichts bei {x}, {z}"
        return (a[:, 1] + s * (b[:, 1] - a[:, 1]) + t * (c[:, 1] - a[:, 1]))[drin].max()
    return bei


def teile():
    """Name, Drehpunkt, Drehung um z in Grad, Flächen, Gruppe. Flächen in Weltmaßen, außer bei Auge und Lid."""
    ergebnis = []

    rumpf = [bahn([((-3.75, 0.95, -0.2), 0.70, 1.05), ((-3.2, 1.05, -0.2), 1.02, 1.42), ((-2.5, 1.12, -0.2), 1.12, 1.52),
                   ((-1.85, 1.10, -0.2), 1.05, 1.47), ((-1.2, 1.12, -0.18), 1.10, 1.50), ((-0.4, 1.20, -0.15), 1.18, 1.55), ((0.4, 1.2, -0.15), 1.1, 1.5)],
                  rumpf_farbe, 18, form=2.3, beule=0.10),
             bahn([((3.2, 1.0, -0.3), 0.85, 0.95), ((4.0, 1.0, -0.3), 0.78, 0.88), ((4.9, 1.1, -0.25), 0.80, 0.90)], haut, 12, beule=0.1)]
    # Gürtelschnalle, vorn auf dem Bauch
    def platte(ab, dick, halb, malen):
        mitte, raus = np.array([-1.85, 1.90, 0.86]), np.array([0, 0.76, 0.65])
        return bahn([(mitte + raus * ab, halb, halb * 0.85), (mitte + raus * (ab + dick), halb * 0.92, halb * 0.78)], malen, 4, 30, start=45)
    schnalle = [platte(-0.12, 0.22, 0.44, einfach("messing", 0.6)), platte(0.10, 0.10, 0.23, einfach("leder", 0.15))]
    h = hoehe(rumpf[:1])
    ergebnis.append(("Rumpf", (0, 0, 0), 0, rumpf + schnalle + baeume([(-3.3 + 0.25 * i, -0.75 + 0.42 * math.sin(i * 2.3), 0.30 + 0.07 * (i % 3)) for i in range(6)], h)
                     + pilze([(-2.75, 0.45), (-2.9, 0.6), (-0.95, 0.35)], h), None))

    beine = []
    for z, knick, hoch in ((0.42, 0.0, 0.0), (-1.05, 0.28, 0.10)):
        ringe = [((-2.9, 0.95, z * 0.8), 0.86, 0.80), ((-3.7, 0.98, z), 0.92, 0.86), ((-4.6, 0.95 + hoch, z), 0.88, 0.84), ((-5.4, 0.92 + knick, z), 0.80, 0.78),
                 ((-5.95, 0.90 + knick, z), 0.76, 0.72), ((-6.4, 0.80 + knick * 0.7, z), 0.64, 0.62), ((-6.95, 0.74 + knick * 0.4, z), 0.70, 0.66),
                 ((-7.0, 0.70 + knick * 0.4, z), 0.55, 0.52), ((-7.6, 0.62 + knick * 0.2, z), 0.54, 0.50), ((-8.2, 0.52, z), 0.40, 0.38), ((-8.6, 0.50, z), 0.44, 0.40)]
        beine.append(bahn(ringe, bein((-5.75, 0.95 + knick, z + 0.7)), 14, form=2.25, beule=0.10))
        # Fuß steht auf der Ferse, die Zehen zeigen nach oben und fallen leicht nach außen.
        nach = 0.10 if z > 0 else -0.10
        beine.append(bahn([((-8.68, 0.05, z), 0.30, 0.34), ((-8.72, 0.35, z), 0.50, 0.44), ((-8.62, 0.85, z + nach * 0.5), 0.42, 0.47),
                           ((-8.68, 1.35, z + nach), 0.33, 0.58), ((-8.74, 1.62, z + nach * 1.2), 0.24, 0.56)], fuss, 12, start=0, beule=0.08))
        for i in range(5):
            dick = 0.21 if i == 0 else 0.135 - 0.008 * i
            seite = -0.40 + (0 if i == 0 else 0.13 + 0.205 * i)
            zz = z + nach * 1.4 + (seite if z > 0 else -seite)
            top = 2.14 if i == 0 else 2.04 - 0.07 * i
            beine.append(bahn([((-8.74, 1.55, zz), dick * 0.9, dick), ((-8.76, 1.80, zz), dick * 0.95, dick), ((-8.70, top - 0.10, zz), dick, dick * 1.05), ((-8.66, top, zz), dick * 0.6, dick * 0.65)],
                              zeh, 8, 34, start=0))
    h = hoehe([beine[7]])
    ergebnis.append(("Beine", (0, 0, 0), 0, beine + baeume([(-5.6 + 0.19 * i, -1.05 + 0.30 * math.sin(i * 1.9), 0.30 + 0.07 * (i % 4)) for i in range(9)]
                                                       + [(-6.5 + 0.28 * i, -1.0 + 0.15 * math.sin(i * 2.6), 0.28) for i in range(3)], h)
                     + pilze([(-6.25, 0.35), (-6.4, 0.5)], hoehe([beine[0]])), None))

    brustkorb = [bahn([((-1.05, 1.15, -0.05), 0.70, 1.0), ((-0.7, 1.22, 0.0), 1.18, 1.50), ((-0.1, 1.30, 0.05), 1.42, 1.72), ((0.7, 1.36, 0.08), 1.55, 1.84), ((1.5, 1.42, 0.08), 1.60, 1.88),
                       ((2.3, 1.42, 0.0), 1.52, 1.76), ((3.0, 1.34, -0.1), 1.32, 1.56), ((3.6, 1.22, -0.2), 1.02, 1.28), ((3.95, 1.12, -0.25), 0.62, 0.80)], brust, 22, form=2.35, beule=0.09)]
    ergebnis.append(("Brustkorb", (1.2, 0, -0.2), 0, brustkorb, None))

    schulter = [bahn([((4.45, 1.15, 0.75), 0.45, 0.40), ((4.15, 1.28, 0.85), 0.92, 0.72), ((3.65, 1.36, 0.98), 1.14, 0.92), ((3.1, 1.28, 1.12), 1.08, 0.88), ((2.6, 1.02, 1.42), 0.80, 0.68),
                      ((2.1, 0.80, 1.70), 0.64, 0.58), ((1.65, 0.66, 1.90), 0.60, 0.56), ((1.15, 0.62, 2.0), 0.61, 0.58), ((0.55, 0.60, 2.06), 0.56, 0.54), ((0.0, 0.54, 2.1), 0.42, 0.43),
                      ((-0.4, 0.50, 2.1), 0.34, 0.38), ((-0.6, 0.50, 2.1), 0.32, 0.40)], arm, 14, form=2.2, beule=0.09)]
    ergebnis.append(("Schulter", (3.4, 1.3, 1.0), 0, schulter, None))

    hand = [bahn([((-0.42, 0.50, 2.1), 0.28, 0.34), ((-0.65, 0.49, 2.1), 0.31, 0.50), ((-1.0, 0.47, 2.1), 0.36, 0.66), ((-1.4, 0.46, 2.08), 0.35, 0.69), ((-1.75, 0.45, 2.06), 0.28, 0.66)],
                 innenhand, 14, 34, form=2.6, beule=0.06),
            bahn([((-0.80, 0.42, 2.50), 0.24, 0.24), ((-1.10, 0.46, 2.80), 0.22, 0.21), ((-1.42, 0.54, 3.00), 0.18, 0.18), ((-1.70, 0.64, 3.08), 0.18, 0.18), ((-1.88, 0.72, 3.08), 0.10, 0.11)],
                 finger_farbe, 8, 34)]
    ergebnis.append(("Hand", (-0.7, 0.5, 2.1), 0, hand, None))

    finger = []
    for i, (z, lang) in enumerate(((2.55, 0.98), (2.23, 1.12), (1.90, 1.04), (1.60, 0.84))):
        x0, d = -1.60, 0.165 - 0.01 * i
        seite = 0.10 * (1.2 - i)
        finger.append(bahn([((x0, 0.45, z), d, d), ((x0 - 0.30 * lang, 0.47, z + seite * 0.3), d * 1.12, d * 1.05), ((x0 - 0.38 * lang, 0.48, z + seite * 0.4), d * 0.92, d * 0.92),
                            ((x0 - 0.65 * lang, 0.54, z + seite * 0.7), d * 1.04, d), ((x0 - 0.73 * lang, 0.57, z + seite * 0.8), d * 0.88, d * 0.9), ((x0 - 0.93 * lang, 0.66, z + seite), d * 0.95, d * 0.95),
                            ((x0 - lang, 0.71, z + seite), d * 0.55, d * 0.6)], finger_farbe, 8, 34))
    ergebnis.append(("Finger", (-1.6, 0.45, 2.1), 0, finger, None))

    ergebnis.append(("Gesicht", (4.6, 0.8, -0.3), 0, kopf(), "Kopf"))
    for name, seite in (("", -1), ("2", 1)):
        ort = im_gesicht(AUGE_R * seite, AUGE_U, AUGE_Z - 0.24)
        dreh = -90 + math.degrees(KIPP)
        ergebnis.append((f"Auge{name}", tuple(ort), dreh, [halbkugel(0.40, augapfel, 9, 14, voll=True, dichte=56)], "Kopf"))
        ergebnis.append((f"Lid{name}", tuple(ort), dreh, [halbkugel(0.46, lid_farbe, 7, 16, dichte=56)], "Kopf"))
    return ergebnis


def kopf():
    f = [Flaeche(kopf_form(), gesicht, 40)]

    def g(r, u, z):
        return im_gesicht(r, u, z)
    # Nase: schmaler Rücken, dicke Knolle, Flügel
    f.append(bahn([(g(0, 0.62, 1.25), 0.16, 0.13), (g(0, 0.30, 1.38), 0.20, 0.17), (g(0, 0.05, 1.56), 0.30, 0.27), (g(0.02, -0.18, 1.68), 0.38, 0.38), (g(0, -0.36, 1.58), 0.28, 0.34), (g(0, -0.46, 1.46), 0.14, 0.22)],
                  nase_farbe, 12, 44))
    for s in (-1, 1):
        f.append(bahn([(g(0.26 * s, -0.04, 1.40), 0.13, 0.13), (g(0.34 * s, -0.22, 1.42), 0.20, 0.18), (g(0.30 * s, -0.38, 1.36), 0.12, 0.12)], nase_farbe, 7, 44))
        # Hauer aus dem Unterkiefer
        f.append(zapfen(g(0.50 * s, -0.86, 1.26), g(0.60 * s, -0.36, 1.46), 0.105, einfach("horn", 0.62, 0.15), 6, 0.05 * R * s + 0.04 * Z, 44))
        # Buschige Brauen aus mehreren Büscheln
        for i in range(5):
            t = i / 4
            f.append(zapfen(g((0.10 + 0.78 * t) * s, 0.60 + 0.16 * math.sin(t * 3), 1.46 - 0.36 * t), g((0.50 + 0.84 * t) * s, 0.70 + 0.14 * t - 0.12 * (i % 2), 1.52 - 0.50 * t), 0.24 - 0.02 * i,
                            einfach("bart", 0.62, 0.35), 6, 0.05 * Z, 34, 0.9))
    # Ohren: groß und spitz. Das obere steht über den Umriss hinaus, das untere liegt halb unter dem Kopf.
    for s, lang in ((-1, 1.0), (1, 0.62)):
        f.append(bahn([(g(1.15 * s, 0.00, 0.10), 0.20, 0.36), (g(1.45 * s, 0.05, 0.22), 0.13, 0.56), (g((1.45 + 0.28 * lang) * s, 0.12, 0.26), 0.10, 0.60), (g((1.45 + 0.55 * lang) * s, 0.26, 0.20), 0.08, 0.44),
                       (g((1.45 + 0.80 * lang) * s, 0.44, 0.08), 0.05, 0.20), (g((1.45 + 0.92 * lang) * s, 0.54, 0.0), 0.02, 0.05)], ohr_farbe, 8, 40, start=0))
    # Bart: Strähnen am Kieferrand. Sie fallen zum Boden, weil er liegt.
    for reihe, (tiefe, laenge, dick) in enumerate(((0.95, 0.95, 0.27), (1.18, 0.62, 0.23))):
        for i in range(9 if reihe == 0 else 7):
            t = (i / (8 if reihe == 0 else 6)) * 2 - 1
            r = 1.12 * t
            u = -1.28 + 0.62 * t * t + 0.10 * reihe
            z = tiefe - 0.35 * t * t
            zip_ = 0.18 * ((i * 7) % 3 - 1)
            von = g(r, u + 0.12, z)
            nach = g(r * 1.06, u - laenge * (0.9 + zip_), z + 0.16) + np.array([0.10, -0.16, 0])
            nach[1] = max(nach[1], 0.10)
            f.append(zapfen(von, nach, dick, einfach("bart", 0.50, 0.40), 6, 0.10 * Z, 30, 0.85))
    # Haarkranz am Scheitel, vom Liegen zerzaust
    for i in range(9):
        w = math.radians(-100 + 25 * i)
        r, z = 0.72 * math.sin(w), 0.50 * math.cos(w) - 0.10
        von = g(r, 1.36, z)
        f.append(zapfen(von, g(r * 1.75, 1.98 + 0.16 * (i % 2), z * 1.5) + np.array([0.05, -0.05, 0]), 0.24, einfach("bart", 0.42, 0.40), 5, 0.06 * U, 30, 0.8))
    return f


# ---------- Licht, Atlas, Ausgabe ----------

def dreiecke(p):
    a, b, c, d = p[:-1, :-1], p[:-1, 1:], p[1:, 1:], p[1:, :-1]
    t = np.concatenate([np.stack([a, b, c], 2).reshape(-1, 3, 3), np.stack([a, c, d], 2).reshape(-1, 3, 3)])
    return t[np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) > 1e-7]


def normalen(p):
    """Glatte Normalen des Rasters. Spalten laufen herum, also grenzt die letzte an die erste."""
    q = np.concatenate([p[:, -2:-1], p, p[:, 1:2]], 1)
    ds = q[:, 2:] - q[:, :-2]
    dt = np.gradient(p, axis=0)
    n = np.cross(ds, dt)
    n[0], n[-1] = n[1].mean(0) if np.ptp(p[0], 0).max() < 1e-6 else n[0], n[-2].mean(0) if np.ptp(p[-1], 0).max() < 1e-6 else n[-1]
    return n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9)


def verdeckung(orte, norm, ziele, strahlen=40, weit=1.6):
    """Anteil der Richtungen, in denen nah nichts im Weg ist. Der Boden zählt mit."""
    i = np.arange(strahlen) + 0.5
    h, w = 1 - 2 * i / strahlen, math.pi * (1 + 5 ** 0.5) * i
    r = np.sqrt(1 - h * h)
    richtung = np.stack([r * np.cos(w), h, r * np.sin(w)], -1)
    a, e1, e2 = ziele[:, 0], ziele[:, 1] - ziele[:, 0], ziele[:, 2] - ziele[:, 0]
    mitte, radius = ziele.mean(1), np.linalg.norm(ziele - ziele.mean(1, keepdims=True), axis=-1).max(1)
    frei = np.zeros(len(orte))
    for j, (o, n) in enumerate(zip(orte, norm)):
        nah = np.linalg.norm(mitte - o, axis=1) < weit + radius
        A, E1, E2 = a[nah], e1[nah], e2[nah]
        d = richtung[richtung @ n > 0.05]
        s = o + n * 0.03 - A
        P = np.cross(d[:, None], E2[None])
        det = (P * E1).sum(-1)
        inv = 1 / np.where(abs(det) < 1e-9, 1e-9, det)
        u = (P * s).sum(-1) * inv
        q = np.cross(s, E1)
        v = (d @ q.T) * inv
        t = (E2 * q).sum(-1) * inv
        zu = ((u > 0) & (v > 0) & (u + v < 1) & (t > 1e-3) & (t < weit)).any(1)
        boden = (d[:, 1] < 0) & (o[1] / np.maximum(-d[:, 1], 1e-6) < weit)
        frei[j] = 1 - (zu | boden).mean()
    return frei


class Kontext:
    pass


def fein(raster, hoch, breit):
    """Werte eines Rasters auf Bildpunkte verteilen (linear)."""
    a, b = raster.shape[:2]
    i = (np.arange(hoch) + 0.5) / hoch * (a - 1)
    j = (np.arange(breit) + 0.5) / breit * (b - 1)
    i0, j0 = np.minimum(i.astype(int), a - 2), np.minimum(j.astype(int), b - 2)
    fi, fj = (i - i0)[:, None, None], (j - j0)[None, :, None]
    r = raster.reshape(a, b, -1)
    return (r[i0][:, j0] * (1 - fi) * (1 - fj) + r[i0 + 1][:, j0] * fi * (1 - fj) + r[i0][:, j0 + 1] * (1 - fi) * fj + r[i0 + 1][:, j0 + 1] * fi * fj)


def malen(flaeche, ao, hoch, breit):
    k = Kontext()
    k.p = fein(flaeche.p, hoch, breit)
    n = fein(normalen(flaeche.p), hoch, breit)
    k.n = n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9)
    k.ao = fein(ao.reshape(flaeche.p.shape[:2]), hoch, breit)[..., 0]
    k.ij = np.indices((hoch, breit))
    laenge = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(flaeche.p.mean(1), axis=0), axis=1))])
    k.v = np.interp((np.arange(hoch) + 0.5) / hoch * (len(laenge) - 1), np.arange(len(laenge)), laenge / max(laenge[-1], 1e-6))[:, None] * np.ones((1, breit))
    reihe, hell = flaeche.malen(k)
    stufen = np.clip(hell, 0, 0.999) * 6
    stufen = np.clip(np.floor(stufen + BAYER[k.ij[0] % 4, k.ij[1] % 4] * 0.6 + 0.2), 0, 6).astype(int)
    bild = np.zeros((hoch, breit, 3))
    for name in set(reihe.ravel()):
        wo = reihe == name
        bild[wo] = REIHEN[name][stufen[wo]]
    return bild


def groesse(f):
    um = np.linalg.norm(np.diff(f.p, axis=1), axis=-1).sum(1).max()
    lang = np.linalg.norm(np.diff(f.p, axis=0), axis=-1).sum(0).max()
    return max(4, round(lang * f.dichte * 0.90)), max(6, round(um * f.dichte * 0.90))


def packen(massen, atlas):
    """Regale: hohe Stücke zuerst, mit einem Bildpunkt Rand. Passt es nicht, kommt None."""
    if max(b for _, b in massen) + 2 > atlas[0]:
        return None
    orte, x, y, zeile = {}, 0, 0, 0
    for i in sorted(range(len(massen)), key=lambda i: -massen[i][0]):
        h, b = massen[i][0] + 2, massen[i][1] + 2
        if x + b > atlas[0]:
            x, y, zeile = 0, y + zeile, 0
        orte[i] = (x + 1, y + 1)
        x, zeile = x + b, max(zeile, h)
    return (orte, y + zeile) if y + zeile <= atlas[1] else None


def bauen(ziel, name, alle, atlanten, gruppe=None, glatt=True):
    """Malt alle Teile und schreibt ein Blockbench-Projekt. Es nimmt den ersten Atlas, in den alles passt.

    gruppe: (Name, Drehpunkt) für die Teile, die eine Gruppe nennen.
    """
    welt = []
    for _, dreh, winkel, flaechen, _ in alle:
        for f in flaechen:
            if winkel:
                w = math.radians(winkel)
                m = np.array([[math.cos(w), -math.sin(w), 0], [math.sin(w), math.cos(w), 0], [0, 0, 1]])
                welt.append(f.p @ m.T + dreh)
            else:
                welt.append(f.p)
    ziele = np.concatenate([dreiecke(p) for p, (n, *_) in zip(welt, [(t[0],) for t in alle for _ in t[3]]) if n not in ("Finger", "Lid", "Lid2")])
    flache = [f for t in alle for f in t[3]]
    massen = [groesse(f) for f in flache]
    breite, hoehe_ = next(a for a in atlanten if packen(massen, a))
    orte, zeilen = packen(massen, (breite, hoehe_))
    atlas = np.zeros((hoehe_, breite, 3))
    for i, (f, p) in enumerate(zip(flache, welt)):
        h, b = massen[i]
        ao = verdeckung(p.reshape(-1, 3), normalen(p).reshape(-1, 3), ziele)
        bild = np.pad(malen(f, ao, h, b), ((1, 1), (1, 1), (0, 0)), "edge")
        x, y = orte[i]
        atlas[y - 1:y + h + 1, x - 1:x + b + 1] = bild

    elemente, kinder, i = [], [], 0
    for teil, dreh, winkel, flaechen, _ in alle:
        lokal = np.zeros(3) if winkel else np.array(dreh)
        ecken, seiten = {}, {}
        for f in flaechen:
            p, (h, b), (ox, oy) = f.p - lokal, massen[i], orte[i]
            i += 1
            namen = {}

            def ecke(z, s):
                s2 = s % (p.shape[1] - 1)
                s2 = 0 if np.ptp(p[z], 0).max() < 1e-6 else s2
                if (z, s2) not in namen:
                    namen[z, s2] = f"v{len(ecken):x}"
                    ecken[namen[z, s2]] = [round(float(v) * EINHEIT, 4) for v in p[z, s2]]
                return namen[z, s2]
            for z in range(p.shape[0] - 1):
                for s in range(p.shape[1] - 1):
                    uv, folge = {}, []
                    for zz, ss in ((z, s), (z, s + 1), (z + 1, s + 1), (z + 1, s)):
                        e = ecke(zz, ss)
                        if e not in uv:
                            folge.append(e)
                            pol = np.ptp(p[zz], 0).max() < 1e-6
                            uv[e] = [round(ox + (s + 0.5 if pol else ss) / (p.shape[1] - 1) * b, 3), round(oy + zz / (p.shape[0] - 1) * h, 3)]
                    if len(folge) >= 3:
                        seiten[f"f{len(seiten):x}"] = {"uv": uv, "vertices": folge, "texture": 0}
        kennung = str(uuid.uuid5(uuid.NAMESPACE_URL, f"{name}/{teil}"))
        elemente.append({"name": teil, "color": 0, "origin": [round(float(v) * EINHEIT, 4) for v in dreh], "rotation": [0, 0, winkel], "shading": "smooth" if glatt else "flat", "export": True,
                         "visibility": True, "locked": False, "render_order": "default", "allow_mirror_modeling": True, "vertices": ecken, "faces": seiten, "type": "mesh", "uuid": kennung})
        kinder.append(kennung)

    puffer = io.BytesIO()
    Image.fromarray(np.clip(atlas, 0, 255).astype(np.uint8)).save(puffer, "PNG", optimize=True)
    gruppen, aussen = [], kinder
    if gruppe:
        kennung = str(uuid.uuid5(uuid.NAMESPACE_URL, f"{name}/{gruppe[0]}"))
        drin = [k for k, t in zip(kinder, alle) if t[4]]
        aussen = [k for k in kinder if k not in drin] + [{"uuid": kennung, "isOpen": True, "children": drin}]
        gruppen = [{"name": gruppe[0], "uuid": kennung, "export": True, "visibility": True, "origin": [v * EINHEIT for v in gruppe[1]], "rotation": [0, 0, 0], "color": 0}]
    projekt = {
        "meta": {"format_version": "5.0", "model_format": "free", "box_uv": False}, "name": name, "resolution": {"width": breite, "height": hoehe_}, "elements": elemente,
        "groups": gruppen, "outliner": aussen,
        "textures": [{"name": name, "id": "0", "width": breite, "height": hoehe_, "uv_width": breite, "uv_height": hoehe_, "render_mode": "default", "render_sides": "auto", "visible": True,
                      "internal": True, "saved": True, "uuid": str(uuid.uuid5(uuid.NAMESPACE_URL, f"{name}/textur")), "source": "data:image/png;base64," + base64.b64encode(puffer.getvalue()).decode()}],
    }
    ziel.parent.mkdir(parents=True, exist_ok=True)
    ziel.write_text(json.dumps(projekt), encoding="utf-8")
    ziel.with_suffix(".png").write_bytes(puffer.getvalue())
    print(f"{ziel}: {sum(len(e['faces']) for e in elemente)} Flächen, Atlas {zeilen} von {hoehe_} Zeilen belegt")


if __name__ == "__main__":
    bauen(Path(sys.argv[1]), "brom", teile(), [ATLAS], ("Kopf", (4.6, 0.8, -0.3)))
