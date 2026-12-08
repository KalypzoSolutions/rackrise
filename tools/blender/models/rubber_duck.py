import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import bpy
from mathutils import Matrix

HY = 0.045  # Kopf-Pivot (Hals)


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
    root = c.root("rubber_duck")
    Y, O, W, K = c.mat("ente_gelb"), c.mat("ente_orange"), c.mat("kerze"), c.mat("plastik_schwarz")
    body = c.empty("body", parent=root)
    c.sphere("torso", 0.045, (0, 0.04, 0.0), Y, body, scale=(1, 0.9, 0.97), segments=12, rings=8)
    c.cylinder("tail", 0.016, 0.03, (0, 0.068, -0.036), Y, body, rot=(-40, 0, 0), radius_top=0.003, segments=8)

    head = c.empty("head", (0, HY, 0), body)

    def h(x, y, z):
        return (x, y - HY, z)

    c.sphere("head_ball", 0.032, h(0, 0.068, 0.018), Y, head, segments=12, rings=8)
    c.sphere("beak_upper", 0.02, h(0, 0.058, 0.036), O, head, scale=(1, 0.38, 1.05), segments=8, rings=5)
    bl = c.sphere("beak_lower", 0.017, h(0, 0.053, 0.03), O, head, scale=(0.95, 0.3, 1.0), segments=8, rings=5)
    bl.data.transform(Matrix.Translation(c.G(0, -0.004, 0.014)))  # Pivot ans Scharnier
    for s in (-1, 1):
        c.sphere(f"eye_{s}", 0.0115, h(s * 0.019, 0.076, 0.043), W, head, scale=(1, 1.1, 0.7), segments=8, rings=4)
        c.sphere(f"pupil_{s}", 0.005, h(s * 0.019, 0.0765, 0.0505), K, head, segments=6, rings=4)
        g = lathe(f"glasses_{s}", [(0.0107, -0.0016), (0.0143, -0.0016), (0.0143, 0.0016), (0.0107, 0.0016)], 10, K, head,
                  h(s * 0.019, 0.076, 0.0525), closed=True)
        g.rotation_quaternion = c.rot_g(90, 0, 0)
        c.cylinder(f"ear_cup_{s}", 0.012, 0.01, h(s * 0.038, 0.068, 0.018), K, head, axis="x", segments=6)
    c.box("glasses_bridge", (0.012, 0.0025, 0.0025), h(0, 0.078, 0.0525), K, head)
    R = 0.034
    c.tube("headset_band", [(R * math.cos(math.radians(180 - 30 * i)), 0.068 + R * math.sin(math.radians(180 - 30 * i)), 0.018)
                            for i in range(7)], 0.0022, (0, -HY, 0), K, head, segments=5, smooth_steps=1)
    c.tube("mic_boom", [(-0.043, 0.066, 0.02), (-0.041, 0.052, 0.04), (-0.03, 0.045, 0.054), (-0.018, 0.0435, 0.060)],
           0.0018, (0, -HY, 0), K, head, segments=4, smooth_steps=1)
    c.sphere("mic_tip", 0.0045, h(-0.016, 0.043, 0.062), K, head, segments=6, rings=4)
    c.empty("fx_tip", (0, 0.115, 0.02), body)
    bpy.context.view_layer.update()

    def sq(a, t, s, dy=0):
        a.key(body, t, loc=(0, dy, 0), rot=(0, 0, 0), scale=s)

    with c.Anim("squeak", 0.4) as a:
        sq(a, 0, (1, 1, 1))
        sq(a, 0.06, (1.2, 0.7, 1.2))
        sq(a, 0.14, (0.9, 1.2, 0.9))
        sq(a, 0.22, (1.08, 0.9, 1.08))
        sq(a, 0.29, (0.97, 1.05, 0.97))
        sq(a, 0.35, (1.02, 0.98, 1.02))
        sq(a, 0.4, (1, 1, 1))
        for t, r in ((0, 0), (0.06, 0), (0.12, 15), (0.22, 15), (0.3, 4), (0.4, 0)):
            a.key(bl, t, loc=bl.location.copy() if False else c_loc(bl), rot=(r, 0, 0), scale=(1, 1, 1))
    with c.Anim("idle_loop", 3.0) as a:
        for t, z in ((0, 0), (0.75, 3), (1.5, 0), (2.25, -3), (3.0, 0)):
            a.key(body, t, loc=(0, 0, 0), rot=(0, 0, z), scale=(1, 1, 1))
        for t, z in ((0, 0), (1.2, 0), (1.65, 14), (2.25, 14), (2.7, -3), (3.0, 0)):
            a.key(head, t, loc=(0, HY, 0), rot=(0, 0, z), scale=(1, 1, 1))


def c_loc(o):
    v = o.location  # Blender-Vektor -> glTF
    return (v.x, v.z, -v.y)


c.run(build, "rubber_duck", "props", size=(0.09, 0.10, 0.11), budget=1000)
