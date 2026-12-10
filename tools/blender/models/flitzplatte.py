import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""SSD „Flitzplatte“ (MODELLE.md 4.9): 2,5″-SSD mit Gaffa-Tape in einen 3,5″-Adapterrahmen geklebt.
Pivot Mitte Unterseite, +Z = SATA-Seite, kommt in bay_* von -Z (wie drehscheibe_500). Gilt für alle Flitzplatten."""
import teile as t

NAME = "flitzplatte"
W, D, H = 0.1016, 0.147, 0.026       # Hülle wie die 3,5″-Platte
ZF = 0.0695                          # SATA-Kante (wie drehscheibe_500)
SW, SH, SD = 0.070, 0.007, 0.100     # 2,5″-SSD


def build():
    root = c.root(NAME)
    body = c.parent(c.empty("body", size=0.05), root)
    grau, chrom, schwarz, blau, papier, gelb, tape = (c.mat(n) for n in (
        "blech_grau", "chrom", "plastik_schwarz", "blech_blau", "papier", "kaese", "klebeband"))
    z0 = ZF - D + 0.004
    # Adapterrahmen: Bodenblech mit großem Ausschnitt (zwei Streifen) und zwei hohe Seitenschienen mit Lochreihe
    frame = [c.box("p", (W, 0.0015, 0.02), (0, 0.00075, z0 + 0.01), grau, body),
             c.box("p", (W, 0.0015, 0.02), (0, 0.00075, ZF - 0.01), grau, body),
             c.box("p", (0.012, 0.0015, D - 0.04), (0, 0.00075, (z0 + ZF) / 2), grau, body)]
    for s in (-1, 1):
        frame.append(c.box("p", (0.0015, H, D - 0.004), (s * (W / 2 - 0.00075), H / 2, (z0 + ZF) / 2), grau, body))
        frame.append(c.box("p", (0.008, 0.0015, D - 0.004), (s * (W / 2 - 0.004), H - 0.00075, (z0 + ZF) / 2), grau, body))
    t.J("frame", frame, smooth=False)
    t.J("frame_holes", [c.cylinder("p", 0.0032, 0.0025, (s * (W / 2 - 0.0007), 0.0095, z), schwarz, body, axis="x",
                                   segments=6) for z in (0.045, 0.0034, -0.0566) for s in (-1, 1)])
    # SSD liegt auf Abstandshaltern, SATA-Kante bündig mit ZF, leicht schief (Gaffa-Montage)
    ssd = c.empty("ssd", (0, 0.004, ZF - SD / 2), body, size=0.02)
    c.parent(ssd, body)
    ssd.rotation_quaternion = c.rot_g(0, 2.5, 0)
    c.box("ssd_case", (SW, SH, SD), (0, SH / 2, 0), blau, ssd, bevel=0.002, bevel_segments=2)
    c.box("label", (0.052, 0.0004, 0.06), (0, SH + 0.0002, -0.012), papier, ssd)
    # Blitz auf dem Etikett (flach, gelb) = „flitz“
    bolt = [(0.004, -0.032), (-0.010, 0.000), (-0.002, 0.000), (-0.006, 0.020), (0.010, -0.010), (0.002, -0.010)]
    t.prism("label_bolt", [(x, SH + 0.0004, z - 0.012) for x, z in bolt], (0, 0.0004, 0), gelb, ssd)
    c.box("sata", (0.040, 0.005, 0.004), (-0.012, 0.0035, SD / 2 + 0.002), schwarz, ssd)
    c.box("sata_pins", (0.034, 0.0008, 0.003), (-0.012, 0.0062, SD / 2 + 0.002), chrom, ssd)
    for i, (x, z) in enumerate(((-0.031, -0.045), (0.031, -0.045), (-0.031, 0.04), (0.031, 0.04))):
        c.cylinder(f"ssd_screw_{i}", 0.0022, 0.0008, (x, SH + 0.0004, z), chrom, ssd, segments=6)
    # Zwei Streifen Gaffa über Kreuz: halten die SSD, enden auf den Rahmenschienen
    for i, (z, ry) in enumerate(((-0.025, 12), (0.02, -9))):
        c.box(f"tape_{i}", (W - 0.004, 0.0006, 0.018), (0, SH + 0.0045, z), tape, body, rot=(0, ry, 0))
    c.box("tape_tab", (0.008, 0.0006, 0.012), (0.044, SH + 0.006, -0.012), tape, body, rot=(25, 12, 0))
    c.empty("fx_smoke", (0, H + 0.002, 0), body, size=0.02)
    t.defekt(body, scorch=[((0, 0.0122, -0.012), "y", 0.012)], smoke=(0, 0.045, 0))
    c.bpy.context.view_layer.update()
    t.part_anims(body, tilt=(8, 0, 0), axis="z")


t.keep_pose_export()
c.run(build, NAME, "parts", size=(W, H, D), budget=800)
