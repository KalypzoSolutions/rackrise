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


# ---------- Elektrik (Aufputz) ----------
# Alles läuft in weißen Kabelkanälen: Unterverteilung neben dem Tor -> waagerechte Trasse
# 0,16 m unter der Decke rundherum -> senkrechte Abgänge zu Schaltern/Steckdosen, Lampen über die Decke.
Y_RUN = 2.44
DUCT_W, DUCT_D = 0.04, 0.022
# Wände: Punkt auf der Innenfläche + Normale in den Raum, Gerät-Gierwinkel (lokal +Z = Front)
WALLS = {
    "back": (lambda u, y: (u, y, back_z(u, y)), (0, 0, 1), 0),
    "front": (lambda u, y: (u, y, 2.95), (0, 0, -1), 180),
    "right": (lambda u, y: (right_x(y, u), y, u), (-1, 0, 0), -90),
    "left": (lambda u, y: (left_x(y, u), y, u), (1, 0, 0), 90),
}


def duct(pts, n):
    """Kabelkanal als Kette flacher Quader auf einer Fläche (Punkte glTF, n = Flächennormale)."""
    from mathutils import Vector
    n = Vector(n)
    out = []
    for a, b in zip(pts, pts[1:]):
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        a, b = a - d * DUCT_W / 2, b + d * DUCT_W / 2          # Ecken überlappen
        s = d.cross(n).normalized() * DUCT_W / 2
        base = [a - s, a + s, b + s, b - s]
        verts = [tuple(v) for v in base] + [tuple(v + n * DUCT_D) for v in base]
        faces = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        out.append(c.mesh_from_pydata("duct", verts, faces, c.mat("kerze")))
    return out


def wall_run(wall, u0, u1, y, steps=1):
    """Waagerechte Trasse entlang einer Wand (folgt der Wölbung)."""
    f, n, _ = WALLS[wall]
    return duct([f(u0 + (u1 - u0) * i / steps, y) for i in range(steps + 1)], n)


def wall_drop(wall, u, y0, y1):
    f, n, _ = WALLS[wall]
    return duct([f(u, y0), f(u, y1)], n)


def device(name, parts, wall, u, y, root, tilt=0):
    """Fügt Teile (lokal gebaut, Rückseite auf z=0, Front +Z) zusammen und setzt sie an die Wand."""
    o = c.join(name, parts)
    o.data.transform(o.matrix_basis)                         # Ursprung = lokaler Nullpunkt
    o.matrix_basis.identity()
    f, _, yaw = WALLS[wall]
    return c.place(o, f(u, y), (0, yaw, tilt), root)


def schuko(x=0.0, mat="kerze"):
    """Schutzkontakt-Steckdose: Platte, runde Mulde, zwei Löcher, Schutzkontakt-Bügel."""
    m = c.mat(mat)
    return [c.box("s", (0.08, 0.08, 0.03), (x, 0, 0.015), m, bevel=0.006),
            c.cylinder("s", 0.024, 0.004, (x, 0, 0.0305), c.mat("klebeband"), axis="z", segments=12),
            c.box("s", (0.006, 0.006, 0.002), (x - 0.01, 0, 0.033), c.mat("plastik_schwarz")),
            c.box("s", (0.006, 0.006, 0.002), (x + 0.01, 0, 0.033), c.mat("plastik_schwarz")),
            c.box("s", (0.008, 0.004, 0.003), (x, 0.021, 0.033), c.mat("chrom")),
            c.box("s", (0.008, 0.004, 0.003), (x, -0.021, 0.033), c.mat("chrom"))]


def ip44(x=0.0, y=0.0, lid_open=0.0):
    """Feuchtraum-Steckdose (grau) mit Klappdeckel; lid_open in Grad."""
    P = [c.box("s", (0.085, 0.085, 0.04), (x, y, 0.02), c.mat("blech_grau"), bevel=0.008),
         c.cylinder("s", 0.024, 0.004, (x, y, 0.0405), c.mat("plastik_schwarz"), axis="z", segments=12)]
    lid = c.box("lid", (0.075, 0.075, 0.012), (0, -0.0375, 0.006), c.mat("beton"), bevel=0.004)
    lid.data.transform(lid.matrix_basis)                     # Scharnier oben
    lid.matrix_basis.identity()
    c.place(lid, (x, y + 0.0375, 0.044), (-lid_open, 0, 0))
    return P + [lid]


