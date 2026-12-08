import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math

# Platte "Drehscheibe 500" (MODELLE.md 4.1 Nr. 5). Pivot Mitte Unterseite, +Z = SATA-Seite, Bay: kommt von -Z.
# Aufbau wie eine echte 3,5"-Platte: Gussrahmen mit seitlichen Gewindeloechern, Blechdeckel mit Erhebungen
# ueber Motornabe und Arm, Platine unten, SATA-Strom/-Daten + Jumper hinten. Geteilte Teile haengen direkt
# unter body (zaehlen nur einmal), nur was sich zwischen ok/defekt unterscheidet, liegt in state_*.
COVER_TOP = 0.023


def prism(name, pts, vec, material, parent_obj, pos=(0, 0, 0), rot=(0, 0, 0)):
    """Geschlossener Koerper: ebenes Polygon pts (glTF) um vec extrudiert."""
    n = len(pts)
    verts = list(pts) + [tuple(p[i] + vec[i] for i in range(3)) for p in pts]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    return c.mesh_from_pydata(name, verts, faces, material, parent_obj, pos, rot)


def spiral(turns=1.5, r0=0.004, r1=0.019, n=9):
    pts = []
    for i in range(n):
        t = i / (n - 1)
        a = t * turns * 2 * math.pi
        r = r0 + (r1 - r0) * t
        pts.append((r * math.cos(a), 0, r * math.sin(a)))
    return pts


def screw(name, x, z, par):
    return c.cylinder(name, 0.0054, 0.0026, (x, COVER_TOP + 0.0011, z), c.mat("chrom"), par,
                      segments=6, radius_top=0.004)


SCREWS = [(sx, sz) for sx in (-0.0425, 0.0425) for sz in (-0.0645, -0.004, 0.0565)]  # Nr. 1..6
LABEL = (-0.044, 0.008, 0.002, 0.050)  # x0, x1, z0, z1


