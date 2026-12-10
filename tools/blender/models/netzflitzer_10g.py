import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Netzwerkkarte „Netzflitzer 10G“ (MODELLE.md 4.9): Platine wie netzflitzer_1g (gleicher Pivot und Slot), aber
zwei SFP-Käfige statt RJ45, ein riesiger Kühlkörper und darauf ein winziger, viel zu kleiner Lüfter.
Pivot Mitte Kontaktleiste unten, Länge entlang Z, Bauteile nach +X, Slotblech bei -Z. Gilt für 10G und 25G."""
import math

import teile as t

NAME = "netzflitzer_10g"
T = 0.0016
F = T / 2


def build():
    root = c.root(NAME)
    body = c.parent(c.empty("body"), root)
    gr, cr, bk, au, an = (c.mat(n) for n in ("platine_gruen", "chrom", "plastik_schwarz", "gold", "anthrazit"))
    B = lambda s, p, m, **k: c.box("p", s, p, m, body, **k)
    # Platine (wie 1G, Pivot = Mitte Zunge unten), längere Kontaktzunge (x8)
    out = [(-0.040, 0), (-0.012, 0), (-0.012, 0.006), (-0.009, 0.006), (-0.009, 0), (0.040, 0), (0.040, 0.008),
           (0.0595, 0.008), (0.0595, 0.062), (0.0535, 0.068), (-0.0630, 0.068), (-0.0630, 0.008), (-0.040, 0.008)]
    t.prism("pcb", [(F, y, z) for z, y in out], (-T, 0, 0), gr, body)
    t.J("contacts", [B((T + 0.0004, 0.006, 0.0019), (0, 0.0036, -0.038 + i * 0.003), au)
                     for i in range(27) if not -0.014 < -0.038 + i * 0.003 < -0.007], smooth=False)
    # Slotblech mit Zunge und Lasche
    ZB = -0.06375
    t.J("bracket", [c.box("p", (0.020, 0.0885, 0.0015), (0.005, 0.010, ZB), cr, body, origin="bottom"),
                    c.box("p", (0.011, 0.010, 0.0015), (0.005, 0, ZB), cr, body, origin="bottom"),
                    c.box("p", (0.020, 0.0015, 0.0045), (0.005, 0.0985, -0.06225), cr, body, origin="bottom")], smooth=False)
    # Zwei SFP-Käfige übereinander, schauen durchs Blech; je zwei LEDs
    for i, y in enumerate((0.022, 0.044)):
        B((0.0095, 0.014, 0.05), (F + 0.0055, y, -0.04), cr).name = f"sfp_cage_{i}"
        B((0.0075, 0.010, 0.0008), (F + 0.0055, y, ZB - 0.0012), bk).name = f"sfp_mouth_{i}"
    for name, kind, y in (("led_link", "power", 0.0335), ("led_act", "disk", 0.0565)):
        B((0.003, 0.0025, 0.0012), (F + 0.0055, y, ZB - 0.001), c.mat_led(kind)).name = name
        g = B((0.0035, 0.0029, 0.0014), (F + 0.0055, y, ZB - 0.001), c.mat_glow(c.LED[kind][1]))
        g.name, g.scale = name + "_glow", (0, 0, 0)
    # Riesiger Kühlkörper (Rippen entlang Z) über Controller, darauf ein winziger Lüfter
    hs = [B((0.003, 0.045, 0.06), (F + 0.0015, 0.038, 0.018), an)]
    hs += [B((0.012, 0.045, 0.0018), (F + 0.009, 0.038, -0.009 + i * 0.0045), an) for i in range(13)]
    t.J("heatsink", hs, smooth=False)
    c.cylinder("fan_frame", 0.009, 0.003, (F + 0.0165, 0.045, 0.02), bk, body, axis="x", segments=10)
    rotor = [c.cylinder("p", 0.003, 0.0025, (0, 0, 0), bk, body, segments=8)]
    rotor += [c.box("p", (0.0055, 0.0008, 0.003), (0.004 * math.cos(math.radians(a)), 0, -0.004 * math.sin(math.radians(a))),
                    bk, body, rot=(15, a, 0)) for a in (0, 120, 240)]
    fan = t.J("fan", rotor)
    c.place(fan, (F + 0.0195, 0.045, 0.02), (0, 0, 90), body)
    t.J("chips", [B((0.0018, 0.006, 0.007), (F + 0.0009, 0.018, 0.048), bk),
                  B((0.0030, 0.008, 0.0075), (F + 0.0015, 0.058, 0.046), bk),
                  c.cylinder("p", 0.003, 0.0065, (F, 0.02, -0.012), bk, body, axis="x", origin="bottom", segments=8)], smooth=False)
    t.defekt(body, scorch=[((0.0162, 0.03, 0.035), "x", 0.008)], smoke=(0.02, 0.095, 0.02), smoke_size=0.014)
    c.bpy.context.view_layer.update()
    t.part_anims(body)
    with c.Anim("fan_spin_loop", 0.2) as a:  # winziger Lüfter dreht hysterisch schnell (um die Karten-Normale X)
        for k in range(5):
            a.key(fan, k * 0.05, rot=(0, -90 * k, 90), interp="LINEAR")


t.keep_pose_export()
c.run(build, NAME, "parts", size=(0.027, 0.100, 0.125), budget=800)
