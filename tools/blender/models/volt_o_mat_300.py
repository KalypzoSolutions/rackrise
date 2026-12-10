import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import teile  # noqa: E402
import math

# Netzteil "Volt-O-Mat 300" (MODELLE.md 4.1 Nr. 6). Pivot Mitte Unterseite, +Z = Anschlussseite, Slot: kommt von +Y.
# Aufbau wie ein echtes ATX-Netzteil: Blechkasten mit gefasten Kanten, oben runder Luefterausschnitt mit
# Drahtgitter, hinten (+Z) Wabengitter, C14-Buchse, Kippschalter, 4 Schraubenloecher; innen (-Z) Kabelauslass
# mit Tuelle und drei gesleevten Straengen (24-Pin, 8-Pin, SATA).
W, H, D = 0.150, 0.0835, 0.132          # Blechkasten; Gitter/Schalter fuellen die Huelle 0,150 x 0,086 x 0,140
ZC = -0.004                             # Kasten-Mitte in Z (z -0.070 .. +0.062)
ZF = ZC + D / 2                         # Rueckblende (+Z)
FAN_R = 0.056


def prism(name, pts, vec, material, parent_obj, pos=(0, 0, 0), rot=(0, 0, 0)):
    """Geschlossener Koerper: ebenes Polygon pts (glTF) um vec extrudiert."""
    n = len(pts)
    verts = list(pts) + [tuple(p[i] + vec[i] for i in range(3)) for p in pts]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    return c.mesh_from_pydata(name, verts, faces, material, parent_obj, pos, rot)


def ring(name, r, w, h, seg, pos, material, parent_obj):
    """Flacher Drahtring (Rechteck-Querschnitt w x h) um die glTF-Y-Achse."""
    verts, faces = [], []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        for rr, y in ((r - w / 2, 0), (r + w / 2, 0), (r + w / 2, h), (r - w / 2, h)):
            verts.append((rr * math.cos(a), y, rr * math.sin(a)))
        j = (i + 1) % seg
        faces += [(4 * i + k, 4 * i + (k + 1) % 4, 4 * j + (k + 1) % 4, 4 * j + k) for k in range(4)]
    return c.mesh_from_pydata(name, verts, faces, material, parent_obj, pos, smooth=True)


def housing(body, grau, schwarz):
    """Gefaster Kasten mit rundem Luefterschacht (Boolean), Schachtwand schwarz."""
    o = c.box("housing", (W, H, D), (0, H / 2, ZC), grau, body, bevel=0.003, bevel_segments=1)
    cut = c.cylinder("cut", FAN_R, 0.03, (0, H, ZC), None, body, segments=16)
    m = o.modifiers.new("hole", "BOOLEAN")
    m.object, m.operation, m.solver = cut, "DIFFERENCE", "EXACT"
    c.bpy.context.view_layer.update()
    dg = c.bpy.context.evaluated_depsgraph_get()
    me = c.bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    o.modifiers.clear()
    old, o.data = o.data, me
    c.bpy.data.meshes.remove(old)
    c.bpy.data.objects.remove(cut)
    me.name = "housing"
    me.materials.append(schwarz)
    for p in me.polygons:  # nur die Schachtwand; Boden bleibt grau, damit der Luefter sich abhebt
        if abs(p.normal.z) < 0.5 and p.center.z > H - 0.016 and math.hypot(p.center.x, p.center.y + ZC) < FAN_R + 0.001:
            p.material_index = 1
    c.shade(o, True)
    return o


def fan_mesh(body):
    schwarz = c.mat("plastik_schwarz")
    parts = [c.cylinder("hub", 0.017, 0.009, (0, 0, 0), schwarz, None, segments=8)]
    for i in range(7):
        th = i * 360 / 7
        r = 0.033
        parts.append(c.box("blade", (0.036, 0.0015, 0.02), (r * math.cos(math.radians(th)), 0, -r * math.sin(math.radians(th))),
                           schwarz, None, rot=(22, th + 12, 0)))
    f = c.join("fan", parts)
    return c.place(f, (0, 0.0755, ZC), parent_obj=body)


