import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Fertiger Server im Gehäuse kellerkasten_mini (MODELLE.md 4.10): server_blechkiste_2000 in anderer Farbe mit dem Gag des Gehäuses."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import server_blechkiste_2000 as base
import gags

NAME = "server_kellerkasten_mini"
c.run(lambda: base.build(NAME, "plastik_beige", gags.cobweb), NAME, "servers", size=(0.22, 0.50, 0.48), budget=1500)
