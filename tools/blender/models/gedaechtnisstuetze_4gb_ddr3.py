import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 4 – RAM „Gedächtnisstütze 4 GB DDR3“ (MODELLE.md 3.4, 4.1). Budget nur 600."""
import bpy

NAME = "gedaechtnisstuetze_4gb_ddr3"
T = 0.0016  # Platinendicke


def part_anims(body, tilt=(8, 0, 0)):
    """install (1,5 s) / remove (1,0 s) nach Tabelle 4.1, Einsteckachse = lokale Y."""
    tx, ty, tz = tilt
    with c.Anim("install", 1.5) as a:
        a.key(body, 0.0, loc=(0, 0.12, 0), rot=tilt, scale=(1, 1, 1))
        a.key(body, 0.3, loc=(0, 0.14, 0), rot=tilt, scale=(1, 1, 1), interp="QUAD")  # Ease-in
        a.key(body, 1.0, loc=(0, 0.012, 0), rot=(tx / 8, ty / 8, tz / 8), scale=(0.98, 1.04, 0.98))
        a.key(body, 1.1, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1.08, 0.85, 1.08))
        a.key(body, 1.3, loc=(0, 0, 0), rot=(0, 0, 0), scale=(0.975, 1.05, 0.975))
        a.key(body, 1.5, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
    with c.Anim("remove", 1.0) as a:
        a.key(body, 0.0, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
        a.key(body, 0.2, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1.05, 0.9, 1.05))
        a.key(body, 0.4, loc=(0, 0.08, 0), rot=(-tx / 2, -ty / 2, -tz / 2), scale=(0.95, 1.1, 0.95))
        a.key(body, 0.6, loc=(0, 0.165, 0), rot=(tx / 2, ty / 2, tz / 2), scale=(1, 1, 1))
        a.key(body, 0.8, loc=(0, 0.142, 0), rot=(-tx / 4, -ty / 4, -tz / 4), scale=(1.03, 0.96, 1.03))
        a.key(body, 1.0, loc=(0, 0.15, 0), rot=(0, 0, 0), scale=(1, 1, 1))


def J(name, objs):
    bpy.context.view_layer.update()
    o = c.join(name, objs)
    c.shade(o, True)
    return o


def build():
    root = c.root(NAME)
    body = c.empty("body", parent=root)
    gr, bk, au, pa = (c.mat(n) for n in ("platine_gruen", "plastik_schwarz", "gold", "papier"))
    F = T / 2  # +Z-Fläche der Platine

    # Platine + Gold-Kontaktleiste mit außermittiger Kerbe (bei x = +0,012)
    c.box("pcb", (0.133, 0.0295, T), (0, 0.0045, 0), gr, body, origin="bottom")
    J("contacts", [c.box("p", (0.077, 0.0045, T), (-0.028, 0, 0), au, body, origin="bottom"),
                   c.box("p", (0.053, 0.0045, T), (0.040, 0, 0), au, body, origin="bottom")])

    # 8 Chips wie schief aufgelötete Zähne: verschieden hoch, dick und gekippt
    hs = (0.016, 0.019, 0.014, 0.020, 0.015, 0.018, 0.013, 0.017)
    y0 = (0.0085, 0.0095, 0.0105, 0.0085, 0.0100, 0.0090, 0.0105, 0.0095)
    th = (0.0040, 0.0055, 0.0035, 0.0062, 0.0045, 0.0050, 0.0038, 0.0058)
    ro = (3, -4, 2, -2, 5, -3, 4, -1)
    chips = [c.box("p", (0.0105, hs[i], th[i]), (-0.057 + i * 0.0135, y0[i] + hs[i] / 2, F + th[i] / 2),
                   bk, body, rot=(0, 0, ro[i]), bevel=0.0008) for i in range(8)]
    chips.append(c.box("p", (0.007, 0.003, 0.002), (0.054, 0.0095, F + 0.001), bk, body))
    J("chips", chips)

    # Runder Aufkleber mit Fragezeichen aus Klötzchen (keine Schrift)
    sx, sy = 0.0545, 0.0215
    c.cylinder("sticker", 0.0068, 0.0006, (sx, sy, F + 0.0003), pa, body, axis="z", segments=8)
    q = [((0.0000, 0.0042), (0.0050, 0.0013)), ((-0.0019, 0.0032), (0.0013, 0.0018)),
         ((0.0019, 0.0026), (0.0013, 0.0032)), ((0.0008, 0.0010), (0.0034, 0.0013)),
         ((-0.0003, -0.0004), (0.0013, 0.0028)), ((-0.0003, -0.0038), (0.0016, 0.0016))]
    J("question_mark", [c.box("p", (w, h, 0.0005), (sx + dx, sy + dy, F + 0.00085), bk, body)
                        for (dx, dy), (w, h) in q])

    bpy.context.view_layer.update()
    part_anims(body, tilt=(0, 0, 8))


c.run(build, NAME, "parts", size=(0.133, 0.034, 0.008), budget=600)
