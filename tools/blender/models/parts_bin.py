import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 36 parts_bin – Sichtlagerkasten (MODELLE.md 4.8). 0,25 × 0,18 × 0,40 m, Pivot Mitte unten, Anker `label` vorn."""

W, H, D, T = 0.25, 0.18, 0.40, 0.008
LIP = 0.07          # Höhe der vorderen Kante
CUT = 0.07          # ab hier (z) fällt die Seitenwand zur Greiföffnung ab


def build():
    root = c.root("parts_bin")
    blue, dark, paper = c.mat("kabel_blau"), c.mat("dunkelblau"), c.mat("papier")
    c.box("bottom", (W, T, D), (0, 0, 0), blue, root, origin="bottom")
    c.box("back", (W, H, T), (0, 0, -D / 2 + T / 2), blue, root, origin="bottom")
    c.box("front_lip", (W, LIP, T), (0, 0, D / 2 - T / 2), blue, root, origin="bottom")
    # Seitenwände: hinten volle Höhe, vorn schräg hinunter zur Greiföffnung
    prof = [(-D / 2, 0), (-D / 2, H), (CUT, H), (D / 2, LIP), (D / 2, 0)]  # (z, y)
    for s, n in ((-1, "l"), (1, "r")):
        x0, x1 = s * W / 2, s * (W / 2 - T)
        verts = [(x0, y, z) for z, y in prof] + [(x1, y, z) for z, y in prof]
        k = len(prof)
        faces = [tuple(range(k)), tuple(range(2 * k - 1, k - 1, -1))] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)]
        c.mesh_from_pydata(f"side_{n}", verts, faces, blue, root)
    # Stapelrand oben (hinten und an den Seiten bis zur Schräge)
    c.box("rim_back", (W, 0.016, 0.014), (0, H - 0.008, -D / 2 + 0.007), dark, root)
    for s, n in ((-1, "l"), (1, "r")):
        c.box(f"rim_{n}", (0.012, 0.016, D / 2 + CUT), (s * (W / 2 - 0.006), H - 0.008, (CUT - D / 2) / 2), dark, root)
    # Etikettenhalter: zwei Schienen, dazwischen das Papier
    z = D / 2
    c.box("label_paper", (0.15, 0.036, 0.002), (0, 0.036, z + 0.001), paper, root)
    for y in (0.015, 0.057):
        c.box("label_rail", (0.17, 0.006, 0.004), (0, y, z + 0.002), dark, root)
    c.empty("label", (0, 0.036, z + 0.004), parent=root)


c.run(build, "parts_bin", "props", size=(W, H, D), budget=1500)
