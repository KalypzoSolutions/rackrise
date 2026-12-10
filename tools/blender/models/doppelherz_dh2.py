import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Mainboard „Doppelherz DH2“ (2 × K2, 8 × DDR4): Chipsatz-Kühler als Herz (MODELLE.md 4.10)."""
import board
import gags

NAME = "doppelherz_dh2"
c.run(lambda: board.build(NAME, socket="K2", cpus=((0.077, -0.040), (-0.045, -0.040)), ram_banks=((0.074, 4), (-0.068, 4)), nic=(-0.126, -0.060), chipset=(-0.08, 0.012), coin=(0.016, 0.02), extra=gags.heart), NAME, "parts", size=(0.305, 0.035, 0.244), budget=3000)
