#!/usr/bin/env python3
"""Baut Maschinen, Wagen, Lager, Goldhaufen und Ader als Blockbench-Projekte, gemalt wie Brom. Eigener Code, keine KI-Modelle.

    py -3 tools/modelle/maschinen.py <zielordner> [name ...]

Danach jedes Projekt in Blockbench öffnen und als glTF (binär, Texturen eingebettet, Maßstab 16) nach game/assets/modelle/ ausgeben.
Achsen wie in brom.py: y nach oben, z zur Kamera. Das Spiel zeigt alles auf ein Viertel verkleinert, deshalb zählen große, klare Formen.
Bewegliche Teile, die game/src/MineView.cs sucht: Spitze (Bohrer), Pickel (Hacke), Ladung (Wagen).
Namen, die mit Gold, Glut oder Licht beginnen, leuchten im Spiel, siehe game/src/Look.cs.
"""
import math
import sys
from pathlib import Path

import numpy as np

import brom
from brom import Flaeche, bahn, bauen, einfach, halbkugel, rauschen, zufall

DICHTE = 44  # Bildpunkte je Meter im Modell
brom.REIHEN["herz"] = brom.farben("2a0410", "5c0a1e", "98142e", "cf203c", "ee3f58", "ff7a86", "ffd2cf")


# ---------- Formen ----------

def gleich(p, schritt):
    """Teilt Zeilen und Spalten so, dass Bildpunkte überall etwa gleich groß werden."""
    p = np.asarray(p, float)
    for achse in (0, 1):
        q = np.moveaxis(p, achse, 0)
        neu = [q[:1]]
        for a, b in zip(q[:-1], q[1:]):
            n = min(5, max(1, math.ceil(np.linalg.norm(b - a, axis=-1).max() / schritt - 0.2)))
            neu += [(a + (b - a) * i / n)[None] for i in range(1, n + 1)]
        p = np.moveaxis(np.concatenate(neu), 0, achse)
    return p


def dreh(x=0, y=0, z=0):
    a, b, c = np.radians((x, y, z))
    mx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
    my = np.array([[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]])
    mz = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]])
    return mz @ my @ mx


def prisma(ringe, malen, ecken=8, start=0.0, schritt=0.3):
    """Wie bahn, aber mit flachen Deckeln: Räder, Balken, Münzen."""
    f = bahn(ringe, malen, ecken, DICHTE, start, spitze=(False, False))
    deckel = [np.repeat(f.p[i][:-1].mean(0)[None], ecken + 1, 0)[None] for i in (0, -1)]
    return Flaeche(gleich(np.concatenate([deckel[0], f.p, deckel[1]]), schritt), malen, DICHTE)


def quader(mitte, masse, malen, m=None, oben=1.0, schritt=0.3):
    """Kiste, oben kann sie schmaler oder breiter sein als unten."""
    x, y, z = np.array(masse) / 2
    ring = np.array([(-x, 0, z), (x, 0, z), (x, 0, -z), (-x, 0, -z), (-x, 0, z)])
    unten, dach = ring + (0, -y, 0), ring * (oben, 1, oben) + (0, y, 0)
    p = np.stack([unten * 0 + (0, -y, 0), unten, dach, dach * 0 + (0, y, 0)])
    return Flaeche(gleich(p @ (np.eye(3) if m is None else m).T + mitte, schritt), malen, DICHTE)


def ball(mitte, masse, malen, zeilen=5, spalten=8, beule=0.0, form=1.0, m=None):
    p = halbkugel(1, malen, zeilen, spalten, voll=True).p[..., [0, 2, 1]]  # Pol nach oben
    if form != 1:
        p = np.sign(p) * abs(p) ** form
    if beule:
        p = p * (1 + beule * (rauschen(p * 1.0 + np.array(mitte) * 9, 1.6)[..., None] - 0.5))
        p[:, -1] = p[:, 0]
    p = p * masse
    return Flaeche(p @ (np.eye(3) if m is None else m).T + mitte, malen, DICHTE)


def zylinder(von, nach, dick, malen, ecken=8, nach_dick=None, start=0.0, schritt=0.3):
    return prisma([(von, dick, dick), (nach, nach_dick or dick, nach_dick or dick)], malen, ecken, start, schritt)


# ---------- Malweisen ----------

def latten(name="holz", achse=0, breite=0.12, basis=0.55):
    """Bretter mit dunklen Fugen und Nägeln."""
    def malen(k):
        reihe = np.full(k.p.shape[:-1], name, object)
        t = k.p[..., achse] / breite + 100.5
        brett = np.floor(t)
        hell = basis + 0.24 * (k.ao - 0.6) + 0.12 * k.n[..., 1] + 0.22 * (zufall(np.stack([brett, brett * 0, brett * 0 + 3], -1)) - 0.5)
        hell = hell + 0.22 * (rauschen(k.p * np.where(np.arange(3) == achse, 4.0, 1.0), 6) - 0.5)
        return reihe, np.where(t - brett < 0.16, hell - 0.28, hell)
    return malen


