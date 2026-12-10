import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import bpy

# MODELLE.md 4.13: Kalle („K. Kabel“), Nachbar mit Homelab im Keller und Tutorial-Kumpel. Eigene Figur (D-008):
# klein, runder Bauch, Halbglatze mit grauem Haarkranz, Vollbart, runde Brille, Kappe mit Mini-Antenne,
# T-Shirt mit LED-Anstecker, Netzwerkkabel über der Schulter, Cargo-Shorts, Socken in Sandalen.
# Gelenk-Hierarchie aus Empties wie player_body. Pivot zwischen den Füßen, Front +Z. Animationen idle_loop, wave.
HIP_Y, SHOULDER_Y, SHOULDER_X, LEG_X = 0.85, 1.32, 0.25, 0.11


def build():
    root = c.root("figure_kalle")
    shirt, skin, shorts, sock, sandal, beard = (c.mat(n) for n in ("kabel_blau", "haut", "karton", "papier", "holz_dunkel", "rauch_grau"))
    schwarz, cap = c.mat("plastik_schwarz"), c.mat("rot")
    hips = c.empty("hips", (0, HIP_Y, 0), root)
    torso = c.empty("torso", (0, 0.02, 0), hips)
    c.sphere("belly", 0.26, (0, 0.22, 0.02), shirt, torso, scale=(1.0, 1.05, 0.95), segments=16, rings=10)  # runder Bauch
    c.box("chest", (0.42, 0.22, 0.26), (0, 0.38, 0), shirt, torso, bevel=0.08, bevel_segments=3)
    # LED-Anstecker (blinkt grün wie sein Kellerfenster) und Kabel über der Schulter mit Stecker vorn
    c.led("badge_led", "power", 0.014, (0.1, 0.40, 0.135), torso)
    c.tube("cable", [(-0.16, 0.50, 0.1), (-0.12, 0.52, 0), (-0.14, 0.48, -0.14), (0.05, 0.25, -0.2), (0.16, 0.05, -0.12)],
           0.012, material=c.mat("kabel_blau"), parent_obj=torso, segments=6, smooth_steps=3)
    c.box("cable_plug", (0.03, 0.05, 0.025), (-0.165, 0.47, 0.11), c.mat("glas"), torso, rot=(15, 0, 0))
    neck = c.empty("neck", (0, 0.5, 0), torso)
    head = c.empty("head", (0, 0.04, 0), neck)
    c.sphere("skull", 0.15, (0, 0.14, 0.01), skin, head, scale=(1.0, 1.08, 1.0), segments=14, rings=10)
    c.torus("hair_ring", 0.13, 0.035, (0, 0.12, -0.02), beard, head, major_seg=14, minor_seg=6)  # Haarkranz
    c.sphere("beard", 0.13, (0, 0.04, 0.07), beard, head, scale=(1.05, 0.9, 0.8), segments=12, rings=8)
    c.sphere("nose", 0.035, (0, 0.13, 0.16), skin, head, segments=8, rings=6)
    for sx in (-1, 1):
        c.torus(f"glasses_{sx}", 0.04, 0.006, (sx * 0.055, 0.16, 0.15), schwarz, head, axis="z", major_seg=12, minor_seg=4)
    c.box("glasses_bridge", (0.03, 0.006, 0.006), (0, 0.165, 0.152), schwarz, head)
    # Kappe mit Schirm und Mini-Antenne (sein Dach ist ein Antennenwald)
    c.sphere("cap", 0.165, (0, 0.215, -0.005), cap, head, scale=(1.02, 0.62, 1.02), segments=14, rings=6)
    c.box("cap_visor", (0.2, 0.012, 0.12), (0, 0.205, 0.15), cap, head, rot=(-8, 0, 0), bevel=0.004)
    c.cylinder("antenna", 0.004, 0.14, (0.05, 0.27, -0.03), c.mat("chrom"), head, origin="bottom", segments=6, rot=(0, 0, -12))
    c.sphere("antenna_tip", 0.012, (0.08, 0.41, -0.03), c.mat("rot"), head, segments=8, rings=4)
    c.empty("eye", (0, 1.60, 0.12), root)

    for side, sx in (("l", -1), ("r", 1)):
        arm = c.empty(f"upperarm_{side}", (sx * SHOULDER_X, SHOULDER_Y - HIP_Y - 0.02, 0), torso)
        c.cylinder(f"sleeve_{side}", 0.075, 0.13, (0, -0.06, 0), shirt, arm, segments=10)
        c.cylinder(f"arm_up_{side}", 0.055, 0.28, (0, -0.15, 0), skin, arm, segments=10)
        fore = c.empty(f"forearm_{side}", (0, -0.28, 0), arm)
        c.cylinder(f"arm_low_{side}", 0.05, 0.24, (0, -0.12, 0), skin, fore, segments=10)
        hand = c.empty(f"hand_{side}", (0, -0.26, 0), fore)
        c.sphere(f"palm_{side}", 0.068, (0, -0.05, 0.01), skin, hand, scale=(0.9, 1.1, 0.6), segments=10, rings=8)
        thigh = c.empty(f"thigh_{side}", (sx * LEG_X, 0, 0), hips)
        c.cylinder(f"shorts_{side}", 0.11, 0.34, (0, -0.15, 0), shorts, thigh, segments=10)
        c.box(f"cargo_pocket_{side}", (0.03, 0.1, 0.1), (sx * 0.11, -0.2, 0), shorts, thigh, bevel=0.01)
        c.cylinder(f"leg_up_{side}", 0.065, 0.12, (0, -0.37, 0), skin, thigh, segments=10)
        shin = c.empty(f"shin_{side}", (0, -0.40, 0), thigh)
        c.cylinder(f"leg_low_{side}", 0.06, 0.24, (0, -0.12, 0), skin, shin, segments=10)
        c.cylinder(f"sock_{side}", 0.065, 0.16, (0, -0.30, 0), sock, shin, segments=10)  # Tennissocken bis zur Wade
        foot = c.empty(f"foot_{side}", (0, -0.38, 0), shin)
        c.box(f"foot_{side}_sock", (0.10, 0.06, 0.22), (0, -0.03, 0.04), sock, foot, bevel=0.025, bevel_segments=2)
        c.box(f"sandal_{side}", (0.12, 0.018, 0.26), (0, -0.051, 0.045), sandal, foot, bevel=0.006)
        c.box(f"sandal_strap_{side}", (0.11, 0.02, 0.03), (0, -0.02, 0.09), sandal, foot)
    bpy.context.view_layer.update()
    O = {o.name: o for o in bpy.context.scene.objects}

    def arms(a, t, up_l, up_r, fore_l=-8.0, fore_r=-8.0, side_r=4.0):
        a.key(O["upperarm_l"], t, rot=(up_l, 0, -6)); a.key(O["upperarm_r"], t, rot=(up_r, 0, side_r))
        a.key(O["forearm_l"], t, rot=(fore_l, 0, 0)); a.key(O["forearm_r"], t, rot=(fore_r, 0, 0))

    with c.Anim("idle_loop", 3.0) as a:
        for t, dy in ((0, 0), (1.5, 0.015), (3.0, 0)):
            a.key(O["torso"], t, loc=(0, 0.02 + dy, 0))
            arms(a, t, 0, 0)
    with c.Anim("wave", 1.6) as a:  # Arm hoch und winken
        for t, z in ((0, 4), (0.3, 150), (0.5, 160), (0.7, 140), (0.9, 160), (1.1, 140), (1.3, 150), (1.6, 4)):
            a.key(O["upperarm_r"], t, rot=(0, 0, z))
            a.key(O["forearm_r"], t, rot=(0, 0, -25 if 0 < t < 1.6 else 0))
        a.key(O["badge_led_glow"], 0, scale=(1, 1, 1), interp="CONSTANT")
        a.key(O["badge_led_glow"], 0.8, scale=(0, 0, 0), interp="CONSTANT")
        a.key(O["badge_led_glow"], 1.6, scale=(1, 1, 1), interp="CONSTANT")


c.run(build, "figure_kalle", "player", size=None, budget=3500)
