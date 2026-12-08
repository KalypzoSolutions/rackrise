import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math

# Platte "Drehscheibe 500" (MODELLE.md 4.1 Nr. 5). Pivot Mitte Unterseite, +Z = SATA-Seite, Bay: kommt von -Z.
OUT = (0, 0, -1)


def spiral(turns=1.6, r0=0.003, r1=0.021, n=12):
    pts = []
    for i in range(n):
        t = i / (n - 1)
        a = t * turns * 2 * math.pi
        r = r0 + (r1 - r0) * t
        pts.append((r * math.cos(a), 0, r * math.sin(a)))
    return pts


def state(name, body, defekt):
    st = c.empty(name, parent=body, size=0.02)
    c.parent(st, body)
    top = 0.022
    if defekt:
        c.box("cover", (0.1, 0.002, 0.12), (0, 0.021, -0.01), c.mat("blech_grau"), st)
        # gewoelbter Deckel
        c.sphere("cover_bulge", 0.045, (0, 0.0215, -0.01), c.mat("blech_grau"), st, scale=(0.9, 0.05, 1.1), segments=10, rings=4)
        top = 0.0235
    else:
        c.box("cover", (0.1, 0.002, 0.12), (0, 0.021, -0.01), c.mat("blech_grau"), st)
    # Etikett + Spirale
    c.cylinder("label", 0.03, 0.0008, (0, top + 0.0004 - (0.0005 if not defekt else 0), -0.02), c.mat("papier"), st, segments=12)
    ly = top + 0.0012 if not defekt else top + 0.0005
    sp = c.tube("label_spiral", spiral(), 0.0022, (0, ly, -0.02), c.mat("plastik_schwarz"), st, segments=4, smooth_steps=1)
    # Schrauben (dick), eine fehlt beim defekten
    n = 0
    for sx in (-0.042, 0.042):
        for sz in (-0.058, -0.01, 0.038):
            n += 1
            if defekt and n == 4:
                continue
            c.cylinder(f"screw_{n}", 0.0065, 0.0035, (sx, 0.0225 if not defekt else 0.0225, sz),
                       c.mat("chrom"), st, segments=6)
    if defekt:
        # Zickzack-Riss im Etikett + Rauchfleck-Kratzer
        zz = [(-0.026, 0, -0.01), (-0.012, 0, 0.0), (-0.004, 0, -0.016), (0.008, 0, 0.004), (0.018, 0, -0.012), (0.028, 0, -0.002)]
        c.tube("label_crack", zz, 0.0016, (0, top + 0.0012, -0.02), c.mat("blech_grau"), st, segments=4, smooth_steps=1)
    else:
        for i, (px, pz, ry) in enumerate(((0.025, 0.045, 25), (-0.025, 0.05, -15))):
            c.box(f"scratch_{i}", (0.034, 0.0004, 0.004), (px, 0.0221, pz - 0.03), c.mat("plastik_schwarz"), st, rot=(0, ry, 0))
    return st


def anim(body):
    sq = lambda a, o: (o, o, a)  # Einsteckachse Z
    with c.Anim("install", 1.5) as a:
        a.key(body, 0.0, loc=(0, 0, -0.12), rot=(8, 0, 0), scale=(1, 1, 1))
        a.key(body, 0.3, loc=(0, 0.01, -0.135), rot=(10, 0, 0), scale=(1, 1, 1))
        a.key(body, 1.1, loc=(0, 0, 0), rot=(0, 0, 0), scale=sq(0.85, 1.08))
        a.key(body, 1.3, loc=(0, 0, 0), rot=(0, 0, 0), scale=sq(1.05, 0.98))
        a.rest(body, 1.5)
    with c.Anim("remove", 1.0) as a:
        a.rest(body, 0.0)
        a.key(body, 0.2, loc=(0, 0, 0.006), rot=(0, 0, 0), scale=sq(0.9, 1.05))
        a.key(body, 0.6, loc=(0, 0.004, -0.17), rot=(-2, 0, 0), scale=sq(1.1, 0.95))
        a.key(body, 0.8, loc=(0, 0, -0.145), rot=(1, 0, 0), scale=(1, 1, 1))
        a.key(body, 1.0, loc=(0, 0, -0.15), rot=(0, 0, 0), scale=(1, 1, 1))
    with c.Anim("failing_shake_loop", 0.5) as a:
        a.rest(body, 0.0)
        frames = [(2, 0.0015, 0, -0.0015, 2), (3, -0.001, 0.004, 0.001, -2), (5, 0.0015, 0, 0.0015, -2),
                  (6, -0.0015, 0, 0.0005, 2), (8, 0.001, 0, -0.001, 2), (9, 0.0015, 0.004, 0.001, -2),
                  (11, -0.0015, 0, 0.0015, -2)]
        for f, x, y, z, r in frames:
            a.key(body, f / 24, loc=(x, y, z), rot=(r * 0.5, 0, r), scale=(1, 1, 1))
        a.rest(body, 0.5)


def build():
    root = c.root("drehscheibe_500")
    body = c.empty("body", parent=root, size=0.05)
    c.parent(body, root)
    # Gehaeuse (chrom), PCB unten (gruen), SATA-Stecker +Z
    c.box("housing", (0.102, 0.017, 0.125), (0, 0.0115, -0.011), c.mat("chrom"), body, bevel=0.003, bevel_segments=1)
    c.box("pcb", (0.09, 0.003, 0.1), (0, 0.0015, -0.015), c.mat("platine_gruen"), body)
    c.box("sata_data", (0.036, 0.009, 0.02), (-0.02, 0.0075, 0.0635), c.mat("plastik_schwarz"), body)
    c.box("sata_power", (0.06, 0.009, 0.014), (0.0, 0.0075, 0.0535), c.mat("plastik_schwarz"), body)
    c.box("sata_key", (0.012, 0.012, 0.02), (0.036, 0.007, 0.0635), c.mat("plastik_schwarz"), body)
    c.empty("fx_smoke", (0, 0.027, 0), body, size=0.02)
    state("state_ok", body, False)
    state("state_defekt", body, True)
    c.bpy.context.view_layer.update()
    anim(body)


_p = c.preview


def _prev(n):  # Vorschau zeigt nur einen Zustand (beide ueberlappen sonst); Export bleibt unveraendert
    hide = "state_ok" if "--defekt" in sys.argv else "state_defekt"
    for o in c.bpy.data.objects[hide].children:
        o.hide_render = True
    _p(n)


c.preview = _prev
c.run(build, "drehscheibe_500", "parts", size=(0.102, 0.026, 0.147), budget=800)
