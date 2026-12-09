import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Funkloch Kistchen 4 Plus. Wie Kistchen 4, etwas größer, orange Deckelkante, drei Antennen (eine mit Klebeband).
W, H, D, PORTS = 0.28, 0.05, 0.17, 4


def build():
    root = c.root("router_kistchen4plus")
    c.box("body", (W, H * 0.86, D), (0, 0, 0), c.mat("papier"), root, bevel=0.01, bevel_segments=3, origin="bottom")
    c.box("lid", (W - 0.004, H * 0.14, D - 0.004), (0, H * 0.86, 0), c.mat("ente_orange"), root, bevel=0.003, origin="bottom")
    n.desktop_ports(root, PORTS, -W / 2 + 0.05, 0.045, H, D, led_r=0.003, y_sock=0.34, y_led=0.62)
    c.led("led_power", "power", 0.004, (W / 2 - 0.03, H * 0.5, D / 2 + 0.002), root)
    n.antenna("antenna_0", -W / 2 + 0.03, H, -D / 2 + 0.025, root, tilt=(0, 0, -10))
    n.antenna("antenna_1", 0, H, -D / 2 + 0.025, root, tilt=(-6, 0, 0), length=0.18)
    a2 = n.antenna("antenna_2", W / 2 - 0.03, H, -D / 2 + 0.025, root, tilt=(-35, 0, 40), length=0.13)
    c.box("antenna_2_tape", (0.016, 0.02, 0.016), (0, 0.02, 0), c.mat("klebeband"), a2)  # mit Klebeband geflickt
    n.feet(root, W, D)
    c.empty("anchor_stack_top", (0, H, 0), root)


c.run(build, "router_kistchen4plus", "props", size=None, budget=2000)
