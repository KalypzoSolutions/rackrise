import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 34 storage_shelf – verzinktes Steckregal „Lagerregal“ (MODELLE.md 4.8). 1,2 × 1,9 × 0,55 m, Pivot Mitte unten."""
import town as t

W, H, D = 1.2, 1.9, 0.55
TOPS = (0.05, 0.62, 1.19, 1.76)           # Oberkanten der Böden
BOARD_H = 0.035
# Anker: (Präfix, Böden, x-Plätze); Nummerierung von unten nach oben, links nach rechts
SLOTS = (("server_slot", (0, 1), (-0.38, 0.0, 0.38)),
         ("box_slot", (2,), (-0.42, -0.14, 0.14, 0.42)),
         ("carton_slot", (3,), (-0.38, 0.0, 0.38)))


def post(sx, sz, root):
    """L-Winkelprofil mit Schlitzlochung, Ecke außen."""
    zinc, dark = c.mat("chrom"), c.mat("plastik_schwarz")
    fx, fz = sx * (W / 2 - 0.02), sz * (D / 2 - 0.002)     # Flansch entlang X (Front/Rückseite)
    gx, gz = sx * (W / 2 - 0.002), sz * (D / 2 - 0.02)     # Flansch entlang Z (Seite)
    parts = [c.box("post", (0.04, H, 0.004), (fx, H / 2, fz), zinc),
             c.box("post", (0.004, H, 0.04), (gx, H / 2, gz), zinc)]
    for i in range(18):
        y = 0.12 + i * 0.1
        if any(abs(y - (top - BOARD_H / 2)) < 0.04 for top in TOPS):
            continue  # dort sitzt ein Boden
        parts.append(c.box("hole", (0.012, 0.035, 0.005), (fx, y, fz), dark))
        parts.append(c.box("hole", (0.005, 0.035, 0.012), (gx, y, gz), dark))
    parts.append(c.box("foot", (0.046, 0.015, 0.046), (sx * (W / 2 - 0.021), 0, sz * (D / 2 - 0.021)), dark, origin="bottom"))
    name = "post_" + ("l" if sx < 0 else "r") + ("f" if sz > 0 else "b")
    return c.parent(c.join(name, parts), root)  # Teile liegen schon in Weltlage


def build():
    root = c.root("storage_shelf")
    zinc, sheet = c.mat("chrom"), c.mat("blech_grau")
    for sx in (-1, 1):
        for sz in (-1, 1):
            post(sx, sz, root)

    for e, top in enumerate(TOPS):
        c.box(f"board_{e}", (W - 0.01, BOARD_H, D - 0.01), (0, top - BOARD_H / 2, 0), sheet, root)
        for sx in (-1, 1):  # Steckniete vorn
            c.cylinder(f"rivet_{e}_{'l' if sx < 0 else 'r'}", 0.008, 0.004, (sx * (W / 2 - 0.02), top - BOARD_H / 2, D / 2 + 0.001),
                       zinc, root, axis="z", segments=8)

    n = 0
    for prefix, levels, xs in SLOTS:
        i = 0
        for e in levels:
            for x in xs:
                c.empty(f"{prefix}_{i}", (x, TOPS[e], 0), parent=root)
                i += 1
        n += i
    assert n == 13

    # Kreuzband hinten
    for i, a in enumerate((42, -42)):
        c.box(f"brace_{i}", (1.5, 0.02, 0.003), (0, 1.2, -D / 2 - 0.0015), zinc, root, rot=(0, 0, a))

    # schief angeklebtes Pappschild am obersten Boden
    pos, rot = (0.2, 1.675, D / 2 - 0.003), (0, 0, -7)
    sign = c.box("sign", (0.36, 0.15, 0.004), pos, c.mat("karton"), rot=rot)
    txt = t.text_mesh("sign_text", "LAGER", 0.085, (pos[0], pos[1] - 0.008, pos[2] + 0.002), c.mat("plastik_schwarz"), None,
                      rot=rot, depth=0.002)
    txt.data.transform(c.Matrix.Shear("XZ", 4, (0.18, 0)))  # Marker-Schräglage (Blender-Z = oben)
    tapes = [c.box("tape", (0.07, 0.035, 0.002), (pos[0] + dx, pos[1] + dy, pos[2] + 0.003), c.mat("klebeband"), rot=(0, 0, r))
             for dx, dy, r in ((-0.15, 0.085, 28), (0.16, 0.048, -40))]
    c.place(c.join("sign", [sign, txt, *tapes]), pos, rot, root)


c.run(build, "storage_shelf", "furniture", size=(W, H, D), budget=3000)
