"""CPU-Bausteine (MODELLE.md 3.4, 4.9): Chip, Tower-Lamellen, Lüfter. Pivot Mitte Kontaktfläche unten,
Lüfter/Kühler nach +Y, +Z = Dreiecks-Markierung. Platz im Gehäuse: Kühler in Board-Z höchstens bis +0,032
(RAM-Slots ab +0,036), Höhe bis 0,15 (Netzteil darüber)."""
import math

import common as c
import teile as t


def chip(body, size=0.045):
    cr, au, gr = (c.mat(n) for n in ("chrom", "gold", "platine_gruen"))
    B = lambda s, p, m, **k: c.box("p", s, p, m, body, origin="bottom", **k)
    parts = [B((size, 0.0008, size), (0, 0, 0), au), B((size - 0.001, 0.0007, size - 0.001), (0, 0.0008, 0), gr),
             B((size - 0.006, 0.0025, size - 0.006), (0, 0.0015, 0), cr, bevel=0.0007)]
    e, w = size / 2 - 0.0005, 0.007
    parts.append(c.mesh_from_pydata("p", [(e, 0.0015, e), (e, 0.0015, e - w), (e - w, 0.0015, e),
                                          (e, 0.0032, e), (e, 0.0032, e - w), (e - w, 0.0032, e)],
                                    [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], au, body))
    return t.J("chip", parts)


def tower(name, body, x_w, z0, z1, y0, y1, n_fins, pipes_x, cap_mat="kupfer"):
    """Lamellenpaket (Lamellen quer zu Y gestapelt) von y0 bis y1, Heatpipes von der Bodenplatte hoch."""
    cr, cu = c.mat("chrom"), c.mat("kupfer")
    zm, d = (z0 + z1) / 2, z1 - z0
    fins = [c.box("p", (x_w, 0.0012, d), (0, y0 + i * (y1 - y0) / (n_fins - 1), zm), cr, body) for i in range(n_fins)]
    t.J(name + "_fins", fins, smooth=False)
    pipes = [c.cylinder("p", 0.003, y1 - 0.004 + 0.004, (px, 0.004, zm), cu, body, origin="bottom", segments=6)
             for px in pipes_x]
    pipes += [c.cylinder("p", 0.0038, 0.004, (px, y1 + 0.0006, zm), c.mat(cap_mat), body, origin="bottom", segments=6)
              for px in pipes_x]
    t.J(name + "_pipes", pipes)


def fan(name, body, size, y, z, tilt=0.0):
    """Lüfter mit Achse Z: Rahmen `<name>_frame` steht, `<name>` (Rotor) dreht um die lokale Y des Halters."""
    mount = c.parent(c.empty(name + "_mount", (0, y, z), body, size=0.02), body)
    mount.rotation_quaternion = c.rot_g(90, 0, tilt)
    bk, cr = c.mat("plastik_schwarz"), c.mat("chrom")
    n, ri, ro, h = 16, size * 0.44, size / 2, 0.012
    v, f = [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        ca, sa = math.cos(a), math.sin(a)
        k = ro / max(abs(ca), abs(sa))
        v += [(ri * ca, h / 2, ri * sa), (k * ca, h / 2, k * sa), (k * ca, -h / 2, k * sa), (ri * ca, -h / 2, ri * sa)]
    for i in range(n):
        p, q = 4 * i, 4 * ((i + 1) % n)
        f += [(p + j, p + (j + 1) % 4, q + (j + 1) % 4, q + j) for j in range(4)]
    fr = [c.mesh_from_pydata("p", v, f, bk, mount)]
    fr += [c.box("p", (size * 0.9, 0.002, 0.004), (0, -h / 2, 0), bk, mount, rot=(0, 45 * s, 0)) for s in (-1, 1)]
    t.J(name + "_frame", fr)
    rotor = [c.cylinder("p", size * 0.14, h * 0.9, (0, 0, 0), bk, mount, segments=10),
             c.cylinder("p", size * 0.1, 0.0008, (0, h * 0.45 + 0.0004, 0), c.mat("gold"), mount, segments=8)]
    for i in range(7):
        a = i * 360 / 7
        r = size * 0.29
        rotor.append(c.box("p", (size * 0.3, 0.0015, size * 0.16),
                           (r * math.cos(math.radians(a)), 0, -r * math.sin(math.radians(a))), bk, mount, rot=(22, a + 12, 0)))
    rot = t.J(name, rotor)
    rot.location = (0, 0, 0)  # join behält die Lage des ersten Teils (Nabe in der Mitte)
    return rot