def switch(name, wall, u, y, root, mat="kerze", tilt=0):
    """Wippschalter: Rahmen-Node `name`, Wippe `name_rocker` (Achse lokal X) für die Spiel-Animation."""
    frame = device(name, [c.box("f", (0.08, 0.08, 0.028), (0, 0, 0.014), c.mat(mat), bevel=0.006),
                          c.box("f", (0.056, 0.056, 0.004), (0, 0, 0.029), c.mat("klebeband"))],
                   wall, u, y, root, tilt)
    c.box(name + "_rocker", (0.05, 0.05, 0.008), (0, 0, 0.034), c.mat(mat), frame, rot=(-10, 0, 0),
          bevel=0.003)
    return frame


def plug_cable(name, pts, root):
    """Stecker in der Dose + krummes Kabel (Punkte glTF, erster = Steckdosenfront)."""
    from mathutils import Vector
    p0, p1 = Vector(pts[0]), Vector(pts[1])
    n = (p1 - p0).normalized()
    body = c.cylinder("plug", 0.02, 0.04, tuple(p0 + n * 0.02), c.mat("plastik_schwarz"),
                      axis="z", segments=8)
    body.rotation_quaternion = c.G(0, 0, 1).rotation_difference(c.G(*n))
    cable = c.tube("cable", [tuple(p0 + n * 0.04)] + pts[1:], 0.006, material=c.mat("plastik_schwarz"),
                   segments=4, smooth_steps=2)
    return c.parent(c.join(name, [body, cable]), root)