def blech(name="rot", basis=0.55, rost=0.72):
    """Lackiertes Blech mit abgestoßenen Kanten und Rost."""
    def malen(k):
        reihe, hell = einfach(name, basis)(k)
        ab = rauschen(k.p, 9) * 0.7 + rauschen(k.p, 23) * 0.3
        reihe[ab > rost] = "leder"
        return reihe, np.where((ab > rost - 0.04) & (ab <= rost), hell + 0.2, hell)
    return malen


def gold(k):
    reihe, hell = einfach("gold", 0.36)(k)
    hell = hell + 0.16 * k.n[..., 1]
    return reihe, np.where(zufall(k.p * 31) > 0.93, 1.0, hell)


def leuchtet(name, hell=0.9):
    return lambda k: (np.full(k.p.shape[:-1], name, object), np.full(k.p.shape[:-1], hell) - 0.25 * (rauschen(k.p, 12) - 0.3))


def rad(k):
    """Holzrad mit Eisenreifen und Speichen auf den Deckeln."""
    m = k.p[..., :2] - k.p[..., :2].reshape(-1, 2).mean(0)
    r = np.hypot(m[..., 0], m[..., 1])
    r = r / r.max()
    w = np.arctan2(m[..., 1], m[..., 0])
    reihe = np.where(r > 0.78, "eisen", "holz").astype(object)
    hell = np.where(r > 0.78, 0.45, np.where((abs(np.sin(w * 2)) < 0.42) | (r < 0.25), 0.66, 0.08))
    return reihe, hell


def streifen(a, b, achse, breite):
    def malen(k):
        reihe, hell = einfach(a, 0.62)(k)
        reihe[(k.p[..., achse] / breite) % 1 < 0.45] = b
        return reihe, hell
    return malen


def gewinde(k):
    """Schräge Rillen. Dreht sich die Spitze, laufen sie nach unten."""
    w = np.arctan2(k.p[..., 2], k.p[..., 0]) / (2 * math.pi)
    rille = (k.p[..., 1] * 7 + w) % 1
    reihe = np.full(k.p.shape[:-1], "eisen", object)
    return reihe, np.where(rille < 0.42, 0.22, np.where(rille < 0.55, 0.95, 0.7))


def schindeln(k):
    """Dachziegel in versetzten Reihen, zum First hin heller, mit Moosflecken."""
    q = np.hypot(k.p[..., 0], 0) / 0.17
    zeile = np.floor(q)
    spalte = k.p[..., 2] / 0.2 + 0.5 * (zeile % 2) + 50
    reihe = np.full(k.p.shape[:-1], "rot", object)
    hell = 0.56 + 0.16 * (zufall(np.stack([np.floor(spalte), zeile, zeile * 0], -1)) - 0.5) + 0.2 * (k.ao - 0.6)
    hell = np.where((q - zeile > 0.78) | (spalte % 1 < 0.13), hell - 0.3, hell)
    moos = rauschen(k.p, 3.2) + 0.3 * (rauschen(k.p, 11) - 0.5) > 0.66
    reihe[moos] = "moos"
    return reihe, np.where(moos, 0.5 + 0.4 * (rauschen(k.p, 9) - 0.5), hell)


def mauer(k):
    """Bruchsteine unten, Balken und Putz darüber."""
    x, y, z = np.moveaxis(k.p, -1, 0)
    entlang = np.where(abs(k.n[..., 2]) > abs(k.n[..., 0]), x, z)
    zeile = np.floor(y / 0.15)
    s = entlang / 0.27 + 0.5 * (zeile % 2) + 40
    stein = 0.5 + 0.4 * (zufall(np.stack([np.floor(s), zeile, zeile * 0 + 5], -1)) - 0.5)
    stein = np.where((s % 1 < 0.13) | (y / 0.15 % 1 < 0.2), 0.12, stein)
    reihe = np.full(x.shape, "wolle", object)
    hell = 0.55 + 0.3 * (k.ao - 0.6) + 0.2 * (rauschen(k.p, 6) - 0.5)
    balken = (abs(entlang) > 0.71) | (abs(y - 1.03) < 0.08) | (abs(y - 0.40) < 0.05)
    reihe[balken] = "holz"
    hell = np.where(balken, 0.42 + 0.3 * (rauschen(k.p, 14) - 0.5), hell)
    unten = y < 0.36
    reihe[unten] = "stein"
    return reihe, np.where(unten, stein + 0.2 * (k.ao - 0.6), hell)


# ---------- Modelle: Name, Drehpunkt, Winkel, Flächen, Gruppe ----------

def teil(name, flaechen, punkt=(0, 0, 0)):
    return name, punkt, 0, flaechen, None


