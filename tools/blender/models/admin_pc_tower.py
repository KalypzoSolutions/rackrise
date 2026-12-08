import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import bpy


def blink(a, glow, pattern):
    """pattern: [(frame, 0|1)] -> Skalierung des Glow-Meshes, letzter Key = erster."""
    for f, v in pattern:
        a.key(glow, f / 24, scale=(v, v, v), interp="CONSTANT")


def build():
    r = c.root("admin_pc_tower")
    body = c.empty("body", parent=r)
    beige, schwarz, papier, kaffee = c.mat("plastik_beige"), c.mat("plastik_schwarz"), c.mat("papier"), c.mat("kaffee")
    F = 0.195  # Vorderkante des Gehäuses

    c.box("case", (0.18, 0.365, 0.39), (0, 0.0175 + 0.1825, 0), beige, body, bevel=0.012, bevel_segments=2)
    for i, (x, z) in enumerate([(-0.07, 0.15), (0.07, 0.15), (-0.07, -0.15), (0.07, -0.15)]):
        c.cylinder(f"foot_{i}", 0.02, 0.0175, (x, 0.00875, z), schwarz, body, segments=8)
    # Front: Laufwerksblende, Diskettenschlitz, riesiger Knopf, LEDs
    c.box("front_bezel", (0.15, 0.07, 0.01), (0, 0.31, F + 0.003), beige, body, bevel=0.004, bevel_segments=2)
    c.box("floppy_slot", (0.1, 0.008, 0.004), (0, 0.315, F + 0.008), schwarz, body)
    c.cylinder("power_button", 0.03, 0.012, (0, 0.21, F + 0.005), schwarz, body, axis="z", segments=14, bevel=0.003)
    c.led("led_power", "power", 0.007, (-0.05, 0.145, F + 0.002), body)
    c.led("led_disk", "disk", 0.007, (-0.025, 0.145, F + 0.002), body)
    # Aufkleber mit Kaffeebohne (Geometrie)
    c.box("sticker", (0.13, 0.075, 0.003), (0, 0.075, F + 0.0015), papier, body, rot=(0, 0, 3))
    c.sphere("bean", 1.0, (0, 0.075, F + 0.003), kaffee, body, scale=(0.032, 0.022, 0.0015), rot=(0, 0, 25), segments=12, rings=6)
    c.box("bean_slit", (0.05, 0.004, 0.002), (0, 0.075, F + 0.0045), papier, body, rot=(0, 0, 25 + 0))
    # Rückseite: Lüftergitter-Ring + drehender Lüfter fan_0
    cy = 0.27
    c.cylinder("fan_ring", 0.06, 0.006, (0, cy, -F - 0.0), schwarz, body, axis="z", segments=16)
    hub = c.cylinder("fan_0", 0.02, 0.008, (0, cy, -F - 0.006), schwarz, body, axis="z", segments=10)
    blades = [hub]
    for k in range(5):
        a = k * 72
        import math
        rx, ry = math.cos(math.radians(a)) * 0.0375, math.sin(math.radians(a)) * 0.0375
        blades.append(c.box(f"fb_{k}", (0.05, 0.03, 0.004), (rx, cy + ry, -F - 0.006), beige, body, rot=(0, 0, a + 25)))
    hub = c.join("fan_0", blades)
    bpy.context.view_layer.update()

    disk_glow = bpy.data.objects["led_disk_glow"]
    with c.Anim("led_disk_blink_loop", 0.5) as a:
        blink(a, disk_glow, [(0, 0), (2, 1), (4, 0), (7, 1), (9, 0), (12, 0)])
    with c.Anim("fan_spin_loop", 0.5) as a:
        for i in range(5):
            a.key(hub, i * 0.125, rot=(0, 0, -90 * i), interp="LINEAR")
    bpy.context.scene.frame_set(0)
    bpy.context.view_layer.update()


c.run(build, "admin_pc_tower", "furniture", size=(0.18, 0.38, 0.40), budget=1000)
