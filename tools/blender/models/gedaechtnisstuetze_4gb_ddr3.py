import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import teile  # noqa: E402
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

    def flat(quads, m, z, name="p"):
        """Flache Aufdrucke (Vierecke in XY bei z, Normale zeigt von der Platine weg)."""
        v = [(x, y, z) for q in quads for x, y in q]
        o = c.mesh_from_pydata(name, v, [tuple(range(i * 4, i * 4 + 4)) for i in range(len(quads))], m, body)
        for p in o.data.polygons:  # recalc_face_normals rät bei offenen Flächen
            if p.normal.y * -z < 0:  # Blender −Y = glTF +Z
                p.flip()
        return o

    def rect(x, y, w, h):
        return [(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)]

    # Platine 133 × 33 mm als Umriss: Kerbe außermittig (x = +0,012), Rastkerben an beiden Enden
    H, kx = 0.033, 0.012
    out = [(-0.0665, 0), (kx - 0.0016, 0), (kx - 0.0016, 0.0040), (kx + 0.0016, 0.0040), (kx + 0.0016, 0), (0.0665, 0),
           (0.0665, 0.0085), (0.0645, 0.0095), (0.0645, 0.0125), (0.0665, 0.0135), (0.0665, H - 0.0015), (0.0650, H),
           (-0.0650, H), (-0.0665, H - 0.0015), (-0.0665, 0.0135), (-0.0645, 0.0125), (-0.0645, 0.0095), (-0.0665, 0.0085)]
    n = len(out)
    c.mesh_from_pydata("pcb", [(x, y, F) for x, y in out] + [(x, y, -F) for x, y in out],
                       [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] +
                       [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], gr, body)

    # Kontaktleiste: Einzel-Pins als Goldstreifen auf beiden Seiten, Lücke an der Kerbe
    pins = [rect(-0.0640 + i * 0.0032, 0.0023, 0.0020, 0.0040) for i in range(41) if abs(-0.0640 + i * 0.0032 - kx) > 0.0030]
    J("contacts", [flat(pins, au, F + 0.0002), flat(pins, au, -F - 0.0002)])

    # 8 gleich große Chips je Seite (vorn minimal schief aufgelötet), SPD-Baustein und Stützkondensatoren in der Mitte
    xs = [s * (0.0115 + k * 0.0143) for s in (-1, 1) for k in range(4)]
    ro = (1.5, -2, 0, 2, -1.5, 0, 2.5, -1)
    chips = [c.box("p", (0.0108, 0.0145, 0.0030), (x, 0.0180, F + 0.0015), bk, body, rot=(0, 0, r))
             for x, r in zip(xs, ro)]
    chips += [c.box("p", (0.0108, 0.0145, 0.0030), (x, 0.0180, -F - 0.0015), bk, body) for x in xs]
    chips.append(c.box("p", (0.0050, 0.0036, 0.0014), (0.0, 0.0130, F + 0.0007), bk, body))
    chips += [c.box("p", (0.0016, 0.0030, 0.0012), (x, 0.0215, F + 0.0006), au, body) for x in (-0.0022, 0.0022)]
    chips += [c.box("p", (0.0030, 0.0014, 0.0010), (x, 0.0290, F + 0.0005), bk, body) for x in (-0.040, -0.012, 0.018)]
    J("chips", chips)

    # Runder Aufkleber mit Fragezeichen (keine Schrift), klebt quer über zwei Chips
    sx, sy, sz = 0.0470, 0.0200, F + 0.0030
    c.cylinder("sticker", 0.0078, 0.0005, (sx, sy, sz + 0.00025), pa, body, axis="z", segments=10)
    q = [((0.0000, 0.0046), (0.0054, 0.0014)), ((-0.0021, 0.0035), (0.0014, 0.0020)),
         ((0.0021, 0.0028), (0.0014, 0.0034)), ((0.0009, 0.0011), (0.0036, 0.0014)),
         ((-0.0003, -0.0005), (0.0014, 0.0030)), ((-0.0003, -0.0042), (0.0017, 0.0017))]
    flat([rect(sx + dx, sy + dy, w, h) for (dx, dy), (w, h) in q], bk, sz + 0.0007, "question_mark")

    teile.defekt(body, scorch=[((0.03, 0.018, F + 0.0032), "z", 0.006)], smoke=(0.03, 0.05, 0), smoke_size=0.012)
    bpy.context.view_layer.update()
    part_anims(body, tilt=(0, 0, 8))


c.run(build, NAME, "parts", size=(0.133, 0.034, 0.008), budget=600)
