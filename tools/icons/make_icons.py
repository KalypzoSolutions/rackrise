"""Erzeugt alle UI-Icons aus docs/UI-ICONS.md als SVG.

python tools/icons/make_icons.py  ->  game/assets/ui/icons/<bereich>/<name>.svg
                                      + docs/ui-icon-preview/index.html (Übersicht, nicht im Repo)
Comic-Stil wie Modelle und Herstellerlogos: dicke Umrisse in Tinte, flache Farben aus Ui.cs, leicht schief.
Keine Schrift im Icon, keine echten Marken (D-003). Prüft am Ende, dass jedes Icon aus docs/UI-ICONS.md da ist.
"""
import importlib.util
import re
from html import escape
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "game" / "assets" / "ui" / "icons"
PREVIEW = ROOT / "docs" / "ui-icon-preview"

# Palette aus game/scripts/Ui.cs, dazu Metall, Holz, Rosa für einzelne Dinge
INK, PAPER, CREAM = "#1E1B2E", "#F7F4EA", "#E6D8B5"
BLUE, ORANGE, GREEN, YELLOW, RED = "#4F7CAC", "#E8742A", "#2E9E5B", "#FFD23F", "#D94A4A"
STEEL, DARK, BROWN, PINK, PURPLE, GOLD = "#B8BCC8", "#4A4760", "#A0673A", "#F2A7B8", "#6A4C93", "#E8B730"

W = 4  # Linienstärke bei 64 px (docs/UI-ICONS.md 1)
S = f'stroke="{INK}" stroke-width="{W}" stroke-linejoin="round" stroke-linecap="round"'

ICONS: dict[str, tuple[str, float]] = {}


def I(name, body, tilt=0.0):
    assert name not in ICONS, name
    ICONS[name] = (body, tilt)


# ---------- Grundformen ----------
def r(x, y, w, h, f, rx=4, sw=W):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{f}" stroke="{INK}" stroke-width="{sw}" stroke-linejoin="round"/>'


def c(cx, cy, rad, f, sw=W):
    return f'<circle cx="{cx}" cy="{cy}" r="{rad}" fill="{f}" stroke="{INK}" stroke-width="{sw}"/>'


def e(cx, cy, rx, ry, f):
    return f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="{f}" {S}/>'


def p(d, f):
    return f'<path d="{d}" fill="{f}" {S}/>'


def ln(d, col=INK, w=W):
    return f'<path d="{d}" fill="none" stroke="{col}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'


def dot(cx, cy, rad, f):
    return f'<circle cx="{cx}" cy="{cy}" r="{rad}" fill="{f}"/>'


def g(body, tf):
    return f'<g transform="{tf}">{body}</g>'


def shine(d):
    return ln(d, PAPER, 3)


# Kleines rundes Abzeichen unten rechts: plus, minus, check, x, dots, left, right, refresh
def badge(kind, f, cx=48, cy=48, rad=12):
    k = {
        "plus": ln(f"M{cx-6} {cy} h12 M{cx} {cy-6} v12", PAPER, 4),
        "minus": ln(f"M{cx-6} {cy} h12", PAPER, 4),
        "check": ln(f"M{cx-6} {cy} l4 5 l8 -10", PAPER, 4),
        "x": ln(f"M{cx-5} {cy-5} l10 10 M{cx+5} {cy-5} l-10 10", PAPER, 4),
        "dots": dot(cx - 5, cy, 2.2, PAPER) + dot(cx, cy, 2.2, PAPER) + dot(cx + 5, cy, 2.2, PAPER),
        "left": ln(f"M{cx+5} {cy} h-10 M{cx-1} {cy-5} l-4 5 l4 5", PAPER, 4),
        "right": ln(f"M{cx-5} {cy} h10 M{cx+1} {cy-5} l4 5 l-4 5", PAPER, 4),
        "refresh": ln(f"M{cx+5} {cy-2} a6 6 0 1 0 -1 6", PAPER, 3.5) + ln(f"M{cx+6} {cy-8} v6 h-6", PAPER, 3.5),
        "power": ln(f"M{cx-4} {cy-4} a6 6 0 1 0 8 0", PAPER, 3.5) + ln(f"M{cx} {cy-7} v6", PAPER, 3.5),
        "disc": f'<circle cx="{cx}" cy="{cy}" r="5" fill="none" stroke="{PAPER}" stroke-width="3" stroke-dasharray="3 3"/>',
        "link": ln(f"M{cx-7} {cy+3} l4 -4 M{cx+7} {cy-3} l-4 4", PAPER, 4),
    }[kind]
    return c(cx, cy, rad, f) + k


def mouse(lit=None, f=YELLOW, side=None):
    body = p("M32 6 C18 6 13 15 13 28 V40 C13 53 21 59 32 59 C43 59 51 53 51 40 V28 C51 15 46 6 32 6 Z", PAPER)
    if lit == "left":
        body += p("M32 6 C18 6 13 15 13 28 H32 Z", f)
    if lit == "right":
        body += p("M32 6 C46 6 51 15 51 28 H32 Z", f)
    body += ln("M32 6 V28 M13 28 H51")
    body += r(29, 13, 6, 10, f if lit == "middle" else CREAM, rx=3)
    if side:
        body += r(9, 32 if side == "back" else 22 - 4, 6, 9, f, rx=3, sw=3)
    return body


def hand_point():
    # Zeigefinger nach oben, Faust darunter
    return (r(25, 8, 11, 28, PAPER, rx=5.5) + p("M16 34 q0 -6 6 -6 h20 q8 0 8 8 v10 q0 12 -14 12 h-6 q-14 0 -14 -12 z", PAPER)
            + ln("M24 34 v6 M32 34 v6 M40 34 v6", INK, 3))


def box(x, y, w, h, f=CREAM):
    return r(x, y, w, h, f, rx=3) + ln(f"M{x + w/2} {y} v{h*0.45}", ORANGE, 5)


def arrow_up(cx, y1, y2, col=GREEN):
    return ln(f"M{cx} {y2} V{y1} M{cx-8} {y1+8} L{cx} {y1} L{cx+8} {y1+8}", col, 6)


def arrow_down(cx, y1, y2, col=GREEN):
    return ln(f"M{cx} {y1} V{y2} M{cx-8} {y2-8} L{cx} {y2} L{cx+8} {y2-8}", col, 6)


