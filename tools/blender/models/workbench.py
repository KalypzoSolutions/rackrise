import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import bmesh, bpy


def subdivided_box(name, size, pos, material, parent, cuts=15):
    """Box mit Zwischenpunkten, damit deform_bend sie biegen kann."""
    o = c.box(name, size, pos, material, parent)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts)
    bm.to_mesh(o.data)
    bm.free()
    return o


def build():
    r = c.root("workbench")
    body = c.empty("body", parent=r)
    hell, dunkel = c.mat("holz_hell"), c.mat("holz_dunkel")
    rot, kaffee, karton = c.mat("rot"), c.mat("kaffee"), c.mat("karton")

    # Platte flach: Oberkante exakt 0.9, Ankerstellen waagerecht
    c.box("top", (1.8, 0.06, 0.7), (0, 0.87, 0), hell, body, bevel=0.012, bevel_segments=2)
    # Zargen unter der Platte hängen 2 cm durch (sichtbarer Spalt in der Mitte)
    for n, z in (("apron_front", 0.28), ("apron_back", -0.28)):
        a = subdivided_box(n, (1.62, 0.07, 0.03), (0, 0.805, z), dunkel, body)
        c.deform_bend(a, axis="y", amount=-0.02, along="x")
    # Beine; Bein 0 ist kürzer und steht auf Büchern
    for i, (x, z) in enumerate([(-0.82, 0.28), (0.82, 0.28), (-0.82, -0.28), (0.82, -0.28)]):
        h, y0 = (0.76, 0.08) if i == 0 else (0.84, 0.0)
        c.box(f"leg_{i}", (0.07, h, 0.07), (x, y0 + h / 2, z), dunkel, body, bevel=0.006, bevel_segments=2)
    for j, (m, w, d, ry) in enumerate([(karton, 0.15, 0.12, 8), (rot, 0.13, 0.10, -12), (dunkel, 0.14, 0.11, 5)]):
        c.box(f"book_{j}", (w, 0.027, d), (-0.82, 0.0135 + 0.027 * j, 0.28), m, body, rot=(0, ry, 0), bevel=0.003, bevel_segments=2)
    # Zwischenbrett für den PC (Oberkante 0.1)
    c.box("shelf_board", (1.62, 0.03, 0.49), (0, 0.085, 0), dunkel, body, bevel=0.004, bevel_segments=2)
    # Brandfleck und Kaffeeringe
    c.cylinder("burn", 0.06, 0.002, (0.25, 0.9005, 0.22), kaffee, body, segments=10)
    for i, (x, z, rr) in enumerate([(-0.45, 0.1, 0.05), (-0.38, 0.03, 0.045), (0.7, -0.15, 0.05)]):
        c.torus(f"ring_{i}", rr, 0.003, (x, 0.9015, z), kaffee, body, major_seg=14, minor_seg=4)
    # Schraubstock (rot), max. 0.04 hoch, links vorn
    vx, vz = -0.79, 0.305
    c.box("vise_base", (0.2, 0.02, 0.09), (vx, 0.91, vz), rot, body, bevel=0.004, bevel_segments=2)
    c.box("vise_jaw_fix", (0.05, 0.04, 0.09), (vx - 0.075, 0.92, vz), rot, body, bevel=0.004, bevel_segments=2)
    c.box("vise_jaw_mov", (0.05, 0.04, 0.09), (vx + 0.03, 0.9175, vz), rot, body, bevel=0.004, bevel_segments=2)
    c.cylinder("vise_screw", 0.008, 0.1, (vx + 0.09, 0.917, vz), dunkel, body, axis="x", segments=8)
    c.cylinder("vise_handle", 0.007, 0.1, (vx + 0.14, 0.917, vz), dunkel, body, axis="z", segments=8)

    anchors = {"anchor_server": (0.55, 0.9, 0.0), "anchor_monitor": (0, 0.9, -0.2),
               "anchor_keyboard": (0, 0.9, 0.15), "anchor_duck": (-0.75, 0.9, 0.2),
               "anchor_mug": (-0.45, 0.9, 0.2), "anchor_coffee": (-0.7, 0.9, -0.2),
               "anchor_pc_tower": (-0.55, 0.1, 0.0), "anchor_power_strip": (0.3, 0.9, -0.3)}
    for n, p in anchors.items():
        c.empty(n, p, body, size=0.04)
    cam = c.Vector((0.55, 1.45, 0.4))
    back = (c.Vector((0.55, 0.9, 0.0)) - cam).normalized() * -1  # lokale +Z; -Z blickt auf anchor_server
    up = c.Vector((0, 1, 0)) - back * back.y
    c.empty("cam_closeup", tuple(cam), body, up=tuple(up), fwd=tuple(back), size=0.08)

    with c.Anim("wobble", 0.5) as a:
        a.rest(body, 0)
        for t, z in ((0.1, 1.5), (0.2, -1.5), (0.3, 0.9), (0.4, -0.4)):
            a.key(body, t, rot=(0, 0, z))
        a.rest(body, 0.5)

    bpy.context.scene.frame_set(0)  # NLA-Tracks stehen sonst auf Frame 1 -> c.check misst Zwischenpose
    bpy.context.view_layer.update()


c.run(build, "workbench", "furniture", size=(1.8, 0.9, 0.7), budget=3000)
