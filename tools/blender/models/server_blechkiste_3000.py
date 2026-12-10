import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Fertiger Server im Gehäuse blechkiste_3000 (MODELLE.md 4.10): server_blechkiste_2000 in anderer Farbe mit dem Gag des Gehäuses."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import server_blechkiste_2000 as base
import gags

NAME = "server_blechkiste_3000"
c.run(lambda: base.build(NAME, "dunkelblau", gags.spoiler, stack_top=0.512), NAME, "servers", size=(0.22, 0.50, 0.48), budget=1500)
