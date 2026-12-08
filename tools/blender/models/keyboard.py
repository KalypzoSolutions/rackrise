import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import bpy

KEY_TOP = 0.036  # Oberkante der Tasten


def build():
    r = c.root("keyboard")
    body = c.empty("body", parent=r)
    beige, schwarz = c.mat("plastik_beige"), c.mat("plastik_schwarz")

    c.box("base", (0.38, 0.02, 0.15), (0, 0.01, 0), beige, body, bevel=0.01, bevel_segments=2)
    c.box("key_well", (0.35, 0.004, 0.126), (0, 0.021, -0.004), schwarz, body)

    others, key_nodes = [], []
    pitch, kw = 0.0265, 0.022
    h = KEY_TOP - 0.023
    for row, z in enumerate((-0.054, -0.027, 0.0, 0.027)):
        for col in range(13):
            x = (col - 6) * pitch
            if row == 3 and col == 8:
                continue  # fehlende Taste (Loch)
            pos = (x, 0.023 + h / 2, z)
            if row == 1 and 2 <= col <= 9:
                key_nodes.append(c.box(f"key_{col - 2}", (kw, h, kw), pos, beige, body, bevel=0.002, bevel_segments=1))
            else:
                others.append(c.box("k", (kw, h, kw), pos, beige, body))
    # Leerzeile: riesige Leertaste + Randtasten
    others.append(c.box("k", (0.17, h + 0.004, 0.026), (0.0, 0.023 + (h + 0.004) / 2, 0.054), beige, body, bevel=0.003, bevel_segments=1))
    for x in (-0.16, -0.13, 0.13, 0.16, -0.19 + 0.012 + 0.0, 0.176):
        if abs(x) > 0.17:
            continue
        others.append(c.box("k", (kw, h, 0.026), (x, 0.023 + h / 2, 0.054), beige, body))
    c.join("keys", others)

    # Kugelmaus rechts daneben, Kabel krumm zur Tastatur-Rückseite
    mx = 0.232
    parts = [c.sphere("mouse", 1.0, (mx, 0.017, 0.0), beige, body, scale=(0.024, 0.017, 0.04), segments=12, rings=6)]
    parts.append(c.box("mb", (0.044, 0.004, 0.014), (mx, 0.032, 0.022), schwarz, body, bevel=0.0015, bevel_segments=1))
    parts.append(c.tube("mc", [(mx, 0.012, -0.036), (0.258, 0.01, -0.062), (0.215, 0.008, -0.078), (0.185, 0.012, -0.072)],
                        0.003, material=schwarz, parent_obj=body, segments=6))
    mouse = c.join("mouse", parts)
    bpy.context.view_layer.update()

    with c.Anim("typing_loop", 0.8) as a:
        starts = [0, 2, 4, 6, 8, 10, 12, 13]
        for k, f0 in zip(key_nodes, starts):
            x, y, z = k.location.x, k.location.z, -k.location.y  # zurück nach glTF
            dip = lambda dy: (x, y + dy, z)
            a.key(k, 0, loc=dip(0))
            a.key(k, (f0 + 2) / 24, loc=dip(-0.003))
            a.key(k, (f0 + 4) / 24, loc=dip(0.001))
            a.key(k, (f0 + 5) / 24, loc=dip(0))
            a.key(k, 19 / 24, loc=dip(0))
    bpy.context.scene.frame_set(0)
    bpy.context.view_layer.update()


c.run(build, "keyboard", "furniture", size=(0.45, 0.04, 0.16), budget=1500)