def build_electrics(root):
    D = []
    # Trasse rundherum (Tor-Öffnung ausgespart: Vorderwand nur rechts vom Tor)
    D += wall_run("front", 2.93, 1.76, Y_RUN)
    D += wall_run("right", 2.93, -2.93, Y_RUN, steps=6)
    D += wall_run("back", 2.93, -2.93, Y_RUN, steps=12)
    D += wall_run("left", -2.93, 0.8, Y_RUN, steps=4)
    # Unterverteilung -> Trasse
    D += wall_drop("front", 2.4, 1.77, Y_RUN)
    # Tor: Schalter-Abgang läuft bis zur Decke, dort weiter zur Neonröhre
    D += wall_drop("front", 1.76, 1.27, 2.6)
    D += duct([(1.76, 2.6, 2.95), (1.76, 2.6, 0.0), (0.82, 2.6, 0.0)], (0, -1, 0))
    # Werkbank: Abgang zur Kombination Schalter + 2 Steckdosen; Pendelleuchte über die Decke
    D += wall_drop("back", -0.6, 1.15, Y_RUN)
    D += wall_drop("back", -1.5, Y_RUN, 2.6)
    D += duct([(-1.5, 2.6, back_z(-1.5, 2.6)), (-1.5, 2.6, -2.45)], (0, -1, 0))
    # Regal: Feuchtraum-Steckdose an der rechten Wand; Kraftstrom an der linken Wand
    D += wall_drop("right", -1.8, 0.4, Y_RUN)
    D += wall_drop("left", 0.8, 1.32, Y_RUN)
    c.parent(c.join("cable_ducts", D), root)

    # Unterverteilung: Blechkasten, Sichtfenster mit Sicherungsautomaten, Warndreieck
    grau, dark, weiss = c.mat("blech_grau"), c.mat("plastik_schwarz"), c.mat("kerze")
    fb = [c.box("fb", (0.32, 0.42, 0.11), (0, 0, 0.055), grau, bevel=0.01),
          c.box("fb", (0.26, 0.07, 0.004), (0, 0.06, 0.111), dark)]
    for i in range(7):
        fb.append(c.box("fb", (0.022, 0.05, 0.01), (-0.105 + i * 0.035, 0.06, 0.114), weiss))
        fb.append(c.box("fb", (0.008, 0.016, 0.006), (-0.105 + i * 0.035, 0.06 + (0.008 if i != 4 else -0.008),
                                                      0.121), c.mat("blech_blau" if i else "rot")))
    fb.append(c.cylinder("fb", 0.045, 0.004, (0, -0.1, 0.111), c.mat("kaese"), axis="z", segments=3))
    fb.append(c.box("fb", (0.01, 0.04, 0.003), (0, -0.098, 0.114), dark, rot=(0, 0, 20)))
    fb.append(c.box("fb", (0.03, 0.012, 0.015), (0.13, -0.1, 0.115), dark))       # Schloss
    device("fuse_box", fb, "front", 2.4, 1.55, root)

    # Tor: Lichtschalter (Feuchtraum, grau) über einer Feuchtraum-Doppelsteckdose
    switch("light_switch_door", "front", 1.76, 1.22, root, mat="blech_grau", tilt=3)
    device("socket_door", ip44(-0.0, 0, 0) + ip44(0.0, -0.088, 70), "front", 1.76, 1.13, root, tilt=3)

    # Werkbank: Kombination Schalter (Pendelleuchte) + Doppel-Schuko, Leiste steckt drin
    switch("light_switch_bench", "back", -0.6, 1.1, root)
    device("socket_bench", schuko(0.0) + schuko(-0.082), "back", -0.86, 1.1, root)
    z0 = back_z(-0.94, 1.1) + 0.033
    plug_cable("cable_power_strip", [(-0.94, 1.1, z0), (-0.94, 1.08, z0 + 0.08), (-1.02, 0.97, -2.84),
                                     (-1.2, 0.93, -2.83), (-1.38, 0.915, -2.8), (-1.46, 0.912, -2.8)], root)

    # Regal: Feuchtraum-Steckdose rechts, Kabel zu den Servern
    device("socket_shelf", ip44(0, 0, 0), "right", -1.8, 0.35, root)
    x0 = right_x(0.35, -1.8) - 0.044
    plug_cable("cable_shelf", [(x0, 0.35, -1.8), (x0 - 0.08, 0.3, -1.8), (x0 - 0.1, 0.03, -1.9),
                               (2.6, 0.02, -2.15), (2.35, 0.02, -2.3), (2.2, 0.06, -2.45),
                               (2.15, 0.1, -2.55)], root)

    # Kraftstrom: rote CEE-Dose 400 V an der linken Wand (für die große Zukunft)
    rot = c.mat("rot")
    cee = [c.box("cee", (0.1, 0.12, 0.06), (0, 0, 0.03), rot, bevel=0.01),
           c.cylinder("cee", 0.036, 0.05, (0, -0.005, 0.07), rot, axis="z", segments=12, rot=(-25, 0, 0)),
           c.cylinder("cee", 0.04, 0.012, (0, 0.012, 0.1), rot, axis="z", segments=12, rot=(-25, 0, 0)),
           c.box("cee", (0.03, 0.015, 0.01), (0, 0.048, 0.08), dark)]
    device("socket_cee", cee, "left", 0.8, 1.25, root)


