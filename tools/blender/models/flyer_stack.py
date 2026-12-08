import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import bpy


def ribbon(name, pts, w, t, material, parent_obj, pos, plane="xy"):
    """Flacher Streifen entlang pts (2D), Dicke t. plane xy: Vorderflaeche bei z=0, Dicke nach -z;
    plane xz: Oberflaeche bei y=0, Dicke nach -y."""
    n = len(pts)
    L, R = [], []
    for i, (x, y) in enumerate(pts):
        a, b = pts[max(i - 1, 0)], pts[min(i + 1, n - 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]
        l = math.hypot(dx, dy) or 1
        L.append((x - dy / l * w / 2, y + dx / l * w / 2))
        R.append((x + dy / l * w / 2, y - dx / l * w / 2))
    v = []
    for i in range(n):
        for p in (L[i], R[i]):
            for h in (0, 1):
                v.append((p[0], p[1], -t * h) if plane == "xy" else (p[0], -t * h, p[1]))
    ix = lambda i, side, h: 4 * i + 2 * side + h
    f = [(ix(0, 0, 0), ix(0, 1, 0), ix(0, 1, 1), ix(0, 0, 1)),
         (ix(n - 1, 0, 0), ix(n - 1, 1, 0), ix(n - 1, 1, 1), ix(n - 1, 0, 1))]
    for i in range(n - 1):
        for h in (0, 1):
            f.append((ix(i, 0, h), ix(i, 1, h), ix(i + 1, 1, h), ix(i + 1, 0, h)))
        for s in (0, 1):
            f.append((ix(i, s, 0), ix(i + 1, s, 0), ix(i + 1, s, 1), ix(i, s, 1)))
    return c.mesh_from_pydata(name, v, f, material, parent_obj, pos)




def prism(name, poly, y0, y1, material, parent_obj):
    """Konvexes Polygon (x, z) als Platte zwischen y0 und y1."""
    n = len(poly)
    v = [(x, y0, z) for x, z in poly] + [(x, y1, z) for x, z in poly]
    f = [tuple(range(n)), tuple(range(n, 2 * n))]
    f += [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return c.mesh_from_pydata(name, v, f, material, parent_obj)


def motif(parent, ytop, paper, blue, black, red):
    """Server mit Smiley und Pfeil nach oben (oben = -Z) auf dem obersten Blatt."""
    t = 0.0015
    c.box("motif_server", (0.048, t, 0.06), (-0.018, ytop + t / 2, 0.012), blue, parent)
    for s in (-1, 1):
        c.box("motif_eye", (0.007, t, 0.007), (-0.018 + s * 0.012, ytop + 1.5 * t, 0.0), black, parent)
    ribbon("motif_smile", [(-0.014 + 0.007 * i, 0.017 + 0.007 * (1 - ((i - 2) / 2) ** 2)) for i in range(5)], 0.0035,
           0.001, black, parent, (-0.018, ytop + 2.2 * t, 0), plane="xz")
    c.box("motif_arrow_shaft", (0.007, t, 0.032), (0.045, ytop + t / 2, 0.012), red, parent)
    prism("motif_arrow_head", [(0.045, -0.042), (0.058, -0.022), (0.032, -0.022)], ytop, ytop + t, red, parent)


def build():
    root = c.root("flyer_stack")
    paper, blue, black, red = c.mat("papier"), c.mat("blech_blau"), c.mat("plastik_schwarz"), c.mat("rot")
    W, D, T = 0.14, 0.204, 0.0032

    # voll: ca. 5 cm, unordentlich
    voll = c.empty("state_voll", parent=root)
    c.box("stack_core", (0.15, 0.031, 0.21), (0, 0.0155, 0), paper, voll)
    for i, (dx, dz, ry) in enumerate(((0.002, -0.002, 2.5), (-0.002, 0.002, -2.0), (0.001, 0.002, 2.0))):
        c.box(f"sheet_slipped_{i}", (W, T, D), (dx, 0.0326 + i * 0.0034, dz), paper, voll, rot=(0, ry, 0))
    y = 0.0326 + 3 * 0.0034 + T / 2 - 0.0016
    h, d = 0.07, 0.1
    prism("sheet_top", [(-h, -d), (h, -d), (h, h), (h - 0.03, d), (-h, d)], y, y + T, paper, voll)
    prism("dog_ear", [(h, h), (h - 0.03, d), (h - 0.03, h)], y + T, y + T + 0.0018, paper, voll)
    ytop = y + T
    for s in (-1, 1):
        c.box("band_side", (0.0025, 0.047, 0.012), (s * 0.0745, 0.0235, -0.07), red, voll)
    c.box("band_top", (0.152, 0.0025, 0.012), (0, ytop + 0.0012, -0.07), red, voll)
    motif(voll, ytop + 0.0018, paper, blue, black, red)

    # wenig: drei lose Blaetter
    wenig = c.empty("state_wenig", parent=root)
    for i, (dx, dz, ry) in enumerate(((0, 0, 0), (0.002, -0.002, 2.5), (-0.002, 0.002, -2.0))):
        c.box(f"loose_sheet_{i}", (W, T, D), (dx, T / 2 + i * T, dz), paper, wenig, rot=(0, ry, 0))
    motif(wenig, 3 * T, paper, blue, black, red)
    bpy.context.view_layer.update()


c.run(build, "flyer_stack", "props", size=(0.15, 0.05, 0.21), budget=400)
