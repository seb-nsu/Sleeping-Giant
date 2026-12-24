#!/usr/bin/env python3
"""Gibt .bbmodel-Projekte als .glb aus, wie der glTF-Export von Blockbench (Maßstab 16, Texturen eingebettet).

    py -3 tools/modelle/ausgeben.py <ordner mit .bbmodel> <zielordner> [name ...]

Damit braucht ein neues Modell kein offenes Blockbench. Kennt eine Ebene von Gruppen und Drehungen von Teilen um z.
"""
import base64
import json
import struct
import sys
from pathlib import Path

import numpy as np

EINHEIT = 16


def ausgeben(quelle: Path, ziel: Path) -> None:
    projekt = json.loads(quelle.read_text(encoding="utf-8"))
    breite, hoehe = projekt["resolution"]["width"], projekt["resolution"]["height"]
    puffer, sichten, zugriffe, knoten, netze = bytearray(), [], [], [], []

    def ablegen(daten: np.ndarray, art: str, ziel_art: int) -> int:
        sichten.append({"buffer": 0, "byteOffset": len(puffer), "byteLength": daten.nbytes, "target": ziel_art})
        puffer.extend(daten.tobytes())
        puffer.extend(b"\0" * (-len(puffer) % 4))
        zugriff = {"bufferView": len(sichten) - 1, "componentType": 5126 if daten.dtype == np.float32 else 5123, "count": len(daten), "type": art}
        if art == "VEC3":
            zugriff |= {"min": daten.min(0).tolist(), "max": daten.max(0).tolist()}
        zugriffe.append(zugriff)
        return len(zugriffe) - 1

    for teil in projekt["elements"]:
        if any(teil["rotation"][:2]):
            raise SystemExit(f"{quelle.name}: {teil['name']} ist nicht nur um z gedreht, das kann nur Blockbench ausgeben.")
        orte, normalen, bild, folge = [], [], [], []
        weich = {}
        if teil["shading"] == "smooth":
            for f in teil["faces"].values():
                p = np.array([teil["vertices"][v] for v in f["vertices"]], float)
                n = sum(np.cross(p[i] - p[0], p[i + 1] - p[0]) for i in range(1, len(p) - 1))
                for v in f["vertices"]:
                    weich[v] = weich.get(v, 0) + n / max(np.linalg.norm(n), 1e-12)
        for f in teil["faces"].values():
            p = np.array([teil["vertices"][v] for v in f["vertices"]], float) / EINHEIT
            n = sum(np.cross(p[i] - p[0], p[i + 1] - p[0]) for i in range(1, len(p) - 1))
            if np.linalg.norm(n) < 1e-12:
                continue
            start = len(orte)
            orte += list(p)
            normalen += [weich[v] / max(np.linalg.norm(weich[v]), 1e-12) for v in f["vertices"]] if weich else [n / np.linalg.norm(n)] * len(p)
            bild += [(f["uv"][v][0] / breite, f["uv"][v][1] / hoehe) for v in f["vertices"]]
            folge += [start + j for i in range(1, len(p) - 1) for j in (0, i, i + 1)]
        netze.append({"primitives": [{"mode": 4, "material": 0, "attributes": {
            "POSITION": ablegen(np.array(orte, np.float32), "VEC3", 34962), "NORMAL": ablegen(np.array(normalen, np.float32), "VEC3", 34962),
            "TEXCOORD_0": ablegen(np.array(bild, np.float32), "VEC2", 34962)}, "indices": ablegen(np.array(folge, np.uint16), "SCALAR", 34963)}]})
        knoten.append({"name": teil["name"], "mesh": len(netze) - 1, "translation": [v / EINHEIT for v in teil["origin"]]})
        if teil["rotation"][2]:
            w = np.radians(teil["rotation"][2]) / 2
            knoten[-1]["rotation"] = [0, 0, float(np.sin(w)), float(np.cos(w))]

    # Gruppen werden eigene Knoten, ihre Teile hängen daran.
    oben = list(range(len(knoten)))
    nummer = {teil["uuid"]: i for i, teil in enumerate(projekt["elements"])}
    for gruppe in projekt["groups"]:
        drin = [nummer[k] for e in projekt["outliner"] if isinstance(e, dict) and e["uuid"] == gruppe["uuid"] for k in e["children"]]
        ort = np.array(gruppe["origin"], float) / EINHEIT
        for i in drin:
            knoten[i]["translation"] = [float(v) for v in np.array(knoten[i]["translation"]) - ort]
        oben = [i for i in oben if i not in drin] + [len(knoten)]
        knoten.append({"name": gruppe["name"], "translation": ort.tolist(), "children": drin})

    png = base64.b64decode(projekt["textures"][0]["source"].split(",")[1])
    sichten.append({"buffer": 0, "byteOffset": len(puffer), "byteLength": len(png)})
    puffer.extend(png + b"\0" * (-len(png) % 4))
    kopf = {"asset": {"version": "2.0", "generator": "tools/modelle/ausgeben.py"}, "scene": 0, "scenes": [{"nodes": oben}], "nodes": knoten, "meshes": netze,
            "materials": [{"pbrMetallicRoughness": {"metallicFactor": 0, "roughnessFactor": 1, "baseColorTexture": {"index": 0}}, "alphaMode": "MASK", "alphaCutoff": 0.05, "doubleSided": True}],
            "textures": [{"sampler": 0, "source": 0, "name": projekt["name"]}], "samplers": [{"magFilter": 9728, "minFilter": 9728, "wrapS": 33071, "wrapT": 33071}],
            "images": [{"mimeType": "image/png", "bufferView": len(sichten) - 1}], "bufferViews": sichten, "accessors": zugriffe, "buffers": [{"byteLength": len(puffer)}]}
    text = json.dumps(kopf, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    ziel.write_bytes(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(puffer)) + struct.pack("<II", len(text), 0x4E4F534A) + text + struct.pack("<II", len(puffer), 0x004E4942) + puffer)
    print(f"{ziel}: {len(knoten)} Teile, {ziel.stat().st_size // 1024} KB")


if __name__ == "__main__":
    ordner, wohin, wahl = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3:]
    for datei in sorted(ordner.glob("*.bbmodel")):
        if not wahl or datei.stem in wahl:
            ausgeben(datei, wohin / f"{datei.stem}.glb")