def build_work_lamp(root):
    """LED-Pendelleuchte über der Werkbank, an zwei Ketten, Licht nach unten."""
    grau, dark = c.mat("blech_grau"), c.mat("plastik_schwarz")
    P = [c.box("work_lamp", (0.9, 0.045, 0.1), (0, 0, 0), grau, bevel=0.008),
         c.box("diffuser", (0.86, 0.01, 0.07), (0, -0.027, 0), c.mat("kerze"))]
    for sx in (-1, 1):
        P.append(c.box("cap", (0.02, 0.05, 0.105), (sx * 0.45, 0, 0), dark))
    lamp = c.join("work_lamp", P)
    pos = (-1.5, 2.25, -2.35)
    c.place(lamp, pos, (0, 0, 1.5), root)                    # eine Kette ist ein Glied zu kurz
    glow = c.box("work_lamp_glow", (0.865, 0.012, 0.074), (0, -0.028, 0), c.mat_glow("sun"), lamp)
    glow.scale = (0, 0, 0)
    chains = [c.tube("chain", [(x, 2.6, -2.35), (x, 2.42, -2.352), (x, pos[1] + 0.022 + dy, -2.35)],
                     0.004, material=c.mat("chrom"), segments=4, smooth_steps=1)
              for x, dy in ((-1.85, -0.009), (-1.15, 0.009))]
    cable = c.tube("cable", [(-1.5, 2.6, -2.45), (-1.5, 2.5, -2.42), (-1.47, 2.36, -2.37),
                             (-1.45, pos[1] + 0.022, -2.35)], 0.006, material=dark, segments=4)
    c.parent(c.join("work_lamp_chains", chains + [cable]), root)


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
    """Lochwand mit echtem Werkzeug an Haken; dahinter aufgemalte Umrisse (Schattenbrett).
    Lokal: x quer, y hoch, Front der Platte bei z=0,02."""
    wood, dark, chrom = c.mat("holz_hell"), c.mat("plastik_schwarz"), c.mat("chrom")
    F = 0.02                                                  # Plattenfront
    P = [c.box("tool_board", (1.5, 0.6, 0.04), (0, 0, 0), wood, bevel=0.008)]

    # Lochraster (flache Quads, eine Fläche je Loch)
    verts, faces, h = [], [], 0.006
    for i in range(19):
        for j in range(7):
            x, y = -0.675 + i * 0.075, -0.225 + j * 0.075
            b = len(verts)
            verts += [(x - h, y - h, F + 0.001), (x + h, y - h, F + 0.001),
                      (x + h, y + h, F + 0.001), (x - h, y + h, F + 0.001)]
            faces.append((b, b + 1, b + 2, b + 3))
    P.append(face_towards(c.mesh_from_pydata("holes", verts, faces, dark), (0, 0, 1)))

    def sil(w, hgt, x, y, rot=0):
        """Aufgemalter Umriss, etwas größer als das Werkzeug."""
        P.append(c.box("sil", (w + 0.02, hgt + 0.02, 0.002), (x, y, F + 0.002), dark, rot=(0, 0, rot)))

    def hook(x, y):
        P.append(c.cylinder("hook", 0.004, 0.05, (x, y, F + 0.025), chrom, axis="z", segments=6))

    def tool(part, *a, **k):
        P.append(part(*a, **k))

    # Hammer: Holzstiel mit Gummigriff, Stahlkopf mit Klaue (hängt am Kopf über zwei Haken)
    hx, hz = -0.55, F + 0.035
    sil(0.04, 0.34, hx, -0.03)
    sil(0.15, 0.04, hx, 0.13)
    hook(hx - 0.04, 0.1)
    hook(hx + 0.04, 0.1)
    tool(c.cylinder, "hammer", 0.014, 0.3, (hx, -0.03, hz), wood, axis="y", segments=8)
    tool(c.cylinder, "hammer", 0.017, 0.11, (hx, -0.13, hz), c.mat("ente_orange"), axis="y", segments=8)
    tool(c.box, "hammer", (0.1, 0.035, 0.03), (hx + 0.015, 0.13, hz), chrom, bevel=0.004)
    tool(c.cylinder, "hammer", 0.017, 0.025, (hx + 0.07, 0.13, hz), chrom, axis="x", segments=8)
    for s in (-1, 1):                                         # Klaue: zwei gebogene Zinken
        tool(c.box, "hammer", (0.06, 0.012, 0.01), (hx - 0.055, 0.135, hz + s * 0.008), chrom,
             rot=(0, 0, -18))

    # Maulschlüssel: Gabel oben, Ring unten
    wx, wz = -0.3, F + 0.03
    sil(0.04, 0.27, wx, 0.0, -10)
    hook(wx - 0.035, 0.12)
    tool(c.box, "wrench", (0.026, 0.2, 0.007), (wx, 0.0, wz), chrom, rot=(0, 0, -10), bevel=0.002)
    for s in (-1, 1):
        tool(c.box, "wrench", (0.014, 0.045, 0.008), (wx + 0.022 + s * 0.016, 0.115, wz), chrom,
             rot=(0, 0, -10 - s * 12))
    tool(c.torus, "wrench", 0.02, 0.007, (wx + 0.017, -0.11, wz), chrom, major_seg=10,
         minor_seg=4, axis="z")

    # Schraubendreher (Kreuz und Schlitz): Heft rot/gelb, Klinge chrom, hängt kopfüber im Halter
    for k, (sx, col) in enumerate(((-0.08, "rot"), (0.0, "ente_gelb"))):
        x = sx
        sil(0.035, 0.27, x, -0.02)
        P.append(c.box("holder", (0.06, 0.015, 0.05), (x, 0.13, F + 0.025), chrom))
        tool(c.cylinder, "driver", 0.016, 0.1, (x, 0.18, F + 0.05), c.mat(col), axis="y", segments=6)
        tool(c.cylinder, "driver", 0.004, 0.16, (x, 0.05, F + 0.05), chrom, axis="y", segments=6)
        tool(c.box, "driver", (0.008 if k else 0.006, 0.012, 0.002 if k else 0.006),
             (x, -0.035, F + 0.05), chrom)

    # Kombizange: zwei gekreuzte Schenkel, Griffe rot, Gelenk
    px, pz = 0.13, F + 0.025
    sil(0.07, 0.24, px, -0.02)
    hook(px - 0.025, 0.05)
    hook(px + 0.025, 0.05)
    for s in (-1, 1):
        tool(c.box, "pliers", (0.016, 0.14, 0.01), (px + s * 0.018, -0.07, pz), c.mat("rot"),
             rot=(0, 0, s * 6), bevel=0.003)
        tool(c.box, "pliers", (0.012, 0.08, 0.008), (px - s * 0.004, 0.06, pz), chrom, rot=(0, 0, -s * 4))
    tool(c.cylinder, "pliers", 0.01, 0.014, (px, 0.015, pz + 0.004), chrom, axis="z", segments=8)

    # Maßband (gelb) mit herausgezogener Zunge
    tool(c.box, "tape", (0.08, 0.08, 0.035), (0.29, 0.1, F + 0.04), c.mat("ente_gelb"), bevel=0.018,
         bevel_segments=2)
    tool(c.box, "tape", (0.012, 0.012, 0.03), (0.29, 0.1, F + 0.06), dark, bevel=0.003)   # Feststeller
    tool(c.box, "tape", (0.05, 0.016, 0.004), (0.34, 0.066, F + 0.03), c.mat("kaese"), rot=(0, 0, -6))
    hook(0.29, 0.1)

    # Fuchsschwanz: Blatt mit Zähnen unten, offener Holzgriff rechts
    sx0, sx1, sy, sz = 0.2, 0.58, -0.15, F + 0.03
    sil(0.5, 0.14, 0.43, -0.14, 3)
    hook(0.62, -0.08)
    teeth = 14
    verts = [(sx0, sy + 0.03, sz), (sx1, sy + 0.05, sz)]
    for i in range(teeth * 2 + 1):
        t = i / (teeth * 2)
        verts.append((sx1 - (sx1 - sx0) * t, sy - 0.05 + (0.012 if i % 2 else 0) + 0.02 * t, sz))
    blade = c.mesh_from_pydata("saw", verts, [tuple(range(len(verts)))], chrom)
    P.append(face_towards(blade, (0, 0, 1)))
    hw = c.mat("holz_dunkel")
    for size, pos, r in (((0.03, 0.15, 0.022), (0.66, -0.15, sz), 6),
                         ((0.03, 0.15, 0.022), (0.59, -0.15, sz), -4),
                         ((0.1, 0.03, 0.022), (0.625, -0.075, sz), 0),
                         ((0.1, 0.03, 0.022), (0.625, -0.225, sz), 3)):
        tool(c.box, "saw_handle", size, pos, hw, rot=(0, 0, r), bevel=0.006)

    # das fehlende Werkzeug: nur Umriss und leere Haken (Wasserpumpenzange, verliehen 2019)
    sil(0.05, 0.22, -0.18, -0.02, 12)
    hook(-0.19, 0.08)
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
    build_electrics(root)
    build_work_lamp(root)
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
