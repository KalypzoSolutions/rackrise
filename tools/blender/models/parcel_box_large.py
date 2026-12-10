import math
import sys; from pathlib import Path; sys.path.insert(0, str(Path(__file__).resolve().parents[1])); import common as c

W, H, D = 0.36, 0.60, 0.56  # hochkant: ein Server (0,22 × 0,50 × 0,48) plus Zeitungspolster


def build():
    """Großer Karton für Komplettserver (MODELLE.md 4.12, Gebrauchtmarkt Regel 13): hochkant, Grifflöcher,
    Zerbrechlich-Glas und Pfeile (ohne Schrift), drei Generationen Klebeband, alter Aufkleber halb abgerissen,
    Staub und eine Spinnwebe: der Server stand lange im Keller des Verkäufers."""
    root = c.root("parcel_box_large")
    card, tape, paper, orange, schwarz, staub = (c.mat(n) for n in ("karton", "klebeband", "papier", "ente_orange", "plastik_schwarz", "rauch_grau"))
    c.box("box_body", (W, H - 0.006, D), (0, (H - 0.006) / 2, 0), card, root, bevel=0.005)
    c.box("flap_left", (W / 2, 0.006, D), (-W / 4, H - 0.003, 0), card, root)
    c.box("flap_right", (W / 2, 0.006, D), (W / 4, H - 0.004, 0), card, root, rot=(0, 0, -1.5))
    # Klebeband: neu (Bitbasar-Versand) quer, alt längs und ein abgerissener brauner Rest
    c.box("tape_top", (0.06, 0.002, D + 0.004), (0, H + 0.001, 0), tape, root)
    for s in (-1, 1):
        c.box("tape_side", (0.06, 0.12, 0.002), (0, H - 0.06, s * (D / 2 + 0.001)), tape, root)
    c.box("tape_old", (W + 0.004, 0.002, 0.05), (0, H + 0.0015, 0.17), c.mat("kupfer"), root)
    c.box("tape_old_torn", (0.002, 0.07, 0.05), (W / 2 + 0.001, H - 0.035, 0.17), c.mat("kupfer"), root, rot=(0, 0, 8))
    # Grifflöcher an den Seiten
    for s in (-1, 1):
        c.box("handle_hole", (0.004, 0.035, 0.11), (s * (W / 2 + 0.0005), H - 0.11, 0), schwarz, root, bevel=0.012)
    # Vorn: Zerbrechlich-Glas (Kelch aus Formen) und zwei „Oben“-Pfeile, alles ohne Schrift
    z = D / 2 + 0.001
    c.cylinder("glass_bowl", 0.035, 0.004, (-0.09, 0.44, z), schwarz, root, axis="z", segments=10)
    c.box("glass_stem", (0.008, 0.05, 0.004), (-0.09, 0.39, z), schwarz, root)
    c.box("glass_foot", (0.045, 0.008, 0.004), (-0.09, 0.365, z), schwarz, root)
    c.box("glass_crack", (0.004, 0.03, 0.005), (-0.085, 0.445, z + 0.001), card, root, rot=(0, 0, 25))
    for i, x in enumerate((0.05, 0.11)):
        c.box(f"arrow_shaft_{i}", (0.012, 0.05, 0.004), (x, 0.40, z), schwarz, root)
        c.mesh_from_pydata(f"arrow_head_{i}", [(x - 0.022, 0.425, z), (x + 0.022, 0.425, z), (x, 0.455, z)],
                           [(0, 1, 2)], schwarz, root)
    # Aufkleber: neuer Bitbasar-Aufkleber, darunter ein alter, halb abgerissen (weißer Fetzen mit Kante)
    c.box("label", (0.16, 0.10, 0.002), (0.06, 0.20, z), paper, root)
    c.box("label_logo", (0.04, 0.04, 0.002), (0.005, 0.215, z + 0.001), orange, root)
    for i in range(3):
        c.box("label_line", (0.07, 0.006, 0.002), (0.09, 0.23 - i * 0.02, z + 0.001), tape, root)
    c.box("label_old", (0.09, 0.07, 0.002), (-0.10, 0.12, z), paper, root, rot=(0, 0, -6))
    c.box("label_old_flap", (0.05, 0.035, 0.002), (-0.07, 0.165, z + 0.008), paper, root, rot=(-35, 0, -6))
    # Staub oben (Flecken) und Spinnwebe in der hinteren oberen Ecke
    for i, (x, zz, r) in enumerate(((-0.1, -0.15, 0.05), (0.08, 0.05, 0.04), (-0.05, 0.18, 0.03))):
        c.cylinder(f"dust_{i}", r, 0.0015, (x, H + 0.002, zz), staub, root, segments=7)
    web = c.mat("papier")
    x0, y0, z0 = -W / 2, H, -D / 2
    threads = []
    for a in (0, 30, 60, 90):
        r = math.radians(a)
        threads.append(c.tube("p", [(x0, y0, z0), (x0 + 0.09 * math.cos(r), y0 + 0.001, z0 + 0.09 * math.sin(r))],
                              0.0008, material=web, parent_obj=root, segments=4, smooth_steps=1))
    for dd in (0.035, 0.07):
        pts = [(x0 + dd * math.cos(math.radians(a)), y0 + 0.0012, z0 + dd * math.sin(math.radians(a))) for a in range(0, 91, 30)]
        threads.append(c.tube("p", pts, 0.0007, material=web, parent_obj=root, segments=4, smooth_steps=2))
    c.join("cobweb", threads)


c.run(build, "parcel_box_large", "props", size=(W, H + 0.003, D), budget=900)
