import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 35 moving_box – Umzugskarton (MODELLE.md 4.8). 0,36 × 0,30 × 0,45 m, Pivot Mitte unten, Anker `label` vorn."""


def build():
    root = c.root("moving_box")
    card, tape, paper, dark = (c.mat(n) for n in ("karton", "klebeband", "papier", "plastik_schwarz"))
    w, h, d = 0.36, 0.30, 0.45
    c.box("box_body", (w, h - 0.006, d), (0, (h - 0.006) / 2, 0), card, root, bevel=0.004)
    # Deckelklappen, Naht längs (entlang Z); die rechte steht einen Hauch hoch
    c.box("flap_left", (w / 2, 0.006, d), (-w / 4, h - 0.003, 0), card, root)
    c.box("flap_right", (w / 2, 0.006, d), (w / 4, h - 0.002, 0), card, root, rot=(0, 0, 1.5))
    # Klebeband über die Naht und vorn/hinten ein Stück hinunter (hinten schief)
    c.box("tape_top", (0.06, 0.002, d + 0.004), (0, h + 0.002, 0), tape, root)
    c.box("tape_front", (0.06, 0.08, 0.002), (0, h - 0.04, d / 2 + 0.001), tape, root)
    c.box("tape_back", (0.06, 0.09, 0.002), (0.004, h - 0.045, -d / 2 - 0.001), tape, root, rot=(0, 0, 5))
    # Grifflöcher an den Seiten
    for s, n in ((-1, "l"), (1, "r")):
        c.box(f"grip_{n}", (0.002, 0.03, 0.10), (s * w / 2, 0.215, 0), dark, root)
    # leere Beschriftungsfläche vorn + Anker fürs Label3D
    c.box("label_area", (0.24, 0.11, 0.002), (0, 0.12, d / 2 + 0.001), paper, root, rot=(0, 0, -2))
    c.empty("label", (0, 0.12, d / 2 + 0.004), parent=root)
    # Gag: „Oben“-Pfeil auf der Rückseite zeigt nach unten
    c.box("arrow_shaft", (0.02, 0.08, 0.002), (-0.10, 0.15, -d / 2 - 0.001), dark, root)
    c.mesh_from_pydata("arrow_head", [(-0.04, 0.045, 0), (0, 0, 0), (0.04, 0.045, 0)], [(0, 2, 1)], dark, root,
                       pos=(-0.10, 0.07, -d / 2 - 0.0015))


c.run(build, "moving_box", "props", size=(0.36, 0.30, 0.45), budget=1500)
