import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 7 · servers/server_blechkiste_2000 – geschlossener, sparsamer Server (MODELLE.md 4.2)."""
sys.path.insert(0, str(Path(__file__).resolve().parent))
import blechkiste_2000 as bk


def build(name="server_blechkiste_2000", outer="blech_blau", extra=None, stack_top=0.504):
    """Geschlossener Server; mit outer/extra auch für Kellerkasten Mini, Blechkiste 3000, Turmbau T6 (MODELLE.md 4.10)."""
    blau, grau, schw = c.mat(outer), c.mat("blech_grau"), c.mat("plastik_schwarz")
    root = c.root(name)
    body, lift, R = bk.make_body(root)

    h, zb = 0.5 - bk.FLOOR, -0.232   # hinten 8 mm kürzer: Platz für Lüfter und Kabel
    bk.J("shell", [
        c.box("shell", (0.22, h, bk.ZC - zb), (0, bk.FLOOR + h / 2, (bk.ZC + zb) / 2), blau, body),
        c.box("front_gap", (0.212, h - 0.008, bk.ZB - bk.ZC), (0, bk.FLOOR + h / 2, (bk.ZB + bk.ZC) / 2), schw, body),
        bk.front_panel(blau, body, nx=6, ny=9),
        *bk.side_details(body, -1, zb, screws=False), *bk.side_details(body, 1, zb, screws=False),
        # Rückseite: Slotblenden, I/O-Blende mit Netzwerkbuchse, Netzteil-Ende mit Buchse und Schalter
        *bk.back_details(body, grau, zb, closed=True),
        bk.slab("psu_end", (0.075, 0.14, 0.003), (0.0575, 0.41, zb - 0.001), grau, body, back=(0, 0, 1)),
        bk.slab("psu_socket", (0.03, 0.022, 0.003), (0.06, 0.375, zb - 0.003), schw, body, back=(0, 0, 1)),
        c.box("psu_switch", (0.016, 0.022, 0.005), (0.06, 0.44, zb - 0.004), schw, body, rot=(12, 0, 0)),
        c.cylinder("fan_hole", 0.037, 0.002, (-0.045, 0.25, zb - 0.0005), schw, body, axis="z", segments=10),
    ])
    bk.feet(body, lift, R, seg=6)
    glows = bk.front_details(body, leds=("power", "disk", "error"), seg=12, rows=3)
    fan_0 = bk.fan(body, pos=(-0.045, 0.25, -0.2375), seg=10, ring_z=-0.238, ring_depth=0.012, plate=grau,
                   square=False, depth=0.01, lean=True)

    c.empty("anchor_altar", (0, 0.47, 0.24), body)
    c.empty("fx_top", (0, 0.50, 0), body)
    c.empty("anchor_stack_top", (0, stack_top, 0), root)  # Stapeln (D-029): Deckel liegt gemessen bei 0,504; am unbewegten Wurzel-Objekt
    bk.jacks(body, zb)  # das echte LAN-Kabel steckt das Spiel hier ein (früher: festes gelbes Kabelstück)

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
    if extra:
        extra(body)
    bk.rest_frame()


if __name__ == "__main__":
    c.run(build, "server_blechkiste_2000", "servers", size=(0.22, 0.50, 0.48), budget=1500)