def circ_arrow(col=ORANGE, cx=32, cy=32, rad=18, ccw=False):
    if ccw:
        return ln(f"M{cx-rad*0.7} {cy-rad*0.7} A{rad} {rad} 0 1 0 {cx+rad} {cy}", col, 6) + p(f"M{cx-rad*0.7-9} {cy-rad*0.7-1} l12 -4 l-2 12 z", col)
    return ln(f"M{cx+rad*0.7} {cy-rad*0.7} A{rad} {rad} 0 1 1 {cx-rad} {cy}", col, 6) + p(f"M{cx+rad*0.7+9} {cy-rad*0.7-1} l-12 -4 l2 12 z", col)


def magnifier(inner="", f=PAPER):
    return ln("M40 40 L56 56", INK, 9) + ln("M41 41 L55 55", BROWN, 5) + c(27, 27, 17, f) + inner + shine("M17 22 q3 -6 9 -7")


def plug():
    return (ln("M32 46 C32 56 20 54 16 60") + r(25, 6, 5, 12, STEEL, rx=2) + r(34, 6, 5, 12, STEEL, rx=2)
            + p("M18 18 h28 v12 q0 16 -14 16 q-14 0 -14 -16 z", ORANGE))


def rj45():
    return (ln("M32 50 C32 58 22 56 18 62", BLUE) + p("M18 12 h28 v26 h-28 z", "#BFDCF2")
            + r(24, 38, 16, 12, BLUE, rx=2) + "".join(ln(f"M{x} 14 v8", GOLD, 3) for x in (23, 28, 33, 38, 43)[:4])
            + p("M24 26 h16 l-3 8 h-10 z", "#9CC3E4"))


def power_sym(col=PAPER, cx=32, cy=32, s=1.0):
    return ln(f"M{cx-8*s} {cy-7*s} A{11*s} {11*s} 0 1 0 {cx+8*s} {cy-7*s}", col, 5) + ln(f"M{cx} {cy-14*s} v12", col, 5)


def server(y=22, h=20, led=GREEN):
    return (r(6, y, 52, h, STEEL, rx=3) + r(10, y + 4, 14, h - 8, DARK, rx=2) + r(26, y + 4, 14, h - 8, DARK, rx=2)
            + c(50, y + h / 2, 3.5, led, sw=2.5))


def star(cx, cy, ro, ri, f):
    import math
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        rad = ro if i % 2 == 0 else ri
        pts.append(f"{cx + rad * math.cos(a):.1f},{cy + rad * math.sin(a):.1f}")
    return f'<polygon points="{" ".join(pts)}" fill="{f}" {S}/>'


def gear(cx, cy, ro, ri, n, f, hole=PAPER):
    import math
    pts = []
    for i in range(n * 2):
        a0 = i * math.pi / n
        rad = ro if i % 2 == 0 else ri
        for da in (-0.22, 0.22):
            a = a0 + da * math.pi / n
            pts.append(f"{cx + rad * math.cos(a):.1f},{cy + rad * math.sin(a):.1f}")
    return f'<polygon points="{" ".join(pts)}" fill="{f}" {S}/>' + c(cx, cy, ro * 0.32, hole)


def fan_blades(cx, cy, rad, f=STEEL):
    return "".join(g(e(cx, cy - rad * 0.5, rad * 0.28, rad * 0.5, f), f"rotate({a} {cx} {cy})") for a in (0, 120, 240)) + c(cx, cy, rad * 0.2, DARK, sw=3)


def triangle(f, mark=INK):
    return p("M32 7 L58 54 H6 Z", f) + ln("M32 23 V38", mark, 6) + dot(32, 46, 3.5, mark)


def bubble(f=PAPER, x=6, y=8, w=52, h=36):
    return p(f"M{x+8} {y} H{x+w-8} Q{x+w} {y} {x+w} {y+8} V{y+h-8} Q{x+w} {y+h} {x+w-8} {y+h} H{x+26} L{x+14} {y+h+10} V{y+h} "
             f"H{x+8} Q{x} {y+h} {x} {y+h-8} V{y+8} Q{x} {y} {x+8} {y} Z", f)


def monitor(screen=BLUE):
    return r(18, 48, 28, 7, DARK, rx=3) + r(28, 40, 8, 10, DARK, rx=1) + r(6, 8, 52, 36, DARK, rx=5) + r(11, 13, 42, 26, screen, rx=2)


def disk(x, y, s=1.0, f=STEEL):
    return g(r(0, 0, 30, 38, f, rx=3) + c(15, 16, 10, "#DDE1EA", sw=3) + dot(15, 16, 2.5, INK) + ln("M24 32 L18 20", INK, 3), f"translate({x} {y}) scale({s})")


def puzzle(f):
    return p("M10 20 H24 A6 6 0 1 1 36 20 H48 V32 A6 6 0 1 1 48 44 V56 H10 Z", f)


def window(f=PAPER):
    return r(6, 10, 52, 44, f, rx=6) + p("M6 16 q0 -6 6 -6 h40 q6 0 6 6 v6 h-52 z", BLUE)


def heart(f):
    return p("M32 54 C10 40 6 28 10 20 C14 11 26 10 32 20 C38 10 50 11 54 20 C58 28 54 40 32 54 Z", f)


def cart(f=STEEL):
    return (ln("M4 12 H12 L20 42 H50 L56 20 H15") + p("M15 20 H56 L50 42 H20 Z", f)
            + c(24, 52, 5, DARK, sw=3) + c(46, 52, 5, DARK, sw=3))


def tab(f=PAPER):
    return p("M6 52 L13 18 Q14 12 20 12 H44 Q50 12 51 18 L58 52 Z", f)


def gauge(angle, col):
    return (p("M8 46 A24 24 0 0 1 56 46 Z", PAPER) + ln("M14 40 A18 18 0 0 1 22 30", RED, 5) + ln("M26 26 A18 18 0 0 1 38 26", ORANGE, 5)
            + ln("M42 30 A18 18 0 0 1 50 40", GREEN, 5) + g(ln("M32 46 V24", INK, 5), f"rotate({angle} 32 46)") + c(32, 46, 5, col))


# ---------- HUD ----------
I("hud/money",
  "".join(r(12, y, 40, 10, YELLOW, rx=5) for y in (44, 35, 26)) + e(32, 20, 20, 10, YELLOW)
  + f'<ellipse cx="32" cy="20" rx="10" ry="4.5" fill="none" stroke="{ORANGE}" stroke-width="3"/>' + shine("M20 15 q4 -3 9 -3"), -4)
