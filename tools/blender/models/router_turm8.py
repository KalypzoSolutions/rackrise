import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Funkloch Turm 8. Flaches Kästchen, 8 Ports, ein ganzer "Turm" aus vier langen Antennen.
W, H, D, PORTS = 0.22, 0.06, 0.18, 8


def build():
    root = c.root("router_turm8")
    c.box("body", (W, H, D), (0, 0, 0), c.mat("papier"), root, bevel=0.01, bevel_segments=3, origin="bottom")
    c.box("front_band", (W * 0.96, H * 0.36, 0.003), (0, H * 0.72, D / 2 + 0.001), c.mat("ente_orange"), root)
    n.desktop_ports(root, PORTS, -W / 2 + 0.025, 0.021, H, D, led_r=0.0025, y_sock=0.3, y_led=0.62)
    c.led("led_power", "power", 0.0035, (W / 2 - 0.02, H * 0.3, D / 2 + 0.002), root)
    for k, (x, z, t) in enumerate(((-0.08, -0.06, (0, 0, 12)), (-0.03, -0.075, (-8, 0, 4)),
                                   (0.03, -0.075, (-8, 0, -5)), (0.08, -0.06, (6, 0, -14)))):
        n.antenna(f"antenna_{k}", x, H, z, root, tilt=t, length=0.2)
    n.feet(root, W, D)
    c.empty("anchor_stack_top", (0, H, 0), root)


c.run(build, "router_turm8", "props", size=None, budget=2000)
