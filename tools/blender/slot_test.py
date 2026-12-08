"""Testaufbau (MODELLE.md 5): Startteile auf ihre Slots (Teil-Transform = Slot-Transform),
Prüfung auf Überschneidungen, Render nach docs/model-previews/assembly_<gehaeuse>.png.

blender --background --factory-startup --python tools/blender/slot_test.py [-- schnellwechsler_hs4]
"""
import sys
from pathlib import Path

import bpy
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as c  # noqa: E402
from validate import import_rest  # noqa: E402

CASE = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "blechkiste_2000"
PARTS = [  # (teil, kategorie, elternteil, slot)
    ("bastelbrett_b4", "parts", CASE, "slot_board"),
    ("volt_o_mat_300", "parts", CASE, "slot_psu"),
    ("drehscheibe_500", "parts", CASE, "bay_0"),
    ("drehscheibe_500", "parts", CASE, "bay_1"),
    ("rechenknecht_q4", "parts", "bastelbrett_b4", "slot_cpu_0"),
    *[("gedaechtnisstuetze_4gb_ddr3", "parts", "bastelbrett_b4", f"slot_ram_{i}") for i in range(4)],
    ("netzflitzer_1g", "parts", "bastelbrett_b4", "slot_nic"),
]
# Bauteil-Paare, die sich berühren dürfen (Teil sitzt auf/in seinem Gegenstück)
ALLOWED_TOUCH = {("bastelbrett_b4", "rechenknecht_q4"), ("bastelbrett_b4", "gedaechtnisstuetze_4gb_ddr3"),
                 ("bastelbrett_b4", "netzflitzer_1g"), (CASE, "bastelbrett_b4"),
                 # shortcut: BVH-Overlap trennt Berühren nicht von Durchdringen; Netzteil und Platten
                 # liegen plan an der Trägerwand, NIC-Blech/Netzteil gehen durch die Rückwand (erlaubt).
                 # Wird es ernst (neue Gehäuse), auf Volumen-Schnitt umstellen.
                 (CASE, "volt_o_mat_300"), (CASE, "drehscheibe_500"), (CASE, "netzflitzer_1g")}


def import_into_scene(name, cat):
    """Hängt eine .glb an die Szene an, gibt (root, neue Objekte) zurück."""
    new = import_rest(c.MODELS_DIR / cat / f"{name}.glb")
    root = next(o for o in new if o.parent is None and o.name.startswith(name))
    return root, new


def find(objs, base):
    return next(o for o in objs if o.name.split(".")[0] == base)


def bvh(o):
    """BVH in Weltkoordinaten (FromObject allein wäre lokal)."""
    dg = bpy.context.evaluated_depsgraph_get()
    ev = o.evaluated_get(dg)
    me = ev.to_mesh()
    verts = [o.matrix_world @ v.co for v in me.vertices]
    polys = [tuple(p.vertices) for p in me.polygons]
    ev.to_mesh_clear()
    return BVHTree.FromPolygons(verts, polys)


def main():
    c.reset_scene()
    groups = {}
    case_root, case_objs = import_into_scene(CASE, "parts")
    groups[CASE] = case_objs
    board_objs = None
    owners = {o: (CASE, 0) for o in case_objs}  # Objekt -> (Teil, Instanz-Nr.)
    for k, (name, cat, par, slot) in enumerate(PARTS, 1):
        root, objs = import_into_scene(name, cat)
        par_objs = groups[par] if par == CASE else board_objs
        s = find(par_objs, slot)
        root.parent = s
        root.matrix_parent_inverse.identity()
        root.location, root.rotation_mode = (0, 0, 0), "QUATERNION"
        root.rotation_quaternion, root.scale = (1, 0, 0, 0), (1, 1, 1)
        for o in objs:
            owners[o] = (name, k)
        if name == "bastelbrett_b4":
            board_objs = objs
    # alle Animationen weg, Ruhelage
    for o in bpy.context.scene.objects:
        if o.animation_data:
            o.animation_data.action = None
            for t in o.animation_data.nla_tracks:
                t.mute = True
    bpy.context.view_layer.update()

    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"
              and min(o.matrix_world.to_scale()) > 1e-6 and "smoke" not in o.name]
    trees = {o: bvh(o) for o in meshes}
    hits = []
    for i, a in enumerate(meshes):
        for b in meshes[i + 1:]:
            (na, ia), (nb, ib) = owners[a], owners[b]
            if ia == ib or (na, nb) in ALLOWED_TOUCH or (nb, na) in ALLOWED_TOUCH:
                continue
            if trees[a].overlap(trees[b]):
                hits.append(f"{na}:{a.name} × {nb}:{b.name}")
    print(f"[slot_test {CASE}] {len(hits)} Überschneidungen")
    for h in hits[:40]:
        print("  ", h)

    # Render von −X (offene Seite), Seitenteil ausgeblendet
    for o in bpy.context.scene.objects:
        if o.name.startswith("side_panel"):
            o.hide_render = True
    cam = c._link(bpy.data.objects.new("cam", bpy.data.cameras.new("cam")))
    cam.location = c.G(-0.95, 0.55, 0.45)
    cam.rotation_euler = (c.G(0, 0.25, 0) - cam.location).to_track_quat("-Z", "Y").to_euler()
    s = bpy.context.scene
    s.camera = cam
    s.render.engine = "BLENDER_WORKBENCH"
    s.display.shading.color_type = "MATERIAL"
    s.display.shading.show_object_outline = True
    s.world = bpy.data.worlds.new("w")
    s.world.color = (0.3, 0.3, 0.32)
    s.display.shading.background_type = "WORLD"
    s.render.resolution_x = s.render.resolution_y = 900
    s.render.filepath = str(c.PREVIEW_DIR / f"assembly_{CASE}.png")
    bpy.ops.render.render(write_still=True)
    sys.exit(1 if hits else 0)


main()