I("hud/clock",
  ln("M16 54 l5 -6 M48 54 l-5 -6") + c(18, 14, 8, ORANGE) + c(46, 14, 8, ORANGE) + c(32, 34, 21, PAPER)
  + ln("M32 34 V21 M32 34 L41 39", INK, 4) + dot(32, 34, 3, INK), 5)
I("hud/night", p("M38 8 A24 24 0 1 0 56 42 A19 19 0 0 1 38 8 Z", YELLOW) + star(16, 16, 7, 3, PAPER), -6)
I("hud/energy",
  ln("M24 6 q-4 5 0 10 M34 4 q-4 6 0 12", STEEL, 3.5) + p("M12 22 H46 V46 Q46 58 34 58 H24 Q12 58 12 46 Z", ORANGE)
  + ln("M46 28 h4 q8 0 8 8 q0 8 -8 8 h-4") + shine("M18 28 v14"), 4)
I("hud/reputation",
  p("M20 34 L12 58 L22 53 L27 61 L32 38 Z", BLUE) + p("M44 34 L52 58 L42 53 L37 61 L32 38 Z", RED)
  + c(32, 26, 19, YELLOW) + star(32, 26, 11, 5, ORANGE), -3)
I("hud/crosshair", c(32, 32, 7, PAPER))
I("hud/crosshair_use",
  ln("M10 22 V10 H22 M42 10 H54 V22 M54 42 V54 H42 M22 54 H10 V42", YELLOW, 8) + ln("M10 22 V10 H22 M42 10 H54 V22 M54 42 V54 H42 M22 54 H10 V42", INK, 3)
  + c(32, 32, 6, PAPER))
I("hud/crosshair_grab",
  "".join(r(x, 14, 9, 18, PAPER, rx=4.5) for x in (14, 23, 32, 41)) + p("M12 28 H52 V40 Q52 56 34 56 H28 Q12 56 12 40 Z", PAPER)
  + ln("M18 28 h28", INK, 3), -5)
I("hud/statement",
  p("M12 6 H52 V56 l-5 -4 l-5 4 l-5 -4 l-5 4 l-5 -4 l-5 4 l-5 -4 l-5 4 Z", PAPER)
  + ln("M20 16 H44 M20 25 H38 M20 34 H44", DARK, 3.5) + c(42, 44, 7, GREEN, sw=3), 4)
I("hud/save",
  p("M8 8 H46 L56 18 V56 H8 Z", BLUE) + r(18, 8, 24, 16, STEEL, rx=1) + r(34, 11, 5, 10, DARK, rx=1) + r(15, 34, 34, 22, PAPER, rx=2)
  + ln("M21 42 H43 M21 49 H37", DARK, 3), -3)

# ---------- Eingabe ----------
I("input/mouse_left", mouse("left"))
I("input/mouse_right", mouse("right"))
I("input/mouse_right_hold", mouse("right") + badge("dots", ORANGE, 50, 50, 11))
I("input/mouse_middle", mouse("middle"))
I("input/mouse_wheel", mouse("middle") + ln("M57 12 v10 M53 16 l4 -4 l4 4 M57 46 v10 M53 52 l4 4 l4 -4", INK, 3))
I("input/mouse_back", mouse(side="back") + badge("left", BLUE, 50, 50, 11))
I("input/mouse_forward", mouse(side="forward") + badge("right", BLUE, 50, 50, 11))
I("input/mouse_drag", g(mouse("left"), "translate(18 6) scale(0.8)") + ln("M4 26 H16 M8 36 H18 M4 46 H16", DARK, 4))
I("input/mouse_double", g(mouse("left"), "translate(12 10) scale(0.82)") + ln("M6 14 q2 -6 8 -8 M4 4 q4 -2 8 -2", ORANGE, 4) + ln("M3 22 q0 -5 3 -7", ORANGE, 4))
I("input/key", r(8, 8, 48, 48, CREAM, rx=10) + r(13, 11, 38, 36, PAPER, rx=8))
I("input/key_wide", r(4, 16, 56, 34, CREAM, rx=9) + r(8, 19, 48, 24, PAPER, rx=7))

# ---------- Aktionen ----------
I("action/use", hand_point() + ln("M20 10 l-6 -4 M42 10 l6 -4 M30 2 v-2", ORANGE, 4), -6)
I("action/pick_up", box(14, 32, 36, 26) + arrow_up(32, 4, 26), 3)
I("action/place", ln("M6 58 H58", DARK, 5) + box(14, 30, 36, 24) + arrow_down(32, 2, 24), -3)
I("action/rotate", r(22, 22, 20, 20, CREAM, rx=3) + circ_arrow(ORANGE, 32, 32, 22))
I("action/power_plug", plug() + ln("M48 36 l6 -8 h-5 l5 -8", YELLOW, 4), -6)
I("action/power_unplug", plug() + badge("x", RED), -6)
I("action/net_plug", rjx := rj45(), 4)
I("action/net_unplug", rjx + badge("x", RED), 4)
I("action/power_button", c(32, 32, 25, GREEN) + power_sym())
I("action/open_case",
  r(8, 14, 34, 44, BLUE, rx=3) + p("M24 10 L50 4 L56 46 L30 52 Z", STEEL)
  + g(r(28, -3, 8, 22, ORANGE, rx=3) + ln("M32 19 V40", STEEL, 5), "rotate(35 32 30)"), 0)
I("action/info", c(32, 32, 25, BLUE) + ln("M32 29 V46", PAPER, 7) + dot(32, 19, 4.5, PAPER))
I("action/find_spare",
  magnifier(r(19, 21, 16, 12, GREEN, rx=2, sw=3) + ln("M21 36 v3 M27 36 v3 M33 36 v3 M21 18 v-3 M27 18 v-3 M33 18 v-3", INK, 2.5)), -4)
I("action/cable_clip", ln("M4 40 C16 40 20 30 32 32 S50 42 60 38", ORANGE, 8) + ln("M4 40 C16 40 20 30 32 32 S50 42 60 38", INK, 2)
  + p("M22 26 h20 v14 h-5 v-8 h-10 v8 h-5 z", PAPER) + dot(32, 22, 3, DARK))
