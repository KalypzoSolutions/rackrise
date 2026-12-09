"""Bausteine für Häuser und Straße (D-026, MODELLE.md 8/28/32), gemeinsam für garage_room, player_house, street_scene.

Konvention: alle Funktionen bauen lokal zum übergebenen Parent (glTF-Koordinaten, +Y oben).
Eine Fassade schaut nach +Z; `pos` ist Mitte Unterkante auf der Wandfläche. Wer eine Fassade in eine
andere Richtung braucht, legt ein gedrehtes Empty an und baut darin.
Nachts leuchtende Teile kommen per `to_night` unter das Empty `lights_night` (Weltlage bleibt).
Glas ist im Spiel deckend: Gardinen, Rollos und Leuchtscheiben liegen deshalb VOR dem Glas.
Viele Kleinteile kosten Draw-Calls: am Ende jedes Hauses `merge_by_material` aufrufen.
"""
import math

import bpy

import common as c

GLASS_INSET = 0.04   # Glas sitzt so weit hinter der Rahmen-Vorderkante
SHINE_GAP = 0.004    # Glanzstreifen vor dem Glas


def to_night(obj, night):
    """Hängt obj unter `night` (Spiel blendet nachts ein), Weltlage bleibt."""
    bpy.context.view_layer.update()
    world = obj.matrix_world.copy()
    obj.parent = night
    obj.matrix_parent_inverse.identity()
    obj.matrix_world = world
    return obj


def shine(name, w, h, pos, parent):
    """Zwei schräge Comic-Glanzstreifen (mat_glanz) auf einer Glasfläche w×h, Mitte pos, Blick +Z."""
    x, y, z = pos
    parts = []
    for k, (off, width) in enumerate(((-0.18, 0.16), (0.08, 0.07))):
        sw, sh = width * w, h * 0.9
        # Parallelogramm, 35° schräg, innerhalb der Scheibe
        dx = sh * math.tan(math.radians(35)) / 2
        cx = x + off * w
        verts = [(cx - sw / 2 - dx, y - sh / 2, z), (cx + sw / 2 - dx, y - sh / 2, z),
                 (cx + sw / 2 + dx, y + sh / 2, z), (cx - sw / 2 + dx, y + sh / 2, z)]
        lo, hi = x - w / 2, x + w / 2
        verts = [(min(max(vx, lo), hi), vy, vz) for vx, vy, vz in verts]
        parts.append(c.mesh_from_pydata(f"{name}_{k}", verts, [(0, 1, 2, 3)], c.mat("glanz"), parent))
    return c.join(f"{name}_shine", parts)


def text_mesh(name, text, size, pos, material, parent, rot=(0, 0, 0), depth=0.01):
    """Erhabene Schrift (nur fiktive Namen/Nummern aus der Doku), Blick +Z, pos = Mitte."""
    cu = bpy.data.curves.new(name, "FONT")
    cu.body, cu.size, cu.extrude = text, size, depth / 2
    cu.align_x, cu.align_y = "CENTER", "CENTER"
    tmp = bpy.data.objects.new(name + "_tmp", cu)
    bpy.context.scene.collection.objects.link(tmp)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg))
    bpy.data.objects.remove(tmp)
    bpy.data.curves.remove(cu)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    me.materials.append(material)
    # Blender-Text liegt in XY (Blender) = glTF X/−Z; aufrichten, damit er nach glTF +Z schaut
    o.rotation_mode = "XYZ"
    o.rotation_euler = (math.radians(90), 0, 0)
    bpy.context.view_layer.update()
    me.transform(o.matrix_basis)
    o.matrix_basis.identity()
    return c.place(o, pos, rot, parent)


