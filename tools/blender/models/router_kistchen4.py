import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Funkloch Kistchen 4 (ersetzt router.glb, Ports/Positionen wie router.py). Weiß-orange, zwei nutzlose Antennen.
W, H, D, PORTS = 0.25, 0.05, 0.15, 4


def build():
    root = c.root("router_kistchen4")
    body = c.box("body", (W, H, D), (0, 0, 0), c.mat("papier"), root, bevel=0.012, bevel_segments=3, origin="bottom")
    c.box("stripe", (W * 0.9, 0.006, 0.004), (0, H * 0.75, D / 2 + 0.001), c.mat("ente_orange"), root)
    for i in range(PORTS):
        x = -W / 2 + 0.05 + i * 0.045
        c.box(f"port_{i}_socket", (0.016, 0.013, 0.006), (x, H * 0.38, D / 2 + 0.001), c.mat("plastik_schwarz"), root)
        c.empty(f"port_{i}", (x, H * 0.38, D / 2 + 0.004), root)
        c.led(f"led_port_{i}", "power", 0.003, (x, H * 0.72, D / 2 + 0.002), root)
    c.led("led_power", "power", 0.004, (W / 2 - 0.025, H * 0.55, D / 2 + 0.002), root)
    n.antenna("antenna_0", -W / 2 + 0.03, H, -D / 2 + 0.02, root, tilt=(0, 0, -9))
    n.antenna("antenna_1", W / 2 - 0.03, H, -D / 2 + 0.02, root, tilt=(-14, 0, -22))  # hängt schief, tut eh nichts
    for k, (x, z) in enumerate(((-0.09, -0.05), (0.09, -0.05), (-0.09, 0.05), (0.09, 0.05))):
        c.cylinder(f"foot_{k}", 0.008, 0.004, (x, 0.002, z), c.mat("plastik_schwarz"), body, segments=8)
    c.empty("anchor_stack_top", (0, H, 0), root)


c.run(build, "router_kistchen4", "props", size=None, budget=2000)  # Maße ohne Antennen prüft validate.py
