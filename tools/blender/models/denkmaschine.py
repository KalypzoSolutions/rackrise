import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""CPU „Denkmaschine“ (Sockel K3, MODELLE.md 4.9): Doppelturm-Kühler mit Lüfter dazwischen, nach hinten (-Z)
versetzt, damit die RAM-Slots frei bleiben (ein zweiter Lüfter außen stößt an den Gehäuselüfter).
Oben auf dem Turm eine kleine Glühbirne (Idee!) mit `bulb_glow`.
Gilt für Denkmaschine 16 und 32."""
import cpu
import teile as t

NAME = "denkmaschine"


def build():
    root = c.root(NAME)
    body = c.parent(c.empty("body"), root)
    cpu.chip(body, 0.05)
    c.box("cooler_base", (0.048, 0.008, 0.048), (0, 0.004, -0.004), c.mat("kupfer"), body, origin="bottom")
    pipes = (-0.03, -0.015, 0.0, 0.015, 0.03)
    cpu.tower("tower_a", body, 0.11, -0.003, 0.028, 0.035, 0.14, 24, pipes, cap_mat="gold")
    cpu.tower("tower_b", body, 0.11, -0.054, -0.027, 0.035, 0.14, 24, pipes, cap_mat="gold")
    # Pipes verbinden beide Türme unten (U-Bogen unter den Lamellen)
    t.J("pipe_bridge", [c.cylinder("p", 0.003, 0.06, (px, 0.03, -0.0155), c.mat("kupfer"), body, axis="z", segments=6)
                        for px in pipes])
    r1 = cpu.fan("fan_mid", body, 0.1, 0.085, -0.015)
    # Glühbirne auf dem Turm: Fassung, Birne (aus) und Glow (Scale 0, Spiel schaltet bei Volllast)
    c.cylinder("bulb_socket", 0.006, 0.008, (0.035, 0.1445, 0.012), c.mat("chrom"), body, origin="bottom", segments=8)
    c.sphere("bulb", 0.009, (0.035, 0.1605, 0.012), c.mat("kerze"), body, scale=(1, 1.2, 1), segments=10, rings=6)
    g = c.sphere("bulb_glow", 0.0105, (0.035, 0.1605, 0.012), c.mat_glow("sun"), body, scale=(1, 1.2, 1), segments=10, rings=6)
    g.scale = (0, 0, 0)
    t.defekt(body, scorch=[((-0.03, 0.1414, 0.008), "y", 0.01)], smoke=(-0.02, 0.19, -0.01))
    c.bpy.context.view_layer.update()
    t.part_anims(body)
    with c.Anim("fan_spin_loop", 0.4) as a:
        for k in range(5):
            a.key(r1, k * 0.1, rot=(0, -90 * k, 0), interp="LINEAR")


t.keep_pose_export()
c.run(build, NAME, "parts", size=(0.11, 0.171, 0.082), budget=1200)
