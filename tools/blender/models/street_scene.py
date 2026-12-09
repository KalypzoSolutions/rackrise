import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import random
import bpy

# MODELLE.md 28: Comic-Vorstadt vor der Garage. Pivot = Mitte Garagen-Fußboden (wie garage_room), Tor bei z = +3,
# Einfahrt (aus garage_room) bis z = +6. Alles leicht schief (D-008). Nachts leuchtende Teile hängen unter `lights_night`.
rnd = random.Random(7)
SIDEWALK = (6.0, 8.0)       # Bürgersteig vor der Garage
ROAD = (8.2, 15.2)          # Fahrbahn
FAR_WALK = (15.4, 17.4)     # Bürgersteig gegenüber
HOUSE_Z = 25.0              # Hausmitte gegenüber


def tilt():
    return (rnd.uniform(-1.5, 1.5), rnd.uniform(-3, 3), rnd.uniform(-1.5, 1.5))


def house(i, x, z, color, roof, night, facing=180, width=8.0, depth=7.0, height=5.0, dish=False, plate=False):
    h = c.empty(f"house_{i}", (x, 0, z), c.empty_root)
    c.place(h, (x, 0, z), (0, facing + rnd.uniform(-2, 2), 0))
    c.box(f"house_{i}_walls", (width, height, depth), (0, 0, 0), c.mat(color), h, origin="bottom", bevel=0.08)
    # Satteldach als Prisma, etwas überstehend und schief
    w2, d2, rh = width / 2 + 0.4, depth / 2 + 0.4, 2.4
    verts = [(-w2, height, -d2), (w2, height, -d2), (w2, height, d2), (-w2, height, d2), (-w2, height + rh, 0.15), (w2, height + rh, -0.1)]
    faces = [(0, 1, 2, 3), (3, 2, 5, 4), (1, 0, 4, 5), (0, 3, 4), (2, 1, 5)]
    c.mesh_from_pydata(f"house_{i}_roof", verts, faces, c.mat(roof), h)
    c.box(f"house_{i}_chimney", (0.5, 1.4, 0.5), (width * 0.25, height + 1.3, -0.8), c.mat("bordstein"), h, rot=(0, 0, 4))
    front = depth / 2 + 0.02
    c.box(f"house_{i}_door", (1.0, 2.1, 0.08), (0, 0, front), c.mat("holz_dunkel"), h, origin="bottom")
    for k, (wx, wy) in enumerate(((-2.4, 1.0), (2.4, 1.0), (-2.4, 3.2), (2.4, 3.2), (0, 3.2))):
        c.box(f"house_{i}_window_{k}", (1.2, 1.1, 0.06), (wx, wy, front), c.mat("fenster"), h, origin="bottom")
        c.box(f"house_{i}_frame_{k}", (1.36, 0.1, 0.12), (wx, wy - 0.05, front + 0.02), c.mat("haus_weiss"), h, origin="bottom")
        if (i + k) % 3 != 0:  # nicht jedes Fenster ist abends hell
            lit = c.box(f"house_{i}_lit_{k}", (1.1, 1.0, 0.02), (wx, wy + 0.05, front + 0.045), c.mat_glow("window"), h, origin="bottom")
            bpy.context.view_layer.update()
            world = lit.matrix_world.copy()
            lit.parent = night  # nachts sichtbar; Weltlage bleibt
            lit.matrix_parent_inverse.identity()
            lit.matrix_world = world
    if dish:
        c.cylinder(f"house_{i}_dish", 0.45, 0.08, (width * 0.3, height + 1.0, depth / 2 - 0.3), c.mat("haus_weiss"), h, rot=(55, 0, 0), segments=16)
    if plate:
        c.box(f"house_{i}_bell_plate", (0.22, 0.12, 0.03), (0.75, 1.3, front + 0.03), c.mat("gold"), h)  # Kalles Klingelschild „K. Kabel“
    # Vorgarten: Zaun, Hecke, Briefkasten, Weg
    garden = depth / 2 + 3.6
    c.box(f"house_{i}_path", (1.2, 0.03, 3.6), (0, 0, depth / 2 + 1.8), c.mat("gehweg"), h, origin="bottom")
    for side in (-1, 1):
        for p in range(6):
            px = side * (1.2 + p * 0.55)
            c.box(f"house_{i}_picket_{side}_{p}", (0.09, 0.9, 0.05), (px, 0, garden), c.mat("haus_weiss"), h, origin="bottom", rot=tilt())
        c.box(f"house_{i}_rail_{side}", (3.2, 0.07, 0.04), (side * 2.6, 0.6, garden), c.mat("haus_weiss"), h)
        c.sphere(f"house_{i}_hedge_{side}", 0.9, (side * (width / 2 - 0.6), 0.6, depth / 2 + 1.2), c.mat("baumkrone"), h, scale=(1.4, 0.8, 0.9))
    c.box(f"house_{i}_mailbox_post", (0.08, 1.0, 0.08), (1.0, 0, garden + 0.3), c.mat("holz_dunkel"), h, origin="bottom")
    c.box(f"house_{i}_mailbox", (0.32, 0.24, 0.42), (1.0, 1.0, garden + 0.3), c.mat("rot"), h, origin="bottom", bevel=0.05, bevel_segments=2)


