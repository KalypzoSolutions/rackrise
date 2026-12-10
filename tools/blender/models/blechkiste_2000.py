import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import teile  # noqa: E402
"""Nr. 1 · parts/blechkiste_2000 – offenes Gehäuse (MODELLE.md 3.2, 4.1).

Die Helfer hier (Schale, Rückwand, Front, Füße, Lüfter, Passprüfung) nutzen auch
server_blechkiste_2000.py und schnellwechsler_hs4.py per Import.
"""
import math

import bmesh
import bpy
from mathutils import Vector

TILT = (-0.8, 0.6)     # Grad um X/Z: Ecke vorne rechts (Bierdeckel) steht am höchsten, zusammen 1,0° schief
FLOOR = 0.008          # Unterkante Bodenblech = Fußhöhe
ZI, ZC = 0.215, 0.218  # Blechkorpus vorn: Innenfläche / Außenfläche (Platten reichen bis 0,2135)
ZB, ZF = 0.221, 0.230  # Kunststoffblende: Rückseite / Vorderfläche am Rand (dazwischen 3 mm Schattenfuge)
CH = 0.005             # Fase der Blende
FEET = [(-0.085, -0.2), (0.085, -0.2), (-0.085, 0.2)]
STACK = (0.064, 0.208)   # Bierdeckel-Stapel statt Fuß vorne rechts
DENT = (-0.05, 0.325)  # Tritt-Beule links neben dem Power-Knopf, unter den Laufwerksschächten
# Hüllmaße der Einbauteile (B, H, T) für die Passprüfung
PARTS = {"board": (0.305, 0.035, 0.244), "psu": (0.150, 0.086, 0.140), "disk": (0.102, 0.026, 0.147)}
# Aussparungen Rückwand (x0, y0, x1, y1): Netzteil, I/O-Blende, Erweiterungsslot (y≈0,11), Lüfter
BACK_HOLES = [(0.02, 0.34, 0.095, 0.48), (0.052, 0.19, 0.096, 0.315),
              (-0.012, 0.096, 0.094, 0.124), (-0.082, 0.213, -0.008, 0.287)]
FAN_POS = (-0.045, 0.25, -0.221)
BOARD_HOLES = [(bx, bz) for bx in (-0.140, 0.0, 0.140) for bz in (-0.112, 0.112)]  # Montagelöcher (Board-x, Board-z)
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


def slab(name, size, pos, material, parent_obj, rot=(0, 0, 0), back=(0, 0, -1)):
    """Aufgesetztes Detail: Quader ohne die Fläche Richtung `back` (steckt im Untergrund, spart 2 Dreiecke)."""
    o = c.box(name, size, material=material)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    d = c.G(*back)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.dot(d) > 0.9], context="FACES")
    bm.to_mesh(o.data)
    bm.free()
    return c.place(o, pos, rot, parent_obj)


def ring(name, r_out, r_in, depth, pos, material, parent_obj, seg=12, square=False, rot=(0, 0, 0), closed=True):
    """Lochscheibe um die lokale glTF-Z-Achse. square=True: außen quadratisch (halbe Kante r_out).
    closed=False: ohne die Fläche bei lokal +Z (liegt auf dem Untergrund auf)."""
    verts, faces = [], []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        co, si = math.cos(a), math.sin(a)
        ro = r_out / max(abs(co), abs(si)) if square else r_out
        verts += [(ro * co, ro * si, z) for z in (-depth / 2, depth / 2)] +                  [(r_in * co, r_in * si, z) for z in (-depth / 2, depth / 2)]
    for i in range(seg):
        p, q = 4 * i, 4 * ((i + 1) % seg)
        faces += [(p, q, q + 2, p + 2), (p, q, q + 1, p + 1), (p + 2, q + 2, q + 3, p + 3)]
        if closed:
            faces.append((p + 1, q + 1, q + 3, p + 3))
    return c.mesh_from_pydata(name, verts, faces, material, parent_obj, pos, rot, smooth=True)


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


def front_z(x, y, bulge=0.008, dent=0.014):
    """z der Blenden-Vorderfläche an (x, y): in der Höhe leicht bauchig, dazu die Tritt-Beule."""
    w = (y - FLOOR) / (0.5 - FLOOR)
    r = min(math.hypot(x - DENT[0], y - DENT[1]) / 0.05, 1)
    return ZF + bulge * (1 - (2 * w - 1) ** 4) - dent * 0.5 * (1 + math.cos(math.pi * r))


