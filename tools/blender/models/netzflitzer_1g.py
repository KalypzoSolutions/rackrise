import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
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

    # Platine (0,065 hoch) + Gold-Kontaktleiste mit Kerbe; Pivot = Mitte Leiste unten
    c.box("pcb", (T, 0.057, 0.1225), (0, 0.008, -0.00175), gr, body, origin="bottom")
    J("contacts", [c.box("p", (T, 0.008, 0.015), (0, 0, -0.0195), au, body, origin="bottom"),
                   c.box("p", (T, 0.008, 0.036), (0, 0, 0.009), au, body, origin="bottom")])

    # Slotblech (0,10 hoch) an -Z, leicht krumm, mit Lasche oben
    br = [c.box("p", (0.020, 0.100, 0.0015), (0.005, 0, -0.06375), cr, body, origin="bottom"),
          c.box("p", (0.020, 0.0015, 0.010), (0.005, 0.0985, -0.058), cr, body, origin="bottom")]
    J("bracket", br)

    # Netzwerkbuchse, schaut 1 mm durchs Blech
    J("jack", [B((0.0135, 0.0125, 0.020), (0.0080, 0.026, -0.0555), bk),
               B((0.0085, 0.0035, 0.0006), (0.0080, 0.0285, -0.0657), au)])
    c.led("led_link", "power", 0.0022, (0.0040, 0.042, -0.0645), body, axis="z", depth=0.003)
    c.led("led_act", "disk", 0.0022, (0.0115, 0.042, -0.0645), body, axis="z", depth=0.003)

    # Chip mit Irokesen-Kühlkörper: Klotz + 5 Stacheln als Kamm obenauf
    cy, cz = 0.038, 0.014
    J("chip", [B((0.0040, 0.024, 0.026), (F + 0.0020, cy, cz), bk, bevel=0.0008),
               B((0.0024, 0.006, 0.003), (F + 0.0012, 0.016, -0.020), bk),
               B((0.0024, 0.003, 0.007), (F + 0.0012, 0.058, 0.044), bk),
               c.cylinder("p", 0.0032, 0.007, (F, 0.052, -0.018), bk, body, axis="x", origin="bottom", segments=8),
               c.cylinder("p", 0.0028, 0.006, (F, 0.018, 0.046), bk, body, axis="x", origin="bottom", segments=8)])
    x0, x1, yt = F + 0.0040, F + 0.0100, cy + 0.010
    hs = [B((0.0060, 0.020, 0.022), (x0 + 0.0030, cy, cz), cr, bevel=0.0008)]
    for i, h in enumerate((0.009, 0.013, 0.016, 0.014, 0.010)):  # Kamm obenauf, nach hinten gekämmt
        z = cz - 0.0088 + i * 0.0044
        v = [(x0, yt, z - 0.0022), (x0, yt, z + 0.0022), (x1, yt, z + 0.0022), (x1, yt, z - 0.0022),
             ((x0 + x1) / 2, yt + h, z - 0.004)]
        hs.append(c.mesh_from_pydata("p", v, [(3, 2, 1, 0), (0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], cr, body))
    J("heatsink_mohawk", hs)

    # dicke Leiterbahnen vom Chip zur Kontaktleiste
    J("traces", [B((0.0004, 0.016, 0.0030), (F + 0.0002, 0.018, 0.004 + i * 0.008), dk, rot=(12 - 12 * i, 0, 0))
                 for i in range(3)])

    bpy.context.view_layer.update()
    part_anims(body)


c.run(build, NAME, "parts", size=(0.020, 0.100, 0.125), budget=800)