I("action/cancel", c(32, 32, 25, RED) + ln("M22 22 L42 42 M42 22 L22 42", PAPER, 7))
I("action/inspect", p("M4 32 Q32 4 60 32 Q32 60 4 32 Z", PAPER) + c(32, 32, 12, BLUE) + dot(32, 32, 5, INK) + dot(36, 28, 2.5, PAPER))

# ---------- Werkbank ----------
I("bench/screw",
  p("M26 38 h12 l-2 18 l-4 5 l-4 -5 z", STEEL) + ln("M27 44 l10 -2 M27 50 l9 -2", INK, 3) + e(32, 27, 22, 15, STEEL)
  + ln("M22 27 h20 M32 20 v14", INK, 5) + shine("M16 22 q4 -6 12 -7"), 8)
I("bench/cable", ln("M14 20 C14 44 50 20 50 46", ORANGE, 8) + ln("M14 20 C14 44 50 20 50 46", INK, 2)
  + r(6, 6, 16, 14, DARK, rx=2) + r(42, 44, 16, 14, DARK, rx=2) + ln("M10 10 h8 M46 52 h8", GOLD, 3), -4)
I("bench/panel", r(8, 8, 30, 48, BLUE, rx=3) + p("M26 12 L52 6 L56 52 L30 58 Z", STEEL) + c(48, 14, 3.5, DARK, sw=2.5) + c(52, 48, 3.5, DARK, sw=2.5)
  + ln("M38 30 h12 M46 25 l5 5 l-5 5", ORANGE, 4))
I("bench/lever", r(10, 26, 36, 32, DARK, rx=3) + r(16, 32, 24, 20, GOLD, rx=2) + ln("M46 54 V12", STEEL, 7) + ln("M46 54 V12", INK, 2)
  + c(46, 10, 5, RED) + arrow_down(56, 14, 40, ORANGE))
I("bench/paste", g(r(22, 2, 16, 36, PAPER, rx=3) + r(25, 38, 10, 8, STEEL, rx=1) + ln("M22 14 h16", BLUE, 4), "rotate(30 30 24)")
  + e(36, 54, 11, 6, STEEL))
I("bench/cooler", "".join(r(x, 40, 6, 18, STEEL, rx=1, sw=3) for x in (8, 17, 26, 35, 44, 53)) + c(32, 24, 19, DARK) + fan_blades(32, 24, 16, "#9CC3E4"))
I("bench/io_shield", r(4, 16, 56, 32, STEEL, rx=3) + r(10, 22, 10, 8, DARK, rx=1) + r(10, 34, 10, 8, DARK, rx=1) + r(24, 22, 8, 20, DARK, rx=1)
  + r(36, 24, 16, 9, BLUE, rx=1) + c(41, 40, 3, GREEN, sw=2) + c(48, 40, 3, PINK, sw=2), -4)
I("bench/remove", r(14, 34, 36, 22, GREEN, rx=3) + r(24, 39, 16, 12, DARK, rx=2) + arrow_up(32, 4, 28, ORANGE))
I("bench/warning", triangle(YELLOW))
I("bench/screwdriver", g(r(26, 2, 12, 28, ORANGE, rx=5) + ln("M29 8 v16 M35 8 v16", "#C25A18", 2.5) + ln("M32 30 V54", STEEL, 7) + ln("M32 30 V54", INK, 2) + p("M28 54 h8 l-4 7 z", STEEL), "rotate(35 32 32)"))
I("bench/drill", r(8, 14, 34, 18, YELLOW, rx=7) + p("M18 30 h14 l4 18 h-14 z", YELLOW) + r(14, 46, 26, 12, DARK, rx=3)
  + r(42, 17, 8, 12, DARK, rx=2) + ln("M50 23 H60", STEEL, 5) + ln("M50 23 H60", INK, 1.5) + c(16, 23, 3, ORANGE, sw=2), -5)
I("bench/magnet_bit", p("M10 8 h14 v24 a8 8 0 0 0 16 0 v-24 h14 v24 a22 22 0 0 1 -44 0 z", RED) + r(10, 8, 14, 10, STEEL, rx=1) + r(40, 8, 14, 10, STEEL, rx=1)
  + ln("M54 44 l-10 10", STEEL, 6) + ln("M54 44 l-10 10", INK, 2), 6)
I("bench/dust", c(20, 40, 12, "#C9C4B8") + c(36, 32, 15, "#D8D3C6") + c(48, 44, 10, "#C9C4B8") + ln("M10 52 H56", INK, 4)
  + ln("M14 14 l4 4 M18 14 l-4 4 M50 10 l3 3 M53 10 l-3 3", DARK, 2.5))
I("bench/next_step", r(6, 6, 52, 52, YELLOW, rx=12) + p("M20 18 L40 32 L20 46 Z", INK) + r(42, 18, 6, 28, INK, rx=2, sw=0))
I("bench/reset_view", circ_arrow(BLUE, 32, 32, 20, ccw=True) + c(32, 32, 7, YELLOW))
I("bench/zoom", magnifier(ln("M19 27 H35 M27 19 V35", INK, 5)))

# ---------- Teile ----------
I("part/case", r(14, 4, 36, 56, BLUE, rx=4) + r(20, 10, 24, 7, DARK, rx=2) + r(20, 20, 24, 7, DARK, rx=2) + c(32, 48, 4, GREEN, sw=2.5), -4)
I("part/board", r(6, 6, 52, 52, GREEN, rx=3) + r(14, 14, 18, 18, STEEL, rx=2) + "".join(r(38, y, 14, 4, DARK, rx=1, sw=2) for y in (14, 22, 30))
  + r(14, 40, 38, 6, DARK, rx=1, sw=2.5) + ln("M14 52 h20", GOLD, 3), 3)
I("part/cpu", "".join(ln(f"M{x} 6 v6 M{x} 52 v6", GOLD, 3) for x in (18, 26, 34, 42))
  + "".join(ln(f"M6 {y} h6 M52 {y} h6", GOLD, 3) for y in (18, 26, 34, 42))
  + r(12, 12, 40, 40, STEEL, rx=5) + r(20, 20, 24, 24, "#DDE1EA", rx=3) + p("M14 50 v-8 l8 8 z", GOLD), 5)
I("part/ram", r(4, 20, 56, 22, GREEN, rx=2) + "".join(r(x, 24, 8, 10, DARK, rx=1, sw=2) for x in (8, 19, 37, 48))
  + "".join(ln(f"M{x} 46 v4", GOLD, 3) for x in range(8, 58, 5)) + ln("M4 42 H60", INK, 3), -6)
