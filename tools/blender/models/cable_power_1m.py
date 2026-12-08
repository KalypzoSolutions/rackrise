import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c

# Krummes Stromkabel 1 m (MODELLE.md 4.4 Nr. 17). Pivot am Stecker-Ende (Kontaktspitzen x=0) unten, Kabel liegt flach in +X.
R = 0.0075  # Kabelradius (Ø 1,5 cm)
Y0 = R


def build():
    root = c.root("cable_power_1m")
    schwarz, chrom = c.mat("plastik_schwarz"), c.mat("chrom")
    # Stecker: Koerper + zwei dicke Kontakte
    c.box("plug", (0.05, 0.03, 0.04), (0.04, 0.015, 0), schwarz, root, bevel=0.003)
    for i, z in enumerate((-0.012, 0.012)):
        c.cylinder(f"prong_{i}", 0.0038, 0.016, (0.008, 0.015, z), chrom, root, axis="x", segments=6)
    # Kabel: Schlangenlinie mit Ueberkreuz-Knoten (Kreuzung liegt um einen Durchmesser hoeher)
    hi = Y0 + 1.7 * R
    pts = [(0.065, Y0, 0), (0.15, Y0, 0.07), (0.26, Y0, -0.04), (0.35, Y0, -0.108),
           (0.43, Y0, -0.02), (0.52, Y0, -0.015), (0.60, Y0, 0.05), (0.60, hi * 0.8, 0.115),
           (0.50, hi, 0.09), (0.50, hi, -0.01), (0.58, Y0, -0.09),
           (0.70, Y0, -0.05), (0.80, Y0, 0.04), (0.90, Y0, 0.03), (1.0, Y0, -0.02)]
    c.tube("cable", pts, R, (0, 0, 0), schwarz, root, segments=6, smooth_steps=3)
    c.bpy.context.view_layer.update()


c.run(build, "cable_power_1m", "props", size=(1.0, 0.03, 0.25), budget=600)
