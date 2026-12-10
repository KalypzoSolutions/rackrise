"""Mainboard-Varianten (MODELLE.md 4.10), gleiche Konventionen wie bastelbrett_b4 (3.3, 3.4): Platine in XZ,
Bauteile nach +Y, I/O-Kante bei -Z, Pivot Mitte Unterseite, Slots 1 mm über der Platine.

Platz (geprüft mit slot_test.py): Kühler reichen in Board-Z von CPU-z −0,054 bis +0,036, RAM-Bänke beginnen
bei z = +0,036. Zwei Sockel liegen nebeneinander entlang X; die Netzwerkkarte rückt dann an den Rand (x = −0,13)."""
import common as c
import teile as t

TOP = 0.002
SLOT_Y = 0.003
W, D = 0.305, 0.244
HOLES = [(x, z) for x in (-0.140, 0.0, 0.140) for z in (-0.112, 0.112)]  # passen zu den Abstandshaltern im Gehäuse
SOCKET = {"K1": 0.042, "K2": 0.047, "K3": 0.052}


def build(name, pcb="platine_gruen", socket="K1", cpus=((0.060, -0.040),), ram_banks=((0.060, 4),), ram_pitch=0.012,
          nic=(-0.060, -0.060), x_range=(-W / 2, W / 2), sfp=False, chipset=None, coin=None, extra=None):
    """ram_banks: (x, Anzahl) je Bank ab z = 0,040 (bei Pitch < 0,012 ab 0,036). Slots werden über alle Bänke
    durchnummeriert. x_range: Platinenkante links/rechts (µATX ist schmaler, Löcher bleiben an ihrem Platz).
    chipset/coin: (x, z) von Chipsatz-Kühler und Knopfzelle, wenn der Standardplatz belegt ist."""
    root = c.root(name)
    body = c.parent(c.empty("body"), root)
    gr, bk, au, wh, cr = (c.mat(n) for n in (pcb, "plastik_schwarz", "gold", "kerze", "chrom"))
    B = lambda s, p, m, **k: c.box("p", s, p, m, body, origin="bottom", **k)
    C = lambda r, h, p, m, **k: c.cylinder("p", r, h, p, m, body, origin="bottom", **k)
    x0, x1 = x_range
    c.box("pcb", (x1 - x0, TOP, D), ((x0 + x1) / 2, 0, 0), gr, body, origin="bottom")
    t.J("mount_pads", [C(0.0052, 0.0006, (x, TOP, z), au, segments=8) for x, z in HOLES if x0 < x < x1 or abs(x - x1) < 0.02])

    # Sockel mit Hebel, VRM-Kühler an der −Z-Seite jedes Sockels
    s = SOCKET[socket]
    sock, vrm = [], []
    for i, (cx, cz) in enumerate(cpus):
        sock += [B((0.005, 0.004, s + 0.01), (cx + k * (s / 2 + 0.0025), TOP, cz), bk) for k in (-1, 1)]
        sock += [B((s, 0.004, 0.005), (cx, TOP, cz + k * (s / 2 + 0.0025)), bk) for k in (-1, 1)]
        sock.append(B((s, 0.0009, s), (cx, TOP, cz), au))
        sock.append(B((0.0016, 0.0016, s), (cx + s / 2 + 0.006, TOP + 0.003, cz), cr))
        vrm.append(B((0.08, 0.007, 0.0095), (cx, TOP, -0.088), cr))  # vor der I/O-Blende (z ≤ −0,101)
        vrm += [B((0.0045, 0.012, 0.0095), (cx - 0.035 + j * 0.01, TOP + 0.007, -0.088), cr) for j in range(8)]
        c.empty(f"slot_cpu_{i}", (cx, SLOT_Y, cz), body)
    t.J("cpu_sockets", sock, smooth=False)
    t.J("vrm_heatsink", vrm, smooth=False)

    # RAM-Bänke mit Clips
    z0 = 0.040 if ram_pitch >= 0.012 else 0.036
    ram, clips, n = [], [], 0
    for bx, count in ram_banks:
        for j in range(count):
            z = z0 + ram_pitch * j
            ram += [B((0.136, 0.005, 0.0018), (bx, TOP, z + k * 0.0021), bk) for k in (-1, 1)]
            ram.append(B((0.134, 0.0009, 0.0024), (bx, TOP, z), au))
            clips += [B((0.004, 0.013, 0.005), (bx + k * 0.0705, TOP, z), wh, rot=(0, 0, -9 * k)) for k in (-1, 1)]
            c.empty(f"slot_ram_{n}", (bx, SLOT_Y, z), body)
            n += 1
    t.J("ram_slots", ram, smooth=False)
    t.J("ram_clips", clips, smooth=False)

    # Steckplatz der Netzwerkkarte (x1 kurz) und ein langer daneben, wenn Platz ist
    nx, nz = nic
    sl = [B((0.0022, 0.007, 0.064), (nx + k * 0.0024, TOP, -0.060), bk) for k in (-1, 1)]
    sl.append(B((0.0026, 0.0009, 0.064), (nx, TOP, -0.060), au))
    if nx > -0.1 and x0 < -0.12:
        sl += [B((0.0022, 0.007, 0.09), (-0.100 + k * 0.0024, TOP, -0.045), bk) for k in (-1, 1)]
    t.J("card_slots", sl, smooth=False)
    c.empty("slot_nic", (nx, SLOT_Y, nz), body)

    # 24-Pin-Stecker quer an der +Z-Kante hinter dem letzten RAM-Slot, I/O-Blende an der −Z-Kante
    ax = x1 - 0.04
    t.J("power_connectors", [B((0.052, 0.013, 0.011), (ax, TOP, 0.114), wh), B((0.05, 0.0006, 0.009), (ax, TOP + 0.013, 0.114), bk)],
        smooth=False)
    io = [B((0.12, 0.033, 0.001), (x1 - 0.075, TOP, -0.1213), cr)]
    for k, px in enumerate((x1 - 0.03, x1 - 0.055, x1 - 0.08, x1 - 0.105)):
        io.append(B((0.016, 0.017 if k % 2 else 0.028, 0.0215), (px, TOP, -0.11175), cr))
        io.append(c.box("p", (0.0125, 0.005, 0.0008), (px, TOP + 0.009, -0.1225), bk, body))
    if sfp:  # 10G onboard: zwei SFP-Käfige an der Blende
        for k in range(2):
            io.append(B((0.014, 0.0095, 0.03), (x1 - 0.13 - k * 0.018, TOP, -0.107), cr))
            io.append(c.box("p", (0.011, 0.007, 0.0008), (x1 - 0.13 - k * 0.018, TOP + 0.0048, -0.1225), bk, body))
    t.J("io_ports", io, smooth=False)

    # Chipsatz-Kühler, Knopfzelle, Kondensatoren
    hx, hz = chipset or (x0 + 0.06, 0.075)
    bx, bz = coin or (x0 + 0.03, 0.03)
    misc = [B((0.032, 0.006, 0.032), (hx, TOP, hz), cr)]
    misc += [C(0.0115, 0.0028, (bx, TOP, bz), bk, segments=10), C(0.010, 0.0044, (bx, TOP, bz), cr, segments=10)]
    misc += [C(0.0056, 0.014, (x1 - 0.02, TOP, z), bk, segments=8) for z in (-0.07, -0.05, -0.03)]
    t.J("chips", misc)
    if extra:
        extra(body)
    cx = cpus[0][0]
    t.defekt(body, scorch=[((cx - 0.02, TOP + 0.0005, -0.072), "y", 0.01)], smoke=(cx, 0.045, -0.08), smoke_size=0.016,
             caps=[((cx + 0.045, TOP, -0.07), 0.0056)])
    c.bpy.context.view_layer.update()
    t.part_anims(body)