I("part/disk", disk(17, 12, 1.0), 4)
I("part/psu", r(6, 12, 52, 42, DARK, rx=4) + c(24, 33, 14, STEEL) + ln("M15 33 h18 M24 24 v18 M18 27 l12 12 M30 27 l-12 12", DARK, 2)
  + r(44, 18, 10, 12, PAPER, rx=2, sw=3) + p("M50 36 l-4 8 h4 l-3 8", YELLOW), -3)
I("part/nic", r(6, 14, 46, 30, GREEN, rx=2) + r(52, 8, 6, 44, STEEL, rx=1, sw=3) + r(38, 20, 12, 12, DARK, rx=1, sw=3) + r(14, 20, 12, 12, STEEL, rx=1, sw=3)
  + "".join(ln(f"M{x} 44 v6", GOLD, 3) for x in (12, 18, 24, 30, 36)), 4)
I("part/kit", p("M6 24 L32 14 L58 24 V50 L32 60 L6 50 Z", CREAM) + ln("M6 24 L32 34 L58 24 M32 34 V60") + ln("M19 19 L45 29", ORANGE, 5)
  + r(38, 38, 14, 8, BLUE, rx=1, sw=2.5), -3)

# ---------- Geräte ----------
I("device/server", server(16, 14) + server(34, 14, YELLOW))
I("device/power_strip", r(2, 22, 60, 22, PAPER, rx=6) + "".join(c(x, 33, 6, CREAM, sw=3) + dot(x - 2, 33, 1.3, INK) + dot(x + 2, 33, 1.3, INK) for x in (14, 28, 42))
  + r(50, 27, 8, 12, RED, rx=2, sw=3) + ln("M2 33 C-2 46 8 56 4 62", INK, 4), -5)
I("device/router", ln("M16 30 L10 6 M48 30 L54 6", DARK, 5) + dot(10, 6, 3.5, DARK) + dot(54, 6, 3.5, DARK) + r(6, 28, 52, 22, BLUE, rx=6)
  + "".join(c(x, 39, 3, GREEN, sw=2) for x in (16, 26, 36)) + ln("M10 50 v6 M54 50 v6", INK, 4))
I("device/switch", r(2, 20, 60, 26, STEEL, rx=4) + "".join(r(x, 26, 7, 8, DARK, rx=1, sw=2) for x in (7, 17, 27, 37, 47))
  + "".join(dot(x + 3.5, 39, 2, GREEN) for x in (7, 17, 27, 37, 47)), 3)
I("device/wall_socket", r(8, 8, 48, 48, PAPER, rx=8) + c(32, 32, 16, CREAM) + dot(26, 32, 3, INK) + dot(38, 32, 3, INK) + ln("M32 17 v4 M32 43 v4", STEEL, 3))
I("device/fuse_box", r(10, 4, 44, 56, STEEL, rx=4) + r(16, 12, 32, 40, DARK, rx=2) + "".join(r(x, 20, 6, 24, PAPER, rx=1, sw=2) + r(x, 22, 6, 8, (GREEN, GREEN, RED)[i], rx=1, sw=2)
  for i, x in enumerate((19, 29, 39))), -3)
I("device/fan", ln("M32 44 V58 M20 58 H44", DARK, 6) + c(32, 26, 21, "#DDE1EA") + fan_blades(32, 26, 18, BLUE)
  + f'<circle cx="32" cy="26" r="21" fill="none" stroke="{INK}" stroke-width="2" stroke-dasharray="2 4"/>', 4)
I("device/air_conditioner", r(4, 12, 56, 28, PAPER, rx=6) + ln("M10 32 H54 M12 36 H52", STEEL, 3) + c(48, 20, 2.5, GREEN, sw=2)
  + ln("M20 46 q-2 6 0 12 M32 46 q-2 6 0 12 M44 46 q-2 6 0 12", "#9CC3E4", 3.5))
I("device/garage_door", p("M4 26 L32 6 L60 26 V58 H4 Z", ORANGE) + r(12, 28, 40, 30, STEEL, rx=1)
  + ln("M12 36 H52 M12 43 H52 M12 50 H52", DARK, 2.5), -2)
I("device/coffee_machine", r(10, 4, 44, 14, DARK, rx=4) + r(10, 16, 12, 40, DARK, rx=2) + r(8, 54, 48, 6, DARK, rx=2)
  + p("M28 30 H50 V46 Q50 54 42 54 H36 Q28 54 28 46 Z", "#9CC3E4") + p("M29 40 H49 V46 Q49 53 42 53 H36 Q29 53 29 46 Z", BROWN)
  + dot(46, 11, 3, RED), 3)
I("device/bed", r(4, 30, 56, 14, BLUE, rx=5) + r(8, 22, 18, 10, PAPER, rx=5) + ln("M6 44 v12 M58 44 v12", BROWN, 6) + ln("M6 18 v38", BROWN, 6)
  + ln("M38 12 h8 l-8 8 h8 M48 4 h6 l-6 6 h6", BLUE, 3), -2)
I("device/laptop", p("M12 10 H52 V42 H12 Z", DARK) + r(16, 14, 32, 24, BLUE, rx=2) + p("M4 46 H60 L56 54 H8 Z", STEEL)
  + c(32, 26, 5, YELLOW, sw=2.5), 4)