def on_front(x, y, dz=0.0, rz=0.0):
    """(pos, rot) für ein Detail, das an (x, y) plan auf der bauchigen Blende sitzt."""
    slope = (front_z(x, y + 0.005) - front_z(x, y - 0.005)) / 0.01
    return (x, y, front_z(x, y) + dz), (math.degrees(math.atan(slope)), 0, rz)


def front_slab(name, w, h, proud, x, y, material, body, rz=0.0):
    """Flaches Blenden-Detail, `proud` über der Fläche, 2 mm eingelassen (deckt die Wölbung ab)."""
    pos, rot = on_front(x, y, (proud - 0.002) / 2, rz)
    return slab(name, (w, h, proud + 0.002), pos, material, body, rot)


def front_panel(material, parent_obj, nx=8, ny=14):
    """Kunststoff-Frontblende: geschlossener Körper ab ZB, umlaufende Fase, Bauch und Beule."""
    xs = [-0.11] + [-0.11 + CH + (0.22 - 2 * CH) * i / nx for i in range(nx + 1)] + [0.11]
    ys = [FLOOR] + [FLOOR + CH + (0.5 - FLOOR - 2 * CH) * j / ny for j in range(ny + 1)] + [0.5]
    nx, ny = nx + 2, ny + 2
    rim = lambda i, j: i in (0, nx) or j in (0, ny)
    verts = [(x, y, front_z(x, y) - CH * rim(i, j)) for j, y in enumerate(ys) for i, x in enumerate(xs)]
    g = lambda i, j: j * (nx + 1) + i
    faces = [(g(i, j), g(i + 1, j), g(i + 1, j + 1), g(i, j + 1)) for i in range(nx) for j in range(ny)]
    n = len(verts)
    verts += [(-0.11, FLOOR, ZB), (0.11, FLOOR, ZB), (0.11, 0.5, ZB), (-0.11, 0.5, ZB)]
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


def front_details(body, leds=("power", "disk"), seg=14, rows=5, cols=(-0.06, -0.03, 0.0, 0.03, 0.06)):
    """Midi-Tower-Front: zwei 5,25"-Schächte, großer Power-Knopf, Reset, LEDs, USB/Audio,
    unten ein Schlitzgitter, dessen Reihen schief grinsen."""
    schw, grau, blau = c.mat("plastik_schwarz"), c.mat("blech_grau"), c.mat("blech_blau")
    fs = lambda *a, **k: front_slab(*a, body, **k)

    def knob(name, r, depth, x, y, material, n, dz=0.0):
        pos, rot = on_front(x, y, dz)
        return c.cylinder(name, r, depth, pos, material, body, rot=rot, axis="z", segments=n)

    bx, by = 0.05, 0.335
    parts = [
        knob("ring", 0.025, 0.006, bx, by, schw, seg), knob("knob", 0.02, 0.012, bx, by, grau, seg, 0.001),
        knob("reset", 0.006, 0.008, 0.09, by, schw, 6),
        # Schächte: oben ein Laufwerk (Schublade, Auswurftaste), darunter eine Blindblende
        fs("bay_recess", 0.158, 0.092, 0.0005, 0, 0.44, schw),
        fs("drive", 0.15, 0.04, 0.003, 0, 0.4615, grau), fs("drive_tray", 0.124, 0.005, 0.004, 0, 0.47, schw),
        fs("drive_button", 0.014, 0.006, 0.004, 0.055, 0.4505, schw),
        fs("bay_cover", 0.15, 0.04, 0.003, 0, 0.4185, blau),
        # Anschlussfeld: 2 USB, 2 Klinke
        fs("io_plate", 0.076, 0.018, 0.001, 0.055, 0.258, grau),
        *[fs("usb", 0.014, 0.006, 0.002, x, 0.258, schw) for x in (0.028, 0.048)],
        *[knob("audio", 0.004, 0.006, x, 0.258, schw, 6) for x in (0.068, 0.082)],
    ]
    for r in range(rows):
        for x in cols:
            u = x - 0.008  # Scheitel leicht neben der Mitte: das Grinsen bleibt schief
            parts.append(fs("vent", 0.022, 0.008, 0.0008, x, 0.058 + 0.026 * r + 3.5 * u * u, schw,
                            rz=math.degrees(math.atan(7 * u))))
    J("front_details", parts)
    glows = {}
    x0 = bx - 0.012 * (len(leds) - 1)
    for i, kind in enumerate(leds):
        x, y = x0 + 0.024 * i, 0.293
        _, glows[kind] = c.led(f"led_{kind}", kind, 0.007, (x, y, front_z(x, y) + 0.001), body, depth=0.006)
    return glows


