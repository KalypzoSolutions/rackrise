import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 25 player/fp_arms – Ego-Arme mit Rig (docs/MODELLE.md 4.5).

Ausnahme-Koordinaten: Pivot = Augpunkt, Blick nach -Z (glTF).
Alles wird für die RECHTE Seite gebaut/animiert ("Rechts-Raum") und für links an x=0 gespiegelt.
Rechnen in Blender-Koordinaten (c.G wandelt glTF um). Zusatz-Argumente nach `--`:
    --no-preview        kein Vorschaubild
    --shots <ordner>    Testbilder (Kontaktbögen) aus der Ego-Perspektive
"""
import json
import math
import struct

import bpy
from mathutils import Matrix, Quaternion, Vector

NAME = "fp_arms"
I = Quaternion()
ONE = (1.0, 1.0, 1.0)
Z4 = (0.0, 0.0, 0.0, 0.0)

# --- Ruhepose rechts (glTF-Meter) -------------------------------------------
S = c.G(0.26, -0.195, 0.04)     # Schulter (unsichtbar)
E = c.G(0.30, -0.54, 0.01)     # Ellbogen
W = c.G(0.19, -0.37, -0.32)    # Handgelenk
L1, L2 = (E - S).length, (W - E).length
UP_DIR, FORE_DIR = (E - S).normalized(), (W - E).normalized()
_d0 = (W - S).normalized()
POLE = (E - S) - _d0 * (E - S).dot(_d0)   # Ellbogen-Richtung; so gewählt, dass IK die Ruhepose exakt trifft


def frame(f, n):
    """3x3: kanonische Hand (Finger +Y_b, Handrücken +Z_b, Daumen -X_b) -> Welt. f = Fingerrichtung, n = Handflächen-Normale."""
    f = f.normalized()
    n = (n - f * n.dot(f)).normalized()
    t = f.cross(n)  # Daumenseite (rechte Hand)
    return Matrix((-t, f, -n)).transposed()


R_REST = frame(c.G(-0.25, 0.12, -1), c.G(-0.5, -0.85, 0))
HAND_M = Matrix.Translation(W) @ R_REST.to_4x4()
FORE_M = Matrix.Translation(W) @ frame(FORE_DIR, -R_REST.col[2]).to_4x4()
T_AXIS = -R_REST.col[0]  # Daumenseite = Beugeachse der Finger

# Finger kanonisch (glTF: Finger -Z, Handrücken +Y, Daumen -X; Ursprung Handgelenk)
#   name: (basis, richtung1, richtung2, radius, länge1, länge2)
def _dir(splay, deg):
    a = math.radians(deg)
    return Vector((splay, -math.sin(a), -math.cos(a))).normalized()


FINGERS = {
    "index": ((-0.037, 0.0, -0.118), _dir(-0.07, 10), _dir(-0.07, 26), 0.0185, 0.046, 0.040),
    "middle": ((0.0, 0.002, -0.122), _dir(0.0, 10), _dir(0.0, 26), 0.0195, 0.050, 0.043),
    "pinky": ((0.036, 0.0, -0.114), _dir(0.09, 12), _dir(0.09, 30), 0.0170, 0.040, 0.034),
    "thumb": ((-0.050, -0.008, -0.046), Vector((-0.72, -0.12, -0.68)).normalized(),
              Vector((-0.42, -0.15, -0.90)).normalized(), 0.0205, 0.044, 0.038),
}
THUMB_AXIS_CANON = FINGERS["thumb"][1].cross(Vector((0.35, -0.75, -0.55)).normalized()).normalized()
ORDER = ("thumb", "index", "middle", "pinky")


def finger_points(name):
    """Basis, Mittelgelenk, Spitze in Blender-Weltkoordinaten (Rechts-Raum, Ruhepose)."""
    base, d1, d2, r, l1, l2 = FINGERS[name]
    p0 = Vector(base)
    p1 = p0 + d1 * l1
    p2 = p1 + d2 * l2
    return [HAND_M @ c.G(*p) for p in (p0, p1, p2)]


def curl_axis(name):
    if name == "thumb":
        return R_REST @ c.G(*THUMB_AXIS_CANON)
    return T_AXIS


# --- Mesh -------------------------------------------------------------------
PIECES = []  # (obj, {knochen-basisname: gewicht oder liste}, seite)


def piece(o, bones, side="both", M=None):
    o.data.transform(o.matrix_basis)
    o.matrix_basis = Matrix.Identity(4)
    if M is not None:
        o.data.transform(M)
    PIECES.append((o, bones if isinstance(bones, dict) else {bones: 1.0}, side))
    return o


def ring_tube(name, centers, radii, material, segs=10):
    """Rohr aus Ringen um Blender-Punkte, Radius je Ring, Enden geschlossen."""
    verts, faces, prev_u, n = [], [], None, len(centers)
    for i, (p, r) in enumerate(zip(centers, radii)):
        tan = (centers[min(i + 1, n - 1)] - centers[max(i - 1, 0)]).normalized()
        u = tan.orthogonal() if prev_u is None else prev_u - tan * prev_u.dot(tan)
        u.normalize()
        v = tan.cross(u)
        prev_u = u
        for k in range(segs):
            a = 2 * math.pi * k / segs
            q = p + (u * math.cos(a) + v * math.sin(a)) * r
            verts.append((q.x, q.z, -q.y))  # zurück nach glTF für den Helfer
    for i in range(n - 1):
        for k in range(segs):
            a, b = i * segs + k, i * segs + (k + 1) % segs
            faces.append((a, b, b + segs, a + segs))
    faces.append(tuple(range(segs)))
    faces.append(tuple(range((n - 1) * segs, n * segs)))
    return c.mesh_from_pydata(name, verts, faces, material, smooth=True)


def build_meshes():
    haut, hoodie = c.mat("haut"), c.mat("hoodie")
    schwarz, tape = c.mat("plastik_schwarz"), c.mat("klebeband")

    # Ärmel: Schulter -> Ellbogen -> kurz vors Bündchen, baggy mit einer Falte
    end = W - FORE_DIR * 0.062
    ups = [(0.0, 0.058, 0.0), (0.3, 0.063, 0.0), (0.6, 0.064, 0.0), (0.85, 0.062, 0.25)]
    fos = [(0.12, 0.060, 0.8), (0.3, 0.057, 1), (0.5, 0.053, 1), (0.68, 0.056, 1), (0.86, 0.050, 1), (1.0, 0.043, 1)]
    cen = [S.lerp(E, t) for t, _, _ in ups] + [E + (POLE.normalized() * -0.012)] + [E.lerp(end, t) for t, _, _ in fos]
    rad = [r for _, r, _ in ups] + [0.061] + [r for _, r, _ in fos]
    wf = [w for _, _, w in ups] + [0.5] + [w for _, _, w in fos]
    segs = 12
    sleeve = ring_tube("sleeve", cen, rad, hoodie, segs)
    wv = [wf[i // segs] for i in range(len(sleeve.data.vertices))]
    piece(sleeve, {"forearm": wv, "upperarm": [1 - w for w in wv]})

    # Bündchen (dick, wulstig) und Unterarm-Stummel; kanonisch: Achse +Y_b zur Hand
    yb = lambda y: Vector((0, y, 0))
    piece(ring_tube("cuff", [yb(-0.094), yb(-0.088), yb(-0.066), yb(-0.046), yb(-0.040)],
                    [0.034, 0.050, 0.053, 0.050, 0.034], hoodie, 12), "forearm", M=FORE_M)
    piece(ring_tube("wrist", [yb(-0.08), yb(-0.02), yb(0.0)], [0.031, 0.031, 0.030], haut, 10), "forearm", M=FORE_M)
    piece(c.sphere("wrist_ball", 0.031, (0, 0, 0), haut, segments=10, rings=6), "forearm", M=FORE_M)

    # Digitaluhr (nur links), sitzt zwischen Bündchen und Hand
    piece(ring_tube("watch_band", [yb(-0.029), yb(-0.026), yb(-0.008), yb(-0.005)],
                    [0.030, 0.0365, 0.0365, 0.030], schwarz, 10), "forearm", "l", FORE_M)
    piece(c.box("watch_case", (0.046, 0.016, 0.042), (0, 0.037, 0.017), schwarz, bevel=0.005), "forearm", "l", FORE_M)
    piece(c.box("watch_display", (0.032, 0.003, 0.024), (0, 0.0455, 0.017), tape), "forearm", "l", FORE_M)
    piece(c.box("watch_button", (0.006, 0.006, 0.010), (0.025, 0.037, 0.010), tape), "forearm", "l", FORE_M)

    # Hand: Kissen-Handfläche + Daumenballen
    piece(c.box("palm", (0.112, 0.056, 0.130), (0, 0, -0.064), haut, bevel=0.025, bevel_segments=3), "hand", M=HAND_M)
    piece(c.sphere("thenar", 0.029, (-0.034, -0.010, -0.050), haut, scale=(1, 0.85, 1.2), segments=10, rings=6),
          "hand", M=HAND_M)

    # Finger: Würstchen aus Kugel-Gelenken und Rohren, starr an ihren Knochen
    for name in ORDER:
        r = FINGERS[name][3]
        p0, p1, p2 = finger_points(name)
        b1, b2 = f"{name}_01", f"{name}_02"
        for nm, p, rr, bone in ((f"{name}_k0", p0, r * 1.07, b1), (f"{name}_k1", p1, r * 1.06, b2),
                                (f"{name}_tip", p2, r * 1.04, b2)):
            o = c.sphere(nm, rr, (0, 0, 0), haut, segments=12, rings=6)
            o.location = p
            piece(o, bone)
        piece(ring_tube(f"{name}_s1", [p0, p1], [r, r], haut, 12), b1)
        piece(ring_tube(f"{name}_s2", [p1, p2], [r, r], haut, 12), b2)
        if name == "thumb":  # Pflaster (nur rechts)
            d = (p2 - p1).normalized()
            piece(ring_tube("bandage", [p1 + d * 0.006, p1 + d * 0.009, p1 + d * 0.027, p1 + d * 0.030],
                            [r * 0.9, r * 1.14, r * 1.14, r * 0.9], tape, 12), b2, "r")

    objs = []
    mirror = Matrix.Diagonal((-1, 1, 1, 1))
    for o, weights, side in PIECES:
        for sd in ("l", "r"):  # links zuerst: die Kopie darf keine _r-Gruppen erben
            if side not in ("both", sd):
                continue
            o2 = o
            if sd == "l":
                if side == "both":
                    o2 = o.copy()
                    o2.data = o.data.copy()
                    bpy.context.scene.collection.objects.link(o2)
                o2.data.transform(mirror)
                o2.data.flip_normals()
            idx = list(range(len(o2.data.vertices)))
            for base, w in weights.items():
                vg = o2.vertex_groups.new(name=f"{base}_{sd}")
                if isinstance(w, list):
                    for i, x in enumerate(w):
                        if x > 0:
                            vg.add([i], x, "REPLACE")
                else:
                    vg.add(idx, 1.0, "REPLACE")
            objs.append(o2)
    arms = c.join("arms", objs)
    c.shade(arms, True)
    return arms


# --- Rig --------------------------------------------------------------------
REST_Q = {}
rig = None


def build_rig(root):
    global rig
    arm = bpy.data.armatures.new("rig")
    rig = bpy.data.objects.new("rig", arm)
    bpy.context.scene.collection.objects.link(rig)
    c.parent(rig, root)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    back = R_REST.col[2].copy()  # Handrücken: Knochen-Z, damit Hand-Scale = (Breite, Länge, Dicke)
    for sd, sx in (("r", 1), ("l", -1)):
        m = lambda v: Vector((v.x * sx, v.y, v.z))

        def bone(name, head, tail, par=None, connect=False):
            b = arm.edit_bones.new(f"{name}_{sd}")
            b.head, b.tail = m(head), m(tail)
            b.align_roll(m(back))
            if par:
                b.parent = par
                b.use_connect = connect
            return b

        up = bone("upperarm", S, E)
        fo = bone("forearm", E, W, up, True)
        ha = bone("hand", W, W + R_REST.col[1] * 0.07, fo, True)
        for name in ORDER:
            p0, p1, p2 = finger_points(name)
            b1 = bone(f"{name}_01", p0, p1, ha)
            bone(f"{name}_02", p1, p2, b1, True)
    bpy.ops.object.mode_set(mode="OBJECT")
    for b in arm.bones:
        REST_Q[b.name] = b.matrix_local.to_quaternion()
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"

    # grip_r: vor der Handfläche; lokale glTF-+Y zur Daumenseite, +Z zum Handgelenk
    g = c.empty("grip_r", size=0.04)
    g.parent, g.parent_type, g.parent_bone = rig, "BONE", "hand_r"
    bpy.context.view_layer.update()
    f, t = R_REST.col[1], T_AXIS
    rot = Matrix((f.cross(t), f, t)).transposed()
    g.matrix_world = Matrix.Translation(HAND_M @ c.G(0, -0.062, -0.075)) @ rot.to_4x4()
    return rig


# --- Posen (Rechts-Raum) ----------------------------------------------------
def aim(f, n):
    """Hand-Drehung (Welt-Delta zur Ruhepose): Finger nach f, Handfläche schaut nach n (glTF)."""
    return (frame(c.G(*f), c.G(*n)) @ R_REST.inverted()).to_quaternion()


def eul(rx, ry, rz):
    """Zusatzdrehung in Grad um glTF-Achsen: rx+ Finger hoch, ry+ nach innen, rz- Daumen hoch."""
    return c.rot_g(rx, ry, rz)


def mir(q):
    return Quaternion((q.w, q.x, -q.y, -q.z))


def add(a, b):
    return tuple(x + y for x, y in zip(a, b))


_last_q = {}


def _set(name, d_parent, d_world, sd):
    if sd == "l":
        d_parent, d_world = mir(d_parent), mir(d_world)
    b = REST_Q[name]
    q = b.inverted() @ d_parent.inverted() @ d_world @ b
    if name in _last_q and q.dot(_last_q[name]) < 0:
        q.negate()
    _last_q[name] = q.copy()
    rig.pose.bones[name].rotation_quaternion = q


def apply_arm(sd, pos, d_hand, curl, scale):
    """Zwei-Knochen-IK aufs Handgelenk, Hand-Verdrehung als Twist auf den Unterarm, Finger beugen."""
    wt = W + c.G(*pos)
    s0 = S.copy()
    v = wt - s0
    reach = L1 + L2 - 1e-3
    if v.length > reach:  # Schulter ist nie im Bild: einfach nachziehen
        s0 = wt - v.normalized() * reach
        v = wt - s0
    d = v.length
    dv = v / d
    a = (L1 * L1 - L2 * L2 + d * d) / (2 * d)
    h = math.sqrt(max(L1 * L1 - a * a, 0.0))
    p = (POLE - dv * POLE.dot(dv)).normalized()
    el = s0 + dv * a + p * h
    d_up = UP_DIR.rotation_difference((el - s0).normalized())
    nf = (wt - el).normalized()
    d_fore = (d_up @ FORE_DIR).rotation_difference(nf) @ d_up
    q = d_hand @ d_fore.inverted()
    if q.w < 0:
        q.negate()
    tw = Vector((q.x, q.y, q.z)).dot(nf)
    ang = max(-1.75, min(1.75, 2 * math.atan2(tw, q.w)))
    d_fore = Quaternion(nf, ang) @ d_fore

    _set(f"upperarm_{sd}", I, d_up, sd)
    off = s0 - S
    if sd == "l":
        off.x = -off.x
    rig.pose.bones[f"upperarm_{sd}"].location = REST_Q[f"upperarm_{sd}"].inverted() @ off
    _set(f"forearm_{sd}", d_up, d_fore, sd)
    _set(f"hand_{sd}", d_fore, d_hand, sd)
    rig.pose.bones[f"hand_{sd}"].scale = scale
    for name, cv in zip(ORDER, curl):
        ax = curl_axis(name)
        k2 = 0.9 if name == "thumb" else 1.1
        _set(f"{name}_01_{sd}", I, Quaternion(ax, math.radians(cv)), sd)
        _set(f"{name}_02_{sd}", I, Quaternion(ax, math.radians(cv * k2)), sd)


def K(t, pos=None, rot=None, curl=None, scale=None, ease="s"):
    return dict(t=t, pos=pos, rot=rot, curl=curl, scale=scale, ease=ease)


EASE = {"s": lambda u: u * u * (3 - 2 * u), "lin": lambda u: u,
        "in": lambda u: u * u, "out": lambda u: 1 - (1 - u) ** 2}
DEFAULT = dict(pos=(0, 0, 0), rot=I, curl=Z4, scale=ONE)


def ev(keys, ch, t):
    ks = sorted((k for k in keys if k[ch] is not None), key=lambda k: k["t"])
    if not ks:
        return DEFAULT[ch]
    if t <= ks[0]["t"]:
        return ks[0][ch]
    for a, b in zip(ks, ks[1:]):
        if t <= b["t"]:
            u = EASE[b["ease"]]((t - a["t"]) / (b["t"] - a["t"]))
            if ch == "rot":
                return a[ch].slerp(b[ch], u)
            return tuple(x + (y - x) * u for x, y in zip(a[ch], b[ch]))
    return ks[-1][ch]


def R0(t=0.0):
    return K(t, (0, 0, 0), I, Z4, ONE)


def _anims():
    HOLD = aim((-0.15, 0.15, -1), (-1, -0.1, 0.1))      # Handfläche nach innen, Daumen oben
    HC = (35, 60, 62, 64)
    HP = (-0.06, 0.19, -0.16)
    PD = aim((-0.2, -0.1, -1), (-0.1, -1, 0))            # Handfläche nach unten
    TYPE = aim((-0.12, -0.14, -1), (0, -1, 0.1))
    TP = (-0.06, 0.13, -0.20)
    VISOR = aim((-1, 0.05, -0.1), (0, 0.15, -1))         # flach vor den Augen, Daumen unten
    VP = (-0.13, 0.42, 0.05)
    GROPE = aim((0.15, 0.25, -1), (0, -0.6, -1))         # tastend, Handfläche vor
    OPEN = (-20, -25, -25, -25)
    FIST = (45, 75, 75, 75)
    A = {}

    A["idle_loop"] = (3.0, [
        R0(), K(1.5, (0, 0.010, 0), eul(1.5, 0, 0)), K(3.0, (0, 0, 0), I),
        K(1.9, curl=Z4), K(2.0, curl=(0, -18, -8, 0), ease="out"), K(2.12, curl=(0, 10, 4, 0)), K(2.3, curl=Z4),
    ], [
        R0(), K(1.7, (0, 0.010, 0.002), eul(1.5, 0, 0)), K(3.0, (0, 0, 0), I),
    ])

    A["grab"] = (0.4, [
        R0(),
        K(0.08, (0.01, 0.025, 0.03), eul(8, 0, 0), OPEN, ease="out"),
        K(0.24, (-0.06, 0.05, -0.26), eul(-18, 5, 0), (-15, -20, -20, -20), ONE, ease="in"),
        K(0.29, (-0.06, 0.035, -0.275), None, FIST, (1.18, 0.82, 1.12), ease="out"),
        K(0.34, (-0.04, 0.03, -0.16), eul(-8, 2, 0), (30, 50, 50, 50), (0.94, 1.06, 0.96)),
        R0(0.4),
    ], [R0(), K(0.1, (0, 0.012, 0.01)), R0(0.4)])

    A["hold_loop"] = (1.0, [
        K(0, HP, HOLD, HC, ONE), K(0.5, add(HP, (0, 0.008, 0)), eul(0, 0, 2) @ HOLD), K(1.0, HP, HOLD),
    ], [R0(), K(0.6, (0, 0.004, 0)), R0(1.0)])

    A["insert"] = (1.5, [
        R0(),
        K(0.3, (-0.03, 0.15, -0.06), eul(12, 0, 0) @ PD, (30, 50, 50, 50), ease="out"),
        K(1.05, (-0.07, 0.07, -0.27), eul(-15, 0, 0) @ PD, None, ONE, ease="in"),
        K(1.1, (-0.07, 0.03, -0.28), eul(-22, 0, 0) @ PD, (30, 40, 40, 40), (1.14, 1.10, 0.78), ease="out"),
        K(1.2, (-0.07, 0.05, -0.28), None, (0, 5, 5, 5), (0.96, 0.97, 1.10)),
        K(1.32, (-0.05, 0.07, -0.18), eul(-5, 0, 0) @ PD, (-10, -15, -15, -15), ONE),
        R0(1.5),
    ], [R0(), K(0.3, (0.01, 0.02, 0.01)), K(1.1, (0, -0.012, 0)), R0(1.5)])

    A["pull"] = (1.0, [
        R0(),
        K(0.12, (-0.06, 0.05, -0.27), eul(-18, 0, 0) @ PD, OPEN, ease="out"),
        K(0.17, None, None, FIST, ONE),
        K(0.2, (-0.06, 0.02, -0.275), None, None, (1.15, 1.06, 0.80), ease="lin"),
        K(0.36, (-0.05, 0.11, -0.20), PD, None, (0.93, 0.95, 1.20), ease="in"),
        K(0.6, (-0.04, 0.24, -0.12), eul(16, 0, 0) @ PD, None, ONE, ease="out"),
        K(0.72, (-0.04, 0.195, -0.12), eul(7, 0, 0) @ PD),
        K(0.82, (-0.035, 0.21, -0.11), eul(10, 0, 0) @ PD, FIST),
        R0(1.0),
    ], [R0(), K(0.2, (0, -0.01, 0)), K(0.6, (0.01, 0.02, 0.01)), R0(1.0)])

    A["type_loop"] = (0.8, [
        K(0, TP, TYPE, None, ONE), K(0.2, add(TP, (0, 0.006, 0))), K(0.4, TP, TYPE, None, ONE),
        K(0.5, add(TP, (0.05, 0.075, 0.02)), eul(24, -8, 0) @ TYPE, ease="out"),
        K(0.6, add(TP, (0.05, -0.028, -0.01)), eul(-14, -8, 0) @ TYPE, None, (1.14, 1.08, 0.82), ease="in"),
        K(0.68, add(TP, (0.04, 0.012, 0)), eul(-4, -6, 0) @ TYPE, None, (0.97, 0.98, 1.08)),
        K(0.8, TP, TYPE, None, ONE),
        K(0, curl=(10, 20, 45, 20)), K(0.1, curl=(10, 50, 15, 30)), K(0.2, curl=(10, 15, 35, 55)),
        K(0.3, curl=(25, 45, 50, 20)), K(0.4, curl=(10, 20, 20, 45)), K(0.5, curl=(0, -12, -12, -12)),
        K(0.6, curl=(15, 30, 30, 30)), K(0.8, curl=(10, 20, 45, 20)),
    ], [
        K(0, TP, TYPE, None, ONE), K(0.2, add(TP, (0, -0.004, 0))), K(0.4, add(TP, (0, 0.006, 0)), TYPE),
        K(0.62, add(TP, (0, 0.014, 0)), eul(5, 0, 0) @ TYPE), K(0.8, TP, TYPE),
        K(0, curl=(10, 45, 20, 40)), K(0.1, curl=(10, 15, 50, 20)), K(0.2, curl=(25, 40, 15, 50)),
        K(0.3, curl=(10, 15, 45, 15)), K(0.4, curl=(10, 50, 20, 40)), K(0.5, curl=(10, 20, 45, 15)),
        K(0.62, curl=(5, 5, 5, 5)), K(0.7, curl=(10, 30, 30, 50)), K(0.8, curl=(10, 45, 20, 40)),
    ])

    SIP_P, SIP_R = (-0.12, 0.25, 0.06), eul(55, 0, 0) @ HOLD
    A["drink"] = (2.0, [
        R0(),
        K(0.15, (-0.02, -0.02, -0.02), HOLD, HC, ease="out"),
        K(0.7, (-0.11, 0.22, 0.03), HOLD),
        K(1.05, SIP_P, SIP_R),
        *[K(1.05 + (i + 1) / 24, add(SIP_P, (0.004 * s, 0.003 * -s, 0)), eul(0, 0, 3 * s) @ SIP_R, ease="lin")
          for i, s in enumerate((1, -1, 1, -1, 1, -1, 1, -1))],
        K(1.45, SIP_P, SIP_R),
        K(1.8, (-0.03, -0.015, -0.02), HOLD, HC),
        R0(2.0),
    ], [R0(), K(0.7, (0, 0.01, 0)), K(1.2, (0.01, 0.015, 0), eul(3, 0, 0)), R0(2.0)])

    FLAT = (-5, -10, -10, -10)
    A["shield_eyes"] = (3.0, [
        R0(),
        K(0.12, (0.03, 0.16, 0.04), eul(30, 0, -10), (-25, -30, -30, -30), ease="out"),
        K(0.3, (0.03, 0.12, 0.03), eul(22, 0, -10), OPEN),
        K(0.5, add(VP, (-0.035, 0.02, 0)), VISOR, FLAT, (0.92, 1.14, 1.0), ease="in"),
        K(0.6, VP, VISOR, FLAT, ONE),
        *[K(0.6 + (i + 1) / 12, add(VP, (0.003 * s, 0.004 * -s, 0)), eul(0, 0, 1.5 * s) @ VISOR, ease="lin")
          for i, s in enumerate([1, -1] * 11)],
        K(2.5, VP, VISOR, FLAT, ONE),
        R0(3.0),
    ], [
        R0(),
        K(0.12, (0.03, 0.15, 0.04), eul(30, 0, -10), (-25, -30, -30, -30), ease="out"),
        K(0.3, (0.03, 0.11, 0.03), eul(22, 0, -10), OPEN),
        K(0.7, (0.10, 0.06, -0.16), GROPE, (-10, -15, -15, -15)),
        K(1.0, (0.17, 0.04, -0.17), eul(0, -12, 0) @ GROPE, (0, 20, -10, 10)),
        K(1.4, (0.00, 0.07, -0.19), eul(0, 10, 0) @ GROPE, (-10, -15, 15, -10)),
        K(1.8, (0.19, 0.03, -0.16), eul(0, -15, 0) @ GROPE, (0, 15, -10, 20)),
        K(2.2, (0.04, 0.06, -0.18), eul(0, 8, 0) @ GROPE, (-10, -10, 10, -10)),
        K(2.5, (0.08, 0.05, -0.12), GROPE, Z4),
        R0(3.0),
    ])
    return A


ANIMS = _anims()


def pose_at(name, t):
    _, kr, kl = ANIMS[name]
    for sd, keys in (("r", kr), ("l", kl)):
        apply_arm(sd, ev(keys, "pos", t), ev(keys, "rot", t), ev(keys, "curl", t), ev(keys, "scale", t))


def reset_pose():
    _last_q.clear()
    for pb in rig.pose.bones:
        pb.location, pb.rotation_quaternion, pb.scale = (0, 0, 0), (1, 0, 0, 0), (1, 1, 1)


def _snapshot():
    return [(pb.location.copy(), pb.rotation_quaternion.copy(), pb.scale.copy()) for pb in rig.pose.bones]


def _same(a, b):
    return all((la - lb).length < 1e-5 and abs(qa.dot(qb)) > 1 - 1e-6 and (sa - sb).length < 1e-5
               for (la, qa, sa), (lb, qb, sb) in zip(a, b))


def bake(name):
    """Eine Action auf der Armature, jeder Frame gekeyt, dann in einen NLA-Track gleichen Namens."""
    sec = ANIMS[name][0]
    frames = round(sec * c.FPS)
    act = bpy.data.actions.new(name)
    rig.animation_data_create()
    rig.animation_data.action = act
    reset_pose()
    first = None
    for f in range(frames + 1):
        pose_at(name, f / frames * sec)
        first = first or _snapshot()
        for pb in rig.pose.bones:
            pb.keyframe_insert("rotation_quaternion", frame=f)
            if pb.name.startswith("upperarm"):
                pb.keyframe_insert("location", frame=f)
            if pb.name.startswith("hand"):
                pb.keyframe_insert("scale", frame=f)
    last = _snapshot()
    reset_pose()
    # Selbsttest: Loops schließen, Einmal-Animationen enden in Ruhelage (MODELLE.md 2.9)
    assert _same(first, last if name.endswith("_loop") else first), name
    if not name.endswith("_loop"):
        assert _same(last, _snapshot()), f"{name} endet nicht in Ruhelage"
    for fc in c.action_fcurves(act):
        for kp in fc.keyframe_points:
            kp.interpolation = "LINEAR"
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, 0, act).name = name
    rig.animation_data.action = None
    return frames


# --- Vorschau ---------------------------------------------------------------
def _setup_render():
    s = bpy.context.scene
    s.render.engine = "BLENDER_WORKBENCH"
    sh = s.display.shading
    sh.light, sh.color_type = "STUDIO", "MATERIAL"
    sh.show_object_outline = sh.show_cavity = True
    s.world = s.world or bpy.data.worlds.new("prev_world")
    s.world.color = (0.3, 0.3, 0.32)
    sh.background_type = "WORLD"
    s.render.film_transparent = False
    cam_data = bpy.data.cameras.new("prev_cam")
    cam_data.sensor_fit = "VERTICAL"
    cam_data.angle_y = math.radians(75)
    cam_data.clip_start = 0.02
    cam = bpy.data.objects.new("prev_cam", cam_data)
    s.collection.objects.link(cam)
    s.camera = cam
    return cam


def _shot(cam, path, view="ego", res=(640, 360)):
    s = bpy.context.scene
    if view == "ego":  # Kamera im Augpunkt, Blick -Z (glTF), 75° vertikal
        cam.location = (0, 0, 0)
        cam.rotation_euler = (math.radians(90), 0, 0)
        cam.data.angle_y = math.radians(75)
    else:  # von schräg vorn oben auf die Hände
        cam.location = c.G(*view[:3])
        cam.rotation_euler = (c.G(*(view[3:] or (0, -0.38, -0.30))) - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam.data.angle_y = math.radians(45)
    s.render.resolution_x, s.render.resolution_y = res
    s.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def _sheet(paths, cols, out):
    """Klebt gleich große PNGs zu einem Kontaktbogen."""
    import numpy as np
    tiles = []
    for p in paths:
        img = bpy.data.images.load(str(p))
        w, h = img.size
        tiles.append(np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4))
        bpy.data.images.remove(img)
    while len(tiles) % cols:
        tiles.append(np.zeros_like(tiles[0]))
    rows = [np.concatenate(tiles[i:i + cols], axis=1) for i in range(0, len(tiles), cols)]
    grid = np.concatenate(rows[::-1], axis=0)  # Blender-Pixel laufen von unten nach oben
    out_img = bpy.data.images.new("sheet", grid.shape[1], grid.shape[0], alpha=True)
    out_img.pixels = grid.ravel()
    out_img.filepath_raw, out_img.file_format = str(out), "PNG"
    out_img.save()
    bpy.data.images.remove(out_img)


def render_views(specs, out, cols, tmp):
    """specs: Liste (animation oder None, zeit, ansicht)."""
    cam = _setup_render()
    paths = []
    for i, (anim, t, view) in enumerate(specs):
        reset_pose()
        if anim:
            pose_at(anim, t)
        p = Path(tmp) / f"_fp_arms_{i}.png"
        _shot(cam, p, view)
        paths.append(p)
    reset_pose()
    _sheet(paths, cols, out)
    for p in paths:
        p.unlink()
    bpy.data.objects.remove(cam)
    print(f"[{NAME}] Bild: {out}")


# --- Prüfung der .glb -------------------------------------------------------
def verify(path, frames):
    data = Path(path).read_bytes()
    n, kind = struct.unpack_from("<I4s", data, 12)
    assert kind == b"JSON"
    g = json.loads(data[20:20 + n])
    nodes = g["nodes"]
    assert len(g["skins"]) == 1, "genau ein Skin erwartet"
    joints = sorted(nodes[j]["name"] for j in g["skins"][0]["joints"])
    assert joints == sorted(REST_Q), joints
    hand = next(nd for nd in nodes if nd["name"] == "hand_r")
    assert any(nodes[k]["name"] == "grip_r" for k in hand.get("children", [])), "grip_r hängt nicht an hand_r"
    assert [nodes[i]["name"] for i in g["scenes"][0]["nodes"]] == [NAME]
    anims = {a["name"]: a for a in g["animations"]}
    assert set(anims) == set(frames), set(anims) ^ set(frames)
    root_idx = next(i for i, nd in enumerate(nodes) if nd["name"] == NAME)
    for name, a in anims.items():
        dur = max(g["accessors"][s["input"]]["max"][0] for s in a["samplers"])
        assert abs(dur - frames[name] / c.FPS) < 1e-3, (name, dur)
        assert all(ch["target"]["node"] != root_idx for ch in a["channels"]), "Wurzel animiert"
        print(f"  anim {name}: {dur:.3f} s, {len(a['channels'])} Kanäle")
    print(f"[{NAME}] glb ok: {len(joints)} Joints, {len(anims)} Animationen, "
          f"Materialien {[m['name'] for m in g['materials']]}")


def main():
    c.reset_scene()
    root = c.root(NAME)
    build_rig(root)
    arms = build_meshes()
    c.parent(arms, rig)
    arms.modifiers.new("Armature", "ARMATURE").object = rig

    pose_at("idle_loop", 0.0)  # Selbsttest: IK trifft die Ruhepose exakt
    rest = _snapshot()
    reset_pose()
    assert _same(rest, _snapshot()), "IK-Ruhepose weicht ab"

    frames = {name: bake(name) for name in ANIMS}
    c.check(NAME, size=(0.70, 0.40, 0.65), budget=6000 * c.BUDGET_FACTOR)
    out = c.export(NAME, "player")
    verify(out, frames)

    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    side = (0.55, 0.05, 0.25)
    if "--no-preview" not in argv:
        c.PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
        render_views([(None, 0, (0.0, -0.12, -1.05, 0.0, -0.37, -0.30)), ("hold_loop", 0, "ego"), ("type_loop", 0.3, "ego"),
                      ("shield_eyes", 1.2, "ego")], c.PREVIEW_DIR / f"{NAME}.png", 2, c.PREVIEW_DIR)
    if "--shots" in argv:
        d = Path(argv[argv.index("--shots") + 1])
        d.mkdir(parents=True, exist_ok=True)
        render_views([(None, 0, "ego"), (None, 0, side), (None, 0, (0.05, -0.12, -0.72, 0.19, -0.36, -0.44)), (None, 0, (-0.19, -0.05, -0.2, -0.19, -0.36, -0.44)),
                      ("grab", 0.08, "ego"), ("grab", 0.29, "ego"), ("hold_loop", 0, "ego"), ("hold_loop", 0, side),
                      ("type_loop", 0.3, "ego")], d / "a.png", 3, d)
        render_views([("type_loop", 0.5, "ego"), ("type_loop", 0.6, "ego"), ("insert", 0.3, "ego"),
                      ("insert", 1.1, "ego"), ("pull", 0.2, "ego"), ("pull", 0.6, "ego"),
                      ("drink", 1.05, "ego"), ("shield_eyes", 0.12, "ego"), ("shield_eyes", 1.2, "ego")],
                     d / "b.png", 3, d)


main()