def anim(body, fan):
    sq = lambda a, o: (o, a, o)  # Einsteckachse Y (von +Y)
    with c.Anim("install", 1.5) as a:
        a.key(body, 0.0, loc=(0, 0.12, 0), rot=(0, 0, 8), scale=(1, 1, 1))
        a.key(body, 0.3, loc=(0, 0.135, 0), rot=(0, 0, 10), scale=(1, 1, 1))
        a.key(body, 1.1, loc=(0, 0, 0), rot=(0, 0, 0), scale=sq(0.85, 1.08))
        a.key(body, 1.3, loc=(0, 0, 0), rot=(0, 0, 0), scale=sq(1.05, 0.98))
        a.rest(body, 1.5)
    with c.Anim("remove", 1.0) as a:
        a.rest(body, 0.0)
        a.key(body, 0.2, loc=(0, -0.006, 0), rot=(0, 0, 0), scale=sq(0.9, 1.05))
        a.key(body, 0.6, loc=(0, 0.17, 0), rot=(0, 0, -2), scale=sq(1.1, 0.95))
        a.key(body, 0.8, loc=(0, 0.145, 0), rot=(0, 0, 1), scale=(1, 1, 1))
        a.key(body, 1.0, loc=(0, 0.15, 0), rot=(0, 0, 0), scale=(1, 1, 1))
    with c.Anim("fan_spin_loop", 0.5) as a:
        for k in range(5):  # 4 Viertelschritte (Rotation <180 pro Key bleibt eindeutig)
            a.key(fan, k * 0.125, rot=(0, -90 * k, 0), interp="LINEAR")


