import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Mainboard „Profibrett P16“ (K3, 8 × DDR5): schwarze Platine, I/O-Abdeckung mit Krawatte (MODELLE.md 4.10)."""
import board
import gags

NAME = "profibrett_p16"
c.run(lambda: board.build(NAME, pcb="anthrazit", socket="K3", ram_banks=((0.060, 8),), ram_pitch=0.0095, extra=gags.tie), NAME, "parts", size=(0.305, 0.040, 0.244), budget=3000)
