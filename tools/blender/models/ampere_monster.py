import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Netzteil „Ampère-Monster“ (MODELLE.md 4.9): Hülle wie volt_o_mat_300 (passt in slot_psu), aber anthrazit,
rote Blitze an den Seiten, roter Lüfterring, Rückseite (-Z) modular mit Buchsen und nur einem gesteckten
Strang. Pivot Mitte Unterseite, +Z = Buchse und Schalter, kommt von +Y. Gilt für 800 und 1200 W."""
import math

import teile as t

NAME = "ampere_monster"
W, H, D = 0.150, 0.0835, 0.140
ZC = 0.0
ZF, ZB = ZC + D / 2, ZC - D / 2
FAN_R = 0.06


def build():
    root = c.root(NAME)
    body = c.parent(c.empty("body", size=0.05), root)
    an, bk, rot, chrom, gelb = (c.mat(n) for n in ("anthrazit", "plastik_schwarz", "rot", "chrom", "kaese"))
    c.box("housing", (W, H, D), (0, H / 2, ZC), an, body, bevel=0.003, bevel_segments=1)
    # Lüfter oben: roter Ring, Rotor (dreht), Gitter aus Speichen
    c.cylinder("fan_well", FAN_R, 0.001, (0, H + 0.0005, ZC), bk, body, segments=16)
    c.torus("fan_ring", FAN_R + 0.002, 0.0035, (0, H + 0.0015, ZC), rot, body, major_seg=16, minor_seg=4)
    hub = [c.cylinder("p", 0.018, 0.004, (0, 0, 0), bk, body, segments=8)]
    for i in range(9):
        a = i * 40
        hub.append(c.box("p", (0.04, 0.0012, 0.016), (0.034 * math.cos(math.radians(a)), 0, -0.034 * math.sin(math.radians(a))),
                         bk, body, rot=(20, a + 10, 0)))
    rotor = t.J("fan", hub)
    c.place(rotor, (0, H + 0.003, ZC), parent_obj=body)
    t.J("grille", [c.box("p", (2 * FAN_R, 0.002, 0.003), (0, H + 0.005, ZC), chrom, body, rot=(0, a, 0)) for a in (0, 45, 90, 135)] +
        [c.cylinder("p", 0.012, 0.003, (0, H + 0.005, ZC), rot, body, segments=8)])
    # Rote Blitze an beiden Seiten
    bolt = [(0.02, 0.076), (-0.015, 0.04), (0.0, 0.04), (-0.022, 0.006), (0.022, 0.05), (0.005, 0.05)]  # (z, y)
    for s in (-1, 1):
        t.prism(f"bolt_{'l' if s < 0 else 'r'}", [(s * (W / 2 + 0.0002), y, z * 1.4) for z, y in bolt], (s * 0.0008, 0, 0), rot, body)
    # +Z: C14-Buchse, roter Wippschalter, Wabengitter
    zf = ZF + 0.0005
    c.box("socket", (0.032, 0.024, 0.005), (-0.046, 0.032, zf + 0.002), bk, body, bevel=0.002)
    for i, (px, py) in enumerate(((-0.007, -0.002), (0, 0.003), (0.007, -0.002))):
        c.box(f"socket_pin_{i}", (0.002, 0.005, 0.003), (-0.046 + px, 0.032 + py, zf + 0.005), chrom, body)
    c.box("switch_base", (0.028, 0.036, 0.004), (-0.006, 0.04, zf + 0.001), bk, body)
    c.box("switch_lever", (0.02, 0.03, 0.01), (-0.006, 0.041, zf + 0.0035), rot, body, rot=(14, 0, 0), bevel=0.003)
    t.J("vents", [c.cylinder("p", 0.008, 0.002, (x, y, zf), bk, body, axis="z", segments=6)
                  for x in (0.028, 0.044, 0.06) for y in (0.022, 0.04, 0.058)])
    # -Z: modulare Buchsen (6 Stück), nur eine belegt: kurzer Strang mit Stecker hängt durch
    zb = ZB - 0.0005
    for i in range(6):
        col, row = i % 3, i // 3
        c.box(f"modular_{i}", (0.03, 0.012, 0.004), (-0.04 + col * 0.04, 0.025 + row * 0.03, zb - 0.002), bk, body)
        c.box(f"modular_{i}_pins", (0.024, 0.006, 0.001), (-0.04 + col * 0.04, 0.025 + row * 0.03, zb - 0.0045), gelb, body)
    c.box("plug", (0.03, 0.014, 0.012), (0.0, 0.025, zb - 0.01), bk, body)
    c.tube("cable", [(0, 0.025, zb - 0.016), (0.004, 0.02, zb - 0.04), (-0.02, 0.012, zb - 0.06), (-0.04, 0.018, zb - 0.07)],
           0.006, material=bk, parent_obj=body, segments=6, smooth_steps=2)
    c.box("cable_end", (0.024, 0.012, 0.016), (-0.048, 0.018, zb - 0.072), bk, body, rot=(0, 30, 0))
    c.empty("fx_smoke", (0, H + 0.006, 0), body, size=0.02)
    t.defekt(body, scorch=[((0.045, 0.066, ZF + 0.0008), "z", 0.012)], smoke=(0, 0.12, 0), smoke_size=0.025,
             caps=[((0.062, H, 0.056), 0.006)])
    c.bpy.context.view_layer.update()
    t.part_anims(body, tilt=(0, 0, 8))
    t.spin_loop(rotor, 0.3)


t.keep_pose_export()
c.run(build, NAME, "parts", size=(0.151, 0.103, 0.235), budget=1200)
