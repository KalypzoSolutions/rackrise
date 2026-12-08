import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import bpy


def build():
    r = c.root("admin_monitor")
    body = c.empty("body", parent=r)
    beige, schwarz, papier = c.mat("plastik_beige"), c.mat("plastik_schwarz"), c.mat("papier")

    # Kopf auf dünnem Hals: bauchiger Röhrenkörper hinten, Rahmen vorn
    c.box("bezel", (0.50, 0.36, 0.058), (0, 0.27, 0.079), beige, body, bevel=0.02, bevel_segments=3)
    c.sphere("tube_bulge", 1.0, (0, 0.27, 0.0), beige, body, scale=(0.215, 0.165, 0.10), segments=16, rings=10)
    c.cylinder("neck", 0.03, 0.1, (0, 0.06, 0.0), beige, body, segments=10, radius_top=0.024)
    c.sphere("foot", 1.0, (0, 0.02, 0.0), beige, body, scale=(0.14, 0.02, 0.1), segments=14, rings=6)
    c.screen_mesh(0.40, 0.30, (0, 0.27, 0.109), parent_obj=body)
    # Knopf und LED unten rechts
    c.cylinder("power_button", 0.013, 0.006, (0.19, 0.105, 0.108), schwarz, body, axis="z", segments=10)
    c.led("led_power", "power", 0.007, (0.15, 0.105, 0.108), body)
    # Notizzettel schief am Rahmen
    c.box("sticky_note", (0.06, 0.06, 0.003), (-0.228, 0.425, 0.1095), papier, body, rot=(0, 0, 14))
    # dickes krummes Kabel hinten
    c.tube("cable", [(0.04, 0.2, -0.08), (0.1, 0.17, -0.093), (0.02, 0.13, -0.09), (0.09, 0.09, -0.09)],
           0.012, material=schwarz, parent_obj=body, segments=6)

    glow = bpy.data.objects["led_power_glow"]
    with c.Anim("power_on", 0.5) as a:
        a.rest(body, 0)
        a.key(body, 0.1, loc=(0, 0, 0), scale=(1.08, 0.85, 1.08))
        a.key(body, 0.2, loc=(0, 0.025, 0), scale=(0.96, 1.07, 0.96))
        a.key(body, 0.32, loc=(0, 0, 0), scale=(1.06, 0.92, 1.06))
        a.key(body, 0.42, loc=(0, 0, 0), scale=(0.99, 1.02, 0.99))
        a.rest(body, 0.5)
        a.key(glow, 0, scale=(0, 0, 0))
        a.key(glow, 0.15, scale=(0, 0, 0))
        a.key(glow, 0.25, scale=(1, 1, 1))
        a.key(glow, 0.5, scale=(1, 1, 1))

    bpy.context.scene.frame_set(0)  # NLA-Tracks stehen sonst auf Frame 1 -> c.check misst Zwischenpose
    bpy.context.view_layer.update()


c.run(build, "admin_monitor", "furniture", size=(0.50, 0.45, 0.22), budget=1500)