def window(name, w, h, pos, parent, frame="haus_weiss", sill="haus_weiss", bars=(1, 1),
           curtain=None, night=None, shutters=None, flower_box=None, frame_depth=0.1):
    """Fenster in einer Fassade: Rahmen, Sprossen (bars = Felder x,y), Glas mit Glanz, Fensterbank,
    optional Gardine ('gardine' = zwei Schals, 'rollo' = halb unten), Fensterläden (Farbname),
    Blumenkasten (Farbname). night: Empty `lights_night` → leuchtende Scheibe `<name>_lit`."""
    x, y, z = pos
    f, t = c.mat(frame), 0.07
    cy = y + h / 2
    c.box(f"{name}_glass", (w, h, 0.02), (x, cy, z - GLASS_INSET), c.mat("glas"), parent)
    shine(name, w - 2 * t, h - 2 * t, (x, cy, z - GLASS_INSET + 0.011 + SHINE_GAP), parent)
    for k, (sx, sy, px, py) in enumerate(((w, t, x, y + t / 2), (w, t, x, y + h - t / 2),
                                          (t, h, x - w / 2 + t / 2, cy), (t, h, x + w / 2 - t / 2, cy))):
        c.box(f"{name}_frame_{k}", (sx, sy, frame_depth), (px, py, z - frame_depth / 2 + 0.02), f, parent)
    nx, ny = bars
    for i in range(1, nx):
        c.box(f"{name}_bar_v{i}", (0.035, h - 2 * t, 0.04), (x - w / 2 + w * i / nx, cy, z - GLASS_INSET + 0.02), f, parent)
    for j in range(1, ny):
        c.box(f"{name}_bar_h{j}", (w - 2 * t, 0.035, 0.04), (x, y + h * j / ny, z - GLASS_INSET + 0.02), f, parent)
    if sill:
        c.box(f"{name}_sill", (w + 0.16, 0.05, 0.16), (x, y - 0.025, z + 0.06), c.mat(sill), parent)
    if curtain == "gardine":
        for s in (-1, 1):
            c.box(f"{name}_curtain_{s}", (w * 0.22, h * 0.9, 0.02), (x + s * w * 0.36, cy, z - GLASS_INSET + 0.022),
                  c.mat("gardine"), parent)
        c.box(f"{name}_valance", (w, h * 0.12, 0.02), (x, y + h * 0.9, z - GLASS_INSET + 0.024), c.mat("gardine"), parent)
    elif curtain == "rollo":
        c.box(f"{name}_blind", (w - 2 * t, h * 0.45, 0.02), (x, y + h - t - h * 0.225, z - GLASS_INSET + 0.022),
              c.mat("gardine"), parent)
    if shutters:
        for s in (-1, 1):
            sh = c.box(f"{name}_shutter_{s}", (w * 0.5, h, 0.04), (x + s * (w * 0.75 + 0.03), cy, z + 0.03),
                       c.mat(shutters), parent)
            for r in range(5):  # Lamellen
                c.box(f"{name}_slat_{s}_{r}", (w * 0.42, 0.03, 0.02), (x + s * (w * 0.75 + 0.03), y + h * (0.15 + r * 0.17), z + 0.055),
                      c.mat(shutters), parent, rot=(-20, 0, 0))
    if flower_box:
        c.box(f"{name}_flowerbox", (w * 0.9, 0.18, 0.2), (x, y + 0.03, z + 0.18), c.mat("holz_dunkel"), parent, origin="bottom")
        for k in range(5):
            c.sphere(f"{name}_flower_{k}", 0.07, (x - w * 0.36 + k * w * 0.18, y + 0.25, z + 0.18),
                     c.mat(flower_box if k % 2 else "baumkrone"), parent, segments=6, rings=4)
    if night is not None:
        lit = c.box(f"{name}_lit", (w - 2 * t, h - 2 * t, 0.01), (x, cy, z - GLASS_INSET + 0.012), c.mat_glow("window"), parent)
        to_night(lit, night)


