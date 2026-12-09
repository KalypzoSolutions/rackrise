import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import math
import random
import bmesh
import bpy
from mathutils import Matrix
import town as t

# MODELLE.md 28 (Überarbeitung D-026, Grafik Regel 8/10/11): Comic-Vorstadt vor der Garage.
# Pivot = Mitte Garagen-Fußboden (wie garage_room), Tor bei z = +3, Einfahrt (aus garage_room) bis z = +6.
# Frei bleiben: Einfahrt/Bürgersteig x −3…+3 und das eigene Haus (Modell 32) x −12,5…−3, z −5…+6.
# Gruppen: `house_<n>` (grob) mit `house_<n>_details` (Kleinteile, Spiel blendet ab 25 m aus), `street`, `props`,
# `plants`, `backdrop` (je Material ein Mesh) und `lights_night` (alles, was nachts leuchtet).
rnd = random.Random(7)
SIDEWALK = (6.0, 8.0)       # Bürgersteig vor der Garage
ROAD = (8.2, 15.2)          # Fahrbahn
FAR_WALK = (15.4, 17.4)     # Bürgersteig gegenüber
HOUSE_Z = 25.0              # Hausmitte gegenüber
X_L, X_R = -36.0, 36.0      # hier beginnt links die Kurve, rechts die Kreuzung
LAWN, WALK_Y, ROAD_Y = -0.06, 0.08, 0.02   # Oberkanten; Rasen 6 cm unter der Einfahrt (sonst flackert es)
ARC = (X_L, ROAD[1] + 6.0)  # Mittelpunkt der Kurve
ROOT = NIGHT = None
rr = rnd.uniform


# --- eigene Helfer -----------------------------------------------------------
def face(parent, name, pos=(0, 0, 0), ry=0.0, rx=0.0, rz=0.0):
    """Gedrehtes Empty: lokales +Z zeigt nach der Drehung um Y in Blickrichtung der Fassade/des Dings."""
    return c.place(c.empty(name, parent=parent), pos, (rx, ry, rz))


def slab(name, x0, z0, x1, z1, y0, y1, mat, parent):
    return c.box(name, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, y0, (z0 + z1) / 2), c.mat(mat), parent, origin="bottom")


def sheet(name, polys, mat, parent, up=(0, 1, 0), away=None):
    """Viele flache Vielecke als ein Mesh (Fugen, Markierungen, Laub, Lichtflecken). Normale zeigt nach `up`
    bzw. von Punkt `away` weg – einzelne Flächen richtet recalc_face_normals nicht verlässlich aus."""
    bm = bmesh.new()
    for poly in polys:
        f = bm.faces.new([bm.verts.new(c.G(*p)) for p in poly])
        f.normal_update()
        ref = c.G(*up) if away is None else f.calc_center_median() - c.G(*away)
        if f.normal.dot(ref) < 0:
            f.normal_flip()
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return c.place(o, (0, 0, 0), (0, 0, 0), parent)


def rect(x0, z0, x1, z1, y):
    return [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)]


