import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 10 heavy_shelf – Schwerlastregal (MODELLE.md 4.3). 1,0 × 1,8 × 0,5 m, Pivot Mitte unten."""
import math

TOPS = (0.08, 0.64, 1.20, 1.76)      # Oberkanten der Böden
XS = (-0.33, 0.0, 0.33)              # Stellplätze links -> rechts
BOARD_H = 0.03
LEAN = 1.8                           # Grad: das ganze Gestell hängt nach rechts
SAG_LEVEL, SAG = 2, 0.018            # dieser Boden hängt durch (nur Unterseite + Traverse)
# Stütze: (sx, sz, Neigung nach +X in Grad, Neigung nach +Z in Grad)
POSTS = {"fl": (-1, 1, 1.5, 0.8), "bl": (-1, -1, 2.0, -0.6),
         "fr": (1, 1, 2.2, -0.7), "br": (1, -1, 3.0, 0.5)}
PX, PZ, PT = 0.455, 0.215, 0.04       # Stützen-Mitte (auf halber Höhe) und Dicke


def shift(y):
    """Seitlicher Versatz des schiefen Gestells auf Höhe y."""
    return math.tan(math.radians(LEAN)) * (y - 0.9)


def plank(name, w, h, d, material, sag=0.0, top_flat=True, n=8):
    """Brett, Ursprung = Mitte der Oberseite. Unterseite hängt um sag durch;
    die Oberseite bleibt bei top_flat waagerecht (Stellfläche)."""
    verts, faces = [], []
    for i in range(n + 1):
        t = i / n
        s = sag * (1 - (2 * t - 1) ** 2)
        x = -w / 2 + w * t
        top = 0.0 if top_flat else -s
        verts += [(x, top, d / 2), (x, top, -d / 2), (x, -h - s, -d / 2), (x, -h - s, d / 2)]
    for i in range(n):
        a, b = 4 * i, 4 * i + 4
        faces += [(a + k, a + (k + 1) % 4, b + (k + 1) % 4, b + k) for k in range(4)]
    faces += [(0, 1, 2, 3), tuple(4 * n + k for k in range(4))]
    return c.mesh_from_pydata(name, verts, faces, material)


def post(key, body):
    sx, sz, lean_x, lean_z = POSTS[key]
    orange, dark = c.mat("regal_orange"), c.mat("plastik_schwarz")
    parts = [c.box(f"post_{key}", (PT, 1.8, PT), (0, 0, 0), orange)]
    # Lochmuster: aussen/innen seitlich, vorn nur bei den vorderen Stützen
    for i in range(12):
        y = -0.77 + i * 0.14
        for side in (-1, 1):
            parts.append(c.box("hole", (0.004, 0.04, 0.014), (side * PT / 2, y, 0), dark))
        if sz > 0:
            parts.append(c.box("hole", (0.014, 0.04, 0.004), (0, y, PT / 2), dark))
    if key == "fr":  # mit Gaffa geflickt
        tape = c.mat("klebeband")
        parts.append(c.box("tape", (0.052, 0.09, 0.052), (0, 0.13, 0), tape, rot=(0, 0, 7)))
        parts.append(c.box("tape", (0.056, 0.05, 0.056), (0.002, 0.18, 0), tape, rot=(0, 0, -9)))
        parts.append(c.box("tape", (0.05, 0.03, 0.058), (0, 0.06, 0), tape, rot=(0, 0, 14)))
    o = c.join(f"post_{key}", parts)
    c.place(o, (sx * PX, 0.9, sz * PZ), (lean_z, 0, -lean_x), body)
    # Fussplatte dort, wo die schiefe Stütze den Boden trifft
    fx = sx * PX - 0.9 * math.tan(math.radians(lean_x))
    fz = sz * PZ - 0.9 * math.tan(math.radians(lean_z))
    c.box(f"foot_{key}", (0.05, 0.012, 0.05), (fx, 0, fz), dark, body, origin="bottom")


def build():
    root = c.root("heavy_shelf")
    body = c.empty("body", parent=root, size=0.1)   # wobble bewegt nur body
    orange, span = c.mat("regal_orange"), c.mat("spanplatte")

    for key in POSTS:
        post(key, body)

    slots = []
    for e, top in enumerate(TOPS):
        sag = SAG if e == SAG_LEVEL else 0.0
        sx = shift(top)
        board = plank(f"board_{e}", 0.92, BOARD_H, 0.48, span, sag)
        c.place(board, (sx, top, 0), parent_obj=body)
        for side, z in (("front", 0.23), ("back", -0.23)):
            beam = plank(f"beam_{e}_{side}", 0.92, 0.05, 0.02, orange, sag, top_flat=False)
            c.place(beam, (sx, top - BOARD_H, z), parent_obj=body)
        for p, x in enumerate(XS):
            slots.append(c.empty(f"shelf_slot_{e}_{p}", (x, top, 0), parent=body))
    assert len(slots) == 12

    # Kreuzstrebe hinten
    for i, a in enumerate((27, -27)):
        c.box(f"brace_{i}", (0.99, 0.025, 0.006), (shift(0.92), 0.92, -0.238), orange, body,
              rot=(0, 0, a))

    # vergessener Karton oben (eigener Node: das Spiel kann ihn ausblenden, wenn
    # auf Ebene 3 Server stehen)
    k = c.box("forgotten_box", (0.30, 0.12, 0.24), (0, 0, 0), c.mat("karton"), origin="bottom",
              bevel=0.006)
    t1 = c.box("tape", (0.302, 0.003, 0.05), (0, 0.12, 0), c.mat("klebeband"))
    t2 = c.box("tape", (0.05, 0.05, 0.003), (0, 0.097, 0.12), c.mat("klebeband"))
    k = c.join("forgotten_box", [k, t1, t2])
    c.place(k, (-0.2, TOPS[3], 0.02), (0, 14, 0), body)

    # wobble 0,8 s: ±2° um die Bodenkante, schwingt 2× nach
    with c.Anim("wobble", 0.8) as a:
        a.rest(body, 0.0)
        for t, deg in ((0.125, 2.0), (0.29, -2.0), (0.46, 1.1), (0.58, -0.6), (0.71, 0.25)):
            # Anheben, damit die Kante am Boden bleibt statt einzutauchen
            a.key(body, t, loc=(0, 0.5 * math.sin(math.radians(abs(deg))), 0), rot=(0, 0, deg),
                  scale=(1, 1, 1))
        a.rest(body, 0.8)


c.run(build, "heavy_shelf", "furniture", size=(1.0, 1.8, 0.5), budget=2500)
