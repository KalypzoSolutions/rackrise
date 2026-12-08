import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import bpy
from mathutils import Matrix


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




LID = (0, 0.29, -0.02)  # state_ok: Deckel-Mitte
HINGE = (-0.06, 0.29, -0.02)  # state_kaputt: Deckel-Scharnier
SPRING = (0.0, 0.313, -0.02)


def build():
    root = c.root("coffee_machine")
    red, cream, chrom, brown = c.mat("rot"), c.mat("kerze"), c.mat("chrom"), c.mat("kaffee")
    body = c.empty("body", parent=root)

    # --- gemeinsamer Koerper: stolzes rundes Tierchen
    c.box("drip_tray", (0.22, 0.022, 0.28), (0, 0.011, 0), chrom, body, bevel=0.008, bevel_segments=1)
    c.sphere("belly", 0.11, (0, 0.15, -0.05), red, body, scale=(1, 1.3, 0.82), segments=12, rings=8)
    c.sphere("head", 0.105, (0, 0.25, 0), red, body, scale=(1, 0.6, 1.3), segments=12, rings=7)
    c.cylinder("water_tank", 0.055, 0.18, (0, 0.19, -0.088), cream, body, segments=10)
    for s in (-1, 1):
        c.sphere("eye_white", 0.022, (s * 0.04, 0.253, 0.118), cream, body, scale=(1, 1.15, 0.55), segments=6, rings=4)
        c.sphere("pupil", 0.01, (s * 0.04, 0.251, 0.127), brown, body, scale=(1, 1, 0.6), segments=6, rings=4)
    c.cylinder("spout", 0.014, 0.05, (0, 0.17, 0.065), cream, body, segments=8)
    RIM = [(0.047, -0.004), (0.057, -0.004), (0.057, 0.004), (0.047, 0.004)]
    lathe("pot_rim_top", RIM, 9, chrom, body, (0, 0.136, 0.065), closed=True)
    lathe("pot_rim_bottom", RIM, 9, chrom, body, (0, 0.028, 0.065), closed=True)
    c.tube("pot_handle", [(0.05, 0.125, 0.065), (0.088, 0.1, 0.065), (0.088, 0.055, 0.065), (0.05, 0.035, 0.065)], 0.006, material=chrom, parent_obj=body, segments=4, smooth_steps=2)
    c.cylinder("power_button", 0.03, 0.02, (-0.08, 0.115, 0.022), cream, body, axis="z", segments=8)
    c.led("led_power", "power", 0.01, (-0.08, 0.115, 0.034), body)
    c.empty("anchor_cup", (0, 0.022, 0.065), root)
    c.empty("fx_steam", (0, 0.36, -0.09), root)
    c.empty("fx_smoke", (0, 0.37, 0), root)

    # --- state_ok
    ok = c.empty("state_ok", parent=body)
    lid = c.sphere("lid", 0.065, LID, red, ok, scale=(1, 0.45, 1), segments=10, rings=5)
    c.sphere("lid_knob", 0.009, (0, 0.029, 0), cream, lid, segments=5, rings=3)
    level = c.cylinder("coffee_level", 0.05, 0.105, (0, 0.03, 0.065), brown, ok, origin="bottom", segments=8)

    # --- state_kaputt
    kap = c.empty("state_kaputt", parent=body)
    lidb = c.sphere("lid_broken", 0.065, HINGE, red, kap, scale=(1, 0.45, 1), segments=10, rings=5, rot=(0, 0, 20))
    lidb.data.transform(Matrix.Translation(c.G(0.06, 0, 0)))
    c.sphere("lid_broken_knob", 0.009, (0.06, 0.029, 0), cream, lidb, segments=5, rings=3)
    c.cylinder("tank_hole", 0.045, 0.003, (0, 0.3105, -0.02), brown, kap, segments=8)
    c.cylinder("coffee_level_broken", 0.05, 0.105, (0, 0.03, 0.065), brown, kap, origin="bottom", segments=8)
    ribbon("pot_crack", [(0.0, 0.133), (-0.012, 0.118), (0.01, 0.104), (-0.008, 0.09), (0.006, 0.076), (-0.004, 0.064)],
           0.004, 0.003, cream, kap, (0, 0, 0.1165))
    for s in (-1, 1):
        c.box("pot_patch", (0.07, 0.012, 0.004), (0.0, 0.1, 0.1165), c.mat("klebeband"), kap, rot=(0, 0, 40 * s))
    pts = [(0.012 * math.cos(math.radians(a)), 0.045 * a / 1080, 0.012 * math.sin(math.radians(a)))
           for a in range(0, 1081, 120)]
    spring = c.tube("spring", pts, 0.0025, SPRING, chrom, kap, rot=(0, 0, 8), segments=4, smooth_steps=1)
    c.sphere("smoke_puff", 0.026, (0.06, 0.332, -0.02), c.mat("rauch_grau"), kap, segments=6, rings=4)
    p2 = c.sphere("p2", 0.02, (0.085, 0.343, -0.01), c.mat("rauch_grau"), kap, segments=6, rings=4)
    p3 = c.sphere("p3", 0.018, (0.045, 0.35, 0.01), c.mat("rauch_grau"), kap, segments=6, rings=4)
    smoke = c.join("smoke_puff", [bpy.data.objects["smoke_puff"], p2, p3])
    bpy.context.view_layer.update()

    Z3, O3 = (0, 0, 0), (1, 1, 1)

    def bk(a, t, rz=0, s=O3, dy=0):
        a.key(body, t, loc=(0, dy, 0), rot=(0, 0, rz), scale=s)

    def lk(a, t, dy=0, rz=0):
        a.key(lid, t, loc=(LID[0], LID[1] + dy, LID[2]), rot=(0, 0, rz), scale=O3)

    with c.Anim("brew", 4.0) as a:
        sq, st = (1.05, 0.95, 1.05), (0.98, 1.05, 0.98)
        for t, s, dy in ((0, O3, 0), (0.5, sq, 0), (1.0, st, 0), (1.5, sq, 0), (2.0, st, 0), (2.5, sq, 0), (3.0, st, 0),
                         (3.3, (1.08, 0.88, 1.08), 0), (3.55, (0.96, 1.08, 0.96), 0.02), (3.8, (1.06, 0.93, 1.06), 0),
                         (3.9, (0.99, 1.02, 0.99), 0), (4.0, O3, 0)):
            bk(a, t, 0, s, dy)
        for t, dy, rz in ((0, 0, 0), (0.8, 0, 0), (1.0, 0.025, 12), (1.35, 0, -2), (1.5, 0, 0), (3.5, 0, 0), (3.6, 0.012, 6), (4.0, 0, 0)):
            lk(a, t, dy, rz)
        for t, y in ((0, 0.01), (0.4, 0.01), (3.4, 1.0), (4.0, 1.0)):
            a.key(level, t, loc=(0, 0.03, 0.065), rot=Z3, scale=(1, y, 1))
    with c.Anim("broken_idle_loop", 2.0) as a:
        ev = (0.1, 0.8, 1.5)
        keys = [(0, 0)]
        for i, e in enumerate(ev):
            sg = 1 if i % 2 == 0 else -1
            keys += [(e - 0.04, 0), (e, 4 * sg), (e + 0.08, -2 * sg), (e + 0.16, 0)]
        keys.append((2.0, 0))
        for t, rz in keys:
            bk(a, t, rz)
        sk = [(0, 8)]
        for i, e in enumerate(ev):
            sk += [(e, 20), (e + 0.12, -4), (e + 0.26, 12), (e + 0.4, 8)]
        sk = [k for k in sk if k[0] <= 1.9] + [(2.0, 8)]
        for t, rz in sk:
            a.key(spring, t, loc=SPRING, rot=(0, 0, rz), scale=O3)
        for t, s in ((0, 0.8), (1.0, 1.2), (2.0, 0.8)):
            a.key(smoke, t, loc=tuple(c_loc(smoke)), rot=Z3, scale=(s, s, s))
    with c.Anim("broken_sputter", 1.5) as a:
        sq = (1.05, 0.94, 1.05)
        keys = [(0, 0, O3)]
        for e, sg in ((0.1, 1), (0.4, -1), (0.7, 1)):
            keys += [(e, 6 * sg, sq), (e + 0.08, -5 * sg, (0.98, 1.04, 0.98)), (e + 0.17, 0, O3)]
        keys += [(1.0, 0, O3), (1.5, 0, O3)]
        for t, rz, s in keys:
            bk(a, t, rz, s)
        for t, rz in ((0, 20), (0.25, 65), (0.45, 4), (0.6, 30), (0.78, 12), (1.0, 24), (1.5, 20)):
            a.key(lidb, t, loc=HINGE, rot=(0, 0, rz), scale=O3)
        for t, s in ((0, 1.0), (0.6, 1.5), (1.5, 1.0)):
            a.key(smoke, t, loc=tuple(c_loc(smoke)), rot=Z3, scale=(s, s, s))
        for t, rz in ((0, 8), (0.1, 24), (0.2, -6), (0.4, 20), (0.5, -4), (0.7, 22), (0.85, 0), (1.1, 10), (1.5, 8)):
            a.key(spring, t, loc=SPRING, rot=(0, 0, rz), scale=O3)


def c_loc(o):
    v = o.location
    return (v.x, v.z, -v.y)


c.run(build, "coffee_machine", "props", size=(0.22, 0.36, 0.28), budget=1500)
