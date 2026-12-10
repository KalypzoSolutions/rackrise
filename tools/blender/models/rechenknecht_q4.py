import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import teile  # noqa: E402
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
    cr, au, cu, bk, gr = (c.mat(n) for n in ("chrom", "gold", "kupfer", "plastik_schwarz", "platine_gruen"))

    def B(size, pos, m, **k):
        return c.box("p", size, pos, m, body, origin="bottom", **k)

    # --- Chip 0,04 x 0,0045 x 0,04: Kontaktplatte, Träger, abgestufter Deckel (IHS), Dreieck an der (+X,+Z)-Ecke
    chip = [B((0.040, 0.0008, 0.040), (0, 0, 0), au),
            B((0.039, 0.0007, 0.039), (0, 0.0008, 0), gr),
            B((0.035, 0.0010, 0.035), (0, 0.0015, 0), cr),
            B((0.030, 0.0020, 0.030), (0, 0.0025, 0), cr, bevel=0.0007)]
    e, w = 0.0195, 0.007
    chip.append(c.mesh_from_pydata("p", [(e, 0.0015, e), (e, 0.0015, e - w), (e - w, 0.0015, e),
                                         (e, 0.0032, e), (e, 0.0032, e - w), (e - w, 0.0032, e)],
                                   [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], au, body))
    J("chip", chip)

    # --- Kühler: Kupferboden, 4 gebogene Heatpipes, Lamellenpaket (Lamellen quer zu den Pipes)
    J("cooler_base", [B((0.038, 0.0085, 0.038), (0, 0.0045, 0), cu), B((0.028, 0.007, 0.050), (0, 0.013, 0), cu)])
    pipes = []
    for s in (-1, 1):
        for z in (-0.016, 0.016):
            pts = [(0.014, 0.0100), (0.0385, 0.0125), (0.0385, 0.0305), (0.022, 0.0345)]
            pipes.append(c.tube("p", [(s * x, y, z) for x, y in pts], 0.0034, material=cu, parent_obj=body,
                                segments=6, smooth_steps=2))
    J("heatpipes", pipes)
    J("fins", [B((0.0028, 0.030, 0.078), (-0.0335 + i * 0.00609, 0.0195, 0), cr) for i in range(12)])

    # --- Halterung: Kreuzbügel mit 4 Schraubpfosten (stehen neben dem Sockelrahmen)
    mt = [B((0.090, 0.002, 0.006), (0, 0.0105, 0), bk, rot=(0, 45 * s, 0)) for s in (-1, 1)]
    mt += [c.cylinder("p", 0.0030, 0.0145, (sx * 0.031, 0, sz * 0.031), cr, body, origin="bottom", segments=6)
           for sx in (-1, 1) for sz in (-1, 1)]
    J("mount", mt)

    # --- Lüfterrahmen (steht still): Quadrat mit rundem Durchlass, 4 Eckschrauben, Motorstreben
    n, ri, ro, y0, y1 = 16, 0.0385, 0.044, -0.0085, 0.0065
    v, f = [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        ca, sa = math.cos(a), math.sin(a)
        k = ro / max(abs(ca), abs(sa))
        v += [(ri * ca, y1, ri * sa), (k * ca, y1, k * sa), (k * ca, y0, k * sa), (ri * ca, y0, ri * sa)]
    for i in range(n):
        p, q = 4 * i, 4 * ((i + 1) % n)
        f += [(p + j, p + (j + 1) % 4, q + (j + 1) % 4, q + j) for j in range(4)]
    fr = [c.mesh_from_pydata("p", v, f, bk, body)]
    fr += [B((0.078, 0.002, 0.004), (0, y0, 0), bk, rot=(0, 45 * s, 0)) for s in (-1, 1)]
    fr += [c.cylinder("p", 0.0028, 0.0010, (sx * 0.0385, y1, sz * 0.0385), cr, body, origin="bottom", segments=6)
           for sx in (-1, 1) for sz in (-1, 1)]
    frame = J("fan_frame", fr)
    frame.data.transform(Matrix.Translation(frame.location))  # Ursprung des Verbunds in die Lüftermitte
    c.place(frame, (0, FAN_Y, 0), (0, 0, TILT), body)

    # --- Lüfter (dreht): Nabe mit Aufkleberfläche, 7 gekrümmte Blätter
    fan = [c.cylinder("p", 0.0130, 0.012, (0, 0, 0), bk, body, segments=10),
           c.cylinder("p", 0.0095, 0.0008, (0, 0.0064, 0), au, body, segments=8)]
    radii, chord, t = (0.0115, 0.0240, 0.0365), (0.010, 0.017, 0.015), 0.0012
    for i in range(7):
        v = []
        for j, (r, ch) in enumerate(zip(radii, chord)):
            mid = math.radians(i * 360 / 7 + j * 14)          # Krümmung: Blatt eilt nach außen hin vor
            ha = ch / (2 * r)
            for da, y in ((ha, 0.0040 + t), (-ha, -0.0040 + t), (-ha, -0.0040), (ha, 0.0040)):
                v.append((r * math.cos(mid + da), y * (0.8 + 0.1 * j), -r * math.sin(mid + da)))
        f = [(0, 1, 2, 3), (11, 10, 9, 8)]
        for j in (0, 4):
            f += [(j + k, j + 4 + k, j + 4 + (k + 1) % 4, j + (k + 1) % 4) for k in range(4)]
        fan.append(c.mesh_from_pydata("p", v, f, bk, body))
    fan = c.place(J("fan", fan), (0, FAN_Y, 0), (0, 0, TILT), body)

    teile.defekt(body, scorch=[((0, FAN_Y + 0.0072, 0), "y", 0.012)], smoke=(0, 0.09, 0), smoke_size=0.018)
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