def door(name, pos, parent, w=1.0, h=2.1, color="holz_dunkel", frame="haus_weiss", knob=1, glass=True,
         letterbox=True, step=True, canopy=None, number=None, bell_names=None):
    """Haustür: Zarge, Blatt mit Füllungen, Klinke (chrom), Briefschlitz, kleines Glasfeld, Stufe,
    optional Vordach (Farbname), Hausnummer (Text) und Klingel mit Namensschildern (Liste)."""
    x, y, z = pos
    d, fr = c.mat(color), c.mat(frame)
    c.box(f"{name}_leaf", (w, h, 0.06), (x, y, z - 0.05), d, parent, origin="bottom")
    for k, (sx, sy, px, py) in enumerate(((w + 0.24, 0.12, x, y + h), (0.12, h + 0.12, x - w / 2 - 0.06, y),
                                          (0.12, h + 0.12, x + w / 2 + 0.06, y))):
        c.box(f"{name}_frame_{k}", (sx, sy, 0.12), (px, py, z - 0.03), fr, parent, origin="bottom")
    rows = ((0.18, 0.75), (1.05, 0.55)) if glass else ((0.18, 0.75), (1.05, 0.8))
    for k, (py, ph) in enumerate(rows):
        c.box(f"{name}_panel_{k}", (w * 0.62, ph, 0.025), (x, y + py, z - 0.015), d, parent, origin="bottom", bevel=0.012, bevel_segments=2)
    if glass:
        gy = y + h - 0.42
        c.box(f"{name}_glass", (w * 0.55, 0.28, 0.02), (x, gy, z - 0.015), c.mat("glas"), parent)
        shine(f"{name}_glass", w * 0.5, 0.24, (x, gy, z - 0.004), parent)
    kx = x + knob * (w / 2 - 0.1)
    c.box(f"{name}_escutcheon", (0.05, 0.22, 0.015), (kx, y + 0.95, z - 0.012), c.mat("chrom"), parent, origin="bottom")
    c.cylinder(f"{name}_knob_neck", 0.012, 0.05, (kx, y + 1.08, z + 0.01), c.mat("chrom"), parent, axis="z", segments=8)
    c.box(f"{name}_knob", (0.14, 0.025, 0.025), (kx - knob * 0.06, y + 1.08, z + 0.04), c.mat("chrom"), parent)
    c.cylinder(f"{name}_lock", 0.015, 0.02, (kx, y + 0.98, z - 0.002), c.mat("gold"), parent, axis="z", segments=8)
    if letterbox:
        c.box(f"{name}_letterbox", (0.3, 0.06, 0.02), (x, y + 0.85, z - 0.012), c.mat("chrom"), parent)
        c.box(f"{name}_letterbox_slot", (0.26, 0.015, 0.01), (x, y + 0.85, z), c.mat("plastik_schwarz"), parent)
    if step:
        c.box(f"{name}_step", (w + 0.6, 0.16, 0.45), (x, y - 0.16, z + 0.22), c.mat("bordstein"), parent, origin="bottom")
    if canopy:
        c.box(f"{name}_canopy", (w + 0.8, 0.08, 0.8), (x, y + h + 0.3, z + 0.38), c.mat(canopy), parent, rot=(8, 0, 0))
        for s in (-1, 1):
            c.box(f"{name}_canopy_brace_{s}", (0.05, 0.3, 0.5), (x + s * (w / 2 + 0.3), y + h + 0.1, z + 0.22), c.mat(canopy), parent, rot=(-35, 0, 0))
    if number:
        text_mesh(f"{name}_number", number, 0.18, (x - knob * (w / 2 + 0.45), y + h + 0.1, z + 0.005), c.mat("plastik_schwarz"), parent)
    if bell_names:
        bx = x + knob * (w / 2 + 0.3)
        c.box(f"{name}_bell_plate", (0.12, 0.06 + 0.06 * len(bell_names), 0.02), (bx, y + 1.25, z + 0.01), c.mat("chrom"), parent)
        for k in range(len(bell_names)):
            by = y + 1.25 + (k - (len(bell_names) - 1) / 2) * 0.06
            c.cylinder(f"{name}_bell_{k}", 0.012, 0.012, (bx + 0.03, by, z + 0.022), c.mat("kerze"), parent, axis="z", segments=8)
            c.box(f"{name}_bell_tag_{k}", (0.06, 0.025, 0.005), (bx - 0.02, by, z + 0.022), c.mat("papier"), parent)


def wall_lamp(name, pos, parent, night, color="plastik_schwarz"):
    """Außenlampe an der Wand (Blick +Z) mit `<name>_glow` unter night; gibt den Anker für das Spiel-Licht zurück."""
    x, y, z = pos
    c.box(f"{name}_plate", (0.12, 0.18, 0.03), (x, y, z + 0.015), c.mat(color), parent)
    c.box(f"{name}_arm", (0.04, 0.04, 0.12), (x, y + 0.05, z + 0.07), c.mat(color), parent)
    c.cylinder(f"{name}_shade", 0.09, 0.08, (x, y + 0.1, z + 0.15), c.mat(color), parent, segments=12, radius_top=0.05)
    c.cylinder(f"{name}_bulb", 0.07, 0.1, (x, y + 0.02, z + 0.15), c.mat("glas"), parent, segments=12)
    glow = c.cylinder(f"{name}_glow", 0.075, 0.11, (x, y + 0.02, z + 0.15), c.mat_glow("window"), parent, segments=12)
    to_night(glow, night)
    return c.empty(f"anchor_{name}_light", (x, y - 0.05, z + 0.3), parent)


