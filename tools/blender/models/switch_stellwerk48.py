import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Weichensteller Stellwerk 48, 19″ 1 HE. 48 × 1G (oben port_0–23, unten 24–47) + 4 × 10G SFP (port_48–51).
RACK = (0.44, 0.044, 0.30)  # Rack-Ohren liegen in der Breite (Gehäuse 0,40 + 2 × 0,02)


def build():
    root = n.rack_body("switch_stellwerk48", "dunkelblau", psus=1, accent="blech_grau")
    n.rack_ports(root, 48, 2, -0.13, 0.0125, join_rows=True)
    n.rack_ports(root, 4, 2, 0.172, 0.0135, kind="sfp", start=48)
    n.weiche_rails(root, 0.4, 0.044, z=0.07, length=0.12)


c.run(build, "switch_stellwerk48", "rack", size=RACK, budget=3000)
