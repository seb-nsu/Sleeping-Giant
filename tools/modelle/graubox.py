"""Einfache Modelle für die spielbare Graubox, gebaut mit Blender 5.3 im Hintergrund. Eigener Code, keine KI-Modelle.

  blender -b --factory-startup -P tools/modelle/graubox.py -- [vorschau.png]

Schreibt brom, bohrer, hacke, daempfer, wagen, lager, haufen, ader, tanne, fels, gras und berge als .glb nach game/assets/modelle/.
Brom liegt entlang der X-Achse, der Kopf rechts, die Kamera schaut von vorn (Blender -Y, Godot +Z).
Bewegliche Teile sind eigene Objekte mit passendem Drehpunkt: Rumpf, Beine, Brustkorb, Schulter, Hand, Finger, Kopf, Auge, Lid.
"""
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

ZIEL = Path(__file__).resolve().parents[2] / "game" / "assets" / "modelle"
FARBEN = {
    "haut": (0.36, 0.40, 0.33), "haut_hell": (0.47, 0.50, 0.40), "moos": (0.20, 0.31, 0.13),
    "bart": (0.55, 0.50, 0.42), "auge": (0.93, 0.86, 0.62), "iris": (0.75, 0.33, 0.05), "schwarz": (0.02, 0.02, 0.02),
    "mund": (0.16, 0.10, 0.09), "hose": (0.30, 0.22, 0.16), "holz": (0.40, 0.24, 0.11), "eisen": (0.35, 0.38, 0.43),
    "gold": (1.0, 0.66, 0.08), "rot": (0.62, 0.13, 0.08), "stoff": (0.15, 0.30, 0.55), "gesicht": (0.80, 0.56, 0.40),
    "nadel": (0.07, 0.17, 0.11), "stamm": (0.20, 0.13, 0.08), "stein": (0.27, 0.29, 0.31), "gras": (0.16, 0.27, 0.12),
    "ferne": (0.055, 0.075, 0.13), "pilz": (0.70, 0.20, 0.12), "guertel": (0.17, 0.11, 0.07),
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
        b.inputs["Roughness"].default_value = 0.5 if name in ("gold", "eisen", "auge") else 0.95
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


def kugel(ort, masse, dreh=(0, 0, 0), farbe="haut", stufen=3):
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


def verschmelzen(teile, name, flaechen, farbe="haut", voxel=0.13, moos=0.0):
    """Mehrere Kugeln zu einer glatten Form verschmelzen und auf wenige, sichtbare Flächen verringern."""
    o = verbinden(teile, name, (0, 0, 0))
    m = o.modifiers.new("voxel", "REMESH")
    m.mode, m.voxel_size = "VOXEL", voxel
    s = o.modifiers.new("glatt", "SMOOTH")
    s.iterations = 6
    bpy.ops.object.modifier_apply(modifier="voxel")
    bpy.ops.object.modifier_apply(modifier="glatt")
    d = o.modifiers.new("wenig", "DECIMATE")
    d.ratio = min(1, flaechen / max(1, len(o.data.polygons) * 2))
    bpy.ops.object.modifier_apply(modifier="wenig")
    fertig(o, farbe)
    if moos:
        # Moos wächst oben, wo die Fläche fast waagerecht liegt.
        o.data.materials.append(material("moos"))
        for p in o.data.polygons:
            if p.normal.z > moos:
                p.material_index = 1
    return o


def baum(ort, hoehe):
    """Kleine Tanne. Auf Brom gesetzt zeigt sie, wie groß er ist."""
    x, y, z = ort
    return [kegel((x, y, z + 0.1 * hoehe), 0.05 * hoehe, 0.04 * hoehe, 0.3 * hoehe, farbe="stamm", ecken=5)] + [
        kegel((x, y, z + (0.32 + 0.22 * i) * hoehe), (0.27 - 0.06 * i) * hoehe, 0.02 * hoehe, 0.36 * hoehe, (0, 0, 25 * i), "nadel", 7) for i in range(3)]


def oben(obj, x, y):
    """Höchster Punkt der Oberfläche an einer Stelle."""
    treffer, ort, *_ = obj.ray_cast(obj.matrix_world.inverted() @ Vector((x, y, 20)), Vector((0, 0, -1)))
    assert treffer, f"{obj.name}: nichts bei {x}, {y}"
    return (obj.matrix_world @ ort).z


def bewachsen(obj, baeume, pilze=()):
    teile = [t for x, y, h in baeume for t in baum((x, y, oben(obj, x, y) - 0.04), h)]
    for x, y in pilze:
        z = oben(obj, x, y)
        teile += [kegel((x, y, z + 0.05), 0.03, 0.02, 0.1, farbe="wolle", ecken=5), kegel((x, y, z + 0.11), 0.07, 0.01, 0.06, farbe="pilz", ecken=7)]
    return verbinden([obj, *teile], obj.name, (0, 0, 0))


def brom():
    # Rumpf und Beine getrennt: Beim Aufstehen richtet sich erst der Rumpf auf, dann drücken die Beine ihn hoch.
    rumpf = verschmelzen([
        kugel((-1.9, 0.2, 1.0), (2.0, 1.5, 1.25)),                    # Bauch und Hüfte
        kugel((4.0, 0.5, 0.75), (1.0, 0.9, 0.7)),                     # Hals
    ], "Rumpf", 500, "hose", moos=0.86)
    beine = verschmelzen([
        kugel((-4.6, -0.3, 0.8), (2.2, 0.85, 0.8), (0, -4, 4)),       # Oberschenkel vorn
        kugel((-4.5, 1.0, 1.0), (2.2, 0.8, 0.85), (0, -10, 0)),
        kugel((-7.2, -0.4, 0.6), (1.6, 0.6, 0.58)),                   # Unterschenkel
        kugel((-7.0, 1.0, 0.7), (1.7, 0.6, 0.6)),
        kugel((-8.7, -0.5, 0.9), (0.45, 0.5, 0.95), (0, -12, 0)),     # Füße
        kugel((-8.6, 0.9, 1.0), (0.45, 0.5, 1.0), (0, -12, 0)),
    ], "Beine", 900, "hose", moos=0.86)
    # Viele kleine Bäume: Er soll wie eine Landschaft wirken, auf der ein Wald steht.
    rumpf = bewachsen(rumpf, [(-3.2 + 0.23 * i, 0.55 + 0.5 * math.sin(i * 2.3), 0.24 + 0.05 * (i % 3)) for i in range(8)], [(-1.75, -0.25), (-2.9, -0.2)])
    beine = bewachsen(beine, [(-5.9 + 0.17 * i, 1.0 + 0.28 * math.sin(i * 1.9), 0.24 + 0.05 * (i % 4)) for i in range(11)]
                      + [(-7.8 + 0.3 * i, 1.0 + 0.2 * math.sin(i * 2.6), 0.26) for i in range(5)], [(-6.4, -0.4), (-6.9, -0.45)])
    brust = verschmelzen([
        kugel((1.2, 0.2, 1.35), (2.4, 1.75, 1.6)),
        kugel((0.4, -0.5, 1.2), (1.6, 1.3, 1.3)),
        kugel((2.2, -0.3, 1.5), (1.4, 1.4, 1.25)),
    ], "Brustkorb", 700, moos=0.80)
    schulter = verschmelzen([
        kugel((3.4, -1.0, 1.35), (1.05, 0.95, 1.1)),
        kugel((2.3, -1.75, 0.85), (1.45, 0.6, 0.62), (0, -14, 6)),
        kugel((0.4, -2.05, 0.55), (1.45, 0.5, 0.48), (0, -3, 2)),
    ], "Schulter", 600, moos=0.80)
    hand = verschmelzen(
        [kugel((-1.2, -2.1, 0.5), (0.72, 0.64, 0.38)), kugel((-1.2, -2.68, 0.5), (0.45, 0.17, 0.2), (0, 0, 35))],
        "Hand", 300, "haut_hell", voxel=0.07)
    finger = verschmelzen(
        [kugel((-1.98 - 0.05 * (i % 2), -2.55 + 0.3 * i, 0.42), (0.6, 0.16, 0.2), (0, -6, 0)) for i in range(4)],
        "Finger", 260, "haut_hell", voxel=0.07)
    kopf = verschmelzen([
        kugel((6.2, 0.2, 1.75), (1.75, 1.5, 1.7)),
        kugel((5.4, -0.2, 1.0), (1.1, 1.2, 0.95)),                    # Kiefer
        kugel((6.05, -1.55, 1.45), (0.36, 0.5, 0.42)),                # Nase
        kugel((6.75, -1.28, 2.55), (0.85, 0.32, 0.22), (0, 14, 0)),   # Braue
        kugel((7.75, 0.0, 1.55), (0.25, 0.5, 0.6)),                   # Ohr
    ], "KopfForm", 1100, voxel=0.10, moos=0.84)
    mund = kugel((5.35, -1.28, 0.98), (0.45, 0.16, 0.10), (0, 20, 0), "mund", 2)
    bart = [kugel((4.75 + 0.33 * i, -1.12 - 0.12 * math.sin(i), 0.42 + 0.07 * (i % 2)), (0.26, 0.3, 0.5),
                  (0, 25 - 9 * i, 0), "bart", 1) for i in range(5)]
    haar = [kugel((6.6 + 0.35 * i, 0.3 - 0.2 * i, 3.25 - 0.3 * i), (0.5, 0.7, 0.35), (0, 25 * i, 0), "bart", 1) for i in range(4)]
    kopf = verbinden([kopf, mund, *bart, *haar], "Kopf", (4.6, 0.3, 0.8))
    # Auge schaut nach vorn zur Kamera. Das Lid ist eine halbe Kugelschale und dreht um die X-Achse.
    mitte = Vector((6.78, -1.08, 2.0))
    auge = verbinden([
        kugel(mitte, (0.46, 0.46, 0.46), farbe="auge"),
        kugel(mitte + Vector((-0.03, -0.37, 0)), (0.23, 0.13, 0.23), farbe="iris", stufen=2),
        kugel(mitte + Vector((-0.03, -0.46, 0)), (0.10, 0.07, 0.17), farbe="schwarz", stufen=2),
    ], "Auge", mitte)
    lid = kugel(mitte, (0.55, 0.55, 0.55), farbe="haut_hell")
    bm = bmesh.new()
    bm.from_mesh(lid.data)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0), plane_no=(0, 1, 0),
                           clear_outer=True)
    bm.to_mesh(lid.data)
    bm.free()
    lid = verbinden([lid], "Lid", mitte)
    for teil, punkt in ((brust, (1.2, 0.2, 0)), (schulter, (3.4, -1.0, 1.3)), (hand, (-0.7, -2.1, 0.5)),
                        (finger, (-1.6, -2.1, 0.45))):
        teil.data.transform(Matrix.Translation(-Vector(punkt)))
        teil.location = punkt
    for teil in (auge, lid):
        teil.parent = kopf
        teil.matrix_parent_inverse = kopf.matrix_world.inverted()
    return [rumpf, beine, brust, schulter, hand, finger, kopf, auge, lid]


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


MODELLE = (brom, bohrer, hacke, daempfer, wagen, lager, haufen, ader, tanne, fels, gras, berge)


def main():
    vorschau = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ZIEL.mkdir(parents=True, exist_ok=True)
    platz = {"brom": (0, 0, 0), "lager": (-4.2, -4.2, 0), "bohrer": (1.2, -0.6, 2.85), "hacke": (0.2, -0.8, 2.6),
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
