import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""RAM „Merkhilfe DDR4“ (MODELLE.md 4.9): blaues Kühlblech mit Sägezahn-Oberkante und drei Rennstreifen.
Gilt für Merkhilfe 8 GB und 16 GB."""
import ram

NAME = "merkhilfe_ddr4"
H = 0.031
top = [(-0.063 + i * 0.0126, H + 0.004 * (i % 2)) for i in range(11)]  # Sägezahn
SPREADER = [(-0.063, 0.007), (0.063, 0.007), (0.063, H)] + list(reversed(top))[1:-1] + [(-0.063, H)]


def deco(body, z):
    ram.stripes(body, z, (0.018, 0.026, 0.034), 0.010, 0.028, "rot")
    ram.stripes(body, z, (-0.050,), 0.012, 0.024, "kaese", w=0.012, slant=0.0)  # Etikett-Fleck ohne Schrift


c.run(lambda: ram.build(NAME, H - 0.002, 0.0005, SPREADER, "blech_blau", deco), NAME, "parts",
      size=(0.133, 0.035, 0.008), budget=600)
