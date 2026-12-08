import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import bpy

BASE_H = 0.017
HINGE = (0.0, 0.0185, -0.12)   # Scharnier hinten (-Z), auf Höhe der Tastenoberkante
LID_T = 0.0055
LID_Y0 = 0.0006                # Deckel-Unterkante über der Scharnierachse
TOP = LID_Y0 + LID_T           # Deckel-Oberseite (lokal)


def star(name, R, r, h, pos, mat, parent):
    """Flacher Stern (Aufkleber), liegt in XZ, Dicke h."""
    pts = []
    for i in range(10):
        a = math.radians(i * 36)
        rad = R if i % 2 == 0 else r
        pts.append((math.cos(a) * rad, math.sin(a) * rad))
    v = [(x, h / 2, z) for x, z in pts] + [(x, -h / 2, z) for x, z in pts]
    faces = [tuple(range(10)), tuple(range(19, 9, -1))]
    faces += [(i, (i + 1) % 10, 10 + (i + 1) % 10, 10 + i) for i in range(10)]
    return c.mesh_from_pydata(name, v, faces, mat, parent, pos)


def build():
    r = c.root("laptop")
    body = c.empty("body", parent=r)
    grau, schwarz = c.mat("blech_grau"), c.mat("plastik_schwarz")
    kaese, kaffee, tape = c.mat("kaese"), c.mat("kaffee"), c.mat("klebeband")

    c.box("base", (0.34, BASE_H, 0.24), (0, BASE_H / 2, 0), grau, body, bevel=0.004, bevel_segments=2)
    # Tastatur (flach) und Touchpad
    keys = []
    for row, z in enumerate((-0.085, -0.06, -0.035, -0.01)):
        for col in range(12):
            keys.append(c.box("k", (0.022, 0.0015, 0.021), ((col - 5.5) * 0.026, BASE_H + 0.00075, z), schwarz, body))
    keys.append(c.box("k", (0.12, 0.0015, 0.021), (0, BASE_H + 0.00075, 0.015), schwarz, body))
    c.join("keys", keys)
    c.box("touchpad", (0.09, 0.0008, 0.05), (0, BASE_H + 0.0004, 0.085), schwarz, body)
    # Scharnier mit Gaffa-Tape
    c.cylinder("hinge", 0.006, 0.3, (0, 0.0105, -0.118), grau, body, axis="x", segments=8)
    c.box("tape", (0.05, 0.025, 0.003), (0.09, 0.013, -0.1215), tape, body, rot=(0, 0, 0))

    lid = c.empty("lid", HINGE, body, size=0.03)
    c.box("lid_plate", (0.34, LID_T, 0.24), (0, LID_Y0 + LID_T / 2, 0.12), grau, lid, bevel=0.003, bevel_segments=2)
    c.screen_mesh(0.30, 0.1875, (0, 0.0003, 0.125), rot=(90, 0, 0), parent_obj=lid)
    # Aufkleber auf der Deckel-Außenseite
    st = 0.0007
    star("sticker_star", 0.024, 0.011, 0.0012, (-0.085, TOP + st, 0.07), kaese, lid)
    c.sphere("sticker_bean", 1.0, (0.0, TOP + st, 0.12), kaffee, lid, scale=(0.022, 0.0007, 0.014), rot=(0, 30, 0), segments=10, rings=4)
    duck = [c.sphere("sticker_duck", 1.0, (0.09, TOP + st, 0.16), kaese, lid, scale=(0.02, 0.0007, 0.012), segments=10, rings=4),
            c.sphere("d_head", 1.0, (0.108, TOP + st, 0.15), kaese, lid, scale=(0.009, 0.0007, 0.009), segments=8, rings=4),
            c.box("d_beak", (0.008, 0.0012, 0.004), (0.12, TOP + st, 0.15), kaffee, lid)]
    c.join("sticker_duck", duck)

    # Animationen (Deckel offen = -110° um X)
    with c.Anim("lid_open", 0.8) as a:
        a.rest(lid, 0)
        for t, ang in ((0.35, -118), (0.5, -105), (0.62, -113), (0.72, -109), (0.8, -110)):
            a.key(lid, t, rot=(ang, 0, 0))
    with c.Anim("lid_close", 0.5) as a:
        for t, ang in ((0, -110), (0.08, -113), (0.3, -6), (0.36, 0), (0.5, 0)):
            a.key(lid, t, rot=(ang, 0, 0))
        a.rest(body, 0)
        a.key(body, 0.36, scale=(1.03, 0.9, 1.03))
        a.rest(body, 0.5)
    # NLA stumm, damit c.check die Ruhelage (zu) misst
    for o in bpy.context.scene.objects:
        if o.animation_data:
            for t in o.animation_data.nla_tracks:
                t.mute = True
    bpy.context.view_layer.update()


c.run(build, "laptop", "props", size=(0.34, 0.025, 0.24), budget=1500)
