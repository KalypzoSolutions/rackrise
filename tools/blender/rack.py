"""19″-Rack-Server (MODELLE.md 4.13, für „Standorte & Ausbau“, later): Pivot unten Mitte, Front +Z.
Breite 0,483 mit Ohren, Gehäuse 0,44 × n·0,0445 × 0,60. Front: Lüftungsschlitze, 2,5″-Einschübe, LEDs wie
die fertigen Server (`led_power`/`led_disk`/`led_error` + `_glow`, Animation `power_on`, `led_disk_blink_loop`).
Gag: Gepäckanhänger am Griff („Kalle sein“, ohne Schrift) und ein Aufkleber-Rest auf dem Deckel."""
import common as c

HE = 0.0445


def build(name, units):
    root = c.root(name)
    h = units * HE - 0.001  # 1 mm Luft zum Nachbarn im Rack
    grau, schwarz, chrom, blau = c.mat("blech_grau"), c.mat("plastik_schwarz"), c.mat("chrom"), c.mat("blech_blau")
    body = c.parent(c.empty("body", (0, 0, 0), root, size=0.1), root)
    c.box("case", (0.44, h, 0.60), (0, h / 2, -0.30 + 0.012), grau, body, bevel=0.002)
    c.box("bezel", (0.44, h, 0.012), (0, h / 2, 0.006), schwarz, body, bevel=0.002)
    for s in (-1, 1):
        c.box(f"ear_{s}", (0.0215, h, 0.003), (s * 0.2308, h / 2, 0.0105), grau, body)
        for k in range(units):
            c.cylinder(f"ear_screw_{s}_{k}", 0.003, 0.003, (s * 0.2365, HE * (k + 0.5), 0.0125), chrom, body, axis="z", segments=6)
        c.box(f"handle_{s}", (0.008, h * 0.7, 0.025), (s * 0.207, h / 2, 0.025), chrom, body, bevel=0.003)
    # Einschübe für 2,5″-Platten: 4 pro HE, rechts; links Lüftungsschlitze
    bays = 4 * units
    for i in range(bays):
        col, row = i % 4, i // 4
        x, y = 0.03 + col * 0.042, HE * (row + 0.5)
        c.box(f"tray_{i}", (0.038, HE * 0.72, 0.004), (x, y, 0.0135), blau if i % 3 else grau, body, bevel=0.001)
        c.box(f"tray_latch_{i}", (0.006, HE * 0.5, 0.004), (x + 0.013, y, 0.016), schwarz, body)
    for row in range(units):
        for k in range(4):
            c.box(f"vent_{row}_{k}", (0.13, 0.004, 0.003), (-0.10, HE * row + 0.01 + k * 0.008, 0.0135), schwarz, body)
    glows = {}
    for i, kind in enumerate(("power", "disk", "error")):
        _, glows[kind] = c.led(f"led_{kind}", kind, 0.0028, (-0.175 + i * 0.012, h - 0.012, 0.013), body)
    # Gag: Gepäckanhänger am rechten Griff, Aufkleber-Rest oben
    th = min(0.035, h * 0.8)  # hängt vor der Front innen am Griff: nicht unters Gehäuse, nicht in die Rack-Pfosten
    c.box("tag_string", (0.02, 0.002, 0.002), (0.197, h * 0.5, 0.04), c.mat("kupfer"), body)
    c.box("tag", (0.028, th, 0.0015), (0.175, h * 0.5, 0.041), c.mat("papier"), body, rot=(0, 0, 8))
    c.box("sticker_rest", (0.06, 0.001, 0.035), (-0.12, h + 0.0004, -0.2), c.mat("papier"), body, rot=(0, 18, 0))
    c.empty("anchor_stack_top", (0, units * HE, 0), root)
    c.bpy.context.view_layer.update()
    with c.Anim("power_on", 0.6) as a:
        for t, v in [(0, 0), (5 / c.FPS, 1), (0.6, 1)]:
            a.key(glows["power"], t, scale=(v,) * 3, interp="CONSTANT")
    with c.Anim("led_disk_blink_loop", 0.5) as a:
        for t, v in [(0, 1), (0.1, 0), (0.2, 1), (0.35, 0), (0.5, 1)]:
            a.key(glows["disk"], t, scale=(v,) * 3, interp="CONSTANT")