def tree(name, x, z, scale=1.0):
    t = c.empty(name, (x, 0, z), c.empty_root)
    c.cylinder(f"{name}_trunk", 0.18 * scale, 2.4 * scale, (0, 1.2 * scale, 0), c.mat("holz_dunkel"), t, segments=8, rot=tilt())
    for k in range(3):
        c.sphere(f"{name}_crown_{k}", (1.1 + 0.3 * k) * scale,
                 (rnd.uniform(-0.6, 0.6) * scale, (2.8 + 0.7 * k) * scale, rnd.uniform(-0.6, 0.6) * scale),
                 c.mat("baumkrone" if k % 2 == 0 else "rasen_dunkel"), t, segments=10, rings=7)
    return t


def lamp_post(i, x, z, night):
    p = c.empty(f"lamp_post_{i}", (x, 0, z), c.empty_root)
    c.cylinder(f"lamp_post_{i}_pole", 0.07, 4.2, (0, 2.1, 0), c.mat("plastik_schwarz"), p, segments=8, rot=(0, 0, rnd.uniform(-2, 2)))
    c.box(f"lamp_post_{i}_arm", (0.08, 0.08, 0.9), (0, 4.15, 0.4), c.mat("plastik_schwarz"), p)
    c.cylinder(f"lamp_post_{i}_head", 0.28, 0.25, (0, 4.05, 0.85), c.mat("plastik_schwarz"), p, segments=12, radius_top=0.1)
    c.cylinder(f"lamp_post_{i}_bulb", 0.18, 0.06, (0, 3.92, 0.85), c.mat("kerze"), p, segments=12)
    glow = c.cylinder(f"lamp_post_{i}_glow", 0.2, 0.07, (x, 3.91, z + 0.85), c.mat_glow("window"), night, segments=12)
    c.empty(f"anchor_lamp_light_{i}", (x, 3.7, z + 0.85), c.empty_root)  # hier setzt das Spiel nachts ein Licht
    return glow


def car(x, z):
    k = c.empty("car", (x, 0, z), c.empty_root)
    c.place(k, (x, 0, z), (0, 92, 0))
    c.box("car_body", (1.8, 0.7, 4.0), (0, 0.35, 0), c.mat("auto_rot"), k, origin="bottom", bevel=0.2, bevel_segments=3)
    c.box("car_cabin", (1.6, 0.65, 2.0), (0, 1.0, -0.2), c.mat("auto_rot"), k, origin="bottom", bevel=0.25, bevel_segments=3)
    c.box("car_windows", (1.62, 0.45, 1.7), (0, 1.1, -0.2), c.mat("fenster"), k, origin="bottom", bevel=0.15, bevel_segments=2)
    for n, (wx, wz) in enumerate(((-0.85, 1.3), (0.85, 1.3), (-0.85, -1.3), (0.85, -1.3))):
        c.cylinder(f"car_wheel_{n}", 0.36, 0.28, (wx, 0.36, wz), c.mat("plastik_schwarz"), k, axis="x", segments=14)
        c.cylinder(f"car_hub_{n}", 0.15, 0.3, (wx, 0.36, wz), c.mat("chrom"), k, axis="x", segments=10)
    c.sphere("car_lamp_l", 0.12, (-0.55, 0.7, 2.0), c.mat("kerze"), k, segments=8, rings=6)
    c.sphere("car_lamp_r", 0.12, (0.55, 0.7, 2.0), c.mat("kerze"), k, segments=8, rings=6)


def bicycle(x, z):
    b = c.empty("bicycle", (x, 0, z), c.empty_root)
    c.place(b, (x, 0, z), (0, 85, 8))
    for n, wz in enumerate((-0.5, 0.5)):
        c.torus(f"bike_wheel_{n}", 0.33, 0.025, (0, 0.35, wz), c.mat("plastik_schwarz"), b, axis="x")
    c.tube("bike_frame", [(0, 0.35, -0.5), (0, 0.75, -0.1), (0, 0.75, 0.35), (0, 0.35, 0.5)], 0.025, material=c.mat("kabel_blau"), parent_obj=b)
    c.tube("bike_bar", [(-0.25, 0.95, 0.4), (0, 0.9, 0.42), (0.25, 0.95, 0.4)], 0.02, material=c.mat("plastik_schwarz"), parent_obj=b)


