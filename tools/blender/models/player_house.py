import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 32 player_house – eigenes Wohnhaus links an der Garage (MODELLE.md 4.7, graphics/design.md Regel 7).
Pivot = Mitte Garagen-Fußboden wie garage_room, Straße bei +Z. Die rechte Hauswand liegt bei x = −3,06 direkt
vor der linken Garagen-Außenwand (−3,05). Nachts leuchtende Teile hängen unter `lights_night`."""
import math
import random

import bpy

import town as t

rnd = random.Random(42)
X0, X1, Z0, Z1 = -12.0, -3.06, -5.0, 2.0      # Grundriss; Front 1 m hinter der Torflucht (z = +3)
CX, CZ, W, D = (X0 + X1) / 2, (Z0 + Z1) / 2, X1 - X0, Z1 - Z0
EAVE, RISE, OVER = 5.3, 2.7, 0.4              # Traufe, Firsthöhe darüber, Dachüberstand
LEAN = -0.9                                   # Grad: Dach und Obergeschoss hängen nach rechts (D-008)
FLOOR = 0.32                                  # Erdgeschoss-Boden = Oberkante Podest (zwei Stufen)
DOOR_X = -7.6
WIN_OFF, DOOR_OFF = 0.06, 0.1                 # town-Fenster/-Türen sitzen hinter ihrer pos; ohne Wandloch davor setzen
# Schichten vor dem Glas (Glas-Vorderkante bei −0,03, Glanz bei −0,025 relativ zur Fenster-pos)
LIT_Z, CURTAIN_Z = -0.018, -0.008


def lean(x, y, z):
    """Dreht einen Punkt um die Traufen-Mitte (glTF-Z-Achse), damit Wand-Oberkante und Dach gleich schief sind."""
    a = math.radians(LEAN)
    dx, dy = x - CX, y - EAVE
    return (CX + dx * math.cos(a) - dy * math.sin(a), EAVE + dx * math.sin(a) + dy * math.cos(a), z)


def flat_text(name, text, size, pos, material, parent, rot=(0, 0, 0)):
    """Flache Schrift ohne Tiefe und mit grober Kurve (spart Dreiecke gegenüber town.text_mesh), Blick +Z."""
    cu = bpy.data.curves.new(name, "FONT")
    cu.body, cu.size, cu.resolution_u = text, size, 2
    cu.align_x, cu.align_y = "CENTER", "CENTER"
    tmp = bpy.data.objects.new(name + "_tmp", cu)
    bpy.context.scene.collection.objects.link(tmp)
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp)
    bpy.data.curves.remove(cu)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    me.materials.append(material)
    me.transform(c.Matrix.Rotation(math.radians(90), 4, "X"))  # Blender-XY-Text aufrichten -> schaut nach glTF +Z
    return c.place(o, pos, rot, parent)


def glow_pane(name, w, h, pos, glow, night):
    """Leuchtscheibe VOR dem Glas (town legt `_lit` hinter das im Spiel deckende Glas, dort sähe man sie nie)."""
    x, y, z = pos
    return t.to_night(c.box(name, (w - 0.14, h - 0.14, 0.002), (x, y + h / 2, z + LIT_Z), c.mat_glow(glow), night), night)


def win(name, w, h, x, y, wall, parent, curtain=None, lit=None, **kw):
    """town.window vor die Wand gesetzt, Gardine/Rollo vor dem Glas (sonst hinter deckendem Glas unsichtbar)."""
    z = wall + WIN_OFF
    kw.setdefault("frame", "holz_dunkel")
    kw.setdefault("sill", "bordstein")
    t.window(name, w, h, (x, y, z), parent, **kw)
    g, pw = c.mat("gardine"), w - 0.14
    if curtain == "gardine":
        for s in (-1, 1):
            c.box(f"{name}_curtain_{s}", (pw * 0.17, h - 0.14, 0.004), (x + s * pw * 0.415, y + h / 2, z + CURTAIN_Z), g, parent)
        c.box(f"{name}_valance", (pw, h * 0.1, 0.004), (x, y + h - 0.07 - h * 0.05, z + CURTAIN_Z), g, parent)
    elif curtain == "rollo":
        c.box(f"{name}_blind", (pw, h * 0.45, 0.004), (x, y + h - 0.07 - h * 0.225, z + CURTAIN_Z), g, parent)
        c.box(f"{name}_blind_bar", (pw, 0.03, 0.01), (x, y + h - 0.07 - h * 0.45, z + CURTAIN_Z), c.mat("holz_hell"), parent)
    if lit is not None:
        glow_pane(f"{name}_lit", w, h, (x, y, z), "window", lit)


def build_shell(house):
    """Baukörper mit Giebeln als ein geschlossenes Mesh, Sockel, Dach, Gaube, Schornstein mit Antenne, Rinnen."""
    wall_top = EAVE + OVER * RISE / (D / 2 + OVER)   # Dachunterseite an der Wandflucht
    v = [(X0, -0.1, Z1), (X1, -0.1, Z1), (X1, -0.1, Z0), (X0, -0.1, Z0)]
    v += [lean(x, wall_top, z) for x, _, z in v[:4]]
    v += [lean(X0, EAVE + RISE, CZ), lean(X1, EAVE + RISE, CZ)]
    f = [(0, 1, 5, 4), (1, 2, 6, 9, 5), (2, 3, 7, 6), (3, 0, 4, 8, 7), (3, 2, 1, 0), (4, 5, 9, 8), (7, 8, 9, 6)]
    c.mesh_from_pydata("walls", v, f, c.mat("haus_weiss"), house)
    # Sockel: rechts 1 cm kürzer als die Wand, damit an der Garagenseite nichts flackert
    c.box("plinth", (W + 0.04, 0.6, D + 0.1), ((X0 - 0.05 + X1 - 0.01) / 2, -0.1, CZ), c.mat("ziegel"), house, origin="bottom")

    roof = c.empty("roof", (CX, EAVE, CZ), house)
    c.place(roof, (CX, EAVE, CZ), (0, 0, LEAN))
    t.gable_roof("house", W, D, 0, RISE, roof, "dach_rot", overhang=OVER, fascia="holz_dunkel")
    t.gutter("gutter_front", -W / 2 - 0.3, W / 2 + 0.3, -0.03, D / 2 + OVER, roof)
    t.gutter("gutter_back", -W / 2 - 0.3, W / 2 + 0.3, -0.03, -D / 2 - OVER - 0.12, roof)
    # Fallrohr vorn links: von der (schiefen) Rinne an die Wand und hinunter, unten ein Knick
    px, pz = X0 + 0.25, Z1 + 0.1
    top = lean(px, EAVE - 0.03, Z1 + OVER + 0.06)
    c.tube("downpipe", [top, (px, top[1] - 0.2, Z1 + OVER - 0.05), (px, EAVE - 0.55, pz), (px, 2.5, pz), (px, 0.4, pz),
                        (px, 0.1, pz + 0.22)], 0.045, material=c.mat("blech_grau"), parent_obj=house, segments=4)
    for k, y in enumerate((1.4, 3.0, 4.5)):
        c.box(f"downpipe_clip_{k}", (0.13, 0.04, 0.1), (px, y, Z1 + 0.06), c.mat("blech_grau"), house)

    # Gaube nach vorn über der Haustür: eigener kleiner Giebel, First entlang Z
    hw, y0, ye, r, zf, zb = 0.8, 5.7, 6.65, 0.6, 1.7, -0.4
    yw = ye + 0.15 * r / (hw + 0.15)
    dv = [(DOOR_X + sx * hw if k != 3 else DOOR_X, y, z) for z in (zf, zb)
          for k, (sx, y) in enumerate(((-1, y0), (1, y0), (1, yw), (0, ye + r), (-1, yw)))]
    df = [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5), (0, 5, 6, 1), (1, 6, 7, 2), (2, 7, 8, 3), (3, 8, 9, 4), (4, 9, 5, 0)]
    c.mesh_from_pydata("dormer_walls", dv, df, c.mat("haus_weiss"), house)
    dr = c.empty("dormer_roof", (DOOR_X, 0, (zf + zb) / 2), house)
    c.place(dr, (DOOR_X - 0.02, 0, (zf + zb) / 2), (0, 90 + 2.5, 0))   # 2,5° verdreht: sitzt schief im Dach
    t.gable_roof("dormer", zf - zb, 2 * hw, ye, r, dr, "dach_rot", overhang=0.15, fascia="holz_dunkel", thickness=0.09)
    win("win_dormer", 0.9, 0.68, DOOR_X, 5.98, zf, house, bars=(2, 1), curtain="gardine")

    ch = c.empty("chimney_tilt", (CX + 2.3, 6.9, CZ - 1.0), house)
    c.place(ch, (CX + 2.3, 6.9, CZ - 1.0), (2, 0, 3))
    t.chimney("chimney", (0, 0, 0), ch, h=1.7)
    # Dachantenne für Pingels Fernseher
    grey = c.mat("blech_grau")
    c.cylinder("antenna_pole", 0.02, 1.3, (0.2, 1.3, -0.2), grey, ch, segments=4, origin="bottom", rot=(0, 0, -4))
    c.box("antenna_boom", (0.9, 0.03, 0.03), (0.25, 2.45, -0.2), grey, ch, rot=(0, 20, -4))
    for k in range(5):
        c.box(f"antenna_rod_{k}", (0.02, 0.02, 0.55 - k * 0.07), (-0.1 + k * 0.18, 2.47 - k * 0.012, -0.2), grey, ch, rot=(0, 20, 0))


def build_front(house, night):
    """Straßenseite: Haustür mit allem Drum und Dran, Fenster, Fernseher-Flackern."""
    wall = Z1
    # Erdgeschoss
    win("win_kitchen", 1.2, 1.2, -10.3, 1.3, wall, house, bars=(2, 2), curtain="gardine", lit=night, flower_box="rot")
    win("win_living", 2.0, 1.3, -5.05, 1.2, wall, house, bars=(3, 1), curtain="gardine")
    tv = glow_pane("tv_flicker", 2.0, 1.3, (-5.05, 1.2, wall + WIN_OFF), "tv", night)  # Spiel lässt die Emission flackern
    c.empty("anchor_tv_light", (-5.05, 1.6, wall - 1.2), house)
    # Obergeschoss: links Rollo halb unten, rechts Licht
    win("win_up_l", 1.2, 1.2, -10.3, 3.5, wall, house, bars=(2, 2), curtain="rollo", shutters="tor_gruen")
    win("win_up_m", 0.9, 1.1, DOOR_X, 3.6, wall, house, bars=(1, 2), curtain="gardine")
    win("win_up_r", 1.2, 1.2, -5.05, 3.5, wall, house, bars=(2, 2), curtain="gardine", lit=night, shutters="tor_gruen")

    # Podest und zweite Stufe (door(step=…) ließe einen Spalt zur Wand)
    stone = c.mat("bordstein")
    c.box("step_top", (1.8, FLOOR + 0.1, 0.75), (DOOR_X, -0.1, wall + 0.375), stone, house, origin="bottom")
    c.box("step_low", (2.1, 0.26, 0.4), (DOOR_X + 0.03, -0.1, wall + 0.94), stone, house, origin="bottom", rot=(0, -2, 0))
    t.door("front_door", (DOOR_X, FLOOR, wall + DOOR_OFF), house, color="tor_gruen", frame="bordstein", step=False, canopy="dach_rot")
    c.box("canopy_ledger", (1.8, 0.14, 0.1), (DOOR_X, FLOOR + 2.4, wall + 0.05), c.mat("holz_dunkel"), house)
    # Fußmatte mit Spruch
    c.box("doormat", (0.85, 0.025, 0.48), (DOOR_X + 0.02, FLOOR + 0.012, wall + 0.42), c.mat("holz_hell"), house, rot=(0, 4, 0))
    for k, line in enumerate(("Kein Zutritt", "für Bugs")):
        flat_text(f"doormat_text_{k}", line, 0.1, (DOOR_X + 0.02, FLOOR + 0.027, wall + 0.34 + k * 0.15),
                  c.mat("plastik_schwarz"), house, rot=(-90, 4, 0))
    # Klingel mit zwei Namensschildern (Herr Pingel wohnt im Haus, der Chef in der Garage)
    bx, by = DOOR_X + 0.92, FLOOR + 1.2
    c.box("bell_plate", (0.3, 0.32, 0.02), (bx, by, wall + 0.01), c.mat("chrom"), house, rot=(0, 0, -2))
    for k in range(3):
        c.box(f"bell_grille_{k}", (0.16, 0.012, 0.004), (bx, by + 0.13 - k * 0.025, wall + 0.021), c.mat("plastik_schwarz"), house)
    for k, name in enumerate(("Pingel", "Garage: Chef")):
        ty = by + 0.02 - k * 0.09
        c.box(f"bell_tag_{k}", (0.2, 0.055, 0.004), (bx - 0.03, ty, wall + 0.021), c.mat("papier"), house)
        flat_text(f"bell_name_{k}", name, 0.034, (bx - 0.03, ty, wall + 0.0245), c.mat("plastik_schwarz"), house)
        c.cylinder(f"bell_button_{k}", 0.016, 0.012, (bx + 0.115, ty, wall + 0.024), c.mat("gold"), house, axis="z", segments=5)
    # Hausnummer als Emailleschild
    c.box("number_plate", (0.36, 0.26, 0.02), (bx, FLOOR + 1.78, wall + 0.01), c.mat("kabel_blau"), house, rot=(0, 0, 4))
    flat_text("number_42", "42", 0.2, (bx, FLOOR + 1.78, wall + 0.0215), c.mat("kerze"), house, rot=(0, 0, 4))
    # Außenlampe (liefert porch_lamp_glow und anchor_porch_lamp_light) und Wandbriefkasten mit Zeitung
    t.wall_lamp("porch_lamp", (DOOR_X - 0.9, FLOOR + 1.75, wall), house, night)
    mx, my = DOOR_X - 0.92, FLOOR + 0.95
    c.box("mailbox", (0.38, 0.3, 0.14), (mx, my, wall + 0.07), c.mat("lack_gelb"), house, rot=(0, 0, -4), bevel=0.02, bevel_segments=2)
    c.box("mailbox_lid", (0.42, 0.04, 0.17), (mx + 0.01, my + 0.16, wall + 0.085), c.mat("lack_gelb"), house, rot=(0, 0, -4))
    c.box("mailbox_slot", (0.26, 0.02, 0.006), (mx, my + 0.08, wall + 0.142), c.mat("plastik_schwarz"), house, rot=(0, 0, -4))
    c.cylinder("newspaper", 0.035, 0.36, (mx + 0.03, my + 0.24, wall + 0.08), c.mat("papier"), house, axis="x", segments=4, rot=(0, 0, 18))


def build_sides(house):
    """Linke Seite: Kellertür, Kellerfenster, Zählerkasten, Fenster, rundes Giebelfenster. Rechts ein Badfenster über der Garage."""
    s = c.empty("side_left", (X0, 0, CZ), house)      # lokale +Z schaut nach −X, lokale +X nach vorn (Straße)
    c.place(s, (X0, 0, CZ), (0, -90, 0))
    grey, black = c.mat("blech_grau"), c.mat("plastik_schwarz")
    # Kellertür ebenerdig mit Laibung (für einen späteren Ausbau), Schild und Trittplatte
    c.box("cellar_reveal", (1.2, 2.02, 0.08), (0.9, -0.05, 0.04), c.mat("bordstein"), s, origin="bottom")
    t.door("cellar_door", (0.9, -0.02, 0.17), s, w=0.9, h=1.9, color="holz_dunkel", frame="bordstein", knob=-1,
           glass=False, letterbox=False, step=False)
    c.box("cellar_slab", (1.3, 0.08, 0.6), (0.9, -0.1, 0.4), c.mat("gehweg"), s, origin="bottom", rot=(0, 3, 0))
    c.box("cellar_sign", (0.42, 0.14, 0.01), (0.9, 2.2, 0.085), c.mat("papier"), s, rot=(0, 0, -3))
    flat_text("cellar_sign_text", "KELLER", 0.09, (0.9, 2.2, 0.092), black, s, rot=(0, 0, -3))
    # Kellerfenster im Sockel mit Gitter
    win("win_cellar", 0.9, 0.4, -1.7, 0.06, 0.05, s, bars=(2, 1), sill=None, frame="bordstein")
    for k in range(6):
        c.box(f"cellar_grate_{k}", (0.018, 0.4, 0.018), (-2.075 + k * 0.15, 0.26, 0.145), black, s)
    # Zählerkasten nahe der Straßenecke, Leerrohr in den Boden
    c.box("meter_box", (0.55, 0.75, 0.16), (2.6, 0.8, 0.08), grey, s, origin="bottom", rot=(0, 0, 1.5))
    c.box("meter_door", (0.47, 0.67, 0.012), (2.6, 0.84, 0.165), c.mat("chrom"), s, origin="bottom", rot=(0, 0, 1.5))
    c.box("meter_window", (0.2, 0.1, 0.006), (2.6, 1.3, 0.174), c.mat("glas"), s)
    c.cylinder("meter_lock", 0.02, 0.012, (2.78, 1.1, 0.175), c.mat("gold"), s, axis="z", segments=4)
    c.cylinder("meter_conduit", 0.03, 0.95, (2.6, -0.1, 0.09), black, s, segments=4, origin="bottom")
    win("win_side_low", 1.0, 1.2, -1.7, 1.3, 0, s, bars=(2, 2), curtain="gardine")
    win("win_side_up", 1.0, 1.2, 0.6, 3.5, 0, s, bars=(2, 2), curtain="rollo")
    c.cylinder("attic_frame", 0.42, 0.1, (0, 6.5, 0.03), c.mat("holz_dunkel"), s, axis="z", segments=10)
    c.cylinder("attic_glass", 0.34, 0.02, (0, 6.5, 0.085), c.mat("glas"), s, axis="z", segments=10)
    for k, rot in enumerate((0, 90)):
        c.box(f"attic_bar_{k}", (0.7, 0.04, 0.02), (0, 6.5, 0.1), c.mat("holz_dunkel"), s, rot=(0, 0, rot))

    r = c.empty("side_right", (X1, 0, CZ), house)     # über dem Garagendach (ab y ≈ 2,7) frei sichtbar
    c.place(r, (X1, 0, CZ), (0, 90, 0))
    win("win_bath", 0.8, 0.9, -1.0, 3.7, 0, r, bars=(1, 2), curtain="rollo")


def build_gnome(house, pos):
    """Gartenzwerg, hält stolz einen LAN-Stecker hoch; das Kabel liegt als Rolle neben ihm."""
    g = c.empty("gnome", pos, house)
    c.place(g, pos, (3, 25, -6))
    k = 1.7                                           # comichaft groß, damit man ihn von der Einfahrt erkennt
    S = lambda *v: tuple(a * k for a in v)
    blue, skin, black = c.mat("kabel_blau"), c.mat("haut"), c.mat("plastik_schwarz")
    for s in (-1, 1):
        c.box(f"gnome_boot_{s}", S(0.07, 0.05, 0.12), S(s * 0.05, 0, 0.02), black, g, origin="bottom", bevel=0.012 * k)
        c.sphere(f"gnome_eye_{s}", 0.012 * k, S(s * 0.03, 0.36, 0.078), black, g, segments=4, rings=3)
    c.cylinder("gnome_body", 0.12 * k, 0.24 * k, S(0, 0.04, 0), c.mat("tor_gruen"), g, segments=8, radius_top=0.08 * k, origin="bottom")
    c.cylinder("gnome_belt", 0.112 * k, 0.03 * k, S(0, 0.12, 0), black, g, segments=8)
    c.box("gnome_buckle", S(0.04, 0.035, 0.01), S(0, 0.12, 0.11), c.mat("gold"), g)
    c.sphere("gnome_head", 0.085 * k, S(0, 0.34, 0), skin, g, segments=8, rings=5)
    c.sphere("gnome_nose", 0.026 * k, S(0, 0.335, 0.088), c.mat("rot"), g, segments=4, rings=3)
    c.cylinder("gnome_beard", 0.012 * k, 0.15 * k, S(0, 0.255, 0.065), c.mat("kerze"), g, segments=8, radius_top=0.078 * k, rot=(-12, 0, 0))
    c.cylinder("gnome_hat", 0.095 * k, 0.27 * k, S(0, 0.385, -0.01), c.mat("rot"), g, segments=8, radius_top=0.008 * k,
               origin="bottom", rot=(-8, 0, 7))
    c.tube("gnome_arm_r", [S(0.08, 0.25, 0), S(0.17, 0.31, 0.04), S(0.2, 0.42, 0.06)], 0.028 * k, material=c.mat("tor_gruen"), parent_obj=g, segments=4)
    c.tube("gnome_arm_l", [S(-0.08, 0.25, 0), S(-0.17, 0.19, 0.03), S(-0.11, 0.13, 0.07)], 0.028 * k, material=c.mat("tor_gruen"), parent_obj=g, segments=4)
    for s, p in ((1, (0.2, 0.44, 0.06)), (-1, (-0.1, 0.125, 0.075))):
        c.sphere(f"gnome_hand_{s}", 0.032 * k, S(*p), skin, g, segments=4, rings=3)
    # RJ45-Stecker in der erhobenen Hand, Kabel hängt herab und endet in einer Rolle am Boden
    c.box("gnome_plug", S(0.04, 0.07, 0.035), S(0.2, 0.5, 0.06), c.mat("kerze"), g)
    c.box("gnome_plug_tip", S(0.028, 0.02, 0.022), S(0.2, 0.545, 0.06), c.mat("gold"), g)
    c.tube("gnome_cable", [S(0.2, 0.46, 0.085), S(0.27, 0.4, 0.1), S(0.31, 0.2, 0.12), S(0.33, 0.04, 0.14), S(0.4, 0.015, 0.2)],
           0.011 * k, material=blue, parent_obj=g, segments=4)
    for n in range(3):
        c.torus(f"gnome_coil_{n}", (0.1 - n * 0.008) * k, 0.011 * k, S(0.47 + n * 0.006, 0.012 + n * 0.02, 0.26), blue, g,
                major_seg=8, minor_seg=4)
    c.box("gnome_base", S(0.3, 0.03, 0.26), S(0, -0.015, 0.01), c.mat("bordstein"), g, origin="bottom", bevel=0.01)


def build_garden(house):
    """Vorgarten zwischen Front und Bürgersteig (z = 6): Trittplatten, Beet, Büsche, Zwerg. Rasen liefert die Straße."""
    for k in range(5):  # Weg aus schiefen Platten von der Stufe zum Bürgersteig
        c.box(f"path_slab_{k}", (0.95, 0.09, 0.5), (DOOR_X + rnd.uniform(-0.06, 0.06), -0.1, Z1 + 1.45 + k * 0.56), c.mat("gehweg"),
              house, origin="bottom", rot=(0, rnd.uniform(-5, 5), 0), bevel=0.015)
    # Beet unter dem Küchenfenster mit Steinkante und Blumen
    bx0, bx1, bz = -11.55, -9.0, Z1 + 0.95
    c.box("bed_soil", (bx1 - bx0, 0.1, bz - Z1 - 0.05), ((bx0 + bx1) / 2, -0.1, (Z1 + 0.05 + bz) / 2), c.mat("holz_dunkel"), house, origin="bottom")
    stones = [(bx0 + 0.13 + i * 0.255, bz) for i in range(10)] + [(bx1 + 0.02, Z1 + 0.25 + i * 0.3) for i in range(3)]
    for k, (x, z) in enumerate(stones):
        c.box(f"bed_stone_{k}", (0.24, 0.16, 0.16) if k < 10 else (0.16, 0.16, 0.27), (x, -0.1, z), c.mat("bordstein"), house,
              origin="bottom", rot=(rnd.uniform(-6, 6), rnd.uniform(-8, 8), rnd.uniform(-6, 6)), bevel=0.03)
    for k in range(8):
        x, z, h = bx0 + 0.25 + k * 0.3 + rnd.uniform(-0.06, 0.06), Z1 + rnd.uniform(0.3, 0.75), rnd.uniform(0.22, 0.4)
        c.box(f"flower_stem_{k}", (0.02, h, 0.02), (x, 0, z), c.mat("rasen_dunkel"), house, origin="bottom", rot=(rnd.uniform(-8, 8), 0, rnd.uniform(-8, 8)))
        c.sphere(f"flower_{k}", 0.075, (x, h + 0.03, z), c.mat(("rot", "lack_gelb", "kabel_blau", "kerze")[k % 4]), house, segments=4, rings=3)
    for k, (x, z, r) in enumerate(((-4.05, Z1 + 0.5, 0.55), (-5.0, Z1 + 0.45, 0.42), (-11.5, Z1 + 3.2, 0.5))):
        c.sphere(f"bush_{k}", r, (x, r * 0.55, z), c.mat("baumkrone" if k % 2 == 0 else "rasen_dunkel"), house,
                 scale=(1.3, 0.85, 1.0), segments=6, rings=4)
    build_gnome(house, (DOOR_X + 1.25, -0.04, Z1 + 2.5))


def self_check(root):
    """Vertrag mit dem Spiel und Passform zur Garage prüfen (bricht den Build ab, wenn etwas fehlt)."""
    bpy.context.view_layer.update()
    night = bpy.data.objects["lights_night"]
    assert night.parent is root
    for n in ("win_kitchen_lit", "win_up_r_lit", "porch_lamp_glow", "tv_flicker"):
        assert bpy.data.objects[n].parent is night, n
    assert bpy.data.objects["tv_flicker"].data.materials[0].name == "mat_glow_tv"
    for n in ("anchor_porch_lamp_light", "anchor_tv_light"):
        w = bpy.data.objects[n].matrix_world.translation
        print(f"[player_house] {n}: ({w.x:.2f}, {w.z:.2f}, {-w.y:.2f})")
    for o in bpy.context.scene.objects:
        if o.type != "MESH":
            continue
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            x, y, z = w.x, w.z, -w.y
            assert not (y < 2.75 and x > X1 + 1e-4), f"{o.name} ragt in die Garage: x={x:.3f} y={y:.2f}"
            assert z < 6.0, f"{o.name} ragt auf den Bürgersteig: z={z:.2f}"
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    print(f"[player_house] Mesh-Objekte: {len(meshes)}")
    assert len(meshes) <= 30, sorted(o.name for o in meshes)


def build():
    root = c.root("player_house")
    night = c.empty("lights_night", (0, 0, 0), root)   # nachts sichtbar (Spiel schaltet)
    house = c.empty("house", (0, 0, 0), root)
    build_shell(house)
    build_front(house, night)
    build_sides(house)
    build_garden(house)
    t.merge_by_material(house, "house")                # ein Mesh je Material; Leuchtteile und Anker bleiben einzeln
    self_check(root)


def render(name, cam_pos, look_at, night=False, lens=22):
    """Vorschau (Workbench, flach, Backface-Culling an: falsche Normalen fallen auf). Tags sind die Leuchtteile aus."""
    s = bpy.context.scene
    c.rest_pose()
    for o in bpy.data.objects["lights_night"].children:
        o.hide_render = not night
    cam_data = bpy.data.cameras.new("cam")
    cam_data.lens = lens
    cam = bpy.data.objects.new("cam", cam_data)
    s.collection.objects.link(cam)
    cam.location = c.G(*cam_pos)
    cam.rotation_euler = (c.G(*look_at) - cam.location).to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    s.render.engine = "BLENDER_WORKBENCH"
    sh = s.display.shading
    sh.light, sh.color_type = "FLAT", "MATERIAL"
    sh.show_object_outline = sh.show_cavity = sh.show_backface_culling = True
    s.world = s.world or bpy.data.worlds.new("w")
    s.world.color = (0.12, 0.13, 0.2) if night else (0.45, 0.6, 0.75)
    sh.background_type = "WORLD"
    s.render.resolution_x, s.render.resolution_y = 1280, 720
    c.PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
    s.render.filepath = str(c.PREVIEW_DIR / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


c.run(build, "player_house", "garage", size=None, budget=8400, do_preview=False)
if "--no-preview" not in sys.argv:
    render("player_house", (-4, 1.7, 9), (-7, 3, 0))                        # Straßensicht vom Bürgersteig
    render("player_house_left", (-19, 3.5, 11), (-8, 3, -1), lens=28)       # schräg von vorn links
    render("player_house_door", (-6.6, 1.7, 5.6), (-7.6, 1.2, 2), lens=24)  # Haustür, Klingel, Matte, Zwerg
    render("player_house_night", (-4, 1.7, 9), (-7, 3, 0), night=True)