def bohrer():
    """Dampfbohrer auf drei Beinen: liegender Kessel, Schornstein, Messingringe."""
    gestell = []
    for w in (0.5, 2.6, 4.7):
        c, s = math.cos(w), math.sin(w)
        gestell.append(zylinder((0.12 * c, 0.58, 0.12 * s), (0.34 * c, 0.02, 0.34 * s), 0.045, einfach("holz", 0.6, 0.3), 5))
        gestell.append(quader((0.35 * c, 0.03, 0.35 * s), (0.13, 0.06, 0.13), einfach("eisen", 0.5)))
    gestell += [prisma([((x, 0.68, 0), d, d) for x, d in ((-0.29, 0.11), (-0.24, 0.17), (0.20, 0.17), (0.25, 0.11))], blech(), 10),
                *[zylinder((x, 0.68, 0), (x + 0.05, 0.68, 0), 0.185, einfach("messing", 0.7), 10) for x in (-0.18, 0.09)],
                zylinder((-0.15, 0.80, -0.02), (-0.15, 1.05, -0.02), 0.045, einfach("eisen", 0.4), 7), zylinder((-0.15, 1.03, -0.02), (-0.15, 1.13, -0.02), 0.06, einfach("eisen", 0.6), 7, 0.09),
                zylinder((-0.03, 0.70, 0.15), (-0.03, 0.70, 0.20), 0.075, einfach("wolle", 0.9), 8), quader((-0.02, 0.715, 0.205), (0.015, 0.07, 0.01), einfach("rot", 0.5), dreh(z=-35)),
                zylinder((0.24, 0.68, 0), (0.33, 0.68, 0), 0.03, einfach("eisen", 0.6), 6), zylinder((0.31, 0.68, 0), (0.35, 0.68, 0), 0.12, einfach("messing", 0.6), 8)]
    spitze = [prisma([((0, 0.56, 0), 0.11, 0.11), ((0, 0.40, 0), 0.115, 0.115), ((0, 0.18, 0), 0.08, 0.08), ((0, -0.02, 0), 0.012, 0.012)], gewinde, 8),
              quader((0, 0.46, 0), (0.30, 0.05, 0.05), einfach("messing", 0.75))]
    return [teil("Gestell", gestell), teil("Spitze", spitze, (0, 0.5, 0))]


def herz(mitte, breite, tiefe, malen):
    """Herz in der Bildebene, die Spitze zeigt nach unten."""
    x, y, z = mitte
    return [ball((x + 0.24 * breite * s, y + 0.18 * breite, z), (0.29 * breite, 0.29 * breite, tiefe), malen, 6, 10) for s in (-1, 1)] + [
        prisma([((x, y + 0.20 * breite, z), tiefe * 0.95, 0.50 * breite), ((x, y - 0.05 * breite, z), tiefe * 0.8, 0.36 * breite), ((x, y - 0.50 * breite, z), 0.01, 0.01)], malen, 10)]


def taktbohrer():
    """Ramme, die mit dem Herzschlag fällt: hoher Bock, rotes Kesselherz und ein schwerer Meißel."""
    bock = [balken((0.34 * x, 0, 0.24 * z), (0.13 * x, 1.12, 0.10 * z), 0.065, 0.65 if z > 0 else 0.42) for x in (-1, 1) for z in (-1, 1)]
    bock += [quader((0, 1.14, 0), (0.42, 0.08, 0.34), einfach("eisen", 0.5)), balken((-0.27, 0.36, 0.17), (0.27, 0.36, 0.17), 0.05, 0.7), balken((-0.27, 0.36, -0.17), (0.27, 0.36, -0.17), 0.05, 0.45)]
    bock += [zylinder((-0.10, 1.16, -0.05), (-0.10, 1.40, -0.05), 0.045, einfach("eisen", 0.4), 7), zylinder((-0.10, 1.38, -0.05), (-0.10, 1.47, -0.05), 0.06, einfach("eisen", 0.6), 7, 0.09)]
    ramme = [zylinder((0, 0.98, 0), (0, 0.52, 0), 0.05, einfach("messing", 0.7), 8), *herz((0, 0.74, 0.12), 0.34, 0.11, einfach("herz", 0.6)),
             prisma([((0, 0.54, 0), 0.13, 0.13), ((0, 0.40, 0), 0.13, 0.13), ((0, 0.18, 0), 0.075, 0.075), ((0, 0.0, 0), 0.012, 0.012)], einfach("eisen", 0.7), 8),
             zylinder((0, 0.44, 0), (0, 0.50, 0), 0.15, einfach("messing", 0.75), 10)]
    return [teil("Bock", bock), teil("Ramme", ramme, (0, 0.5, 0))]