def gable_roof(name, w, d, eave_y, rise, parent, material, overhang=0.4, fascia="haus_weiss", thickness=0.12):
    """Satteldach, First entlang X, Traufen vorn (+Z) und hinten. Mit Stirnbrett. Gibt das Dach zurück."""
    w2, d2 = w / 2 + overhang, d / 2 + overhang
    top, t = eave_y + rise, thickness
    v = [(-w2, eave_y, d2), (w2, eave_y, d2), (w2, top, 0), (-w2, top, 0), (-w2, eave_y, -d2), (w2, eave_y, -d2),
         (-w2, eave_y + t, d2), (w2, eave_y + t, d2), (w2, top + t, 0), (-w2, top + t, 0), (-w2, eave_y + t, -d2), (w2, eave_y + t, -d2)]
    f = [(6, 7, 8, 9), (9, 8, 11, 10), (1, 0, 3, 2), (2, 3, 4, 5), (0, 1, 7, 6), (5, 4, 10, 11),
         (0, 6, 9, 3), (3, 9, 10, 4), (1, 2, 8, 7), (2, 5, 11, 8)]
    roof = c.mesh_from_pydata(f"{name}_roof", v, f, c.mat(material), parent)
    # Giebelwände (Dreiecke unter dem Dach) in Hausfarbe liefert der Aufrufer; hier Stirnbretter
    for s in (-1, 1):
        L = math.hypot(d2, rise) + 0.1
        ang = math.degrees(math.atan2(rise, d2))
        for side in (-1, 1):
            c.box(f"{name}_fascia_{s}_{side}", (0.05, 0.16, L), (s * (w2 + 0.02), eave_y + rise / 2 + 0.02, side * d2 / 2),
                  c.mat(fascia), parent, rot=(side * ang, 0, 0))
    return roof


def gable_wall(name, d, eave_y, rise, x, parent, material):
    """Giebeldreieck in Hausfarbe an der Seitenwand bei x (Dach aus gable_roof, First entlang X)."""
    v = [(x, eave_y, d / 2), (x, eave_y, -d / 2), (x, eave_y + rise, 0)]
    return c.mesh_from_pydata(f"{name}_gable", v, [(0, 1, 2)], c.mat(material), parent)


