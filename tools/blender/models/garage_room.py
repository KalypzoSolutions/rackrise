import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 8 garage_room – Garage mit Schwingtor (MODELLE.md 4.3, Überarbeitung D-026).
Innen 6,0 × 2,6 × 6,0 m, Wände 0,1 m mittig auf ±3,0. Pivot Mitte Fussboden, y 0 = Boden.
Deko-Kleinteile liegen unter `details` (innen) und `exterior_details` (aussen) und werden je Material
zusammengefasst; Vertragsobjekte (Tor, Lampen, Schalter, Steckdosen, house_door …) bleiben einzeln."""
import math

import bpy

import town as t

DOOR_W, DOOR_H = 2.4, 2.1
DOOR_PIVOT = (0, DOOR_H, 2.945)      # Oberkante Toröffnung, innen vor der Wand
WIN_Y, WIN_Z = 2.02, -0.6            # Fenstermitte an der +X-Wand
HD_W, HD_H, HD_Z = 0.85, 2.0, 0.0    # Verbindungstür zum Wohnhaus in der −X-Wand (Blatt B×H, Mitte z)
HD_HOLE = HD_W / 2 + 0.04            # halbe Breite des Wanddurchbruchs (Zarge deckt den Rand ab)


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


def blob(name, cx, cz, radii, h, material, y0=0.0):
    """Flache, unrunde Scheibe auf dem Boden (ohne Unterseite), Boden bei y0."""
    n = len(radii)
    ring = [(cx + r * math.cos(2 * math.pi * i / n), cz + r * math.sin(2 * math.pi * i / n))
            for i, r in enumerate(radii)]
    verts = [(x, y0 + h, z) for x, z in ring] + [(x * 1.0 + (x - cx) * 0.04, y0, z + (z - cz) * 0.04)
                                            for x, z in ring]
    faces = [tuple(range(n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return face_towards(c.mesh_from_pydata(name, verts, faces, material), (0, 1, 0))


def back_warp(x, y, z):
    """Rückwand: nach aussen gewölbt, oben rechts kippt sie herein."""
    yy = max(y, 0) / 2.6
    return (x, y, z - 0.12 * (1 - min(1, (x / 3) ** 2)) + 0.03 * yy * (x / 3))


def back_z(x, y):
    return back_warp(x, y, -2.95)[2]


def left_warp(x, y, z):
    return (x + left_x(y, z) + 2.95, y, z)


def bx(name, size, pos, material, parent=None, rot=(0, 0, 0), origin="center"):
    """Quader mit einfacher Fase (spart Dreiecke gegenüber der zweistufigen Auto-Fase von c.box)."""
    return c.box(name, size, pos, material, parent, rot, bevel=0.003 if min(size) >= 0.012 else 0.0,
                 origin=origin)


def build_shell(root):
    putz, beton = c.mat("putz"), c.mat("beton")
    floor = slab("floor", (-2.99, -0.1, -3.16), (2.99, 0, 3.05), beton)
    c.parent(floor, root)
    ceiling = slab("ceiling", (-2.99, 2.6, -3.16), (2.99, 2.7, 2.99), c.mat("kerze"))
    c.parent(ceiling, root)

    back = slab("wall_back", (-2.99, -0.1, -3.05), (2.99, 2.7, -2.95), putz, nx=12, warp=back_warp)
    # linke Wand mit Durchbruch für die Verbindungstür (drei Stücke auf derselben schiefen Fläche)
    left = [slab("wall_left", (-3.05, y0, z0), (-2.95, 2.7, z1), putz, warp=left_warp)
            for y0, z0, z1 in ((-0.1, -3.05, HD_Z - HD_HOLE), (-0.1, HD_Z + HD_HOLE, 3.05),
                               (HD_H + 0.04, HD_Z - HD_HOLE, HD_Z + HD_HOLE))]
    right = slab("wall_right", (2.95, -0.1, -3.05), (3.05, 2.7, 3.05), putz,
                 warp=lambda x, y, z: (x + right_x(y, z) - 2.95, y, z))
    # Vorderwand: zwei Pfeiler (Öffnung oben etwas weiter = schief) und ein Sturz
    pier_l = slab("pier_l", (-2.99, 0, 2.95), (-DOOR_W / 2, DOOR_H, 3.05), putz,
                  warp=lambda x, y, z: (x - (0.02 * y / DOOR_H if x > -2 else 0), y, z))
    pier_r = slab("pier_r", (DOOR_W / 2, 0, 2.95), (2.99, DOOR_H, 3.05), putz,
                  warp=lambda x, y, z: (x + (0.012 * y / DOOR_H if x < 2 else 0), y, z))
    lintel = slab("lintel", (-2.99, DOOR_H, 2.95), (2.99, 2.7, 3.05), putz)
    walls = c.join("walls", [back, *left, right, pier_l, pier_r, lintel])
    c.parent(walls, root)

    # Sockelleiste (dunkel), folgt der gewölbten Rückwand
    dark = c.mat("asphalt")
    base = [
        slab("b", (-2.95, 0, -2.95), (2.95, 0.13, -2.925), dark, nx=12, warp=back_warp),
        slab("b", (-2.95, 0, -2.95), (-2.925, 0.13, HD_Z - HD_W / 2 - 0.12), dark),   # Lücke: Türzarge
        slab("b", (-2.95, 0, HD_Z + HD_W / 2 + 0.12), (-2.925, 0.13, 2.95), dark),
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
    "right_out": (lambda u, y: (right_x(y, u) + 0.1, y, u), (1, 0, 0), 90),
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
    # Hausanschluss vom Boden -> Stromzähler -> Unterverteilung
    D += wall_drop("front", 2.03, 0.14, 1.42)
    D += wall_run("front", 2.14, 2.23, 1.5)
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
    P = [c.box("window", (0.02, 0.55, 0.9), (0, 0, 0), c.mat("glas"))]
    for y in (-0.3, 0.3):
        P.append(c.box("frame", (0.07, 0.06, 1.02), (-0.02, y, 0), wood))
    for z in (-0.48, 0.48):
        P.append(c.box("frame", (0.07, 0.55, 0.06), (-0.02, 0, z), wood))
    P.append(c.box("frame", (0.05, 0.55, 0.04), (-0.02, 0, 0), wood))
    P.append(c.box("frame", (0.05, 0.04, 0.9), (-0.02, 0, 0), wood))
    P.append(c.box("sill", (0.14, 0.04, 1.12), (-0.05, -0.345, 0), wood))
    win = c.place(c.join("window", P), WIN, (2.5, 0, 0), root)
    # Glanzstreifen `window_shine` vor der Scheibe (hinter dem Sprossenkreuz), Blick in den Raum
    c.place(t.shine("window", 0.86, 0.5, (0, 0, 0), None), (-0.014, 0, 0), (0, -90, 0), win)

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
    # --- D-026: innen Streben, Riegelstangen, Hebelarm-Platten und Laufrollen ---
    grau, chrom = c.mat("blech_grau"), c.mat("chrom")
    for sx in (-1, 1):
        P.append(bx("strut", (0.05, 1.9, 0.025), (sx * 0.8, -1.1, -0.062), grau))
        P.append(bx("arm_plate", (0.05, 0.32, 0.03), (sx * 1.19, -0.95, -0.062), grau))
        P.append(c.cylinder("arm_bolt", 0.014, 0.02, (sx * 1.19, -0.95, -0.085), chrom, axis="z", segments=8))
        P.append(c.cylinder("roller", 0.03, 0.03, (sx * 1.265, -0.03, -0.06), dark, axis="x", segments=10))
        P.append(c.box("bolt_guide", (0.04, 0.03, 0.018), (sx * 1.0, -1.19 + sx * 0.012, -0.08), grau))
    P.append(c.box("bolt_rod", (1.2, 0.012, 0.008), (-0.62, -1.205, -0.082), chrom, rot=(0, 0, 0.6)))
    P.append(c.box("bolt_rod", (0.96, 0.012, 0.008), (0.74, -1.18, -0.082), chrom, rot=(0, 0, 0.6)))
    # --- aussen: Schloss unter dem Griff, Lüftungsschlitze unten (auch innen sichtbar), schiefes Schild ---
    P.append(c.cylinder("lock", 0.024, 0.022, (0.12, -1.39, 0.011), chrom, axis="z", segments=10))
    P.append(c.box("keyhole", (0.006, 0.016, 0.004), (0.12, -1.39, 0.023), dark))
    for sx in (-1, 1):
        for k in range(5):
            for z in (0.008, -0.048):
                P.append(c.box("vent_slot", (0.24, 0.016, 0.006), (sx * 0.75, -1.65 - k * 0.042, z), dark,
                               rot=(0, 0, 0.3)))
    P.append(c.box("sign", (0.62, 0.16, 0.006), (-0.55, -0.745, 0.006), c.mat("kerze"), rot=(0, 0, -4)))
    P.append(t.text_mesh("sign_text", "Einfahrt freihalten!", 0.052, (-0.55, -0.745, 0.0105), dark, None,
                         rot=(0, 0, -4), depth=0))
    door = c.join("door_panel", P)
    c.place(door, DOOR_PIVOT, parent_obj=root)
    return door


def build_exterior(root):
    drive = slab("exterior", (-3.0, -0.12, 3.05), (3.0, -0.02, 6.05), c.mat("asphalt"), nx=6,
                 warp=lambda x, y, z: (x, y, z + (0.07 * math.sin(x * 1.7) if z > 4 else 0)))
    line = strip("line", [(-1.75, -0.02, 3.3), (-1.72, -0.02, 4.6), (-1.78, -0.02, 5.8)], 0.1,
                 c.mat("kerze"), lift=0.008)           # über den Pflasterfugen (lift 0,004)
    line2 = strip("line", [(1.75, -0.02, 3.3), (1.8, -0.02, 4.4), (1.74, -0.02, 5.8)], 0.1,
                  c.mat("kerze"), lift=0.008)
    c.parent(c.join("exterior", [drive, line, line2]), root)


# ---------- D-026: Details innen ----------
def build_door_mechanics(g):
    """Torrahmen innen: senkrechte Führungsschienen, Kopfträger, Zugfedern mit Seilzug über Umlenkrollen."""
    grau, chrom, dark = c.mat("blech_grau"), c.mat("chrom"), c.mat("plastik_schwarz")
    slab("door_header", (-1.31, 2.19, 2.9), (1.31, 2.24, 2.95), grau).parent = g
    for sx in (-1, 1):
        x = sx * 1.37
        slab("door_guide", (sx * 1.29 - 0.02, 0, 2.905), (sx * 1.29 + 0.02, 2.19, 2.95), grau).parent = g
        turns, per = 12, 6
        pts = [(x + 0.02 * math.cos(i * 2 * math.pi / per), 1.0 + 0.75 * i / (turns * per),
                2.922 + 0.02 * math.sin(i * 2 * math.pi / per)) for i in range(turns * per + 1)]
        c.tube("door_spring", pts, 0.005, material=chrom, parent_obj=g, segments=4, smooth_steps=1)
        c.cylinder("spring_rod", 0.004, 0.3, (x, 0.86, 2.922), chrom, g, segments=6)
        bx("spring_foot", (0.05, 0.04, 0.056), (x, 0.71, 2.922), grau, g)
        bx("spring_hook", (0.012, 0.07, 0.012), (x, 1.775, 2.922), grau, g)
        # Seilzug: Feder -> Umlenkrolle -> hinteres Ende der Laufschiene
        c.tube("door_rope", [(x, 1.8, 2.922), (x, 2.26, 2.936), (x, 2.312, 2.9), (x - sx * 0.005, 2.3, 2.8),
                             (sx * 1.31, 2.23, 0.84)], 0.003, material=dark, parent_obj=g, segments=4,
               smooth_steps=1)
        c.cylinder("door_pulley", 0.04, 0.014, (x, 2.275, 2.9), grau, g, axis="x", segments=12)
        bx("pulley_mount", (0.05, 0.022, 0.056), (x, 2.275, 2.922), dark, g)


def build_wall_shelf(g):
    """Wandbrett über der Lochwand: Kartons, alte Farbdosen, Pinsel. Lokal: Wand bei z=0, Brett-Oberkante y=0."""
    s = c.empty("wall_shelf_grp", (-1.5, 2.2, back_z(-1.5, 2.2) + 0.004), g)
    s.rotation_quaternion = c.rot_g(0, 2.3, 0)                # folgt der gewölbten Wand wie die Lochwand
    span, grau, karton = c.mat("spanplatte"), c.mat("blech_grau"), c.mat("karton")
    bx("wall_shelf", (1.7, 0.03, 0.22), (0, -0.015, 0.11), span, s, rot=(0, 0, -0.6))
    for sx in (-1, 1):                                        # Konsolen aussen neben der Lochwand
        x = sx * 0.81
        bx("bracket", (0.03, 0.2, 0.012), (x, -0.13, 0.006), grau, s)
        bx("bracket", (0.03, 0.012, 0.2), (x, -0.036, 0.1), grau, s)
        bx("bracket", (0.02, 0.012, 0.25), (x, -0.12, 0.095), grau, s, rot=(-40, 0, 0))

    def carton(size, pos, yaw, label=True, open_flap=False):
        w, h, d = size
        # Gruppe als Empty: t.merge_by_material verträgt keine Meshes als Eltern anderer Meshes
        k = c.empty("carton_grp", pos, s)
        k.rotation_quaternion = c.rot_g(0, yaw, 0)
        bx("carton", size, (0, 0, 0), karton, k, origin="bottom")
        c.box("carton_tape", (w * 1.004, 0.004, 0.045), (0, h + 0.001, 0), c.mat("klebeband"), k)
        if label:
            c.box("carton_label", (w * 0.4, h * 0.35, 0.003), (-w * 0.12, h * 0.55, d / 2 + 0.001),
                  c.mat("papier"), k, rot=(0, 0, 4))
        if open_flap:
            c.box("carton_flap", (w, 0.006, d * 0.5), (0, h + 0.05, d * 0.66), karton, k, rot=(-55, 0, 0))

    carton((0.32, 0.2, 0.17), (-0.6, 0, 0.115), 6)
    carton((0.2, 0.13, 0.15), (-0.63, 0.2, 0.115), -9, label=False)
    carton((0.27, 0.17, 0.17), (0.62, 0, 0.115), -5, open_flap=True)

    def can(x, z, col, r=0.055, h=0.12, y=0.0, drips=(0.0,)):
        m = c.mat(col)
        c.cylinder("paint_can", r, h, (x, y, z), grau, s, segments=10, origin="bottom")
        c.cylinder("paint_band", r + 0.002, h * 0.5, (x, y + h * 0.22, z), m, s, segments=10, origin="bottom")
        c.cylinder("paint_lid", r * 0.9, 0.008, (x, y + h, z), c.mat("chrom"), s, segments=10, origin="bottom")
        for i, a in enumerate(drips):                         # Farbnasen über den Rand
            c.box("paint_drip", (0.014, 0.035 + 0.02 * (i % 2), 0.005),
                  (x + (r + 0.001) * math.sin(a), y + h - 0.02 - 0.01 * (i % 2), z + (r + 0.001) * math.cos(a)),
                  m, s, rot=(0, math.degrees(a), 0))

    can(-0.3, 0.1, "rot", drips=(0.2, -0.5))
    can(-0.16, 0.12, "blech_blau", r=0.06, h=0.14, drips=(0.5,))
    can(-0.17, 0.115, "kaese", r=0.042, h=0.09, y=0.148)      # kleine Dose obendrauf
    can(0.02, 0.1, "tor_gruen", drips=(-0.3, 0.4, 0.9))       # die Farbe vom Tor
    can(0.2, 0.12, "kerze", r=0.065, h=0.16, drips=(0.1,))
    can(0.38, 0.1, "ente_orange", r=0.045, h=0.1)
    # Pinsel quer über der grünen Dose
    bx("brush", (0.16, 0.014, 0.022), (0.0, 0.136, 0.1), c.mat("holz_hell"), s, rot=(0, 25, 0))
    c.box("brush_ferrule", (0.03, 0.016, 0.03), (0.075, 0.136, 0.065), c.mat("chrom"), s, rot=(0, 25, 0))
    c.box("brush_hair", (0.04, 0.012, 0.03), (0.105, 0.136, 0.051), c.mat("plastik_schwarz"), s, rot=(0, 25, 0))


def corner_web(g, sx, sz, r, gap):
    """Spinnwebe quer in einer oberen Raumecke (sx: −1 links/+1 rechts, sz: −1 hinten/+1 vorn).
    gap = Abstand der Fäden von den Wänden (über den Kabelkanälen grösser)."""
    from mathutils import Vector
    wall_x = left_x if sx < 0 else right_x
    wz = (lambda x, y: 2.95) if sz > 0 else back_z
    zc = wz(sx * 2.9, 2.6)
    xc = wall_x(2.6, zc)
    xa = xc - sx * r
    A = Vector((xa, 2.6, wz(xa, 2.6)))                        # an der Kante Decke/Vorder- bzw. Rückwand
    zb = zc - sz * r * 0.85
    B = Vector((wall_x(2.6, zb), 2.6, zb))                    # an der Kante Decke/Seitenwand
    yc = 2.6 - r * 0.8
    C = Vector((wall_x(yc, wz(xc, yc)), yc, wz(xc, yc)))      # in der senkrechten Raumecke
    n = Vector((-sx, -1, -sz)).normalized()
    A, B, C = (p + n * gap for p in (A, B, C))
    hub = (A + B + C) / 3
    rim = []
    for p, q in ((A, B), (B, C), (C, A)):                     # Randfäden hängen zur Mitte durch
        rim += [p, (p + q) / 2 + (hub - (p + q) / 2) * 0.22]
    mat, nn = c.mat("klebeband"), tuple(n)
    for p in rim:
        strip("web", [tuple(hub), tuple(p)], 0.006, mat, normal=nn, lift=0).parent = g
    for f, w in ((1.0, 0.007), (0.72, 0.005), (0.46, 0.005), (0.22, 0.004)):
        loop = [tuple(hub + (p - hub) * (f * (0.93 if i % 2 and f < 1 else 1))) for i, p in enumerate(rim)]
        strip("web", loop + loop[:2], w, mat, normal=nn, lift=0.0005).parent = g


def vent_grille():
    """Lüftungsgitter (lokal, Rückseite z=0): Rahmen und schräge Lamellen."""
    P = [bx("vent", (0.3, 0.2, 0.014), (0, 0, 0.007), c.mat("kerze"))]
    P.append(c.box("vent", (0.26, 0.16, 0.002), (0, 0, 0.0145), c.mat("plastik_schwarz")))
    for i in range(5):
        P.append(c.box("vent", (0.26, 0.022, 0.005), (0, -0.064 + i * 0.032, 0.019), c.mat("kerze"),
                       rot=(35, 0, 0)))
    return P


def build_small_details(g):
    """Lüftungsgitter, Kabelhaken, Spinnweben, Reifenspuren und Kratzer."""
    dark, asphalt = c.mat("plastik_schwarz"), c.mat("asphalt")
    device("vent_right", vent_grille(), "right", 1.5, 0.45, g, tilt=-2)
    device("vent_back", vent_grille(), "back", -0.1, 2.2, g, tilt=1.5)

    # Haken mit aufgewickeltem Verlängerungskabel an der rechten Wand
    orange = c.mat("ente_orange")
    P = [bx("hook", (0.08, 0.12, 0.01), (0, 0.17, 0.005), c.mat("blech_grau")),
         bx("hook", (0.025, 0.025, 0.13), (0, 0.16, 0.065), c.mat("blech_grau")),
         bx("hook", (0.025, 0.06, 0.02), (0, 0.185, 0.125), c.mat("blech_grau"))]
    for k, (maj, dx, dz, tilt) in enumerate(((0.16, 0.0, 0.04, 3), (0.15, 0.012, 0.062, -4),
                                             (0.165, -0.01, 0.084, 2), (0.14, 0.005, 0.105, -2))):
        P.append(c.torus("cable_coil", maj, 0.011, (dx, 0.16 - maj - 0.004, dz), orange, rot=(0, 0, tilt * 4),
                         major_seg=14, minor_seg=4, axis="z"))
    P.append(c.tube("cable_coil", [(0.1, -0.1, 0.1), (0.13, -0.22, 0.07), (0.11, -0.36, 0.04)], 0.011,
                    material=orange, segments=4))
    P.append(c.cylinder("cable_plug", 0.022, 0.07, (0.105, -0.4, 0.035), dark, segments=8, rot=(0, 0, -8)))
    device("cable_hook", P, "right", 0.75, 1.5, g)

    corner_web(g, -1, 1, 0.6, 0.006)                          # vorn links: keine Kabelkanäle im Weg
    corner_web(g, -1, -1, 0.5, 0.045)
    corner_web(g, 1, -1, 0.42, 0.045)

    # Reifenspuren vom Tor in den Raum (Profil-Winkel), liegen unter dem Ölfleck
    for x0 in (-0.68, 0.78):
        for i in range(30):
            if i > 19 and i % 3 == 0 or i > 26:
                continue                                      # Spur verliert sich
            z = 2.9 - i * 0.085
            x = x0 + 0.06 * math.sin(z * 1.1)
            strip("tire_track", [(x - 0.075, 0, z), (x, 0, z - 0.045), (x + 0.075, 0, z)], 0.036, asphalt,
                  lift=0.002).parent = g
    # Kratzer: Torkante schleift, Bürostuhl-Rollen vor der Werkbank
    putz = c.mat("putz")
    for pts in ([(-0.32, 0, 2.62), (-0.05, 0, 2.5), (0.2, 0, 2.47)], [(-0.2, 0, 2.7), (0.12, 0, 2.6)],
                [(0.1, 0, 2.35), (0.42, 0, 2.3)], [(-1.9, 0, -1.45), (-1.6, 0, -1.3), (-1.25, 0, -1.38)],
                [(-1.75, 0, -1.2), (-1.5, 0, -1.12), (-1.3, 0, -1.2)], [(-1.2, 0, -1.7), (-1.05, 0, -1.45)],
                [(1.6, 0, -1.9), (1.75, 0, -1.6), (1.7, 0, -1.4)]):
        strip("scratch", pts, 0.012, putz, lift=0.003).parent = g


def build_power_meter(root):
    """Stromzähler neben der Unterverteilung: schwarzer Kasten, Zählwerk, Drehscheibe, Plombe."""
    dark, weiss, chrom = c.mat("plastik_schwarz"), c.mat("kerze"), c.mat("chrom")
    P = [c.box("power_meter", (0.2, 0.3, 0.1), (0, 0, 0.05), dark, bevel=0.014, bevel_segments=2),
         bx("pm", (0.19, 0.08, 0.075), (0, -0.185, 0.0375), c.mat("asphalt")),     # Klemmendeckel
         c.box("pm", (0.15, 0.13, 0.004), (0, 0.045, 0.101), weiss)]
    for i in range(6):                                        # Zählwerk, letzte Stelle rot
        P.append(c.box("pm", (0.017, 0.026, 0.003), (-0.05 + i * 0.02, 0.08, 0.1035),
                       c.mat("rot" if i == 5 else "plastik_schwarz")))
    P.append(c.box("pm", (0.12, 0.009, 0.003), (0, 0.03, 0.1035), chrom))          # Drehscheibe (rote Marke läuft im Spiel)
    P.append(t.text_mesh("pm_kwh", "kWh", 0.02, (0.04, 0.0, 0.1035), dark, None, depth=0))
    for sx in (-1, 1):
        P.append(c.cylinder("pm", 0.008, 0.006, (sx * 0.07, -0.185, 0.077), chrom, axis="z", segments=6))
    P.append(c.cylinder("pm", 0.009, 0.008, (0.075, -0.13, 0.078), c.mat("gold"), axis="z", segments=6))  # Plombe
    device("power_meter", P, "front", 2.03, 1.6, root, tilt=-2)


def wrap_y(obj, r, zc):
    """Biegt ein flaches Mesh (Blick +Z) um einen stehenden Zylinder (Achse Y bei glTF z=zc, Radius r)."""
    for v in obj.data.vertices:
        a = v.co.x / r
        v.co.x, v.co.y = r * math.sin(a), -(zc + r * math.cos(a))
    obj.data.update()
    return obj


def build_extinguisher(root):
    """Feuerlöscher links neben dem Tor, Aufkleber „Für Netzteile“ (Pillar 5)."""
    rot, dark, chrom, grau = c.mat("rot"), c.mat("plastik_schwarz"), c.mat("chrom"), c.mat("blech_grau")
    R, ZC = 0.07, 0.085
    P = [c.cylinder("extinguisher", R, 0.38, (0, 0, ZC), rot, segments=14, bevel=0.008),
         bx("ex", (0.1, 0.34, 0.012), (0, 0.02, 0.006), grau),                      # Wandhalter
         c.torus("ex", R + 0.004, 0.006, (0, 0.09, ZC), chrom, major_seg=14, minor_seg=4),
         c.sphere("ex", R, (0, 0.185, ZC), rot, scale=(1, 0.5, 1), segments=14, rings=5),
         c.cylinder("ex", R + 0.003, 0.022, (0, -0.185, ZC), dark, segments=14),
         c.cylinder("ex", 0.02, 0.06, (0, 0.24, ZC), chrom, segments=8),
         bx("ex", (0.03, 0.022, 0.12), (0, 0.275, ZC + 0.02), dark),
         bx("ex", (0.03, 0.014, 0.15), (0, 0.305, ZC + 0.035), dark, rot=(-12, 0, 0)),  # Hebel
         c.torus("ex", 0.014, 0.003, (0.03, 0.285, ZC), c.mat("ente_gelb"), major_seg=8, minor_seg=4, axis="z"),
         c.cylinder("ex", 0.016, 0.012, (0.027, 0.245, ZC), chrom, axis="x", segments=8),  # Manometer
         c.tube("ex", [(-0.018, 0.25, ZC), (-0.07, 0.25, ZC + 0.02), (-0.092, 0.15, ZC + 0.02),
                       (-0.09, -0.05, ZC + 0.01)], 0.009, material=dark, segments=4),
         c.cylinder("ex", 0.012, 0.06, (-0.09, -0.08, ZC + 0.01), dark, segments=8, radius_top=0.009)]

    def band(y0, y1, a0, r, material, n=7):
        """Streifen auf dem Mantel (folgt der Rundung), Winkel ±a0."""
        verts = [(r * math.sin(-a0 + 2 * a0 * i / n), y, ZC + r * math.cos(-a0 + 2 * a0 * i / n))
                 for i in range(n + 1) for y in (y0, y1)]
        faces = [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n)]
        P.append(face_towards(c.mesh_from_pydata("ex_label", verts, faces, material), (0, 0, 1)))

    band(-0.1, 0.05, 0.66, R + 0.0012, c.mat("kerze"))        # Etikett
    band(-0.058, -0.03, 0.56, R + 0.0022, rot)
    band(-0.078, -0.07, 0.56, R + 0.0022, dark)
    for txt, size, y in (("Für", 0.02, 0.022), ("Netzteile", 0.0165, -0.004)):
        P.append(wrap_y(t.text_mesh("ex_text", txt, size, (0, y, 0), dark, None, depth=0), R + 0.0022, ZC))
    device("extinguisher", P, "front", -1.95, 0.85, root, tilt=1.5)


def build_house_door(root, night):
    """Verbindungstür zum Wohnhaus in der linken Wand. Gruppe `house_door` (Empty, Mitte Unterkante auf der
    Wandfläche, lokal +Z = in den Raum) mit Blatt, Zarge, Klinke und Zettel; Lichtspalt unter `lights_night`."""
    lean = 0.09 / 2.6 * (3 - HD_Z) / 6                         # Wand kippt oben herein
    g = c.empty("house_door", (-2.935, 0, HD_Z), root, up=(lean, 1, 0), fwd=(1, 0, 0), size=0.3)
    t.door("house_door", (0, 0, 0), g, w=HD_W, h=HD_H, color="holz_dunkel", frame="holz_hell", knob=1,
           glass=False, letterbox=False, step=False)
    o = {k.name: k for k in g.children}
    c.join("house_door_leaf", [o["house_door_leaf"], o["house_door_panel_0"], o["house_door_panel_1"]])
    c.join("house_door_frame", [o[f"house_door_frame_{k}"] for k in range(3)])
    c.join("house_door_handle", [o["house_door_knob"], o["house_door_knob_neck"], o["house_door_escutcheon"],
                                 o["house_door_lock"]])
    # Zettel: Papier, schief, zwei Klebeband-Streifen, Gekritzel
    dark = c.mat("plastik_schwarz")
    N = [c.box("house_door_note", (0.17, 0.21, 0.002), (0, 0, 0), c.mat("papier"))]
    for x, r in ((-0.06, 35), (0.065, -28)):
        N.append(c.box("tape", (0.06, 0.02, 0.002), (x, 0.1, 0.0015), c.mat("klebeband"), rot=(0, 0, r)))
    for i, w in enumerate((0.12, 0.1, 0.13, 0.07, 0.11)):
        N.append(c.box("scribble", (w, 0.009, 0.001), (-0.065 + w / 2, 0.055 - i * 0.028, 0.0015), dark,
                       rot=(0, 0, (0.8, -1.2, 0.5, -0.6, 1.0)[i])))
    c.place(c.join("house_door_note", N), (-0.03, 1.5, -0.001), (0, 0, 7), g)
    # Lichtspalt: dünne Fläche vor der Unterkante des Blatts
    w = HD_W / 2 - 0.012
    glow = c.mesh_from_pydata("house_door_gap_glow", [(-w, 0.002, -0.019), (w, 0.002, -0.019),
                                                      (w, 0.017, -0.019), (-w, 0.017, -0.019)],
                              [(0, 1, 2, 3)], c.mat_glow("window"), g)
    t.to_night(face_towards(glow, (0, 0, 1)), night)
    # dunkle Rückwand im Durchbruch (bündig mit der Wand-Aussenseite; dahinter steht das Wohnhaus)
    back = slab("house_door_back", (-3.05, -0.1, HD_Z - HD_HOLE), (-3.03, HD_H + 0.04, HD_Z + HD_HOLE), dark,
                warp=left_warp)
    c.parent(back, root)
    c.empty("anchor_house_door", (left_x(1.0, HD_Z) + 0.03, 1.0, HD_Z), root, fwd=(1, 0, 0), size=0.3)


# ---------- D-026: Details aussen ----------
def build_exterior_details(root, g, night):
    """Sockel, Torzarge, Flachdach-Rand, Regenrinne, Aussenlampe, Hausnummer, Fenster aussen, Pflaster.
    Links (x < −3,1) bleibt frei: dort steht das Wohnhaus."""
    ziegel, weiss, dark, putz = c.mat("ziegel"), c.mat("kerze"), c.mat("plastik_schwarz"), c.mat("putz")

    def add(o):
        o.parent = g
        return o

    # Klinker-Sockel (vorn, rechts, hinten; links nur das freie Stück vor dem Wohnhaus) mit Fugen
    add(slab("plinth", (-3.07, -0.12, 3.05), (-1.27, 0.35, 3.07), ziegel))
    add(slab("plinth", (1.27, -0.12, 3.05), (3.07, 0.35, 3.07), ziegel))
    add(slab("plinth", (3.05, -0.12, -3.07), (3.07, 0.35, 3.07), ziegel))
    add(slab("plinth", (-3.05, -0.12, -3.07), (3.07, 0.35, -3.05), ziegel, nx=12, warp=back_warp))
    add(slab("plinth", (-3.07, -0.12, 2.1), (-3.05, 0.35, 3.07), ziegel))
    for x0, x1 in ((-3.07, -1.27), (1.27, 3.07)):
        for r, y in enumerate((0.085, 0.2)):
            add(slab("joint", (x0, y, 3.07), (x1, y + 0.012, 3.073), putz))
        for r, (ya, yb) in enumerate(((-0.02, 0.085), (0.097, 0.2), (0.212, 0.35))):
            k = 0
            while (x := x0 + 0.12 + 0.3 * k + 0.15 * (r % 2)) < x1 - 0.05:
                add(slab("joint", (x, ya, 3.07), (x + 0.012, yb, 3.073), putz))
                k += 1
    for y in (0.085, 0.2):
        add(slab("joint", (3.07, y, -3.07), (3.073, y + 0.012, 3.07), putz))

    # Torzarge aussen und Laibung (folgt den schiefen Pfeilern)
    wl = lambda x, y, z: (x - 0.02 * y / DOOR_H, y, z)
    wr = lambda x, y, z: (x + 0.012 * y / DOOR_H, y, z)
    add(slab("door_trim", (-1.27, 0, 3.05), (-1.2, DOOR_H, 3.07), weiss, warp=wl))
    add(slab("door_trim", (1.2, 0, 3.05), (1.27, DOOR_H, 3.07), weiss, warp=wr))
    add(slab("door_trim", (-1.3, DOOR_H, 3.05), (1.29, DOOR_H + 0.075, 3.07), weiss))
    add(slab("door_reveal", (-1.2, 0, 2.95), (-1.188, DOOR_H, 3.07), weiss, warp=wl))
    add(slab("door_reveal", (1.188, 0, 2.95), (1.2, DOOR_H, 3.07), weiss, warp=wr))
    add(slab("door_reveal", (-1.22, DOOR_H - 0.012, 2.95), (1.212, DOOR_H, 3.07), weiss))

    # Flachdach mit Traufbrett, Regenrinne vorn, Fallrohr vorn rechts
    add(slab("roof", (-3.05, 2.7, -3.23), (3.1, 2.78, 3.09), c.mat("dach_grau")))
    add(slab("fascia", (-3.05, 2.57, 3.05), (3.07, 2.7, 3.09), c.mat("holz_dunkel")))
    t.gutter("garage", -3.05, 3.08, 2.66, 3.09, g, downpipe_x=2.8)

    # Hausnummer 42a: blaues Emailleschild, leicht schief
    bx("number_plate", (0.4, 0.26, 0.012), (1.85, 1.72, 3.056), c.mat("blech_blau"), g, rot=(0, 0, -3))
    t.text_mesh("number_text", "42a", 0.17, (1.85, 1.72, 3.064), weiss, g, rot=(0, 0, -3), depth=0.005)
    for sx in (-1, 1):
        c.cylinder("number_screw", 0.008, 0.004, (1.85 + sx * 0.17, 1.72 - sx * 0.009, 3.063), c.mat("chrom"), g,
                   axis="z", segments=6)

    # Fenster aussen (innen sitzt `window`): Rahmen, Sprossen, Glas mit Glanz, Fensterbank
    y0 = WIN_Y - 0.32
    lean = 0.07 / 2.6 * (WIN_Z + 3) / 6
    w = c.empty("window_out_grp", (right_x(y0, WIN_Z) + 0.1, y0, WIN_Z), g, up=(-lean, 1, 0), fwd=(1, 0, 0))
    t.window("window_out", 1.0, 0.64, (0, 0, 0.035), w, frame="holz_hell", sill=None, bars=(2, 2),
             frame_depth=0.06)
    bx("window_out_sill", (1.14, 0.04, 0.11), (0, -0.02, 0.055), c.mat("holz_hell"), w, rot=(4, 0, 0))
    device("vent_out", vent_grille(), "right_out", 1.5, 0.62, g, tilt=2)

    # Einfahrt: Pflasterfugen (versetzt), Pfütze, kleiner Ölfleck
    Y = -0.02
    for r in range(6):
        z0 = 3.05 + r * 0.5
        if r:
            add(strip("paving", [(-3, Y, z0), (-1, Y, z0 + 0.012), (1.2, Y, z0 - 0.008), (3, Y, z0 + 0.005)],
                      0.022, dark))
        for k in range(10):
            x = -3 + 0.62 * k + (0.31 if r % 2 else 0.05)
            if abs(x) < 2.95:
                add(strip("paving", [(x, Y, z0 + 0.011), (x + 0.008 * (-1) ** k, Y, z0 + 0.489)], 0.022, dark))
    add(blob("puddle", -0.75, 4.75, [0.52, 0.6, 0.47, 0.38, 0.44, 0.62, 0.55, 0.4, 0.33, 0.42, 0.56, 0.48],
             0.007, c.mat("pfuetze"), y0=Y))
    add(blob("puddle", -1.32, 5.2, [0.16, 0.2, 0.15, 0.13, 0.18, 0.21, 0.14], 0.007, c.mat("pfuetze"), y0=Y))
    add(blob("oil_out", 0.55, 3.85, [0.2, 0.16, 0.22, 0.14, 0.18, 0.24, 0.17, 0.13], 0.007, dark, y0=Y))

    # Aussenlampe über dem Tor mit Bewegungsmelder; Glow unter lights_night, Anker anchor_outdoor_lamp_light
    t.wall_lamp("outdoor_lamp", (0, 2.3, 3.05), root, night)
    o = bpy.data.objects
    L = [o["outdoor_lamp_plate"], o["outdoor_lamp_arm"], o["outdoor_lamp_shade"], o["outdoor_lamp_bulb"],
         bx("sensor", (0.07, 0.07, 0.05), (0.2, 2.27, 3.075), weiss, root),
         c.sphere("sensor", 0.028, (0.2, 2.255, 3.1), dark, root, segments=8, rings=4)]
    c.join("outdoor_lamp", L)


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

    # D-026: Details. Nachts leuchtende Teile hängen unter `lights_night` (Spiel blendet ein).
    night = c.empty("lights_night", (0, 0, 0), root)
    details = c.empty("details", (0, 0, 0), root)
    build_door_mechanics(details)
    build_wall_shelf(details)
    build_small_details(details)
    build_power_meter(root)
    build_extinguisher(root)
    build_house_door(root, night)
    ext = c.empty("exterior_details", (0, 0, 0), root)
    build_exterior_details(root, ext, night)
    t.merge_by_material(details, "details")
    t.merge_by_material(ext, "exterior_details")
    c.empty("anchor_door_light", (0, 2.0, 2.8), root, size=0.3)   # Licht aus dem Tor auf die Einfahrt

    c.empty("anchor_workbench", (-1.5, 0, -2.5), root, size=0.3)
    c.empty("anchor_shelf", (1.8, 0, -2.6), root, size=0.3)
    c.empty("anchor_chair", (-1.5, 0, -1.7), root, size=0.3)
    c.empty("anchor_coffee_corner", (-2.6, 0, -1.0), root, size=0.3)
    c.empty("anchor_spawn", (0, 0, 2.5), root, size=0.3)   # Identität = Blick −Z

    # Schwingtor: Unterkante schwingt nach aussen und oben, Oberkante läuft in der Deckenschiene nach innen.
    # Offen liegt das Blatt waagerecht unter der Decke (innen von pz − DOOR_H bis pz), wie vorher.
    px, py, pz = DOOR_PIVOT

    def sample(keys, t):
        """Wert zur Zeit t: zwischen zwei Schlüsseln weich (smoothstep)."""
        for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
            if t <= t1:
                u = (t - t0) / (t1 - t0)
                return v0 + (v1 - v0) * u * u * (3 - 2 * u)
        return keys[-1][1]

    def door_keys(a, keys, squash=None):
        for f in range(0, 2 * c.FPS + 1, 2):                 # dicht abtasten: Schiene und Drehung bleiben gekoppelt
            sec = f / c.FPS
            deg = sample(keys, sec)
            s = sample(squash, sec) if squash else 1
            slide = DOOR_H * (1 - math.cos(math.radians(max(0.0, min(deg, 90)))))
            a.key(door, sec, loc=(px, py - DOOR_H * (1 - s), pz - slide), rot=(-deg, 0, 0), scale=(1, s, 1))

    with c.Anim("door_open", 2.0) as a:
        door_keys(a, ((0.0, 0), (0.08, 3), (0.14, 0.5), (0.22, 4), (0.3, 1), (0.5, -1.5),
                      (1.45, 93), (1.65, 88), (1.82, 90.8), (2.0, 90)))
    with c.Anim("door_close", 2.0) as a:
        # Aufschlag: Squash 0,95 zum Boden hin (Pivot liegt oben, daher absenken)
        door_keys(a, ((0.0, 90), (0.25, 92), (1.4, 0), (1.55, -4), (1.7, 0), (1.8, -1.2), (2.0, 0)),
                  squash=((0.0, 1), (1.35, 1), (1.42, 0.95), (1.6, 1.03), (1.8, 0.99), (2.0, 1)))
    with c.Anim("lamp_flicker", 1.2) as a:
        for sec, s in ((0.0, 0), (0.1, 1), (0.2, 0), (0.4, 1), (0.5, 0), (0.75, 1), (0.85, 0),
                     (1.0, 1), (1.2, 1)):
            a.key(glow, sec, scale=(s, s, s), interp="CONSTANT")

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
c.run(build, "garage_room", "garage", size=None, budget=13400, do_preview=False)   # 40 000 gesamt
if "--no-preview" not in sys.argv:
    render("garage_room", (0, 1.7, 2.5), (0, 1.5, -3))                       # Spielerblick
    render("garage_room_door", (-0.6, 1.7, -2.2), (0.2, 1.2, 3), lamp_on=True)
    render("garage_room_open", (-0.6, 1.7, -2.2), (0.2, 1.2, 3), door_deg=90, lamp_on=True)
    render("garage_room_outside", (2.6, 2.2, 8.5), (0, 1.0, 3), door_deg=90)
    render("garage_room_front", (-0.9, 1.6, 6.3), (0.3, 1.25, 3))             # Tor zu: Schloss, Schild, Lampe
    render("garage_room_house_door", (0.6, 1.6, 0.9), (-3, 1.1, 0.1), lamp_on=True)
    render("garage_room_bench", (-0.9, 1.7, -0.6), (-1.6, 1.9, -3))          # Wandbrett über der Werkbank
    render("garage_room_side", (8.5, 2.0, 5.5), (3, 1.2, 0), door_deg=0)     # rechte Aussenwand