def sammler():
    """Bergmann mit Kiepe voller Gold auf dem Rücken und einem Rechen."""
    figur = [t for t in hacke() if t[0] == "Figur"][0][3]
    kiepe = [bahn([((0, 0.22, -0.23), 0.10, 0.12), ((0, 0.40, -0.25), 0.13, 0.16), ((0, 0.56, -0.26), 0.15, 0.19)], latten(achse=1, breite=0.07), 8, DICHTE, spitze=(True, False)),
             *[ball((0.07 * x, 0.57, -0.26 + 0.07 * z), (0.08, 0.06, 0.07), gold, 4, 6, 0.5, m=dreh(40 * x, 50 * z, 30)) for x, z in ((-1, 0), (1, 0), (0, 1), (0, -1), (0, 0))]]
    rechen = [zylinder((0.12, 0.34, 0.03), (0.21, 0.33, 0.12), 0.045, einfach("flicken", 0.62), 6), ball((0.215, 0.33, 0.13), (0.05, 0.05, 0.05), einfach("gesicht", 0.66), 4, 6),
              zylinder((0.20, 0.66, 0.02), (0.24, 0.04, 0.34), 0.022, einfach("holz", 0.7), 6), quader((0.24, 0.05, 0.35), (0.34, 0.04, 0.05), einfach("eisen", 0.6)),
              *[quader((0.24 + 0.075 * i, 0.02, 0.37), (0.025, 0.07, 0.03), einfach("eisen", 0.75)) for i in range(-2, 3)]]
    return [teil("Figur", figur + kiepe), teil("Rechen", rechen, (0.12, 0.34, 0.06))]


def klemmkeil():
    """Stützbalken mit eisernen Schuhen und zwei Keilen darunter."""
    f = [quader((0, 0.56, 0), (0.24, 0.86, 0.24), latten(achse=1, breite=0.12)), quader((0, 1.01, 0), (0.56, 0.10, 0.36), einfach("eisen", 0.55)), quader((0, 0.10, 0), (0.62, 0.10, 0.40), einfach("eisen", 0.45))]
    f += [quader((0, y, 0), (0.28, 0.07, 0.28), einfach("messing", 0.7)) for y in (0.30, 0.82)]
    f += [prisma([((0.10 * s, 0.05, 0), 0.10, 0.17), ((0.42 * s, 0.03, 0), 0.03, 0.17)], einfach("rot", 0.6), 4, 45) for s in (-1, 1)]
    return [teil("Keil", f)]


def herzstein():
    """Herzstein: rotes, von innen glühendes Herz in einer Kruste aus Fels."""
    kruste = [ball((0.26 * math.cos(w), 0.08, 0.20 * math.sin(w)), (0.17, 0.13, 0.15), einfach("eisen", 0.45), 4, 6, 0.4, m=dreh(40 * i, 55 * i, 20)) for i, w in enumerate(np.linspace(0, 2 * math.pi, 6, endpoint=False))]
    return [teil("Kruste", kruste), teil("Glut", herz((0, 0.50, 0), 0.72, 0.20, leuchtet("herz", 0.62)))]


def hacke():
    """Kleiner Bergmann mit großem Kopf, gelbem Helm und Stirnlampe."""
    stoff, haut = einfach("flicken", 0.62), einfach("gesicht", 0.66)
    figur = []
    for s in (-1, 1):
        figur += [quader((0.075 * s, 0.045, 0.02), (0.115, 0.09, 0.19), einfach("leder", 0.45), oben=0.85), zylinder((0.07 * s, 0.07, 0), (0.06 * s, 0.20, 0), 0.055, stoff, 6)]
    figur += [prisma([((0, 0.15, 0), 0.12, 0.15), ((0, 0.24, 0), 0.135, 0.165), ((0, 0.38, 0), 0.10, 0.13)], stoff, 8),
              zylinder((0, 0.205, 0), (0, 0.24, 0), 0.172, einfach("leder", 0.4), 8), quader((0, 0.222, 0.15), (0.07, 0.055, 0.03), einfach("messing", 0.8)),
              quader((0, 0.31, -0.14), (0.20, 0.18, 0.11), einfach("holz", 0.5)),
              ball((0, 0.48, 0.01), (0.145, 0.14, 0.135), haut), ball((0, 0.46, 0.155), (0.042, 0.038, 0.04), einfach("rosig", 0.8), 4, 6),
              *[quader((0.055 * s, 0.505, 0.135), (0.026, 0.036, 0.02), einfach("leder", 0.0)) for s in (-1, 1)],
              prisma([((0, 0.45, 0.05), 0.105, 0.135), ((0, 0.36, 0.09), 0.08, 0.12), ((0, 0.27, 0.11), 0.02, 0.03)], einfach("wolle", 0.8, 0.3), 8),
              zylinder((0, 0.545, 0.01), (0, 0.575, 0.01), 0.20, einfach("gold", 0.5), 10), ball((0, 0.57, 0.0), (0.155, 0.13, 0.155), einfach("gold", 0.68), 6, 10),
              zylinder((0, 0.60, 0.13), (0, 0.60, 0.185), 0.05, einfach("eisen", 0.4), 8),
              zylinder((-0.13, 0.35, 0.0), (-0.17, 0.22, 0.07), 0.045, stoff, 6), ball((-0.175, 0.20, 0.08), (0.05, 0.05, 0.05), haut, 4, 6)]
    pickel = [zylinder((0.12, 0.34, 0.03), (0.21, 0.33, 0.06), 0.045, stoff, 6), ball((0.215, 0.33, 0.06), (0.05, 0.05, 0.05), haut, 4, 6),
              quader((0.22, 0.46, 0.06), (0.045, 0.56, 0.045), einfach("holz", 0.62)), quader((0.22, 0.72, 0.06), (0.09, 0.08, 0.07), einfach("eisen", 0.4)),
              bahn([((0.24, 0.73, 0.06), 0.04, 0.032), ((0.36, 0.71, 0.06), 0.032, 0.026), ((0.47, 0.63, 0.06), 0.008, 0.008)], einfach("eisen", 0.8), 5, DICHTE),
              bahn([((0.20, 0.73, 0.06), 0.04, 0.032), ((0.08, 0.71, 0.06), 0.032, 0.026), ((-0.03, 0.63, 0.06), 0.008, 0.008)], einfach("eisen", 0.8), 5, DICHTE)]
    return [teil("Figur", figur), teil("Pickel", pickel, (0.12, 0.26, 0.06)), teil("Licht", [ball((0, 0.60, 0.19), (0.042, 0.042, 0.02), leuchtet("auge", 0.98), 4, 7)])]


