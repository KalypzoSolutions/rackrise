import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c


def build():
    """Nr. 31 · Stromstecker (MODELLE.md 4.4): Kaltgerätestecker (Server-Ende) und Schuko-Stecker (Leiste/Wand) als Zustände.
    Pivot: Steckfläche, die in die Buchse zeigt; der Stecker steckt nach -Z, das Kabel kommt bei +Z heraus."""
    root = c.root("cable_plug_power")
    schw, chrom, grau = c.mat("plastik_schwarz"), c.mat("chrom"), c.mat("blech_grau")

    c13 = c.empty("state_kaltgeraet", (0, 0, 0), root, size=0.02)
    c.box("c13_nose", (0.019, 0.012, 0.008), (0, 0, -0.004), schw, c13)                  # steckt in der Buchse
    c.box("c13_body", (0.026, 0.019, 0.034), (0, 0, 0.017), schw, c13, bevel=0.003)
    for k in range(3):                                                                    # Griffrillen, comic-dick
        c.box("c13_rib", (0.028, 0.004, 0.003), (0, 0.0085, 0.012 + k * 0.007), grau, c13)
    c.cylinder("c13_boot", 0.0065, 0.018, (0, 0, 0.043), schw, c13, axis="z", radius_top=0.0048, segments=8)

    schuko = c.empty("state_schuko", (0, 0, 0), root, size=0.02)
    for x in (-0.0095, 0.0095):
        c.cylinder("schuko_pin", 0.0022, 0.019, (x, 0, -0.0095), chrom, schuko, axis="z", segments=6)
    c.cylinder("schuko_face", 0.018, 0.006, (0, 0, 0.003), schw, schuko, axis="z", segments=12)
    c.cylinder("schuko_body", 0.0165, 0.022, (0, 0, 0.017), schw, schuko, axis="z", radius_top=0.012, segments=12)
    c.box("schuko_grip", (0.03, 0.006, 0.014), (0, 0, 0.02), schw, schuko)                 # Griffsteg quer
    c.cylinder("schuko_boot", 0.0065, 0.018, (0, 0, 0.037), schw, schuko, axis="z", radius_top=0.0048, segments=8)


c.run(build, "cable_plug_power", "props", budget=500)
