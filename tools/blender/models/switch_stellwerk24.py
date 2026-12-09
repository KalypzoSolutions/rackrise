import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Weichensteller Stellwerk 24, 19″ 1 HE. Dunkelblau, 24 × 1G in 2 Reihen (oben port_0–11, unten 12–23).
RACK = (0.44, 0.044, 0.30)  # Rack-Ohren liegen in der Breite (Gehäuse 0,40 + 2 × 0,02)


def build():
    root = n.rack_body("switch_stellwerk24", "dunkelblau", psus=1, accent="blech_grau")
    n.rack_ports(root, 24, 2, -0.10, 0.016)
    n.weiche_rails(root, 0.4, 0.044, z=0.07, length=0.12)


c.run(build, "switch_stellwerk24", "rack", size=RACK, budget=3000)
