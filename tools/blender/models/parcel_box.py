import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c


def build():
    """Lieferkarton (MODELLE.md Nr. 30): Klebeband über den Deckel, Bitbasar-Aufkleber ohne Schrift, eine Delle."""
    root = c.root("parcel_box")
    card, tape, paper, orange = (c.mat(n) for n in ("karton", "klebeband", "papier", "ente_orange"))
    w, h, d = 0.40, 0.30, 0.30
    c.box("box_body", (w, h - 0.006, d), (0, (h - 0.006) / 2, 0), card, root, bevel=0.004)
    # Deckelklappen, die vordere leicht eingedellt
    c.box("flap_back", (w, 0.006, d / 2), (0, h - 0.003, -d / 4), card, root)
    c.box("flap_front", (w, 0.006, d / 2), (0, h - 0.008, d / 4), card, root, rot=(2.5, 0, 0))
    # Klebeband längs über die Naht und an den Seiten hinunter
    c.box("tape_top", (0.06, 0.002, d + 0.004), (0, h + 0.001, 0), tape, root)
    for s in (-1, 1):
        c.box("tape_side", (0.06, 0.10, 0.002), (0, h - 0.05, s * (d / 2 + 0.001)), tape, root)
    # Aufkleber vorn: oranges Feld mit weißem Adressfeld (kein lesbarer Text)
    c.box("label", (0.16, 0.10, 0.002), (0.08, 0.14, d / 2 + 0.001), paper, root)
    c.box("label_logo", (0.04, 0.04, 0.002), (0.03, 0.155, d / 2 + 0.002), orange, root)
    for i in range(3):
        c.box("label_line", (0.07, 0.006, 0.002), (0.11, 0.17 - i * 0.02, d / 2 + 0.002), tape, root)
    # Delle an der Ecke
    c.sphere("dent", 0.05, (-w / 2 + 0.03, h - 0.04, d / 2 - 0.01), card, root, scale=(0.6, 0.6, 0.25), segments=10, rings=5)


c.run(build, "parcel_box", "props", size=(0.40, 0.30, 0.30), budget=500)