def state(name, body, defekt):
    st = c.empty(name, parent=body, size=0.02)
    c.parent(st, body)
    grau, chrom, papier, schwarz = (c.mat(n) for n in ("blech_grau", "chrom", "papier", "plastik_schwarz"))
    lift = 0.0012 if defekt else 0.0  # defekt: alles auf dem Deckel sitzt auf der Beule
    sfx = "_defekt" if defekt else ""  # eindeutige Namen: validate/slot_test ordnen Nodes per Name zu
    top = COVER_TOP + lift
    c.box("cover" + sfx, (0.097, 0.0015, 0.134), (0, COVER_TOP - 0.00075, -0.004), grau, st)
    if defekt:
        c.sphere("cover_bulge", 0.045, (0, COVER_TOP - 0.0002, -0.004), grau, st, scale=(0.95, 0.045, 1.3),
                 segments=8, rings=4)
    # Erhebung ueber der Motornabe + laengliche Woelbung ueber dem Schreib-/Lesearm (Drehpunkt nahe SATA-Ecke)
    c.cylinder("hub_bump" + sfx, 0.017, 0.002, (0, top + 0.001, -0.036), chrom, st, segments=8, radius_top=0.013)
    arm = [(-0.006, top, -0.03), (-0.006, top, -0.022), (-0.011, top, 0.02), (0, top, 0.03),
           (0.011, top, 0.02), (0.006, top, -0.022)]
    prism("arm_bump" + sfx, arm[1:], (0, 0.0018, 0), chrom, st, pos=(0.027, 0, 0.018), rot=(0, -12, 0))
    # Etikett rechteckig mit Spirale; defekt: im Zickzack gerissen
    x0, x1, z0, z1 = LABEL
    if defekt:
        zz = [(-0.020, z0), (-0.013, 0.015), (-0.023, 0.026), (-0.014, 0.037), (-0.021, z1)]
        left = [(x0, top, z0)] + [(x - 0.0025, top, z) for x, z in zz] + [(x0, top, z1)]
        right = [(x1, top, z1)] + [(x + 0.0025, top, z) for x, z in reversed(zz)] + [(x1, top, z0)]
        prism("label_torn_0", left, (0, 0.0006, 0), papier, st)
        prism("label_torn_1", right, (0, 0.0006, 0), papier, st, pos=(0.001, 0.0003, 0), rot=(0, 3, 0))
    else:
        c.box("label", (x1 - x0, 0.0006, z1 - z0), ((x0 + x1) / 2, top + 0.0003, (z0 + z1) / 2), papier, st)
    c.tube("label_spiral" + sfx, spiral(), 0.0022, ((x0 + x1) / 2, top + 0.0008, (z0 + z1) / 2), schwarz, st,
           segments=4, smooth_steps=1)
    if defekt:
        # Schraube 4 fehlt: nur das Loch bleibt
        c.cylinder("screw_hole", 0.0035, 0.0008, (*SCREWS[3][:1], COVER_TOP, SCREWS[3][1]), schwarz, st, segments=6)
    else:
        screw("screw_4", *SCREWS[3], st)
        for i, (px, pz, ry) in enumerate(((-0.026, -0.014, 25), (0.03, -0.05, -20))):
            c.box(f"scratch_{i}", (0.03, 0.0005, 0.003), (px, COVER_TOP + 0.0001, pz), schwarz, st, rot=(0, ry, 0))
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
    chrom, schwarz, gruen = (c.mat(n) for n in ("chrom", "plastik_schwarz", "platine_gruen"))
    # Alu-Gussrahmen (z -0.0735..0.0655), 3 Gewindeloecher je Seite an den echten Positionen
    c.box("housing", (0.1016, 0.0185, 0.139), (0, 0.01225, -0.004), chrom, body, bevel=0.003, bevel_segments=1)
    for i, z in enumerate((0.045, 0.0034, -0.0566)):  # ein Zylinder quer durch = Loch links + rechts
        c.cylinder(f"side_holes_{i}", 0.0035, 0.1022, (0, 0.0095, z), schwarz, body, axis="x", segments=6)
    # Platine unten mit Chips (Unterkante Chips = Pivot-Ebene)
    c.box("pcb", (0.092, 0.002, 0.1), (0, 0.002, 0.012), gruen, body)
    c.box("pcb_chip_0", (0.018, 0.001, 0.018), (-0.015, 0.0005, 0.0), schwarz, body)
    c.box("pcb_chip_1", (0.01, 0.001, 0.016), (0.022, 0.0005, 0.03), schwarz, body)
    # +Z: SATA-Strom (15-Pin, breit, links) und SATA-Daten (7-Pin) als L-Zungen, rechts Jumper-Pins
    c.box("sata_block", (0.062, 0.009, 0.004), (-0.012, 0.0075, 0.0675), schwarz, body)
    for nm, xa, xb in (("sata_power", -0.040, -0.012), ("sata_data", -0.007, 0.009)):
        prof = [(xa, 0.0045), (xa + 0.003, 0.0045), (xa + 0.003, 0.0065), (xb, 0.0065), (xb, 0.0092), (xa, 0.0092)]
        prism(nm, [(x, y, 0.0695) for x, y in prof], (0, 0, 0.004), schwarz, body)
        c.box(nm + "_pins", (xb - xa - 0.005, 0.0008, 0.003), ((xa + xb) / 2 + 0.001, 0.0094, 0.0715), chrom, body)
    c.box("jumper_base", (0.018, 0.008, 0.002), (0.033, 0.0078, 0.0665), schwarz, body)
    for i in range(4):
        c.box(f"jumper_pin_{i}", (0.0018, 0.0018, 0.006), (0.029 + 0.008 * (i % 2), 0.0058 + 0.004 * (i // 2), 0.0685),
              chrom, body)
    # Deckelschrauben, die beide Zustaende teilen; Nr. 6 traegt die Plombe
    for n, (sx, sz) in enumerate(SCREWS, 1):
        if n == 6:
            c.cylinder("screw_seal", 0.0068, 0.003, (sx, COVER_TOP + 0.0013, sz), c.mat("papier"), body,
                       segments=6, radius_top=0.0058)
        elif n != 4:
            screw(f"screw_{n}", sx, sz, body)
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
