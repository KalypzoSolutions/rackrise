import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Mainboard „Werkelbrett W8“ (K2, 8 × DDR4): Wäscheklammer hält einen RAM-Clip (MODELLE.md 4.10)."""
import board
import gags

NAME = "werkelbrett_w8"
c.run(lambda: board.build(NAME, pcb="platine_dunkel", socket="K2", ram_banks=((0.060, 8),), ram_pitch=0.0095, extra=gags.clothespin), NAME, "parts", size=(0.305, 0.035, 0.244), budget=3000)
