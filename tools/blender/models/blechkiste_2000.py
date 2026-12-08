import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 1 · parts/blechkiste_2000 – offenes Gehäuse (MODELLE.md 3.2, 4.1).

Die Helfer hier (Schale, Rückwand, Front, Füße, Lüfter, Passprüfung) nutzen auch
server_blechkiste_2000.py und schnellwechsler_hs4.py per Import.
"""
import math

import bpy
from mathutils import Vector

TILT = (-0.8, 0.6)     # Grad um X/Z: Ecke vorne rechts (Bierdeckel) steht am höchsten, zusammen 1,0° schief
FLOOR = 0.008          # Unterkante Bodenblech = Fußhöhe
ZF, ZI = 0.228, 0.215  # Front: Rand außen / Innenfläche
FEET = [(-0.085, -0.2), (0.085, -0.2), (-0.085, 0.2)]
STACK = (0.064, 0.208)   # Bierdeckel-Stapel statt Fuß vorne rechts
DENT = (-0.05, 0.41)   # Beule oben links
# Hüllmaße der Einbauteile (B, H, T) für die Passprüfung
PARTS = {"board": (0.305, 0.035, 0.244), "psu": (0.150, 0.086, 0.140), "disk": (0.102, 0.026, 0.147)}
# Aussparungen Rückwand (x0, y0, x1, y1): Netzteil, I/O-Blende, Erweiterungsslot (y≈0,11), Lüfter
BACK_HOLES = [(0.02, 0.34, 0.095, 0.48), (0.052, 0.19, 0.096, 0.315),
              (-0.012, 0.096, 0.094, 0.124), (-0.082, 0.213, -0.008, 0.287)]
FAN_POS = (-0.045, 0.25, -0.221)
BLINK = [0, 1, 1, 0, 0, 1, 1, 1, 0, 0, 0, 0]  # je Frame, unregelmäßig


def J(name, objs):
    """c.join mit frischen Weltmatrizen und danach Auto-Smooth für das Ganze."""
    bpy.context.view_layer.update()
    o = c.join(name, objs)
    c.shade(o, True)
    return o


def paint(obj, dir_g, material):
    """Flächen, deren Normale nach dir_g (glTF) zeigt, bekommen ein zweites Material (Innenblech)."""
    me = obj.data
    me.materials.append(material)
    d = c.G(*dir_g)
    for p in me.polygons:
        if p.normal.dot(d) > 0.9:
            p.material_index = len(me.materials) - 1
    return obj


def holed_panel(name, rect, z0, z1, holes, material, parent_obj):
    """Wasserdichte Platte in der XY-Ebene (Dicke z0..z1) mit rechteckigen Löchern."""
    x0, y0, x1, y1 = rect
    xs = sorted({x0, x1, *(h[0] for h in holes), *(h[2] for h in holes)})
    ys = sorted({y0, y1, *(h[1] for h in holes), *(h[3] for h in holes)})
    nx, ny = len(xs) - 1, len(ys) - 1

    def solid(i, j):
        if not (0 <= i < nx and 0 <= j < ny):
            return False
        cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
        return not any(h[0] < cx < h[2] and h[1] < cy < h[3] for h in holes)

    verts, index, faces = [], {}, []

    def v(i, j, k):
        if (i, j, k) not in index:
            index[i, j, k] = len(verts)
            verts.append((xs[i], ys[j], (z0, z1)[k]))
        return index[i, j, k]

    for i in range(nx):
        for j in range(ny):
            if not solid(i, j):
                continue
            for k in (0, 1):
                faces.append((v(i, j, k), v(i + 1, j, k), v(i + 1, j + 1, k), v(i, j + 1, k)))
            for (di, dj), (a, b) in {(-1, 0): ((i, j), (i, j + 1)), (1, 0): ((i + 1, j), (i + 1, j + 1)),
                                     (0, -1): ((i, j), (i + 1, j)), (0, 1): ((i, j + 1), (i + 1, j + 1))}.items():
                if not solid(i + di, j + dj):
                    faces.append((v(*a, 0), v(*b, 0), v(*b, 1), v(*a, 1)))
    return c.mesh_from_pydata(name, verts, faces, material, parent_obj)


def front_z(x, y, bulge=0.011, dent=0.014):
    """z der bauchigen Front an (x, y), inklusive Tritt-Beule."""
    u, w = (x + 0.11) / 0.22, (y - FLOOR) / (0.5 - FLOOR)
    z = ZF + bulge * (1 - (2 * u - 1) ** 2) * (1 - (2 * w - 1) ** 4)
    r = min(math.hypot(x - DENT[0], y - DENT[1]) / 0.05, 1)
    return z - dent * 0.5 * (1 + math.cos(math.pi * r))


def front_panel(material, parent_obj, nx=12, ny=18, solid=True):
    """Bauchige Front mit Beule. solid=True: geschlossener Körper mit Innenfläche bei ZI."""
    xs = [-0.11 + 0.22 * i / nx for i in range(nx + 1)]
    ys = [FLOOR + (0.5 - FLOOR) * j / ny for j in range(ny + 1)]
    verts = [(x, y, front_z(x, y)) for y in ys for x in xs]
    g = lambda i, j: j * (nx + 1) + i
    faces = [(g(i, j), g(i + 1, j), g(i + 1, j + 1), g(i, j + 1)) for i in range(nx) for j in range(ny)]
    if solid:
        n = len(verts)
        verts += [(-0.11, FLOOR, ZI), (0.11, FLOOR, ZI), (0.11, 0.5, ZI), (-0.11, 0.5, ZI)]
        faces += [(n, n + 1, n + 2, n + 3),
                  (*[g(i, 0) for i in range(nx + 1)], n + 1, n),
                  (*[g(i, ny) for i in range(nx + 1)], n + 2, n + 3),
                  (*[g(0, j) for j in range(ny + 1)], n + 3, n),
                  (*[g(nx, j) for j in range(ny + 1)], n + 2, n + 1)]
    return c.mesh_from_pydata("front", verts, faces, material, parent_obj, smooth=True)


def make_body(root, tilt=TILT):
    """Kind-Node `body`, schief gestellt. Gibt (body, lift, R) zurück; R = Blender-Rotationsmatrix."""
    q = c.rot_g(tilt[0], 0, tilt[1])
    R = q.to_matrix()
    lift = -min((R @ c.G(x, 0, z)).z for x, z in FEET + [STACK])
    body = c.empty("body", (0, lift, 0), root)
    body.rotation_quaternion = q
    return body, lift, R


def feet(body, lift, R, tilt=TILT, seg=10):
    """Drei Füße bis zum (schiefen) Boden plus waagerechter Bierdeckel-Stapel."""
    height = lambda x, z: (R @ c.G(x, FLOOR, z)).z + lift  # Höhe der Bodenblech-Unterkante über Grund
    out = []
    for x, z in FEET:
        h = height(x, z)
        out.append(c.cylinder("foot", 0.014, h, (x, FLOOR - h, z), c.mat("plastik_schwarz"), body,
                              segments=seg, origin="bottom"))
    h, n = height(*STACK), 5
    w = R @ c.G(STACK[0], FLOOR, STACK[1])
    jitter = [(0, 0), (0.004, -0.003), (-0.003, 0.004), (0.004, 0.003), (-0.002, -0.004)]
    for k, (jx, jz) in enumerate(jitter):
        l = R.inverted() @ (Vector((w.x + jx, w.y - jz, (k + 0.5) * h / n)) - Vector((0, 0, lift)))
        out.append(c.cylinder("coaster", 0.038, h / n * 0.8, (l.x, l.z, -l.y), c.mat("karton"), body,
                              rot=(-tilt[0], 0, -tilt[1]), segments=seg + 2))
    return J("feet", out)


def front_details(body, leds=("power", "disk"), seg=14):
    """Riesiger Power-Knopf, LEDs darunter, schiefes Grinsen aus drei Lüftungsschlitzen."""
    schw, grau = c.mat("plastik_schwarz"), c.mat("blech_grau")
    bx, by = 0.045, 0.40
    bz = front_z(bx, by)
    parts = [c.cylinder("ring", 0.025, 0.006, (bx, by, bz), schw, body, axis="z", segments=seg),
             c.cylinder("knob", 0.02, 0.012, (bx, by, bz + 0.001), grau, body, axis="z", segments=seg)]
    for (x, y, rz, w) in [(-0.062, 0.17, -30, 0.06), (0.0, 0.13, 5, 0.066), (0.064, 0.185, 38, 0.06)]:
        parts.append(c.box("vent", (w, 0.017, 0.006), (x, y, front_z(x, y)), schw, body, rot=(0, 0, rz)))
    J("front_details", parts)
    glows = {}
    x0 = bx - 0.012 * (len(leds) - 1)
    for i, kind in enumerate(leds):
        x, y = x0 + 0.024 * i, 0.358
        _, glows[kind] = c.led(f"led_{kind}", kind, 0.007, (x, y, front_z(x, y) + 0.001), body, depth=0.006)
    return glows


def fan(body, pos=FAN_POS, seg=12, ring_z=-0.24):
    """Lüfter `fan_0` (dreht um Z) mit viel zu großer Nabe, dazu fester Ring `fan_frame`."""
    schw = c.mat("plastik_schwarz")
    px, py, pz = pos
    parts = [c.cylinder("fan_0", 0.018, 0.014, pos, schw, body, axis="z", segments=seg),
             c.cylinder("cap", 0.012, 0.003, (px, py, pz - 0.0075), c.mat("blech_grau"), body, axis="z", segments=seg)]
    for i in range(5):
        a = math.radians(i * 72)
        parts.append(c.box("blade", (0.022, 0.016, 0.002), (px + math.cos(a) * 0.027, py + math.sin(a) * 0.027, pz),
                           schw, body, rot=(28, 0, i * 72)))
    f = J("fan_0", parts)
    c.torus("fan_frame", 0.04, 0.004, (px, py, ring_z), schw, body, major_seg=12, minor_seg=4, axis="z")
    return f


def tray_interior(body, material):
    """6 dicke Abstandshalter (Board liegt bei x = 0,094 auf) und Netzteil-Auflage."""
    parts = [c.cylinder("standoff", 0.007, 0.006, (0.097, 0.170 + bx, -0.108 + bz), material, body,
                        axis="x", segments=6) for bx in (-0.135, 0, 0.135) for bz in (-0.105, 0.105)]
    parts.append(c.box("psu_shelf", (0.088, 0.006, 0.145), (0.056, 0.3295, -0.1575), material, body))
    parts.append(c.box("psu_lip", (0.004, 0.02, 0.145), (0.012, 0.3365, -0.1575), material, body))
    return parts


def slots(body):
    """Slots nach 3.2 (für Blechkiste und HS4 gleich)."""
    return [(c.empty("slot_board", (0.094, 0.170, -0.108), body, up=(-1, 0, 0), fwd=(0, 0, 1)), "board"),
            (c.empty("slot_psu", (0.100, 0.410, -0.160), body, up=(-1, 0, 0), fwd=(0, 0, -1)), "psu")]


def part_aabb(slot, kind):
    """Hülle eines Teils am Slot in body-Koordinaten (glTF): (min, max)."""
    w, h, d = PARTS[kind]
    pts = [slot.matrix_basis @ c.G(sx * w / 2, y, sz * d / 2) for sx in (-1, 1) for y in (0, h) for sz in (-1, 1)]
    g = [(p.x, p.z, -p.y) for p in pts]
    return [min(p[i] for p in g) for i in range(3)], [max(p[i] for p in g) for i in range(3)]


def check_fit(slot_list, lo, hi, eps=1e-4):
    """Selbsttest: Teile überschneiden sich nicht und liegen im Innenraum lo..hi."""
    boxes = [(s.name, *part_aabb(s, kind)) for s, kind in slot_list]
    for n, mn, mx in boxes:
        assert all(mn[i] >= lo[i] - eps and mx[i] <= hi[i] + eps for i in range(3)), f"{n} ragt heraus: {mn} {mx}"
    for a in range(len(boxes)):
        for b in range(a + 1, len(boxes)):
            (na, amn, amx), (nb, bmn, bmx) = boxes[a], boxes[b]
            assert any(amx[i] <= bmn[i] + eps or bmx[i] <= amn[i] + eps for i in range(3)), f"{na} schneidet {nb}"
    print(f"[fit] {len(boxes)} Teile passen: {[b[0] for b in boxes]}")


def anim_spin(obj, name="fan_spin_loop", seconds=0.5):
    with c.Anim(name, seconds) as a:
        for i in range(5):
            a.key(obj, seconds * i / 4, rot=(0, 0, 90 * i), interp="LINEAR")


def anim_blink(glows, name="led_disk_blink_loop", offsets=None):
    """0,5 s, je Frame an/aus; mehrere LEDs versetzt."""
    with c.Anim(name, 0.5) as a:
        for g, off in zip(glows, offsets or [0] * len(glows)):
            for f in range(13):
                a.key(g, f / c.FPS, scale=(BLINK[(f + off) % 12],) * 3, interp="CONSTANT")


def body_key(a, body, lift, t, dy=0.0, drx=0.0, drz=0.0, scale=(1, 1, 1), tilt=TILT, half_w=0.11):
    """Key für `body` relativ zur schiefen Ruhelage; Kippen um Z dreht um die Bodenkante."""
    dy += half_w * abs(math.sin(math.radians(drz)))
    a.key(body, t, loc=(0, lift + dy, 0), rot=(tilt[0] + drx, 0, tilt[1] + drz), scale=scale)


def rest_frame():
    """Frame 0 = Ruhelage: sonst wertet die NLA Frame 1 der Animationen aus und c.check misst schief."""
    bpy.context.scene.frame_set(0)
    bpy.context.view_layer.update()


def build():
    blau, grau, schw = c.mat("blech_blau"), c.mat("blech_grau"), c.mat("plastik_schwarz")
    root = c.root("blechkiste_2000")
    body, lift, R = make_body(root)

    # Schale: außen blau, Innenflächen grau. Offene Seite -X.
    h = 0.5 - FLOOR
    back = paint(holed_panel("back", (-0.10, 0.016, 0.10, 0.49), -0.24, -0.23, BACK_HOLES, blau, body), (0, 0, 1), grau)
    J("shell", [
        paint(c.box("wall_r", (0.01, h, ZF + 0.24), (0.105, FLOOR + h / 2, (ZF - 0.24) / 2), blau, body), (-1, 0, 0), grau),
        paint(c.box("top", (0.20, 0.01, ZF + 0.24), (0, 0.495, (ZF - 0.24) / 2), blau, body), (0, -1, 0), grau),
        paint(c.box("bottom", (0.20, 0.008, ZF + 0.24), (0, FLOOR + 0.004, (ZF - 0.24) / 2), blau, body), (0, 1, 0), grau),
        back,
        paint(front_panel(blau, body), (0, 0, -1), grau),
        *[c.cylinder("screw", 0.006, 0.002, (0.111, y, -0.222), grau, body, axis="x", segments=8) for y in (0.1, 0.4)],
    ])

    # Innenleben: Abstandshalter, Netzteil-Auflage, Plattenkäfig vorne unten an der Trägerwand
    cage = [c.box("cage_shelf", (0.034, 0.004, 0.153), (0.083, y, 0.1385), grau, body) for y in (0.0245, 0.145, 0.2655)]
    cage += [c.box("cage_post", (0.004, 0.245, 0.014), (0.068, 0.145, z), grau, body) for z in (0.075, 0.2)]
    J("interior", tray_interior(body, grau) + cage)

    # Seitenteil -X, mit Lüftungsschlitzen und Gaffa-Tape über die Oberkante
    tape, phi = c.mat("klebeband"), 10
    s, co, ez = math.sin(math.radians(phi)), math.cos(math.radians(phi)), 0.09
    J("side_panel", [
        paint(c.box("side_panel", (0.01, h, ZI + 0.24), (-0.105, FLOOR + h / 2, (ZI - 0.24) / 2), blau, body), (1, 0, 0), grau),
        *[c.box("slit", (0.002, 0.008, 0.11), (-0.1103, 0.11 + 0.02 * i, -0.06), schw, body) for i in range(4)],
        c.box("tape_side", (0.0015, 0.09, 0.05), (-0.1108, 0.5 - 0.045 * co, ez - 0.045 * s), tape, body, rot=(phi, 0, 0)),
        c.box("tape_top", (0.075, 0.0015, 0.05), (-0.105 + 0.0375 * co, 0.5008, ez + 0.0375 * s), tape, body, rot=(0, -phi, 0)),
    ])

    feet(body, lift, R)
    glows = front_details(body)
    fan_0 = fan(body)

    sl = slots(body) + [(c.empty(f"bay_{i}", (0.100, y, 0.140), body, up=(-1, 0, 0), fwd=(0, 0, -1)), "disk")
                        for i, y in enumerate((0.080, 0.210))]
    c.empty("fx_top", (0, 0.50, 0), body)
    check_fit(sl, (-0.10, 0.016, -0.23), (0.10, 0.49, ZI))

    anim_spin(fan_0)
    anim_blink([glows["disk"]])
    with c.Anim("wobble", 0.6) as a:
        for t, rz in [(0, 0), (0.1, 3), (0.25, -3), (0.4, 1.5), (0.5, -0.7), (0.6, 0)]:
            body_key(a, body, lift, t, drz=rz)
    rest_frame()


if __name__ == "__main__":
    c.run(build, "blechkiste_2000", "parts", size=(0.22, 0.50, 0.48), budget=3000)
