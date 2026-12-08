import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import bpy


def build():
    root = c.root("office_chair")
    red, blk, tape, wood = c.mat("rot"), c.mat("plastik_schwarz"), c.mat("klebeband"), c.mat("holz_hell")
    base = c.empty("base", parent=root)

    # Fuenfstern-Fuss: eine Rolle fehlt (Holzklotz)
    c.cylinder("base_hub", 0.06, 0.1, (0, 0.11, 0), blk, base, segments=10)
    c.cylinder("gas_spring_cover", 0.045, 0.12, (0, 0.21, 0), blk, base, segments=10)
    R = 0.27
    for i in range(5):
        a = 72 * i
        d = (math.sin(math.radians(a)), 0, math.cos(math.radians(a)))
        c.box(f"base_arm_{i}", (0.055, 0.035, R), (d[0] * R / 2, 0.075, d[2] * R / 2), blk, base,
              rot=(0, a, 0), bevel=0.008)
        if i == 3:
            c.box("wood_block", (0.08, 0.06, 0.08), (d[0] * R, 0.03, d[2] * R), wood, base, rot=(0, a, 0), bevel=0.006)
        else:
            c.sphere(f"caster_{i}", 0.035, (d[0] * R, 0.035, d[2] * R), blk, base, segments=8, rings=6)

    # Sitz (dreht sich): Pivot auf Sitzhoehe-0.2
    SY = 0.28
    seat = c.empty("seat", (0, SY, 0), root)
    c.cylinder("gas_spring", 0.028, 0.16, (0, 0.2975 - SY, 0), blk, seat, segments=8)  # zu lang
    c.box("seat_plate", (0.26, 0.018, 0.26), (0, 0.384 - SY, 0.02), blk, seat)
    c.box("seat_cushion", (0.50, 0.09, 0.46), (0, 0.435 - SY, 0.02), red, seat, bevel=0.03, bevel_segments=2)
    top = 0.48 - SY + 0.001
    for k, s in enumerate((1, -1)):
        c.box(f"tape_{k}", (0.30, 0.004, 0.055), (0, top, 0.02), tape, seat, rot=(0, 40 * s, 0))
    c.box("backrest_stem", (0.07, 0.30, 0.04), (0, 0.53 - SY, -0.205), blk, seat, rot=(-8, 0, 0), bevel=0.01)
    c.box("backrest", (0.46, 0.40, 0.07), (0, 0.80 - SY, -0.235), red, seat, rot=(-8, 0, 0), bevel=0.03, bevel_segments=2)
    bpy.context.view_layer.update()

    with c.Anim("spin", 1.0) as a:
        for t, y in ((0, 0), (0.15, -20), (0.4, 120), (0.6, 240), (0.8, 340), (0.9, 375), (1.0, 360)):
            a.key(seat, t, loc=(0, SY, 0), rot=(0, y, 0))
    with c.Anim("sag", 0.6) as a:
        for t, dy, s in ((0, 0, (1, 1, 1)), (0.12, -0.04, (1.06, 0.92, 1.06)), (0.3, -0.016, (1.02, 0.97, 1.02)),
                         (0.45, 0.004, (1, 1.01, 1)), (0.6, 0, (1, 1, 1))):
            a.key(seat, t, loc=(0, SY + dy, 0), rot=(0, 0, 0), scale=s)


c.run(build, "office_chair", "furniture", size=(0.60, 1.00, 0.60), budget=2500)