def build():
    root = c.root("volt_o_mat_300")
    body = c.parent(c.empty("body", size=0.05), root)
    grau, schwarz, rot, gelb, chrom = (c.mat(n) for n in ("blech_grau", "plastik_schwarz", "rot", "kaese", "chrom"))
    housing(body, grau, schwarz)
    fan = fan_mesh(body)
    # Drahtgitter oben: drei Ringe, Kreuzstreben bis aufs Blech, Mittelkappe
    for nm, r, seg in (("outer", 0.047, 12), ("mid", 0.0355, 12), ("inner", 0.024, 8)):
        ring(f"grille_{nm}", r, 0.0035, 0.0025, seg, (0, H, ZC), chrom, body)
    c.box("grille_bar_x", (0.128, 0.0025, 0.004), (0, H + 0.00125, ZC), chrom, body, rot=(0, 45, 0))
    c.box("grille_bar_z", (0.004, 0.0025, 0.128), (0, H + 0.00125, ZC), chrom, body, rot=(0, 45, 0))
    c.cylinder("grille_cap", 0.012, 0.0025, (0, H + 0.00125, ZC), chrom, body, segments=8)
    # +Z-Blende: C14-Kaltgeraetebuchse (Trapez mit Vertiefung und 3 Stiften)
    sx, sy = -0.046, 0.03
    outer = [(-0.017, -0.013), (0.017, -0.013), (0.017, 0.006), (0.01, 0.013), (-0.01, 0.013), (-0.017, 0.006)]
    inner = [(x * 0.74, y * 0.7) for x, y in outer]
    z0, z1, zi = ZF - 0.002, ZF + 0.004, ZF - 0.001
    v = ([(sx + x, sy + y, z0) for x, y in outer] + [(sx + x, sy + y, z1) for x, y in outer]
         + [(sx + x, sy + y, z1) for x, y in inner] + [(sx + x, sy + y, zi) for x, y in inner])
    f = [tuple(range(5, -1, -1)), tuple(range(18, 24))]
    for i in range(6):
        j = (i + 1) % 6
        f += [(i, j, j + 6, i + 6), (i + 6, j + 6, j + 12, i + 12), (i + 12, j + 12, j + 18, i + 18)]
    c.mesh_from_pydata("socket", v, f, schwarz, body)
    for i, (px, py) in enumerate(((-0.007, -0.002), (0, 0.003), (0.007, -0.002))):
        c.box(f"socket_pin_{i}", (0.002, 0.005, 0.004), (sx + px, sy + py, ZF + 0.001), chrom, body)
    # Kippschalter (rot, bewusst etwas gross) in schwarzer Wippen-Fassung
    c.box("switch_base", (0.03, 0.04, 0.006), (-0.004, 0.034, ZF + 0.001), schwarz, body)
    c.box("switch_lever", (0.022, 0.034, 0.01), (-0.004, 0.035, ZF + 0.0015), rot, body, rot=(14, 0, 0), bevel=0.003)
    # Wabengitter (Andeutung) rechts + 4 Schraubenloecher in den Ecken
    n = 0
    for col, x in enumerate((0.026, 0.0405, 0.055)):
        for y in ((0.024, 0.042, 0.06) if col != 1 else (0.033, 0.051)):
            c.cylinder(f"vent_{n}", 0.0085, 0.002, (x, y, ZF), schwarz, body, axis="z", segments=6)
            n += 1
    for i, (x, y) in enumerate(((-0.067, 0.008), (0.067, 0.008), (-0.067, 0.0755), (0.067, 0.0755))):
        c.cylinder(f"screw_hole_{i}", 0.0038, 0.0012, (x, y, ZF), schwarz, body, axis="z", segments=6)
    # Warndreieck mit Blitz (+X-Seite)
    c.cylinder("warn_triangle", 0.03, 0.001, (W / 2 + 0.0005, 0.04, 0.0), gelb, body, axis="x", segments=3, rot=(90, 0, 0))
    bolt = [(0.054, 0.004), (0.04, -0.005), (0.043, 0.001), (0.03, -0.004), (0.042, 0.006), (0.039, 0.0)]
    prism("warn_bolt", [(W / 2 + 0.0005, y, z) for y, z in bolt], (0.001, 0, 0), schwarz, body)
    # -Z: Knickschutz-Tuelle, kurzes Buendel, dann 3 krumme gesleevte Straenge mit Steckern
    zb = ZC - D / 2
    ox, oy = 0.03, 0.045
    c.cylinder("cable_grommet", 0.02, 0.01, (ox, oy, zb - 0.005), schwarz, body, axis="z", segments=8, radius_top=0.016)
    strands = (  # name, radius, Punkte, Stecker (B, H, T), Aderfarbe
        ("atx24", 0.008, [(ox - 0.004, oy - 0.002, zb - 0.004), (-0.012, 0.05, zb - 0.045), (-0.04, 0.03, zb - 0.085), (-0.03, 0.03, zb - 0.118)],
         (0.05, 0.013, 0.018), gelb),
        ("eps8", 0.006, [(ox + 0.008, oy + 0.006, zb - 0.004), (0.058, 0.064, zb - 0.04), (0.04, 0.058, zb - 0.075), (0.052, 0.06, zb - 0.1)],
         (0.022, 0.013, 0.018), gelb),
        ("sata", 0.005, [(ox + 0.004, oy - 0.01, zb - 0.004), (0.04, 0.018, zb - 0.04), (0.012, 0.022, zb - 0.08), (0.03, 0.016, zb - 0.115)],
         (0.02, 0.006, 0.014), rot),
    )
    for nm, r, pts, (cw, ch, cd), ader in strands:
        c.tube(f"cable_{nm}", pts, r, (0, 0, 0), schwarz, body, segments=6, smooth_steps=1)
        ex, ey, ez = pts[-1]
        c.box(f"wires_{nm}", (cw * 0.8, ch * 0.6, 0.012), (ex, ey, ez - 0.004), ader, body)
        c.box(f"plug_{nm}", (cw, ch, cd), (ex, ey, ez - 0.01 - cd / 2), schwarz, body)
        if nm != "sata":  # Rastnase der Molex-Stecker
            c.box(f"latch_{nm}", (0.008, 0.003, cd * 0.8), (ex, ey + ch / 2 + 0.0015, ez - 0.01 - cd * 0.4), schwarz, body)
    teile.defekt(body, scorch=[((0.02, 0.06, ZF + 0.0008), "z", 0.012)], smoke=(0, 0.115, 0), smoke_size=0.025,
                 caps=[((0.062, H, 0.05), 0.006)])
    c.empty("fx_smoke", (0, 0.086, 0), body, size=0.02)
    c.bpy.context.view_layer.update()
    anim(body, fan)
    for o in c.bpy.data.objects:  # Check/Export sollen die Ruhelage sehen, nicht die NLA-Pose
        if o.animation_data:
            for t in o.animation_data.nla_tracks:
                t.mute = True
    c.bpy.context.view_layer.update()


_exp = c.export


def _export_keep_pose(name, cat):  # Exporter laesst Objekte in Sampling-Pose zurueck; fuer die Vorschau zuruecksetzen
    snap = {o: (o.location.copy(), o.rotation_quaternion.copy(), o.scale.copy()) for o in c.bpy.data.objects if o.rotation_mode == "QUATERNION"}
    r = _exp(name, cat)
    for o, (l, q, sc) in snap.items():
        o.location, o.rotation_quaternion, o.scale = l, q, sc
    c.bpy.context.view_layer.update()
    return r


c.export = _export_keep_pose
c.run(build, "volt_o_mat_300", "parts", size=(0.150, 0.103, 0.290), budget=1200)
