import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Fertiger Server im Gehäuse turmbau_t6 (MODELLE.md 4.10): server_blechkiste_2000 in anderer Farbe mit dem Gag des Gehäuses."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import server_blechkiste_2000 as base
import gags

NAME = "server_turmbau_t6"
c.run(lambda: base.build(NAME, "anthrazit", gags.battlements, stack_top=0.516), NAME, "servers", size=(0.22, 0.50, 0.48), budget=1500)
