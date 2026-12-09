import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import bpy

# MODELLE.md 29: Ganzkörperfigur, im Spiel nur als Schattenwerfer. Statt Armature eine Gelenk-Hierarchie aus Empties
# (einfacher, die Silhouette zählt). Pivot zwischen den Füßen, Front +Z, Auge bei 1,7 m (Empty `eye`).
HIP_Y, SHOULDER_Y, SHOULDER_X, LEG_X = 0.92, 1.42, 0.25, 0.11


def build():
    root = c.root("player_body")
    hoodie, skin, jeans, shoe, hair = c.mat("hoodie"), c.mat("haut"), c.mat("jeans"), c.mat("kerze"), c.mat("haar")
    hips = c.empty("hips", (0, HIP_Y, 0), root)
    torso = c.empty("torso", (0, 0.02, 0), hips)
    c.box("belly", (0.40, 0.52, 0.26), (0, 0.27, 0), hoodie, torso, bevel=0.07, bevel_segments=3)
    c.box("pocket", (0.26, 0.10, 0.03), (0, 0.12, 0.13), hoodie, torso, bevel=0.015)
    neck = c.empty("neck", (0, 0.55, 0), torso)
    c.cylinder("neck_skin", 0.05, 0.08, (0, 0.03, 0), skin, neck, segments=10)
    head = c.empty("head", (0, 0.07, 0), neck)
    c.sphere("skull", 0.15, (0, 0.14, 0.01), skin, head, scale=(1.0, 1.1, 1.0), segments=14, rings=10)  # großer Kopf
    c.sphere("hair", 0.155, (0, 0.2, -0.01), hair, head, scale=(1.05, 0.8, 1.05), segments=14, rings=8)
    c.sphere("nose", 0.03, (0, 0.13, 0.16), skin, head, segments=8, rings=6)
    c.cylinder("hood", 0.17, 0.06, (0, -0.02, -0.06), hoodie, head, rot=(70, 0, 0), segments=12)
    c.empty("eye", (0, 1.70, 0.12), root)

    for side, sx in (("l", -1), ("r", 1)):
        arm = c.empty(f"upperarm_{side}", (sx * SHOULDER_X, SHOULDER_Y - HIP_Y - 0.02, 0), torso)
        c.cylinder(f"sleeve_up_{side}", 0.065, 0.30, (0, -0.15, 0), hoodie, arm, segments=10)
        fore = c.empty(f"forearm_{side}", (0, -0.30, 0), arm)
        c.cylinder(f"sleeve_low_{side}", 0.058, 0.26, (0, -0.13, 0), hoodie, fore, segments=10)
        c.torus(f"cuff_{side}", 0.055, 0.015, (0, -0.25, 0), hoodie, fore)
        hand = c.empty(f"hand_{side}", (0, -0.29, 0), fore)
        c.sphere(f"palm_{side}", 0.07, (0, -0.05, 0.01), skin, hand, scale=(0.9, 1.1, 0.6), segments=10, rings=8)  # große Hände
        if side == "r":
            c.empty("grip_r", (0, -0.08, 0.05), hand)

        thigh = c.empty(f"thigh_{side}", (sx * LEG_X, 0, 0), hips)
        c.cylinder(f"leg_up_{side}", 0.085, 0.44, (0, -0.22, 0), jeans, thigh, segments=10)
        shin = c.empty(f"shin_{side}", (0, -0.44, 0), thigh)
        c.cylinder(f"leg_low_{side}", 0.075, 0.42, (0, -0.21, 0), jeans, shin, segments=10)
        foot = c.empty(f"foot_{side}", (0, -0.42, 0), shin)
        c.box(f"shoe_{side}", (0.12, 0.08, 0.27), (0, -0.03, 0.05), shoe, foot, bevel=0.03, bevel_segments=2)
    bpy.context.view_layer.update()
    O = {o.name: o for o in bpy.context.scene.objects}

    def legs(a, t, swing, knee=0.0):
        a.key(O["thigh_l"], t, rot=(-swing, 0, 0)); a.key(O["thigh_r"], t, rot=(swing, 0, 0))
        a.key(O["shin_l"], t, rot=(knee if swing > 0 else 0, 0, 0)); a.key(O["shin_r"], t, rot=(knee if swing < 0 else 0, 0, 0))

    def arms(a, t, up_l, up_r, fore=0.0):
        a.key(O["upperarm_l"], t, rot=(up_l, 0, -4)); a.key(O["upperarm_r"], t, rot=(up_r, 0, 4))
        a.key(O["forearm_l"], t, rot=(fore, 0, 0)); a.key(O["forearm_r"], t, rot=(fore, 0, 0))

    with c.Anim("idle_loop", 3.0) as a:
        for t, dy in ((0, 0), (1.5, 0.012), (3.0, 0)):
            a.key(O["hips"], t, loc=(0, HIP_Y, 0))
            a.key(O["torso"], t, loc=(0, 0.02 + dy, 0))
            arms(a, t, 0, 0, -8)
            legs(a, t, 0)

    with c.Anim("walk_loop", 1.0) as a:
        for t, s in ((0, 1), (0.25, 0), (0.5, -1), (0.75, 0), (1.0, 1)):
            a.key(O["hips"], t, loc=(0, HIP_Y + (0.03 if s == 0 else 0), 0))
            legs(a, t, 25 * s, 30)
            arms(a, t, 22 * s, -22 * s, -12)

    with c.Anim("carry_loop", 1.0) as a:
        for t, s in ((0, 1), (0.25, 0), (0.5, -1), (0.75, 0), (1.0, 1)):
            a.key(O["hips"], t, loc=(0, HIP_Y + (0.02 if s == 0 else 0), 0))
            legs(a, t, 18 * s, 25)
            arms(a, t, -70, -70, -20)  # Arme nach vorn, Server vor dem Bauch

    def sit(a, t, fore=-60.0, tap=0.0):
        a.key(O["hips"], t, loc=(0, 0.50, -0.05))
        for side in "lr":
            a.key(O[f"thigh_{side}"], t, rot=(-88, 0, 0))
            a.key(O[f"shin_{side}"], t, rot=(88, 0, 0))
        a.key(O["torso"], t, loc=(0, 0.02, 0), rot=(4, 0, 0))
        a.key(O["upperarm_l"], t, rot=(-25, 0, -4)); a.key(O["upperarm_r"], t, rot=(-25, 0, 4))
        a.key(O["forearm_l"], t, rot=(fore + tap, 0, 0)); a.key(O["forearm_r"], t, rot=(fore - tap, 0, 0))

    with c.Anim("sit_loop", 2.0) as a:
        for t, tap in ((0, 0), (1.0, 3), (2.0, 0)):  # leichtes Atmen, sonst wirft der Export die Animation weg
            sit(a, t, -40, tap)

    with c.Anim("type_loop", 0.8) as a:
        for t, tap in ((0, 0), (0.2, 6), (0.4, 0), (0.6, -6), (0.8, 0)):
            sit(a, t, -62, tap)


c.run(build, "player_body", "player", size=None, budget=8000)
