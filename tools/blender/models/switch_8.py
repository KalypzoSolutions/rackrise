import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c

# MODELLE.md 31: Switch mit 8 Ports (port_<n>, led_port_<n> + _glow). Pivot Mitte unten, Front +Z.
W, H, D, PORTS = 0.30, 0.045, 0.18, 8


def build():
    root = c.root("switch_8")
    c.box("body", (W, H, D), (0, 0, 0), c.mat("blech_grau"), root, bevel=0.006, bevel_segments=2, origin="bottom")
    c.box("front_panel", (W * 0.96, H * 0.8, 0.003), (0, H / 2, D / 2 + 0.001), c.mat("blech_blau"), root)
    for i in range(PORTS):
        x = -W / 2 + 0.035 + i * 0.03
        c.box(f"port_{i}_socket", (0.016, 0.013, 0.006), (x, H * 0.4, D / 2 + 0.003), c.mat("plastik_schwarz"), root)
        c.empty(f"port_{i}", (x, H * 0.4, D / 2 + 0.006), root)
        c.led(f"led_port_{i}", "power", 0.0025, (x, H * 0.75, D / 2 + 0.003), root)
    c.led("led_power", "power", 0.003, (W / 2 - 0.018, H * 0.6, D / 2 + 0.003), root)
    for k, x in enumerate((-W / 2 - 0.002, W / 2 + 0.002)):  # Rack-Ohren (für später)
        c.box(f"ear_{k}", (0.004, H * 0.8, 0.03), (x, H / 2, D / 2 - 0.015), c.mat("chrom"), root)


c.run(build, "switch_8", "props", size=None, budget=3000)
