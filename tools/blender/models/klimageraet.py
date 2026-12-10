import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Mobiles Klimagerät (MODELLE.md 4.9, Strom & Wärme). Pivot Mitte unten, Front +Z.
Weißer Kasten auf Rollen, oben vorn eine Klappe (`flap`, flap_swing_loop) mit Kaltluft-Effektpunkt `fx_cold`,
Bedienfeld mit `led_power`. Hinten der Abluftschlauch (Ziehharmonika-Ringe) in einem Bogen nach oben; am Ende
klebt mit Gaffa ein Stück Karton (Fensterabdichtung Marke Eigenbau). Daneben ein Eimer unter dem Ablauf (`fx_drip`)."""
import math

import teile as t

NAME = "klimageraet"
W, H, D = 0.42, 0.72, 0.36


def build():
    root = c.root(NAME)
    weiss, grau, schwarz, karton, tape, blau, chrom = (c.mat(n) for n in (
        "haus_weiss", "blech_grau", "plastik_schwarz", "karton", "klebeband", "haus_blau", "chrom"))
    body = c.parent(c.empty("body", (0, 0.03, 0), root, size=0.1), root)
    c.box("housing", (W, H - 0.03, D), (0, (H - 0.03) / 2, 0), weiss, body, bevel=0.025, bevel_segments=3)
    # Rollen
    for i, (x, z) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        c.cylinder(f"wheel_{i}", 0.018, 0.016, (x * (W / 2 - 0.05), -0.012, z * (D / 2 - 0.05)), schwarz, body, axis="x", segments=8)
    # Front: Lüftungsgitter unten, Bedienfeld, Auslass oben mit Klappe
    zf = D / 2 + 0.001
    t.J("grille", [c.box("p", (W - 0.12, 0.008, 0.004), (0, 0.08 + i * 0.022, zf), grau, body) for i in range(8)], smooth=False)
    c.box("panel", (0.14, 0.06, 0.006), (0, 0.52, zf), blau, body)
    c.box("display", (0.05, 0.025, 0.002), (-0.03, 0.52, zf + 0.0035), c.mat_screen(), body)
    c.led("led_power", "power", 0.005, (0.04, 0.53, zf + 0.004), body)
    c.cylinder("knob", 0.012, 0.01, (0.04, 0.505, zf + 0.005), schwarz, body, axis="z", segments=8)
    c.box("outlet", (W - 0.08, 0.012, 0.18), (0, H - 0.03 + 0.001, 0.04), schwarz, body)
    flap = c.parent(c.empty("flap", (0, H - 0.03 + 0.004, 0.13), body, size=0.05), body)  # Scharnier vorn
    c.box("flap_blade", (W - 0.09, 0.006, 0.17), (0, 0.003, -0.085), weiss, flap)
    c.empty("fx_cold", (0, H + 0.05, 0.1), body, size=0.05)
    # Rückseite: Anschlussstutzen, Ablauf mit Eimer
    zb = -D / 2
    c.cylinder("hose_port", 0.07, 0.03, (0, 0.45, zb - 0.015), grau, body, axis="z", segments=14)
    c.cylinder("drain", 0.01, 0.03, (0.15, 0.06, zb - 0.015), schwarz, body, axis="z", segments=8)
    c.empty("fx_drip", (0.15, 0.04, zb - 0.04), body, size=0.02)
    c.cylinder("bucket", 0.075, 0.13, (0.17, 0, zb - 0.1), blau, root, origin="bottom", segments=12, radius_top=0.09)
    c.cylinder("bucket_water", 0.08, 0.003, (0.17, 0.09, zb - 0.1), c.mat("glas"), root, segments=12)
    c.tube("bucket_handle", [(0.08 * math.cos(math.radians(a)), 0.08 * math.sin(math.radians(a)), 0) for a in range(0, 181, 45)],
           0.003, (0.17, 0.12, zb - 0.1), chrom, root, segments=4, smooth_steps=1)
    # Abluftschlauch: Bogen nach hinten oben, Ringe als Ziehharmonika
    pts = [(0, 0.45 + 0.03, zb - 0.03), (0, 0.55, zb - 0.2), (-0.05, 0.85, zb - 0.32), (-0.08, 1.1, zb - 0.3)]
    c.tube("hose", pts, 0.06, material=grau, parent_obj=root, segments=8, smooth_steps=4)
    ribs = []
    for i in range(1, 10):  # Ringe auf der Bezier-Kurve durch die Stützpunkte, quer zur Tangente
        tt = i / 10
        b = ((1 - tt) ** 3, 3 * (1 - tt) ** 2 * tt, 3 * (1 - tt) * tt ** 2, tt ** 3)
        db = (-3 * (1 - tt) ** 2, 3 * (1 - tt) * (1 - 3 * tt), 3 * tt * (2 - 3 * tt), 3 * tt ** 2)
        p = [sum(w * q[k] for w, q in zip(b, pts)) for k in range(3)]
        d = [sum(w * q[k] for w, q in zip(db, pts)) for k in range(3)]
        ribs.append(c.cylinder("p", 0.067, 0.012, tuple(p), grau, root, rot=(math.degrees(math.atan2(d[2], d[1])), 0, 0),
                               segments=10))
    t.J("hose_ribs", ribs)
    # Karton-Stück am Schlauchende, mit Gaffa-Kreuz festgeklebt
    end = pts[-1]
    c.box("cardboard", (0.36, 0.26, 0.008), (end[0], end[1] + 0.05, end[2] - 0.02), karton, root, rot=(-8, 0, 3))
    c.box("tape_0", (0.24, 0.05, 0.004), (end[0], end[1] + 0.06, end[2] + 0.068 - 0.02), tape, root, rot=(-8, 0, 35))
    c.box("tape_1", (0.24, 0.05, 0.004), (end[0], end[1] + 0.06, end[2] + 0.068 - 0.02), tape, root, rot=(-8, 0, -30))
    c.bpy.context.view_layer.update()
    with c.Anim("flap_swing_loop", 3.0) as a:
        for tt, ang in ((0, 15), (1.5, 45), (3, 15)):
            a.key(flap, tt, rot=(-ang, 0, 0))
    with c.Anim("power_on", 0.6) as a:  # Rütteln beim Anlaufen des Kompressors
        for tt, x in ((0, 0), (0.1, 0.004), (0.2, -0.004), (0.3, 0.003), (0.4, -0.002), (0.6, 0)):
            a.key(body, tt, loc=(x, 0.03, 0))


t.keep_pose_export()
c.run(build, NAME, "props", size=(0.53, 1.29, 0.755), budget=2000)
