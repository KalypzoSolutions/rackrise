import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
"""Nr. 2 – Mainboard „Bastelbrett B4“ (MODELLE.md 3.3, 4.1)."""
import bpy

NAME = "bastelbrett_b4"
TOP = 0.002      # Platinen-Oberseite
SLOT_Y = 0.003   # Slots 1 mm über der Platine: darunter liegt der Gold-Kontaktboden der Sockel


def part_anims(body, tilt=(8, 0, 0)):
    """install (1,5 s) / remove (1,0 s) nach Tabelle 4.1, Einsteckachse = lokale Y."""
    tx, ty, tz = tilt
    with c.Anim("install", 1.5) as a:
        a.key(body, 0.0, loc=(0, 0.12, 0), rot=tilt, scale=(1, 1, 1))
        a.key(body, 0.3, loc=(0, 0.14, 0), rot=tilt, scale=(1, 1, 1), interp="QUAD")  # Ease-in
        a.key(body, 1.0, loc=(0, 0.012, 0), rot=(tx / 8, ty / 8, tz / 8), scale=(0.98, 1.04, 0.98))
        a.key(body, 1.1, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1.08, 0.85, 1.08))
        a.key(body, 1.3, loc=(0, 0, 0), rot=(0, 0, 0), scale=(0.975, 1.05, 0.975))
        a.key(body, 1.5, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
    with c.Anim("remove", 1.0) as a:
        a.key(body, 0.0, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1))
        a.key(body, 0.2, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1.05, 0.9, 1.05))
        a.key(body, 0.4, loc=(0, 0.08, 0), rot=(-tx / 2, -ty / 2, -tz / 2), scale=(0.95, 1.1, 0.95))
        a.key(body, 0.6, loc=(0, 0.165, 0), rot=(tx / 2, ty / 2, tz / 2), scale=(1, 1, 1))
        a.key(body, 0.8, loc=(0, 0.142, 0), rot=(-tx / 4, -ty / 4, -tz / 4), scale=(1.03, 0.96, 1.03))
        a.key(body, 1.0, loc=(0, 0.15, 0), rot=(0, 0, 0), scale=(1, 1, 1))


def J(name, objs):
    bpy.context.view_layer.update()
    o = c.join(name, objs)
    c.shade(o, True)
    return o


