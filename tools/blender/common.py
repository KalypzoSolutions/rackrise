"""Gemeinsame Helfer für alle RackRise-Modellskripte (docs/MODELLE.md).

Aufruf eines Modellskripts:
    blender --background --factory-startup --python tools/blender/models/<name>.py

KOORDINATEN: Alle Helfer hier nehmen glTF/Godot-Koordinaten (Meter):
    +X rechts, +Y oben, +Z vorne (zum Betrachter).
G() rechnet in Blender um (Blender: x, -z, y). Der Exporter (export_yup) dreht es zurück.
Rotationen in Grad um glTF-Achsen.
"""
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

REPO = Path(__file__).resolve().parents[2]
MODELS_DIR = REPO / "game" / "assets" / "models"
PREVIEW_DIR = REPO / "docs" / "model-previews"
FPS = 24

# Höhere Auflösung (D-022, MODELLE.md 2.3): runde Formen mit mehr Segmenten, Kanten mit kleiner Fase, Budget ×3.
RES = 2
BUDGET_FACTOR = 3
AUTO_BEVEL = 0.004  # m, höchstens; nur an Kisten ab 1 cm Kantenlänge


def seg(n, minimum=3):
    """Segmentzahl hochrechnen (gerade Zahl, damit Symmetrien bleiben)."""
    return max(minimum, int(round(n * RES / 2)) * 2)

# --- Palette (MODELLE.md 2.5) ---------------------------------------------
PALETTE = {
    "blech_blau": "#4F7CAC", "blech_grau": "#A7B0BA", "chrom": "#C7CED6",
    "platine_gruen": "#2E9E5B", "platine_dunkel": "#1F6E45", "gold": "#E8B730",
    "kupfer": "#D9814A", "plastik_schwarz": "#2F2F3A", "plastik_beige": "#E6D8B5",
    "holz_hell": "#C98E52", "holz_dunkel": "#8A5A2E", "regal_orange": "#E8742A",
    "spanplatte": "#D7B98E", "beton": "#9A968F", "putz": "#D8CFC0",
    "tor_gruen": "#6E9E5E", "asphalt": "#5B5A5E", "ente_gelb": "#FFD23F",
    "ente_orange": "#FF8C1A", "kaffee": "#5B3A22", "rot": "#D9473F",
    "kerze": "#F4EEDD", "papier": "#F7F4EA", "karton": "#C9A46A", "kaese": "#F2C14E",
    "haut": "#F2C9A0", "hoodie": "#6A4C93", "klebeband": "#B9BDC2",
    "dampf": "#FFFFFF",
    # Sonderfarben (aus dem Text der Liste, nicht in der Tabelle)
    "rauch_grau": "#C9C9C9",
    # Umgebung und Figur (D-022, MODELLE.md 4.7)
    "kabel_blau": "#3E7CCF", "rasen": "#7DBE5A", "rasen_dunkel": "#5E9E46", "baumkrone": "#4E9A4A",
    "dach_rot": "#C45A3C", "dach_grau": "#6B6F7A", "haus_gelb": "#F2D49B", "haus_blau": "#A8C8E8",
    "haus_rosa": "#F0B8B0", "haus_weiss": "#EFEAE0", "gehweg": "#C9C3B8", "bordstein": "#A9A49B",
    "fenster": "#3D5A80", "auto_rot": "#E0584A", "huegel": "#8CC46E", "huegel_fern": "#A9D4C2",
    "wolke": "#FFFFFF", "jeans": "#4A6FA5", "haar": "#4A2E1A", "markierung": "#F4F1EA",
    # Nachbarschaft (D-026, MODELLE.md 2.5)
    "glas": "#8FB8D8", "glanz": "#FFFFFF", "pfuetze": "#4A5560", "lack_blau": "#3B6FB6",
    "lack_gelb": "#E8C547", "gardine": "#F1E6CF", "ziegel": "#B5553C",
    # Netzwerkgeräte (D-029, MODELLE.md 2.5)
    "dunkelblau": "#2A4673", "anthrazit": "#43474F",
}
# LED-Materialien in Aus-Farbe (Emission 0) und ihre Glow-Materialien (Emission 1)
LED = {  # led-name -> (aus-hex, glow-farbe)
    "power": ("#1C4D2A", "gruen"),
    "disk": ("#5A3A12", "orange"),
    "error": ("#5A1A1A", "rot"),
}
GLOW = {"gruen": "#3BE36B", "orange": "#FFA62B", "rot": "#FF3B3B", "sun": "#FFF2B0", "window": "#FFE29A", "tv": "#8FB4FF"}


