import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import bpy


def lathe(name, prof, seg, material, parent_obj=None, pos=(0, 0, 0), closed=False):
    """Drehkoerper um glTF-Y. prof = [(r, y)]; r == 0 liegt auf der Achse."""
    verts, idx = [], []
    for r, y in prof:
        if r == 0:
            idx.append([len(verts)] * seg)
            verts.append((0, y, 0))
        else:
            row = []
            for k in range(seg):
                a = 2 * math.pi * k / seg
                row.append(len(verts))
                verts.append((r * math.cos(a), y, r * math.sin(a)))
            idx.append(row)
    faces = []
    n = len(prof) if closed else len(prof) - 1
    for i in range(n):
        j = (i + 1) % len(prof)
        for k in range(seg):
            q = (idx[i][k], idx[i][(k + 1) % seg], idx[j][(k + 1) % seg], idx[j][k])
            f = [v for m, v in enumerate(q) if v not in q[:m]]
            if len(f) >= 3:
                faces.append(tuple(f))
    return c.mesh_from_pydata(name, verts, faces, material, parent_obj, pos, smooth=True)




def build():
    root = c.root("server_altar")
    wood, metal, wax, dark = c.mat("holz_dunkel"), c.mat("blech_grau"), c.mat("kerze"), c.mat("holz_dunkel")
    body = c.empty("body", parent=root)
    c.box("board", (0.16, 0.012, 0.08), (0, 0.036, 0.04), wood, body, bevel=0.003, bevel_segments=2)
    for s in (-1, 1):
        c.box("clamp_plate", (0.026, 0.04, 0.008), (s * 0.05, 0.02, 0.004), metal, body, bevel=0.002)
        c.box("clamp_lip", (0.026, 0.007, 0.022), (s * 0.05, 0.0035, 0.013), metal, body, bevel=0.002)
    # Kerzenstummel mit Wachsnase
    cx, cz = -0.012, 0.045
    c.cylinder("candle", 0.019, 0.036, (cx, 0.042, cz), wax, body, origin="bottom", segments=10)
    c.sphere("candle_top", 0.019, (cx, 0.078, cz), wax, body, scale=(1, 0.3, 1), segments=10, rings=4)
    c.cylinder("wick", 0.0015, 0.008, (cx, 0.0805, cz), dark, body, origin="bottom", segments=4)
    c.sphere("wax_nose", 0.008, (cx, 0.071, cz + 0.019), wax, body, scale=(1, 1.5, 1.2), segments=8, rings=5)
    for s in (-1, 1):
        c.sphere("candle_eye", 0.0035, (cx + s * 0.007, 0.0775, cz + 0.0185), dark, body, scale=(1, 1.2, 0.6),
                 segments=6, rings=4)
    # Flamme (Tropfen, Pivot unten)
    flame = lathe("flame", [(0, 0), (0.0055, 0.003), (0.0085, 0.011), (0.0068, 0.02), (0.0035, 0.028), (0, 0.035)], 8,
                  c.mat_flamme(), body, (cx, 0.083, cz))
    # Bilderrahmen: Platte mit Herz
    fr = c.box("frame", (0.04, 0.052, 0.006), (0.05, 0.068, 0.035), wood, body, rot=(-10, 0, 0))
    c.box("frame_inner", (0.032, 0.044, 0.002), (0, 0, 0.003), wax, fr)
    c.cylinder("frame_disk", 0.011, 0.0015, (0, 0, 0.0045), metal, fr, axis="z", segments=8)
    red = c.mat("rot")
    for s in (-1, 1):
        c.sphere("heart_lobe", 0.0042, (s * 0.0033, 0.0032, 0.0054), red, fr, segments=6, rings=4)
    c.box("heart_tip", (0.0064, 0.0064, 0.0015), (0, -0.0005, 0.0054), red, fr, rot=(0, 0, 45))
    # Mini-Blume in Flasche
    bx, bz = -0.055, 0.04
    c.cylinder("bottle", 0.0095, 0.03, (bx, 0.042, bz), metal, body, origin="bottom", segments=8)
    c.cylinder("bottle_neck", 0.0045, 0.014, (bx, 0.072, bz), metal, body, origin="bottom", segments=6)
    c.cylinder("stem", 0.0012, 0.026, (bx, 0.082, bz), c.mat("platine_gruen"), body, origin="bottom", segments=4)
    by = 0.1065
    for i in range(5):
        an = 2 * math.pi * i / 5
        c.sphere("petal", 0.0055, (bx + 0.0085 * math.cos(an), by + 0.0085 * math.sin(an), bz), c.mat("kaese"), body,
                 segments=6, rings=3)
    c.sphere("blossom_center", 0.0055, (bx, by, bz + 0.002), red, body, segments=6, rings=4)
    bpy.context.view_layer.update()

    with c.Anim("flame_flicker_loop", 1.0) as a:
        fp = (cx, 0.083, cz)
        seq = [(0, 0, (1, 1, 1)), (3, 8, (0.9, 1.1, 0.9)), (6, -6, (1.1, 0.88, 1.1)), (9, 5, (0.92, 1.15, 0.92)),
               (12, -8, (1.05, 0.95, 1.05)), (15, 3, (0.88, 1.08, 0.88)), (18, -4, (1.12, 0.9, 1.12)),
               (21, 7, (0.95, 1.12, 0.95)), (24, 0, (1, 1, 1))]
        for f, z, s in seq:
            a.key(flame, f / 24, loc=fp, rot=(0, 0, z), scale=s)
    with c.Anim("appear", 0.8) as a:
        for t, s in ((0, 0.001), (0.25, 1.2), (0.4, 0.92), (0.55, 1.06), (0.7, 0.98), (0.8, 1.0)):
            a.key(body, t, loc=(0, 0, 0), rot=(0, 0, 0), scale=(s, s, s))


c.run(build, "server_altar", "props", size=(0.16, 0.12, 0.08), budget=1000)
