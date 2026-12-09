import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math


def build():
    """Nr. 31 · Wandclip mit Nagel (MODELLE.md 4.4). Pivot: Mitte der Rückseite auf der Wand, +Z zeigt von der Wand weg.
    Das Kabel läuft entlang X durch den Bogen, Kabelmitte bei z = 0,0075."""
    root = c.root("cable_clip")
    weiss, chrom = c.mat("kerze"), c.mat("chrom")
    c.box("clip_base", (0.009, 0.024, 0.002), (0, 0, 0.001), weiss, root)
    arch = [(0, math.cos(a) * 0.0065, 0.0075 + math.sin(a) * 0.0065) for a in [i * math.pi / 6 for i in range(7)]]
    c.tube("clip_arch", arch, 0.0018, (0, 0, 0), weiss, root, segments=4, smooth_steps=1)
    c.box("clip_lug", (0.009, 0.007, 0.006), (0, 0.0105, 0.004), weiss, root)
    c.cylinder("nail_head", 0.0022, 0.0015, (0, 0.0105, 0.0075), chrom, root, axis="z", segments=8)


c.run(build, "cable_clip", "props", budget=500)
