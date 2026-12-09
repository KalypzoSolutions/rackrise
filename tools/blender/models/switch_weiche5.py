import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Weichensteller Weiche 5. Dunkelblau, 5 Ports, Weichen-Gleis auf dem Deckel.
W, H, D, PORTS = 0.20, 0.04, 0.12, 5


def build():
    root = c.root("switch_weiche5")
    c.box("body", (W, H, D), (0, 0, 0), c.mat("dunkelblau"), root, bevel=0.006, bevel_segments=2, origin="bottom")
    c.box("front_panel", (W * 0.94, H * 0.78, 0.003), (0, H / 2, D / 2 + 0.001), c.mat("blech_blau"), root)
    n.desktop_ports(root, PORTS, -W / 2 + 0.025, 0.026, H, D)
    c.led("led_power", "power", 0.003, (W / 2 - 0.018, H * 0.6, D / 2 + 0.003), root)
    n.weiche_rails(root, W, H)
    n.feet(root, W, D, inset=0.02)
    c.empty("anchor_stack_top", (0, H, 0), root)


c.run(build, "switch_weiche5", "props", size=(W, H, D), budget=2000)