def hex_lin(h):
    """#RRGGBB (sRGB) -> lineares RGBA für Shader-Inputs."""
    h = h.lstrip("#")
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, 1.0)


def _flat_material(name, hex_color, emission=0.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    col = hex_lin(hex_color)
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = 1.0
    bsdf.inputs["Metallic"].default_value = 0.0
    for spec in ("Specular IOR Level", "Specular"):  # 4.0+ / älter
        if spec in bsdf.inputs:
            bsdf.inputs[spec].default_value = 0.0
            break
    emis_col = "Emission Color" if "Emission Color" in bsdf.inputs else "Emission"
    bsdf.inputs[emis_col].default_value = col if emission else (0, 0, 0, 1)
    bsdf.inputs["Emission Strength"].default_value = emission
    m.diffuse_color = col  # nur Viewport/Workbench-Vorschau
    return m


def mat(palette_name):
    """Material aus der Palette: mat('blech_blau') -> mat_blech_blau. Glanz-Farben (GLOSS) glänzen automatisch."""
    if palette_name in GLOSS:
        return mat_gloss(palette_name)
    return _flat_material(f"mat_{palette_name}", PALETTE[palette_name])


# Glanz-Ausnahmen (MODELLE.md 2.4, D-026): nur diese Materialien weichen von Roughness 1 ab.
GLOSS = {"glas": 0.1, "lack_blau": 0.3, "lack_gelb": 0.3, "auto_rot": 0.3, "chrom": 0.25, "pfuetze": 0.05}


def mat_gloss(palette_name):
    """Glänzendes Material (Godot setzt Toon-Glanz/Spiegelung je Grafik-Stufe): glas, lack_*, chrom, pfuetze."""
    m = _flat_material(f"mat_{palette_name}", PALETTE[palette_name])
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = GLOSS[palette_name]
    for spec in ("Specular IOR Level", "Specular"):
        if spec in bsdf.inputs:
            bsdf.inputs[spec].default_value = 0.5
            break
    return m


def mat_led(led):
    """LED-Material in Aus-Farbe: mat_led('power'|'disk'|'error')."""
    return _flat_material(f"mat_led_{led}", LED[led][0])


def mat_glow(color):
    """Leucht-Material mit Emission 1: mat_glow('gruen'|'orange'|'rot'|'sun')."""
    return _flat_material(f"mat_glow_{color}", GLOW[color], emission=1.0)


def mat_screen():
    return _flat_material("mat_screen", "#24313B")


def mat_flamme():
    return _flat_material("mat_flamme", "#FFB627", emission=1.0)


def mat_hex(name, hex_color):
    """Nur für Sonderfälle, die die Liste ausdrücklich nennt (z. B. Ölfleck dunkler)."""
    return _flat_material(f"mat_{name}", hex_color)


# --- Koordinaten ------------------------------------------------------------
def G(x, y, z):
    """glTF-Punkt -> Blender-Vektor."""
    return Vector((x, -z, y))


def G_dir(v):
    return G(*v)


def rot_g(rx=0.0, ry=0.0, rz=0.0):
    """Rotation in Grad um glTF-Achsen (Reihenfolge X, dann Y, dann Z) -> Blender-Quaternion."""
    q = Quaternion(G(1, 0, 0), math.radians(rx))
    q = Quaternion(G(0, 1, 0), math.radians(ry)) @ q
    q = Quaternion(G(0, 0, 1), math.radians(rz)) @ q
    return q


def scale_g(sx, sy, sz):
    """glTF-Skalierung -> Blender-Skalierung."""
    return Vector((sx, sz, sy))


# --- Szene ------------------------------------------------------------------
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.unit_settings.system = "METRIC"
    s.unit_settings.scale_length = 1.0
    s.render.fps = FPS
    s.render.fps_base = 1.0
    s.frame_start = 0
    s.frame_set(0)


def _link(obj):
    bpy.context.scene.collection.objects.link(obj)
    return obj


def empty(name, pos=(0, 0, 0), parent=None, up=None, fwd=None, size=0.05):
    """Empty an glTF-Position. up/fwd = Richtung (glTF) der lokalen glTF-+Y bzw. +Z.

    Beispiel slot_board: empty('slot_board', (0.094,0.17,-0.108), body, up=(-1,0,0), fwd=(0,0,1))
    pos ist relativ zu parent (lokal), Richtungen ebenfalls im Raum des parent.
    """
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "ARROWS"
    e.empty_display_size = size
    _link(e)
    if parent:
        e.parent = parent
    e.rotation_mode = "QUATERNION"
    if up is not None or fwd is not None:
        e.rotation_quaternion = axes_quat(up or (0, 1, 0), fwd or (0, 0, 1))
    e.location = G(*pos)
    return e


def axes_quat(up_g, fwd_g):
    """Quaternion (Blender), deren lokale glTF-+Y nach up_g und glTF-+Z nach fwd_g zeigt."""
    z_b = G_dir(up_g).normalized()        # glTF +Y == Blender lokale +Z
    y_b = -G_dir(fwd_g).normalized()      # glTF +Z == Blender lokale -Y
    y_b = (y_b - z_b * y_b.dot(z_b)).normalized()
    x_b = y_b.cross(z_b)
    return Matrix((x_b, y_b, z_b)).transposed().to_quaternion()


def root(name):
    """Wurzel-Empty (= Dateiname) im Ursprung. Wird nie animiert."""
    return empty(name, size=0.2)


def parent(child, par):
    """Hängt child unter par. Lokale Werte von child bleiben lokale Werte (kein Inverse-Trick)."""
    child.parent = par
    child.matrix_parent_inverse = Matrix.Identity(4)
    return child


def place(obj, pos=(0, 0, 0), rot=(0, 0, 0), parent_obj=None):
    """Setzt glTF-Position (lokal zum Parent) und glTF-Rotation in Grad."""
    if parent_obj is not None:
        parent(obj, parent_obj)
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = rot_g(*rot)
    obj.location = G(*pos)
    return obj


# --- Meshes -----------------------------------------------------------------
def _obj_from_bm(name, bm, material, smooth=False):
    me = bpy.data.meshes.new(name)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    if material is not None:
        me.materials.append(material)
    o = _link(bpy.data.objects.new(name, me))
    shade(o, smooth)
    return o


def _xf(bm, m):
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)


