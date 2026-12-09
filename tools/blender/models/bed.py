import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 37 bed – Einzelbett für die Garagenecke (MODELLE.md 4.8). 0,95 × 0,75 × 2,05 m (Kopfteil 0,75, Matratze 0,45),
Pivot Mitte unten, Kopfende bei −Z."""
import math

W, D = 0.95, 2.05
MAT_TOP = 0.45
ZP = D / 2 - 0.03   # Pfostenmitte


def blanket(root):
    """Zerknüllte Decke über dem Fußteil: Gitter mit festen Wellen, Ränder hängen seitlich herunter."""
    nx, nz, z0, z1 = 14, 18, -0.25, 0.96
    verts, faces = [], []
    for j in range(nz + 1):
        z = z0 + (z1 - z0) * j / nz
        for i in range(nx + 1):
            x = -0.487 + 0.974 * i / nx
            y = (MAT_TOP + 0.045 + 0.03 * math.sin(11 * x + 4 * z) * math.cos(9 * z + 1) + 0.015 * math.sin(23 * x - 17 * z)
                 + 0.10 * math.exp(-((x - 0.15) ** 2 + (z - 0.15) ** 2) / 0.03)       # Knäuel
                 + 0.04 * math.exp(-((x + 0.2) ** 2 + (z - 0.6) ** 2) / 0.02))
            if i in (0, nx):
                y = 0.31 + 0.03 * math.sin(11 * z)          # Saum hängt über die Seitenwange
            elif j in (0, nz):
                y = MAT_TOP + 0.002                          # Kanten liegen auf der Matratze auf
            x += 0.02 * math.sin(5 * z) if j == 0 and 0 < i < nx else 0
            verts.append((x, y, z + (0.05 * math.sin(6 * x) if j == 0 else 0)))
    for j in range(nz):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + nx + 1, a + nx + 2, a + 1))
    o = c.mesh_from_pydata("blanket", verts, faces, c.mat("rot"), root, smooth=True)
    me = o.data
    if sum(p.normal.z for p in me.polygons) < 0:  # offene Fläche: Normalen müssen nach oben zeigen
        me.flip_normals()
    return o


def build():
    root = c.root("bed")
    light, dark, sheet, white, red = (c.mat(n) for n in ("holz_hell", "holz_dunkel", "haus_blau", "kerze", "rot"))
    # Pfosten: Kopf hoch, Fuß niedrig
    for sx in (-1, 1):
        n = "l" if sx < 0 else "r"
        c.box(f"post_head_{n}", (0.06, 0.75, 0.06), (sx * (W / 2 - 0.03), 0, -ZP), dark, root, origin="bottom")
        c.box(f"post_foot_{n}", (0.06, 0.50, 0.06), (sx * (W / 2 - 0.03), 0, ZP), dark, root, origin="bottom")
        c.box(f"rail_{n}", (0.03, 0.16, D - 0.12), (sx * (W / 2 - 0.015), 0.14, 0), light, root, origin="bottom")
    c.box("headboard", (W - 0.12, 0.50, 0.03), (0, 0.22, -ZP), light, root, origin="bottom")
    c.box("footboard", (W - 0.12, 0.32, 0.03), (0, 0.14, ZP), light, root, origin="bottom")
    c.box("slats", (W - 0.06, 0.02, D - 0.12), (0, 0.26, 0), dark, root, origin="bottom")
    c.box("mattress", (W - 0.07, MAT_TOP - 0.28, D - 0.10), (0, 0.28, 0), sheet, root, origin="bottom", bevel=0.03, bevel_segments=3)
    c.sphere("pillow", 0.1, (0.03, MAT_TOP + 0.045, -0.76), white, root, rot=(0, 9, 0), scale=(2.7, 0.6, 1.7))
    blanket(root)
    # Gag 1: Server-Aufkleber am Kopfteil (roter Tower mit drei Schlitzen auf weißem Sticker)
    zs = -ZP + 0.015
    st = [c.box("sticker", (0.13, 0.15, 0.002), (0, 0, 0), white),
          c.box("sticker_server", (0.06, 0.10, 0.002), (0, 0, 0.001), red)]
    st += [c.box("sticker_slot", (0.04, 0.008, 0.002), (0, 0.03 - i * 0.02, 0.002), white) for i in range(3)]
    c.place(c.join("sticker", st), (-0.22, 0.63, zs + 0.001), (0, 0, 11), root)
    # Gag 2: Socke hängt über dem Fußteil
    c.tube("sock", [(0.24, 0.36, ZP + 0.035), (0.24, 0.45, ZP + 0.03), (0.24, 0.50, ZP), (0.245, 0.475, ZP - 0.04), (0.29, 0.47, ZP - 0.07)],
           0.02, material=white, parent_obj=root)
    c.sphere("sock_toe", 0.024, (0.29, 0.47, ZP - 0.07), red, root)


c.run(build, "bed", "furniture", size=(W, 0.75, D), budget=3000)
