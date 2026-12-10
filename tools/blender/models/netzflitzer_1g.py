import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import teile  # noqa: E402
"""Nr. 14 – Netzwerkkarte „Netzflitzer 1G“ (MODELLE.md 3.4, 4.1). Budget 800."""
import bpy

NAME = "netzflitzer_1g"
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
    gr, dk, cr, bk, au = (c.mat(n) for n in ("platine_gruen", "platine_dunkel", "chrom", "plastik_schwarz", "gold"))
    F = T / 2  # +X-Fläche der Platine (Bauteilseite)

    def B(size, pos, m, **k):
        return c.box("p", size, pos, m, body, **k)

    def flat(quads, m, axis, at):
        """Flache Aufdrucke: axis='x' -> Punkte (z, y) bei x=at; axis='z' -> Punkte (x, y) bei z=at.
        Die Normale zeigt in Richtung des Vorzeichens von at."""
        v = [((at, y, a) if axis == "x" else (a, y, at)) for q in quads for a, y in q]
        o = c.mesh_from_pydata("p", v, [tuple(range(i * 4, i * 4 + 4)) for i in range(len(quads))], m, body)
        want = c.G(*((1, 0, 0) if axis == "x" else (0, 0, 1))) * at
        for p in o.data.polygons:  # recalc_face_normals rät bei offenen Flächen
            if p.normal.dot(want) < 0:
                p.flip()
        return o

    def rect(a, y, w, h):
        return [(a - w / 2, y - h / 2), (a + w / 2, y - h / 2), (a + w / 2, y + h / 2), (a - w / 2, y + h / 2)]

    def line(pts, w=0.0012):
        out = []
        for (a0, y0), (a1, y1) in zip(pts, pts[1:]):
            da, dy = a1 - a0, y1 - y0
            ln = (da * da + dy * dy) ** 0.5
            na, ny = -dy / ln * w / 2, da / ln * w / 2
            out.append([(a0 + na, y0 + ny), (a1 + na, y1 + ny), (a1 - na, y1 - ny), (a0 - na, y0 - ny)])
        return out

    # Platine (0,065 hoch) als Umriss mit x1-Kontaktzunge und Kerbe; Pivot = Mitte Zunge unten
    out = [(-0.027, 0), (-0.012, 0), (-0.012, 0.006), (-0.009, 0.006), (-0.009, 0), (0.027, 0), (0.027, 0.008),
           (0.0595, 0.008), (0.0595, 0.059), (0.0535, 0.065), (-0.0630, 0.065), (-0.0630, 0.008), (-0.027, 0.008)]
    n = len(out)
    c.mesh_from_pydata("pcb", [(F, y, z) for z, y in out] + [(-F, y, z) for z, y in out],
                       [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] +
                       [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], gr, body)
    pins = [rect(-0.0252 + i * 0.0030, 0.0036, 0.0019, 0.0060) for i in range(18) if not -0.0140 < -0.0252 + i * 0.0030 < -0.0070]
    J("contacts", [flat(pins, au, "x", F + 0.0002), flat(pins, au, "x", -F - 0.0002)])

    # Slotblech (0,10 hoch) an -Z: Zunge unten, Schraublasche mit U-Kerbe oben, Lüftungsschlitze
    ZB = -0.06375
    br = [c.box("p", (0.020, 0.0885, 0.0015), (0.005, 0.010, ZB), cr, body, origin="bottom"),
          c.box("p", (0.011, 0.010, 0.0015), (0.005, 0, ZB), cr, body, origin="bottom"),
          c.box("p", (0.020, 0.0015, 0.0045), (0.005, 0.0985, -0.06225), cr, body, origin="bottom")]
    br += [c.box("p", (0.006, 0.0015, 0.0065), (0.005 + s * 0.007, 0.0985, -0.05675), cr, body, origin="bottom") for s in (-1, 1)]
    vents = [rect(0.005, 0.046 + i * 0.0075, 0.013, 0.0034) for i in range(6)]
    br += [flat(vents, bk, "z", ZB - 0.00095), flat(vents, bk, "z", ZB + 0.00095)]
    J("bracket", br)

    # RJ45-Buchse: Blechgehäuse, schaut 1,8 mm durchs Blech; Öffnung mit Kontakten und Rastnut, 2 LEDs
    jx, jy, ZJ = F + 0.00675, 0.0262, -0.0663
    J("jack", [B((0.0135, 0.0135, 0.0223), (jx, jy, -0.05515), cr),
               B((0.0105, 0.0072, 0.0006), (jx, jy - 0.0016, ZJ), bk),
               B((0.0045, 0.0018, 0.0006), (jx, jy - 0.0058, ZJ), bk),
               B((0.0080, 0.0014, 0.0010), (jx, jy + 0.0008, ZJ), au)])
    for name, kind, dx in (("led_link", "power", -0.0042), ("led_act", "disk", 0.0042)):
        B((0.0034, 0.0024, 0.0012), (jx + dx, jy + 0.0047, ZJ), c.mat_led(kind)).name = name
        g = B((0.0034 * 1.15, 0.0024 * 1.15, 0.0012 * 1.15), (jx + dx, jy + 0.0047, ZJ), c.mat_glow(c.LED[kind][1]))
        g.name, g.scale = name + "_glow", (0, 0, 0)

    # Bauteile: Controller, Übertrager, Speicherbaustein, Spannungsregler, Quarz, Elkos, SMD-Kleinkram
    cy, cz = 0.040, 0.018
    parts = [B((0.0022, 0.021, 0.021), (F + 0.0011, cy, cz), bk),
             B((0.0050, 0.0125, 0.0190), (F + 0.0025, 0.0500, -0.0300), bk),             # Übertrager
             B((0.0018, 0.0050, 0.0065), (F + 0.0009, 0.0170, 0.0450), bk),              # Speicherbaustein
             B((0.0030, 0.0080, 0.0075), (F + 0.0015, 0.0560, 0.0440), bk),              # Spannungsregler
             c.cylinder("p", 0.0030, 0.0065, (F, 0.0200, -0.0330), bk, body, axis="x", origin="bottom", segments=8),
             c.cylinder("p", 0.0030, 0.0065, (F, 0.0440, 0.0465), bk, body, axis="x", origin="bottom", segments=8)]
    parts += [B((0.0012, 0.0016, 0.0030), (F + 0.0006, y, z), au) for y, z in
              ((0.0580, 0.0050), (0.0580, 0.0110), (0.0240, -0.0180), (0.0240, -0.0120), (0.0300, 0.0420), (0.0140, -0.0420))]
    J("chips", parts)
    met = [B((0.0010, 0.0090, 0.0080), (F + 0.0035, 0.0580, 0.0440), cr),                # Kühlfahne des Reglers
           c.cylinder("p", 0.0022, 0.0100, (F + 0.0022, 0.0600, 0.0260), cr, body, axis="z", segments=6),  # Quarz
           c.cylinder("p", 0.0022, 0.0004, (F + 0.0067, 0.0200, -0.0330), cr, body, axis="x", segments=6),
           c.cylinder("p", 0.0022, 0.0004, (F + 0.0067, 0.0440, 0.0465), cr, body, axis="x", segments=6)]
    # kleiner Kühlkörper auf dem Controller; die Rippen bilden einen dezenten Irokesen-Kamm
    met.append(B((0.0018, 0.017, 0.017), (F + 0.0031, cy, cz), cr))
    for i, h in enumerate((0.0040, 0.0058, 0.0074, 0.0058, 0.0040)):
        met.append(B((h, 0.017, 0.0020), (F + 0.0040 + h / 2, cy, cz - 0.0075 + i * 0.00375), cr))
    J("heatsink_mohawk", met)

    # dezente Leiterbahnen: Controller -> Kontaktleiste, Controller -> Übertrager -> Buchse
    tr = []
    for i in range(5):
        tr += line([(0.010 + i * 0.004, 0.0295), (0.010 + i * 0.004, 0.0190), (0.002 + i * 0.004, 0.0110), (0.002 + i * 0.004, 0.0075)])
    for i in range(4):
        tr += line([(0.0075, 0.0340 + i * 0.0035), (-0.0080, 0.0340 + i * 0.0035), (-0.0140, 0.0460 + i * 0.002), (-0.0205, 0.0460 + i * 0.002)])
    for i in range(4):
        tr += line([(-0.0395, 0.0460 + i * 0.002), (-0.0470, 0.0460 + i * 0.002), (-0.0520, 0.0400 + i * 0.002 - 0.0045)])
    J("traces", [flat(tr, dk, "x", F + 0.0002)])

    teile.defekt(body, scorch=[((F + 0.0125, 0.04, 0.018), "x", 0.008)], smoke=(0.02, 0.09, 0.018), smoke_size=0.012)
    bpy.context.view_layer.update()
    part_anims(body)


c.run(build, NAME, "parts", size=(0.020, 0.100, 0.125), budget=800)