def shade(obj, smooth=True, angle=30):
    """Auto Smooth 30° (Kisten hart, Rundes weich). Blender 4.0 und 4.1+."""
    me = obj.data
    for p in me.polygons:
        p.use_smooth = smooth
    if smooth:
        if hasattr(me, "use_auto_smooth"):  # 4.0
            me.use_auto_smooth = True
            me.auto_smooth_angle = math.radians(angle)
        else:  # 4.1+
            with bpy.context.temp_override(object=obj, selected_editable_objects=[obj]):
                bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))


def box(name, size, pos=(0, 0, 0), material=None, parent_obj=None, rot=(0, 0, 0),
        bevel=0.0, bevel_segments=1, origin="center"):
    """Quader B×H×T (glTF x,y,z). origin='center' oder 'bottom' (pos = Mitte Unterkante)."""
    w, h, d = size
    if bevel == 0 and min(size) >= 0.01:
        bevel, bevel_segments = min(AUTO_BEVEL, min(size) * 0.08), 2 if min(size) >= 0.05 else 1  # feine Fase für saubere Umrisse
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    _xf(bm, Matrix.Diagonal((w, d, h, 1)))
    if origin == "bottom":
        _xf(bm, Matrix.Translation((0, 0, h / 2)))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=bm.verts[:] + bm.edges[:], offset=bevel, segments=bevel_segments,
                        affect="EDGES", profile=0.5, clamp_overlap=True)
    o = _obj_from_bm(name, bm, material, smooth=bevel > 0 and bevel_segments > 1)
    return place(o, pos, rot, parent_obj)


