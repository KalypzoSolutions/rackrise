import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c


def build():
    """Nr. 31 · RJ45-Stecker mit Knickschutz (MODELLE.md 4.4). Pivot: Steckfläche; der Stecker steckt nach -Z, das Kabel kommt bei +Z heraus."""
    root = c.root("cable_plug_lan")
    glas, gold, blau = c.mat("glas"), c.mat("gold"), c.mat("kabel_blau")
    c.box("rj45_body", (0.0118, 0.0105, 0.02), (0, 0, -0.004), glas, root)               # 14 mm stecken in der Buchse
    for k in range(4):
        c.box("rj45_contact", (0.0012, 0.001, 0.005), (-0.0036 + k * 0.0024, -0.0053, -0.0115), gold, root)
    c.box("rj45_latch", (0.006, 0.0025, 0.012), (0, 0.0062, -0.006), glas, root, rot=(-12, 0, 0))
    c.box("boot_collar", (0.0132, 0.0118, 0.006), (0, 0, 0.009), blau, root)
    c.cylinder("boot", 0.0058, 0.02, (0, 0, 0.022), blau, root, axis="z", radius_top=0.0036, segments=8)


c.run(build, "cable_plug_lan", "props", budget=500)
