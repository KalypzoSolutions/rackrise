import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c

# Steckdosenleiste (MODELLE.md 4.4 Nr. 16). Pivot Mitte unten. Stecker und Kabel ragen bewusst ueber die Masse (laut Liste ausgenommen).
SOCK_X = [-0.14, -0.094, -0.048, -0.002, 0.044, 0.09]
TOP = 0.045


def plug(name, x, y, body, cable_pts, col, z=0.0):
    c.box(name, (0.026, 0.026, 0.02), (x, y + 0.013, z), col, body)
    c.tube(name + "_cable", cable_pts, 0.0065, (x, y + 0.026, z), col, body, segments=4, smooth_steps=1)


def build():
    root = c.root("power_strip")
    body = c.parent(c.empty("body", size=0.05), root)
    weiss, schwarz, rot = c.mat("kerze"), c.mat("plastik_schwarz"), c.mat("rot")
    # bauchiger, leicht verbogener Koerper: zwei Haelften mit minimalem Knick
    c.box("strip_a", (0.19, TOP, 0.06), (-0.085, 0, 0), weiss, body, origin="bottom", bevel=0.008, rot=(0, 0, 0.0))
    c.box("strip_b", (0.19, TOP, 0.06), (0.085, 0, 0), weiss, body, origin="bottom", bevel=0.008, rot=(0, 1.5, 0))
    for i, x in enumerate(SOCK_X):
        c.box(f"socket_{i}", (0.034, 0.003, 0.034), (x, TOP + 0.0005, 0), schwarz, body)
    # Schalter + LED
    c.box("switch_base", (0.026, 0.008, 0.03), (0.15, TOP + 0.002, 0), schwarz, body)
    sw = c.box("switch_lever", (0.024, 0.016, 0.028), (0.15, TOP + 0.014, 0), rot, body, rot=(0, 0, -20), bevel=0.003)
    c.led("led_power", "power", 0.005, (0.12, 0.024, 0.03), body, axis="z")
    # Stecker 0 und 2
    plug("plug_0", SOCK_X[0], TOP, body, [(0, 0, 0), (0, 0.016, -0.014), (0.008, 0.014, -0.04), (0.004, -0.004, -0.07)], schwarz)
    plug("plug_1", SOCK_X[2], TOP, body, [(0, 0, 0), (0, 0.016, 0.014), (-0.008, 0.014, 0.04), (0.004, -0.004, 0.07)], schwarz)
    # Mehrfachstecker auf Mehrfachstecker
    ax = SOCK_X[4]
    c.box("adapter", (0.054, 0.032, 0.04), (ax, TOP + 0.016, 0), weiss, body, bevel=0.004)
    c.box("adapter_sock_0", (0.016, 0.003, 0.016), (ax - 0.014, TOP + 0.0335, 0), schwarz, body)
    c.box("adapter_sock_1", (0.016, 0.003, 0.016), (ax + 0.014, TOP + 0.0335, 0), schwarz, body)
    plug("plug_adapter", ax - 0.014, TOP + 0.032, body, [(0, 0, 0), (0, 0.016, 0.012), (-0.01, 0.016, 0.035), (-0.016, 0.0, 0.065)], schwarz)
    c.empty("fx_spark", (ax + 0.014, TOP + 0.036, 0), body, size=0.02)
    c.empty("anchor_stack_top", (0, TOP + 0.002, 0), root, size=0.02)  # Stapeln (D-029): Oberkante der Dosen; am unbewegten Wurzel-Objekt
    # Netzkabel: ringelt sich 0.2 m weg (nach -X)
    pts = [(0, 0, 0), (-0.04, 0, 0.03), (-0.09, 0, 0.05), (-0.12, 0, 0.0), (-0.07, 0, -0.04), (-0.04, 0, -0.01), (-0.06, 0, 0.012), (-0.1, 0, 0.0)]
    c.tube("mains_cable", pts, 0.009, (-0.18, 0.012, 0), schwarz, body, segments=6, smooth_steps=1)
    c.bpy.context.view_layer.update()
    anim(body, sw)
    for o in c.bpy.data.objects:  # Check/Export sollen die Ruhelage sehen
        if o.animation_data:
            for t in o.animation_data.nla_tracks:
                t.mute = True
    c.bpy.context.view_layer.update()


def anim(body, sw):
    with c.Anim("overload_shake", 0.8) as a:
        a.rest(body, 0.0)
        amp = [1.0, -1.0, 0.9, -0.9, 0.7, -0.6, 0.4, -0.3, 0.1]
        for k, m in enumerate(amp):
            f = 2 * (k + 1)
            a.key(body, f / 24, loc=(0.003 * m, 0.0015 * abs(m), 0.002 * -m), rot=(2 * m, 0, 3 * m), scale=(1, 1, 1))
        a.rest(body, 0.8)
        a.rest(sw, 0.0)
        a.rest(sw, 0.15)
        a.key(sw, 0.25, rot=(0, 0, 28))
        a.key(sw, 0.4, rot=(0, 0, 20))
        a.key(sw, 0.7, rot=(0, 0, 20))
        a.rest(sw, 0.8)


_exp = c.export


def _export_keep_pose(name, cat):  # Exporter laesst Objekte in Sampling-Pose zurueck; fuer die Vorschau zuruecksetzen
    snap = {o: (o.location.copy(), o.rotation_quaternion.copy(), o.scale.copy()) for o in c.bpy.data.objects if o.rotation_mode == "QUATERNION"}
    r = _exp(name, cat)
    for o, (l, q, sc) in snap.items():
        o.location, o.rotation_quaternion, o.scale = l, q, sc
    c.bpy.context.view_layer.update()
    return r


c.export = _export_keep_pose
c.run(build, "power_strip", "props", size=(0.36, 0.045, 0.06), budget=600)