def blob(name, r, pos, mat, parent, scale=(1, 1, 1), sub=2):
    """Kugel mit wenig Dreiecken (Ikosaeder): Büsche, Blüten, Köpfe."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    bmesh.ops.transform(bm, matrix=Matrix.Diagonal((*c.scale_g(*scale), 1)), verts=bm.verts)
    return c.place(c._obj_from_bm(name, bm, mat, smooth=True), pos, (0, 0, 0), parent)


def label(name, text, size, pos, mat, parent, rot=(0, 0, 0)):
    """Flache Schrift, Blick +Z, pos = Mitte. Wie town.text_mesh, aber grob aufgelöst und ohne Tiefe (Dreiecke sparen)."""
    cu = bpy.data.curves.new(name, "FONT")
    cu.body, cu.size, cu.resolution_u = text, size, 2
    cu.align_x, cu.align_y = "CENTER", "CENTER"
    tmp = bpy.data.objects.new(name + "_tmp", cu)
    bpy.context.scene.collection.objects.link(tmp)
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp)
    bpy.data.curves.remove(cu)
    me.transform(Matrix.Rotation(math.radians(90), 4, "X"))  # Text liegt in Blender-XY -> aufrichten
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return c.place(o, pos, rot, parent)


def arc(name, r0, r1, y0, y1, mat, parent, n=10):
    """Viertelring der Kurve links: von der Straße (Richtung −X) nach hinten (+Z) abbiegend."""
    v, f = [], []
    for i in range(n + 1):
        a = math.radians(90 * i / n)
        for r in (r0, r1):
            for y in (y0, y1):
                v.append((ARC[0] - r * math.sin(a), y, ARC[1] - r * math.cos(a)))
    for i in range(n):
        b, nb = i * 4, i * 4 + 4
        f += [(b + 1, b + 3, nb + 3, nb + 1), (b, nb, nb + 2, b + 2), (b, b + 1, nb + 1, nb), (b + 2, nb + 2, nb + 3, b + 3)]
    f += [(0, 2, 3, 1), (n * 4, n * 4 + 1, n * 4 + 3, n * 4 + 2)]
    return c.mesh_from_pydata(name, v, f, c.mat(mat), parent)


def group(name):
    return c.empty(name, (0, 0, 0), ROOT)


def ground_y(x, z):
    """Höhe des Bodens an (x, z) auf dem geraden Stück; None = Bordstein/Fahrbahn (dort kein Laub)."""
    if SIDEWALK[0] <= z <= SIDEWALK[1] or FAR_WALK[0] <= z <= FAR_WALK[1]:
        return WALK_Y
    return None if SIDEWALK[1] < z < FAR_WALK[0] else LAWN


def reserved(x, z):
    """Einfahrt/Bürgersteig vor dem Tor und Grundstück des eigenen Hauses (Modell 32)."""
    return (-3.3 < x < 3.3 and 2.8 < z < 8.2) or (-12.4 < x < -2.9 and z < 6.0)


# --- Bausteine für Häuser ------------------------------------------------------
def new_house(i, x, z, facing, yaw=1.0, lean=0.6):
    """Haus-Empty (Front = lokal +Z), Detail-Empty und je ein leicht gekipptes Empty für Rohbau und Fassadenteile."""
    r = random.Random(260 + i)   # fester Seed je Haus: Gardinen, Rollos, Licht
    h = face(ROOT, f"house_{i}", (x, LAWN, z), facing + r.uniform(-yaw, yaw))
    det = c.empty(f"house_{i}_details", (0, 0, 0), h)
    tz = r.uniform(-lean, lean)
    return h, det, face(h, f"house_{i}_body", rz=tz), face(det, f"house_{i}_fac", rz=tz), r


def under_roof(rise, span, overhang=0.4):
    """So weit muss die Wand über die Traufe hinaus, damit unter town.gable_roof kein Spalt bleibt."""
    return rise * overhang / (span / 2 + overhang) + 0.04


def shell(i, w, d, hh, color, body, x=0.0, z=0.0, tag="", sockel="ziegel", top=0.0):
    c.box(f"house_{i}_walls{tag}", (w, hh + 0.3 + top, d), (x, -0.3, z), c.mat(color), body, origin="bottom", bevel=0.05)
    c.box(f"house_{i}_sockel{tag}", (w + 0.08, 0.75, d + 0.08), (x, -0.3, z), c.mat(sockel), body, origin="bottom")


def sides(i, fac, w, d):
    """Fassaden-Empties: vorn, rechts (+X), links (−X); z = 0 ist jeweils die Wandfläche."""
    return (face(fac, f"house_{i}_front", (0, 0, d / 2)), face(fac, f"house_{i}_right", (w / 2, 0, 0), 90),
            face(fac, f"house_{i}_left", (-w / 2, 0, 0), -90))


def roll(r):
    """Fensterschmuck würfeln (Regel 8: kein Detail doppelt in gleicher Lage)."""
    return dict(curtain=r.choice(("gardine", "rollo", "gardine", None)), bars=r.choice(((1, 1), (2, 1), (2, 2), (1, 2), (3, 2))),
                flower_box=r.choice((None, None, None, "rot", "kaese", "haus_rosa")), lit=r.random() < 0.6)


def win(name, w, h, x, y, par, r, zw=0.0, patch=True, **over):
    """Fenster über town.window auf der Wandfläche z = zw von `par`. Rückgabe: leuchtet es nachts?"""
    o = roll(r)
    o.update(over)
    lit = o.pop("lit")
    z = zw + 0.05  # Rahmen steht 7 cm vor, Glas liegt auf der Wand
    t.window(name, w, h, (x, y, z), par, night=NIGHT if lit else None, **o)
    if lit:
        if patch:  # Lichtfleck am Boden davor (Grafik Regel 11: aufgemalt, kein Licht)
            p = sheet(f"{name}_patch", [[(x - w / 2, 0.012, zw + 0.5), (x + w / 2, 0.012, zw + 0.5),
                                         (x + w * 0.85, 0.012, zw + 2.6), (x - w * 0.85, 0.012, zw + 2.6)]], PATCH(), par)
            t.to_night(p, NIGHT)
            bpy.context.view_layer.update()
            p.data.transform(p.matrix_world)   # flach auf den Rasen legen, auch wenn die Fassade schief steht
            p.matrix_world = Matrix.Identity(4)
            for v in p.data.vertices:
                v.co.z = LAWN + 0.015
    return lit


def PATCH():
    # gedämpftes Leuchtmaterial für die Lichtflecken; das Spiel kann es halbtransparent machen
    return c._flat_material("mat_glow_patch", "#B9B36A", emission=0.5)


def front_door(i, x, par, color, number, zw=0.0, knob=1, canopy=None, bells=("",), tag="", anchor=True, **kw):
    """Haustür (town.door) mit Lampe, Anker `anchor_porch_light_<i>` und Hausnummernschild."""
    t.door(f"house_{i}_door{tag}", (x, 0.16, zw + 0.08), par, color=color, knob=knob, canopy=canopy, bell_names=list(bells), **kw)
    lx = x - knob * 0.95
    a = t.wall_lamp(f"porch_light_{i}{tag}", (lx, 2.0, zw), par, NIGHT)
    if anchor:
        a.name = f"anchor_porch_light_{i}"
    else:
        bpy.data.objects.remove(a)
    c.box(f"house_{i}_number_plate{tag}", (0.3, 0.22, 0.015), (lx, 1.5, zw + 0.008), c.mat("papier"), par)
    label(f"house_{i}_number{tag}", number, 0.15, (lx, 1.5, zw + 0.018), c.mat("plastik_schwarz"), par)


def gable(name, d, eave, rise, x, parent, mat, overhang=0.4, th=0.25):
    """Giebelwand unter town.gable_roof bei x (geschlossener Körper, folgt der Dachunterseite ohne Spalt)."""
    s = 1 if x > 0 else -1
    yk = eave + rise * overhang / (d / 2 + overhang)   # Dachunterseite über der Wandkante
    ya = eave + rise + 0.02
    v = []
    for xa in (x - s * th, x):
        v += [(xa, eave - 0.05, d / 2), (xa, yk, d / 2), (xa, ya, 0), (xa, yk, -d / 2), (xa, eave - 0.05, -d / 2)]
    f = [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)] + [(k, (k + 1) % 5, (k + 1) % 5 + 5, k + 5) for k in range(5)]
    return c.mesh_from_pydata(name, v, f, c.mat(mat), parent)


def downpipe(name, x, y, z_gutter, z_wall, parent, s=1):
    """Fallrohr: von der Rinne zurück an die Wand und hinunter (town.gutter ließe es frei vor der Wand hängen)."""
    zw = z_wall + s * 0.06
    c.tube(name, [(x, y, z_gutter), (x, y - 0.15, z_gutter), (x, y - 0.55, zw), (x, y - 0.8, zw), (x, 1.0, zw), (x, 0.35, zw), (x, 0.06, zw + s * 0.16)], 0.04,
           material=c.mat("blech_grau"), parent_obj=parent, segments=4)
    for k in range(1, int((y - 0.6) // 1.3) + 1):
        c.box(f"{name}_clip_{k}", (0.12, 0.03, 0.09), (x, k * 1.3, zw - s * 0.01), c.mat("blech_grau"), parent)


def bin_box(name, pos, parent, ry=0, color="holz_hell"):
    """Mülltonnen-Box: Holzkasten mit zwei Lattentüren und Deckel."""
    e = face(parent, name, pos, ry)
    c.box(f"{name}_body", (1.5, 1.15, 0.8), (0, 0, 0), c.mat("holz_dunkel"), e, origin="bottom")
    for s in (-1, 1):
        c.box(f"{name}_door_{s}", (0.68, 0.95, 0.03), (s * 0.36, 0.08, 0.41), c.mat(color), e, origin="bottom")
        for k in range(4):
            c.box(f"{name}_slat_{s}_{k}", (0.6, 0.03, 0.008), (s * 0.36, 0.25 + k * 0.22, 0.429), c.mat("holz_dunkel"), e)
        c.box(f"{name}_knob_{s}", (0.03, 0.1, 0.02), (s * 0.07, 0.6, 0.435), c.mat("chrom"), e)
    c.box(f"{name}_lid", (1.6, 0.06, 0.9), (0, 1.15, 0.02), c.mat("dach_grau"), e, origin="bottom", rot=(4, 0, 0))


def wheelie_bin(name, pos, parent, lid="kabel_blau", ry=0):
    e = face(parent, name, pos, ry, rz=rr(-2, 2))
    c.box(f"{name}_body", (0.5, 0.9, 0.55), (0, 0.07, 0), c.mat("dach_grau"), e, origin="bottom", bevel=0.04, bevel_segments=2)
    c.box(f"{name}_lid", (0.54, 0.07, 0.62), (0, 0.97, 0.01), c.mat(lid), e, origin="bottom", rot=(-3, 0, 0))
    c.box(f"{name}_handle", (0.4, 0.03, 0.04), (0, 0.98, -0.31), c.mat(lid), e)
    for s in (-1, 1):
        c.cylinder(f"{name}_wheel_{s}", 0.09, 0.05, (s * 0.22, 0.09, -0.24), c.mat("plastik_schwarz"), e, axis="x", segments=6)


def flowerbed(name, x, z, w, d, parent, r, y=0.0, n=None):
    c.box(f"{name}_soil", (w, 0.1, d), (x, y - 0.02, z), c.mat("kaffee"), parent, origin="bottom", bevel=0.03, bevel_segments=2)
    for k in range(n or int(w * d * 9) + 3):
        px, pz = x + r.uniform(-w / 2 + 0.1, w / 2 - 0.1), z + r.uniform(-d / 2 + 0.1, d / 2 - 0.1)
        hgt = r.uniform(0.14, 0.3)
        blob(f"{name}_leaf_{k}", 0.1, (px, y + 0.1, pz), c.mat("baumkrone"), parent, scale=(1, hgt / 0.12, 1), sub=1)
        blob(f"{name}_bloom_{k}", 0.065, (px + r.uniform(-0.03, 0.03), y + 0.1 + hgt, pz), c.mat(r.choice(("rot", "kaese", "haus_rosa", "papier", "hoodie"))),
             parent, sub=1)


def gnome(name, pos, parent, ry=0, s=1.0, coat="kabel_blau"):
    """Gartenzwerg: Kittel, Kopf, Bart, rote Zipfelmütze."""
    e = face(parent, name, pos, ry)
    c.cylinder(f"{name}_body", 0.1 * s, 0.22 * s, (0, 0, 0), c.mat(coat), e, segments=6, radius_top=0.06 * s, origin="bottom")
    blob(f"{name}_head", 0.07 * s, (0, 0.27 * s, 0), c.mat("haut"), e)
    c.cylinder(f"{name}_beard", 0.055 * s, 0.12 * s, (0, 0.2 * s, 0.045 * s), c.mat("papier"), e, segments=5, radius_top=0.005, rot=(165, 0, 0))
    c.cylinder(f"{name}_hat", 0.075 * s, 0.2 * s, (0, 0.31 * s, 0), c.mat("rot"), e, segments=6, radius_top=0.005, origin="bottom", rot=(-8, 0, 0))


def finish(i, h, det):
    """Glas und Anker bleiben am Haus (auch in der Ferne sichtbar), dann je Gruppe und Material ein Mesh."""
    for o in list(det.children_recursive):
        if o.name.startswith("anchor_") or (o.type == "MESH" and o.name.endswith("_glass")):
            t.to_night(o, h)
    t.merge_by_material(det, f"house_{i}_details")
    det.parent = None   # sonst nimmt das Zusammenfassen des Rohbaus die Details mit
    t.merge_by_material(h, f"house_{i}")
    c.parent(det, h)


# --- die fünf Häuser (Grafik Regel 8) ------------------------------------------------
def house_bungalow(i, x, z):
    """(a) Bungalow: Flachdach, Solarzellen, Holzverkleidung am Eingang, Panoramafenster."""
    w, d, hh = 11.0, 7.0, 3.0
    h, det, body, fac, r = new_house(i, x, z, 180)
    shell(i, w, d, hh, "haus_weiss", body, sockel="bordstein")
    c.box(f"house_{i}_roof", (w + 1.0, 0.26, d + 1.0), (0, hh, 0), c.mat("haus_weiss"), body, origin="bottom")
    c.box(f"house_{i}_roof_top", (w + 0.7, 0.06, d + 0.7), (0, hh + 0.26, 0), c.mat("dach_grau"), body, origin="bottom")
    c.box(f"house_{i}_cladding", (3.4, hh - 0.45, 0.05), (1.7, 0.45, d / 2 + 0.02), c.mat("holz_hell"), body, origin="bottom")
    front, right, left = sides(i, fac, w, d)
    for k in range(1, 9):  # Bretterfugen
        c.box(f"house_{i}_board_{k}", (0.02, hh - 0.5, 0.006), (0.0 + k * 0.378, hh / 2 + 0.2, 0.048), c.mat("holz_dunkel"), front)
    front_door(i, 1.2, front, "tor_gruen", "7", zw=0.045, knob=-1, bells=("",))
    win(f"house_{i}_w0", 3.0, 1.6, -3.2, 0.7, front, r, bars=(3, 1), curtain="gardine", flower_box=None, lit=True)
    win(f"house_{i}_w1", 0.6, 0.6, -0.75, 1.75, front, r, bars=(1, 1), curtain="rollo", flower_box=None, patch=False)
    win(f"house_{i}_w2", 1.3, 1.1, 4.4, 1.1, front, r)
    win(f"house_{i}_w3", 1.2, 1.1, 1.2, 1.1, right, r)
    win(f"house_{i}_w4", 1.2, 1.1, -1.0, 1.1, left, r)
    # Solarzellen in zwei Reihen, zur Straße geneigt
    for row, pz in enumerate((1.9, 0.2)):
        for k in range(4):
            p = face(det, f"house_{i}_solar_{row}_{k}", (-3.6 + k * 1.62, hh + 0.66, pz), rx=24)
            c.box(f"house_{i}_solar_{row}_{k}_frame", (1.56, 0.03, 1.02), (0, -0.03, 0), c.mat("chrom"), p)
            c.box(f"house_{i}_solar_{row}_{k}_cell", (1.5, 0.04, 0.96), (0, 0, 0), c.mat("fenster"), p)
            for q in (-1, 0, 1):
                c.box(f"house_{i}_solar_{row}_{k}_line_{q}", (0.012, 0.006, 0.94), (q * 0.375, 0.022, 0), c.mat("blech_grau"), p)
            c.box(f"house_{i}_solar_{row}_{k}_leg", (0.05, 0.42, 0.05), (0, -0.23, -0.4), c.mat("blech_grau"), p, rot=(-24, 0, 0))
    t.chimney(f"house_{i}_chimney", (-4.2, hh + 0.3, -2.0), body, h=0.9)
    c.cylinder(f"house_{i}_dish", 0.42, 0.06, (4.9, hh + 0.95, 2.9), c.mat("haus_weiss"), det, rot=(62, 25, 0), segments=8)
    c.cylinder(f"house_{i}_dish_pole", 0.03, 0.7, (4.9, hh + 0.6, 2.75), c.mat("blech_grau"), det, segments=4)
    t.gutter(f"house_{i}", -w / 2 - 0.5, w / 2 + 0.5, hh + 0.1, d / 2 + 0.5, fac)
    downpipe(f"house_{i}_downpipe", -5.3, hh + 0.1, d / 2 + 0.56, d / 2, fac)
    # Vorgarten: Mäuerchen, Weg, Beet, Kugelbüsche
    gz = HOUSE_Z - FAR_WALK[1]   # lokales z der Gehwegkante
    slab(f"house_{i}_path", 0.5, d / 2, 1.9, gz + 0.3, 0, 0.05, "gehweg", det)
    for k, (x0, x1) in enumerate(((-6.4, 0.3), (2.1, 6.9))):
        slab(f"house_{i}_wall_{k}", x0, gz - 0.45, x1, gz - 0.2, -0.05, 0.42, "bordstein", det)
        slab(f"house_{i}_wall_cap_{k}", x0 - 0.03, gz - 0.48, x1 + 0.03, gz - 0.17, 0.42, 0.48, "gehweg", det)
    t.mailbox(f"house_{i}_mailbox", (2.3, 0.48, gz - 0.33), det, color="kabel_blau", post=False)
    flowerbed(f"house_{i}_bed", -3.2, d / 2 + 0.55, 3.4, 0.7, det, r)
    for k, (bx, bz, br) in enumerate(((-5.4, 5.6, 0.55), (-1.2, 6.3, 0.4), (4.6, 5.9, 0.6), (3.4, 6.5, 0.35))):
        blob(f"house_{i}_ball_{k}", br, (bx, br * 0.8, bz), c.mat("baumkrone" if k % 2 else "rasen_dunkel"), det)
    bin_box(f"house_{i}_binbox", (5.9, 0, d / 2 + 0.5), det, color="spanplatte")
    finish(i, h, det)


def dormer(name, x, zf, yb, par, coarse, color, roof, r):
    """Gaube: Kasten aus dem Dach, eigenes Satteldächlein, Fenster vorn."""
    c.box(f"{name}_walls", (1.3, 1.3, 1.6), (x, yb, zf - 0.8), c.mat(color), coarse, origin="bottom")
    y0, y1, z0, z1 = yb + 1.3, yb + 1.85, zf - 2.0, zf + 0.15
    v = [(x - 0.85, y0 - 0.1, z1), (x + 0.85, y0 - 0.1, z1), (x, y1, z1), (x - 0.85, y0 - 0.1, z0), (x + 0.85, y0 - 0.1, z0), (x, y1, z0)]
    c.mesh_from_pydata(f"{name}_roof", v, [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], c.mat(roof), coarse)
    return win(f"{name}_w", 0.85, 0.85, x, yb + 0.25, par, r, zw=zf, patch=False, flower_box=None)


def house_tall(i, x, z):
    """(b) Hohes Spitzdachhaus: zwei Gauben, Erker, Fensterläden."""
    w, d, hh, rise = 7.0, 7.0, 5.6, 4.0
    h, det, body, fac, r = new_house(i, x, z, 180)
    shell(i, w, d, hh, "haus_blau", body, top=under_roof(rise, d))
    t.gable_roof(f"house_{i}", w, d, hh, rise, body, "dach_grau")
    for s in (-1, 1):
        gable(f"house_{i}_gable_{s}", d, hh, rise, s * w / 2, body, "haus_blau")
    front, right, left = sides(i, fac, w, d)
    # Erker links der Tür
    ex = -1.7
    shell(i, 2.3, 0.75, 2.75, "haus_blau", body, x=ex, z=d / 2 + 0.375, tag="_bay")
    c.box(f"house_{i}_bay_roof", (2.6, 0.1, 1.05), (ex, 2.95, d / 2 + 0.42), c.mat("dach_grau"), body, rot=(22, 0, 0))
    win(f"house_{i}_w0", 1.7, 1.5, ex, 0.85, front, r, zw=0.75, bars=(3, 2), curtain="gardine", lit=True, flower_box=None)
    front_door(i, 1.7, front, "rot", "9", knob=1, canopy="dach_grau", bells=("", ""))
    for k, wx in enumerate((-1.7, 1.7)):
        win(f"house_{i}_w{1 + k}", 1.05, 1.4, wx, 3.5, front, r, shutters="holz_dunkel", flower_box=None, patch=False)
        dormer(f"house_{i}_dormer_{k}", wx, 2.3, 7.0, fac, body, "haus_blau", "dach_grau", r)
    win(f"house_{i}_w3", 1.1, 1.3, 0.8, 1.0, right, r)
    win(f"house_{i}_w4", 0.9, 1.2, 0.0, 6.4, right, r, patch=False, flower_box=None)
    win(f"house_{i}_w5", 1.1, 1.3, -0.5, 3.4, left, r, patch=False)
    win(f"house_{i}_w6", 0.9, 1.2, 0.0, 6.4, left, r, patch=False, flower_box=None)
    t.chimney(f"house_{i}_chimney", (2.0, 7.6, -1.2), body, h=2.4)
    t.gutter(f"house_{i}", -w / 2 - 0.4, w / 2 + 0.4, hh - 0.02, d / 2 + 0.4, fac)
    downpipe(f"house_{i}_downpipe", 3.25, hh - 0.02, d / 2 + 0.46, d / 2, fac)
    # Vorgarten: schiefer weißer Lattenzaun, Weg, Beete, Briefkasten
    gz = HOUSE_Z - FAR_WALK[1]
    slab(f"house_{i}_path", 1.1, d / 2, 2.3, gz + 0.3, 0, 0.05, "gehweg", det)
    t.picket_fence(f"house_{i}_fence_a", -4.8, 0.9, gz - 0.3, det, rnd=r, gap=0.24)
    t.picket_fence(f"house_{i}_fence_b", 2.5, 4.8, gz - 0.3, det, rnd=r, gap=0.24)
    t.mailbox(f"house_{i}_mailbox", (2.75, 0, gz - 0.65), det, color="rot")
    flowerbed(f"house_{i}_bed_a", -1.7, d / 2 + 1.25, 2.2, 0.6, det, r)
    flowerbed(f"house_{i}_bed_b", 3.4, d / 2 + 0.45, 1.4, 0.6, det, r)
    bin_box(f"house_{i}_binbox", (-4.4, 0, 1.5), det, ry=-90, color="haus_blau")
    wheelie_bin(f"house_{i}_bin", (3.9, 0, gz - 0.9), det, lid="kaese", ry=12)
    finish(i, h, det)


def house_kalle(i, x, z):
    """(c) Kalles Haus: Giebel zur Straße, Antennenwald, Kabel quer über den Vorgarten, Homelab im Keller."""
    w, d, hh, rise = 8.0, 7.0, 5.0, 3.0
    h, det, body, fac, r = new_house(i, x, z, 180, lean=0.9)
    shell(i, w, d, hh, "haus_rosa", body, top=under_roof(rise, w))
    turned = face(body, f"house_{i}_turned", ry=90)       # First läuft nach vorn
    t.gable_roof(f"house_{i}", d, w, hh, rise, turned, "dach_rot")
    for s in (-1, 1):
        gable(f"house_{i}_gable_{s}", w, hh, rise, s * d / 2, turned, "haus_rosa")
    front, right, left = sides(i, fac, w, d)
    dx = -1.6
    front_door(i, dx, front, "kabel_blau", "11", knob=1, bells=("",))
    c.box(f"house_{i}_name_plate", (0.5, 0.16, 0.02), (dx + 1.0, 1.72, 0.01), c.mat("gold"), front)   # Klingelschild „K. Kabel“
    label(f"house_{i}_name", "K. Kabel", 0.085, (dx + 1.0, 1.72, 0.022), c.mat("plastik_schwarz"), front)
    win(f"house_{i}_w0", 1.5, 1.2, 2.0, 1.0, front, r, lit=True)
    win(f"house_{i}_w1", 1.1, 1.2, -2.0, 3.3, front, r, patch=False)
    win(f"house_{i}_w2", 1.1, 1.2, 2.0, 3.3, front, r, patch=False, curtain="rollo")
    win(f"house_{i}_w3", 0.8, 0.9, 0.0, 5.7, front, r, patch=False, flower_box=None, curtain=None, bars=(2, 2), lit=True)
    win(f"house_{i}_w4", 1.1, 1.2, -0.6, 1.0, right, r)
    win(f"house_{i}_w5", 1.1, 1.2, 0.8, 3.3, left, r, patch=False)
    # Kellerfenster mit Homelab: Rack-Schatten, LEDs (aus) und nachts `kalle_leds_<n>` unter lights_night
    kx = 2.0
    win(f"house_{i}_cellar", 1.0, 0.36, kx, 0.06, front, r, zw=0.04, bars=(1, 1), curtain=None, flower_box=None, lit=False, sill=None)
    c.box(f"house_{i}_cellar_rack", (0.62, 0.24, 0.006), (kx, 0.24, 0.064), c.mat("plastik_schwarz"), front)
    for n in range(5):
        lp = (kx - 0.24 + n * 0.12, 0.2 + (n % 2) * 0.09, 0.069)
        c.box(f"house_{i}_cellar_led_{n}", (0.06, 0.035, 0.004), lp, c.mat_led("power"), front)
        t.to_night(c.box(f"kalle_leds_{n}", (0.07, 0.045, 0.004), (lp[0], lp[1], lp[2] + 0.004), c.mat_glow("gruen"), front), NIGHT)
    c.tube(f"house_{i}_cellar_cable", [(3.3, hh - 0.3, 0.05), (3.25, 2.6, 0.06), (3.1, 0.6, 0.06), (2.55, 0.3, 0.08)], 0.025,
           material=c.mat("kabel_blau"), parent_obj=front, segments=4)
    # Antennenwald auf dem First (lokal entlang Z)
    top = hh + rise + 0.1
    A, B = c.mat("blech_grau"), c.mat("chrom")
    c.cylinder(f"house_{i}_mast_0", 0.035, 2.6, (0, top + 1.3, 2.3), A, det, segments=4, rot=(0, 0, 3))
    for k, ay in enumerate((2.3, 1.5)):  # zwei Yagi-Antennen übereinander, verschieden gerichtet
        y = face(det, f"house_{i}_yagi_{k}", (-0.07, top + ay, 2.3), ry=(-25, 70)[k])
        c.box(f"house_{i}_yagi_{k}_boom", (1.5, 0.03, 0.03), (0, 0, 0), B, y)
        for e in range(6):
            c.box(f"house_{i}_yagi_{k}_el_{e}", (0.02, 0.02, 0.9 - e * 0.1), (-0.65 + e * 0.26, 0.02, 0), B, y)
    c.cylinder(f"house_{i}_mast_1", 0.03, 1.2, (0, top + 0.6, 0.7), A, det, segments=4)
    c.cylinder(f"house_{i}_dish", 0.5, 0.07, (0.1, top + 1.0, 0.85), c.mat("haus_weiss"), det, rot=(60, -30, 0), segments=8)
    c.cylinder(f"house_{i}_dish_lnb", 0.04, 0.5, (0.25, top + 1.25, 1.1), A, det, rot=(60, -30, 0), segments=4)
    c.cylinder(f"house_{i}_whip", 0.015, 3.6, (0, top + 1.8, -0.9), B, det, segments=4, rot=(0, 0, -5))
    for k in range(3):
        c.cylinder(f"house_{i}_whip_radial_{k}", 0.01, 0.9, (0, top + 0.5, -0.9), B, det, segments=4, rot=(70, k * 120, 0))
    c.cylinder(f"house_{i}_mast_3", 0.03, 1.7, (0, top + 0.85, -2.4), A, det, segments=4, rot=(0, 0, -2))
    for k in range(3):  # Sektor-Antennen wie am Funkmast
        c.box(f"house_{i}_panel_{k}", (0.14, 0.6, 0.06), (0.12 * math.sin(k * 2.1), top + 1.4, -2.4 + 0.12 * math.cos(k * 2.1)), c.mat("haus_weiss"),
              det, rot=(0, k * 120, 0))
    c.cylinder(f"house_{i}_helix", 0.16, 0.06, (0, top + 2.0, 0.7), B, det, segments=6)
    t.chimney(f"house_{i}_chimney", (2.3, 6.2, -1.6), body, h=1.9)
    c.box(f"house_{i}_wifi", (0.3, 0.07, 0.2), (2.3, 8.18, -1.6), c.mat("plastik_schwarz"), det, origin="bottom")   # Router auf dem Schornstein
    for k in (-1, 0, 1):
        c.cylinder(f"house_{i}_wifi_ant_{k}", 0.012, 0.32, (2.3 + k * 0.11, 8.4, -1.68), c.mat("plastik_schwarz"), det, segments=4, rot=(0, 0, -k * 18))
    # Kabel quer über den Vorgarten: vom Antennenmast zum Holzmast am Zaun, hängt durch
    gz = HOUSE_Z - FAR_WALK[1]
    px, pz = -3.4, gz - 0.6
    c.cylinder(f"house_{i}_pole", 0.07, 3.6, (px, 1.8, pz), c.mat("holz_dunkel"), det, segments=5, rot=(2, 0, -4))
    c.box(f"house_{i}_pole_box", (0.26, 0.34, 0.14), (px + 0.06, 1.5, pz + 0.1), c.mat("blech_grau"), det)
    c.tube(f"house_{i}_garden_cable", [(0, top + 0.3, 2.3), (-0.9, 6.0, 4.0), (-2.3, 3.9, 5.8), (px + 0.2, 3.5, pz)], 0.03,
           material=c.mat("kaese"), parent_obj=det, segments=4, smooth_steps=4)
    c.tube(f"house_{i}_garden_cable_b", [(px + 0.2, 3.5, pz), (px + 0.16, 2.6, pz + 0.07), (px + 0.1, 1.68, pz + 0.1)], 0.025,
           material=c.mat("kaese"), parent_obj=det, segments=4)
    # Regenrinnen an beiden Traufen (seitlich)
    t.gutter(f"house_{i}_a", -d / 2 - 0.4, d / 2 + 0.4, hh - 0.02, w / 2 + 0.4, face(fac, f"house_{i}_gut_a", ry=90))
    t.gutter(f"house_{i}_b", -d / 2 - 0.4, d / 2 + 0.4, hh - 0.02, w / 2 + 0.4, face(fac, f"house_{i}_gut_b", ry=-90))
    downpipe(f"house_{i}_downpipe", 3.2, hh - 0.02, w / 2 + 0.46, w / 2, face(fac, f"house_{i}_pipe_a", ry=90))
    # Vorgarten: alter Zaun, Weg, Elektroschrott neben der Tonnenbox, hohes Gras
    slab(f"house_{i}_path", dx - 0.6, d / 2, dx + 0.6, gz + 0.3, 0, 0.05, "gehweg", det)
    t.picket_fence(f"house_{i}_fence_a", -5.4, dx - 0.8, gz - 0.3, det, color="spanplatte", rnd=r, gap=0.26, h=1.0)
    t.picket_fence(f"house_{i}_fence_b", dx + 0.8, 5.4, gz - 0.3, det, color="spanplatte", rnd=r, gap=0.26, h=1.0)
    t.mailbox(f"house_{i}_mailbox", (dx + 1.1, 0, gz - 0.65), det, color="kaese")
    bin_box(f"house_{i}_binbox", (4.6, 0, d / 2 + 0.5), det, color="spanplatte")
    c.box(f"house_{i}_junk_tower", (0.22, 0.46, 0.48), (3.4, 0, d / 2 + 0.9), c.mat("plastik_beige"), det, origin="bottom", rot=(0, 20, 0))
    c.box(f"house_{i}_junk_crt", (0.44, 0.38, 0.42), (3.45, 0.46, d / 2 + 0.9), c.mat("plastik_beige"), det, origin="bottom", rot=(0, 35, 6))
    c.box(f"house_{i}_junk_crt_screen", (0.34, 0.27, 0.02), (3.57, 0.66, d / 2 + 1.07), c.mat("fenster"), det, rot=(0, 35, 6))
    c.cylinder(f"house_{i}_drum", 0.3, 0.05, (0.6, 0.3, 5.4), c.mat("holz_hell"), det, axis="x", segments=8)   # Kabeltrommel
    c.cylinder(f"house_{i}_drum_b", 0.3, 0.05, (1.0, 0.3, 5.4), c.mat("holz_hell"), det, axis="x", segments=8)
    c.cylinder(f"house_{i}_drum_cable", 0.22, 0.36, (0.8, 0.3, 5.4), c.mat("regal_orange"), det, axis="x", segments=8)
    for k in range(9):  # ungemähte Grasbüschel
        c.cylinder(f"house_{i}_tuft_{k}", 0.12, r.uniform(0.3, 0.55), (r.uniform(-5, 5), 0, r.uniform(d / 2 + 0.5, gz - 0.6)), c.mat("rasen_dunkel"), det,
                   segments=3, radius_top=0.01, origin="bottom", rot=(r.uniform(-8, 8), 0, r.uniform(-8, 8)))
    finish(i, h, det)


def caravan(name, pos, parent, ry=0):
    """Wohnwagen (erfunden): runder Kasten, Zierstreifen, Fenster, Deichsel mit Stützrad."""
    e = face(parent, name, pos, ry)
    c.box(f"{name}_body", (2.1, 1.9, 3.8), (0, 0.42, 0), c.mat("haus_weiss"), e, origin="bottom", bevel=0.3, bevel_segments=3)
    c.box(f"{name}_stripe", (2.12, 0.2, 3.3), (0, 1.0, 0), c.mat("lack_gelb"), e, origin="bottom")
    c.box(f"{name}_stripe_b", (2.115, 0.06, 3.3), (0, 0.88, 0), c.mat("kabel_blau"), e, origin="bottom")
    c.box(f"{name}_rear_glass", (1.3, 0.6, 0.03), (0, 1.75, 1.9), c.mat("glas"), e)
    c.box(f"{name}_rear_frame", (1.4, 0.7, 0.02), (0, 1.75, 1.89), c.mat("dach_grau"), e)
    t.shine(f"{name}_rear", 1.2, 0.5, (0, 1.75, 1.92), e)
    for s in (-1, 1):
        sf = face(e, f"{name}_side_{s}", (s * 1.05, 0, 0), ry=s * 90)
        c.box(f"{name}_glass_{s}", (1.0, 0.55, 0.03), (s * 0.7, 1.75, 0.0), c.mat("glas"), sf)
        t.shine(f"{name}_side_{s}", 0.9, 0.45, (s * 0.7, 1.75, 0.02), sf)
        c.cylinder(f"{name}_wheel_{s}", 0.33, 0.2, (s * 0.98, 0.33, 0.2), c.mat("plastik_schwarz"), e, axis="x", segments=8)
        c.cylinder(f"{name}_hub_{s}", 0.15, 0.22, (s * 0.98, 0.33, 0.2), c.mat("chrom"), e, axis="x", segments=6)
        c.tube(f"{name}_drawbar_{s}", [(s * 0.6, 0.5, -1.85), (0, 0.5, -2.9)], 0.04, material=c.mat("dach_grau"), parent_obj=e, segments=4)
    c.box(f"{name}_door", (0.02, 1.5, 0.6), (1.055, 0.55, -1.0), c.mat("gardine"), e, origin="bottom")
    c.box(f"{name}_door_handle", (0.03, 0.04, 0.1), (1.07, 1.3, -0.78), c.mat("chrom"), e)
    c.box(f"{name}_vent", (0.5, 0.1, 0.5), (0, 2.3, 0.3), c.mat("gardine"), e, origin="bottom")
    c.box(f"{name}_gasbox", (0.9, 0.55, 0.4), (0, 0.5, -2.1), c.mat("haus_weiss"), e, origin="bottom", bevel=0.08, bevel_segments=2)
    c.cylinder(f"{name}_jockey", 0.03, 0.5, (0, 0.27, -2.85), c.mat("chrom"), e, segments=4)
    c.cylinder(f"{name}_jockey_wheel", 0.1, 0.06, (0, 0.1, -2.85), c.mat("plastik_schwarz"), e, axis="x", segments=6)


def house_semi(i, x, z):
    """(e) Doppelhaus: zwei verschieden gestrichene Hälften, eigene Garage (zurückgesetzt), Wohnwagen in der Einfahrt."""
    w, d, hh, rise = 12.0, 7.5, 5.2, 2.6
    h, det, body, fac, r = new_house(i, x, z, 180, lean=0.4)
    shell(i, w / 2, d, hh, "haus_weiss", body, x=w / 4, tag="_a", top=under_roof(rise, d))
    shell(i, w / 2, d, hh, "tor_gruen", body, x=-w / 4, tag="_b", top=under_roof(rise, d))
    t.gable_roof(f"house_{i}", w, d, hh, rise, body, "dach_rot")
    gable(f"house_{i}_gable_a", d, hh, rise, w / 2, body, "haus_weiss")
    gable(f"house_{i}_gable_b", d, hh, rise, -w / 2, body, "tor_gruen")
    front, right, left = sides(i, fac, w, d)
    front_door(i, -1.1, front, "holz_dunkel", "13b", knob=1, canopy="dach_rot", bells=("",))
    front_door(i, 1.1, front, "kabel_blau", "13a", knob=-1, canopy="dach_grau", bells=("",), tag="_a", anchor=False)
    k = 0
    for s in (-1, 1):   # Hälften gespiegelt, Schmuck je Fenster gewürfelt
        for (wx, wy, ww, wh) in ((4.0, 0.95, 1.5, 1.3), (4.2, 3.3, 1.1, 1.2), (1.5, 3.3, 1.1, 1.2)):
            win(f"house_{i}_w{k}", ww, wh, s * wx, wy, front, r, patch=wy < 2)
            k += 1
        t.chimney(f"house_{i}_chimney_{s}", (s * 2.6, 6.9, -1.0), body, h=1.3)
    win(f"house_{i}_w6", 1.1, 1.2, 0.5, 3.3, right, r, patch=False)
    win(f"house_{i}_w7", 1.0, 1.1, 0.0, 1.1, right, r)
    t.gutter(f"house_{i}", -w / 2 - 0.4, w / 2 + 0.4, hh - 0.02, d / 2 + 0.4, fac)
    downpipe(f"house_{i}_downpipe", 0.0, hh - 0.02, d / 2 + 0.46, d / 2, fac)   # gemeinsames Fallrohr auf der Trennfuge
    # Garage an der grünen Hälfte, 2,5 m zurückgesetzt
    gx, gf = -w / 2 - 1.8, d / 2 - 2.5
    shell(i, 3.6, 6.0, 2.7, "tor_gruen", body, x=gx, z=gf - 3.0, tag="_garage")
    c.box(f"house_{i}_garage_roof", (3.9, 0.16, 6.3), (gx, 2.7, gf - 3.0), c.mat("dach_grau"), body, origin="bottom")
    c.box(f"house_{i}_garage_door", (2.7, 2.2, 0.06), (gx, 0.02, gf + 0.03), c.mat("haus_weiss"), body, origin="bottom")
    for q in range(1, 5):
        c.box(f"house_{i}_garage_groove_{q}", (2.6, 0.025, 0.008), (gx, 0.02 + q * 0.44, gf + 0.062), c.mat("bordstein"), det)
    c.box(f"house_{i}_garage_handle", (0.22, 0.04, 0.03), (gx, 0.95, gf + 0.075), c.mat("chrom"), det, rot=(0, 0, 4))
    c.box(f"house_{i}_garage_lintel", (2.95, 0.14, 0.1), (gx, 2.22, gf + 0.03), c.mat("haus_weiss"), det, origin="bottom")
    # Einfahrt mit Pflasterfugen und Wohnwagen
    gz = HOUSE_Z - FAR_WALK[1]
    slab(f"house_{i}_drive", gx - 1.7, gf, gx + 1.7, gz + 0.3, 0, 0.05, "bordstein", det)
    sheet(f"house_{i}_drive_joints", [rect(gx - 1.7, gf + q * 0.9 - 0.015, gx + 1.7, gf + q * 0.9 + 0.015, 0.056) for q in range(1, 7)],
          c.mat("gehweg"), det)
    caravan(f"house_{i}_caravan", (gx + 0.1, 0.05, gf + 3.9), det, ry=4)
    # Vorgarten: ein Weg mit Trennzaun, links Kugelhecke, rechts Lattenzaun
    slab(f"house_{i}_path", -1.75, d / 2, 1.75, gz + 0.3, 0, 0.05, "gehweg", det)
    t.picket_fence(f"house_{i}_divider", -1.6, 1.9, 0.0, face(det, f"house_{i}_divider_e", (0, 0, d / 2 + 2.4), ry=90), h=0.7, gap=0.3, color="holz_dunkel")
    for q in range(5):
        blob(f"house_{i}_hedge_{q}", 0.48, (2.3 + q * 0.85, 0.36, gz - 0.45), c.mat("baumkrone" if q % 2 else "rasen_dunkel"), det, scale=(1.05, 1, 0.9))
    t.picket_fence(f"house_{i}_fence_b", -5.9, -1.95, gz - 0.3, det, rnd=r, gap=0.24)
    t.mailbox(f"house_{i}_mailbox_a", (2.05, 0, gz - 0.6), det, color="tor_gruen")
    t.mailbox(f"house_{i}_mailbox_b", (-2.05, 0, gz - 0.65), det, color="rot")
    bin_box(f"house_{i}_binbox", (4.9, 0, d / 2 + 0.5), det, color="haus_weiss")
    wheelie_bin(f"house_{i}_bin_b", (-5.4, 0, d / 2 + 0.45), det, lid="kaffee", ry=-8)
    wheelie_bin(f"house_{i}_bin_c", (-4.8, 0, d / 2 + 0.5), det, lid="kabel_blau", ry=5)
    flowerbed(f"house_{i}_bed_a", 4.0, d / 2 + 1.7, 1.8, 0.7, det, r)
    flowerbed(f"house_{i}_bed_b", -3.9, d / 2 + 2.0, 1.2, 1.2, det, r)
    finish(i, h, det)


def trampoline(name, pos, parent):
    e = face(parent, name, pos)
    c.torus(f"{name}_pad", 1.12, 0.09, (0, 0.78, 0), c.mat("kabel_blau"), e, major_seg=12, minor_seg=3)
    c.cylinder(f"{name}_mat", 1.08, 0.03, (0, 0.76, 0), c.mat("plastik_schwarz"), e, segments=12)
    for k in range(6):
        a = k * math.pi / 3
        px, pz = 1.14 * math.cos(a), 1.14 * math.sin(a)
        c.cylinder(f"{name}_leg_{k}", 0.03, 0.78, (px, 0.39, pz), c.mat("chrom"), e, segments=4)
        c.cylinder(f"{name}_pole_{k}", 0.045, 1.7, (px, 1.65, pz), c.mat("kabel_blau"), e, segments=4)
    c.torus(f"{name}_top", 1.14, 0.025, (0, 2.5, 0), c.mat("chrom"), e, major_seg=12, minor_seg=3)
    for s in (-1, 1):   # kleine Leiter
        c.tube(f"{name}_ladder_{s}", [(s * 0.2, 0.0, 1.42), (s * 0.2, 0.78, 1.2)], 0.02, material=c.mat("chrom"), parent_obj=e, segments=4)
    for k in range(3):
        c.box(f"{name}_step_{k}", (0.4, 0.03, 0.06), (0, 0.2 + k * 0.22, 1.25 + (2 - k) * 0.06), c.mat("chrom"), e)


def house_neat(i, x, z):
    """(d) Penibles Haus (rechts neben der Garage, Front zum Garagenfenster): nichts ist schief.
    Zwerge nach Größe sortiert, Hecke im rechten Winkel, Trampolin, ein Zwerg auf dem Vordach (durchs Fenster sichtbar)."""
    w, d, hh, rise = 7.0, 7.0, 5.0, 2.6
    h, det, body, fac, r = new_house(i, x, z, 270, yaw=0, lean=0)
    shell(i, w, d, hh, "haus_gelb", body, top=under_roof(rise, d))
    t.gable_roof(f"house_{i}", w, d, hh, rise, body, "dach_grau")
    for s in (-1, 1):
        gable(f"house_{i}_gable_{s}", d, hh, rise, s * w / 2, body, "haus_gelb")
    front, right, left = sides(i, fac, w, d)
    dx = 0.4   # liegt genau gegenüber dem Garagenfenster (z = −0,6)
    front_door(i, dx, front, "haus_weiss", "44", knob=1, canopy="dach_grau", bells=("",))
    gnome(f"house_{i}_gnome_roof", (dx, 2.62, 0.5), front, s=1.5)
    same = dict(curtain="gardine", bars=(2, 2))   # alle Gardinen gleich, nur Licht und Blumen gewürfelt
    for k, (wx, wy) in enumerate(((-2.2, 1.0), (2.5, 1.0), (-2.2, 3.3), (0.4, 3.3), (2.5, 3.3))):
        win(f"house_{i}_w{k}", 1.2, 1.2, wx, wy, front, r, patch=wy < 2, flower_box="rot", **same)
    gnome(f"house_{i}_gnome_sill", (2.5, 3.33, 0.3), front, s=1.2, coat="tor_gruen")
    for k, (wx, wy) in enumerate(((-1.6, 1.0), (1.6, 1.0), (-1.6, 3.3), (1.6, 3.3))):   # Seite zur Straße
        win(f"house_{i}_w{5 + k}", 1.2, 1.2, wx, wy, right, r, patch=wy < 2, flower_box="rot" if wy < 2 else None, **same)
    win(f"house_{i}_w9", 0.7, 0.7, 0, 6.0, right, r, patch=False, flower_box=None, curtain=None, bars=(2, 2), lit=False)
    t.chimney(f"house_{i}_chimney", (-1.8, 6.2, -1.2), body, h=1.6)
    t.gutter(f"house_{i}", -w / 2 - 0.4, w / 2 + 0.4, hh - 0.02, d / 2 + 0.4, fac)
    downpipe(f"house_{i}_downpipe", -3.25, hh - 0.02, d / 2 + 0.46, d / 2, fac)
    # Garten. Lokal: +X = zur Straße (Welt +Z), +Z = zur Garage (Welt −X). Gehwegkante lokal x = 7, Nachbarzaun lokal z = 6,5.
    sx, fz = SIDEWALK[0] - z, x - 7.5
    slab(f"house_{i}_path_a", dx - 0.6, d / 2, dx + 0.6, d / 2 + 2.4, 0, 0.05, "gehweg", det)
    slab(f"house_{i}_path_b", dx - 0.6, d / 2 + 1.3, sx + 0.1, d / 2 + 2.4, 0, 0.05, "gehweg", det)
    t.picket_fence(f"house_{i}_fence", -4.2, sx - 0.2, fz, det, h=1.0, gap=0.2)          # Nachbarzaun zur Garage, kerzengerade
    hedge = c.mat("rasen_dunkel")
    c.box(f"house_{i}_hedge_a", (0.5, 0.95, 10.6), (sx - 0.35, 0, -0.8), hedge, det, origin="bottom", bevel=0.04, bevel_segments=2)  # entlang Gehweg
    c.box(f"house_{i}_hedge_b", (2.2, 0.5, 0.4), (-2.2, 0, d / 2 + 0.6), hedge, det, origin="bottom", bevel=0.04, bevel_segments=2)
    c.box(f"house_{i}_hedge_c", (2.0, 0.5, 0.4), (2.5, 0, d / 2 + 0.6), hedge, det, origin="bottom", bevel=0.04, bevel_segments=2)
    for q in range(3):  # Buchsbaum-Würfel in einer Reihe
        c.box(f"house_{i}_topiary_{q}", (0.5, 0.5, 0.5), (4.3, 0, -2.6 + q * 1.3), hedge, det, origin="bottom")
    for q in range(6):  # Zwerge der Größe nach, in Reih und Glied am Weg
        gnome(f"house_{i}_gnome_{q}", (1.6 + q * 0.55, 0, d / 2 + 1.05), det, ry=0, s=0.9 + q * 0.14, coat=("kabel_blau", "tor_gruen", "hoodie")[q % 3])
    gnome(f"house_{i}_gnome_door", (dx - 1.05, 0, d / 2 + 0.3), det, s=1.3)
    t.mailbox(f"house_{i}_mailbox", (sx - 0.35, 0, d / 2 + 2.7), det, color="papier")
    bin_box(f"house_{i}_binbox", (4.3, 0, 2.6), det, ry=90, color="haus_gelb")
    trampoline(f"house_{i}_trampoline", (5.15, 0, -1.3), det)
    flowerbed(f"house_{i}_bed", -2.2, d / 2 + 1.5, 2.0, 0.5, det, r, n=0)
    for q in range(7):  # Tulpen in exakter Reihe
        blob(f"house_{i}_tulip_{q}", 0.07, (-3.0 + q * 0.27, 0.3, d / 2 + 1.5), c.mat("rot" if q % 2 else "kaese"), det, sub=1)
        c.cylinder(f"house_{i}_tulip_stem_{q}", 0.015, 0.25, (-3.0 + q * 0.27, 0.17, d / 2 + 1.5), c.mat("baumkrone"), det, segments=3)
    finish(i, h, det)


# --- Straße ---------------------------------------------------------------------------
def build_ground():
    g = group("street")
    c.box("lawn", (130, 0.1, 120), (0, LAWN - 0.1, 20), c.mat("rasen"), g, origin="bottom")
    # gerades Stück
    slab("road", X_L, ROAD[0], X_R, ROAD[1], -0.08, ROAD_Y, "asphalt", g)
    slab("sidewalk_near", X_L, SIDEWALK[0], X_R - 0.2, SIDEWALK[1], -0.04, WALK_Y, "gehweg", g)
    slab("sidewalk_far", X_L, FAR_WALK[0], X_R - 0.2, FAR_WALK[1], -0.04, WALK_Y, "gehweg", g)
    # Bordsteine, an Einfahrten abgesenkt (Garage; gegenüber Doppelhaus-Garage)
    for name, z0, lows in (("curb_near", SIDEWALK[1], [(-3.4, 3.4)]), ("curb_far", ROAD[1], [(23.4, 27.4)])):
        xs = X_L
        for k, (a, b) in enumerate(lows + [(X_R, X_R)]):
            slab(f"{name}_{k}", xs, z0, a, z0 + 0.2, -0.05, 0.11, "bordstein", g)
            if b > a:
                slab(f"{name}_low_{k}", a, z0, b, z0 + 0.2, -0.05, ROAD_Y + 0.025, "bordstein", g)
                near = name == "curb_near"
                zs = (z0, z0 - 0.5) if near else (z0 + 0.2, z0 + 0.7)   # Rampe vom Gehweg zum abgesenkten Stein
                sheet(f"{name}_ramp_{k}", [[(a, ROAD_Y + 0.026, zs[0]), (b, ROAD_Y + 0.026, zs[0]), (b - 0.3, WALK_Y + 0.004, zs[1]), (a + 0.3, WALK_Y + 0.004, zs[1])]],
                      c.mat("bordstein"), g)
            xs = b
    # Kurve links: Fahrbahn und Gehwege biegen nach hinten ab und verschwinden hinter dem Hügel
    arc("road_curve", 6.0, 13.0, -0.08, ROAD_Y, "asphalt", g)
    arc("sidewalk_far_curve", 4.0, 5.8, -0.04, WALK_Y, "gehweg", g)
    arc("curb_far_curve", 5.8, 6.0, -0.05, 0.11, "bordstein", g)
    arc("curb_near_curve", 13.0, 13.2, -0.05, 0.11, "bordstein", g)
    arc("sidewalk_near_curve", 13.2, 15.2, -0.04, WALK_Y, "gehweg", g)
    cx, cz = ARC
    slab("road_left", cx - 13, cz, cx - 6, 64, -0.08, ROAD_Y, "asphalt", g)
    slab("sidewalk_left_in", cx - 5.8, cz, cx - 4, 64, -0.04, WALK_Y, "gehweg", g)
    slab("sidewalk_left_out", cx - 15.2, cz, cx - 13.2, 64, -0.04, WALK_Y, "gehweg", g)
    slab("curb_left_in", cx - 6, cz, cx - 5.8, 64, -0.05, 0.11, "bordstein", g)
    slab("curb_left_out", cx - 13.2, cz, cx - 13, 64, -0.05, 0.11, "bordstein", g)
    # Kreuzung rechts: Querstraße, die Hauptstraße endet als T
    slab("road_cross", X_R, -34, X_R + 7, 72, -0.08, ROAD_Y - 0.002, "asphalt", g)
    slab("sidewalk_cross_east", X_R + 7.2, -34, X_R + 9.2, 72, -0.04, WALK_Y, "gehweg", g)
    slab("curb_cross_east", X_R + 7, -34, X_R + 7.2, 72, -0.05, 0.11, "bordstein", g)
    for k, (z0, z1) in enumerate(((-34, SIDEWALK[1]), (FAR_WALK[0], 72))):
        slab(f"sidewalk_cross_west_{k}", X_R - 2.2, z0, X_R - 0.2, z1, -0.04, WALK_Y - 0.002, "gehweg", g)
        slab(f"curb_cross_west_{k}", X_R - 0.2, z0, X_R, z1 + (0.2 if k == 0 else 0) - (0.2 if k else 0), -0.05, 0.11, "bordstein", g)
    # Markierungen: Mittelstreifen (gerade, Kurve, Querstraße), Zebrastreifen, Haltelinie
    mid, y = (ROAD[0] + ROAD[1]) / 2, ROAD_Y + 0.008
    marks = [rect(x - 1.0, mid - 0.075, x + 1.0, mid + 0.075, y) for x in [X_L + 1.6 + k * 3.2 for k in range(22)] if not -9.6 < x < -2.4]
    marks += [rect(-9 + k * 0.9 - 0.25, ROAD[0] + 0.2, -9 + k * 0.9 + 0.25, ROAD[1] - 0.2, y) for k in range(7)]
    for k in range(5):
        a0, a1 = math.radians(8 + k * 18), math.radians(17 + k * 18)
        marks.append([(cx - rad * math.sin(a), y, cz - rad * math.cos(a)) for rad, a in ((9.42, a0), (9.58, a0), (9.58, a1), (9.42, a1))])
    marks += [rect(cx - 9.58, cz + 1.5 + k * 3.2, cx - 9.42, cz + 3.5 + k * 3.2, y) for k in range(13)]
    marks += [rect(X_R + 3.42, -32 + k * 3.2, X_R + 3.58, -30 + k * 3.2, y) for k in range(32)]
    marks.append(rect(X_R - 0.9, mid + 0.2, X_R - 0.5, ROAD[1] - 0.2, y))
    sheet("road_marks", marks, c.mat("markierung"), g)
    # Gehwegfugen (Platten als Linien) auf beiden Seiten
    jy, joints = WALK_Y + 0.008, []
    for z0, z1 in (SIDEWALK, FAR_WALK):
        joints.append(rect(X_L, (z0 + z1) / 2 - 0.012, X_R - 0.2, (z0 + z1) / 2 + 0.012, jy))
        joints += [rect(x - 0.012, z0, x + 0.012, z1, jy) for x in range(int(X_L) + 1, int(X_R))]
    sheet("sidewalk_joints", joints, c.mat("bordstein"), g)
    # Pflaster neben der Einfahrt für die eigenen Tonnen
    slab("bin_pad", 3.45, 3.3, 5.0, 4.3, LAWN - 0.02, LAWN + 0.03, "gehweg", g)
    # Gullys an beiden Bordsteinen, Schachtdeckel
    slots = []
    for k, (gx, gz) in enumerate([(x, ROAD[0] + 0.24) for x in (-29, -15, -5.5, 6.5, 19, 31)] + [(x, ROAD[1] - 0.24) for x in (-24, -11, 1.5, 14, 29)]):
        c.box(f"gully_{k}", (0.56, 0.03, 0.42), (gx, ROAD_Y - 0.012, gz), c.mat("dach_grau"), g, origin="bottom")
        slots += [rect(gx - 0.22 + q * 0.1, gz - 0.16, gx - 0.16 + q * 0.1, gz + 0.16, ROAD_Y + 0.024) for q in range(5)]
    for k, (mx, mz) in enumerate(((3.5, mid - 1.6), (-18, mid + 1.7), (22, mid - 0.4))):
        c.cylinder(f"manhole_{k}", 0.4, 0.03, (mx, ROAD_Y, mz), c.mat("dach_grau"), g, segments=10)
        c.cylinder(f"manhole_{k}_lid", 0.32, 0.036, (mx, ROAD_Y, mz), c.mat("plastik_schwarz"), g, segments=10)
        slots += [rect(mx - 0.2, mz - 0.03 + q * 0.14, mx + 0.2, mz + 0.03 + q * 0.14, ROAD_Y + 0.024) for q in (-1, 1)]
    sheet("gully_slots", slots, c.mat("plastik_schwarz"), g)
    sheet("manhole_marks", [s for s in slots[-6:]], c.mat("dach_grau"), g).location.z += 0.002
    return g


def lamp_post(i, x, z, ry, props):
    """Laterne; Arm zeigt lokal +Z. Nachts: `_glow`, Lichtkegel `_cone`, Anker für das Spiel-Licht."""
    p = face(props, f"lamp_post_{i}", (x, WALK_Y, z), ry, rz=rr(-1.2, 1.2))
    P = c.mat("plastik_schwarz")
    c.cylinder(f"lamp_post_{i}_base", 0.13, 0.6, (0, 0.3, 0), P, p, segments=6, radius_top=0.08)
    c.cylinder(f"lamp_post_{i}_pole", 0.06, 4.3, (0, 2.15, 0), P, p, segments=6)
    c.tube(f"lamp_post_{i}_arm", [(0, 4.25, 0), (0, 4.5, 0.35), (0, 4.42, 0.95)], 0.04, material=P, parent_obj=p, segments=4)
    c.cylinder(f"lamp_post_{i}_head", 0.27, 0.2, (0, 4.32, 0.95), P, p, segments=8, radius_top=0.1)
    c.cylinder(f"lamp_post_{i}_ring", 0.28, 0.04, (0, 4.21, 0.95), c.mat("chrom"), p, segments=8)
    c.cylinder(f"lamp_post_{i}_bulb", 0.2, 0.06, (0, 4.17, 0.95), c.mat("kerze"), p, segments=8)
    t.to_night(c.cylinder(f"lamp_post_{i}_glow", 0.21, 0.07, (0, 4.165, 0.95), c.mat_glow("window"), p, segments=8), NIGHT)
    n, quads = 12, []
    for k in range(n):   # schmaler Kegel ohne Deckel, bis auf die Fahrbahn
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        quads.append([(r_ * math.cos(a), y_, 0.95 + r_ * math.sin(a)) for r_, y_, a in ((0.2, 4.13, a0), (0.2, 4.13, a1), (1.1, -0.05, a1), (1.1, -0.05, a0))])
    t.to_night(sheet(f"lamp_post_{i}_cone", quads, c.mat_glow("window"), p, away=(0, 2, 0.95)), NIGHT)
    t.to_night(c.empty(f"anchor_lamp_light_{i}", (0, 3.95, 0.95), p), ROOT)


def car(name, x, z, ry, lack, parent, roofbox=False):
    """Erfundenes Comic-Auto: Lack und Glas glänzen (Regel 10), Glanzstreifen auf Front- und Seitenscheiben."""
    k = face(parent, name, (x, ROAD_Y, z), ry)
    L, B = c.mat(lack), c.mat("plastik_schwarz")
    c.box(f"{name}_body", (1.8, 0.62, 4.1), (0, 0.28, 0), L, k, origin="bottom", bevel=0.16, bevel_segments=3)
    b0, by, bz0, bz1 = 0.84, 0.86, -1.5, 0.85
    t0, ty, tz0, tz1 = 0.68, 1.46, -1.05, 0.2
    v = [(-b0, by, bz0), (b0, by, bz0), (b0, by, bz1), (-b0, by, bz1), (-t0, ty, tz0), (t0, ty, tz0), (t0, ty, tz1), (-t0, ty, tz1)]
    c.mesh_from_pydata(f"{name}_cabin_glass", v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], c.mat("glas"), k)
    c.box(f"{name}_roof", (1.46, 0.07, 1.4), (0, 1.44, -0.425), L, k, origin="bottom", bevel=0.03, bevel_segments=2)
    for s in (-1, 1):
        for n, (zb, zt) in enumerate(((bz0, tz0), (bz1, tz1), (-0.33, -0.38))):   # Säulen
            c.tube(f"{name}_pillar_{s}_{n}", [(s * b0, by - 0.03, zb), (s * t0, ty + 0.02, zt)], 0.05, material=L, parent_obj=k, segments=4)
        sf = face(k, f"{name}_side_{s}", (s * 0.775, 1.16, 0), ry=s * 90, rx=-15)
        for n, (px, pw) in enumerate(((-s * 0.25, 0.5), (s * 0.85, 0.45))):
            t.shine(f"{name}_side_{s}_{n}", pw, 0.42, (px, 0, 0.012), sf)
        c.box(f"{name}_mirror_{s}", (0.16, 0.1, 0.06), (s * 0.96, 0.98, 0.7), L, k)
        c.box(f"{name}_handle_{s}", (0.02, 0.03, 0.13), (s * 0.905, 0.76, -0.15), c.mat("chrom"), k)
        c.box(f"{name}_seam_{s}", (0.006, 0.5, 0.012), (s * 0.902, 0.58, -0.36), B, k)
        c.cylinder(f"{name}_lamp_{s}", 0.11, 0.05, (s * 0.6, 0.68, 2.04), c.mat("kerze"), k, axis="z", segments=6)
        c.box(f"{name}_tail_{s}", (0.3, 0.12, 0.04), (s * 0.62, 0.7, -2.04), c.mat("rot"), k)
        for n, wz in enumerate((1.3, -1.3)):
            c.cylinder(f"{name}_wheel_{s}_{n}", 0.34, 0.24, (s * 0.84, 0.34, wz), B, k, axis="x", segments=10)
            c.cylinder(f"{name}_hub_{s}_{n}", 0.17, 0.26, (s * 0.84, 0.34, wz), c.mat("chrom"), k, axis="x", segments=6)
    t.shine(f"{name}_windshield", 1.3, 0.62, (0, 0, 0.012), face(k, f"{name}_ws", (0, 1.16, 0.525), rx=-47.3))
    for s, zz in ((1, 2.06), (-1, -2.06)):
        c.box(f"{name}_bumper_{s}", (1.84, 0.16, 0.12), (0, 0.36, zz), c.mat("dach_grau"), k, bevel=0.03, bevel_segments=2)
        c.box(f"{name}_plate_{s}", (0.46, 0.11, 0.02), (0, 0.4, zz + s * 0.065), c.mat("papier"), k)
    c.box(f"{name}_grill", (0.7, 0.13, 0.03), (0, 0.66, 2.045), B, k)
    if roofbox:
        for rz_ in (-0.95, 0.05):
            c.box(f"{name}_rail_{rz_}", (1.5, 0.04, 0.05), (0, 1.54, rz_), c.mat("chrom"), k)
        c.box(f"{name}_roofbox", (0.85, 0.34, 1.9), (0.05, 1.56, -0.4), c.mat("dach_grau"), k, origin="bottom", bevel=0.13, bevel_segments=3)
        c.box(f"{name}_roofbox_seam", (0.86, 0.02, 1.86), (0.05, 1.71, -0.4), B, k)
    return k


def bicycle(name, pos, parent, ry=0, lean=10, color="rot"):
    b = face(parent, name, pos, ry, rz=lean)
    F, B = c.mat(color), c.mat("plastik_schwarz")
    for n, wz in enumerate((-0.52, 0.52)):
        c.torus(f"{name}_wheel_{n}", 0.33, 0.025, (0, 0.355, wz), B, b, axis="x", major_seg=10, minor_seg=3)
        c.cylinder(f"{name}_hub_{n}", 0.03, 0.08, (0, 0.355, wz), c.mat("chrom"), b, axis="x", segments=4)
        c.box(f"{name}_spokes_{n}", (0.006, 0.62, 0.012), (0, 0.355, wz), c.mat("chrom"), b)
        c.box(f"{name}_spokes_b_{n}", (0.006, 0.012, 0.62), (0, 0.355, wz), c.mat("chrom"), b)
    for n, pts in enumerate(([(0, 0.355, -0.52), (0, 0.78, -0.18)], [(0, 0.78, -0.18), (0, 0.82, 0.36)], [(0, 0.3, -0.02), (0, 0.82, 0.36)],
                             [(0, 0.3, -0.02), (0, 0.78, -0.18)], [(0, 0.355, -0.52), (0, 0.3, -0.02)], [(0, 0.355, 0.52), (0, 0.98, 0.33)])):
        c.tube(f"{name}_frame_{n}", pts, 0.02, material=F, parent_obj=b, segments=4)
    c.tube(f"{name}_bar", [(-0.26, 1.0, 0.28), (0, 0.98, 0.34), (0.26, 1.0, 0.28)], 0.016, material=B, parent_obj=b, segments=4)
    c.cylinder(f"{name}_seatpost", 0.015, 0.2, (0, 0.86, -0.2), c.mat("chrom"), b, segments=4)
    c.box(f"{name}_saddle", (0.14, 0.05, 0.26), (0, 0.97, -0.22), B, b, bevel=0.02, bevel_segments=2)
    c.box(f"{name}_basket", (0.34, 0.2, 0.26), (0, 0.86, 0.56), c.mat("holz_hell"), b)
    c.box(f"{name}_rack", (0.14, 0.02, 0.4), (0, 0.72, -0.56), c.mat("chrom"), b)
    c.cylinder(f"{name}_crank", 0.08, 0.02, (0.03, 0.3, -0.02), c.mat("chrom"), b, axis="x", segments=5)


def scooter(name, pos, parent, ry=0):
    """Motorroller (erfunden) auf dem Seitenständer."""
    s = face(parent, name, pos, ry, rz=7)
    L, B = c.mat("lack_gelb"), c.mat("plastik_schwarz")
    for n, wz in enumerate((-0.6, 0.62)):
        c.cylinder(f"{name}_wheel_{n}", 0.2, 0.11, (0, 0.2, wz), B, s, axis="x", segments=8)
        c.cylinder(f"{name}_hub_{n}", 0.09, 0.12, (0, 0.2, wz), c.mat("chrom"), s, axis="x", segments=5)
    c.box(f"{name}_rear", (0.36, 0.42, 0.78), (0, 0.24, -0.52), L, s, origin="bottom", bevel=0.12, bevel_segments=3)
    c.box(f"{name}_floor", (0.34, 0.07, 0.5), (0, 0.2, 0.08), L, s, origin="bottom")
    c.box(f"{name}_shield", (0.42, 0.66, 0.07), (0, 0.55, 0.42), L, s, rot=(-14, 0, 0), bevel=0.03, bevel_segments=2)
    c.box(f"{name}_fender", (0.16, 0.1, 0.42), (0, 0.42, 0.62), L, s, bevel=0.04, bevel_segments=2)
    c.box(f"{name}_seat", (0.3, 0.09, 0.66), (0, 0.66, -0.48), B, s, origin="bottom", bevel=0.04, bevel_segments=2)
    c.tube(f"{name}_column", [(0, 0.45, 0.56), (0, 1.02, 0.36)], 0.03, material=c.mat("chrom"), parent_obj=s, segments=4)
    c.tube(f"{name}_bar", [(-0.3, 1.04, 0.32), (0, 1.02, 0.36), (0.3, 1.04, 0.32)], 0.02, material=B, parent_obj=s, segments=4)
    c.cylinder(f"{name}_lamp", 0.09, 0.08, (0, 0.95, 0.44), c.mat("kerze"), s, axis="z", segments=6)
    c.box(f"{name}_tail", (0.12, 0.06, 0.03), (0, 0.56, -0.92), c.mat("rot"), s)
    c.cylinder(f"{name}_stand", 0.012, 0.3, (-0.14, 0.12, -0.05), c.mat("chrom"), s, segments=4, rot=(0, 0, -35))
    for m in (-1, 1):
        c.cylinder(f"{name}_mirror_{m}", 0.05, 0.015, (m * 0.3, 1.2, 0.3), c.mat("chrom"), s, axis="z", segments=5)
        c.cylinder(f"{name}_mirror_stem_{m}", 0.008, 0.18, (m * 0.3, 1.11, 0.3), c.mat("chrom"), s, segments=4)


def bench(name, pos, parent, ry=0):
    e = face(parent, name, pos, ry)
    for k in range(3):
        c.box(f"{name}_seat_{k}", (1.7, 0.04, 0.11), (0, 0.45, -0.13 + k * 0.13), c.mat("holz_hell"), e)
    for k in range(2):
        c.box(f"{name}_back_{k}", (1.7, 0.11, 0.035), (0, 0.66 + k * 0.15, -0.24 - k * 0.03), c.mat("holz_hell"), e, rot=(-10, 0, 0))
    for s in (-1, 1):
        c.box(f"{name}_leg_{s}", (0.06, 0.45, 0.4), (s * 0.7, 0, 0), c.mat("plastik_schwarz"), e, origin="bottom")
        c.box(f"{name}_backleg_{s}", (0.06, 0.5, 0.05), (s * 0.7, 0.42, -0.23), c.mat("plastik_schwarz"), e, origin="bottom", rot=(-10, 0, 0))


def sign_pole(name, pos, parent, ry, hgt=2.7):
    e = face(parent, name, pos, ry, rz=rr(-2.5, 2.5))
    c.cylinder(f"{name}_pole", 0.035, hgt, (0, hgt / 2, 0), c.mat("blech_grau"), e, segments=5)
    return e


def build_props():
    p = group("props")
    mid = (ROAD[0] + ROAD[1]) / 2
    for i, (x, z, ry) in enumerate(((-3.8, 7.55, 0), (16.5, 7.55, 0), (-13.0, 15.85, 180), (10.6, 15.85, 180))):
        lamp_post(i, x, z, ry, p)
    car("car_red", -5.6, ROAD[1] - 1.15, -91.5, "auto_rot", p)
    car("car_blue", 10.2, ROAD[0] + 1.15, 88, "lack_blau", p, roofbox=True)
    scooter("scooter", (7.1, WALK_Y, 6.75), p, ry=65)
    bicycle("bicycle", (7.4, WALK_Y, FAR_WALK[1] - 0.22), p, ry=-88, lean=-9, color="kabel_blau")   # lehnt an Kalles Zaun
    bench("bench", (12.2, WALK_Y, FAR_WALK[1] - 0.45), p, ry=180)
    # eigene Mülltonnen neben der Einfahrt
    wheelie_bin("bin_0", (3.85, LAWN + 0.03, 3.8), p, lid="kabel_blau", ry=4)
    wheelie_bin("bin_1", (4.5, LAWN + 0.03, 3.85), p, lid="kaese", ry=-9)
    # Hydrant
    h = face(p, "hydrant", (3.95, WALK_Y, 7.55), 20)
    c.cylinder("hydrant_base", 0.15, 0.06, (0, 0.03, 0), c.mat("dach_grau"), h, segments=6)
    c.cylinder("hydrant_body", 0.11, 0.6, (0, 0.33, 0), c.mat("rot"), h, segments=6)
    blob("hydrant_dome", 0.115, (0, 0.63, 0), c.mat("rot"), h)
    c.cylinder("hydrant_nut", 0.035, 0.06, (0, 0.76, 0), c.mat("chrom"), h, segments=3)
    c.cylinder("hydrant_arm", 0.055, 0.36, (0, 0.44, 0), c.mat("rot"), h, axis="x", segments=5)
    c.cylinder("hydrant_cap", 0.065, 0.06, (0, 0.44, 0.12), c.mat("chrom"), h, axis="z", segments=5)
    # Verteilerkasten mit vergilbtem Aufkleber
    k = face(p, "junction_box", (5.5, WALK_Y, 6.4), -28, rz=1.5)
    c.box("junction_box_base", (1.16, 0.12, 0.4), (0, 0, 0), c.mat("bordstein"), k, origin="bottom")
    c.box("junction_box_body", (1.1, 1.05, 0.36), (0, 0.12, 0), c.mat("blech_grau"), k, origin="bottom", bevel=0.03, bevel_segments=2)
    c.box("junction_box_roof", (1.18, 0.05, 0.44), (0, 1.17, 0), c.mat("dach_grau"), k, origin="bottom")
    c.box("junction_box_seam", (0.012, 0.95, 0.006), (0, 0.65, 0.181), c.mat("dach_grau"), k)
    c.box("junction_box_lock", (0.03, 0.1, 0.02), (0.07, 0.7, 0.185), c.mat("chrom"), k)
    sheet("junction_box_vents", [[(-0.45 + q * 0.07, 0.25, 0.1815), (-0.41 + q * 0.07, 0.25, 0.1815), (-0.41 + q * 0.07, 0.4, 0.1815), (-0.45 + q * 0.07, 0.4, 0.1815)]
                                 for q in range(5)], c.mat("dach_grau"), k, up=(0, 0, 1))
    st = face(k, "junction_box_sticker_e", (0.02, 0.86, 0.181), rz=-6)
    c.box("junction_box_sticker", (0.86, 0.2, 0.004), (0, 0, 0.002), c.mat("plastik_beige"), st)
    label("junction_box_text", "Glasfaser kommt bald!", 0.072, (0, 0, 0.006), c.mat("plastik_schwarz"), st)
    # Straßenschild gegenüber dem Tor, beidseitig beschriftet
    s = sign_pole("street_sign", (-1.4, WALK_Y, FAR_WALK[0] + 0.3), p, 180)
    c.box("street_sign_plate", (1.5, 0.3, 0.03), (0.6, 2.62, 0), c.mat("kabel_blau"), s)
    c.box("street_sign_rim", (1.56, 0.36, 0.02), (0.6, 2.62, 0), c.mat("markierung"), s)
    for q, ry in enumerate((0, 180)):
        label(f"street_sign_text_{q}", "Platinenweg", 0.2, (0.6, 2.61, 0.017 * (1 - 2 * q)), c.mat("markierung"), s, rot=(0, ry, 0))
    # Tempo 30, leicht zum Spieler gedreht
    s = sign_pole("speed_sign", (-13.6, WALK_Y, 7.7), p, 62)
    c.cylinder("speed_sign_ring", 0.36, 0.025, (0, 2.45, 0.04), c.mat("rot"), s, axis="z", segments=10)
    c.cylinder("speed_sign_face", 0.28, 0.03, (0, 2.45, 0.042), c.mat("papier"), s, axis="z", segments=10)
    label("speed_sign_text", "30", 0.3, (0, 2.44, 0.06), c.mat("plastik_schwarz"), s)
    # Bushaltestelle am linken Rand gegenüber: Wartehäuschen, Bank, Schild, Fahrplan, Papierkorb
    b = face(p, "bus_stop", (-16.6, WALK_Y, FAR_WALK[1] - 0.25), 180, rz=0.8)
    G_, D = c.mat("glas"), c.mat("dach_grau")
    for q, px in enumerate((-1.5, 0, 1.5)):
        c.box(f"bus_stop_post_{q}", (0.07, 2.3, 0.07), (px, 0, 0), D, b, origin="bottom")
    c.box("bus_stop_post_side", (0.07, 2.3, 0.07), (-1.5, 0, 1.1), D, b, origin="bottom")
    for q, px in enumerate((-0.75, 0.75)):
        c.box(f"bus_stop_back_{q}", (1.43, 1.7, 0.02), (px, 0.35, 0), G_, b, origin="bottom")
        t.shine(f"bus_stop_back_{q}", 1.3, 1.5, (px, 1.2, 0.016), b)
    c.box("bus_stop_side", (0.02, 1.7, 1.03), (-1.5, 0.35, 0.55), G_, b, origin="bottom")
    c.box("bus_stop_roof", (3.4, 0.08, 1.6), (0, 2.34, 0.55), D, b, rot=(-5, 0, 0))
    c.box("bus_stop_seat", (2.0, 0.05, 0.32), (0.3, 0.48, 0.24), c.mat("holz_hell"), b)
    for q in (-1, 1):
        c.box(f"bus_stop_seat_leg_{q}", (0.05, 0.48, 0.05), (0.3 + q * 0.8, 0, 0.24), D, b, origin="bottom")
    c.box("bus_stop_plan_frame", (0.56, 0.76, 0.03), (-1.1, 1.3, 0.03), D, b)
    c.box("bus_stop_plan", (0.48, 0.68, 0.008), (-1.1, 1.3, 0.048), c.mat("papier"), b)
    sheet("bus_stop_plan_lines", [[(-1.3, 1.02 + q * 0.07, 0.054), (-0.9 - (q % 3) * 0.06, 1.02 + q * 0.07, 0.054), (-0.9 - (q % 3) * 0.06, 1.04 + q * 0.07, 0.054),
                                   (-1.3, 1.04 + q * 0.07, 0.054)] for q in range(8)], c.mat("plastik_schwarz"), b, up=(0, 0, 1))
    hs = sign_pole("bus_stop_sign", (-14.4, WALK_Y, FAR_WALK[0] + 0.35), p, 205, hgt=2.9)
    c.cylinder("bus_stop_sign_ring", 0.34, 0.025, (0, 2.6, 0.04), c.mat("platine_gruen"), hs, axis="z", segments=10)
    c.cylinder("bus_stop_sign_face", 0.28, 0.03, (0, 2.6, 0.042), c.mat("kaese"), hs, axis="z", segments=10)
    label("bus_stop_sign_text", "H", 0.36, (0, 2.6, 0.06), c.mat("platine_gruen"), hs)
    c.cylinder("bus_stop_trash", 0.16, 0.42, (0, 1.0, 0.2), c.mat("regal_orange"), hs, segments=6, radius_top=0.19)
    return p


def build_plants():
    g = group("plants")
    trees = [  # (x, z, Größe, Form)
        (5.6, -3.8, 0.9, "cone"), (-17.5, 2.5, 1.2, "round"), (-22, -3, 1.1, "cone"), (-27.5, 3.6, 1.3, "round"), (-16, -7.5, 1.2, "round"),
        (-33, -0.5, 1.0, "cone"), (22.5, 2.2, 1.1, "round"), (27, -3, 1.2, "cone"), (31, 3.4, 1.0, "round"),
        (-16.9, 23.8, 1.05, "round"), (-2.0, 25.0, 1.0, "cone"), (9.7, 26.5, 1.1, "round"), (-30.8, 20.8, 1.3, "round"), (-33.5, 27, 1.1, "cone"),
        (31.2, 21.3, 1.2, "round"), (30.5, 28.5, 1.0, "cone"), (0, 33.5, 1.4, "round"), (-12, 34, 1.3, "cone"), (14, 34.5, 1.3, "round"),
        (-26, 33, 1.2, "round"), (25, 34, 1.2, "cone"), (-38.2, 19.6, 0.7, "cone"), (48.2, 12.5, 1.2, "round"), (48.6, 22, 1.1, "cone"), (47.8, 2.5, 1.0, "round")]
    leaves = {"kaese": [], "kupfer": [], "regal_orange": []}
    for n, (x, z, s, kind) in enumerate(trees):
        t.tree(f"tree_{n}", (x, LAWN, z), g, scale=s, kind=kind, rnd=rnd)
        if kind != "round":
            continue
        for _ in range(16):   # Laub unter den runden Bäumen
            a, dist, rot, sz = rr(0, 6.283), rr(0.4, 2.6) * s, rr(0, 3.14), rr(0.07, 0.11)
            px, pz = x + math.cos(a) * dist, z + math.sin(a) * dist
            gy = ground_y(px, pz)
            if gy is None or reserved(px, pz) or not X_L < px < X_R - 2.5:
                continue
            leaves[rnd.choice(list(leaves))].append([(px + sz * math.cos(rot + q * math.pi / 2) * (1, 0.5)[q % 2], gy + 0.014,
                                                      pz + sz * math.sin(rot + q * math.pi / 2) * (1, 0.5)[q % 2]) for q in range(4)])
    for col, polys in leaves.items():
        sheet(f"leaves_{col}", polys, c.mat(col), g)
    bushes = [(4.7, 5.2, 0.6), (-14.2, 5.2, 0.7), (-19.5, 5.4, 0.55), (-24, 1.0, 0.8), (20.5, -4, 0.8), (25, 5.2, 0.6), (29, 0.5, 0.7), (33, 5.0, 0.55),
              (-29, 24, 0.8), (-34, 18.6, 0.6), (29.5, 19, 0.7), (33, 25, 0.8), (-15.2, -3.5, 0.7), (6.3, 0.2, 0.5), (47.5, 7, 0.8), (48, 17.5, 0.7)]
    for n, (x, z, r_) in enumerate(bushes):
        blob(f"bush_{n}", r_, (x, LAWN + r_ * 0.55, z), c.mat("baumkrone" if n % 3 else "rasen_dunkel"), g, scale=(1.3, 0.85, 1.0))
        blob(f"bush_{n}_b", r_ * 0.7, (x + r_ * 0.8, LAWN + r_ * 0.4, z + r_ * 0.3), c.mat("rasen_dunkel" if n % 3 else "baumkrone"), g, scale=(1.2, 0.85, 1.0))
    # Hecke an der Grenze zum eigenen Haus (links davon beginnt der kleine Park)
    c.box("hedge_west", (0.5, 1.1, 10.6), (-12.85, LAWN, 0.5), c.mat("rasen_dunkel"), g, origin="bottom", bevel=0.12, bevel_segments=2, rot=(0, 1, 0))
    flowerbed("park_bed", -20.5, 4.6, 2.6, 1.0, g, rnd, y=LAWN)
    flowerbed("corner_bed", 27.5, 5.0, 2.0, 0.9, g, rnd, y=LAWN)
    for n in range(14):   # Unkraut in den Gehwegfugen
        x, far = rnd.randrange(int(X_L) + 2, int(X_R) - 2), rnd.random() < 0.5
        z0, z1 = FAR_WALK if far else SIDEWALK
        if not reserved(x, z0 + 0.5):
            blob(f"weed_{n}", 0.06, (x + rr(-0.02, 0.02), WALK_Y + 0.02, rr(z0 + 0.15, z1 - 0.15)), c.mat("rasen_dunkel"), g, scale=(1, 1.3, 1), sub=1)
    return g


def build_backdrop():
    g = group("backdrop")
    for n, (x, z, sx, sy) in enumerate(((-40, 70, 45, 12), (20, 80, 55, 16), (60, 60, 35, 10), (-70, 40, 30, 9))):
        c.sphere(f"hill_{n}", 1.0, (x, -2, z), c.mat("huegel" if n % 2 else "huegel_fern"), g, scale=(sx, sy, 14), segments=16, rings=8)
    n = 0
    for x in range(-32, 33, 9):   # Dächer der nächsten Straße als Silhouetten
        x, z = x + rr(-2, 2), 45 + rr(0, 4)
        c.box(f"far_house_{n}", (6, 4, 0.3), (x, 0, z), c.mat("huegel_fern"), g, origin="bottom", rot=(0, 0, rr(-3, 3)))
        c.mesh_from_pydata(f"far_roof_{n}", [(x - 3.4, 4, z), (x + 3.4, 4, z), (x, 6.2, z), (x - 3.4, 4, z + 0.3), (x + 3.4, 4, z + 0.3), (x, 6.2, z + 0.3)],
                           [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], c.mat("huegel"), g)
        n += 1
    for k, z in enumerate((-6, 3, 20, 29)):   # hinter der Kreuzung: Häuserzeile quer, die Straße endet nicht im Nichts
        hgt = 4.5 + (k % 2) * 1.2
        c.box(f"cross_house_{k}", (0.4, hgt, 7), (X_R + 15, 0, z + 4), c.mat(("haus_gelb", "haus_blau", "haus_rosa", "haus_weiss")[k]), g, origin="bottom")
        c.mesh_from_pydata(f"cross_roof_{k}", [(X_R + 14.8, hgt, z), (X_R + 14.8, hgt, z + 8), (X_R + 14.8, hgt + 2.2, z + 4),
                                               (X_R + 15.3, hgt, z), (X_R + 15.3, hgt, z + 8), (X_R + 15.3, hgt + 2.2, z + 4)],
                           [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], c.mat("dach_grau" if k % 2 else "dach_rot"), g)
    for n, (x, y, z) in enumerate(((-30, 28, 60), (10, 32, 70), (40, 26, 50), (-10, 35, 90), (60, 30, 20))):
        for k in range(3):
            c.sphere(f"cloud_{n}_{k}", 3 + k, (x + k * 4, y + (k % 2), z), c.mat("wolke"), g, scale=(1.4, 0.7, 1.0), segments=10, rings=6)
    # Landmarken: Funkmast auf dem Hügel links, Kirchturm rechts
    M = c.mat("bordstein")
    c.cylinder("radio_mast", 1.3, 26, (-27, 6, 62), M, g, segments=2, radius_top=0.25, origin="bottom")
    for k, y in enumerate((20, 24, 28)):
        c.cylinder(f"radio_mast_deck_{k}", 1.5 - k * 0.3, 0.5, (-27, y, 62), M, g, segments=6)
    c.cylinder("radio_mast_drum", 0.9, 0.5, (-25.9, 22, 61.5), c.mat("haus_weiss"), g, axis="z", segments=6)
    c.cylinder("radio_mast_tip", 0.1, 5, (-27, 34.5, 62), c.mat("rot"), g, segments=2)
    K = c.mat("huegel_fern")
    c.box("church_tower", (4.2, 17, 4.2), (27, 0, 57), K, g, origin="bottom", rot=(0, 8, 0.8))
    c.cylinder("church_spire", 3.3, 9, (27.2, 17, 57), c.mat("dach_grau"), g, segments=2, radius_top=0.05, origin="bottom", rot=(0, 53, 0.8))
    c.box("church_nave", (7, 8, 13), (33, 0, 58), K, g, origin="bottom", rot=(0, 98, 0))
    c.cylinder("church_clock", 1.1, 0.2, (26.7, 13, 54.85), c.mat("papier"), g, axis="z", segments=8, rot=(0, 8, 0))
    return g


def build():
    global ROOT, NIGHT
    ROOT = c.root("street_scene")
    NIGHT = c.empty("lights_night", (0, 0, 0), ROOT)  # nachts sichtbar (Spiel schaltet nur diesen Knoten)

    groups = [build_ground(), build_props(), build_plants(), build_backdrop()]
    # Häuser gegenüber (Front zur Straße = −Z) und Haus 4 rechts neben der Garage (Front zum Garagenfenster)
    house_bungalow(0, -9.5, HOUSE_Z)
    house_tall(1, -23.0, HOUSE_Z + 0.4)
    house_kalle(2, 4.0, HOUSE_Z - 0.2)
    house_semi(3, 17.5, HOUSE_Z + 0.3)
    house_neat(4, 14.0, -1.0)
    for g in groups:
        t.merge_by_material(g, g.name)

    # Leuchtteile sammeln: je Haus die Fensterscheiben, alle Lichtflecken zusammen. Laternen, Haustürlampen und
    # Kalles LEDs bleiben einzeln (das Spiel kann sie blinken lassen).
    for i in range(5):
        mine = [o for o in NIGHT.children if o.name.endswith("_lit") and o.name.startswith(f"house_{i}_")]
        if mine:
            c.join(f"house_{i}_lit", mine)
    c.join("light_patches", [o for o in NIGHT.children if o.name.endswith("_patch")])

    c.empty("anchor_parcel", (1.6, 0, 5.4), ROOT)
    c.empty("anchor_sun", (-30, 40, 30), ROOT)
    c.empty("bound_walk", (0, 0, 5.5), ROOT)

    # Selbstprüfung der Verträge mit dem Spiel
    names = {o.name for o in bpy.context.scene.objects}
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    lamps = sorted(n for n in names if n.startswith("anchor_lamp_light_"))
    assert lamps == [f"anchor_lamp_light_{k}" for k in range(len(lamps))] and lamps, lamps
    for i in range(5):
        assert f"anchor_porch_light_{i}" in names and bpy.data.objects[f"house_{i}_details"].parent.name == f"house_{i}", i
    assert NIGHT.parent is ROOT and all(f"lamp_post_{k}_cone" in names for k in range(len(lamps)))
    for o in meshes:   # nichts im freien Bereich vor dem Tor und auf dem Grundstück des eigenen Hauses
        if o.name in ("lawn", "street_rasen") or o.parent is NIGHT or o.parent.name in ("street", "backdrop"):
            continue
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            assert not (reserved(w.x, -w.y) and w.z < 2.6), f"{o.name} ragt in den freien Bereich bei ({w.x:.1f}, {-w.y:.1f})"
    print(f"[street_scene] Mesh-Objekte: {len(meshes)}, Laternen: {len(lamps)}, unter lights_night: {len(NIGHT.children)}")
    for g in [o for o in ROOT.children if o.type == "EMPTY" and o.children]:
        print(f"  {g.name}: {c.tri_count(g.children_recursive)} Dreiecke, {sum(1 for o in g.children_recursive if o.type == 'MESH')} Meshes")


def render(name, cam_pos, look_at, night=False):
    """Testrender aus Spielersicht (Workbench, Backface-Culling an: falsche Normalen fallen auf)."""
    s = bpy.context.scene
    for o in NIGHT.children_recursive:
        o.hide_render = not night
    cam_data = bpy.data.cameras.new("cam")
    cam_data.sensor_fit, cam_data.sensor_height, cam_data.lens = "VERTICAL", 24, 15.6  # ~75° vertikal
    cam_data.clip_start, cam_data.clip_end = 0.05, 400
    cam = bpy.data.objects.new("cam", cam_data)
    s.collection.objects.link(cam)
    cam.location = c.G(*cam_pos)
    cam.rotation_euler = (c.G(*look_at) - cam.location).to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    s.render.engine = "BLENDER_WORKBENCH"
    sh = s.display.shading
    sh.light, sh.color_type = "STUDIO", "MATERIAL"
    sh.show_object_outline = sh.show_cavity = sh.show_backface_culling = True
    s.world = s.world or bpy.data.worlds.new("w")
    s.world.color = (0.02, 0.03, 0.08) if night else (0.45, 0.7, 0.95)
    sh.background_type = "WORLD"
    s.render.resolution_x, s.render.resolution_y = 1280, 720
    c.PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
    s.render.filepath = str(c.PREVIEW_DIR / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


c.run(build, "street_scene", "garage", size=None, budget=60000, do_preview=False)
if "--no-preview" not in sys.argv:
    render("street_scene", (0, 1.7, 5.5), (0, 2, 25))                 # Spielerblick von der Einfahrt
    render("street_scene_left", (0, 1.7, 7), (-15, 2, 20))            # vom Bürgersteig nach links
    render("street_scene_right", (0, 1.7, 7), (15, 2, 20))            # vom Bürgersteig nach rechts gegenüber
    render("street_scene_window", (2.5, 1.9, -0.6), (14, 2, -1))      # Blick durchs Garagenfenster auf Haus 4
    render("street_scene_neat", (1.5, 1.7, 7.2), (13, 1.5, 1))        # Haus 4 vom Bürgersteig
    render("street_scene_night", (0, 1.7, 5.5), (0, 2, 25), night=True)
    render("street_scene_top", (-4, 45, -14), (0, 0, 16))             # Übersicht
if "--closeups" in sys.argv:   # nur zum Prüfen beim Bauen (nach `--` übergeben), landet im Temp-Ordner
    import tempfile
    c.PREVIEW_DIR = Path(tempfile.gettempdir())
    for n, (a, b, night) in enumerate((((2, 0.8, 19.3), (2, 0.1, 21.3), True), ((-6, 5, 16), (-6.5, 0, 21), True), ((9, 1.7, 6.5), (13, 1, 1), False),
                                       ((-10, 1.7, 15), (-14.5, 2.5, 21.4), False), ((1, 1.7, 14.5), (1, 10, 25), False))):
        render(f"street_closeup_{n}", a, b, night)
