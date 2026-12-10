import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Gehäuse Schnellwechsler HS8 (8 Hot-Swap-Schächte): schiefer Klebezettel vorn. (MODELLE.md 4.10). Slots wie 3.2, Hülle wie die Blechkiste."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import schnellwechsler_hs4 as base
import gags

NAME = "schnellwechsler_hs8"
c.run(lambda: base.build(NAME, n_bays=8, outer="dunkelblau", extra=gags.sticky_note), NAME, "parts", size=(0.22, 0.50, 0.48), budget=3000)
