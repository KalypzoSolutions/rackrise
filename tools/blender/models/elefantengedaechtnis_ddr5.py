import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""RAM „Elefantengedächtnis DDR5“ (MODELLE.md 4.9): graues Kühlblech, dessen Oberkante rechts zu einem
Elefantenkopf mit Ohr und Rüssel wird; der Rüssel hängt über die Kante nach unten. Gilt für 16 und 32 GB."""
import ram
import teile as t

NAME = "elefantengedaechtnis_ddr5"
H = 0.032
# Umriss gegen den Uhrzeigersinn: unten links -> unten rechts -> Rüssel -> Kopf -> Rücken -> links
SPREADER = [(-0.063, 0.007), (0.040, 0.007), (0.040, 0.012),
            (0.058, 0.012), (0.064, 0.016), (0.0665, 0.022),            # Rüsselspitze, eingerollt
            (0.062, 0.020), (0.060, 0.026), (0.060, 0.032),             # Rüssel hoch
            (0.056, 0.040), (0.048, 0.043), (0.040, 0.041),             # Stirn
            (0.036, 0.036), (0.020, H + 0.002), (-0.063, H)]


def deco(body, z):
    ohr = [(0.026, 0.020), (0.040, 0.018), (0.044, 0.028), (0.040, 0.037), (0.030, 0.036), (0.024, 0.028)]
    t.prism("ear", [(x, y, z) for x, y in ohr], (0, 0, 0.0008), c.mat("haus_rosa"), body)
    c.cylinder("eye", 0.0016, 0.0006, (0.050, 0.034, z + 0.0003), c.mat("plastik_schwarz"), body, axis="z", segments=6)
    ram.stripes(body, z, (-0.050, -0.040), 0.012, 0.026, "chrom", w=0.006, slant=0.0)


c.run(lambda: ram.build(NAME, H - 0.002, -0.004, SPREADER, "blech_grau", deco), NAME, "parts",
      size=(0.133, 0.043, 0.008), budget=600)
