import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Knotenpunkt Kantenrouter K1, 19″ 1 HE. Anthrazit, gelbe Griffe, 8 × 1G (port_0–7) + 2 × 10G SFP (port_8–9).
RACK = (0.44, 0.044, 0.30)  # Rack-Ohren liegen in der Breite (Gehäuse 0,40 + 2 × 0,02)


def build():
    root = n.rack_body("router_k1", "anthrazit", handles=True, psus=1, accent="ente_gelb")
    n.rack_ports(root, 8, 1, -0.11, 0.017)
    n.rack_ports(root, 2, 1, 0.06, 0.02, kind="sfp", start=8)


c.run(build, "router_k1", "rack", size=RACK, budget=3000)