def build():
    root = c.root(NAME)
    body = c.empty("body", parent=root)
    gr, dk, bk, au, wh, cr, pa = (c.mat(n) for n in (
        "platine_gruen", "platine_dunkel", "plastik_schwarz", "gold", "kerze", "chrom", "papier"))

    def B(size, pos, m, **k):
        return c.box("p", size, pos, m, body, origin="bottom", **k)

    def C(r, h, pos, m, **k):
        return c.cylinder("p", r, h, pos, m, body, origin="bottom", **k)

    c.box("pcb", (0.305, TOP, 0.244), (0, 0, 0), gr, body, origin="bottom")

    # --- Leiterbahnen: dicke geschwungene Bänder (flachgedrückte 4-Kant-Röhren) + Gold-Lötaugen
    paths = [
        [(0.045, -0.012), (0.022, 0.012), (0.045, 0.034)],
        [(0.085, -0.012), (0.112, 0.010), (0.092, 0.034)],
        [(0.014, -0.050), (-0.022, -0.012), (-0.050, -0.022)],
        [(-0.100, -0.038), (-0.136, 0.000), (-0.128, 0.050), (-0.085, 0.080), (-0.010, 0.098)],
        [(0.070, 0.090), (0.025, 0.106), (-0.015, 0.070), (-0.040, 0.020), (-0.082, -0.020)],
        [(0.140, -0.085), (0.146, -0.020), (0.142, 0.050), (0.120, 0.094)],
        [(-0.080, -0.100), (-0.030, -0.108), (0.010, -0.096)],
    ]
    tr, pads = [], []
    for pts in paths:
        o = c.tube("t", [(x, 0, z) for x, z in pts], 0.0042, material=dk, segments=4)
        for v in o.data.vertices:
            v.co.z *= 0.12
        tr.append(c.place(o, (0, TOP + 0.0001, 0), parent_obj=body))
        for x, z in (pts[0], pts[-1]):
            pads.append(C(0.0042, 0.0007, (x, TOP, z), au, segments=8))
    J("traces", tr)
    # Befestigungslöcher (das vorne links ist zugelötet)
    for x, z in ((0.143, 0.112), (0.143, -0.112), (-0.143, -0.112), (0.0, 0.113), (-0.010, -0.113)):
        pads.append(C(0.0048, 0.0007, (x, TOP, z), au, segments=8))
    J("solder_pads", pads)

    # --- CPU-Sockel K1
    cx, cz = 0.060, -0.040
    sock = [B((0.007, 0.004, 0.058), (cx + s * 0.0255, TOP, cz), bk) for s in (-1, 1)]
    sock += [B((0.044, 0.004, 0.007), (cx, TOP, cz + s * 0.0255), bk) for s in (-1, 1)]
    sock.append(B((0.0435, 0.0009, 0.0435), (cx, TOP, cz), au))
    sock.append(c.cylinder("p", 0.0013, 0.050, (cx + 0.033, 0.0045, cz), cr, body, axis="z", segments=6))
    sock.append(c.sphere("p", 0.003, (cx + 0.033, 0.0052, cz + 0.027), wh, body, segments=8, rings=4))
    J("cpu_socket", sock)
    c.empty("slot_cpu_0", (cx, SLOT_Y, cz), body)

    # --- 4 RAM-Slots mit weißen Clips
    ram, clips = [], []
    for i in range(4):
        z = 0.040 + 0.012 * i
        for s in (-1, 1):
            ram.append(B((0.136, 0.005, 0.002), (0.060, TOP, z + s * 0.0022), bk))
            clips.append(B((0.004, 0.014, 0.006), (0.060 + s * 0.0705, TOP, z), wh,
                           rot=(0, 0, -9 * s if i != 2 or s < 0 else -24)))  # ein Clip steht offen
        ram.append(B((0.134, 0.0009, 0.0024), (0.060, TOP, z), au))
        c.empty(f"slot_ram_{i}", (0.060, SLOT_Y, z), body)
    J("ram_slots", ram)
    J("ram_clips", clips)

    # --- Erweiterungsslot
    nx, nz = -0.060, -0.060
    nic = [B((0.0022, 0.006, 0.062), (nx + s * 0.0024, TOP, nz), bk) for s in (-1, 1)]
    nic += [B((0.0070, 0.006, 0.002), (nx, TOP, nz + s * 0.032), bk) for s in (-1, 1)]
    nic.append(B((0.0026, 0.0009, 0.062), (nx, TOP, nz), au))
    J("nic_slot", nic)
    c.empty("slot_nic", (nx, SLOT_Y, nz), body)

    # --- I/O-Blende an der -Z-Kante: Netzwerkbuchse + 2 USB
    io = [B((0.110, 0.033, 0.001), (0.075, TOP, -0.1210), cr)]
    io.append(B((0.017, 0.014, 0.022), (0.045, TOP, -0.1115), bk))
    io.append(B((0.011, 0.006, 0.0006), (0.045, TOP + 0.004, -0.1226), au))
    io.append(B((0.015, 0.018, 0.020), (0.078, TOP, -0.1125), bk))
    for y in (0.0035, 0.0115):
        io.append(B((0.011, 0.0022, 0.0006), (0.078, TOP + y, -0.1226), au))
    io.append(B((0.026, 0.011, 0.016), (0.110, TOP, -0.1125), wh))
    J("io_panel", io)

    # --- 5 dicke Kondensatoren, einer aufgebläht
    caps = []
    for x, z, h in ((-0.012, -0.086, 0.024), (-0.012, -0.066, 0.028), (-0.012, -0.046, 0.022),
                    (0.128, -0.036, 0.026)):
        caps.append(C(0.0068, h, (x, TOP, z), bk, segments=10, bevel=0.0015))
        caps.append(C(0.0046, 0.0008, (x, TOP + h, z), cr, segments=8))
        caps.append(C(0.0071, 0.005, (x, TOP + h - 0.009, z), wh, segments=10))  # Polaritäts-Banderole
    J("capacitors", caps)
    bx, bz = 0.128, -0.066
    blo = C(0.0070, 0.020, (0, 0, 0), bk, segments=10, radius_top=0.0105)
    dome = c.sphere("p", 0.0105, (0, 0.020, 0), cr, body, scale=(1, 0.75, 1), segments=10, rings=6)
    c.place(J("capacitor_bloated", [blo, dome]), (bx, TOP, bz), (6, 0, -7), body)

    # --- Chipsatz mit Mini-Kühler, Batterie, Stecker
    misc = [B((0.034, 0.005, 0.034), (-0.108, TOP, -0.062), bk, bevel=0.001)]
    for i in range(4):
        misc.append(B((0.026, 0.007, 0.0035), (-0.108, TOP + 0.005, -0.071 + i * 0.006), cr))
    misc.append(C(0.0125, 0.003, (-0.112, TOP, 0.000), bk, segments=10))
    misc.append(C(0.0100, 0.0045, (-0.112, TOP, 0.000), cr, segments=10))
    misc.append(B((0.052, 0.013, 0.011), (0.105, TOP, 0.108), wh))          # Stromstecker
    misc.append(B((0.046, 0.0006, 0.006), (0.105, TOP + 0.013, 0.108), bk))
    misc.append(B((0.032, 0.003, 0.006), (-0.045, TOP, 0.112), bk))          # Pfostenleiste
    for i in range(5):
        misc.append(B((0.0016, 0.007, 0.0016), (-0.057 + i * 0.006, TOP + 0.003, 0.112), au))
    for x in (-0.088, -0.070):
        misc.append(B((0.012, 0.008, 0.017), (x, TOP, 0.050), bk, rot=(0, 6, 0)))
    J("chips", misc)

    # --- Lötzinn-Klecks auf der Ecke vorne links
    sol = [c.sphere("p", 1, (x, ry + 0.0002, z), cr, body, scale=(rx, ry, rz), segments=n, rings=n // 2 + 1)
           for x, z, rx, ry, rz, n in ((-0.134, 0.104, 0.014, 0.0055, 0.012, 10), (-0.117, 0.112, 0.006, 0.003, 0.005, 8),
                                       (-0.141, 0.086, 0.005, 0.0028, 0.006, 8))]
    sol.append(c.sphere("p", 1, (-0.130, 0.010, 0.101), cr, body, scale=(0.006, 0.004, 0.005), segments=8, rings=4))
    J("solder_blob", sol)

    # --- Notizzettel, ohne Schrift
    c.box("note", (0.034, 0.0006, 0.034), (-0.100, TOP + 0.0007, 0.040), pa, body, rot=(0, 14, 0), origin="bottom")

    bpy.context.view_layer.update()
    part_anims(body)


c.run(build, NAME, "parts", size=(0.305, 0.035, 0.244), budget=3000)
