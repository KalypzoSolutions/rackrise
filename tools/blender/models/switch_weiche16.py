import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Weichensteller Weiche 16. Dunkelblau, 16 Ports in einer Reihe.
W, H, D, PORTS = 0.33, 0.045, 0.20, 16


def build():
    root = c.root("switch_weiche16")
    c.box("body", (W, H, D), (0, 0, 0), c.mat("dunkelblau"), root, bevel=0.006, bevel_segments=2, origin="bottom")
    c.box("front_panel", (W * 0.96, H * 0.8, 0.003), (0, H / 2, D / 2 + 0.001), c.mat("blech_blau"), root)
    n.desktop_ports(root, PORTS, -W / 2 + 0.025, 0.018, H, D)
    c.led("led_power", "power", 0.003, (W / 2 - 0.013, H * 0.6, D / 2 + 0.003), root)
    n.weiche_rails(root, W, H)
    n.feet(root, W, D)
    c.empty("anchor_stack_top", (0, H, 0), root)


c.run(build, "switch_weiche16", "props", size=(W, H, D), budget=2000)
