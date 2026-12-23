"""Rendert die Motive für die Steam-Kapseln aus den Spielmodellen: Broms halb offenes Auge über einer winzigen Mine. Keine KI-Bilder.

    blender -b --factory-startup -P tools/steam/kapsel.py -- <zielordner> [name ...]

Schreibt je Format ein Bild ohne Schrift. Den Titel setzt danach tools/steam/titel.py darauf.
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

MODELLE = Path(__file__).resolve().parents[2] / "game" / "assets" / "modelle"
# Name: Breite, Höhe, Bildmitte (x, z), Bildhöhe in Metern
FORMATE = {
    "main_capsule": (1232, 706, (-1.35, 0.02), 4.0),
    "header_capsule": (920, 430, (-1.65, -0.08), 3.75),
    "small_capsule": (462, 174, (-1.45, 0.25), 1.75),
    "vertical_capsule": (748, 896, (0.0, 0.05), 5.0),
    "library_capsule": (600, 900, (0.0, 0.05), 5.6),
    "library_hero": (3840, 1240, (0.2, 0.05), 3.6),
}
OFFEN = {"Lid": 0.98, "Lid2": 0.56}  # Anteil, wie weit die Lider offen stehen


def laden(name):
    vorher = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(MODELLE / f"{name}.glb"))
    neu = [o for o in bpy.data.objects if o not in vorher]
    bpy.context.view_layer.update()
    return neu


def leuchten(obj, staerke):
    for m in {s.material for s in obj.material_slots}:
        p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        farbe = p.inputs["Base Color"]
        if farbe.is_linked:
            m.node_tree.links.new(farbe.links[0].from_socket, p.inputs["Emission Color"])
        p.inputs["Emission Strength"].default_value = staerke


def matt():
    for m in bpy.data.materials:
        if m.node_tree:
            for n in m.node_tree.nodes:
                if n.type == "BSDF_PRINCIPLED":
                    n.inputs["Roughness"].default_value = 1
                    n.inputs["Specular IOR Level"].default_value = 0
                if n.type == "TEX_IMAGE":
                    n.interpolation = "Closest"


def setzen(name, ort, gross, dreh=0.0):
    """Ein Spielmodell an einen Ort, auf Wunsch mit Leuchten für Gold und Licht."""
    teile = laden(name)
    m = Matrix.Translation(ort) @ Matrix.Rotation(dreh, 4, "Z") @ Matrix.Scale(gross, 4)
    for o in teile:
        if o.parent is None:
            o.matrix_world = m @ o.matrix_world
        if o.type == "MESH" and o.name.startswith(("Gold", "Glut", "Licht", "Ladung")):
            leuchten(o, 3.0 if o.name.startswith("Licht") else 0.5)
    return teile


def lampe(ort, farbe, watt, groesse=0.1, art="POINT", dreh=None):
    d = bpy.data.lights.new("Lampe", art)
    d.color, d.energy = farbe, watt
    if art == "SUN":
        d.angle = 0.1
    else:
        d.shadow_soft_size = groesse
    o = bpy.data.objects.new("Lampe", d)
    o.location = ort
    if dreh:
        o.rotation_euler = [math.radians(w) for w in dreh]
    bpy.context.collection.objects.link(o)


def kopf():
    """Nur der Kopf, aufrecht gedreht, Mitte im Ursprung."""
    m = Matrix.Rotation(math.radians(-60), 4, "Y") @ Matrix.Translation((-6.25, -0.05, -1.72))
    for o in laden("brom"):
        name = o.name.split(".")[0]
        if name in ("Rumpf", "Beine", "Schulter", "Hand", "Finger", "Brustkorb"):
            bpy.data.objects.remove(o)
        elif o.parent is None:
            o.matrix_world = m @ o.matrix_world
    for name, weit in OFFEN.items():
        o = bpy.data.objects[name]
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = o.rotation_quaternion @ Quaternion((1, 0, 0), -1.75 * weit)
    for name in ("Auge", "Auge2"):
        leuchten(bpy.data.objects[name], 1.3)


def huegel():
    """Broms bemooster Brustkorb als Hügel im Vordergrund."""
    teile = laden("brom")
    behalten = next(o for o in teile if o.name.startswith("Brustkorb"))
    welt = behalten.matrix_world.copy()
    behalten.parent = None
    behalten.matrix_world = Matrix.Translation((0, -3.3, -4.15)) @ Matrix.Diagonal((2.6, 0.8, 1.0, 1)) @ Matrix.Translation((-1.4, 0, 0)) @ welt
    for o in teile:
        if o != behalten:
            bpy.data.objects.remove(o)
    bpy.context.view_layer.update()
    ziel = behalten.matrix_world.inverted()

    def hoehe(x, y):
        a, b = ziel @ Vector((x, y, 9)), ziel @ Vector((x, y, -9))
        da, ort, _, _ = behalten.ray_cast(a, (b - a).normalized())
        assert da, f"kein Hügel bei {x}, {y}"
        return (behalten.matrix_world @ ort).z
    return hoehe


def mine(hoehe):
    g = 0.24

    def auf(name, x, y, gross=g, dreh=0.0, tief=0.0):
        z = hoehe(x, y) - tief
        setzen(name, (x, y, z), gross, dreh)
        return z
    for x, y, d in ((-0.95, -3.5, 0.3), (0.55, -3.55, -0.4), (1.75, -3.35, 0.2), (-2.6, -3.4, 0.5)):
        auf("hacke", x, y, g * 1.1, d)
    for x, y, d in ((-0.35, -3.6, 0.2), (1.15, -3.45, -0.3), (-1.75, -3.5, 0.1)):
        auf("bohrer", x, y, g, d)
    auf("haufen", 0.15, -3.75, g * 1.3)
    auf("ader", -1.35, -3.75, g * 1.0)
    auf("wagen", 0.85, -3.75, g, 0.3)
    auf("wagen", -2.15, -3.7, g, -0.2)
    for x, y in ((-0.65, -3.65), (1.45, -3.65), (-2.4, -3.6)):
        z = auf("laterne", x, y, 0.42)
        lampe((x + 0.09, y - 0.10, z + 0.32), (1, 0.62, 0.26), 7, 0.04)
    baeume = ((-3.6, -3.0, 1.0), (-3.25, -3.3, 0.75), (-4.0, -3.4, 1.15), (-4.5, -3.1, 0.9), (2.5, -3.0, 0.9), (2.9, -3.3, 1.1), (3.4, -3.1, 0.8), (3.8, -3.4, 1.0))
    for i, (x, y, h) in enumerate(baeume):
        auf(("tanne", "fichte")[i % 2], x, y, h * 0.75, i, 0.03)


def himmel():
    """Fläche hinter Brom: Verlauf ins Mondlicht, dazu Sterne."""
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 9, 0), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object
    o.scale = (60, 30, 1)
    m = bpy.data.materials.new("Himmel")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    aus, licht, ort = n.new("ShaderNodeOutputMaterial"), n.new("ShaderNodeEmission"), n.new("ShaderNodeNewGeometry")
    abstand = n.new("ShaderNodeVectorMath")
    abstand.operation = "DISTANCE"
    abstand.inputs[1].default_value = (2.6, 9, 1.0)
    teil = n.new("ShaderNodeMath")
    teil.operation, teil.inputs[1].default_value = "DIVIDE", 6.5
    farbe = n.new("ShaderNodeValToRGB")
    e = farbe.color_ramp.elements
    e[0].position, e[0].color = 0.0, (0.20, 0.26, 0.42, 1)
    e[1].position, e[1].color = 1.0, (0.006, 0.010, 0.035, 1)
    e.new(0.42).color = (0.045, 0.065, 0.16, 1)
    l.new(ort.outputs["Position"], abstand.inputs[0])
    l.new(abstand.outputs["Value"], teil.inputs[0])
    l.new(teil.outputs[0], farbe.inputs[0])
    l.new(farbe.outputs[0], licht.inputs[0])
    l.new(licht.outputs[0], aus.inputs[0])
    o.data.materials.append(m)
    stern = bpy.data.materials.new("Stern")
    stern.use_nodes = True
    p = next(k for k in stern.node_tree.nodes if k.type == "BSDF_PRINCIPLED")
    p.inputs["Emission Color"].default_value, p.inputs["Emission Strength"].default_value = (0.8, 0.86, 1, 1), 1.4
    for i in range(150):
        x, z, g = (i * 7.31) % 26 - 13, (i * 3.77) % 9 - 1.5, 0.010 + 0.014 * ((i * 13) % 7) / 7
        bpy.ops.mesh.primitive_plane_add(size=2 * g, location=(x, 8.9, z), rotation=(math.pi / 2, 0, 0))
        bpy.context.object.data.materials.append(stern)


def main():
    argumente = sys.argv[sys.argv.index("--") + 1:]
    ziel, wahl = Path(argumente[0]).resolve(), argumente[1:]
    ziel.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    szene = bpy.context.scene
    kopf()
    mine(huegel())
    himmel()
    matt()
    lampe((0, 0, 0), (0.55, 0.68, 1), 0.75, art="SUN", dreh=(52, 0, 38))     # Mond von rechts oben vorn
    lampe((3.4, 2.6, 2.6), (0.55, 0.70, 1), 700, 0.6)                       # Kante hinten rechts
    lampe((-3.2, 2.4, 1.6), (0.45, 0.58, 1), 200, 0.6)
    lampe((0.1, -3.4, -1.75), (1, 0.55, 0.22), 34, 0.5)                    # Schein der Mine von unten ins Gesicht
    szene.world = bpy.data.worlds.new("Nacht")
    szene.world.color = (0.012, 0.016, 0.035)
    kamera = bpy.data.objects.new("Kamera", bpy.data.cameras.new("Kamera"))
    bpy.context.collection.objects.link(kamera)
    szene.camera = kamera
    kamera.rotation_euler = (math.radians(90), 0, 0)
    kamera.data.lens, kamera.data.sensor_fit = 70, "VERTICAL"
    szene.render.engine = "CYCLES"
    szene.cycles.samples, szene.cycles.use_denoising = 48, True
    try:
        geraete = bpy.context.preferences.addons["cycles"].preferences
        geraete.compute_device_type = "HIP"
        geraete.get_devices()
        # Nur eine echte Grafikkarte: Die Grafik im Prozessor rechnet falsch (schwarze Flächen, Streifen).
        karten = [d for d in geraete.devices if d.type == "HIP"]
        karten.sort(key=lambda d: "RX" in d.name)
        for d in geraete.devices:
            d.use = d == karten[-1]
        print("Karten:", [d.name for d in karten])
        szene.cycles.device = "GPU"
    except (TypeError, KeyError) as fehler:
        print("Ohne Grafikkarte:", fehler)
    szene.view_settings.view_transform = "Standard"
    szene.render.image_settings.color_mode = "RGB"
    for name, (breit, hoch, (x, z), hoehe) in FORMATE.items():
        if wahl and name not in wahl:
            continue
        # Abstand so, dass am Kopf (y = -1) genau die Bildhöhe zu sehen ist.
        weit = hoehe / 2 / math.tan(kamera.data.angle_y / 2)
        kamera.location = (x, -1 - weit, z)
        szene.render.resolution_x, szene.render.resolution_y = breit, hoch
        szene.render.filepath = str(ziel / f"{name}.png")
        bpy.ops.render.render(write_still=True)


main()
