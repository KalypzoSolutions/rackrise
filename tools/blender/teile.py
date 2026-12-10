"""Gemeinsame Bausteine der Teile-Varianten (MODELLE.md 4.9): Einbau-Animationen, Verbinden, Prismen."""
import bpy

import common as c


def part_anims(body, tilt=(8, 0, 0), axis="y"):
    """install (1,5 s) / remove (1,0 s) nach Tabelle 4.1.
    axis='y': kommt von +Y (slot_*), axis='z': kommt von -Z (bay_*)."""
    tx, ty, tz = tilt
    if axis == "z":
        out, back = (lambda d: (0, 0, -d)), (lambda d: (0, 0, d))
        sq = lambda a, o: (o, o, a)
    else:
        out, back = (lambda d: (0, d, 0)), (lambda d: (0, -d, 0))
        sq = lambda a, o: (o, a, o)
    with c.Anim("install", 1.5) as a:
        a.key(body, 0.0, loc=out(0.12), rot=tilt, scale=(1, 1, 1))
        a.key(body, 0.3, loc=out(0.14), rot=tilt, scale=(1, 1, 1), interp="QUAD")
        a.key(body, 1.0, loc=out(0.012), rot=(tx / 8, ty / 8, tz / 8), scale=sq(1.04, 0.98))
        a.key(body, 1.1, loc=(0, 0, 0), rot=(0, 0, 0), scale=sq(0.85, 1.08))
        a.key(body, 1.3, loc=(0, 0, 0), rot=(0, 0, 0), scale=sq(1.05, 0.975))
        a.key(body, 1.5, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
    with c.Anim("remove", 1.0) as a:
        a.key(body, 0.0, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
        a.key(body, 0.2, loc=back(0.004), rot=(0, 0, 0), scale=sq(0.9, 1.05))
        a.key(body, 0.4, loc=out(0.08), rot=(-tx / 2, -ty / 2, -tz / 2), scale=sq(1.1, 0.95))
        a.key(body, 0.6, loc=out(0.165), rot=(tx / 2, ty / 2, tz / 2), scale=(1, 1, 1))
        a.key(body, 0.8, loc=out(0.142), rot=(-tx / 4, -ty / 4, -tz / 4), scale=sq(0.96, 1.03))
        a.key(body, 1.0, loc=out(0.15), rot=(0, 0, 0), scale=(1, 1, 1))


def spin_loop(obj, seconds=0.4, axis="y", base=(0, 0, 0)):
    """fan_spin_loop: 360° in Viertelschritten um die glTF-Achse (eindeutige Quaternionen)."""
    i = "xyz".index(axis)
    with c.Anim("fan_spin_loop", seconds) as a:
        for k in range(5):
            r = list(base)
            r[i] -= 90 * k
            a.key(obj, k * seconds / 4, rot=tuple(r), interp="LINEAR")


def J(name, objs, smooth=True):
    bpy.context.view_layer.update()
    o = c.join(name, objs)
    c.shade(o, smooth)
    return o


def prism(name, pts, vec, material, parent_obj, pos=(0, 0, 0), rot=(0, 0, 0)):
    """Geschlossener Körper: ebenes Polygon pts (glTF) um vec extrudiert."""
    n = len(pts)
    verts = list(pts) + [tuple(p[i] + vec[i] for i in range(3)) for p in pts]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    return c.mesh_from_pydata(name, verts, faces, material, parent_obj, pos, rot)


def plate_xy(name, outline, thickness, material, parent_obj, z=0.0):
    """Platine/Blech als Umriss in der XY-Ebene (Punkte (x, y)), Dicke entlang Z, mittig um z."""
    return prism(name, [(x, y, z - thickness / 2) for x, y in outline], (0, 0, thickness), material, parent_obj)


def keep_pose_export():
    """Der glTF-Export lässt animierte Objekte in einer Sampling-Pose zurück; für die Vorschau zurücksetzen."""
    _exp = c.export

    def wrapped(name, cat):
        snap = {o: (o.location.copy(), o.rotation_quaternion.copy(), o.scale.copy()) for o in bpy.data.objects}
        r = _exp(name, cat)
        for o, (l, q, sc) in snap.items():
            o.location, o.rotation_quaternion, o.scale = l, q, sc
        bpy.context.view_layer.update()
        return r

    c.export = wrapped


def defekt(body, scorch=(), smoke=None, smoke_size=0.02, caps=()):
    """Zustände state_ok (leer) und state_defekt (MODELLE.md 4.11): Brandflecken, Comic-Rauchwölkchen, geplatzte Elkos.
    scorch: [(pos, achse, radius)], achse = Normale 'x'/'y'/'z' bzw. '-x'… (Fleck liegt flach darauf).
    smoke: Mittelpunkt des Wölkchens (Meshes heißen smoke_*, zählen nicht zu den Maßen). caps: [(pos, radius)]."""
    c.parent(c.empty("state_ok", parent=body, size=0.01), body)
    st = c.parent(c.empty("state_defekt", parent=body, size=0.01), body)
    schwarz, grau = c.mat("plastik_schwarz"), c.mat("rauch_grau")
    rot = {"x": (0, 0, 90), "-x": (0, 0, -90), "y": (0, 0, 0), "-y": (180, 0, 0), "z": (90, 0, 0), "-z": (-90, 0, 0)}
    for i, (pos, axis, r) in enumerate(scorch):
        c.cylinder(f"scorch_{i}", r, 0.0006, pos, schwarz, st, rot=rot[axis], segments=5)  # zackig: wenige Segmente
        c.cylinder(f"scorch_{i}_ring", r * 1.4, 0.0004, pos, grau, st, rot=rot[axis], segments=6)
    for i, (pos, r) in enumerate(caps):
        x, y, z = pos
        c.cylinder(f"cap_burst_{i}", r, r * 2.4, (x, y, z), schwarz, st, origin="bottom", segments=8, radius_top=r * 1.35)
        c.sphere(f"cap_burst_{i}_top", r * 1.35, (x, y + r * 2.4, z), c.mat("chrom"), st, scale=(1, 0.6, 1), segments=8, rings=4)
    if smoke:
        x, y, z = smoke
        s = smoke_size
        for i, (dx, dy, dz, k) in enumerate(((0, 0, 0, 1.0), (s * 0.9, s * 0.5, 0, 0.75), (-s * 0.6, s * 0.9, s * 0.2, 0.6))):
            c.sphere(f"smoke_{i}", s * k, (x + dx, y + dy, z + dz), grau, st, segments=8, rings=5)
    return st
