"""Gemeinsame Bausteine der Netzwerkgeräte (MODELLE.md 33, D-029).

Ports: Empty `port_<n>` an der Steckfläche (lokal +Z nach vorn), LED `led_port_<n>` + `_glow` wie switch_8.
Jedes Gerät: `led_power`, `anchor_stack_top` (Mitte Oberseite, am Wurzel-Objekt, also unbewegt).
Meshes, deren Name mit `antenna` beginnt, zählen nicht zu den Maßen (validate.py).
"""
import math

import common as c

# 19″, 1 HE: Gehäuse 0,40 breit + Rack-Ohren je 0,02 = 0,44 gesamt (MODELLE.md 33)
RW, RH, RD, EAR = 0.40, 0.044, 0.30, 0.02


def box_led(name, pos, parent, size=(0.003, 0.0025, 0.002), kind="power"):
    """Eckige Port-LED (12 Dreiecke statt ~40) + `<name>_glow` (Scale 0) für die 19″-Geräte."""
    c.box(name, size, pos, c.mat_led(kind), parent)
    g = c.box(name + "_glow", tuple(s * 1.15 for s in size), pos, c.mat_glow(c.LED[kind][1]), parent)
    g.scale = (0, 0, 0)
    return g


def desktop_ports(root, n, x0, pitch, H, D, led_r=0.0025, y_sock=0.4, y_led=0.75):
    """Port-Reihe wie switch_8: Buchse, Empty an der Steckfläche, runde LED darüber."""
    schwarz = c.mat("plastik_schwarz")
    for i in range(n):
        x = x0 + i * pitch
        c.box(f"port_{i}_socket", (0.016, 0.013, 0.006), (x, H * y_sock, D / 2 + 0.003), schwarz, root)
        c.empty(f"port_{i}", (x, H * y_sock, D / 2 + 0.006), root)
        c.led(f"led_port_{i}", "power", led_r, (x, H * y_led, D / 2 + 0.003), root)


def antenna(name, x, y, z, root, tilt=(0, 0, 0), length=0.16, col="papier", tip="ente_orange"):
    """Nutzlose Antenne: Sockel, Stab, farbige Spitze (alle Teile heißen antenna*)."""
    c.cylinder(name + "_base", 0.009, 0.012, (x, y + 0.006, z), c.mat("plastik_schwarz"), root, segments=8)
    stab = c.cylinder(name, 0.0055, length, (x, y + 0.012, z), c.mat(col), root, rot=tilt, segments=8, origin="bottom")
    c.cylinder(name + "_tip", 0.0075, 0.02, (0, length, 0), c.mat(tip), stab, segments=8)
    return stab


def feet(root, W, D, inset=0.03):
    for k, (sx, sz) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        c.cylinder(f"foot_{k}", 0.008, 0.003, (sx * (W / 2 - inset), 0.0015, sz * (D / 2 - inset)),
                   c.mat("plastik_schwarz"), root, segments=8)


