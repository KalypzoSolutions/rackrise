import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math

# Netzteil "Volt-O-Mat 300" (MODELLE.md 4.1 Nr. 6). Pivot Mitte Unterseite, +Z = Anschlussseite, Slot: kommt von +Y.
W, H, D = 0.150, 0.086, 0.140


def fan_mesh(body):
    parts = [c.cylinder("hub", 0.014, 0.008, (0, 0, 0), c.mat("plastik_schwarz"), None, segments=8)]
    for i in range(7):
        th = i * 360 / 7
        r = 0.026
        parts.append(c.box("blade", (0.03, 0.0015, 0.014), (r * math.cos(math.radians(th)), 0, -r * math.sin(math.radians(th))),
                           c.mat("plastik_schwarz"), None, rot=(20, th, 0)))
    f = c.join("fan", parts)
    return c.place(f, (0, 0.078, 0), parent_obj=body)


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
    # Kasten (Boden + Waende), oben Rahmen mit Loch fuer Luefter
    c.box("housing", (W, 0.074, 0.125), (0, 0.037, -0.0075), grau, body)
    for i, (sx, sz, px, pz) in enumerate(((W, 0.025, 0, 0.0425), (W, 0.025, 0, -0.0575), (0.025, 0.075, 0.0625, -0.0075), (0.025, 0.075, -0.0625, -0.0075))):
        c.box(f"frame_{i}", (sx, 0.008, sz), (px, 0.078, pz), grau, body)
    # Gitter: Ringe + Kreuz (chrom)
    c.torus("grille_outer", 0.046, 0.0028, (0, 0.0825, 0), chrom, body, major_seg=14, minor_seg=4)
    c.torus("grille_inner", 0.024, 0.0028, (0, 0.0825, 0), chrom, body, major_seg=12, minor_seg=4)
    c.box("grille_bar_x", (0.092, 0.005, 0.005), (0, 0.0825, 0), chrom, body)
    c.box("grille_bar_z", (0.005, 0.005, 0.092), (0, 0.0825, 0), chrom, body)
    fan = fan_mesh(body)
    # +Z: Kaltgeraetebuchse + zu grosser roter Kippschalter
    c.box("socket", (0.046, 0.034, 0.012), (-0.038, 0.037, 0.058), schwarz, body)
    c.box("socket_hole", (0.03, 0.018, 0.004), (-0.038, 0.037, 0.063), c.mat("chrom"), body)
    c.box("switch_base", (0.036, 0.036, 0.01), (0.036, 0.037, 0.056), schwarz, body)
    c.box("switch_lever", (0.026, 0.05, 0.012), (0.036, 0.04, 0.063), rot, body, rot=(22, 0, 0), bevel=0.004)
    # Warndreieck mit Blitz (+X-Seite)
    tri = c.cylinder("warn_triangle", 0.03, 0.002, (W / 2 + 0.001, 0.04, 0.0), gelb, body, axis="x", segments=3, rot=(0, 0, 0))
    tri.rotation_mode = "QUATERNION"
    for i, (py, pz, rx) in enumerate(((0.047, 0.004, 25), (0.034, -0.004, 25))):
        c.box(f"bolt_{i}", (0.002, 0.016, 0.005), (W / 2 + 0.0025, py, pz), schwarz, body, rot=(rx, 0, 0))
    # Kabelstrang -Z, krumm, endet im Knoten
    pts = [(0, 0.04, -0.065), (0.018, 0.045, -0.095), (-0.022, 0.032, -0.125), (0.02, 0.038, -0.15), (-0.008, 0.032, -0.17), (0.004, 0.03, -0.18)]
    c.tube("cable", pts, 0.012, (0, 0, 0), schwarz, body, segments=6)
    c.sphere("cable_knot", 0.022, (0.004, 0.032, -0.178), schwarz, body, scale=(1, 0.9, 1.2), segments=8, rings=6)
    c.torus("cable_loop", 0.014, 0.007, (0.006, 0.03, -0.204), schwarz, body, major_seg=8, minor_seg=4)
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
c.run(build, "volt_o_mat_300", "parts", size=(0.150, 0.086, 0.290), budget=1200)