def daempfer():
    """Kissenstapel auf einem Rost, mit Gurten festgezurrt."""
    kissen = [quader((0, 0.045, 0), (0.78, 0.07, 0.56), latten(achse=0, breite=0.13)),
              ball((0, 0.20, 0), (0.42, 0.16, 0.32), streifen("wolle", "rot", 0, 0.16), 6, 12, 0.12, 0.62),
              ball((0.02, 0.43, 0), (0.36, 0.15, 0.27), einfach("flicken", 0.75), 6, 12, 0.12, 0.62, dreh(y=8)),
              ball((-0.02, 0.62, 0), (0.24, 0.10, 0.19), streifen("wolle", "flicken", 2, 0.12), 6, 10, 0.12, 0.62, dreh(y=-12))]
    bogen = np.array([(0, 0.08, 0.30), (0, 0.22, 0.345), (0, 0.36, 0.32), (0, 0.46, 0.30), (0, 0.60, 0.22), (0, 0.72, 0.12), (0, 0.735, 0)])
    bogen = np.concatenate([bogen, bogen[-2::-1] * (1, 1, -1)])
    bogen = (bogen - (0, 0.3, 0)) * 1.05 + (0, 0.3, 0)
    innen = (bogen - (0, 0.3, 0)) * 0.93 + (0, 0.3, 0)
    gurte = [Flaeche(np.stack([bogen + (x, 0, 0), bogen + (x + 0.08, 0, 0), innen + (x + 0.08, 0, 0), innen + (x, 0, 0), bogen + (x, 0, 0)], 1), einfach("leder", 0.55), DICHTE) for x in (-0.18, 0.10)]
    schnallen = [quader((x + 0.04, 0.40, 0.34), (0.11, 0.09, 0.03), einfach("messing", 0.8)) for x in (-0.18, 0.10)]
    return [teil("Daempfer", kissen + gurte + schnallen)]


def wagen():
    """Lore aus Brettern, oben breiter, mit Eisenrand und vier Rädern."""
    def ring(y, x, z):
        return [(-x, y, z), (x, y, z), (x, y, -z), (-x, y, -z), (-x, y, z)]
    mitte = [(0, 0.16, 0)] * 5
    wanne = Flaeche(gleich([mitte, ring(0.16, 0.25, 0.16), ring(0.46, 0.36, 0.25), ring(0.46, 0.31, 0.20), ring(0.24, 0.24, 0.14), [(0, 0.24, 0)] * 5], 0.2), latten(achse=1, breite=0.105), DICHTE)
    kasten = [wanne]
    for s in (-1, 1):
        kasten += [quader((0, 0.455, 0.235 * s), (0.76, 0.06, 0.06), einfach("eisen", 0.62)), quader((0.345 * s, 0.455, 0), (0.06, 0.06, 0.50), einfach("eisen", 0.62)),
                   quader((0.17 * s, 0.31, 0.205), (0.05, 0.31, 0.03), einfach("eisen", 0.55), dreh(x=16)), quader((0.42 * s, 0.17, 0), (0.12, 0.06, 0.08), einfach("eisen", 0.4))]
        kasten += [zylinder((x, 0.12, 0.19 * s), (x, 0.12, 0.25 * s), 0.12, rad, 10) for x in (-0.19, 0.19)]
    kasten.append(quader((0, 0.15, 0), (0.60, 0.05, 0.26), einfach("eisen", 0.35)))
    orte = [(-0.19, 0.42, 0.05), (0.18, 0.43, 0.06), (0, 0.45, -0.07), (0.01, 0.47, 0.10), (-0.10, 0.52, -0.02), (0.12, 0.52, 0.0), (0.01, 0.57, 0.03)]
    ladung = [ball(o, (0.12, 0.10, 0.11), gold, 4, 6, 0.5, m=dreh(20 * i, 50 * i, 35 * i)) for i, o in enumerate(orte)]
    return [teil("Kasten", kasten), teil("Ladung", ladung, (0, 0.36, 0))]


