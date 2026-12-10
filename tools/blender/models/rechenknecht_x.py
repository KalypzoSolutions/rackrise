import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""CPU „Rechenknecht X“ (Sockel K2, MODELLE.md 4.9) mit Tower-Kühler und einem Lüfter hinten (-Z), der ein Stück
Gaffa-Tape am Rahmen hat. Gilt für X8 und X12."""
import cpu
import teile as t

NAME = "rechenknecht_x"


def build():
    root = c.root(NAME)
    body = c.parent(c.empty("body"), root)
    cpu.chip(body)
    c.box("cooler_base", (0.042, 0.008, 0.042), (0, 0.004, 0), c.mat("kupfer"), body, origin="bottom")
    cpu.tower("tower", body, 0.09, -0.022, 0.022, 0.03, 0.12, 22, (-0.024, -0.008, 0.008, 0.024))
    # Halterung: Bügel quer über die Bodenplatte mit 4 Pfosten
    t.J("mount", [c.box("p", (0.095, 0.002, 0.008), (0, 0.012, 0), c.mat("plastik_schwarz"), body, rot=(0, 45 * s, 0))
                  for s in (-1, 1)] +
        [c.cylinder("p", 0.003, 0.014, (sx * 0.033, 0, sz * 0.033), c.mat("chrom"), body, origin="bottom", segments=6)
         for sx in (-1, 1) for sz in (-1, 1)])
    rotor = cpu.fan("fan", body, 0.09, 0.075, -0.029, tilt=2)
    c.box("fan_tape", (0.03, 0.02, 0.0006), (0.02, 0.105, -0.0233), c.mat("klebeband"), body, rot=(0, 0, 35))
    t.defekt(body, scorch=[((0, 0.1214, 0), "y", 0.014)], smoke=(0, 0.145, 0))
    c.bpy.context.view_layer.update()
    t.part_anims(body)
    t.spin_loop(rotor, 0.4)


t.keep_pose_export()
c.run(build, NAME, "parts", size=(0.09, 0.127, 0.073), budget=1200)
