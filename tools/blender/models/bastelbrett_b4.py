import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c
import teile  # noqa: E402
"""Nr. 2 – Mainboard „Bastelbrett B4“ (MODELLE.md 3.3, 4.1).

ATX-Layout in Board-Koordinaten: I/O-Kante −Z, +X = oben im Gehäuse. Sockel mit VRM-Kühlkörper
in L-Form (−Z- und +X-Seite), RAM bei +Z, Steckkarten bei −X, Chipsatz/SATA in der Ecke −X/+Z.
"""
import bpy

NAME = "bastelbrett_b4"
TOP = 0.002      # Platinen-Oberseite
SLOT_Y = 0.003   # Slots 1 mm über der Platine: darunter liegt der Gold-Kontaktboden der Sockel
HOLES = [(x, z) for x in (-0.140, 0.0, 0.140) for z in (-0.112, 0.112)]  # fest, passt zum Gehäuse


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
    gr, dk, bk, au, wh, cr, rt = (c.mat(n) for n in (
        "platine_gruen", "platine_dunkel", "plastik_schwarz", "gold", "kerze", "chrom", "rot"))

    def B(size, pos, m, **k):
        return c.box("p", size, pos, m, body, origin="bottom", **k)

    def C(r, h, pos, m, **k):
        return c.cylinder("p", r, h, pos, m, body, origin="bottom", **k)

    def flat(quads, m, y=TOP + 0.0002):
        """Flache Aufdrucke (Vierecke in XZ, Normale +Y): 2 Dreiecke je Stück."""
        v = [(x, y, z) for q in quads for x, z in q]
        o = c.mesh_from_pydata("p", v, [tuple(range(i, i + len(q))) for i, q in
                                        zip(_starts(quads), quads)], m, body)
        for p in o.data.polygons:  # recalc_face_normals rät bei offenen Flächen
            if p.normal.z < 0:
                p.flip()
        return o

    def _starts(quads):
        n = 0
        for q in quads:
            yield n
            n += len(q)

    def seg(a, b, w=0.0013):
        (ax, az), (bx, bz) = a, b
        dx, dz = bx - ax, bz - az
        ln = (dx * dx + dz * dz) ** 0.5
        nx, nz = -dz / ln * w / 2, dx / ln * w / 2
        return [(ax + nx, az + nz), (bx + nx, bz + nz), (bx - nx, bz - nz), (ax - nx, az - nz)]

    c.box("pcb", (0.305, TOP, 0.244), (0, 0, 0), gr, body, origin="bottom")

    # --- Leiterbahnen: dünne, gerade Busse mit 45°-Knicken (dezent)
    lines = []
    for i in range(7):                                   # Speicherbus Sockel -> RAM
        lines.append([(0.030 + i * 0.010, -0.012), (0.030 + i * 0.010, 0.036)])
    for i in range(4):                                   # Sockel -> Chipsatz
        o = i * 0.003
        lines.append([(0.026, 0.010 + o), (-0.034 - o, 0.010 + o), (-0.052 - o, 0.028 + o), (-0.068, 0.028 + o)])
    for x in (-0.103, -0.097, -0.083, -0.077, -0.063, -0.057, -0.023, -0.017):   # Steckplätze
        lines.append([(x, 0.004), (x, 0.022 if x < -0.05 else 0.010)])
    for i in range(4):                                   # Chipsatz -> SATA
        lines.append([(-0.094 + i * 0.006, 0.058), (-0.094 + i * 0.006, 0.070), (-0.086 + i * 0.006, 0.078),
                      (-0.086 + i * 0.006, 0.098)])
    for i in range(3):                                   # Chipsatz -> Front-Panel
        o = i * 0.003
        lines.append([(-0.104, 0.034 + o), (-0.118 - o, 0.034 + o), (-0.130 - o, 0.046 + o), (-0.130 - o, 0.060)])
    for i in range(3):                                   # Audio an der I/O-Kante
        o = i * 0.003
        lines.append([(0.012, -0.100 - o), (-0.040, -0.100 - o), (-0.046 - o, -0.094), (-0.046 - o, -0.090)])
    for i in range(3):                                   # 24-Pin -> VRM
        o = i * 0.004
        lines.append([(0.134 + o, 0.096), (0.134 + o, 0.012)])
    J("traces", [flat([seg(a, b) for ln in lines for a, b in zip(ln, ln[1:])], dk)])

    # --- 6 Montagelöcher mit Lötauge
    pads = [C(0.0052, 0.0006, (x, TOP, z), au, segments=8) for x, z in HOLES]
    J("mount_pads", pads)
    import math
    ring = [(math.cos(i * math.pi / 3) * 0.0024, math.sin(i * math.pi / 3) * 0.0024) for i in range(6)]
    J("mount_holes", [flat([[(x + a, z + b) for a, b in ring] for x, z in HOLES], bk, y=TOP + 0.0008)])

    # --- CPU-Sockel K1: Rahmen, Kontaktfeld, Haltebügel (Chrom) und Hebel
    cx, cz = 0.060, -0.040
    sock = [B((0.005, 0.004, 0.052), (cx + s * 0.0235, TOP, cz), bk) for s in (-1, 1)]
    sock += [B((0.042, 0.004, 0.005), (cx, TOP, cz + s * 0.0235), bk) for s in (-1, 1)]
    sock.append(B((0.0425, 0.0009, 0.0425), (cx, TOP, cz), au))
    J("cpu_socket", sock)
    lev = [B((0.0035, 0.0008, 0.052), (cx + s * 0.0245, TOP + 0.004, cz), cr) for s in (-1, 1)]
    lev += [B((0.0455, 0.0008, 0.0035), (cx, TOP + 0.004, cz + s * 0.0245), cr) for s in (-1, 1)]
    lev.append(B((0.012, 0.003, 0.004), (cx, TOP + 0.0015, cz - 0.0275), cr))                  # Scharnier
    lev.append(B((0.0016, 0.0016, 0.050), (cx + 0.0282, TOP + 0.0030, cz - 0.001), cr))        # Hebel
    lev.append(B((0.0075, 0.0016, 0.0016), (cx + 0.0312, TOP + 0.0030, cz + 0.0232), cr))
    lev.append(B((0.004, 0.0026, 0.005), (cx + 0.0345, TOP + 0.0026, cz + 0.0232), cr))        # Griff
    J("cpu_socket_lever", lev)
    c.empty("slot_cpu_0", (cx, SLOT_Y, cz), body)

    # --- VRM: Kühlkörper in L-Form (−Z-Seite und +X-Seite des Sockels), Spulen, Kondensatoren
    vrm = [B((0.105, 0.007, 0.0095), (0.0745, TOP, -0.0930), cr),      # Schenkel entlang X
           B((0.014, 0.007, 0.086), (0.120, TOP, -0.0450), cr)]        # Schenkel entlang Z
    for i in range(8):
        vrm.append(B((0.0045, 0.014, 0.0095), (0.027 + i * 0.0115, TOP + 0.007, -0.0930), cr))
    for i in range(7):
        vrm.append(B((0.014, 0.014, 0.0045), (0.120, TOP + 0.007, -0.0795 + i * 0.0125), cr))
    J("vrm_heatsink", vrm)
    chokes = [B((0.0085, 0.008, 0.0085), (0.1005, TOP, -0.066 + i * 0.014), bk) for i in range(4)]
    chokes += [B((0.0085, 0.008, 0.0085), (0.040 + i * 0.014, TOP, -0.0795), bk) for i in range(4)]
    J("chokes", chokes)

    caps = []
    for x, z, h in ((0.140, -0.060, 0.015), (0.140, -0.044, 0.017), (0.140, -0.012, 0.015), (0.140, 0.004, 0.016),
                    (-0.040, -0.006, 0.011), (-0.128, -0.094, 0.010), (-0.128, -0.080, 0.011)):
        caps.append(C(0.0056, h, (x, TOP, z), bk, segments=8))
        caps.append(C(0.0040, 0.0006, (x, TOP + h, z), cr, segments=6))
        if h > 0.012:
            caps.append(C(0.0058, 0.004, (x, TOP + h - 0.007, z), wh, segments=8))  # Polaritäts-Banderole
    J("capacitors", caps)
    # der eine Gag: aufgeblähter Kondensator in der VRM-Reihe
    blo = C(0.0056, 0.014, (0, 0, 0), bk, segments=8, radius_top=0.0082)
    dome = c.sphere("p", 0.0082, (0, 0.014, 0), cr, body, scale=(1, 0.75, 1), segments=8, rings=5)
    c.place(J("capacitor_bloated", [blo, dome]), (0.140, TOP, -0.028), (5, 0, -6), body)

    # --- Stromstecker: 4-Pin CPU (Ecke +X/−Z), 24-Pin ATX an der +Z-Kante neben dem RAM
    pw = [B((0.011, 0.012, 0.011), (0.139, TOP, -0.088), wh), B((0.009, 0.0006, 0.009), (0.139, TOP + 0.012, -0.088), bk),
          B((0.011, 0.0012, 0.0012), (0.139, TOP + 0.012, -0.088), wh), B((0.0012, 0.0012, 0.011), (0.139, TOP + 0.012, -0.088), wh),
          B((0.004, 0.006, 0.002), (0.139, TOP + 0.005, -0.0945), wh)]
    ax, az = 0.095, 0.108
    pw += [B((0.052, 0.013, 0.011), (ax, TOP, az), wh), B((0.050, 0.0006, 0.009), (ax, TOP + 0.013, az), bk),
           B((0.052, 0.0012, 0.0012), (ax, TOP + 0.013, az), wh), B((0.008, 0.008, 0.002), (ax, TOP + 0.005, az + 0.0065), wh)]
    pw += [B((0.0012, 0.0012, 0.011), (ax - 0.0217 + i * 0.00868, TOP + 0.013, az), wh) for i in range(6)]
    J("power_connectors", pw)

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

    # --- Steckplätze: 2 lange (x16) und 2 kurze (x1); die Netzwerkkarte steckt im kurzen bei x = −0,060
    nx, nz = -0.060, -0.060
    sl = []
    for x, z0, z1 in ((-0.020, -0.090, 0.000), (nx, -0.092, -0.028), (-0.080, -0.092, -0.064), (-0.100, -0.090, 0.000)):
        zm, ln = (z0 + z1) / 2, z1 - z0
        sl += [B((0.0022, 0.007, ln), (x + s * 0.0024, TOP, zm), bk) for s in (-1, 1)]
        sl += [B((0.0070, 0.007, 0.002), (x, TOP, z), bk) for z in (z0 - 0.001, z1 + 0.001)]
        sl.append(B((0.0026, 0.0009, ln), (x, TOP, zm), au))
        if ln > 0.08:
            sl.append(B((0.0050, 0.010, 0.004), (x, TOP, z1 + 0.004), wh, rot=(-10, 0, 0)))  # Riegel
    J("card_slots", sl)
    c.empty("slot_nic", (nx, SLOT_Y, nz), body)

    # --- I/O-Block an der −Z-Kante: PS/2, USB, LAN+USB, USB, Audio (von +X nach −X)
    ZF = -0.1225  # Vorderfläche der Buchsen
    io = [B((0.122, 0.033, 0.001), (0.070, TOP, -0.1213), cr)]

    def port(x, w, h):
        io.append(B((w, h, 0.0215), (x, TOP, -0.11175), cr))

    def face(w, h, x, y, m, d=0.0008):
        io.append(c.box("p", (w, h, d), (x, TOP + y, ZF), m, body))

    def usb(x, y):
        face(0.0125, 0.0052, x, y, bk)
        face(0.0105, 0.0016, x, y - 0.0008, wh, 0.0012)

    port(0.118, 0.015, 0.0275)                                    # PS/2 doppelt
    for y in (0.0075, 0.0205):
        io.append(c.cylinder("p", 0.0052, 0.0008, (0.118, TOP + y, ZF), bk, body, axis="z", segments=8))
        face(0.003, 0.0022, 0.118, y - 0.0022, wh, 0.0012)
    port(0.097, 0.0155, 0.0165)                                   # 2 × USB
    usb(0.097, 0.0045), usb(0.097, 0.0120)
    port(0.071, 0.0185, 0.0305)                                   # LAN über 2 × USB
    usb(0.071, 0.0045), usb(0.071, 0.0120)
    face(0.0140, 0.0105, 0.071, 0.0232, bk)
    face(0.0100, 0.0020, 0.071, 0.0262, au, 0.0012)
    face(0.0026, 0.0020, 0.0655, 0.0290, gr, 0.0012)
    face(0.0026, 0.0020, 0.0765, 0.0290, au, 0.0012)
    port(0.046, 0.0155, 0.0165)                                   # 2 × USB
    usb(0.046, 0.0045), usb(0.046, 0.0120)
    port(0.022, 0.0135, 0.0325)                                   # 3 Audio-Klinken
    for y, m in ((0.0060, rt), (0.0160, gr), (0.0260, wh)):
        io.append(c.cylinder("p", 0.0043, 0.0012, (0.022, TOP + y, ZF), m, body, axis="z", segments=8))
        io.append(c.cylinder("p", 0.0019, 0.0016, (0.022, TOP + y, ZF), bk, body, axis="z", segments=6))
    J("io_ports", io)

    # --- Chipsatz-Kühlkörper, Knopfzelle, SATA, Pfostenleisten, Chips
    hx, hz = -0.085, 0.040
    hs = [B((0.036, 0.004, 0.036), (hx, TOP, hz), cr)]
    hs += [B((0.036, 0.007, 0.0032), (hx, TOP + 0.004, hz - 0.0164 + i * 0.00656), cr) for i in range(6)]
    J("chipset_heatsink", hs)

    J("battery", [C(0.0115, 0.0028, (-0.040, TOP, -0.040), bk, segments=10),
                  C(0.0100, 0.0044, (-0.040, TOP, -0.040), cr, segments=10),
                  B((0.005, 0.0052, 0.004), (-0.040, TOP, -0.0285), cr)])

    misc = []
    for x in (-0.096, -0.076):                                      # 2 gewinkelte SATA-Doppelports an der +Z-Kante
        misc.append(B((0.017, 0.010, 0.014), (x, TOP, 0.1145), bk))
        for y in (0.0030, 0.0074):
            misc.append(c.box("p", (0.0125, 0.0022, 0.0008), (x, TOP + y, 0.1217), wh, body))
    misc.append(B((0.005, 0.003, 0.026), (-0.146, TOP, 0.070), bk))  # Front-Panel-Pfostenleiste
    misc += [B((0.0034, 0.006, 0.0012), (-0.146, TOP + 0.003, 0.059 + i * 0.0044), au) for i in range(6)]
    misc.append(B((0.022, 0.003, 0.005), (-0.048, TOP, 0.114), bk))  # USB-Pfostenleiste
    misc += [B((0.0012, 0.006, 0.0034), (-0.0568 + i * 0.0044, TOP + 0.003, 0.114), au) for i in range(5)]
    misc.append(B((0.009, 0.008, 0.003), (0.020, TOP, -0.082), wh))  # Lüfteranschluss
    misc.append(B((0.014, 0.0022, 0.014), (-0.122, TOP, -0.050), bk))            # Super-I/O
    misc.append(B((0.009, 0.0022, 0.009), (-0.110, TOP, -0.096), bk))            # Audio-Codec
    misc.append(B((0.010, 0.0030, 0.006), (-0.040, TOP, 0.030), bk))             # BIOS-Baustein
    misc.append(c.cylinder("p", 0.0022, 0.010, (-0.124, TOP + 0.0022, -0.022), cr, body, axis="z", segments=6))  # Quarz
    J("chips", misc)

    teile.defekt(body, scorch=[((0.10, TOP + 0.0005, -0.055), "y", 0.01)], smoke=(0.08, 0.045, -0.07), smoke_size=0.016,
                 caps=[((0.140, TOP, -0.068), 0.0056)])
    bpy.context.view_layer.update()
    part_anims(body)


c.run(build, NAME, "parts", size=(0.305, 0.035, 0.244), budget=3000)
