"""RAM-Riegel mit Kühlblech (MODELLE.md 4.9). Pivot Mitte Kontaktleiste unten, Länge entlang X, +Z = Chipseite,
kommt von +Y (slot_ram_*). Nur der Umriss des Kühlblechs und die Deko unterscheiden die Modelle."""
import common as c
import teile as t

L, T = 0.133, 0.0016   # Platinenlänge, -dicke
F = T / 2


def build(name, pcb_h, notch_x, spreader, spreader_col, deco=None):
    """spreader: Umriss des Kühlblechs [(x, y)], deco(body, z_front) baut Extras auf der Vorderseite."""
    root = c.root(name)
    body = c.parent(c.empty("body"), root)
    gr, bk, au, sp = (c.mat(n) for n in ("platine_gruen", "plastik_schwarz", "gold", spreader_col))
    h = 0.0016
    out = [(-L / 2, 0), (notch_x - h, 0), (notch_x - h, 0.004), (notch_x + h, 0.004), (notch_x + h, 0), (L / 2, 0),
           (L / 2, 0.0085), (L / 2 - 0.002, 0.0095), (L / 2 - 0.002, 0.0125), (L / 2, 0.0135), (L / 2, pcb_h),
           (-L / 2, pcb_h), (-L / 2, 0.0135), (-L / 2 + 0.002, 0.0125), (-L / 2 + 0.002, 0.0095), (-L / 2, 0.0085)]
    t.plate_xy("pcb", out, T, gr, body)
    pins = [c.box("p", (0.0018, 0.004, T + 0.0004), (-0.064 + i * 0.0032, 0.0023, 0), au, body)
            for i in range(41) if abs(-0.064 + i * 0.0032 - notch_x) > 0.003]
    t.J("contacts", pins, smooth=False)
    # Chips unter dem Blech (sichtbar nur von unten / an der Kante)
    xs = [s * (0.0115 + k * 0.0143) for s in (-1, 1) for k in range(4)]
    t.J("chips", [c.box("p", (0.0108, 0.0120, 0.0016), (x, 0.0165, s * (F + 0.0008)), bk, body)
                  for x in xs for s in (-1, 1)], smooth=False)
    # Kühlblech: zwei Bleche (vorn/hinten) mit gleichem Umriss, oben ein Clip über die Kante
    zf = F + 0.0016 + 0.0006
    for s, nm in ((1, "spreader_front"), (-1, "spreader_back")):
        t.plate_xy(nm, spreader, 0.0012, sp, body, z=s * zf)
    for i, x in enumerate((-0.045, 0.045)):
        c.box(f"clip_{i}", (0.006, 0.0015, 2 * zf + 0.0012), (x, pcb_h + 0.0006, 0), c.mat("chrom"), body)
    if deco:
        deco(body, zf + 0.0006)
    t.defekt(body, scorch=[((0.03, 0.02, zf + 0.0014), "z", 0.007)], smoke=(0.03, pcb_h + 0.02, 0), smoke_size=0.012)
    c.bpy.context.view_layer.update()
    t.part_anims(body, tilt=(0, 0, 8))


def stripes(body, z, xs, y0, y1, col, w=0.004, slant=0.006):
    """Schräge Rennstreifen (flache Parallelogramme) auf der Vorderseite."""
    for i, x in enumerate(xs):
        t.prism(f"stripe_{i}", [(x, y0, z), (x + w, y0, z), (x + w + slant, y1, z), (x + slant, y1, z)],
                (0, 0, 0.0004), c.mat(col), body)
