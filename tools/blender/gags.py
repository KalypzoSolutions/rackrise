"""Gags der Gehäuse-Varianten (MODELLE.md 4.10). Jeder Gag baut in `body` (Gehäuse-Koordinaten: Pivot Mitte unten,
Front +Z, offene Seite -X, Oberkante y = 0,50) und wird von Gehäuse und fertigem Server gemeinsam genutzt."""
import math

import common as c
import teile as t

TOP = 0.50


def cobweb(body):
    """Spinnweben in der oberen vorderen Ecke rechts plus Staubschicht oben (Kellerkasten)."""
    w = c.mat("papier")
    x0, y0, z0 = 0.11, TOP, 0.24
    threads = []
    for a in (0, 30, 60, 90):
        r = math.radians(a)
        threads.append(c.tube("p", [(x0, y0, z0), (x0 + 0.001, y0 - 0.07 * math.sin(r), z0 - 0.07 * math.cos(r))],
                              0.0007, material=w, parent_obj=body, segments=4, smooth_steps=1))
    for d in (0.025, 0.05):
        pts = [(x0 + 0.001, y0 - d * math.sin(math.radians(a)), z0 - d * math.cos(math.radians(a))) for a in range(0, 91, 30)]
        threads.append(c.tube("p", pts, 0.0006, material=w, parent_obj=body, segments=4, smooth_steps=2))
    t.J("cobweb", threads)
    c.box("dust", (0.16, 0.002, 0.3), (-0.01, TOP + 0.001, -0.02), c.mat("rauch_grau"), body, rot=(0, 4, 0))


def spoiler(body):
    """Heckspoiler hinten oben und Rennstreifen (Blechkiste 3000)."""
    rot, gelb = c.mat("rot"), c.mat("kaese")
    t.J("spoiler", [*[c.box("p", (0.008, 0.008, 0.012), (x, TOP + 0.004, -0.2), rot, body, rot=(-15, 0, 0)) for x in (-0.07, 0.07)],
                    c.box("p", (0.2, 0.004, 0.05), (0, TOP + 0.007, -0.205), rot, body, rot=(2, 0, 0))])
    for x in (-0.03, 0.03):
        c.box(f"stripe_{'l' if x < 0 else 'r'}", (0.018, 0.0015, 0.4), (x, TOP + 0.0008, 0.0), gelb, body)


def battlements(body):
    """Burgzinnen rundum auf dem Dach (Turmbau)."""
    g = c.mat("blech_grau")
    merl = []
    for i in range(5):
        x = -0.09 + i * 0.045
        merl += [c.box("p", (0.024, 0.008, 0.012), (x, TOP + 0.004, s * 0.233), g, body) for s in (-1, 1)]
    for i in range(1, 10):
        z = -0.233 + i * 0.0466
        merl += [c.box("p", (0.012, 0.008, 0.024), (s * 0.104, TOP + 0.004, z), g, body) for s in (-1, 1)]
    t.J("battlements", merl, smooth=False)


def sticky_note(body):
    """Schiefer Klebezettel vorn (HS8): eigentlich steht drauf „NICHT ZIEHEN“, aber ohne Schrift."""
    c.box("sticky_note", (0.05, 0.05, 0.0012), (0.04, 0.36, 0.2545), c.mat("kaese"), body, rot=(0, 0, 9))
    t.J("sticky_scribble", [c.box("p", (0.03, 0.002, 0.0006), (0.04, 0.37 - 0.009 * i, 0.2557), c.mat("rot"), body, rot=(0, 0, 9 + 4 * (i % 2)))
                            for i in range(3)], smooth=False)


# --- Mainboards (Board-Koordinaten: Platine in XZ, Oberseite y = 0,002) -------------------------------------
BT = 0.002


def price_sticker(body):
    """Roter Rabatt-Aufkleber (−50 %, ohne Schrift) und mit Klebeband fixierte Knopfzelle (Sparbrett)."""
    c.cylinder("price_sticker", 0.014, 0.0006, (-0.03, BT + 0.0003, -0.02), c.mat("rot"), body, segments=12)
    t.J("price_marks", [c.box("p", (0.016, 0.0004, 0.0025), (-0.03, BT + 0.0008, -0.02 + d), c.mat("papier"), body, rot=(0, 20, 0))
                        for d in (-0.004, 0.004)], smooth=False)
    c.box("coin_tape", (0.03, 0.0006, 0.008), (-0.0615, BT + 0.0047, 0.03), c.mat("klebeband"), body, rot=(0, 25, 0))


def clothespin(body):
    """Wäscheklammer hält den abgebrochenen Clip des letzten RAM-Slots (Werkelbrett)."""
    x, z = 0.1305, 0.036 + 0.0095 * 7
    holz = c.mat("holz_hell")
    t.J("clothespin", [c.box("p", (0.006, 0.03, 0.003), (x, BT + 0.015, z + s * 0.002), holz, body, rot=(s * 6, 0, 0)) for s in (-1, 1)]
        + [c.cylinder("p", 0.0025, 0.008, (x, BT + 0.015, z), c.mat("chrom"), body, axis="x", segments=6)])


def heart(body, at=(-0.08, 0.012), size=0.02, name="heart"):
    """Herzförmiger Chipsatz-Kühler (Doppelherz): Herz-Umriss als Prisma auf dem Kühlblock."""
    import math as m
    pts = []
    for i in range(16):
        a = 2 * m.pi * i / 16
        x = 16 * m.sin(a) ** 3
        z = 13 * m.cos(a) - 5 * m.cos(2 * a) - 2 * m.cos(3 * a) - m.cos(4 * a)
        pts.append((at[0] + x / 17 * size, BT + 0.008, at[1] - z / 17 * size))  # Spitze zeigt nach −Z
    t.prism(name, pts, (0, 0.004, 0), c.mat("rot"), body)


def tie(body):
    """Krawatte auf der I/O-Abdeckung (Profibrett) und Abdeckung mit Goldstreifen."""
    an, gold = c.mat("anthrazit"), c.mat("gold")
    c.box("io_shroud", (0.13, 0.036, 0.03), (0.075, BT + 0.018, -0.1075), an, body)
    c.box("shroud_stripe", (0.13, 0.002, 0.004), (0.075, BT + 0.037, -0.1), gold, body)
    # Krawatte hängt an der Vorderseite (+Z) der Abdeckung herunter: Knoten oben, Spitze unten
    pts = [(0.0, 0.0), (0.004, -0.004), (0.003, -0.008), (0.008, -0.026), (0.0, -0.031), (-0.008, -0.026), (-0.003, -0.008), (-0.004, -0.004)]
    t.prism("tie", [(0.04 + x, BT + 0.035 + y, -0.0925) for x, y in pts], (0, 0, 0.0012), c.mat("rot"), body)


def twin_faces(body):
    """Zwei gleiche Chipsatz-Kühler mit Knopfaugen (Zwillingswerk)."""
    for k, x in enumerate((-0.08, 0.03)):
        c.box(f"twin_{k}", (0.032, 0.006, 0.032), (x, BT, 0.012), c.mat("chrom"), body, origin="bottom")
        for e in (-0.007, 0.007):
            c.cylinder(f"twin_{k}_eye_{'l' if e < 0 else 'r'}", 0.0035, 0.0015, (x + e, BT + 0.0068, 0.016), c.mat("plastik_schwarz"), body,
                       segments=8)
        c.box(f"twin_{k}_mouth", (0.012, 0.001, 0.002), (x, BT + 0.0065, 0.004), c.mat("plastik_schwarz"), body)