def fan(body, pos=FAN_POS, seg=12, ring_z=-0.2355, ring_depth=0.011, plate=None, square=True, depth=0.014, lean=False):
    """Lüfter `fan_0` (dreht um Z) mit viel zu großer Nabe. Fest: `fan_frame` = Blech mit rundem
    Ausschnitt (im quadratischen Rückwand-Loch) und Drahtgitter davor."""
    schw, grau = c.mat("plastik_schwarz"), c.mat("blech_grau")
    px, py, pz = pos
    parts = [c.cylinder("fan_0", 0.018, depth, pos, schw, body, axis="z", segments=seg)]
    if not lean:
        parts.append(c.cylinder("cap", 0.012, 0.003, (px, py, pz - depth / 2 - 0.0005), grau, body, axis="z", segments=seg))
    for i in range(5):
        a = math.radians(i * 72)
        parts.append(c.box("blade", (0.022, 0.016, 0.002), (px + math.cos(a) * 0.027, py + math.sin(a) * 0.027, pz),
                           schw, body, rot=(28, 0, i * 72)))
    f = J("fan_0", parts)
    gz = ring_z - ring_depth / 2 - 0.0005
    J("fan_frame", [
        ring("fan_frame", 0.04 if square else 0.042, 0.035, ring_depth, (px, py, ring_z), plate or schw, body,
             seg=16 if square else seg, square=square, closed=not lean),
        None if lean else ring("guard_ring", 0.022, 0.018, 0.002, (px, py, gz), grau, body, seg=seg, closed=False),
        *[c.box("guard_bar", (0.076, 0.004, 0.002), (px, py, gz), grau, body, rot=(0, 0, a)) for a in (45, 135)],
    ])
    return f


def tray_interior(body, material):
    """Mainboard-Träger: 6 Abstandshalter exakt an den Montagelöchern (Board liegt bei x = 0,094 auf),
    Kabeldurchlässe mit Gummitüllen, Netzteil-Auflage mit Anschlagkante."""
    schw = c.mat("plastik_schwarz")
    parts = []
    for bx, bz in BOARD_HOLES:
        p = (0.170 + bx, -0.108 + bz)  # Board-x -> Gehäuse +Y, Board-z -> Gehäuse +Z (slot_board)
        parts.append(c.cylinder("standoff", 0.007, 0.006, (0.097, *p), material, body, axis="x", segments=6))
    # Tüllen vor der Board-Vorderkante und über dem Plattenkäfig (frei von Board, Netzteil-Kabel, Platten)
    parts += [ring("grommet", 0.017, 0.009, 0.003, (0.0985, y, z), schw, body, seg=8, rot=(0, 90, 0), closed=False)
              for y, z in ((0.095, 0.038), (0.235, 0.038), (0.30, 0.14))]
    parts.append(c.box("psu_shelf", (0.088, 0.006, 0.145), (0.056, 0.3295, -0.1575), material, body))
    parts.append(c.box("psu_lip", (0.004, 0.02, 0.145), (0.012, 0.3365, -0.1575), material, body))
    return parts


def jacks(body, z=-0.24):
    """Buchsen hinten als Empties (Zusammenbau Regel 13): Stecker kommen hier an, lokale +Z zeigt nach hinten aus dem Gehäuse."""
    c.empty("port_power", (0.06, 0.375, z - 0.004), body, fwd=(0, 0, -1), size=0.02)
    c.empty("port_network", (0.074, 0.285, z - 0.003), body, fwd=(0, 0, -1), size=0.02)


