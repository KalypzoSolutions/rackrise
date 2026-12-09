import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c


def build():
    """Nr. 31 · Kabelbinder (MODELLE.md 4.4). Pivot: Mitte des Rings; der Ring liegt um die X-Achse (Kabel laufen entlang X)."""
    root = c.root("cable_tie")
    weiss = c.mat("kerze")
    c.torus("tie_ring", 0.0095, 0.0011, (0, 0, 0), weiss, root, axis="x", major_seg=12, minor_seg=4)
    c.box("tie_head", (0.0045, 0.005, 0.0055), (0, 0.011, 0), weiss, root)
    c.box("tie_tail", (0.0035, 0.0012, 0.014), (0, 0.0128, 0.009), weiss, root, rot=(-20, 0, 0))   # Ende steht frech ab


c.run(build, "cable_tie", "props", budget=300)
