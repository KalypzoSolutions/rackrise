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


def build():
    root = c.root("coffee_mug")
    red, cream, brown = c.mat("rot"), c.mat("kerze"), c.mat("kaffee")
    H = 0.10
    lathe("mug_body", [(0, 0), (0.0355, 0), (0.039, 0.008), (0.041, H), (0.0355, H), (0.034, 0.012), (0, 0.012)],
          12, red, root)
    # Henkel: riesig, D-foermig, zeigt nach +X
    c.tube("handle", [(0.030, 0.088, 0), (0.056, 0.092, 0), (0.066, 0.060, 0), (0.056, 0.026, 0), (0.030, 0.022, 0)],
           0.0075, material=red, parent_obj=root, segments=6, smooth_steps=2)
    c.box("chip", (0.014, 0.004, 0.012), (-0.002, H - 0.002, 0.037), cream, root, rot=(0, 0, 0))  # abgeschlagene Stelle

    # Aufdruck: zwinkernder Smiley
    zf = 0.0405
    c.cylinder("face_badge", 0.022, 0.0105, (0, 0.052, zf - 0.00525), cream, root, axis="z", segments=8)
    c.cylinder("eye_left", 0.0055, 0.0012, (-0.009, 0.060, zf + 0.0005), brown, root, axis="z", segments=7)
    ribbon("eye_wink", [(0.004, 0.0585), (0.009, 0.0615), (0.014, 0.0585)], 0.0022, 0.001, brown, root,
           (0, 0, zf + 0.001))
    ribbon("smile", [(-0.012 + 0.006 * i, 0.049 - 0.009 * (1 - ((i - 2) / 2) ** 2)) for i in range(5)], 0.0024,
           0.001, brown, root, (0, 0, zf + 0.001))

    # Zustaende
    voll = c.empty("state_voll", parent=root)
    c.cylinder("coffee_surface", 0.0335, 0.002, (0, 0.09, 0), brown, voll, segments=10)
    steam = c.empty("steam", (0, 0.092, 0), voll)
    ka = c.torus("steam_a", 0.007, 0.0025, (-0.006, 0, 0), c.mat("dampf"), steam, major_seg=5, minor_seg=3, axis="z")
    kb = c.torus("steam_b", 0.006, 0.0022, (0.006, 0, 0), c.mat("dampf"), steam, major_seg=5, minor_seg=3, axis="z")
    leer = c.empty("state_leer", parent=root)
    lathe("coffee_ring", [(0.017, 0.012), (0.027, 0.012), (0.027, 0.0135), (0.017, 0.0135)], 7, brown, leer,
          closed=True)
    c.empty("fx_steam", (0, 0.11, 0), root)
    bpy.context.view_layer.update()

    def u_scale(u):
        return max(0.01, (0.6 + 0.9 * u) * min(1, u * 6) * min(1, 4 * (1 - u)))

    with c.Anim("steam_loop", 1.5) as a:
        for obj, x0, phase in ((ka, -0.006, 0.0), (kb, 0.006, 0.75)):
            frames = sorted({0, 36} | set(range(0, 37, 3)) | {round(((1.5 - phase) % 1.5) * 24) - 1, round(((1.5 - phase) % 1.5) * 24)})
            for f in frames:
                if not 0 <= f <= 36:
                    continue
                t = f / 24
                u = ((t + phase) % 1.5) / 1.5
                s = u_scale(u)
                a.key(obj, t, loc=(x0 + 0.004 * math.sin(u * 6.28), u * 0.05, 0), rot=(0, 0, 0), scale=(s, s, s))


c.run(build, "coffee_mug", "props", size=(0.11, 0.10, 0.08), budget=600)