def lager():
    """Schatzhütte: Bruchstein, Fachwerk, schiefes Ziegeldach, Fässer und eine Goldmünze als Schild."""
    haus = [quader((0, 0.55, 0), (1.6, 1.1, 1.1), mauer),
            prisma([((0, 1.34, -0.50), 0.50, 0.94), ((0, 1.34, 0.52), 0.50, 0.94)], latten(achse=0, breite=0.17), 3, 90),
            quader((-0.50, 1.42, 0), (1.32, 0.11, 1.46), schindeln, dreh(z=39)), quader((0.50, 1.42, 0), (1.32, 0.11, 1.46), schindeln, dreh(z=-39)),
            quader((0, 1.85, 0), (0.16, 0.12, 1.54), einfach("holz", 0.55)),
            quader((0.48, 1.72, -0.25), (0.26, 0.75, 0.26), einfach("stein", 0.55, 0.3)), quader((0.48, 2.10, -0.25), (0.34, 0.09, 0.34), einfach("stein", 0.4)),
            # Tür mit Rahmen und Eisenbändern
            quader((-0.16, 0.41, 0.56), (0.62, 0.82, 0.05), latten(achse=0, breite=0.13, basis=0.36)),
            *[quader((-0.16 + 0.34 * s, 0.42, 0.58), (0.09, 0.86, 0.09), einfach("holz", 0.7)) for s in (-1, 1)], quader((-0.16, 0.87, 0.58), (0.84, 0.11, 0.11), einfach("holz", 0.7)),
            *[quader((-0.16, y, 0.595), (0.52, 0.06, 0.02), einfach("eisen", 0.6)) for y in (0.22, 0.62)], ball((0.05, 0.42, 0.61), (0.04, 0.04, 0.04), einfach("messing", 0.9), 4, 6),
            quader((0.48, 0.66, 0.56), (0.40, 0.40, 0.05), einfach("holz", 0.6)),
            quader((-0.16, 0.03, 0.70), (0.72, 0.07, 0.26), einfach("stein", 0.6))]
    for x, z in ((0.98, 0.36), (1.06, 0.02)):
        haus += [prisma([((x, 0.0, z), 0.14, 0.14), ((x, 0.2, z), 0.18, 0.18), ((x, 0.4, z), 0.14, 0.14)], einfach("holz", 0.55, 0.4), 9),
                 *[zylinder((x, y, z), (x, y + 0.04, z), 0.178, einfach("eisen", 0.5), 9) for y in (0.08, 0.28)]]
    licht = [quader((0.48 + 0.09 * sx, 0.66 + 0.09 * sy, 0.59), (0.145, 0.145, 0.02), leuchtet("gold", 0.82)) for sx in (-1, 1) for sy in (-1, 1)]
    muenze = [zylinder((-0.0, 1.27, 0.52), (-0.0, 1.27, 0.60), 0.20, gold, 12)]
    vorrat = [ball((0.98 + 0.07 * math.cos(i * 2.4), 0.42 + 0.03 * (i % 2), 0.36 + 0.07 * math.sin(i * 2.4)), (0.07, 0.06, 0.07), gold, 4, 6, 0.5) for i in range(4)]
    return [teil("Lager", haus), teil("Licht", licht), teil("Gold", muenze + vorrat)]


def haufen():
    """Brocken und Münzen, grob als Kegel geschüttet."""
    teile = []
    for i in range(16):
        w, r = i * 2.4, 0.36 * (i / 15) ** 0.6
        g = 0.13 - 0.03 * (i % 3)
        teile.append(ball((r * math.cos(w), 0.31 - 0.75 * r + 0.02 * (i % 2), 0.85 * r * math.sin(w)), (g, g * 0.85, g * 0.95), gold, 4, 6, 0.55, m=dreh(40 * i, 70 * i, 25 * i)))
    for i in range(7):
        w = i * 0.9 + 0.35
        c, s, y = 0.36 * math.cos(w), 0.33 * math.sin(w), 0.10 + 0.05 * (i % 3)
        achse = dreh(35 * s / 0.33, 0, -35 * c / 0.36) @ np.array([0, 0.03, 0])
        teile.append(zylinder(np.array([c, y, s]), np.array([c, y, s]) + achse, 0.085, einfach("gold", 0.5), 8))
    return [teil("Gold", teile)]


