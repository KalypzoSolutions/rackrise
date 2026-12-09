import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c; import netz as n

# MODELLE.md 33: Knotenpunkt Kernweiche 32Q, 19″ 1 HE. 32 × 25G SFP (oben port_0–15, unten 16–31), zwei Netzteile.
RACK = (0.44, 0.044, 0.30)  # Rack-Ohren liegen in der Breite (Gehäuse 0,40 + 2 × 0,02)


def build():
    root = n.rack_body("switch_kernweiche32q", "anthrazit", handles=True, psus=2, accent="ente_gelb")
    n.rack_ports(root, 32, 2, -0.11, 0.018, kind="sfp", join_rows=True)


c.run(build, "switch_kernweiche32q", "rack", size=RACK, budget=3000)