# ---------- Zustände und Alarme ----------
I("state/wear_ok", gauge(55, GREEN))
I("state/wear_worn", gauge(0, ORANGE))
I("state/wear_broken", gauge(-60, RED) + ln("M20 10 l6 8 l-4 4 l6 8", RED, 3))
I("state/off", server(16, 22, RED) + badge("power", RED))
I("state/booting", server(16, 22, YELLOW) + badge("refresh", YELLOW))
I("state/no_os", server(16, 22, YELLOW) + badge("disc", ORANGE))
I("state/no_net", server(16, 22, GREEN) + badge("link", ORANGE))
I("state/running", server(16, 22, GREEN) + badge("check", GREEN))
I("state/raid_degraded", disk(4, 10, 0.95) + disk(32, 10, 0.95) + badge("x", RED, 48, 48))
I("state/rebuild", disk(4, 10, 0.95) + disk(32, 10, 0.95) + badge("refresh", BLUE, 48, 48))
I("alert/info", c(32, 32, 25, BLUE) + ln("M32 29 V46", PAPER, 7) + dot(32, 19, 4.5, PAPER), -4)
I("alert/warning", triangle(ORANGE, PAPER), 3)
I("alert/critical", p("M22 6 H42 L58 22 V42 L42 58 H22 L6 42 V22 Z", RED) + ln("M32 17 V36", PAPER, 7) + dot(32, 46, 4.5, PAPER), -3)
I("alert/temperature", r(24, 4, 16, 40, PAPER, rx=8) + c(32, 48, 12, RED) + ln("M32 48 V18", RED, 7) + ln("M44 12 h8 M44 22 h6 M44 32 h8", DARK, 3), 4)
I("alert/power", p("M38 4 L12 36 H30 L24 60 L52 26 H34 Z", YELLOW), -4)
I("alert/fuse", r(14, 8, 36, 48, STEEL, rx=4) + r(24, 18, 16, 28, DARK, rx=2) + r(24, 34, 16, 12, RED, rx=2, sw=3)
  + ln("M6 14 l6 4 M4 26 h7 M56 12 l-5 5", ORANGE, 3.5), 3)
I("state/ok", c(32, 32, 25, GREEN) + ln("M20 32 l8 9 l16 -18", PAPER, 7))
I("state/fail", c(32, 32, 25, RED) + ln("M22 22 L42 42 M42 22 L22 42", PAPER, 7))
I("state/altar", r(14, 46, 36, 12, BROWN, rx=2) + r(24, 22, 16, 24, PAPER, rx=2) + ln("M32 22 v-4", INK, 2.5)
  + p("M32 4 C38 10 38 16 32 18 C26 16 26 10 32 4 Z", YELLOW) + ln("M10 30 l-4 -2 M54 30 l4 -2 M12 20 l-4 -4 M52 20 l4 -4", ORANGE, 3))

# ---------- Garagix Desktop ----------
I("os/logo", p("M6 28 L32 6 L58 28 V58 H6 Z", ORANGE) + r(16, 32, 32, 26, STEEL, rx=1) + ln("M16 40 H48 M16 48 H48", DARK, 2.5)
  + gear(32, 20, 9, 6.5, 8, YELLOW, ORANGE), -3)
I("app/console",
  r(6, 10, 52, 44, INK, rx=7) + r(6, 10, 52, 11, BLUE, rx=5) + dot(14, 15.5, 2, PAPER) + dot(21, 15.5, 2, PAPER)
  + ln("M15 30 l9 7 l-9 7", GREEN, 5) + ln("M29 44 H42", PAPER, 5), 3)
I("app/browser", ln("M4 52 q8 -8 16 0 t16 0 t16 0 t12 0", BLUE, 6)
  + g(e(32, 28, 10, 26, YELLOW) + ln("M32 4 V52", ORANGE, 4) + ln("M32 4 V52", INK, 1.5), "rotate(40 32 28)"), 0)
I("app/mail", ln("M32 58 V40", BROWN, 7) + p("M10 40 V24 A12 12 0 0 1 22 12 H44 A12 12 0 0 1 56 24 V40 Z", BLUE)
  + ln("M22 12 A12 12 0 0 1 34 24 V40") + ln("M48 18 V6 h8 v6 h-8", RED, 4), -4)
I("app/watchdog", e(14, 30, 8, 16, BROWN) + e(50, 30, 8, 16, BROWN) + c(32, 32, 20, "#D9A066") + e(32, 44, 10, 8, CREAM)
  + dot(25, 29, 3.5, INK) + dot(39, 29, 3.5, INK) + e(32, 40, 5, 3.5, INK) + ln("M32 44 v3", INK, 3), 4)
I("app/chat", bubble(YELLOW) + dot(20, 25, 3.5, INK) + dot(32, 25, 3.5, INK) + dot(44, 25, 3.5, INK), -3)
I("app/server_list", r(6, 6, 52, 52, PAPER, rx=6) + "".join(r(12, y, 40, 11, STEEL, rx=2, sw=3) + c(46, y + 5.5, 2.5, col, sw=2)
  for y, col in ((12, GREEN), (27, GREEN), (42, YELLOW))))
I("app/contracts", p("M12 6 H52 V58 H12 Z", PAPER) + r(22, 2, 20, 9, STEEL, rx=3, sw=3)
  + "".join(dot(20, y, 3, col) + ln(f"M27 {y} H44", STEEL, 4) for y, col in ((22, GREEN), (34, GREEN), (46, YELLOW))), 3)
I("app/trash", p("M14 18 H50 L46 58 H18 Z", STEEL) + r(10, 12, 44, 7, STEEL, rx=3) + r(26, 6, 12, 6, STEEL, rx=2, sw=3)
  + ln("M25 26 l1 24 M32 26 v24 M39 26 l-1 24", DARK, 3), 3)
I("app/trash_full", p("M14 18 H50 L46 58 H18 Z", STEEL) + c(24, 14, 8, PAPER, sw=3) + c(38, 10, 7, CREAM, sw=3)
  + r(10, 18, 44, 7, STEEL, rx=3) + ln("M25 30 l1 22 M32 30 v22 M39 30 l-1 22", DARK, 3), -4)
I("app/settings", gear(32, 32, 26, 19, 8, STEEL), 10)
I("app/overview", r(6, 6, 24, 24, YELLOW, rx=5) + r(34, 6, 24, 24, BLUE, rx=5) + r(6, 34, 24, 24, GREEN, rx=5) + r(34, 34, 24, 24, ORANGE, rx=5), -3)
I("app/shop", p("M10 22 H54 L50 58 H14 Z", ORANGE) + ln("M22 28 V18 a10 10 0 0 1 20 0 V28") + dot(22, 28, 3, INK) + dot(42, 28, 3, INK), 4)
I("app/files", p("M6 16 q0 -6 6 -6 h14 l6 6 h20 q6 0 6 6 v4 h-52 z", GOLD) + r(6, 22, 52, 34, YELLOW, rx=5) + ln("M14 32 H34", ORANGE, 4), -2)
I("app/editor", p("M12 6 H42 L52 16 V58 H12 Z", PAPER) + p("M42 6 V16 H52", CREAM) + ln("M19 26 H44 M19 35 H44 M19 44 H34", STEEL, 4)
  + g(r(-4, -18, 8, 30, ORANGE, rx=2, sw=3) + p("M-4 12 L0 20 L4 12 Z", CREAM), "translate(48 40) rotate(35)"), 2)