def build():
    root = c.root("street_scene")
    c.empty_root = root
    night = c.empty("lights_night", (0, 0, 0), root)  # nachts sichtbar (Spiel schaltet)

    # Boden: Rasen ringsum, Bürgersteige, Fahrbahn mit Mittelstreifen und Zebrastreifen
    c.box("lawn", (120, 0.1, 120), (0, -0.16, 20), c.mat("rasen"), root, origin="bottom")
    for name, (z0, z1) in (("sidewalk_near", SIDEWALK), ("sidewalk_far", FAR_WALK)):
        c.box(name, (90, 0.12, z1 - z0), (0, -0.04, (z0 + z1) / 2), c.mat("gehweg"), root, origin="bottom")
    for name, z in (("curb_near", SIDEWALK[1] + 0.1), ("curb_far", FAR_WALK[0] - 0.1)):
        c.box(name, (90, 0.16, 0.2), (0, -0.05, z), c.mat("bordstein"), root, origin="bottom")
    c.box("road", (90, 0.1, ROAD[1] - ROAD[0]), (0, -0.08, (ROAD[0] + ROAD[1]) / 2), c.mat("asphalt"), root, origin="bottom")
    mid = (ROAD[0] + ROAD[1]) / 2
    for k in range(-14, 15):
        c.box(f"lane_{k}", (2.0, 0.02, 0.15), (k * 3.2, 0.02, mid), c.mat("markierung"), root, origin="bottom")
    for k in range(7):
        c.box(f"zebra_{k}", (0.5, 0.02, ROAD[1] - ROAD[0] - 0.4), (-9 + k * 0.9, 0.025, mid), c.mat("markierung"), root, origin="bottom")
    c.cylinder("manhole", 0.35, 0.03, (3.5, 0.03, mid - 1.6), c.mat("plastik_schwarz"), root, segments=16)

    # Häuser gegenüber (Front zur Straße = −Z) und rechts neben der Garage (durchs Fenster zu sehen)
    house(0, -17, HOUSE_Z, "haus_gelb", "dach_rot", night)
    house(1, -6, HOUSE_Z + 0.5, "haus_blau", "dach_grau", night, dish=True)
    house(2, 5, HOUSE_Z - 0.3, "haus_rosa", "dach_rot", night, plate=True)  # Kalles Haus
    house(3, 16, HOUSE_Z + 0.4, "haus_weiss", "dach_grau", night)
    house(4, 14, -1, "haus_gelb", "dach_grau", night, facing=270, width=7, depth=8)
    # Nachbarzaun zwischen Garage und Haus 4
    for p in range(14):
        c.box(f"side_picket_{p}", (0.05, 1.0, 0.09), (7.5, 0, -5 + p * 0.6), c.mat("haus_weiss"), root, origin="bottom", rot=tilt())

    for n, (x, z, s) in enumerate(((-6, 4.5, 1.1), (7, 5, 0.9), (-11, 19, 1.0), (11, 20, 1.2), (-24, 6, 1.3), (24, 5, 1.0), (0, 32, 1.4), (-14, -6, 1.2))):
        tree(f"tree_{n}", x, z, s)
    for n, (x, z) in enumerate(((-4.5, 5.5), (4.5, 5.6), (-9, 6.6), (9.5, 6.8))):
        c.sphere(f"bush_{n}", 0.7, (x, 0.4, z), c.mat("baumkrone"), root, scale=(1.3, 0.8, 1.0), segments=10, rings=7)
    for n, x in enumerate((3.6, 4.3)):
        c.cylinder(f"bin_{n}", 0.32, 1.0, (x, 0.5, 6.7), c.mat("plastik_schwarz" if n else "kabel_blau"), root, segments=12, rot=tilt())
    for i, x in enumerate((-12, -3.8, 13)):
        lamp_post(i, x, SIDEWALK[1] - 0.4, night)
    car(-4.5, ROAD[1] - 1.6)
    bicycle(-2.2, FAR_WALK[1] + 0.4)

    # Hintergrund: Hügel, Dächer als Silhouetten, Wolken
    for n, (x, z, sx, sy) in enumerate(((-40, 70, 45, 12), (20, 80, 55, 16), (60, 60, 35, 10), (-70, 40, 30, 9))):
        c.sphere(f"hill_{n}", 1.0, (x, -2, z), c.mat("huegel" if n % 2 else "huegel_fern"), root, scale=(sx, sy, 14), segments=16, rings=8)
    for n in range(10):
        x = -45 + n * 10 + rnd.uniform(-2, 2)
        c.box(f"far_house_{n}", (6, 4, 0.3), (x, 0, 45 + rnd.uniform(0, 4)), c.mat("huegel_fern"), root, origin="bottom", rot=(0, 0, rnd.uniform(-3, 3)))
        c.mesh_from_pydata(f"far_roof_{n}", [(x - 3.4, 4, 45.3), (x + 3.4, 4, 45.3), (x, 6.2, 45.3)], [(0, 1, 2)], c.mat("huegel"), root)
    for n, (x, y, z) in enumerate(((-30, 28, 60), (10, 32, 70), (40, 26, 50), (-10, 35, 90), (60, 30, 20))):
        for k in range(3):
            c.sphere(f"cloud_{n}_{k}", 3 + k, (x + k * 4, y + (k % 2), z), c.mat("wolke"), root, scale=(1.4, 0.7, 1.0), segments=10, rings=6)

    c.empty("anchor_parcel", (1.6, 0, 5.4), root)
    c.empty("anchor_sun", (-30, 40, 30), root)
    c.empty("bound_walk", (0, 0, 5.5), root)


c.run(build, "street_scene", "garage", size=None, budget=60000)
