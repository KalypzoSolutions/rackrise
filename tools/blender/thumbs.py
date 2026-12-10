"""Teile-Bilder für Shops, Werkbank und Lager (MODELLE.md 4.12).

Rendert jedes Modell aus game/assets/models/parts|servers|rack und die Netzgeräte aus props als kleines WebP nach game/assets/ui/parts/:
  <modell>.webp               Katalogfoto: heller Studio-Hintergrund (Blechbude, Packpferd, Werkbank, Lager)
  used/<modell>_<szene>.webp  Kleinanzeigen-Foto für den Bitbasar: Keller, Dachboden oder Teppich, schlechtes Licht, schief

Aufruf: blender --background --factory-startup --python tools/blender/thumbs.py [-- modell ...]
Ohne Namen werden alle Modelle gerendert. Die .import-Dateien (importer="keep") legt das Skript mit an.
"""
import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
import common as c  # noqa: E402

OUT = c.REPO / "game" / "assets" / "ui" / "parts"
SCENES = ("keller", "dachboden", "teppich")
RES = (384, 288)
# Werkzeug und Garagen-Kram aus den Shops (Models.Photo(Equipment))
EQUIPMENT = ("props/ventilator.glb", "props/klimageraet.glb", "props/power_strip.glb", "props/laptop.glb",
             "props/coffee_machine.glb", "furniture/bed.glb")
HIDE = ("state_defekt", "smoke", "scorch", "cap_burst", "fx_")


