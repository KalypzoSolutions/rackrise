import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""NVMe „Blitzplatte NV“ (MODELLE.md 4.9): M.2-Riegel mit Renn-Kühlkörper auf einem 3,5″-Kunststoffschlitten,
hinten eine Adapterplatine mit SATA-Stecker. Pivot Mitte Unterseite, +Z = SATA-Seite, kommt in bay_* von -Z."""
import teile as t

NAME = "blitzplatte_nv"
W, D, H = 0.1016, 0.147, 0.020
ZF = 0.0695
Z0 = ZF - D + 0.004


def build():
    root = c.root(NAME)
    body = c.parent(c.empty("body", size=0.05), root)
    schwarz, dunkel, gruen, chrom, gold, rot, gelb, orange = (c.mat(n) for n in (
        "plastik_schwarz", "platine_dunkel", "platine_gruen", "chrom", "gold", "rot", "kaese", "ente_orange"))
    zm = (Z0 + ZF) / 2
    # Schlitten: Boden mit Rippen, zwei Seitenwangen mit Griffmulden und Lochreihe
    sled = [c.box("p", (W - 0.004, 0.002, D - 0.006), (0, 0.001, zm), schwarz, body)]
    for s in (-1, 1):
        sled.append(c.box("p", (0.004, H, D - 0.006), (s * (W / 2 - 0.002), H / 2, zm), schwarz, body))
    sled += [c.box("p", (W - 0.012, 0.003, 0.003), (0, 0.0035, Z0 + 0.02 + i * 0.03), schwarz, body) for i in range(4)]
    t.J("sled", sled, smooth=False)
    t.J("sled_holes", [c.cylinder("p", 0.0032, 0.0025, (s * (W / 2 + 0.0004), 0.0095, z), chrom, body, axis="x",
                                  segments=6) for z in (0.045, 0.0034, -0.0566) for s in (-1, 1)])
    # Adapterplatine hinten (+Z) mit M.2-Buchse und SATA-Stecker
    c.box("adapter_pcb", (0.07, 0.0016, 0.03), (0, 0.006, ZF - 0.015), gruen, body)
    c.box("m2_socket", (0.024, 0.004, 0.006), (0, 0.0088, ZF - 0.027), schwarz, body)
    c.box("sata", (0.040, 0.005, 0.005), (-0.012, 0.0095, ZF + 0.0005), schwarz, body)
    c.box("sata_pins", (0.034, 0.0008, 0.003), (-0.012, 0.0122, ZF + 0.001), chrom, body)
    for i in range(4):  # Abstandshalter der Adapterplatine
        c.cylinder(f"standoff_{i}", 0.002, 0.005, ((-1) ** i * 0.03, 0.0025, ZF - 0.004 - (i // 2) * 0.022), chrom, body, segments=6)
    # M.2-Riegel 22 × 80 mm, liegt nach vorn (-Z), Schraube am Ende
    zs = ZF - 0.03 - 0.04
    c.box("m2_pcb", (0.022, 0.0012, 0.08), (0, 0.0096, zs), dunkel, body)
    c.box("m2_contacts", (0.018, 0.0014, 0.004), (0, 0.0096, ZF - 0.032), gold, body)
    c.box("m2_chip", (0.016, 0.0015, 0.012), (0, 0.0108, ZF - 0.045), schwarz, body)
    c.cylinder("m2_screw", 0.0028, 0.0016, (0, 0.0108, zs - 0.04 + 0.002), chrom, body, segments=6)
    c.cylinder("m2_post", 0.0025, 0.0085, (0, 0.002, zs - 0.04 + 0.002), chrom, body, segments=6, origin="bottom")
    # Kühlkörper mit Rippen und zwei roten Rennstreifen (Vorderende geschwungen wie ein Spoiler)
    hs = [c.box("p", (0.022, 0.002, 0.06), (0, 0.0113, zs + 0.004), chrom, body)]
    hs += [c.box("p", (0.0018, 0.004, 0.06), (-0.009 + i * 0.0045, 0.0142, zs + 0.004), chrom, body) for i in range(5)]
    hs.append(c.box("p", (0.024, 0.0015, 0.008), (0, 0.0175, zs - 0.026), chrom, body, rot=(-18, 0, 0)))
    t.J("heatsink", hs, smooth=False)
    t.J("racing_stripes", [c.box("p", (0.0025, 0.0004, 0.06), (x, 0.0163, zs + 0.004), rot, body) for x in (-0.0045, 0.0045)],
        smooth=False)
    # Flammen-Aufkleber am Ende des Riegels (der „Turbo“)
    fl = [(0.0, 0.0), (0.004, -0.008), (0.0065, -0.004), (0.0085, -0.014), (0.011, -0.003), (0.0115, 0.0)]
    pts = [(x - 0.011, y) for x, y in fl] + [(0.011 - x, y) for x, y in reversed(fl)][1:-1]
    t.prism("flame_outer", [(x * 2.2, 0.0055, Z0 + 0.03 + z * 2.2) for x, z in pts], (0, 0.0004, 0), orange, body)
    t.prism("flame_inner", [(x * 1.2, 0.0059, Z0 + 0.028 + z * 1.3) for x, z in pts], (0, 0.0004, 0), gelb, body)
    c.empty("fx_smoke", (0, H + 0.002, 0), body, size=0.02)
    t.defekt(body, scorch=[((0, 0.0168, zs + 0.004), "y", 0.009)], smoke=(0, 0.04, zs))
    c.bpy.context.view_layer.update()
    t.part_anims(body, tilt=(8, 0, 0), axis="z")


t.keep_pose_export()
c.run(build, NAME, "parts", size=(W, H, D), budget=800)
