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
    n = len(poly)
    v = [(x, y0, z) for x, z in poly] + [(x, y1, z) for x, z in poly]
    f = [tuple(range(n)), tuple(range(n, 2 * n))]
    f += [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return c.mesh_from_pydata(name, v, f, material, parent_obj)


HINGE = (0, 0.046, -0.165)


def build():
    root = c.root("pizza_box")
    card, cheese, red, hat, black, brown = (c.mat(n) for n in
                                            ("karton", "kaese", "rot", "kerze", "plastik_schwarz", "holz_dunkel"))
    tray = c.empty("tray", parent=root)
    c.box("tray_floor", (0.324, 0.004, 0.324), (0, 0.002, 0), card, tray)
    c.box("tray_wall_front", (0.324, 0.042, 0.004), (0, 0.025, 0.16), card, tray)
    c.box("tray_wall_back", (0.324, 0.042, 0.004), (0, 0.025, -0.16), card, tray)
    for s in (-1, 1):
        c.box("tray_wall_side", (0.004, 0.042, 0.324), (s * 0.16, 0.025, 0), card, tray)
    # uebrig gebliebene Pizza-Ecke (Spitze unten rechts vorne), Rand nach hinten links
    ax, az = 0.115, 0.115
    ang0 = math.radians(225)  # Richtung zur Kruste (-x, -z)
    arc = [(ax + 0.2 * math.cos(ang0 + math.radians(a)), az + 0.2 * math.sin(ang0 + math.radians(a)))
           for a in (-25, -12, 0, 12, 25)]
    # Blickrichtung: Winkel in der xz-Ebene; Spitze plus Bogenpunkte (konvex)
    prism("pizza_slice", [(ax, az)] + arc, 0.004, 0.010, cheese, tray)
    ribbon("pizza_crust", arc, 0.02, 0.01, brown, tray, (0, 0.014, 0), plane="xz")
    for i, f in enumerate((0.55, 0.8)):
        px = ax + (arc[2][0] - ax) * f + (0.012 if i else -0.012)
        pz = az + (arc[2][1] - az) * f + (-0.012 if i else 0.012)
        c.cylinder("salami", 0.017, 0.0015, (px, 0.0108, pz), red, tray, segments=8)
    for i, (x, z, r) in enumerate(((-0.1, 0.09, 20), (-0.06, 0.12, 70), (0.0, -0.05, 40), (-0.12, -0.03, 10))):
        c.box("crumb", (0.007, 0.003, 0.005), (x, 0.0055, z), brown if i % 2 else cheese, tray, rot=(0, r, 0))

    # Deckel mit Scharnier hinten (-Z); lokal: Platte bei y 0..0.004, z 0..0.33
    lid = c.empty("lid", HINGE, root)
    c.box("lid_plate", (0.33, 0.004, 0.33), (0, 0.002, 0.165), card, lid)
    c.box("lid_lip_front", (0.33, 0.016, 0.004), (0, -0.008, 0.328), card, lid)
    for s in (-1, 1):
        c.box("lid_lip_side", (0.004, 0.016, 0.33), (s * 0.164, -0.008, 0.165), card, lid)
    # Fettfleck
    c.sphere("grease_stain", 0.035, (0.105, 0.0035, 0.295), brown, lid, scale=(1.3, 0.03, 0.9), segments=10, rings=4)
    # Koch-Gesicht als flache Geometrie
    y = 0.00475
    zc = 0.2
    c.cylinder("chef_face", 0.07, 0.0015, (0, y, zc), cheese, lid, segments=14)
    for x in (-0.035, 0, 0.035):
        c.cylinder("chef_hat_puff", 0.03 if x else 0.035, 0.0015, (x, y + 0.0004, zc - 0.095 - (0.012 if x == 0 else 0)),
                   hat, lid, segments=8)
    c.box("chef_hat_band", (0.075, 0.0015, 0.014), (0, y + 0.0008, zc - 0.062), red, lid)
    for s in (-1, 1):
        c.cylinder("chef_eye", 0.0075, 0.0015, (s * 0.024, y + 0.0004, zc - 0.022), black, lid, segments=6)
        c.box("moustache", (0.05, 0.0015, 0.014), (s * 0.024, y + 0.0004, zc + 0.022), black, lid, rot=(0, -s * 14, 0))
        c.cylinder("moustache_curl", 0.007, 0.0015, (s * 0.05, y + 0.0004, zc + 0.012), black, lid, segments=6)
    c.cylinder("chef_nose", 0.011, 0.0015, (0, y + 0.0008, zc + 0.004), red, lid, segments=8)
    bpy.context.view_layer.update()

    H = HINGE
    def lk(a, t, rx, s=(1, 1, 1)):
        a.key(lid, t, loc=H, rot=(rx, 0, 0), scale=s)

    def tk(a, t, s):
        a.key(tray, t, loc=(0, 0, 0), rot=(0, 0, 0), scale=s)

    with c.Anim("lid_open", 0.6) as a:
        for t, rx in ((0, 0), (0.1, 3), (0.3, -112), (0.42, -95), (0.52, -103), (0.6, -100)):
            lk(a, t, rx)
    with c.Anim("lid_close", 0.5) as a:
        for t, rx, s in ((0, -100, (1, 1, 1)), (0.12, -90, (1, 1, 1)), (0.26, -12, (1, 1, 1)), (0.3, 0, (1.02, 0.8, 1.02)),
                         (0.4, 0, (1, 1.05, 1)), (0.5, 0, (1, 1, 1))):
            lk(a, t, rx, s)
        for t, s in ((0, (1, 1, 1)), (0.26, (1, 1, 1)), (0.3, (1.03, 0.92, 1.03)), (0.4, (0.99, 1.03, 0.99)), (0.5, (1, 1, 1))):
            tk(a, t, s)


c.run(build, "pizza_box", "props", size=(0.33, 0.05, 0.33), budget=800)