def gutter(name, x0, x1, y, z, parent, downpipe_x=None, material="blech_grau"):
    """Regenrinne entlang X auf Höhe y vor z, optional Fallrohr bei downpipe_x bis zum Boden mit Knick."""
    c.cylinder(f"{name}_gutter", 0.06, x1 - x0, ((x0 + x1) / 2, y, z + 0.06), c.mat(material), parent, axis="x", segments=10)
    if downpipe_x is not None:
        c.tube(f"{name}_downpipe", [(downpipe_x, y, z + 0.06), (downpipe_x, y - 0.25, z + 0.02), (downpipe_x, 0.3, z + 0.02),
                                    (downpipe_x, 0.08, z + 0.2)], 0.04, material=c.mat(material), parent_obj=parent, segments=8)
        for k in range(1, int(y // 1.2) + 1):
            c.box(f"{name}_clip_{k}", (0.1, 0.03, 0.04), (downpipe_x, y - k * 1.2, z + 0.01), c.mat(material), parent)


def chimney(name, pos, parent, h=1.4):
    x, y, z = pos
    c.box(f"{name}", (0.55, h, 0.55), (x, y, z), c.mat("ziegel"), parent, origin="bottom")
    c.box(f"{name}_cap", (0.65, 0.08, 0.65), (x, y + h, z), c.mat("bordstein"), parent, origin="bottom")


def mailbox(name, pos, parent, color="rot", post=True):
    x, y, z = pos
    if post:
        c.box(f"{name}_post", (0.08, 1.0, 0.08), (x, y, z), c.mat("holz_dunkel"), parent, origin="bottom")
        y += 1.0
    c.box(f"{name}_box", (0.34, 0.26, 0.42), (x, y, z), c.mat(color), parent, origin="bottom", bevel=0.05, bevel_segments=2)
    c.box(f"{name}_flap", (0.22, 0.02, 0.01), (x, y + 0.18, z + 0.215), c.mat("plastik_schwarz"), parent)
    c.box(f"{name}_flag", (0.02, 0.16, 0.08), (x + 0.18, y + 0.2, z + 0.05), c.mat("gold"), parent)


def picket_fence(name, x0, x1, z, parent, h=0.9, color="haus_weiss", rnd=None, gap=0.18):
    """Lattenzaun entlang X (schief, wenn rnd gegeben). Eine Mesh-Gruppe, merge macht daraus wenige Objekte."""
    n = max(2, int((x1 - x0) / gap))
    for p in range(n + 1):
        px = x0 + (x1 - x0) * p / n
        tilt = (rnd.uniform(-1.5, 1.5), 0, rnd.uniform(-3, 3)) if rnd else (0, 0, 0)
        c.box(f"{name}_picket_{p}", (0.08, h, 0.03), (px, 0, z), c.mat(color), parent, origin="bottom", rot=tilt)
        c.mesh_from_pydata(f"{name}_tip_{p}", [(px - 0.04, h, z + 0.016), (px + 0.04, h, z + 0.016), (px, h + 0.07, z + 0.016),
                                                (px - 0.04, h, z - 0.016), (px + 0.04, h, z - 0.016), (px, h + 0.07, z - 0.016)],
                           [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], c.mat(color), parent)
    for k, ry in enumerate((0.25, h - 0.2)):
        c.box(f"{name}_rail_{k}", (x1 - x0, 0.06, 0.03), ((x0 + x1) / 2, ry, z - 0.03), c.mat(color), parent)


def tree(name, pos, parent, scale=1.0, kind="round", rnd=None):
    """Baum: 'round' (drei Kugelkronen) oder 'cone' (Tanne aus drei Kegeln)."""
    x, y, z = pos
    t = c.empty(name, (x, y, z), parent)
    jitter = (lambda a: rnd.uniform(-a, a)) if rnd else (lambda a: 0)
    c.cylinder(f"{name}_trunk", 0.18 * scale, 2.4 * scale, (0, 1.2 * scale, 0), c.mat("holz_dunkel"), t, segments=8,
               rot=(jitter(1.5), 0, jitter(3)), radius_top=0.12 * scale)
    if kind == "cone":
        for k in range(3):
            c.cylinder(f"{name}_crown_{k}", (1.4 - 0.35 * k) * scale, 1.6 * scale, (0, (1.6 + 1.0 * k) * scale, 0),
                       c.mat("rasen_dunkel" if k % 2 else "baumkrone"), t, segments=10, radius_top=0.05, origin="bottom")
    else:
        for k in range(3):
            c.sphere(f"{name}_crown_{k}", (1.1 + 0.3 * k) * scale, (jitter(0.6) * scale, (2.8 + 0.7 * k) * scale, jitter(0.6) * scale),
                     c.mat("baumkrone" if k % 2 == 0 else "rasen_dunkel"), t, segments=10, rings=7)
    return t


def merge_by_material(group, name, keep=("_glow", "anchor_", "_lit")):
    """Fügt alle Mesh-Nachfahren von `group` zu je einem Objekt pro Material zusammen (weniger Draw-Calls).
    Objekte mit Namensteilen aus `keep` (Leuchtteile, die das Spiel schaltet) und Kinder anderer Gruppen
    unter `lights_night` bleiben einzeln. Ergebnisse hängen direkt unter `group`."""
    meshes = [o for o in group.children_recursive if o.type == "MESH" and not any(k in o.name for k in keep)]
    # Erst alle direkt unter `group` hängen (Weltlage bleibt), sonst springen Kinder anderer Material-Gruppen beim Join.
    bpy.context.view_layer.update()
    worlds = {o: o.matrix_world.copy() for o in meshes}
    for o, world in worlds.items():
        o.parent = group
        o.matrix_parent_inverse.identity()
        o.matrix_world = world
    by_mat = {}
    for o in meshes:
        key = o.data.materials[0].name if o.data.materials else "none"
        by_mat.setdefault(key, []).append(o)
    out = []
    for key, objs in by_mat.items():
        merged = c.join(f"{name}_{key.removeprefix('mat_')}", objs) if len(objs) > 1 else objs[0]
        if merged.parent is not group:
            bpy.context.view_layer.update()
            world = merged.matrix_world.copy()
            merged.parent = group
            merged.matrix_parent_inverse.identity()
            merged.matrix_world = world
        out.append(merged)
    # leere Zwischen-Empties ohne Kinder entfernen (außer Ankern)
    for o in list(group.children_recursive):
        if o.type == "EMPTY" and not o.children and not o.name.startswith("anchor_") and "lights_night" not in o.name:
            bpy.data.objects.remove(o)
    return out