def ader():
    """Aufgeplatzte Haut, aus der Goldkristalle wachsen. Liegt flach auf."""
    riss, glut = [], []
    for i in range(9):
        w = i * 2 * math.pi / 9 + 0.25 * (i % 2)
        lang = 0.36 + 0.16 * ((i * 5) % 4) / 3
        c, s = math.cos(w), math.sin(w)
        riss.append(bahn([((0.05 * c, 0.02, 0.05 * s), 0.05, 0.12), ((lang * 0.6 * c, 0.02, lang * 0.6 * s), 0.05, 0.09), ((lang * 1.25 * c, 0.0, lang * 1.25 * s), 0.02, 0.02)], einfach("rosig", 0.18), 6, DICHTE))
    for i in range(9):
        w, r = i * 2.4, 0.09 * i ** 0.62
        c, s, hoch = r * math.cos(w), r * math.sin(w), 0.42 - 0.035 * i
        kipp = np.array([c * 1.0, hoch, s * 1.0])
        von = np.array([c, 0.0, s])
        glut.append(bahn([(von, 0.075, 0.075), (von + kipp * 0.7, 0.085, 0.085), (von + kipp, 0.012, 0.012)], leuchtet("gold", 0.8 if i % 2 else 0.62), 5, DICHTE))
    return [teil("Riss", riss), teil("Glut", glut)]


# ---------- Wege: Bausteine von 2 m Länge oder Höhe, die game/src/WorksView.cs aneinandersetzt ----------

def gleis():
    """Schienen auf Schwellen, 2 m entlang x."""
    f = [quader((x, 0.03, 0), (0.17, 0.06, 0.74), einfach("holz", 0.42 + 0.08 * (i % 2)), dreh(y=4 * (-1) ** i)) for i, x in enumerate((-0.75, -0.25, 0.25, 0.75))]
    return [teil("Gleis", f + [quader((0, 0.09, 0.22 * s), (2.0, 0.07, 0.07), einfach("eisen", 0.72)) for s in (-1, 1)])]


def balken(von, nach, dick, basis=0.55):
    return zylinder(von, nach, dick, einfach("holz", basis, 0.35), 4, start=45)


def turm():
    """Stockwerk eines Förderturms mit zwei Schächten, 2 m hoch. Links geht es hinauf, rechts hinunter."""
    f = [balken((x, 0, z), (x, 2.0, z), 0.09, 0.60 if z > 0 else 0.35) for x in (-1.0, 0, 1.0) for z in (-0.45, 0.45)]
    f += [balken((-1.12, 1.92, z), (1.12, 1.92, z), 0.08, 0.68 if z > 0 else 0.38) for z in (-0.45, 0.45)]
    f += [balken((x, 1.92, -0.5), (x, 1.92, 0.5), 0.07) for x in (-1.0, 0, 1.0)]
    f += [balken((-0.95, 0.1, -0.45), (-0.05, 1.8, -0.45), 0.05, 0.30), balken((0.05, 1.8, -0.45), (0.95, 0.1, -0.45), 0.05, 0.30)]
    f += [quader((x, 1.92, 0.54), (0.2, 0.2, 0.04), einfach("eisen", 0.55)) for x in (-1.0, 0, 1.0)]
    return [teil("Turm", f)]


def turmkopf():
    """Dach mit Seilrad auf dem Förderturm."""
    f = [balken((x, 0, z), (x * 0.9, 0.9, z), 0.08) for x in (-1.0, 1.0) for z in (-0.45, 0.45)]
    f += [quader((-0.58, 1.14, 0), (1.42, 0.10, 1.4), schindeln, dreh(z=27)), quader((0.58, 1.14, 0), (1.42, 0.10, 1.4), schindeln, dreh(z=-27)), balken((0, 1.46, -0.74), (0, 1.46, 0.74), 0.09)]
    return [teil("Kopf", f), teil("Seilrad", [zylinder((0, 0.45, 0.40), (0, 0.45, 0.52), 0.42, rad, 12)], (0, 0.45, 0.46))]


def buehne():
    """Hängende Plattform, auf der ein Wagen im Turm fährt."""
    seil = einfach("wolle", 0.6)
    return [teil("Buehne", [quader((0, -0.05, 0), (0.92, 0.09, 0.72), latten(achse=0, breite=0.16))]
                 + [zylinder((x, 0, z), (0, 1.35, 0), 0.022, seil, 4) for x in (-0.42, 0.42) for z in (-0.32, 0.32)])]