def back_details(body, material, z=-0.24, closed=False):
    """Rückseite: 7 Slotblenden (Teilung 22 mm; offen bleibt der Platz der Netzwerkkarte frei),
    Rahmen am I/O-Ausschnitt, 4 Schrauben am Netzteil-Ausschnitt.
    closed=True (fertiger Server, sparsam): alle 7 Blenden ohne Schlitze, I/O-Blende statt Rahmen, keine Schrauben."""
    schw, grau = c.mat("plastik_schwarz"), c.mat("blech_grau")
    sb = lambda name, w, h, proud, x, y, m: slab(name, (w, h, proud + 0.001), (x, y, z - proud / 2 + 0.0005),
                                                 m, body, back=(0, 0, 1))
    parts = []
    for k in range(-3, 4):
        y = 0.110 + 0.022 * k
        if not closed and k in (0, -3):
            # Eigene Knoten: das Spiel blendet die Blende aus, hinter der das NIC-Blech sitzt (Standard-Boards k=0, Doppelsockel k=-3)
            sb("slot_cover_mid" if k == 0 else "slot_cover_low", 0.104, 0.015, 0.002, 0.041, y, material)
            continue
        parts.append(sb("slot_cover", 0.104, 0.015, 0.002, 0.041, y, material))
        if not closed:
            parts.append(sb("slot_vent", 0.06, 0.004, 0.0025, 0.03, y, schw))
    if closed:
        return parts + [sb("io_shield", 0.044, 0.125, 0.001, 0.074, 0.2525, grau),
                        sb("io_port", 0.022, 0.05, 0.002, 0.074, 0.285, schw)]
    parts += [sb("io_frame", 0.005, 0.135, 0.002, x, 0.2525, grau) for x in (0.0495, 0.0975)]
    parts += [sb("io_frame", 0.043, 0.005, 0.002, 0.0735, y, grau) for y in (0.1875, 0.3175)]
    return parts + [c.cylinder("psu_screw", 0.004, 0.004, (x, y, z - 0.001), grau, body, axis="z", segments=6)
                    for x in (0.012, 0.0975) for y in (0.352, 0.468)]


def folds(body, material, zi=ZI):
    """Umlaufender Falz an der offenen Seite -X (hier liegt das Seitenteil an)."""
    return [*[c.box("fold", (0.003, 0.012, zi + 0.23), (-0.0985, y, (zi - 0.23) / 2), material, body) for y in (0.022, 0.484)],
            *[c.box("fold", (0.003, 0.45, 0.012), (-0.0985, 0.253, z), material, body) for z in (-0.224, zi - 0.006)]]


def side_details(body, sx, z_back=-0.24, screws=True):
    """Seitenteil (sx = -1 links, +1 rechts): Griffmulde hinten, 2 Rändelschrauben an der Rückkante."""
    schw, grau = c.mat("plastik_schwarz"), c.mat("blech_grau")
    return [slab("grip", (0.0025, 0.11, 0.016), (sx * 0.11025, 0.25, z_back + 0.03), schw, body, back=(-sx, 0, 0)),
            *[c.cylinder("thumbscrew", 0.007, 0.005, (sx * 0.105, y, z_back - 0.0015), grau, body, axis="z", segments=6)
              for y in (0.09, 0.41) if screws]]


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


def cage_parts(body, grau, bay_ys):
    """Laufwerkskäfig vorne: Böden zwischen/um die stehenden Platten, Führungsschienen, 2 Stege."""
    ys = sorted(bay_ys)
    shelves = [ys[0] - 0.0555] + [(a + b) / 2 for a, b in zip(ys, ys[1:])] + [ys[-1] + 0.0555]
    cage = [c.box("cage_shelf", (0.034, 0.004, 0.153), (0.083, y, 0.1385), grau, body) for y in shelves]
    cage += [c.box("cage_rail", (0.003, 0.012, 0.153), (0.0675, y + s * 0.0545, 0.1385), grau, body)
             for y in ys for s in (-1, 1)]
    h = shelves[-1] - shelves[0]
    cage += [c.box("cage_post", (0.003, h, 0.012), (0.0645, (shelves[0] + shelves[-1]) / 2, z), grau, body) for z in (0.075, 0.2)]
    return cage


