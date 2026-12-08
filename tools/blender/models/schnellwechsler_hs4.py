import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 26 · parts/schnellwechsler_hs4 – Hot-Swap-Gehäuse, gerade und ordentlich (MODELLE.md 4.6)."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import blechkiste_2000 as bk

BAY_Y = (0.02, 0.055, 0.09, 0.125)
BAY_Z = 0.1665
ZF, ZD = bk.ZF, 0.24  # Frontblech innen / außen (Platten reichen bis ZD, Klappen sitzen davor)


def build():
    blau, grau, schw, rot = c.mat("blech_blau"), c.mat("blech_grau"), c.mat("plastik_schwarz"), c.mat("rot")
    root = c.root("schnellwechsler_hs4")
    body = c.empty("body", (0, 0, 0), root)

    h, d, zc = 0.5 - bk.FLOOR, ZF + 0.24, (ZF - 0.24) / 2
    stripe = lambda x: c.box("stripe", (0.0015, 0.03, 0.44), (x, 0.44, -0.006), blau, body)
    bk.J("shell", [
        c.box("wall_r", (0.01, h, d), (0.105, bk.FLOOR + h / 2, zc), grau, body),
        c.box("top", (0.20, 0.01, d), (0, 0.495, zc), grau, body),
        c.box("bottom", (0.20, 0.008, d), (0, bk.FLOOR + 0.004, zc), grau, body),
        bk.holed_panel("back", (-0.10, 0.016, 0.10, 0.49), -0.24, -0.23, bk.BACK_HOLES, grau, body),
        bk.holed_panel("front", (-0.11, bk.FLOOR, 0.11, 0.5), ZF, ZD, [(-0.056, 0.017, 0.056, 0.157)], grau, body),
        stripe(0.1108),
        c.box("band", (0.22, 0.035, 0.003), (0, 0.465, ZD + 0.0005), blau, body),
        c.cylinder("knob_ring", 0.015, 0.004, (0.07, 0.40, ZD + 0.001), blau, body, axis="z", segments=12),
        c.cylinder("knob", 0.011, 0.008, (0.07, 0.40, ZD + 0.002), schw, body, axis="z", segments=12),
        *[c.box("vent", (0.11, 0.006, 0.003), (-0.03, 0.21 + 0.018 * i, ZD), schw, body) for i in range(7)],
        *[c.cylinder("foot", 0.016, bk.FLOOR, (x, 0, z), schw, body, segments=10, origin="bottom")
          for x in (-0.085, 0.085) for z in (-0.2, 0.2)],
    ])

    # Innenleben wie Blechkiste (Board/Netzteil sitzen gleich), dazu Käfig für 4 liegende Platten
    cage = [c.box("cage_side", (0.004, 0.142, 0.138), (x, 0.087, 0.159), grau, body) for x in (-0.056, 0.056)]
    cage += [c.box("cage_rail", (0.108, 0.004, 0.138), (0, y, 0.159), grau, body)
             for y in (0.018, 0.0505, 0.0855, 0.1205, 0.1555)]
    bk.J("interior", bk.tray_interior(body, grau) + cage)

    bk.J("side_panel", [
        c.box("side_panel", (0.01, h, d), (-0.105, bk.FLOOR + h / 2, zc), grau, body),
        stripe(-0.1108),
        *[c.box("slit", (0.002, 0.006, 0.12), (-0.1103, 0.2 + 0.018 * i, -0.02), schw, body) for i in range(5)],
    ])
    fan_0 = bk.fan(body)

    doors, glows = [], []
    for n, y in enumerate(BAY_Y):
        hy = y - 0.003  # Scharnier an der Unterkante der Klappe
        doors.append(bk.J(f"bay_door_{n}", [
            c.box(f"bay_door_{n}", (0.108, 0.031, 0.008), (0, hy, ZD + 0.004), blau, body, origin="bottom"),
            c.box("grip", (0.05, 0.01, 0.006), (0, hy + 0.019, ZD + 0.011), rot, body, bevel=0.002)]))
        glows.append(c.led(f"led_disk_{n}", "disk", 0.006, (0.083, y + 0.013, ZD + 0.001), body)[1])

    sl = bk.slots(body) + [(c.empty(f"bay_{n}", (0, y, BAY_Z), body, up=(0, 1, 0), fwd=(0, 0, -1)), "disk")
                           for n, y in enumerate(BAY_Y)]
    c.empty("fx_top", (0, 0.50, 0), body)
    bk.check_fit(sl, (-0.10, 0.016, -0.23), (0.10, 0.49, ZD))

    bk.anim_spin(fan_0)
    bk.anim_blink(glows, offsets=[0, 3, 6, 9])
    for n, door in enumerate(doors):
        with c.Anim(f"bay_door_{n}_open", 0.3) as a:      # endet offen
            for t, deg in [(0, 0), (0.2, 100), (0.3, 90)]:
                a.key(door, t, rot=(deg, 0, 0))
        with c.Anim(f"bay_door_{n}_close", 0.3) as a:
            for t, deg in [(0, 90), (4 / c.FPS, 0), (6 / c.FPS, 7), (0.3, 0)]:
                a.key(door, t, rot=(deg, 0, 0))
    bk.rest_frame()


if __name__ == "__main__":
    c.run(build, "schnellwechsler_hs4", "parts", size=(0.22, 0.50, 0.48), budget=3000)
