import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Mainboard „Zwillingswerk Z2“ (2 × K3, 16 × DDR5, 10G onboard): zwei Chipsatz-Kühler mit Gesichtern, SFP-Käfige (MODELLE.md 4.10)."""
import board
import gags

NAME = "zwillingswerk_z2"
c.run(lambda: board.build(NAME, pcb="platine_dunkel", socket="K3", cpus=((0.077, -0.040), (-0.045, -0.040)), ram_banks=((0.074, 8), (-0.068, 8)), ram_pitch=0.0095, nic=(-0.126, -0.060), sfp=True, chipset=(-0.08, 0.012), coin=(-0.02, 0.02), extra=gags.twin_faces), NAME, "parts", size=(0.305, 0.035, 0.244), budget=3000)
