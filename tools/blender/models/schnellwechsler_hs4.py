import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import teile  # noqa: E402
"""Nr. 26 · parts/schnellwechsler_hs4 – Hot-Swap-Gehäuse, gerade und ordentlich (MODELLE.md 4.6)."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import blechkiste_2000 as bk

BAY_Y = (0.02, 0.055, 0.09, 0.125)
BAY_Z = 0.1665
PITCH = 0.035
ZF, ZD = 0.228, 0.24  # Frontblech innen / außen (Platten reichen bis ZD, Einschub-Fronten sitzen davor)


def build(name="schnellwechsler_hs4", n_bays=4, outer="blech_blau", hot_swap=True, extra=None):
    """HS4; mit anderen Werten auch Schnellwechsler HS8 und Turmbau T6 (MODELLE.md 4.10).
    hot_swap=False: eine große Fronttür statt Hot-Swap-Klappen. extra(body) baut den Gag der Variante."""
    blau, grau, schw, rot = c.mat(outer), c.mat("blech_grau"), c.mat("plastik_schwarz"), c.mat("rot")
    root = c.root(name)
    body = c.empty("body", (0, 0, 0), root)
    bay_y = [0.02 + PITCH * i for i in range(n_bays)]
    top = bay_y[-1] + 0.032  # Oberkante der obersten Klappe

    h, d, zc = 0.5 - bk.FLOOR, ZF + 0.24, (ZF - 0.24) / 2
    stripe = lambda x: bk.slab("stripe", (0.0015, 0.03, 0.44), (x, 0.44, -0.006), blau, body, back=(-x, 0, 0))
    fs = lambda name, w, hh, proud, x, y, m: bk.slab(name, (w, hh, proud + 0.001), (x, y, ZD + proud / 2 - 0.0005), m, body)
    knob = lambda name, r, depth, x, y, m, n=12: c.cylinder(name, r, depth, (x, y, ZD + depth / 2 - 0.001), m, body,
                                                            axis="z", segments=n)
    gx, gy, gw, gh = -0.012, 0.245, 0.156, 0.13   # Lochgitter: schwarzes Feld, davor Stege
    if top > gy - gh / 2 - 0.01:  # mehr Schächte: Gitter wird kleiner und rutscht nach oben
        gy0, gy1 = top + 0.012, 0.322
        gy, gh = (gy0 + gy1) / 2, gy1 - gy0
    grille = [] if gh < 0.02 else [
        fs("mesh", gw, gh, 0.0005, gx, gy, schw),
        *[fs("mesh_bar", gw, 0.004, 0.002, gx, gy - gh / 2 + gh * i / 7, grau) for i in range(8)],
        *[fs("mesh_bar", 0.004, gh, 0.002, gx - gw / 2 + gw * i / 10, gy, grau) for i in range(11)]]
    bk.J("shell", [
        c.box("wall_r", (0.01, h, d), (0.105, bk.FLOOR + h / 2, zc), grau, body),
        c.box("top", (0.20, 0.01, d), (0, 0.495, zc), grau, body),
        c.box("bottom", (0.20, 0.008, d), (0, bk.FLOOR + 0.004, zc), grau, body),
        bk.holed_panel("back", (-0.10, 0.016, 0.10, 0.49), -0.24, -0.23, bk.BACK_HOLES, grau, body),
        bk.holed_panel("front", (-0.11, bk.FLOOR, 0.11, 0.5), ZF, ZD, [(-0.056, 0.017, 0.056, top + 0.001)], grau, body),
        *bk.folds(body, grau, ZF), *bk.back_details(body, grau), *bk.side_details(body, 1),
        stripe(0.1108),
        fs("band", 0.22, 0.022, 0.0025, 0, 0.484, blau),
        # zwei 5,25"-Schächte: Laufwerk und Blindblende
        fs("bay_recess", 0.158, 0.092, 0.0005, 0, 0.42, schw),
        fs("drive", 0.15, 0.04, 0.003, 0, 0.4415, grau), fs("drive_tray", 0.124, 0.005, 0.004, 0, 0.45, schw),
        fs("drive_button", 0.014, 0.006, 0.004, 0.055, 0.4305, schw),
        fs("bay_cover", 0.15, 0.04, 0.003, 0, 0.3985, grau),
        # Bedienfeld: Power, Reset, 2 USB
        fs("panel", 0.158, 0.03, 0.001, 0, 0.345, schw),
        knob("knob_ring", 0.012, 0.004, 0.06, 0.345, blau), knob("knob", 0.009, 0.007, 0.06, 0.345, grau),
        knob("reset", 0.004, 0.005, 0.034, 0.345, rot, 6),
        *[fs("usb", 0.014, 0.006, 0.002, x, 0.345, grau) for x in (-0.06, -0.04)],
        *grille,
        *[c.cylinder("foot", 0.016, bk.FLOOR, (x, 0, z), schw, body, segments=10, origin="bottom")
          for x in (-0.085, 0.085) for z in (-0.2, 0.2)],
    ])

    # Innenleben wie Blechkiste (Board/Netzteil sitzen gleich), dazu Käfig für 4 liegende Platten mit Backplane
    ch = top - 0.016
    cage = [c.box("cage_side", (0.004, ch, 0.138), (x, 0.016 + ch / 2, 0.159), grau, body) for x in (-0.056, 0.056)]
    cage += [c.box("cage_rail", (0.108, 0.004, 0.138), (0, y, 0.159), grau, body)
             for y in [0.018] + [b + 0.0305 for b in bay_y]]
    cage.append(c.box("backplane", (0.116, ch, 0.003), (0, 0.016 + ch / 2, 0.0865), c.mat("platine_gruen"), body))
    bk.J("interior", bk.tray_interior(body, grau) + cage)

    bk.J("side_panel", [
        c.box("side_panel", (0.01, h, d), (-0.105, bk.FLOOR + h / 2, zc), grau, body),
        stripe(-0.1108), *bk.side_details(body, -1),
        *[bk.slab("slit", (0.002, 0.006, 0.12), (-0.1103, 0.2 + 0.018 * i, -0.02), schw, body, back=(1, 0, 0)) for i in range(5)],
    ])
    fan_0 = bk.fan(body, plate=grau)

    # Hot-Swap-Einschübe: Front mit Lüftungsschlitzen und rotem Griffhebel (Drehpunkt links), LED rechts daneben
    doors, glows = [], []
    if not hot_swap:  # eine Tür über den ganzen Käfig, Scharnier links, eine Platten-LED
        fd = ZD + 0.004
        bk.J("front_door", [c.box("front_door", (0.116, top - 0.014, 0.008), (0, 0.014, fd), blau, body, origin="bottom"),
                            c.box("door_handle", (0.008, 0.05, 0.012), (0.045, 0.014 + (top - 0.014) / 2, fd + 0.008), schw, body),
                            *[bk.slab("door_vent", (0.07, 0.004, 0.002), (-0.012, 0.03 + 0.012 * i, fd + 0.0045), schw, body)
                              for i in range(int((top - 0.04) / 0.012))]])
        glows.append(c.led("led_disk_0", "disk", 0.006, (0.083, top - 0.01, ZD + 0.001), body)[1])
    for n, y in enumerate(bay_y if hot_swap else []):
        hy = y - 0.003  # Scharnier an der Unterkante der Klappe
        zd = ZD + 0.008
        doors.append(bk.J(f"bay_door_{n}", [
            c.box(f"bay_door_{n}", (0.108, 0.031, 0.008), (0, hy, ZD + 0.004), blau, body, origin="bottom"),
            *[bk.slab("door_vent", (0.03, 0.004, 0.002), (-0.033, hy + 0.008 + 0.0075 * i, zd), schw, body) for i in range(3)],
            c.box("lever", (0.058, 0.011, 0.005), (0.018, hy + 0.0155, zd + 0.002), rot, body, bevel=0.0015),
            c.cylinder("lever_pivot", 0.0075, 0.006, (-0.009, hy + 0.0155, zd + 0.002), rot, body, axis="z", segments=6)]))
        glows.append(c.led(f"led_disk_{n}", "disk", 0.006, (0.083, y + 0.013, ZD + 0.001), body)[1])

    sl = bk.slots(body) + [(c.empty(f"bay_{n}", (0, y, BAY_Z), body, up=(0, 1, 0), fwd=(0, 0, -1)), "disk")
                           for n, y in enumerate(bay_y)]
    c.empty("fx_top", (0, 0.50, 0), body)
    bk.jacks(body)
    bk.check_fit(sl, (-0.10, 0.016, -0.23), (0.10, 0.49, ZD))

    bk.anim_spin(fan_0)
    bk.anim_blink(glows, offsets=[3 * i for i in range(len(glows))])
    for n, door in enumerate(doors):
        with c.Anim(f"bay_door_{n}_open", 0.3) as a:      # endet offen
            for t, deg in [(0, 0), (0.2, 100), (0.3, 90)]:
                a.key(door, t, rot=(deg, 0, 0))
        with c.Anim(f"bay_door_{n}_close", 0.3) as a:
            for t, deg in [(0, 90), (4 / c.FPS, 0), (6 / c.FPS, 7), (0.3, 0)]:
                a.key(door, t, rot=(deg, 0, 0))
    teile.defekt(body, scorch=[((0.05, 0.5015, 0.17), "y", 0.025)], smoke=(-0.045, 0.27, -0.29), smoke_size=0.035)
    if extra:
        extra(body)
    bk.rest_frame()


if __name__ == "__main__":
    c.run(build, "schnellwechsler_hs4", "parts", size=(0.22, 0.50, 0.48), budget=3000)
