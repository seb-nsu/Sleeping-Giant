"""Einfache Modelle für die spielbare Graubox, gebaut mit Blender 5.3 im Hintergrund. Eigener Code, keine KI-Modelle.

  blender -b --factory-startup -P tools/modelle/graubox.py -- [vorschau.png]

Schreibt bohrer, hacke, daempfer, wagen, lager, haufen, ader, tanne, fels, gras und berge als .glb nach game/assets/modelle/.
Brom selbst kommt aus Blockbench, siehe tools/modelle/brom.py. Die Kamera schaut von vorn (Blender -Y, Godot +Z).
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

ZIEL = Path(__file__).resolve().parents[2] / "game" / "assets" / "modelle"
FARBEN = {
    "moos": (0.20, 0.31, 0.13), "schwarz": (0.02, 0.02, 0.02),
    "hose": (0.30, 0.22, 0.16), "holz": (0.40, 0.24, 0.11), "eisen": (0.35, 0.38, 0.43),
    "gold": (1.0, 0.66, 0.08), "rot": (0.62, 0.13, 0.08), "stoff": (0.15, 0.30, 0.55), "gesicht": (0.80, 0.56, 0.40),
    "nadel": (0.07, 0.17, 0.11), "stamm": (0.20, 0.13, 0.08), "stein": (0.27, 0.29, 0.31), "gras": (0.16, 0.27, 0.12),
    "ferne": (0.055, 0.075, 0.13),
    "glut": (1.0, 0.72, 0.15), "wolle": (0.72, 0.66, 0.55),
}
LEUCHTET = {"glut": 0.5}


def material(name):
    m = bpy.data.materials.get(name)
    if not m:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*FARBEN[name], 1)
        b.inputs["Roughness"].default_value = 0.5 if name in ("gold", "eisen") else 0.95
        b.inputs["Metallic"].default_value = 0
        if name in LEUCHTET:
            b.inputs["Emission Color"].default_value = (*FARBEN[name], 1)
            b.inputs["Emission Strength"].default_value = LEUCHTET[name]
        m.diffuse_color = (*FARBEN[name], 1)
    return m


def fertig(obj, farbe):
    obj.data.materials.clear()
    obj.data.materials.append(material(farbe))
    for p in obj.data.polygons:
        p.use_smooth = False
    return obj


def kugel(ort, masse, dreh=(0, 0, 0), farbe="stein", stufen=3):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=stufen, radius=1, location=ort, rotation=[math.radians(w) for w in dreh])
    o = bpy.context.object
    o.scale = masse
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return fertig(o, farbe)


def quader(ort, masse, dreh=(0, 0, 0), farbe="holz"):
    bpy.ops.mesh.primitive_cube_add(size=1, location=ort, rotation=[math.radians(w) for w in dreh])
    o = bpy.context.object
    o.scale = masse
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return fertig(o, farbe)


def kegel(ort, r1, r2, hoehe, dreh=(0, 0, 0), farbe="eisen", ecken=8):
    bpy.ops.mesh.primitive_cone_add(vertices=ecken, radius1=r1, radius2=r2, depth=hoehe, location=ort,
                                    rotation=[math.radians(w) for w in dreh])
    return fertig(bpy.context.object, farbe)


def verbinden(teile, name, drehpunkt):
    bpy.ops.object.select_all(action="DESELECT")
    for t in teile:
        t.select_set(True)
    bpy.context.view_layer.objects.active = teile[0]
    if len(teile) > 1:
        bpy.ops.object.join()
    o = bpy.context.object
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.transform(Matrix.Translation(-Vector(drehpunkt)))
    o.location = drehpunkt
    o.name = o.data.name = name
    return o


def baum(ort, hoehe):
    """Kleine Tanne. Auf Brom gesetzt zeigt sie, wie groß er ist."""
    x, y, z = ort
    return [kegel((x, y, z + 0.1 * hoehe), 0.05 * hoehe, 0.04 * hoehe, 0.3 * hoehe, farbe="stamm", ecken=5)] + [
        kegel((x, y, z + (0.32 + 0.22 * i) * hoehe), (0.27 - 0.06 * i) * hoehe, 0.02 * hoehe, 0.36 * hoehe, (0, 0, 25 * i), "nadel", 7) for i in range(3)]


def tanne():
    return [verbinden(baum((0, 0, 0), 1.0), "Tanne", (0, 0, 0))]


def fels():
    return [verbinden([kugel((0, 0, 0.08), (0.34, 0.26, 0.24), (10, 20, 30), "stein", 1),
                       kugel((0.28, -0.08, 0.02), (0.17, 0.15, 0.13), (40, 0, 10), "stein", 1)], "Fels", (0, 0, 0))]


def gras():
    return [verbinden([kegel((0.07 * math.cos(i * 1.7), 0.05 * math.sin(i * 1.7), 0.08), 0.022, 0.0, 0.17 + 0.03 * (i % 3),
                             (16 * math.sin(i * 1.7), 16 * math.cos(i * 1.7), 0), "gras", 3) for i in range(6)], "Gras", (0, 0, 0))]


def berge():
    """Bergkette als Kulisse, Zacken mit festen, ungleichen Höhen."""
    hoehen = [2.1, 3.4, 2.6, 4.3, 3.0, 2.2, 3.7, 5.0, 3.3, 2.4, 3.9, 2.8, 4.5, 3.1, 2.0]
    return [verbinden([kegel(((i - 7) * 4.6, (i % 3) * 0.8, h / 2 - 0.3), 3.9, 0.15, h, (0, 0, 37 * i), "ferne", 5)
                       for i, h in enumerate(hoehen)], "Berge", (0, 0, 0))]


def bohrer():
    beine = [kegel((0.2 * math.cos(w), 0.2 * math.sin(w), 0.27), 0.04, 0.03, 0.62,
                   (22 * math.sin(w), -22 * math.cos(w), 0), "holz", 5) for w in (0.5, 2.6, 4.7)]
    gestell = verbinden([*beine, quader((0, 0, 0.62), (0.34, 0.28, 0.22), farbe="rot"),
                         kegel((0.12, 0, 0.82), 0.05, 0.07, 0.22, farbe="eisen", ecken=6)], "Gestell", (0, 0, 0))
    spitze = verbinden([kegel((0, 0, 0.36), 0.02, 0.11, 0.42), kegel((0, 0, 0.12), 0.0, 0.07, 0.2),
                        quader((0, 0, 0.42), (0.26, 0.05, 0.05), farbe="gold")], "Spitze", (0, 0, 0.5))
    return [gestell, spitze]


def hacke():
    figur = verbinden([quader((0, 0, 0.24), (0.2, 0.15, 0.24), farbe="stoff"), quader((0, 0, 0.06), (0.18, 0.13, 0.13), farbe="hose"),
                       kugel((0, 0, 0.45), (0.11, 0.11, 0.11), farbe="gesicht", stufen=2),
                       kegel((0, 0, 0.54), 0.15, 0.08, 0.09, farbe="gold", ecken=8)], "Figur", (0, 0, 0))
    pickel = verbinden([quader((0.2, -0.06, 0.45), (0.04, 0.04, 0.5), farbe="holz"),
                        quader((0.2, -0.06, 0.70), (0.36, 0.05, 0.06), farbe="eisen")], "Pickel", (0.12, -0.06, 0.26))
    return [figur, pickel]


def daempfer():
    """Zwei dicke Wollkissen auf einem Holzrost, mit Gurt festgezurrt."""
    return [verbinden([quader((0, 0, 0.05), (0.62, 0.46, 0.06)), kugel((0, 0, 0.2), (0.36, 0.28, 0.14), farbe="wolle", stufen=2),
                       kugel((0.02, 0, 0.4), (0.3, 0.24, 0.13), farbe="stoff", stufen=2),
                       quader((0, 0, 0.29), (0.09, 0.6, 0.5), farbe="rot")], "Daempfer", (0, 0, 0))]


def ader():
    """Riss in der Haut, aus dem Gold leuchtet. Liegt flach auf, deshalb steckt die Hälfte im Körper."""
    teile = []
    for i in range(7):
        w, r = i * 0.9 + 0.3 * (i % 2), 0.16 + 0.05 * i
        ort = (r * math.cos(w), 0.75 * r * math.sin(w), 0.02)
        teile.append(quader(ort, (0.34, 0.09, 0.09), (0, 0, math.degrees(w) + 20), "schwarz"))
        teile.append(kegel((ort[0], ort[1], 0.1), 0.07, 0.015, 0.2 + 0.03 * (i % 3), (18 * math.sin(w), 18 * math.cos(w), 0), "glut", 5))
    return [verbinden(teile, "Ader", (0, 0, 0))]


def wagen():
    kasten = verbinden([quader((0, 0, 0.30), (0.62, 0.40, 0.24)), quader((0, 0, 0.17), (0.70, 0.30, 0.05), farbe="eisen"),
                        quader((0, -0.21, 0.40), (0.66, 0.04, 0.05), farbe="eisen"),
                        *[kegel((x, y, 0.1), 0.11, 0.11, 0.05, (90, 0, 0), "schwarz", 8) for x in (-0.2, 0.2) for y in (-0.2, 0.2)]],
                       "Kasten", (0, 0, 0))
    ladung = verbinden([kugel((x, y, 0.42), (0.17, 0.14, 0.12), farbe="gold", stufen=1)
                        for x, y in ((-0.16, 0), (0.15, 0.04), (0, -0.07))], "Ladung", (0, 0, 0.36))
    return [kasten, ladung]


def lager():
    return [verbinden([quader((0, 0, 0.55), (1.7, 1.1, 1.1)), quader((0, -0.57, 0.42), (0.62, 0.06, 0.8), farbe="schwarz"),
                       quader((-0.47, 0, 1.33), (1.15, 1.35, 0.09), (0, -32, 0), "rot"),
                       quader((0.47, 0, 1.33), (1.15, 1.35, 0.09), (0, 32, 0), "rot"),
                       kegel((0, 0, 1.28), 0.62, 0.62, 1.05, (90, 0, 0), "holz", 3),
                       quader((0, -0.62, 1.05), (0.5, 0.05, 0.22), farbe="gold")], "Lager", (0, 0, 0))]


def haufen():
    return [verbinden([kugel((0.24 * math.cos(i * 2.4) * (i / 8) ** 0.5 * 1.4, 0.2 * math.sin(i * 2.4) * (i / 8) ** 0.5 * 1.4,
                              0.24 - 0.022 * i), (0.14, 0.12, 0.10), (20 * i, 35 * i, 0), "gold", 1) for i in range(9)],
                      "Haufen", (0, 0, 0))]


MODELLE = (bohrer, hacke, daempfer, wagen, lager, haufen, ader, tanne, fels, gras, berge)


def main():
    vorschau = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ZIEL.mkdir(parents=True, exist_ok=True)
    platz = {"lager": (-4.2, -4.2, 0), "bohrer": (1.2, -0.6, 2.85), "hacke": (0.2, -0.8, 2.6),
             "wagen": (-2.6, -4.2, 0), "haufen": (2.2, -0.9, 2.75), "daempfer": (1.8, -0.4, 2.8), "ader": (0.6, -1.3, 2.5)}
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for bauen in MODELLE:
        name, teile = bauen.__name__, bauen()
        bpy.ops.object.select_all(action="DESELECT")
        for t in teile:
            t.select_set(True)
        bpy.ops.export_scene.gltf(filepath=str(ZIEL / f"{name}.glb"), use_selection=True, export_yup=True,
                                  export_animations=False)
        print(f"{name}: {sum(len(t.data.polygons) for t in teile)} Flächen, {', '.join(t.name for t in teile)}")
        for t in teile:
            if t.parent is None:
                t.location += Vector(platz.get(name, (0, 60, 0)))
    if vorschau:
        szene = bpy.context.scene
        boden = quader((0, 0, -0.05), (40, 40, 0.1), farbe="moos")
        bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), math.radians(-25), 0))
        bpy.context.object.data.energy = 3
        bpy.ops.object.camera_add(location=(-0.6, -20, 6.5), rotation=(math.radians(76), 0, 0))
        szene.camera = bpy.context.object
        szene.camera.data.type, szene.camera.data.ortho_scale = "ORTHO", 20
        szene.world = szene.world or bpy.data.worlds.new("w")
        szene.render.engine = "BLENDER_WORKBENCH"
        szene.display.shading.light, szene.display.shading.color_type = "STUDIO", "MATERIAL"
        szene.display.shading.show_shadows = True
        szene.render.resolution_x, szene.render.resolution_y = 1280, 720
        szene.render.filepath = vorschau[0]
        bpy.ops.render.render(write_still=True)


main()