def material(name, hex_color, rough=1.0, emission=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = c.hex_lin(hex_color)
    bsdf.inputs["Roughness"].default_value = rough
    if emission:
        key = "Emission Color" if "Emission Color" in bsdf.inputs else "Emission"
        bsdf.inputs[key].default_value = c.hex_lin(hex_color)
        bsdf.inputs["Emission Strength"].default_value = emission
    return m


def cube(name, size, loc, mat, rot=(0, 0, 0)):
    """Quader in Blender-Koordinaten (Z oben, -Y vorn)."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.object
    o.name = name
    o.scale = size
    o.data.materials.append(mat)
    return o


def cyl(name, r, depth, loc, mat, rot=(0, 0, 0), verts=12):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, location=loc, rotation=[math.radians(a) for a in rot], vertices=verts)
    o = bpy.context.object
    o.name = name
    o.data.materials.append(mat)
    return o


def light(kind, loc, energy, color, size=0.1, target=None, spot=None):
    data = bpy.data.lights.new(kind, kind)
    data.energy = energy
    data.color = color
    if hasattr(data, "shadow_soft_size"):
        data.shadow_soft_size = size
    if spot:
        data.spot_size = math.radians(spot)
        data.spot_blend = 0.5
    o = bpy.data.objects.new(kind, data)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    if target is not None:
        o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o


def cobweb(corner, size, toward, mat):
    """Spinnennetz in einer Ecke: Speichen fächern von der Ecke aus, dazwischen durchhängende Ringe.
    toward = zwei Richtungen (Einheitsvektoren), zwischen denen sich das Netz aufspannt."""
    a, b = Vector(toward[0]), Vector(toward[1])
    corner = Vector(corner)
    spokes = [(a * math.cos(t) + b * math.sin(t)).normalized() for t in [i * math.pi / 2 / 5 for i in range(6)]]
    def strand(p, q, r=0.0015 * size / 0.3):
        d = q - p
        o = cyl("web", r, d.length, (p + q) / 2, mat, verts=4)
        o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    for s in spokes:
        strand(corner, corner + s * size)
    for k in (0.35, 0.6, 0.85):
        for s0, s1 in zip(spokes, spokes[1:]):
            sag = (s0 + s1).normalized() * size * k * 0.93  # Ring hängt zur Ecke hin durch
            strand(corner + s0 * size * k, corner + sag)
            strand(corner + sag, corner + s1 * size * k)


def setup_render(scene):
    for engine in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            scene.render.engine = engine
            break
        except TypeError:
            continue
    scene.render.resolution_x, scene.render.resolution_y = RES
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "WEBP"
    scene.render.image_settings.quality = 82
    scene.view_settings.view_transform = "Standard"
    scene.world = scene.world or bpy.data.worlds.new("world")
    scene.world.use_nodes = True


def world_color(scene, hex_color, strength):
    bg = next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = c.hex_lin(hex_color)
    bg.inputs["Strength"].default_value = strength


def import_model(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    objs = [o for o in bpy.data.objects if o not in before]
    for o in objs:
        o.animation_data_clear()
    hidden = set()
    for o in objs:
        p = o
        while p is not None:
            if p.name.startswith(HIDE) or p.name.endswith("_glow") or "_glow." in p.name:
                hidden.add(o)
                break
            p = p.parent
    for o in hidden:
        o.hide_render = True
    bpy.context.view_layer.update()
    meshes = [o for o in objs if o.type == "MESH" and o not in hidden]
    pts = [o.matrix_world @ Vector(v) for o in meshes for v in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    outline(meshes, (mx - mn).length * 0.004)
    return objs, mn, mx


def outline(meshes, width):
    """Comic-Umriss wie im Spiel (D-008): Kopie mit umgedrehten Normalen, entlang der Normalen aufgebläht,
    Rückseiten-Culling, wirft keinen Schatten (sonst Schatten-Akne auf dem Teil)."""
    ink = material("umriss", "#15151C")
    ink.use_backface_culling = True
    shells = {}
    for o in meshes:
        if o.data not in shells:
            d = o.data.copy()
            d.materials.clear()
            d.materials.append(ink)
            bm = bmesh.new()
            bm.from_mesh(d)
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
            bm.to_mesh(d)
            bm.free()
            shells[o.data] = d
        shell = bpy.data.objects.new(o.name + "_umriss", shells[o.data])
        bpy.context.scene.collection.objects.link(shell)
        shell.matrix_world = o.matrix_world
        shell.visible_shadow = False
        mod = shell.modifiers.new("aufblaehen", "DISPLACE")
        mod.direction = "NORMAL"
        mod.strength = -width / max(o.matrix_world.to_scale())  # Normalen zeigen nach innen; Modifier rechnet lokal
        mod.mid_level = 0


def camera(scene, center, radius, yaw, pitch, roll=0.0, lens=50, box=None, margin=1.1):
    """Kamera aus Richtung yaw/pitch; Abstand so, dass die Ecken von box=(mn, mx) genau ins Bild passen (mal margin)."""
    data = bpy.data.cameras.new("cam")
    data.lens = lens
    data.clip_start = radius * 0.02
    data.clip_end = radius * 40
    cam = bpy.data.objects.new("cam", data)
    scene.collection.objects.link(cam)
    y, p = math.radians(yaw), math.radians(pitch)
    cam.location = center + Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p))) * radius * 4
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.rotation_euler.rotate_axis("Z", math.radians(roll))
    bpy.context.view_layer.update()
    mn, mx = box
    corners = [Vector((a, b, c_)) for a in (mn.x, mx.x) for b in (mn.y, mx.y) for c_ in (mn.z, mx.z)]
    fit, _ = cam.camera_fit_coords(bpy.context.evaluated_depsgraph_get(), [v for p_ in corners for v in p_])
    # Abstand zum Bildmittelpunkt-Strahl skalieren: gleiche Blickrichtung, etwas weiter weg
    forward = cam.matrix_world.to_quaternion() @ Vector((0, 0, -1))
    pivot = fit + forward * (center - fit).dot(forward)
    cam.location = pivot + (fit - pivot) * margin
    scene.camera = cam
    return cam, (center - cam.location).length


def studio(scene, mn, mx, center, radius):
    world_color(scene, "#EEF2F6", 1.0)
    floor = material("studio_floor", "#F4F6F8")
    cube("floor", (radius * 30, radius * 30, 0.001), (center.x, center.y, mn.z - 0.0006), floor)
    light("AREA", center + Vector((-radius * 2, -radius * 3, radius * 4)), 250 * radius ** 2, (1, 1, 1), size=radius * 3, target=center)
    light("AREA", center + Vector((radius * 3, radius, radius * 2)), 90 * radius ** 2, (0.9, 0.95, 1), size=radius * 2, target=center)
    camera(scene, center, radius, yaw=35, pitch=28, box=(mn, mx), margin=1.12)


def used(scene, mn, mx, center, radius, kind, rng):
    """Kleinanzeigen-Foto: Teil liegt am Boden vor einer Wand, Licht schlecht, Kamera schief gehalten."""
    s = radius
    fz = mn.z - 0.0006
    back = mx.y + s * 0.6  # Wand hinter dem Teil (Blender +Y = hinten)
    web = material("web", "#E9E9E4", 0.9, emission=0.4)  # im Dunkeln noch zu sehen
    if kind == "keller":
        world_color(scene, "#2A3040", 0.9)
        cube("floor", (s * 12, s * 12, 0.002), (center.x, center.y, fz), material("beton", "#6E6C66"))
        stones = [material("stein_a", "#8A8780"), material("stein_b", "#7C7973"), material("stein_c", "#96928A")]
        rows, cols = 7, 6
        bw, bh = s * 6 / cols, s * 4 / rows
        for r in range(rows):
            for k in range(cols + 1):
                x = center.x - s * 3 + (k + (0.5 if r % 2 else 0)) * bw
                cube("stein", (bw * 0.96, s * 0.05, bh * 0.92), (x, back, fz + bh * (r + 0.5)), rng.choice(stones))
        cyl("rohr", s * 0.06, s * 8, (center.x, back - s * 0.12, fz + s * 1.5), material("rohr", "#9A5B3B", 0.6), rot=(0, 90, 0))
        # Spinnweben zwischen Rohr und Wand und vom Teil zur Wand (lag wohl länger da)
        cobweb((center.x - s * 1.1, back - s * 0.04, fz + s * 1.44), s * 0.8, ((1, 0, 0), (0, 0, -1)), web)
        cobweb((center.x + s * 1.3, back - s * 0.04, fz + s * 1.44), s * 0.6, ((-1, 0, 0), (0, 0, -1)), web)
        cobweb((mx.x, mx.y, mx.z), s * 0.55, ((0, 1, 0), (0, 0.3, -0.95)), web)
        # nackte Glühbirne oben links: warm, harte Schatten, Ecken bleiben duster
        bulb = center + Vector((-s * 1.2, -s * 0.4, s * 2.2))
        light("POINT", bulb, 650 * s ** 2, (1.0, 0.72, 0.42), size=s * 0.04)
        cam_kw = dict(yaw=rng.uniform(15, 40), pitch=rng.uniform(32, 42), roll=rng.uniform(-6, 6))
    elif kind == "dachboden":
        world_color(scene, "#3A3028", 0.7)
        planks = [material("brett_a", "#8B5E3C"), material("brett_b", "#7A5032"), material("brett_c", "#946644")]
        w = s * 0.5
        for k in range(-12, 13):
            cube("diele", (w * 0.97, s * 12, 0.01), (center.x + k * w, center.y, fz - 0.005), rng.choice(planks))
        wood = material("balken", "#6B4528")
        cube("wand", (s * 12, s * 0.05, s * 5), (center.x, back + s * 0.3, fz + s * 2.5), material("putz", "#B8A88E"))
        cube("sparren", (s * 0.25, s * 0.25, s * 6), (center.x - s * 0.8, back, fz + s * 1.6), wood, rot=(0, -50, 0))
        cube("sparren", (s * 0.25, s * 0.25, s * 6), (center.x + s * 2.2, back, fz + s * 1.6), wood, rot=(0, -50, 0))
        box = material("karton", "#C9A26B")
        cube("karton", (s * 1.1, s * 0.9, s * 0.8), (center.x - s * 2.1, back - s * 0.6, fz + s * 0.4), box, rot=(0, 0, 12))
        cobweb((center.x - s * 0.3, back - s * 0.15, fz + s * 1.1), s * 0.9, ((1, 0, 0), (0, 0, -1)), web)
        cobweb((center.x - s * 1.55, back - s * 0.62, fz + s * 0.8), s * 0.45, ((1, 0, 0), (0, 0, 1)), web)
        cobweb((mn.x, mx.y, mx.z), s * 0.5, ((0, 1, 0), (-0.3, 0, -0.95)), web)
        # Lichtstreifen aus der Dachluke, sonst duster
        light("SPOT", center + Vector((s * 2.5, -s * 0.5, s * 4.5)), 900 * s ** 2, (1.0, 0.85, 0.6), size=s * 0.02, target=center, spot=22)
        cam_kw = dict(yaw=rng.uniform(-35, -10), pitch=rng.uniform(25, 35), roll=rng.uniform(-7, 4))
    else:  # teppich: Blitz von vorn, Siebziger-Teppich, Holzvertäfelung
        world_color(scene, "#20160F", 0.2)
        a, b = material("teppich_a", "#B5651D"), material("teppich_b", "#8E3B12")
        t = s * 0.3
        for i in range(-16, 17):
            for j in range(-16, 17):
                cube("teppich", (t, t, 0.003), (center.x + i * t, center.y + j * t, fz - 0.0015), a if (i + j) % 2 else b)
        panel = [material("vert_a", "#5C3A1E"), material("vert_b", "#4E3019")]
        for k in range(-10, 11):
            cube("vertaefelung", (s * 0.3, s * 0.05, s * 4), (center.x + k * s * 0.3, back, fz + s * 2), panel[k % 2])
        cyl("kabel", s * 0.02, s * 3, (center.x + s * 1.5, center.y - s * 0.2, fz + s * 0.02), material("kabel", "#222222"), rot=(90, 0, 70), verts=6)
        cam_kw = dict(yaw=rng.uniform(-10, 10), pitch=rng.uniform(35, 45), roll=rng.uniform(-5, 5), lens=35)
    cam, dist = camera(scene, center, radius, box=(mn, mx), margin=1.35, **cam_kw)
    if kind == "teppich":
        light("POINT", cam.location + Vector((0, 0, s * 0.1)), 40 * dist ** 2, (1, 1, 1), size=s * 0.02)  # Handy-Blitz


def render(path, model_name, kind=None):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    setup_render(scene)
    objs, mn, mx = import_model(path)
    center = (mn + mx) / 2
    radius = (mx - mn).length / 2
    if kind is None:
        studio(scene, mn, mx, center, radius)
        out = OUT / f"{model_name}.webp"
    else:
        used(scene, mn, mx, center, radius, kind, random.Random(f"{model_name}-{kind}"))
        out = OUT / "used" / f"{model_name}_{kind}.webp"
    out.parent.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(out)
    bpy.ops.render.render(write_still=True)
    imp = out.with_name(out.name + ".import")
    if not imp.exists():
        imp.write_text('[remap]\n\nimporter="keep"\n', encoding="utf-8")
    print(f"[thumbs] {out.relative_to(c.REPO)}")


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    files = (sorted((c.MODELS_DIR / "parts").glob("*.glb")) + sorted((c.MODELS_DIR / "servers").glob("*.glb"))
             + sorted((c.MODELS_DIR / "rack").glob("*.glb"))  # Netzgeräte: Rack-Router/-Switches und Tischgeräte
             + sorted(f for f in (c.MODELS_DIR / "props").glob("*.glb") if f.stem.startswith(("router_", "switch_")))
             + [c.MODELS_DIR / p for p in EQUIPMENT])
    for f in files:
        if wanted and f.stem not in wanted:
            continue
        render(f, f.stem)
        for kind in SCENES:
            render(f, f.stem, kind)


main()
