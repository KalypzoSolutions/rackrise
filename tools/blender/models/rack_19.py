"""Offenes 19″-Rack mit 24 HE (MODELLE.md 4.13, für „Standorte & Ausbau“, later). Pivot unten Mitte, Front +Z.
Slots `rack_u_0…23`: Unterkante der Höheneinheit an der vorderen Schiene; ein Rack-Server (Pivot unten, Front +Z)
sitzt mit Identität richtig, seine Ohren liegen auf der Schiene. Gags: eine Rolle fehlt, zwei Bücher stützen die Ecke;
Kabelbündel mit Klettband am hinteren Pfosten; Kaffeetasse oben drauf."""
import math
import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c

HE = 0.0445
W, D, BASE, UNITS = 0.60, 0.80, 0.10, 24
TOP = BASE + UNITS * HE
H = TOP + 0.07
ZF = 0.35  # vordere Schiene (Server-Front liegt 1,2 cm davor)


def build():
    root = c.root("rack_19")
    schwarz, grau, chrom, gummi = c.mat("plastik_schwarz"), c.mat("blech_grau"), c.mat("chrom"), c.mat("anthrazit")
    frame = []
    for x in (-1, 1):
        for z in (-1, 1):
            frame.append(c.box("post", (0.04, H - 0.05, 0.04), (x * (W / 2 - 0.02), 0.05 + (H - 0.05) / 2, z * (D / 2 - 0.02)), schwarz, root))
        for y in (0.06, H - 0.02):
            frame.append(c.box("side_bar", (0.04, 0.04, D), (x * (W / 2 - 0.02), y, 0), schwarz, root))
    for y in (0.06, H - 0.02):
        for z in (-1, 1):
            frame.append(c.box("cross_bar", (W, 0.04, 0.04), (0, y, z * (D / 2 - 0.02)), schwarz, root))
    # Montageschienen vorn und hinten, mit HE-Strichen
    for z in (ZF, -ZF + 0.1):
        for x in (-1, 1):
            frame.append(c.box("rail", (0.02, UNITS * HE, 0.015), (x * 0.2335, BASE + UNITS * HE / 2, z), grau, root))
            frame.append(c.box("rail_mount", (W / 2 - 0.2435, 0.03, 0.015), (x * (0.2435 + (W / 2 - 0.2435) / 2), BASE + 0.02, z), grau, root))
            frame.append(c.box("rail_mount", (W / 2 - 0.2435, 0.03, 0.015), (x * (0.2435 + (W / 2 - 0.2435) / 2), TOP - 0.02, z), grau, root))
    for u in range(UNITS + 1):
        for x in (-1, 1):
            frame.append(c.box("he_mark", (0.012, 0.0015, 0.002), (x * 0.2335, BASE + u * HE, ZF + 0.0085), chrom, root))
    c.join("frame", frame)
    for u in range(UNITS):
        c.empty(f"rack_u_{u}", (0, BASE + u * HE, ZF - 0.012 + 0.0045), root, size=0.05)
    # Rollen: drei echte, vorne rechts fehlt eine, zwei Bücher halten die Ecke
    for x, z in ((-1, 1), (-1, -1), (1, -1)):
        px, pz = x * (W / 2 - 0.05), z * (D / 2 - 0.05)
        c.box("caster_plate", (0.05, 0.006, 0.05), (px, 0.037, pz), chrom, root)
        c.cylinder("caster_wheel", 0.025, 0.018, (px, 0.025, pz), gummi, root, axis="x", segments=10)
    px, pz = W / 2 - 0.05, D / 2 - 0.05
    c.box("book_0", (0.16, 0.022, 0.12), (px - 0.01, 0.011, pz), c.mat("blech_blau"), root, rot=(0, 8, 0))
    c.box("book_1", (0.14, 0.018, 0.11), (px - 0.005, 0.031, pz + 0.005), c.mat("ente_orange"), root, rot=(0, -5, 0))
    # Kabelbündel am hinteren linken Pfosten, drei Klettbänder
    x0, z0 = -(W / 2 - 0.045), -(D / 2 - 0.045)
    cables = [c.tube("p", [(x0 + dx, H - 0.12, z0 + dz), (x0 + dx + 0.01, H * 0.55, z0 + dz + 0.01), (x0 + dx, 0.12, z0 + dz - 0.01)],
                     0.004, material=mat, parent_obj=root, segments=5, smooth_steps=2)
              for (dx, dz), mat in zip(((0, 0), (0.008, 0.004), (-0.004, 0.009), (0.006, -0.006)),
                                       (c.mat("kabel_blau"), schwarz, c.mat("gold"), c.mat("rot")))]
    c.join("cable_bundle", cables)
    for i, y in enumerate((0.35, 0.7, 1.0)):
        c.cylinder(f"velcro_{i}", 0.016, 0.02, (x0 + 0.003, y, z0 + 0.002), c.mat("plastik_schwarz"), root, segments=8)
    # Kaffeetasse oben drauf, Henkel nach außen
    c.cylinder("mug", 0.04, 0.09, (0.15, H, 0.2), c.mat("papier"), root, origin="bottom", segments=12)
    c.cylinder("mug_coffee", 0.036, 0.002, (0.15, H + 0.08, 0.2), c.mat("kaffee"), root, segments=12)
    c.torus("mug_handle", 0.022, 0.006, (0.195, H + 0.045, 0.2), c.mat("papier"), root, axis="z", major_seg=10, minor_seg=5)


c.run(build, "rack_19", "props", size=(W, H + 0.09, D), budget=3000)
