import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Gehäuse Turmbau T6 (6 Platten, kein Hot-Swap): große Fronttür, Burgzinnen auf dem Dach. (MODELLE.md 4.10). Slots wie 3.2, Hülle wie die Blechkiste."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import schnellwechsler_hs4 as base
import gags

NAME = "turmbau_t6"
c.run(lambda: base.build(NAME, n_bays=6, outer="anthrazit", hot_swap=False, extra=gags.battlements), NAME, "parts", size=(0.22, 0.50, 0.48), budget=3000)
