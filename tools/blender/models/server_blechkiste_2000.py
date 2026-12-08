import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 7 · servers/server_blechkiste_2000 – geschlossener, sparsamer Server (MODELLE.md 4.2)."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import blechkiste_2000 as bk


def build():
    blau, grau, schw = c.mat("blech_blau"), c.mat("blech_grau"), c.mat("plastik_schwarz")
    root = c.root("server_blechkiste_2000")
    body, lift, R = bk.make_body(root)

    h = 0.5 - bk.FLOOR
    bk.J("shell", [
        c.box("shell", (0.22, h, bk.ZF + 0.232), (0, bk.FLOOR + h / 2, (bk.ZF - 0.232) / 2), blau, body),  # hinten 8 mm kürzer: Platz für Lüfter und Kabel
        bk.front_panel(blau, body, nx=8, ny=12, solid=False),
        *[c.box("slit", (0.002, 0.008, 0.11), (-0.1103, 0.11 + 0.02 * i, -0.06), schw, body) for i in range(4)],
        # Rückseite: Netzteil-Ende mit Buchse und Schalter, Netzwerkbuchse
        c.box("psu_end", (0.075, 0.14, 0.003), (0.0575, 0.41, -0.2330), grau, body),
        c.box("psu_socket", (0.03, 0.022, 0.003), (0.06, 0.375, -0.2350), schw, body),
        c.box("psu_switch", (0.016, 0.022, 0.005), (0.06, 0.44, -0.2360), schw, body, rot=(12, 0, 0)),
        c.box("net_port", (0.02, 0.018, 0.003), (0.072, 0.26, -0.2330), schw, body),
        c.cylinder("fan_hole", 0.037, 0.002, (-0.045, 0.25, -0.2325), schw, body, axis="z", segments=12),
    ])
    # krummes gelbes Netzwerkkabel-Stück, 0,1 m
    c.tube("net_cable", [(0.072, 0.26, -0.2340), (0.078, 0.245, -0.2395), (0.06, 0.215, -0.2390),
                         (0.082, 0.185, -0.2395), (0.07, 0.165, -0.2390)], 0.004, material=c.mat("kaese"),
           parent_obj=body, segments=6, smooth_steps=2)
    bk.feet(body, lift, R, seg=8)
    glows = bk.front_details(body, leds=("power", "disk", "error"), seg=12)
    fan_0 = bk.fan(body, pos=(-0.045, 0.25, -0.2365), seg=10, ring_z=-0.2365)

    c.empty("anchor_altar", (0, 0.47, 0.24), body)
    c.empty("fx_top", (0, 0.50, 0), body)

    key = lambda a, t, **kw: bk.body_key(a, body, lift, t, **kw)
    led = glows["power"]
    with c.Anim("power_on", 0.6) as a:
        key(a, 0)
        key(a, 0.125, scale=(1.05, 0.92, 1.05))                 # ducken
        key(a, 0.25, dy=0.02, scale=(0.97, 1.05, 0.97))         # Hüpfer
        key(a, 0.375, scale=(1.04, 0.95, 1.04))                 # Landung
        key(a, 0.5, scale=(0.99, 1.02, 0.99))
        key(a, 0.6)
        for t, v in [(0, 0), (5 / c.FPS, 1), (0.6, 1)]:         # LED geht bei 0,2 s an und bleibt an
            a.key(led, t, scale=(v,) * 3, interp="CONSTANT")
    with c.Anim("power_off", 0.5) as a:
        key(a, 0)
        key(a, 0.17, scale=(1.03, 0.95, 1.03))
        key(a, 0.35, scale=(0.99, 1.02, 0.99))
        key(a, 0.5)
        for t, v in [(0, 1), (4 / c.FPS, 0), (0.5, 0)]:
            a.key(led, t, scale=(v,) * 3, interp="CONSTANT")
    bk.anim_spin(fan_0)
    bk.anim_blink([glows["disk"]])
    with c.Anim("led_error_blink_loop", 1.0) as a:
        for t, v in [(0, 1), (0.5, 0), (1.0, 1)]:
            a.key(glows["error"], t, scale=(v,) * 3, interp="CONSTANT")
    with c.Anim("crash_shake", 1.0) as a:
        key(a, 0)
        for i in range(1, 12):                                  # starkes Zittern ±3°
            key(a, i / 24, drz=3 if i % 2 else -3, drx=(-1.5, 1, 1.5, -1)[i % 4])
        key(a, 0.5, scale=(1.05, 0.9, 1.05))                    # Anlauf
        key(a, 0.625, dy=0.035, drz=-2, scale=(0.96, 1.07, 0.96))   # Sprung bei 0,6 s
        key(a, 0.75, drz=4, scale=(1.04, 0.94, 1.04))           # landet schief
        key(a, 0.9, drz=-1)
        key(a, 1.0)
    bk.rest_frame()


if __name__ == "__main__":
    c.run(build, "server_blechkiste_2000", "servers", size=(0.22, 0.50, 0.48), budget=1500)
