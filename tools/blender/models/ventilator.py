import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Standventilator (MODELLE.md 4.9, Strom & Wärme). Pivot Mitte unten, bläst nach +Z.
Runder Fuß, Teleskop-Stange mit Gaffa an der Klemmstelle, Kopf hängt 6° schief. `head` schwenkt (oscillate_loop),
`rotor` dreht (fan_spin_loop). `fx_wind` vor dem Gitter für Comic-Windlinien."""
import math

import teile as t

NAME = "ventilator"
NECK = 1.0      # Höhe des Kopf-Gelenks
R = 0.2         # Korb-Radius


def cage(head, chrom):
    """Drahtkorb: Ringe vorn/hinten, Speichen, Mittelplakette."""
    wires = []
    for z, r in ((0.075, R), (0.03, R + 0.008), (-0.02, R)):
        wires.append(c.torus("p", r, 0.003, (0, 0, z), chrom, head, major_seg=12, minor_seg=4, axis="z"))
    for i in range(8):
        a = math.radians(i * 45)
        x, y = math.cos(a), math.sin(a)
        wires.append(c.tube("p", [(0, 0, 0.11), (x * R * 0.6, y * R * 0.6, 0.1), (x * R, y * R, 0.075), (x * R, y * R, -0.02),
                                  (x * R * 0.5, y * R * 0.5, -0.05)], 0.0022, material=chrom, parent_obj=head,
                           segments=4, smooth_steps=1))
    return t.J("cage", wires)


def build():
    root = c.root(NAME)
    weiss, chrom, schwarz, blau, tape, beige = (c.mat(n) for n in (
        "haus_weiss", "chrom", "plastik_schwarz", "kabel_blau", "klebeband", "plastik_beige"))
    # Fuß, Stange (unten dick, oben dünn), Klemmring mit Gaffa
    c.cylinder("base", 0.17, 0.035, (0, 0, 0), beige, root, origin="bottom", segments=20, radius_top=0.15, bevel=0.008)
    for i, (x, z) in enumerate(((-0.06, 0.04), (0.05, -0.07))):
        c.cylinder(f"button_{i}", 0.012, 0.012, (x, 0.033, z), [schwarz, c.mat("rot")][i], root, origin="bottom", segments=8)
    c.cylinder("pole_low", 0.018, 0.55, (0, 0.03, 0), chrom, root, origin="bottom", segments=10)
    c.cylinder("pole_clamp", 0.024, 0.03, (0, 0.57, 0), schwarz, root, origin="bottom", segments=10)
    c.cylinder("pole_tape", 0.026, 0.045, (0, 0.565, 0), tape, root, origin="bottom", segments=10, rot=(4, 0, 0))
    c.cylinder("pole_high", 0.013, NECK - 0.6 + 0.02, (0, 0.6, 0), chrom, root, origin="bottom", segments=10, rot=(0, 0, 1.5))
    # Kopf: Gelenk + Motorgehäuse + Korb + Rotor; schief geneigt
    head = c.parent(c.empty("head", (0, NECK + 0.03, 0), root, size=0.1), root)
    head.rotation_quaternion = c.rot_g(-6, 0, 4)
    c.box("joint", (0.05, 0.05, 0.05), (0, 0, -0.07), schwarz, head)
    c.cylinder("motor", 0.07, 0.13, (0, 0.02, -0.12), beige, head, axis="z", segments=14, radius_top=0.055, bevel=0.01)
    c.cylinder("motor_knob", 0.012, 0.03, (0, 0.02, -0.2), schwarz, head, axis="z", segments=8)
    cage(head, chrom)
    c.cylinder("badge", 0.03, 0.006, (0, 0, 0.112), blau, head, axis="z", segments=12)
    blades = [c.cylinder("p", 0.035, 0.03, (0, 0, 0), weiss, head, segments=12)]
    for i in range(3):
        a = i * 120
        blades.append(c.sphere("p", 0.09, (0.1 * math.cos(math.radians(a)), 0, -0.1 * math.sin(math.radians(a))), blau, head,
                               rot=(0, a, 18), scale=(1, 0.08, 0.6), segments=10, rings=4))
    rotor = t.J("rotor", blades)
    c.place(rotor, (0, 0, 0.035), (90, 0, 0), head)  # Rotorachse = Kopf-Z
    # Kabel vom Fuß nach hinten auf den Boden
    c.tube("cable", [(0, 0.02, -0.15), (0.02, 0.005, -0.3), (0.1, 0.005, -0.4)], 0.004,
           material=schwarz, parent_obj=root, segments=4, smooth_steps=2)
    c.empty("fx_wind", (0, 0, 0.25), head, size=0.05)
    c.bpy.context.view_layer.update()
    with c.Anim("fan_spin_loop", 0.3) as a:
        for k in range(5):
            a.key(rotor, k * 0.075, rot=(90, 0, -90 * k), interp="LINEAR")  # Rz nach Rx = Spin um die Kopfachse
    with c.Anim("oscillate_loop", 4.0) as a:
        base = (-6, 0, 4)
        for tt, yaw in ((0, 0), (1, 30), (2, 0), (3, -30), (4, 0)):
            a.key(head, tt, rot=(base[0], yaw, base[2]))
    with c.Anim("wobble", 0.8) as a:  # beim Anstoßen: Kopf nickt nach
        for tt, p in ((0, 0), (0.15, -8), (0.35, 5), (0.55, -2), (0.8, 0)):
            a.key(head, tt, rot=(-6 + p, 0, 4))


t.keep_pose_export()
c.run(build, NAME, "props", size=(0.44, 1.25, 0.57), budget=2000)