def cylinder(name, radius, height, pos=(0, 0, 0), material=None, parent_obj=None,
             rot=(0, 0, 0), segments=12, radius_top=None, axis="y", origin="center",
             bevel=0.0):
    """Zylinder/Kegelstumpf entlang glTF-Achse axis ('x','y','z'). origin 'center' oder 'bottom'."""
    segments = seg(segments)
    bm = bmesh.new()
    r2 = radius if radius_top is None else radius_top
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segments,
                          radius1=radius, radius2=r2, depth=height)
    if origin == "bottom":
        _xf(bm, Matrix.Translation((0, 0, height / 2)))
    if bevel > 0:
        rim = [e for e in bm.edges if len(e.link_faces) == 2 and
               abs(e.link_faces[0].normal.dot(e.link_faces[1].normal)) < 0.5]
        bmesh.ops.bevel(bm, geom=rim, offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    # Blender-Z ist glTF-Y; für andere Achsen drehen
    if axis == "x":
        _xf(bm, Matrix.Rotation(math.radians(90), 4, "Y"))
    elif axis == "z":
        _xf(bm, Matrix.Rotation(math.radians(90), 4, "X"))
    o = _obj_from_bm(name, bm, material, smooth=True)
    return place(o, pos, rot, parent_obj)


def sphere(name, radius, pos=(0, 0, 0), material=None, parent_obj=None, rot=(0, 0, 0),
           scale=(1, 1, 1), segments=12, rings=8):
    """UV-Kugel, scale in glTF-Achsen wird in die Geometrie gebacken (Objekt-Scale bleibt 1)."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg(segments), v_segments=max(rings, round(rings * 1.5)), radius=radius)
    _xf(bm, Matrix.Diagonal((*scale_g(*scale), 1)))
    o = _obj_from_bm(name, bm, material, smooth=True)
    return place(o, pos, rot, parent_obj)


def torus(name, major, minor, pos=(0, 0, 0), material=None, parent_obj=None, rot=(0, 0, 0),
          major_seg=16, minor_seg=6, axis="y"):
    """Ring um glTF-Achse axis (Standard: liegt flach, Loch nach oben)."""
    pts = []
    major_seg = seg(major_seg)  # minor_seg rechnet tube() hoch
    for i in range(major_seg + 1):
        a = 2 * math.pi * i / major_seg
        pts.append((math.cos(a) * major, 0, math.sin(a) * major))
    o = tube(name, pts, minor, material=material, segments=minor_seg, closed=True)
    if axis == "x":
        rot = (rot[0], rot[1], rot[2] + 90)
    elif axis == "z":
        rot = (rot[0] + 90, rot[1], rot[2])
    return place(o, pos, rot, parent_obj)


def tube(name, points, radius, pos=(0, 0, 0), material=None, parent_obj=None, rot=(0, 0, 0),
         segments=6, closed=False, smooth_steps=2):
    """Kabel/Rohr entlang glTF-Punkten (lokal). Wird zu einem echten Mesh mit Kappen."""
    segments = seg(segments, 4)
    cu = bpy.data.curves.new(name + "_curve", "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = radius
    cu.bevel_resolution = max(0, (segments - 4) // 2)
    cu.use_fill_caps = not closed
    cu.resolution_u = smooth_steps
    sp = cu.splines.new("BEZIER")
    sp.bezier_points.add(len(points) - 1)
    for bp, p in zip(sp.bezier_points, points):
        bp.co = G(*p)
        bp.handle_left_type = bp.handle_right_type = "AUTO"
    sp.use_cyclic_u = closed
    tmp = _link(bpy.data.objects.new(name + "_tmp", cu))
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg))
    bpy.data.objects.remove(tmp)
    bpy.data.curves.remove(cu)
    bm = bmesh.new()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)
    o = _obj_from_bm(name, bm, material, smooth=True)
    return place(o, pos, rot, parent_obj)


def mesh_from_pydata(name, verts_g, faces, material=None, parent_obj=None, pos=(0, 0, 0),
                     rot=(0, 0, 0), smooth=False):
    """Freies Mesh aus glTF-Vertices (Liste (x,y,z)) und Faces (Index-Tupel, gegen den
    Uhrzeigersinn von außen gesehen). Normalen werden danach nach außen gerichtet."""
    bm = bmesh.new()
    vs = [bm.verts.new(G(*v)) for v in verts_g]
    for f in faces:
        bm.faces.new([vs[i] for i in f])
    o = _obj_from_bm(name, bm, material, smooth=smooth)
    return place(o, pos, rot, parent_obj)


def plane(name, size_xz, pos=(0, 0, 0), material=None, parent_obj=None, rot=(0, 0, 0)):
    """Flaches Rechteck in der glTF-XZ-Ebene, Normale +Y, UV exakt 0–1 (für screen u. ä.)."""
    w, d = size_xz
    o = mesh_from_pydata(name, [(-w / 2, 0, d / 2), (w / 2, 0, d / 2), (w / 2, 0, -d / 2),
                                (-w / 2, 0, -d / 2)], [(0, 1, 2, 3)], material)
    me = o.data
    uv = me.uv_layers.new(name="UVMap")
    for loop, (u, v) in zip(me.loops, [(0, 0), (1, 0), (1, 1), (0, 1)]):
        uv.data[loop.index].uv = (u, v)
    return place(o, pos, rot, parent_obj)


def screen_mesh(width, height, pos, rot=(0, 0, 0), parent_obj=None, name="screen"):
    """Flacher Bildschirm (B×H) mit Blick nach glTF +Z, UV 0–1 (u nach +X, v nach +Y)."""
    o = plane(name, (width, height), material=mat_screen())
    # Ebene steht auf: Normale +Y -> +Z; UV v zeigt dann nach oben
    o.data.transform(Matrix.Rotation(math.radians(90), 4, "X"))
    o.data.update()
    return place(o, pos, rot, parent_obj)


def led(name, kind, radius, pos, parent_obj, axis="z", depth=0.004):
    """LED-Knopf `name` (Material mat_led_<kind>) + `<name>_glow` (1,15-fach, Scale 0).
    axis = glTF-Achse, in die die LED schaut. Gibt (led, glow) zurück."""
    l = cylinder(name, radius, depth, pos, mat_led(kind), parent_obj, axis=axis, segments=10)
    g = cylinder(name + "_glow", radius * 1.15, depth * 1.15, pos, mat_glow(LED[kind][1]),
                 parent_obj, axis=axis, segments=10)
    g.scale = (0, 0, 0)
    return l, g


def join(name, objs):
    """Fügt Meshes zu einem Objekt zusammen (spart Nodes). Ergebnis hat Transform des ersten."""
    objs = [o for o in objs if o is not None]
    bpy.context.view_layer.update()
    ctx = {"active_object": objs[0], "selected_editable_objects": objs, "object": objs[0]}
    with bpy.context.temp_override(**ctx):
        bpy.ops.object.join()
    objs[0].name = name
    objs[0].data.name = name
    return objs[0]


def deform_bend(obj, axis="x", amount=0.02, along="x"):
    """Einfaches Durchhängen/Biegen: verschiebt Vertices entlang glTF-axis um
    amount * (1 - (2t-1)^2), t = Position entlang `along` (0..1 über die Ausdehnung)."""
    me = obj.data
    idx = {"x": 0, "y": 2, "z": 1}  # glTF-Achse -> Blender-Index
    sgn = {"x": 1, "y": 1, "z": -1}
    a, s = idx[along], sgn[along]
    vals = [v.co[a] * s for v in me.vertices]
    lo, hi = min(vals), max(vals)
    span = (hi - lo) or 1
    t_idx, t_sgn = idx[axis], sgn[axis]
    for v in me.vertices:
        t = (v.co[a] * s - lo) / span
        v.co[t_idx] += t_sgn * amount * (1 - (2 * t - 1) ** 2)
    me.update()


# --- Animation --------------------------------------------------------------
_REST = {}  # obj-name -> (loc, quat, scale) Ruhelage, vor dem Export zurückgesetzt


def action_fcurves(act):
    """F-Kurven einer Action: Blender 4.x direkt, ab 5.0 über Ebenen/Streifen/Kanalbeutel (geschichtete Actions)."""
    if act is None:
        return []
    if hasattr(act, "fcurves"):
        return list(act.fcurves)
    return [fc for layer in act.layers for strip in layer.strips for bag in strip.channelbags for fc in bag.fcurves]


class Anim:
    """Eine Animation = ein NLA-Track gleichen Namens auf jedem beteiligten Objekt.

        with Anim("install", seconds=1.5) as a:
            a.key(body, 0.0, loc=(0, 0.12, 0), rot=(8, 0, 0))
            a.key(body, 1.5, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))

    Zeiten in Sekunden (auf ganze Frames gerundet). loc/rot/scale in glTF-Werten,
    lokal zum Parent. rot = Grad um glTF-Achsen. Nach dem Block wird die Ruhelage
    (Werte vor dem Block) wiederhergestellt.
    """

    def __init__(self, name, seconds):
        self.name = name
        self.frames = round(seconds * FPS)
        self.objs = {}

    def __enter__(self):
        return self

    def key(self, obj, t, loc=None, rot=None, scale=None, interp=None):
        if obj not in self.objs:
            self.objs[obj] = (obj.location.copy(), obj.rotation_quaternion.copy(),
                              obj.scale.copy(), obj.rotation_mode)
            obj.rotation_mode = "QUATERNION"
            obj.animation_data_create()
            obj.animation_data.action = bpy.data.actions.new(f"{self.name}__{obj.name}")
        f = round(t * FPS)
        rest_loc, rest_rot, rest_scale, _ = self.objs[obj]
        if loc is not None:
            obj.location = G(*loc)
            obj.keyframe_insert("location", frame=f)
        if rot is not None:
            q = rot_g(*rot) if len(rot) == 3 else Quaternion(rot)
            obj.rotation_quaternion = q
            obj.keyframe_insert("rotation_quaternion", frame=f)
        if scale is not None:
            obj.scale = scale_g(*scale)
            obj.keyframe_insert("scale", frame=f)
        if interp:
            for fc in action_fcurves(obj.animation_data.action):
                for kp in fc.keyframe_points:
                    if kp.co.x == f:
                        kp.interpolation = interp

    def rest(self, obj, t, loc=True, rot=True, scale=True):
        """Key der Ruhelage (Werte vor dem Block) zur Zeit t."""
        if obj not in self.objs:
            self.key(obj, t)  # registriert Ruhelage
        rl, rr, rs, _ = self.objs[obj]
        f = round(t * FPS)
        if loc:
            obj.location = rl
            obj.keyframe_insert("location", frame=f)
        if rot:
            obj.rotation_quaternion = rr
            obj.keyframe_insert("rotation_quaternion", frame=f)
        if scale:
            obj.scale = rs
            obj.keyframe_insert("scale", frame=f)

    def __exit__(self, *exc):
        for obj, (loc, q, sc, mode) in self.objs.items():
            act = obj.animation_data.action
            act.frame_range = (0, self.frames)
            track = obj.animation_data.nla_tracks.new()
            track.name = self.name
            strip = track.strips.new(self.name, 0, act)
            strip.name = self.name
            track.mute = False
            obj.animation_data.action = None
            obj.location, obj.rotation_quaternion, obj.scale = loc, q, sc
            _REST.setdefault(obj.name, (loc.copy(), q.copy(), sc.copy()))
        return False


def bone_anim_note():
    """Knochen-Animationen (fp_arms): Action auf der Armature, pose.bones[...] keyen,
    dann wie Anim.__exit__ in einen NLA-Track gleichen Namens schieben."""


# --- Prüfen & Export --------------------------------------------------------
def rest_pose():
    """NLA stumm + Ruhelage zurück + Matrizen aktualisieren. Sonst misst/exportiert man
    eine Zwischenpose der ersten Animation."""
    for o in bpy.context.scene.objects:
        if o.animation_data:
            for t in o.animation_data.nla_tracks:
                t.mute = True
        if o.name in _REST:
            o.location, o.rotation_quaternion, o.scale = _REST[o.name]
    bpy.context.view_layer.update()


HIDDEN_SCALE = 1e-4  # „aus“ für *_glow u. ä.: unsichtbar, aber Godot kann die Basis noch umrechnen


def _no_zero_scale():
    """Skalierung 0 (Ruhelage und Keyframes) -> HIDDEN_SCALE. Godot meldet bei Basis 0 beim
    Import 'must be normalized ... Quaternion'."""
    for o in bpy.context.scene.objects:
        if any(abs(v) < HIDDEN_SCALE for v in o.scale):
            o.scale = [v if abs(v) >= HIDDEN_SCALE else HIDDEN_SCALE for v in o.scale]
        if not o.animation_data:
            continue
        for t in o.animation_data.nla_tracks:
            for st in t.strips:
                for fc in action_fcurves(st.action):
                    if not fc.data_path.endswith("scale"):
                        continue
                    for kp in fc.keyframe_points:
                        if abs(kp.co.y) < HIDDEN_SCALE:
                            kp.co.y = kp.handle_left.y = kp.handle_right.y = HIDDEN_SCALE
                    fc.update()
    bpy.context.view_layer.update()


def tri_count(objs=None):
    dg = bpy.context.evaluated_depsgraph_get()
    n = 0
    for o in objs or bpy.context.scene.objects:
        if o.type != "MESH":
            continue
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        me.calc_loop_triangles()
        n += len(me.loop_triangles)
        ev.to_mesh_clear()
    return n


def bounds_g(objs=None, include_zero_scale=False):
    """Weltweite Bounding Box in glTF-Koordinaten: (min, max, größe)."""
    bpy.context.view_layer.update()
    pts = []
    for o in objs or bpy.context.scene.objects:
        if o.type != "MESH":
            continue
        if not include_zero_scale and min(abs(s) for s in o.matrix_world.to_scale()) < 1e-6:
            continue
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            pts.append((w.x, w.z, -w.y))
    mn = [min(p[i] for p in pts) for i in range(3)]
    mx = [max(p[i] for p in pts) for i in range(3)]
    return mn, mx, [mx[i] - mn[i] for i in range(3)]


def check(name, size=None, budget=None, tol=0.05):
    """Druckt Maße/Dreiecke und meldet Abweichungen (bricht nicht ab)."""
    rest_pose()
    mn, mx, sz = bounds_g([o for o in bpy.context.scene.objects if not o.name.startswith("smoke")])  # Defekt-Rauch ragt über
    tris = tri_count()
    print(f"[{name}] size B×H×T = {sz[0]:.3f} × {sz[1]:.3f} × {sz[2]:.3f}  "
          f"min={tuple(round(v, 3) for v in mn)} max={tuple(round(v, 3) for v in mx)}  tris={tris}")
    ok = True
    if size:
        for i, (a, b) in enumerate(zip(sz, size)):
            if abs(a - b) > b * tol + 1e-4:
                print(f"  WARN Achse {'XYZ'[i]}: {a:.3f} statt {b:.3f} (±{tol:.0%})")
                ok = False
    if budget and tris > budget:
        print(f"  WARN Budget: {tris} > {budget}")
        ok = False
    for o in bpy.context.scene.objects:
        s = o.scale
        if not o.name.endswith("_glow") and any(abs(v - 1) > 1e-6 for v in s):
            print(f"  WARN Scale != 1: {o.name} {tuple(s)}")
            ok = False
    print(f"[{name}] {'OK' if ok else 'MIT WARNUNGEN'}")
    return ok


def export(name, category):
    """Exportiert die ganze Szene nach game/assets/models/<category>/<name>.glb."""
    roots = [o for o in bpy.context.scene.objects if o.parent is None]
    assert [o.name for o in roots] == [name], f"Genau ein Wurzel-Objekt '{name}' erwartet, gefunden: {[o.name for o in roots]}"
    out = MODELS_DIR / category / f"{name}.glb"
    out.parent.mkdir(parents=True, exist_ok=True)
    rest_pose()
    _no_zero_scale()
    bpy.ops.export_scene.gltf(
        filepath=str(out), export_format="GLB", export_yup=True, export_apply=True,
        export_cameras=False, export_lights=False, use_selection=False,
        export_animations=True, export_animation_mode="NLA_TRACKS",
        export_force_sampling=True, export_frame_range=False,
    )
    print(f"[{name}] exportiert: {out}")
    return out


def preview(name, extra_objs=None, distance=1.0, target=None):
    """Workbench-Render 3/4 von vorn rechts oben nach docs/model-previews/<name>.png.
    Kamera und Licht werden danach wieder entfernt (also NACH export() aufrufen)."""
    s = bpy.context.scene
    rest_pose()  # der glTF-Exporter lässt animierte Objekte in einer Sampling-Pose zurück
    mn, mx, sz = bounds_g()
    c = target or [(mn[i] + mx[i]) / 2 for i in range(3)]
    r = max(sz) * 1.25 * distance
    cam_data = bpy.data.cameras.new("prev_cam")
    cam_data.lens = 50
    cam_data.clip_start = min(0.1, r * 0.05)  # kleine Teile (Clip, Stecker) sonst abgeschnitten
    cam = _link(bpy.data.objects.new("prev_cam", cam_data))
    cam.location = G(c[0] + r * 0.9, c[1] + r * 0.75, c[2] + r * 1.2)
    direction = G(*c) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    s.render.engine = "BLENDER_WORKBENCH"
    sh = s.display.shading
    sh.light = "STUDIO"
    sh.color_type = "MATERIAL"
    sh.show_object_outline = True
    sh.show_cavity = True
    s.world = s.world or bpy.data.worlds.new("prev_world")
    s.world.color = (0.3, 0.3, 0.32)
    s.render.film_transparent = False
    sh.background_type = "WORLD"
    s.render.resolution_x = s.render.resolution_y = 720
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
    s.render.filepath = str(PREVIEW_DIR / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    print(f"[{name}] Vorschau: {s.render.filepath}")


def run(build, name, category, size=None, budget=None, do_preview=True):
    """Standardablauf eines Modellskripts: reset, build(), check, export, preview."""
    reset_scene()
    build()
    check(name, size, budget * BUDGET_FACTOR if budget else None)
    export(name, category)
    if do_preview and "--no-preview" not in sys.argv:
        preview(name)
