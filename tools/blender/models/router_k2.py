import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Knotenpunkt Kantenrouter K2, 19″ 1 HE. 8 × 10G SFP (port_0–7), zwei Netzteile hinten.
RACK = (0.44, 0.044, 0.30)  # Rack-Ohren liegen in der Breite (Gehäuse 0,40 + 2 × 0,02)


def build():
    root = n.rack_body("router_k2", "anthrazit", handles=True, psus=2, accent="ente_gelb")
    n.rack_ports(root, 8, 1, -0.09, 0.02, kind="sfp")


c.run(build, "router_k2", "rack", size=RACK, budget=3000)
