import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 3 – CPU „Rechenknecht Q4“ mit aufgesetztem Kühler (MODELLE.md 3.4, 4.1)."""
import math
import bpy
from mathutils import Matrix

NAME = "rechenknecht_q4"
FAN_Y = 0.0595
TILT = 2  # Lüfter sitzt 2° schief


def part_anims(body, tilt=(8, 0, 0)):
    """install (1,5 s) / remove (1,0 s) nach Tabelle 4.1, Einsteckachse = lokale Y."""
    tx, ty, tz = tilt
    with c.Anim("install", 1.5) as a:
        a.key(body, 0.0, loc=(0, 0.12, 0), rot=tilt, scale=(1, 1, 1))
        a.key(body, 0.3, loc=(0, 0.14, 0), rot=tilt, scale=(1, 1, 1), interp="QUAD")  # Ease-in
        a.key(body, 1.0, loc=(0, 0.012, 0), rot=(tx / 8, ty / 8, tz / 8), scale=(0.98, 1.04, 0.98))
        a.key(body, 1.1, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1.08, 0.85, 1.08))
        a.key(body, 1.3, loc=(0, 0, 0), rot=(0, 0, 0), scale=(0.975, 1.05, 0.975))
        a.key(body, 1.5, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
    with c.Anim("remove", 1.0) as a:
        a.key(body, 0.0, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
        a.key(body, 0.2, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1.05, 0.9, 1.05))
        a.key(body, 0.4, loc=(0, 0.08, 0), rot=(-tx / 2, -ty / 2, -tz / 2), scale=(0.95, 1.1, 0.95))
        a.key(body, 0.6, loc=(0, 0.165, 0), rot=(tx / 2, ty / 2, tz / 2), scale=(1, 1, 1))
        a.key(body, 0.8, loc=(0, 0.142, 0), rot=(-tx / 4, -ty / 4, -tz / 4), scale=(1.03, 0.96, 1.03))
        a.key(body, 1.0, loc=(0, 0.15, 0), rot=(0, 0, 0), scale=(1, 1, 1))


def J(name, objs):
    bpy.context.view_layer.update()
    o = c.join(name, objs)
    c.shade(o, True)
    return o


def build():
    root = c.root(NAME)
    body = c.empty("body", parent=root)
    cr, au, cu, bk = (c.mat(n) for n in ("chrom", "gold", "kupfer", "plastik_schwarz"))

    def B(size, pos, m, **k):
        return c.box("p", size, pos, m, body, origin="bottom", **k)

    # --- Chip 0,04 x 0,004 x 0,04: Goldkante, Chromdeckel, Dreieck an der (+X,+Z)-Ecke
    chip = [B((0.040, 0.0015, 0.040), (0, 0, 0), au),
            B((0.031, 0.0025, 0.031), (0, 0.0015, 0), cr, bevel=0.0008)]
    e, w = 0.020, 0.008
    chip.append(c.mesh_from_pydata("p", [(e, 0.0015, e), (e, 0.0015, e - w), (e - w, 0.0015, e),
                                         (e, 0.004, e), (e, 0.004, e - w), (e - w, 0.004, e)],
                                   [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], au, body))
    J("chip", chip)

    # --- Kühlkörper: Kupferkern + Kupfersockel, 7 Chrom-Lamellen (eine verbogen)
    hs = [c.cylinder("p", 0.016, 0.008, (0, 0.004, 0), cu, body, origin="bottom", segments=12),
          B((0.078, 0.004, 0.080), (0, 0.012, 0), cu)]
    heights = (0.030, 0.032, 0.031, 0.032, 0.030, 0.032, 0.031)
    for i, h in enumerate(heights):
        hs.append(B((0.005, h, 0.078), (-0.0345 + i * 0.0115, 0.016, 0), cr, bevel=0.001,
                    rot=(0, 0, {0: 3, 6: -5}.get(i, 0))))
    J("heatsink", hs)

    # --- Dicke Klammer mit Hebel
    cl = [B((0.090, 0.002, 0.012), (0, 0.0482, 0), bk)]
    for s in (-1, 1):
        cl.append(B((0.0035, 0.0405, 0.012), (s * 0.04325, 0.008, 0), bk))
        cl.append(B((0.0065, 0.003, 0.012), (s * 0.04125, 0.008, 0), bk))
    cl.append(B((0.0035, 0.005, 0.034), (0.04325, 0.026, 0.023), bk, rot=(-8, 0, 0)))
    J("clamp", cl)

    # --- Lüfterrahmen (steht still) und Lüfter (dreht), beide 2° schief
    fr = []
    for s in (-1, 1):
        fr.append(B((0.088, 0.015, 0.007), (0, -0.0085, s * 0.0405), bk))
        fr.append(B((0.007, 0.015, 0.074), (s * 0.0405, -0.0085, 0), bk))
        fr.append(B((0.074, 0.002, 0.004), (0, -0.0085, 0), bk, rot=(0, 45 * s, 0)))  # Streben-Kreuz
        for t in (-1, 1):
            fr.append(c.cylinder("p", 0.003, 0.0012, (s * 0.0405, 0.0065, t * 0.0405), au, body,
                                 origin="bottom", segments=6))
    frame = J("fan_frame", fr)
    frame.data.transform(Matrix.Translation(frame.location))  # Ursprung des Verbunds in die Lüftermitte
    c.place(frame, (0, FAN_Y, 0), (0, 0, TILT), body)

    fan = [c.cylinder("p", 0.0145, 0.013, (0, 0, 0), bk, body, segments=12, bevel=0.002),
           c.cylinder("p", 0.008, 0.001, (0, 0.007, 0), au, body, segments=8)]
    for i in range(5):  # 5 bauchige, krumme Blätter
        a = i * 72 + (0, 5, -4, 3, -6)[i]
        bl = c.sphere("p", 1, material=bk, scale=(0.0115, 0.0022, 0.0075), segments=8, rings=4)
        c.deform_bend(bl, axis="z", amount=0.004, along="x")
        r = 0.0225
        fan.append(c.place(bl, (r * math.cos(math.radians(a)), 0, -r * math.sin(math.radians(a))),
                           (22, a, 0), body))
    fan = c.place(J("fan", fan), (0, FAN_Y, 0), (0, 0, TILT), body)

    bpy.context.view_layer.update()
    part_anims(body)

    # fan_spin_loop: 0,4 s (10 Frames), 360° um die eigene Achse, Eiern ±2° um die Querachse
    with c.Anim("fan_spin_loop", 0.4) as an:
        prev = None
        for f in range(11):
            wob = 2 * math.sin(2 * math.pi * f / 10)
            q = c.rot_g(wob, 0, 0) @ c.rot_g(0, 0, TILT) @ c.rot_g(0, 36 * f, 0)
            if prev is not None and q.dot(prev) < 0:
                q.negate()
            prev = q.copy()
            an.key(fan, f / c.FPS, rot=tuple(q), interp="LINEAR")


_export = c.export


def export_keep_pose(name, category):
    """Der glTF-Export (NLA_TRACKS, 2 animierte Objekte) lässt Geschwister um den letzten
    remove-Frame verschoben zurück. Die .glb stimmt, aber die Vorschau danach nicht: Pose sichern."""
    objs = list(bpy.context.scene.objects)
    pose = [(o.location.copy(), o.rotation_quaternion.copy(), o.scale.copy()) for o in objs]
    out = _export(name, category)
    for o, (l, q, sc) in zip(objs, pose):
        o.location, o.rotation_quaternion, o.scale = l, q, sc
    return out


c.export = export_keep_pose
c.run(build, NAME, "parts", size=(0.09, 0.07, 0.09), budget=1200)
