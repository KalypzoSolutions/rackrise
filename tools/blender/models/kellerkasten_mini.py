import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Gehäuse Kellerkasten Mini (µATX, 1 Platte): beige Kiste aus dem Keller, Spinnweben, Staub. (MODELLE.md 4.10). Slots wie 3.2, Hülle wie die Blechkiste."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import blechkiste_2000 as base
import gags

NAME = "kellerkasten_mini"
c.run(lambda: base.build(NAME, outer="plastik_beige", bay_ys=(0.080,), side_tape=False, extra=gags.cobweb), NAME, "parts", size=(0.22, 0.50, 0.48), budget=3000)
