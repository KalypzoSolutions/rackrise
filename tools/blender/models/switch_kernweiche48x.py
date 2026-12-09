import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Knotenpunkt Kernweiche 48X, 19″ 1 HE. 48 × 10G SFP (oben port_0–23, unten 24–47), zwei Netzteile.
RACK = (0.44, 0.044, 0.30)  # Rack-Ohren liegen in der Breite (Gehäuse 0,40 + 2 × 0,02)


def build():
    root = n.rack_body("switch_kernweiche48x", "anthrazit", handles=True, psus=2, accent="ente_gelb")
    n.rack_ports(root, 48, 2, -0.125, 0.0135, kind="sfp", join_rows=True)


c.run(build, "switch_kernweiche48x", "rack", size=RACK, budget=3000)