def rack_body(name, body_col, handles=False, psus=1, accent=None):
    """19″-Grundkörper: Gehäuse, Rack-Ohren mit Schraubloch, Lüftungsgitter (oben, Seiten), Typenschild,
    Netzteil(e) hinten, led_power vorn links, anchor_stack_top. Gibt die Wurzel zurück."""
    root = c.root(name)
    body, schw = c.mat(body_col), c.mat("plastik_schwarz")
    c.box("body", (RW, RH, RD), (0, 0, 0), body, root, bevel=0.002, bevel_segments=2, origin="bottom")
    for k, s in enumerate((-1, 1)):  # Rack-Ohren, bündig mit der Front
        x = s * (RW / 2 + EAR / 2)
        c.box(f"ear_{k}", (EAR, RH, 0.003), (x, RH / 2, RD / 2 - 0.0015), body, root, bevel=0.0008)
        c.cylinder(f"ear_{k}_hole", 0.0035, 0.001, (x + s * 0.002, RH / 2, RD / 2 + 0.0002), schw, root,
                   axis="z", segments=8)
        if handles:  # gelbe Griffe (Knotenpunkt)
            c.tube(f"handle_{k}", [(0, -0.014, 0), (0, -0.012, 0.007), (0, 0.012, 0.007), (0, 0.014, 0)], 0.0025,
                   (x - s * 0.004, RH / 2, RD / 2 - 0.003), c.mat("ente_gelb"), root, segments=4, smooth_steps=2)
    # Lüftungsgitter: Schlitze oben hinten und an beiden Seiten (je ein Mesh)
    slats = [c.box(f"vt{i}", (0.004, 0.0006, 0.07), (-0.09 + i * 0.012 + (0.1 if i >= 8 else 0), RH, -0.08), schw, root)
             for i in range(16)]
    c.join("vent_top", slats)
    for k, s in enumerate((-1, 1)):
        side = [c.box(f"vs{k}{i}", (0.0006, 0.003, 0.05), (s * RW / 2, 0.012 + (i % 4) * 0.007, -0.03 - (i // 4) * 0.06), schw, root)
                for i in range(8)]
        c.join(f"vent_side_{k}", side)
    c.box("type_label", (0.06, 0.0006, 0.035), (0.12, RH, 0.07), c.mat("papier"), root)  # Typenschild oben
    c.box("front_label", (0.035, 0.008, 0.0012), (-RW / 2 + 0.045, RH * 0.35, RD / 2 + 0.0004),
          c.mat(accent or "papier"), root)
    c.led("led_power", "power", 0.0022, (-RW / 2 + 0.016, RH * 0.65, RD / 2 + 0.001), root, depth=0.002)
    # Rückseite: Netzteil(e), z hinten = -RD/2
    for k in range(psus):
        x = RW / 2 - 0.05 - k * 0.085
        c.box(f"psu_{k}", (0.075, RH * 0.8, 0.003), (x, RH / 2, -RD / 2 - 0.0005), c.mat("blech_grau"), root, bevel=0.0008)
        c.box(f"psu_{k}_socket", (0.022, 0.016, 0.003), (x - 0.02, RH / 2, -RD / 2 - 0.002), schw, root)
        if psus > 1:
            c.box(f"psu_{k}_tab", (0.012, 0.02, 0.002), (x + 0.025, RH / 2, -RD / 2 - 0.002), c.mat("ente_gelb"), root)
    c.empty("anchor_stack_top", (0, RH, 0), root)
    return root


def rack_ports(root, n, rows, x0, pitch, kind="rj45", start=0, join_rows=False):
    """Port-Raster vorn, Nummern zeilenweise ab `start`. kind: rj45 (schwarz) oder sfp (Käfig, flacher).
    Eckige LED über (obere Reihe) bzw. unter (untere Reihe) der Buchse. join_rows: Buchsen je Reihe ein Mesh."""
    w, h, m = (0.012, 0.011, "plastik_schwarz") if kind == "rj45" else (0.012, 0.008, "chrom")
    ys = [RH * 0.45] if rows == 1 else [0.0295, 0.0135]
    per_row = -(-n // rows)
    z = RD / 2
    socks = {r: [] for r in range(rows)}
    for i in range(n):
        r, col = divmod(i, per_row)
        x, y = x0 + col * pitch, ys[r]
        p = start + i
        socks[r].append(c.box(f"port_{p}_socket", (w, h, 0.004), (x, y, z + 0.002), c.mat(m), root))
        c.empty(f"port_{p}", (x, y, z + 0.004), root, size=0.01)
        ly = y + h / 2 + 0.003 if (rows == 1 or r == 0) else y - h / 2 - 0.003
        box_led(f"led_port_{p}", (x + 0.003, ly, z + 0.001), root)
    if join_rows:
        for r, objs in socks.items():
            c.join(f"ports_{kind}_{start}_row_{r}", objs)


def weiche_rails(root, W, H, z=0.0, length=None):
    """Weichensteller-Motiv auf dem Deckel: gerades Gleis und abzweigendes Gleis (blech_grau)."""
    L = length or W * 0.55
    grau = c.mat("blech_grau")
    for k, dz in enumerate((-0.008, 0.008)):
        c.box(f"rail_{k}", (L, 0.0008, 0.0025), (0, H + 0.0004, z + dz), grau, root)
        # Abzweig beginnt bei x = 0 am geraden Gleis und läuft nach hinten rechts weg
        c.box(f"rail_branch_{k}", (L * 0.5, 0.0008, 0.0025),
              (L * 0.25 * math.cos(math.radians(14)), H + 0.0004, z + dz - L * 0.25 * math.sin(math.radians(14))),
              grau, root, rot=(0, 14, 0))
    for i in range(7):  # Schwellen
        c.box(f"sleeper_{i}", (0.004, 0.0006, 0.026), (-L / 2 + 0.01 + i * (L - 0.02) / 6, H + 0.0002, z), grau, root)