I("app/calculator", r(12, 4, 40, 56, DARK, rx=6) + r(18, 10, 28, 12, GREEN, rx=2, sw=3)
  + "".join(r(18 + 10 * (i % 3), 28 + 10 * (i // 3), 8, 7, ORANGE if i % 3 == 2 else PAPER, rx=2, sw=2.5) for i in range(9)), 3)
I("app/task_manager", window() + ln("M12 44 L22 34 L30 40 L40 26 L52 32", GREEN, 5) + ln("M12 50 H52", STEEL, 3), -2)
I("os/folder", p("M6 16 q0 -6 6 -6 h14 l6 6 h20 q6 0 6 6 v4 h-52 z", GOLD) + r(6, 22, 52, 34, YELLOW, rx=5))
I("os/file", p("M14 6 H40 L50 16 V58 H14 Z", PAPER) + p("M40 6 V16 H50", CREAM) + ln("M21 28 H43 M21 37 H43 M21 46 H35", STEEL, 4))
I("os/restore", r(20, 8, 36, 32, PAPER, rx=5) + r(8, 22, 36, 32, PAPER, rx=5) + p("M8 28 q0 -6 6 -6 h24 q6 0 6 6 v2 h-36 z", BLUE))
I("os/delivery", p("M6 24 L32 14 L58 24 V50 L32 60 L6 50 Z", CREAM) + ln("M6 24 L32 34 L58 24 M32 34 V60") + ln("M19 19 L45 29", ORANGE, 5)
  + ln("M38 44 l6 -2 M38 50 l10 -4", DARK, 3), 4)
I("os/pause", r(16, 10, 11, 44, BLUE, rx=3) + r(37, 10, 11, 44, BLUE, rx=3))
I("os/stand_up", r(10, 28, 30, 8, BROWN, rx=3) + ln("M14 36 V56 M36 36 V56 M36 28 V8", BROWN, 6) + ln("M14 36 V56 M36 36 V56 M36 28 V8", INK, 1.5)
  + arrow_up(52, 8, 46, GREEN))
I("os/shutdown", c(32, 32, 25, RED) + power_sym())
I("os/popout", r(6, 18, 40, 40, PAPER, rx=5) + p("M6 24 q0 -6 6 -6 h28 q6 0 6 6 v4 h-40 z", BLUE) + ln("M30 34 L56 8 M40 8 H56 V24", ORANGE, 6))
I("os/minimize", ln("M14 46 H50", INK, 9) + ln("M14 46 H50", YELLOW, 4))
I("os/maximize", r(12, 12, 40, 40, PAPER, rx=5) + p("M12 18 q0 -6 6 -6 h28 q6 0 6 6 v4 h-40 z", BLUE))
I("os/close", r(8, 8, 48, 48, RED, rx=10) + ln("M22 22 L42 42 M42 22 L22 42", PAPER, 7))
I("os/search", magnifier())
I("os/network", r(8, 40, 10, 16, GREEN, rx=2) + r(27, 28, 10, 28, GREEN, rx=2) + r(46, 12, 10, 44, GREEN, rx=2))
I("os/volume", p("M6 24 H18 L32 10 V54 L18 40 H6 Z", PAPER) + ln("M40 24 q6 8 0 16 M48 16 q12 16 0 32", BLUE, 5))

# ---------- Browser ----------
I("web/back", p("M30 8 L6 32 L30 56 V42 H58 V22 H30 Z", BLUE))
I("web/forward", p("M34 8 L58 32 L34 56 V42 H6 V22 H34 Z", BLUE))
I("web/reload", circ_arrow(GREEN, 32, 32, 21))
I("web/home", p("M12 28 V56 H52 V28 L32 12 Z", ORANGE) + r(26, 38, 12, 18, BROWN, rx=2) + ln("M6 30 L32 8 L58 30", RED, 6)
  + ln("M6 30 L32 8 L58 30", INK, 1.5))
I("web/bookmark", star(32, 33, 27, 12, PAPER))
I("web/bookmark_set", star(32, 33, 27, 12, YELLOW), -5)
I("web/menu", ln("M10 16 H54 M10 32 H54 M10 48 H54", INK, 11) + ln("M10 16 H54 M10 32 H54 M10 48 H54", BLUE, 5))
I("web/tab_new", tab() + badge("plus", GREEN, 44, 46, 12))
I("web/tab_close", tab() + badge("x", RED, 44, 46, 12))
I("web/cart", cart())
I("web/cart_add", cart() + badge("plus", GREEN, 48, 16, 12))
I("web/fits", puzzle(GREEN) + badge("check", GREEN, 48, 48, 12))
I("web/not_fits", puzzle(STEEL) + badge("x", RED, 48, 48, 12))
I("web/watch", heart(PAPER))
I("web/watch_set", heart(RED) + shine("M16 22 q2 -6 8 -6"), -4)
I("web/haggle", bubble(PAPER, 4, 6, 50, 34) + c(29, 22, 9, YELLOW, sw=3) + ln("M25 22 h8", ORANGE, 2.5) + badge("dots", BLUE, 50, 50, 11), 3)
I("web/filter", p("M6 8 H58 L38 32 V54 L26 60 V32 Z", BLUE))

# ---------- Seiten-Logos (Shops und Witzseiten neu, Hersteller aus tools/logos) ----------
I("site/bitbasar", r(10, 30, 44, 28, PAPER, rx=2) + p("M6 14 H58 L54 30 H10 Z", ORANGE) + ln("M19 14 L17 30 M32 14 V30 M45 14 L47 30", PAPER, 5)
  + ln("M6 14 H58 L54 30 H10 Z") + c(32, 44, 8, YELLOW, sw=3), -3)
I("site/blechbude", p("M4 28 L32 8 L60 28", STEEL) + r(10, 26, 44, 32, STEEL, rx=1) + ln("M18 26 V58 M26 26 V58 M38 26 V58 M46 26 V58", DARK, 2)
  + r(26, 38, 12, 20, BROWN, rx=1) + ln("M4 28 L32 8 L60 28", INK, 5), 4)
I("site/sparschwein", e(30, 36, 24, 18, PINK) + e(52, 36, 7, 8, PINK) + dot(51, 34, 1.8, INK) + dot(54, 38, 1.8, INK)
  + p("M18 22 l4 -10 l8 8 z", PINK) + dot(38, 30, 3, INK) + ln("M22 22 h12", INK, 4) + ln("M16 54 v6 M40 54 v6", INK, 5) + c(28, 8, 6, YELLOW, sw=3), -4)
I("site/findefix", ln("M2 18 h10 M0 28 h10 M2 38 h10", ORANGE, 4) + g(magnifier(), "translate(8 2) scale(0.9)"), 0)
I("site/nerdpedia", p("M32 14 Q18 6 6 10 V54 Q18 50 32 58 Q46 50 58 54 V10 Q46 6 32 14 Z", PAPER) + ln("M32 14 V58")
  + c(20, 30, 6, PAPER, sw=3) + c(44, 30, 6, PAPER, sw=3) + ln("M26 30 h12", INK, 3), -3)
I("site/nebenher", r(6, 22, 52, 34, BROWN, rx=5) + p("M22 22 V14 q0 -4 4 -4 h12 q4 0 4 4 v8", "none") + r(26, 34, 12, 8, GOLD, rx=2, sw=3), 4)
I("site/wetter", c(24, 24, 14, YELLOW) + ln("M24 2 v4 M4 24 h4 M10 10 l3 3 M38 10 l-3 3", ORANGE, 4)
  + p("M16 52 a10 10 0 0 1 2 -20 a13 13 0 0 1 25 -2 a10 10 0 0 1 3 22 z", PAPER), -3)
I("site/istesdns", ln("M32 60 V12", BROWN, 7) + p("M10 14 H46 L54 22 L46 30 H10 Z", BLUE) + p("M54 34 H18 L10 42 L18 50 H54 Z", ORANGE)
  + ln("M32 60 V50", INK, 3), 4)


def manufacturer_logos():
    spec = importlib.util.spec_from_file_location("make_logos", ROOT / "tools" / "logos" / "make_logos.py")
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    for brand, (_, _, _, icon) in m.BRANDS.items():
        # Logo-Feld 80 × 80 -> 64 × 64; Linie dort 3 px, daher etwas schmaler als hier
        I(f"site/{brand}", g(icon, "translate(2 2) scale(0.75)"))


manufacturer_logos()

# ---------- Einstellungen ----------
I("settings/graphics", monitor("#9CC3E4") + p("M11 39 L24 22 L34 32 L40 26 L53 39 Z", GREEN) + c(44, 19, 4, YELLOW, sw=2.5))
I("settings/controls", g(mouse("left"), "translate(26 12) scale(0.7)") + r(4, 20, 28, 28, CREAM, rx=7) + r(8, 22, 20, 20, PAPER, rx=5), -3)
I("settings/audio", p("M6 24 H18 L32 10 V54 L18 40 H6 Z", PAPER) + ln("M40 24 q6 8 0 16 M48 16 q12 16 0 32", ORANGE, 5))
I("settings/display", monitor())
I("settings/ui_scale", r(4, 34, 22, 22, PAPER, rx=4) + r(30, 6, 28, 28, BLUE, rx=5) + ln("M16 44 L42 18 M30 18 H42 V30", ORANGE, 5))


def svg(body: str, tilt: float = 0) -> str:
    # 64 × 64, 4 px Rand; tilt dreht leicht um die Mitte (Comic, „schief“)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64">'
            f'<g transform="rotate({tilt} 32 32)">{body}</g></svg>\n')


def required_names() -> list[str]:
    # Abschnitt 2 von docs/UI-ICONS.md, erste Tabellenspalte
    doc = (ROOT / "docs" / "UI-ICONS.md").read_text(encoding="utf-8")
    part = doc.split("## 2. Icon-Liste")[1].split("## 3.")[0]
    names = []
    for line in part.splitlines():
        if line.startswith("| ") and not line.startswith("| Name"):
            names += re.findall(r"`([a-z_]+/[a-z_]+)`", line.split("|")[1])
    return names


def preview(names: list[str]) -> str:
    groups: dict[str, list[str]] = {}
    for n in names:
        groups.setdefault(n.split("/")[0], []).append(n)
    parts = []
    for grp, items in groups.items():
        for bg, fg, label in ((PAPER, INK, "hell"), ("#2A2640", PAPER, "dunkel")):
            # Bilder außerhalb des f-Strings bauen: verschachtelte Anführungszeichen gehen erst ab Python 3.12
            imgs = {n: "".join(f'<img src="../../game/assets/ui/icons/{n}.svg" width={s} height={s}>' for s in (16, 24, 32, 64)) for n in items}
            cells = "".join(f'<figure><div>{imgs[n]}</div><figcaption>{escape(n)}</figcaption></figure>' for n in items)
            parts.append(f'<h2>{escape(grp)} <small>({len(items)}, {label})</small></h2><section style="background:{bg};color:{fg}">{cells}</section>')
    return ("<!DOCTYPE html><meta charset=utf-8><title>RackRise Icons</title><style>"
            "body{margin:0;padding:0 20px 40px;font:13px sans-serif;background:#ddd8cc}h1,h2{margin:24px 0 8px}"
            "section{display:flex;flex-wrap:wrap;gap:14px;padding:16px;border-radius:10px}"
            "figure{margin:0;width:170px}figure div{display:flex;gap:6px;align-items:end}figcaption{margin-top:4px}"
            f"</style><h1>RackRise UI-Icons ({len(names)})</h1>" + "".join(parts))


def main():
    names = required_names()
    missing = [n for n in names if n not in ICONS]
    extra = [n for n in ICONS if n not in names]
    assert not missing and not extra, f"fehlt: {missing}, nicht in der Liste: {extra}"
    for name, (body, tilt) in ICONS.items():
        path = OUT / f"{name}.svg"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(svg(body, tilt), encoding="utf-8")
    # Ui.Icon liest die SVGs zur Laufzeit: "keep" packt sie unverändert in den Export statt sie zu Texturen zu machen
    for path in OUT.rglob("*.svg"):
        path.with_name(path.name + ".import").write_text('[remap]\n\nimporter="keep"\n', encoding="utf-8")
    PREVIEW.mkdir(parents=True, exist_ok=True)
    (PREVIEW / "index.html").write_text(preview(names), encoding="utf-8")
    print(f"{len(ICONS)} Icons -> {OUT.relative_to(ROOT)}, Übersicht -> {PREVIEW.relative_to(ROOT)}/index.html")


if __name__ == "__main__":
    main()
