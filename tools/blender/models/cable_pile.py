import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math, random

# Kabelsalat-Haufen (MODELLE.md 4.4 Nr. 18). Pivot Mitte unten. 6 verknaeulte Kabel, ein Stecker winkt wie eine Hand, Zettel obenauf.
RX, RZ, HMAX = 0.265, 0.21, 0.105


def tangle(rng, n=7):
    """Zufallskurve im Haufen: Hoehe nimmt zum Rand hin ab, damit die Silhouette ein Huegel ist."""
    pts, a = [], rng.uniform(0, 6.28)
    for i in range(n):
        a += rng.uniform(0.9, 2.3)
        r = rng.uniform(0.35, 1.0)
        x, z = RX * r * math.cos(a), RZ * r * math.sin(a)
        hmax = HMAX * max(0.0, 1 - (x / RX) ** 2 - (z / RZ) ** 2)
        pts.append((x, 0.012 + rng.uniform(0, 1) * hmax, z))
    return pts


def smooth(p, per=3):
    """Catmull-Rom: dichte Punkte, damit der Bezier-Tube nicht ueberschwingt (und nicht unter den Boden taucht)."""
    q = [p[0]] + p + [p[-1]]
    out = []
    for i in range(1, len(q) - 2):
        for k in range(per):
            t = k / per
            out.append(tuple(0.5 * (2 * q[i][d] + (-q[i - 1][d] + q[i + 1][d]) * t + (2 * q[i - 1][d] - 5 * q[i][d] + 4 * q[i + 1][d] - q[i + 2][d]) * t * t
                                    + (-q[i - 1][d] + 3 * q[i][d] - 3 * q[i + 1][d] + q[i + 2][d]) * t ** 3) for d in range(3)))
    out.append(p[-1])
    return [(x, max(y, 0.0105), z) for x, y, z in out]


def build():
    root = c.root("cable_pile")
    body = c.parent(c.empty("body", size=0.05), root)
    mats = [c.mat("plastik_schwarz"), c.mat("kaese"), c.mat("blech_blau")]
    rng = random.Random(7)
    for i in range(5):
        c.tube(f"cable_{i}", smooth(tangle(rng)), (0.0085, 0.0095, 0.0075)[i % 3] + (0.002 if i == 1 else 0), (0, 0, 0), mats[i % 3], body,
               segments=6, smooth_steps=1)
    # Stecker winkt aus dem Haufen: Kabel steigt auf, Stecker mit Kontakten als "Finger"
    schwarz = mats[0]
    c.tube("hand_cable", smooth([(0.12, 0.02, 0.06), (0.15, 0.05, 0.02), (0.14, 0.085, -0.04), (0.13, 0.108, -0.075)]), 0.0095, (0, 0, 0), mats[0], body,
           segments=6, smooth_steps=1)
    c.box("hand_plug", (0.036, 0.03, 0.026), (0.13, 0.125, -0.09), schwarz, body, rot=(-25, 0, 12), bevel=0.003)
    for i, dx in enumerate((-0.011, 0.0, 0.011)):
        c.box(f"hand_finger_{i}", (0.006, 0.006, 0.026), (0.13 + dx, 0.141, -0.113 + abs(dx) * 0.5), c.mat("chrom"), body, rot=(-25, 0, 12 + dx * 600))
    # Zettel obenauf, ohne Schrift
    c.box("note", (0.09, 0.0015, 0.07), (-0.04, 0.1, 0.02), c.mat("papier"), body, rot=(8, 25, -6))
    c.bpy.context.view_layer.update()


c.run(build, "cable_pile", "props", size=(0.50, 0.15, 0.40), budget=1500)