def build(name="blechkiste_2000", outer="blech_blau", bay_ys=(0.080, 0.210), side_tape=True, extra=None):
    """Blechkiste 2000; mit anderen Werten auch Kellerkasten Mini und Blechkiste 3000 (MODELLE.md 4.10).
    extra(body) baut den Gag der Variante."""
    blau, grau, schw = c.mat(outer), c.mat("blech_grau"), c.mat("plastik_schwarz")
    root = c.root(name)
    body, lift, R = make_body(root)

    # Blechkorpus: außen blau, Innenflächen grau, offene Seite -X mit umlaufendem Falz. Davor die Kunststoffblende.
    h, d, zc = 0.5 - FLOOR, ZC + 0.24, (ZC - 0.24) / 2
    back = paint(holed_panel("back", (-0.10, 0.016, 0.10, 0.49), -0.24, -0.23, BACK_HOLES, blau, body), (0, 0, 1), grau)
    J("shell", [
        paint(c.box("wall_r", (0.01, h, d), (0.105, FLOOR + h / 2, zc), blau, body), (-1, 0, 0), grau),
        paint(c.box("top", (0.20, 0.01, d), (0, 0.495, zc), blau, body), (0, -1, 0), grau),
        paint(c.box("bottom", (0.20, 0.008, d), (0, FLOOR + 0.004, zc), blau, body), (0, 1, 0), grau),
        back,
        paint(c.box("front_plate", (0.20, 0.474, ZC - ZI), (0, 0.253, (ZC + ZI) / 2), blau, body), (0, 0, -1), grau),
        c.box("front_gap", (0.212, h - 0.008, ZB - ZC), (0, FLOOR + h / 2, (ZB + ZC) / 2), schw, body),
        front_panel(blau, body),
        *folds(body, grau),
        *back_details(body, grau),
        *side_details(body, 1),
    ])

    # Innenleben: Träger, Netzteil-Auflage, Laufwerkskäfig vorne unten: Böden mit Führungsschienen, 2 Stege
    J("interior", tray_interior(body, grau) + cage_parts(body, grau, bay_ys))

    # Seitenteil -X, mit Lüftungsschlitzen und Gaffa-Tape über die Oberkante
    tape, phi = c.mat("klebeband"), 10
    s, co, ez = math.sin(math.radians(phi)), math.cos(math.radians(phi)), 0.09
    J("side_panel", [
        paint(c.box("side_panel", (0.01, h, d), (-0.105, FLOOR + h / 2, zc), blau, body), (1, 0, 0), grau),
        *[slab("slit", (0.002, 0.008, 0.11), (-0.1103, 0.11 + 0.02 * i, -0.04), schw, body, back=(1, 0, 0)) for i in range(4)],
        *side_details(body, -1),
        *([] if not side_tape else [c.box("tape_side", (0.0015, 0.09, 0.05), (-0.1108, 0.5 - 0.045 * co, ez - 0.045 * s), tape, body, rot=(phi, 0, 0)),
        c.box("tape_top", (0.075, 0.0015, 0.05), (-0.105 + 0.0375 * co, 0.5008, ez + 0.0375 * s), tape, body, rot=(0, -phi, 0))]),
    ])

    feet(body, lift, R, seg=8)
    glows = front_details(body)
    fan_0 = fan(body, plate=blau)

    sl = slots(body) + [(c.empty(f"bay_{i}", (0.100, y, 0.140), body, up=(-1, 0, 0), fwd=(0, 0, -1)), "disk")
                        for i, y in enumerate(bay_ys)]
    c.empty("fx_top", (0, 0.50, 0), body)
    check_fit(sl, (-0.10, 0.016, -0.23), (0.10, 0.49, ZI))

    anim_spin(fan_0)
    anim_blink([glows["disk"]])
    with c.Anim("wobble", 0.6) as a:
        for t, rz in [(0, 0), (0.1, 3), (0.25, -3), (0.4, 1.5), (0.5, -0.7), (0.6, 0)]:
            body_key(a, body, lift, t, drz=rz)
    teile.defekt(body, scorch=[((0.05, 0.5015, 0.17), "y", 0.025)], smoke=(-0.045, 0.27, -0.29), smoke_size=0.035)
    if extra:
        extra(body)
    rest_frame()


if __name__ == "__main__":
    c.run(build, "blechkiste_2000", "parts", size=(0.22, 0.50, 0.48), budget=3000)
