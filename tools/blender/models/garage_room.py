import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 8 garage_room – Garage mit Schwingtor (MODELLE.md 4.3).
Innen 6,0 × 2,6 × 6,0 m, Wände 0,1 m mittig auf ±3,0. Pivot Mitte Fussboden, y 0 = Boden."""
import math

import bpy

DOOR_W, DOOR_H = 2.4, 2.1
DOOR_PIVOT = (0, DOOR_H, 2.945)      # Oberkante Toröffnung, innen vor der Wand
WIN_Y, WIN_Z = 2.02, -0.6            # Fenstermitte an der +X-Wand


def left_x(y, z):
    """Innenfläche der linken Wand: kippt oben hinten herein (schiefe Ecke)."""
    return -2.95 + 0.09 * max(y, 0) / 2.6 * (3 - z) / 6


def right_x(y, z):
    """Innenfläche der rechten Wand: kippt oben vorn herein."""
    return 2.95 - 0.07 * max(y, 0) / 2.6 * (z + 3) / 6


WIN = (right_x(WIN_Y, WIN_Z) - 0.01, WIN_Y, WIN_Z)


def slab(name, lo, hi, material, nx=1, nz=1, warp=None):
    """Geschlossener Quader zwischen zwei glTF-Ecken in absoluten Koordinaten
    (Objekt-Ursprung bleibt 0), unterteilt entlang X/Z, optional verbogen."""
    (x0, y0, z0), (x1, y1, z1) = lo, hi

    def idx(i, k, j):
        return (j * (nx + 1) + i) * (nz + 1) + k

    verts = []
    for y in (y0, y1):
        for i in range(nx + 1):
            for k in range(nz + 1):
                p = (x0 + (x1 - x0) * i / nx, y, z0 + (z1 - z0) * k / nz)
                verts.append(warp(*p) if warp else p)
    faces = []
    for i in range(nx):
        for k in range(nz):
            for j in (0, 1):
                faces.append((idx(i, k, j), idx(i + 1, k, j), idx(i + 1, k + 1, j), idx(i, k + 1, j)))
        for k in (0, nz):
            faces.append((idx(i, k, 0), idx(i + 1, k, 0), idx(i + 1, k, 1), idx(i, k, 1)))
    for k in range(nz):
        for i in (0, nx):
            faces.append((idx(i, k, 0), idx(i, k + 1, 0), idx(i, k + 1, 1), idx(i, k, 1)))
    return c.mesh_from_pydata(name, verts, faces, material)


def face_towards(obj, direction):
    """Offene Flach-Meshes (Aufkleber): Normalen sicher in glTF-Richtung drehen."""
    d = c.G(*direction)
    for p in obj.data.polygons:      # je Fläche: Inseln können einzeln verdreht sein
        if p.normal.dot(d) < 0:
            p.flip()
    obj.data.update()
    return obj


def strip(name, pts, width, material, normal=(0, 1, 0), lift=0.004):
    """Zickzack-Streifen (Riss) als flache Quads entlang glTF-Punkten."""
    n = c.G(*normal).normalized()
    P = [c.G(*p) + n * lift for p in pts]
    verts, faces = [], []
    for i, p in enumerate(P):
        d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        side = d.cross(n).normalized() * (width / 2 * (0.4 if i in (0, len(P) - 1) else 1))
        for v in (p - side, p + side):
            verts.append((v.x, v.z, -v.y))
    for i in range(len(P) - 1):
        faces.append((2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2))
    return face_towards(c.mesh_from_pydata(name, verts, faces, material), normal)


def blob(name, cx, cz, radii, h, material):
    """Flache, unrunde Scheibe auf dem Boden (ohne Unterseite)."""
    n = len(radii)
    ring = [(cx + r * math.cos(2 * math.pi * i / n), cz + r * math.sin(2 * math.pi * i / n))
            for i, r in enumerate(radii)]
    verts = [(x, h, z) for x, z in ring] + [(x * 1.0 + (x - cx) * 0.04, 0, z + (z - cz) * 0.04)
                                            for x, z in ring]
    faces = [tuple(range(n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return face_towards(c.mesh_from_pydata(name, verts, faces, material), (0, 1, 0))


def back_warp(x, y, z):
    """Rückwand: nach aussen gewölbt, oben rechts kippt sie herein."""
    yy = max(y, 0) / 2.6
    return (x, y, z - 0.12 * (1 - min(1, (x / 3) ** 2)) + 0.03 * yy * (x / 3))


def back_z(x, y):
    return back_warp(x, y, -2.95)[2]


def build_shell(root):
    putz, beton = c.mat("putz"), c.mat("beton")
    floor = slab("floor", (-2.99, -0.1, -3.16), (2.99, 0, 3.05), beton)
    c.parent(floor, root)
    ceiling = slab("ceiling", (-2.99, 2.6, -3.16), (2.99, 2.7, 2.99), c.mat("kerze"))
    c.parent(ceiling, root)

    back = slab("wall_back", (-2.99, -0.1, -3.05), (2.99, 2.7, -2.95), putz, nx=12, warp=back_warp)
    left = slab("wall_left", (-3.05, -0.1, -3.05), (-2.95, 2.7, 3.05), putz,
                warp=lambda x, y, z: (x + left_x(y, z) + 2.95, y, z))
    right = slab("wall_right", (2.95, -0.1, -3.05), (3.05, 2.7, 3.05), putz,
                 warp=lambda x, y, z: (x + right_x(y, z) - 2.95, y, z))
    # Vorderwand: zwei Pfeiler (Öffnung oben etwas weiter = schief) und ein Sturz
    pier_l = slab("pier_l", (-2.99, 0, 2.95), (-DOOR_W / 2, DOOR_H, 3.05), putz,
                  warp=lambda x, y, z: (x - (0.02 * y / DOOR_H if x > -2 else 0), y, z))
    pier_r = slab("pier_r", (DOOR_W / 2, 0, 2.95), (2.99, DOOR_H, 3.05), putz,
                  warp=lambda x, y, z: (x + (0.012 * y / DOOR_H if x < 2 else 0), y, z))
    lintel = slab("lintel", (-2.99, DOOR_H, 2.95), (2.99, 2.7, 3.05), putz)
    walls = c.join("walls", [back, left, right, pier_l, pier_r, lintel])
    c.parent(walls, root)

    # Sockelleiste (dunkel), folgt der gewölbten Rückwand
    dark = c.mat("asphalt")
    base = [
        slab("b", (-2.95, 0, -2.95), (2.95, 0.13, -2.925), dark, nx=12, warp=back_warp),
        slab("b", (-2.95, 0, -2.95), (-2.925, 0.13, 2.95), dark),
        slab("b", (2.925, 0, -2.95), (2.95, 0.13, 2.95), dark),
        slab("b", (-2.95, 0, 2.925), (-1.27, 0.13, 2.95), dark),
        slab("b", (1.27, 0, 2.925), (2.95, 0.13, 2.95), dark),
    ]
    c.parent(c.join("baseboard", base), root)

    # Laufschienen des Schwingtors unter der Decke
    rails = []
    for sx in (-1, 1):
        rails.append(slab("r", (sx * 1.29 - 0.02, 2.165, 0.75), (sx * 1.29 + 0.02, 2.205, 2.95), beton))
        rails.append(slab("r", (sx * 1.29 - 0.015, 2.2, 0.8), (sx * 1.29 + 0.015, 2.6, 0.83), beton))
    c.parent(c.join("door_rails", rails), root)

    # krummes Kabel von der Lampe zum Lichtschalter neben dem Tor
    cable = c.tube("light_cable", [(0.7, 2.575, 0.03), (1.15, 2.578, 0.7), (1.35, 2.578, 1.6),
                                   (1.85, 2.575, 2.3), (1.8, 2.5, 2.92), (1.83, 2.0, 2.932),
                                   (1.72, 1.6, 2.932), (1.76, 1.27, 2.932)], 0.012,
                   material=c.mat("plastik_schwarz"), segments=6)
    sw = c.box("sw", (0.1, 0.1, 0.03), (1.76, 1.22, 2.935), c.mat("kerze"), rot=(0, 0, 7), bevel=0.006)
    tg = c.box("sw", (0.03, 0.05, 0.02), (1.76, 1.225, 2.915), c.mat("plastik_schwarz"), rot=(12, 0, 7))
    c.parent(c.join("light_switch", [cable, sw, tg]), root)


def build_floor_details(root):
    dark = c.mat("plastik_schwarz")
    radii = [0.46, 0.52, 0.40, 0.33, 0.42, 0.55, 0.47, 0.36, 0.30, 0.38, 0.50, 0.43, 0.35, 0.41]
    oil = blob("oil_stain", 0.45, 0.9, radii, 0.004, dark)
    drop1 = blob("drop", 1.12, 1.35, [0.10, 0.08, 0.11, 0.09, 0.07, 0.09, 0.10, 0.08], 0.004, dark)
    drop2 = blob("drop", 1.32, 1.52, [0.04, 0.05, 0.04, 0.035, 0.045, 0.04], 0.004, dark)
    c.parent(c.join("oil_stain", [oil, drop1, drop2]), root)

    asphalt = c.mat("asphalt")
    cr = [
        strip("crack", [(-2.9, 0, 1.9), (-2.45, 0, 1.75), (-2.2, 0, 1.95), (-1.75, 0, 1.7),
                        (-1.5, 0, 1.82), (-1.1, 0, 1.55), (-0.85, 0, 1.6)], 0.035, asphalt),
        strip("crack", [(-1.75, 0, 1.7), (-1.65, 0, 1.4), (-1.8, 0, 1.2), (-1.7, 0, 0.95)],
              0.028, asphalt),
        strip("crack", [(2.9, 0, -0.9), (2.5, 0, -0.7), (2.3, 0, -0.85), (1.95, 0, -0.55),
                        (1.8, 0, -0.62)], 0.03, asphalt),
        # Riss in der Rückwand oben rechts
        strip("crack", [(x, y, back_z(x, y)) for x, y in
                        ((0.5, 2.6), (0.58, 2.38), (0.45, 2.25), (0.56, 2.05), (0.5, 1.95))],
              0.03, asphalt, normal=(0, 0, 1)),
    ]
    c.parent(c.join("cracks", cr), root)


def build_tool_board(root):
    wood, dark = c.mat("holz_hell"), c.mat("plastik_schwarz")
    z = 0.024
    P = [c.box("tool_board", (1.5, 0.6, 0.04), (0, 0, 0), wood, bevel=0.008)]

    def sil(size, pos, rot=0):
        P.append(c.box("sil", (size[0], size[1], 0.008), (pos[0], pos[1], z), dark, rot=(0, 0, rot)))

    def disc(r, pos):
        P.append(c.cylinder("sil", r, 0.008, (pos[0], pos[1], z), dark, axis="z", segments=10))

    # Hammer
    sil((0.045, 0.34), (-0.52, -0.03), 9)
    sil((0.19, 0.075), (-0.547, 0.14), 9)
    # Schraubenschlüssel
    sil((0.04, 0.3), (-0.22, 0.0), -14)
    disc(0.05, (-0.184, 0.146))
    disc(0.04, (-0.256, -0.146))
    # Schraubendreher
    sil((0.055, 0.14), (0.02, 0.12), 4)
    sil((0.016, 0.24), (0.033, -0.07), 4)
    # Säge: Blatt + Griff
    sil((0.42, 0.11), (0.33, 0.02), 6)
    sil((0.11, 0.17), (0.59, 0.05), 6)
    # leerer Haken mit Umriss-Punkt (das fehlende Werkzeug)
    disc(0.018, (0.2, -0.2))
    board = c.join("tool_board", P)
    # folgt grob der gewölbten Wand, hängt 2° schief
    c.place(board, (-1.5, 1.85, back_z(-1.5, 1.85) + 0.022), (0, 2.3, 2), root)


def build_window(root):
    wood, sun = c.mat("holz_hell"), c.mat_glow("sun")
    P = [c.box("window", (0.02, 0.55, 0.9), (0, 0, 0), sun)]
    for y in (-0.3, 0.3):
        P.append(c.box("frame", (0.07, 0.06, 1.02), (-0.02, y, 0), wood))
    for z in (-0.48, 0.48):
        P.append(c.box("frame", (0.07, 0.55, 0.06), (-0.02, 0, z), wood))
    P.append(c.box("frame", (0.05, 0.55, 0.04), (-0.02, 0, 0), wood))
    P.append(c.box("frame", (0.05, 0.04, 0.9), (-0.02, 0, 0), wood))
    P.append(c.box("sill", (0.14, 0.04, 1.12), (-0.05, -0.345, 0), wood))
    c.place(c.join("window", P), WIN, (2.5, 0, 0), root)

    # Sonnenfleck auf dem Boden: die vier Scheiben schräg projiziert
    verts, faces = [], []
    for ly in ((-0.255, -0.02), (0.02, 0.255)):
        for lz in ((-0.43, -0.02), (0.02, 0.43)):
            b = len(verts)
            for y, z in ((ly[0], lz[0]), (ly[0], lz[1]), (ly[1], lz[1]), (ly[1], lz[0])):
                wy, wz = WIN[1] + y, WIN[2] + z
                verts.append((WIN[0] - wy * 0.9, 0.005, wz - wy * 0.3))
            faces.append((b, b + 1, b + 2, b + 3))
    patch = face_towards(c.mesh_from_pydata("sun_patch", verts, faces, sun), (0, 1, 0))
    c.parent(patch, root)


def build_lamp(root):
    housing = slab("lamp", (-0.75, 0, -0.07), (0.75, 0.04, 0.07), c.mat("beton"))
    tube = c.cylinder("tube", 0.025, 1.36, (0, -0.03, 0), c.mat("kerze"), axis="x", segments=10)
    caps = [c.box("cap", (0.05, 0.06, 0.07), (sx * 0.7, -0.02, 0), c.mat("plastik_schwarz"))
            for sx in (-1, 1)]
    lamp = c.join("lamp", [housing, tube] + caps)
    c.place(lamp, (0, 2.555, 0), (0, 4, 1.2), root)      # hängt schief
    glow = c.cylinder("lamp_glow", 0.025 * 1.15, 1.36, (0, -0.03, 0), c.mat_glow("sun"), lamp,
                      axis="x", segments=10)
    glow.scale = (0, 0, 0)                                # aus; lamp_flicker schaltet ein
    return glow


def build_door(root):
    green, dark = c.mat("tor_gruen"), c.mat("plastik_schwarz")
    # Ursprung = Pivot. Blatt hängt nach unten, 4 cm dick nach innen (−Z).
    P = [slab("door_panel", (-1.25, -DOOR_H, -0.04), (1.25, 0.05, 0), green)]
    for i in range(6):                                    # Sicken, leicht schief
        y = -0.25 - i * 0.33
        tilt = (0.5, -0.4, 0.3, -0.6, 0.4, -0.3)[i]
        P.append(c.box("rib", (2.34, 0.07, 0.016), (0, y, 0.002), green, rot=(0, 0, tilt)))
        P.append(c.box("rib", (2.44, 0.07, 0.016), (0, y, -0.042), green, rot=(0, 0, tilt)))
    P.append(c.box("seal", (2.5, 0.035, 0.05), (0, -DOOR_H + 0.0175, -0.02), dark))
    # schiefer Griff innen und aussen
    P.append(c.box("handle_in", (0.30, 0.045, 0.03), (0.12, -1.19, -0.075), dark, rot=(0, 0, 13),
                   bevel=0.006))
    for sx in (-1, 1):
        P.append(c.box("handle_post", (0.03, 0.03, 0.03), (0.12 + sx * 0.11, -1.19 + sx * 0.025,
                                                            -0.055), dark))
    P.append(c.cylinder("handle_out", 0.03, 0.04, (0.12, -1.19, 0.02), dark, axis="z", segments=10))
    P.append(c.box("handle_out", (0.17, 0.04, 0.02), (0.12, -1.19, 0.045), dark, rot=(0, 0, 13)))
    door = c.join("door_panel", P)
    c.place(door, DOOR_PIVOT, parent_obj=root)
    return door


def build_exterior(root):
    drive = slab("exterior", (-3.0, -0.12, 3.05), (3.0, -0.02, 6.05), c.mat("asphalt"), nx=6,
                 warp=lambda x, y, z: (x, y, z + (0.07 * math.sin(x * 1.7) if z > 4 else 0)))
    line = strip("line", [(-1.75, -0.02, 3.3), (-1.72, -0.02, 4.6), (-1.78, -0.02, 5.8)], 0.1,
                 c.mat("kerze"))
    line2 = strip("line", [(1.75, -0.02, 3.3), (1.8, -0.02, 4.4), (1.74, -0.02, 5.8)], 0.1,
                  c.mat("kerze"))
    c.parent(c.join("exterior", [drive, line, line2]), root)


def build():
    root = c.root("garage_room")
    build_shell(root)
    build_floor_details(root)
    build_tool_board(root)
    build_window(root)
    glow = build_lamp(root)
    door = build_door(root)
    build_exterior(root)

    c.empty("anchor_workbench", (-1.5, 0, -2.5), root, size=0.3)
    c.empty("anchor_shelf", (1.8, 0, -2.6), root, size=0.3)
    c.empty("anchor_chair", (-1.5, 0, -1.7), root, size=0.3)
    c.empty("anchor_coffee_corner", (-2.6, 0, -1.0), root, size=0.3)
    c.empty("anchor_spawn", (0, 0, 2.5), root, size=0.3)   # Identität = Blick −Z

    # Tor: +90° um X = Unterkante schwingt nach innen/oben
    with c.Anim("door_open", 2.0) as a:
        for t, deg in ((0.0, 0), (0.08, 3), (0.14, 0.5), (0.22, 4), (0.3, 1), (0.5, -1.5),
                       (1.45, 96), (1.65, 87), (1.82, 91.5), (2.0, 90)):
            a.key(door, t, rot=(deg, 0, 0))
    with c.Anim("door_close", 2.0) as a:
        for t, deg in ((0.0, 90), (0.25, 94), (1.4, 0), (1.55, 5), (1.7, 0), (1.8, 1.5), (2.0, 0)):
            a.key(door, t, rot=(deg, 0, 0))
        # Aufschlag: Squash 0,95 zum Boden hin (Pivot liegt oben, daher absenken)
        px, py, pz = DOOR_PIVOT
        for t, s in ((0.0, 1), (1.35, 1), (1.42, 0.95), (1.6, 1.03), (1.8, 0.99), (2.0, 1)):
            a.key(door, t, loc=(px, py - DOOR_H * (1 - s), pz), scale=(1, s, 1))
    with c.Anim("lamp_flicker", 1.2) as a:
        for t, s in ((0.0, 0), (0.1, 1), (0.2, 0), (0.4, 1), (0.5, 0), (0.75, 1), (0.85, 0),
                     (1.0, 1), (1.2, 1)):
            a.key(glow, t, scale=(s, s, s), interp="CONSTANT")

    # Selbstprüfung Innenmaße (Wände 0,1 mittig auf ±3,0 -> Innenflächen ±2,95 am Boden)
    low = {(round(v.co.x, 3), round(-v.co.y, 3)) for v in bpy.data.objects["walls"].data.vertices
           if abs(v.co.z + 0.1) < 1e-4}                  # Wand-Fusspunkte (x, z) in glTF
    assert {(-2.95, 3.05), (2.95, 3.05), (-2.99, -2.951), (2.99, -2.951)} <= low, sorted(low)
    assert abs(bpy.data.objects["ceiling"].data.vertices[0].co.z - 2.6) < 1e-4


def render(name, cam_pos, look_at, door_deg=0, lamp_on=False):
    """Innen-Testrender (Workbench, Backface-Culling an: falsche Normalen fallen auf)."""
    s = bpy.context.scene
    door, glow = bpy.data.objects["door_panel"], bpy.data.objects["lamp_glow"]
    door.rotation_quaternion = c.rot_g(door_deg, 0, 0)
    glow.scale = (1, 1, 1) if lamp_on else (0, 0, 0)
    cam_data = bpy.data.cameras.new("cam")
    cam_data.sensor_fit, cam_data.sensor_height, cam_data.lens = "VERTICAL", 24, 15.6  # ~75° vertikal
    cam_data.clip_start = 0.05
    cam = bpy.data.objects.new("cam", cam_data)
    s.collection.objects.link(cam)
    cam.location = c.G(*cam_pos)
    cam.rotation_euler = (c.G(*look_at) - cam.location).to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    s.render.engine = "BLENDER_WORKBENCH"
    sh = s.display.shading
    sh.light, sh.color_type = "FLAT", "MATERIAL"       # flach wie der Toon-Look im Spiel
    sh.show_object_outline = sh.show_cavity = sh.show_backface_culling = True
    s.world = s.world or bpy.data.worlds.new("w")
    s.world.color = (0.3, 0.3, 0.32)
    sh.background_type = "WORLD"
    s.render.resolution_x, s.render.resolution_y = 1280, 720
    c.PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
    s.render.filepath = str(c.PREVIEW_DIR / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


# Aussenmaße sind grösser als die Innenmaß-Angabe (Wände, Einfahrt) -> size=None, Assert in build()
c.run(build, "garage_room", "garage", size=None, budget=6000, do_preview=False)
if "--no-preview" not in sys.argv:
    render("garage_room", (0, 1.7, 2.5), (0, 1.5, -3))                       # Spielerblick
    render("garage_room_door", (-0.6, 1.7, -2.2), (0.2, 1.2, 3), lamp_on=True)
    render("garage_room_open", (-0.6, 1.7, -2.2), (0.2, 1.2, 3), door_deg=90, lamp_on=True)
    render("garage_room_outside", (2.6, 2.2, 8.5), (0, 1.0, 3), door_deg=90)
