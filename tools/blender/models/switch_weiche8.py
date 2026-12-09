import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Weichensteller Weiche 8 (ersetzt switch_8.glb, Ports/Positionen wie switch_8.py). Dunkelblau.
W, H, D, PORTS = 0.30, 0.045, 0.18, 8


def build():
    root = c.root("switch_weiche8")
    c.box("body", (W, H, D), (0, 0, 0), c.mat("dunkelblau"), root, bevel=0.006, bevel_segments=2, origin="bottom")
    c.box("front_panel", (W * 0.96, H * 0.8, 0.003), (0, H / 2, D / 2 + 0.001), c.mat("blech_blau"), root)
    for i in range(PORTS):
        x = -W / 2 + 0.035 + i * 0.03
        c.box(f"port_{i}_socket", (0.016, 0.013, 0.006), (x, H * 0.4, D / 2 + 0.003), c.mat("plastik_schwarz"), root)
        c.empty(f"port_{i}", (x, H * 0.4, D / 2 + 0.006), root)
        c.led(f"led_port_{i}", "power", 0.0025, (x, H * 0.75, D / 2 + 0.003), root)
    c.led("led_power", "power", 0.003, (W / 2 - 0.018, H * 0.6, D / 2 + 0.003), root)
    n.weiche_rails(root, W, H)
    n.feet(root, W, D)
    c.empty("anchor_stack_top", (0, H, 0), root)


c.run(build, "switch_weiche8", "props", size=(W, H, D), budget=2000)
