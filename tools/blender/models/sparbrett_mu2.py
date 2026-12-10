import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Mainboard „Sparbrett µ2“ (µATX, K1, 2 × DDR3): Rabatt-Aufkleber, Knopfzelle mit Klebeband (MODELLE.md 4.10)."""
import board
import gags

NAME = "sparbrett_mu2"
c.run(lambda: board.build(NAME, socket="K1", ram_banks=((0.060, 2),), x_range=(-0.0915, 0.1525), extra=gags.price_sticker), NAME, "parts", size=(0.244, 0.035, 0.244), budget=3000)