def steg():
    """Hängebrücke, 2 m entlang x, mit Pfosten und Seilen."""
    f = [quader((-0.9 + 0.2 * i, 0.0, 0), (0.17, 0.06, 0.86), einfach("holz", 0.50 + 0.10 * (i * 7 % 3)), dreh(y=3 * (-1) ** i)) for i in range(10)]
    for z in (-0.44, 0.44):
        f += [balken((x, -0.05, z), (x, 0.50, z), 0.05, 0.6) for x in (-0.95, 0.0)]
        f += [zylinder((x, 0.46, z), (x + 0.96, 0.46, z), 0.025, einfach("wolle", 0.7), 5) for x in (-0.96, 0.0)]
    return [teil("Steg", f)]


def leiter():
    """Leiter, 2 m entlang y."""
    f = [balken((x, 0, 0), (x, 2.0, 0), 0.055, 0.72) for x in (-0.26, 0.26)]
    return [teil("Leiter", f + [balken((-0.32, y, 0.03), (0.32, y, 0.03), 0.045, 0.85) for y in np.arange(0.14, 2.0, 0.286)])]


def seilbahn():
    """Mast der Seilbahn mit liegendem Umlenkrad in 2,2 m Höhe. Die Seile laufen links und rechts am Rad vorbei."""
    f = [balken((0.42 * x, 0, 0.40 * z), (0.09 * x, 2.02, 0.09 * z), 0.09, 0.62 if z > 0 else 0.42) for x in (-1, 1) for z in (-1, 1)]
    for y, w in ((0.55, 0.36), (1.25, 0.23)):
        f += [balken((-w, y, w * s), (w, y, w * s), 0.05, 0.7) for s in (-1, 1)] + [balken((w * s, y, -w), (w * s, y, w), 0.05, 0.5) for s in (-1, 1)]
    f += [quader((0, 2.04, 0), (0.42, 0.12, 0.42), einfach("eisen", 0.5)), quader((0, 0.06, 0), (1.1, 0.10, 1.0), latten(achse=0, breite=0.16))]
    f += [balken((0, 2.6, 0), (0, 2.02, 0), 0.05), quader((0.17, 2.52, 0), (0.32, 0.20, 0.03), einfach("rot", 0.7), dreh(z=-6))]
    drehrad = [zylinder((0, 2.14, 0), (0, 2.26, 0), 0.42, rad, 12)] + [quader((0.30 * math.cos(a), 2.28, 0.30 * math.sin(a)), (0.10, 0.05, 0.10), einfach("messing", 0.8)) for a in (0, 2.09, 4.19)]
    return [teil("Mast", f), teil("Umlenkrad", drehrad, (0, 2.2, 0))]


def gondel():
    """Kübel am Bügel. Der Ursprung liegt auf dem Seil."""
    f = [quader((0, 0, 0), (0.22, 0.10, 0.09), einfach("eisen", 0.6)), zylinder((0, 0, 0), (0, -0.36, 0), 0.035, einfach("eisen", 0.5), 5)]
    f += [zylinder((0, -0.34, 0), (0.27 * s, -0.62, 0), 0.03, einfach("eisen", 0.55), 5) for s in (-1, 1)]
    f += [bahn([((0, -1.06, 0), 0.17, 0.19), ((0, -0.85, 0), 0.24, 0.27), ((0, -0.62, 0), 0.27, 0.30), ((0, -0.66, 0), 0.22, 0.25), ((0, -0.72, 0), 0.05, 0.05)], latten(achse=1, breite=0.12), 8, DICHTE)]
    f += [bahn([((0, -0.67, 0), 0.285, 0.315), ((0, -0.60, 0), 0.29, 0.32)], einfach("messing", 0.7), 8, DICHTE, spitze=(False, False))]
    ladung = [ball((0.12 * x, -0.58 + 0.05 * (x == 0), 0.11 * z), (0.12, 0.10, 0.11), gold, 4, 6, 0.5, m=dreh(40 * x, 50 * z, 30)) for x, z in ((-1, 0), (1, 0), (0, 1), (0, -1), (0, 0))]
    return [teil("Kuebel", f), teil("Ladung", ladung, (0, -0.6, 0))]


MODELLE = (bohrer, taktbohrer, sammler, klemmkeil, herzstein, hacke, daempfer, wagen, lager, haufen, ader, gleis, turm, turmkopf, buehne, steg, leiter, seilbahn, gondel)

if __name__ == "__main__":
    ordner, wahl = Path(sys.argv[1]), sys.argv[2:]
    for modell in MODELLE:
        if not wahl or modell.__name__ in wahl:
            bauen(ordner / f"{modell.__name__}.bbmodel", modell.__name__, modell(), [(128, 64), (128, 128), (256, 128), (256, 256), (512, 256), (512, 512)], glatt=False)
