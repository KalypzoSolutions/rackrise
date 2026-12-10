"""Prüft alle .glb gegen docs/MODELLE.md (Maße, Budget, Wurzel, Namen, Materialien, Animationen).

blender --background --factory-startup --python tools/blender/validate.py
Exit-Code 1, wenn ein Modell fehlt oder einen Fehler hat. Fügt außerdem den Slot-Test (Abschnitt 5) aus.
"""
import json
import struct
import sys
from pathlib import Path

import bpy
from mathutils import Quaternion

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as c  # noqa: E402

PARTS_ANIMS = {"install", "remove"}
# name: (kategorie, (B,H,T) oder None, budget, empties, animationen, zustände)
SPEC = {
    "blechkiste_2000": ("parts", (0.22, 0.50, 0.48), 3000,
                        {"slot_board", "slot_psu", "bay_0", "bay_1", "fx_top"},
                        {"fan_spin_loop", "led_disk_blink_loop", "wobble"}, set()),
    "bastelbrett_b4": ("parts", (0.305, 0.035, 0.244), 3000,
                       {"slot_cpu_0", "slot_ram_0", "slot_ram_1", "slot_ram_2", "slot_ram_3", "slot_nic"},
                       PARTS_ANIMS, set()),
    "rechenknecht_q4": ("parts", (0.09, 0.07, 0.09), 1200, set(), PARTS_ANIMS | {"fan_spin_loop"}, set()),
    "gedaechtnisstuetze_4gb_ddr3": ("parts", (0.133, 0.034, 0.008), 600, set(), PARTS_ANIMS, set()),
    "drehscheibe_500": ("parts", (0.102, 0.026, 0.147), 800, {"fx_smoke"},
                        PARTS_ANIMS | {"failing_shake_loop"}, {"state_ok", "state_defekt"}),
    "volt_o_mat_300": ("parts", None, 1200, {"fx_smoke"}, PARTS_ANIMS | {"fan_spin_loop"}, set()),
    "server_blechkiste_2000": ("servers", (0.22, 0.50, 0.48), 1500, {"anchor_altar", "fx_top", "anchor_stack_top"},
                               {"power_on", "power_off", "fan_spin_loop", "led_disk_blink_loop",
                                "led_error_blink_loop", "crash_shake"}, set()),
    "garage_room": ("garage", None, 13400,  # D-026: Budget 40 000 (MODELLE.md 8)
                    {"anchor_workbench", "anchor_shelf", "anchor_chair", "anchor_spawn", "anchor_coffee_corner"},
                    {"door_open", "door_close", "lamp_flicker"}, set()),
    "workbench": ("furniture", (1.8, 0.9, 0.7), 3000,
                  {"anchor_server", "anchor_monitor", "anchor_keyboard", "anchor_duck", "anchor_mug",
                   "anchor_coffee", "anchor_pc_tower", "anchor_power_strip", "cam_closeup"}, {"wobble"}, set()),
    "heavy_shelf": ("furniture", (1.0, 1.8, 0.5), 2500,
                    {f"shelf_slot_{e}_{p}" for e in range(4) for p in range(3)}, {"wobble"}, set()),
    "admin_monitor": ("furniture", (0.50, 0.45, 0.22), 1500, set(), {"power_on"}, set()),
    "admin_pc_tower": ("furniture", (0.18, 0.38, 0.40), 1000, set(),
                       {"led_disk_blink_loop", "fan_spin_loop"}, set()),
    "keyboard": ("furniture", (0.45, 0.04, 0.16), 1500, set(), {"typing_loop"}, set()),
    "netzflitzer_1g": ("parts", (0.020, 0.100, 0.125), 800, set(), PARTS_ANIMS, set()),
    "office_chair": ("furniture", (0.60, 1.00, 0.60), 2500, set(), {"spin", "sag"}, set()),
    "power_strip": ("props", None, 600, {"fx_spark", "anchor_stack_top"}, {"overload_shake"}, set()),
    # Neue Modelle (D-022): Budget hier /3, weil unten mit BUDGET_FACTOR multipliziert wird.
    "router": ("props", None, 1000, {"port_0", "port_3"}, set(), set()),
    "switch_8": ("props", None, 1000, {"port_0", "port_7"}, set(), set()),
    "player_body": ("player", None, 2700, {"eye", "grip_r"}, {"idle_loop", "walk_loop", "carry_loop", "sit_loop", "type_loop"}, set()),
    "street_scene": ("garage", None, 60000,  # D-026: Budget 180 000 (MODELLE.md 28)
                      {"anchor_parcel", "anchor_sun", "bound_walk", "lights_night"}, set(), set()),
    "cable_power_1m": ("props", (1.0, 0.03, 0.25), 600, set(), set(), set()),
    "cable_pile": ("props", (0.50, 0.15, 0.40), 1500, set(), set(), set()),
    "coffee_machine": ("props", (0.22, 0.36, 0.28), 1500, {"anchor_cup", "fx_steam", "fx_smoke"},
                       {"brew", "broken_idle_loop", "broken_sputter"}, {"state_ok", "state_kaputt"}),
    "coffee_mug": ("props", (0.11, 0.10, 0.08), 600, {"fx_steam"}, {"steam_loop"},
                   {"state_voll", "state_leer"}),
    "rubber_duck": ("props", (0.09, 0.10, 0.11), 1000, {"fx_tip"}, {"squeak", "idle_loop"}, set()),
    "server_altar": ("props", (0.16, 0.12, 0.08), 1000, set(), {"flame_flicker_loop", "appear"}, set()),
    "flyer_stack": ("props", (0.15, 0.05, 0.21), 400, set(), set(), {"state_voll", "state_wenig"}),
    "parcel_box": ("props", (0.40, 0.30, 0.30), 500, set(), set(), set()),
    "parcel_box_large": ("props", (0.36, 0.603, 0.56), 900, set(), set(), set()),
    "rack_19": ("props", (0.60, 1.32, 0.80), 3000, {f"rack_u_{u}" for u in range(24)}, set(), set()),
    "rack_server_1he": ("servers", (0.483, 0.0445, 0.63), 2500, {"anchor_stack_top", "led_power_glow", "led_disk_glow", "led_error_glow"},
                        {"power_on", "led_disk_blink_loop"}, set()),
    "rack_server_2he": ("servers", (0.483, 0.089, 0.63), 3000, {"anchor_stack_top", "led_power_glow", "led_disk_glow", "led_error_glow"},
                        {"power_on", "led_disk_blink_loop"}, set()),
    "figure_kalle": ("player", None, 3500, {"eye"}, {"idle_loop", "wave"}, set()),
    "pizza_box": ("props", (0.33, 0.05, 0.33), 800, set(), {"lid_open", "lid_close"}, set()),
    "fp_arms": ("player", None, 6000, {"grip_r"},
                {"idle_loop", "grab", "hold_loop", "insert", "pull", "type_loop", "drink", "shield_eyes"}, set()),
    "schnellwechsler_hs4": ("parts", (0.22, 0.50, 0.48), 3000,
                            {"slot_board", "slot_psu", "bay_0", "bay_1", "bay_2", "bay_3", "fx_top"},
                            {"fan_spin_loop", "led_disk_blink_loop"} |
                            {f"bay_door_{n}_{oc}" for n in range(4) for oc in ("open", "close")}, set()),
    "laptop": ("props", (0.34, 0.025, 0.24), 1500, set(), {"lid_open", "lid_close"}, set()),
    # Lager-Ecke (MODELLE.md 4.8)
    "storage_shelf": ("furniture", (1.2, 1.9, 0.55), 3000,
                      {f"server_slot_{i}" for i in range(6)} | {f"box_slot_{i}" for i in range(4)}
                      | {f"carton_slot_{i}" for i in range(3)}, set(), set()),
    "moving_box": ("props", (0.36, 0.30, 0.45), 1500, {"label"}, set(), set()),
    "parts_bin": ("props", (0.25, 0.18, 0.40), 1500, {"label"}, set(), set()),
    "bed": ("furniture", (0.95, 0.75, 2.05), 3000, set(), set(), set()),
    # Teile-Varianten und Klima (MODELLE.md 4.9)
    "flitzplatte": ("parts", (0.1016, 0.026, 0.147), 800, {"fx_smoke"}, PARTS_ANIMS, set()),
    "blitzplatte_nv": ("parts", (0.1016, 0.020, 0.147), 800, {"fx_smoke"}, PARTS_ANIMS, set()),
    "merkhilfe_ddr4": ("parts", (0.133, 0.035, 0.008), 600, set(), PARTS_ANIMS, set()),
    "elefantengedaechtnis_ddr5": ("parts", (0.133, 0.043, 0.008), 600, set(), PARTS_ANIMS, set()),
    "rechenknecht_x": ("parts", (0.09, 0.127, 0.073), 1200, set(), PARTS_ANIMS | {"fan_spin_loop"}, set()),
    "denkmaschine": ("parts", (0.11, 0.171, 0.082), 1200, {"bulb_glow"}, PARTS_ANIMS | {"fan_spin_loop"}, set()),
    "ampere_monster": ("parts", None, 1200, {"fx_smoke"}, PARTS_ANIMS | {"fan_spin_loop"}, set()),
    "netzflitzer_10g": ("parts", (0.027, 0.100, 0.125), 800, {"led_link_glow", "led_act_glow"}, PARTS_ANIMS | {"fan_spin_loop"}, set()),
    "ventilator": ("props", (0.42, 1.243, 0.57), 2000, {"head", "rotor", "fx_wind"},
                   {"fan_spin_loop", "oscillate_loop", "wobble"}, set()),
    "klimageraet": ("props", (0.527, 1.289, 0.755), 2000, {"flap", "fx_cold", "fx_drip", "led_power_glow"},
                    {"flap_swing_loop", "power_on"}, set()),
    # Gehäuse, Mainboards, fertige Server (MODELLE.md 4.10)
    "kellerkasten_mini": ("parts", (0.22, 0.50, 0.48), 3000, {"slot_board", "slot_psu", "bay_0", "fx_top"},
                          {"fan_spin_loop", "led_disk_blink_loop", "wobble"}, set()),
    "blechkiste_3000": ("parts", (0.22, 0.50, 0.48), 3000, {"slot_board", "slot_psu", "bay_0", "bay_1", "bay_2", "fx_top"},
                        {"fan_spin_loop", "led_disk_blink_loop", "wobble"}, set()),
    "turmbau_t6": ("parts", (0.22, 0.50, 0.48), 3000, {"slot_board", "slot_psu", "fx_top"} | {f"bay_{i}" for i in range(6)},
                   {"fan_spin_loop", "led_disk_blink_loop"}, set()),
    "schnellwechsler_hs8": ("parts", (0.22, 0.50, 0.48), 3000, {"slot_board", "slot_psu", "fx_top"} | {f"bay_{i}" for i in range(8)},
                            {"fan_spin_loop", "led_disk_blink_loop"} | {f"bay_door_{n}_{oc}" for n in range(8) for oc in ("open", "close")}, set()),
    "sparbrett_mu2": ("parts", (0.244, 0.035, 0.244), 3000, {"slot_cpu_0", "slot_ram_0", "slot_ram_1", "slot_nic"}, PARTS_ANIMS, set()),
    "werkelbrett_w8": ("parts", (0.305, 0.035, 0.244), 3000, {"slot_cpu_0", "slot_nic"} | {f"slot_ram_{i}" for i in range(8)}, PARTS_ANIMS, set()),
    "doppelherz_dh2": ("parts", (0.305, 0.035, 0.244), 3000, {"slot_cpu_0", "slot_cpu_1", "slot_nic"} | {f"slot_ram_{i}" for i in range(8)},
                       PARTS_ANIMS, set()),
    "profibrett_p16": ("parts", (0.305, 0.040, 0.244), 3000, {"slot_cpu_0", "slot_nic"} | {f"slot_ram_{i}" for i in range(8)}, PARTS_ANIMS, set()),
    "zwillingswerk_z2": ("parts", (0.305, 0.035, 0.244), 3000, {"slot_cpu_0", "slot_cpu_1", "slot_nic"} | {f"slot_ram_{i}" for i in range(16)},
                         PARTS_ANIMS, set()),
}
_SERVER_SPEC = SPEC["server_blechkiste_2000"]
for _n in ("kellerkasten_mini", "blechkiste_3000", "turmbau_t6"):
    SPEC[f"server_{_n}"] = _SERVER_SPEC


# Alle Teile haben heil/kaputt (MODELLE.md 4.11); das Spiel schaltet nach Part.IsBroken um.
for _n, (_cat, *_rest) in list(SPEC.items()):
    if _cat == "parts":
        SPEC[_n] = (_cat, *_rest[:-1], _rest[-1] | {"state_ok", "state_defekt"})


def _net(n_ports):
    """Pflicht-Nodes eines Netzwerkgeräts (MODELLE.md 33): Ports, Port-LEDs mit Glow, Power-LED, Stapel-Anker."""
    return ({f"port_{i}" for i in range(n_ports)} | {f"led_port_{i}" for i in range(n_ports)}
            | {f"led_port_{i}_glow" for i in range(n_ports)} | {"led_power", "led_power_glow", "anchor_stack_top"})


# Netzwerkgeräte (D-029, MODELLE.md 33). Maße ohne Antennen (Meshes antenna*). 19″: Breite inkl. Rack-Ohren.
RACK = (0.44, 0.044, 0.30)
for _name, _cat, _size, _budget, _ports in [
    ("router_kistchen4", "props", (0.25, 0.05, 0.15), 2000, 4),
    ("router_kistchen4plus", "props", (0.28, 0.05, 0.17), 2000, 4),
    ("router_turm8", "props", (0.22, 0.06, 0.18), 2000, 8),
    ("switch_weiche5", "props", (0.20, 0.04, 0.12), 2000, 5),
    ("switch_weiche8", "props", (0.30, 0.045, 0.18), 2000, 8),
    ("switch_weiche16", "props", (0.33, 0.045, 0.20), 2000, 16),
    ("router_k1", "rack", RACK, 3000, 10),
    ("router_k2", "rack", RACK, 3000, 8),
    ("switch_stellwerk24", "rack", RACK, 3000, 24),
    ("switch_stellwerk48", "rack", RACK, 3000, 52),
    ("switch_kernweiche48x", "rack", RACK, 3000, 48),
    ("switch_kernweiche32q", "rack", RACK, 3000, 32),
]:
    SPEC[_name] = (_cat, _size, _budget, _net(_ports), set(), set())

ALLOWED_MATS = ({f"mat_{p}" for p in c.PALETTE} | {f"mat_led_{k}" for k in c.LED}
                | {f"mat_glow_{k}" for k in c.GLOW} | {"mat_screen", "mat_flamme"})
EXTRA_MATS = {"mat_oelfleck", "mat_glow_patch"}  # Sonderfarben, die die Liste ausdrücklich beschreibt


def load(path):
    """Szene leeren, .glb importieren, Ruhelage setzen."""
    c.reset_scene()
    return import_rest(path)


def import_rest(path):
    """Hängt eine .glb an und setzt die Ruhelage aus den glTF-Nodes (der Importer setzt sonst
    Frame 0 der ersten Animation als Pose). Knochen-Anzeigeformen des Importers werden entfernt.
    Gibt die neuen Objekte zurück."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    new = [o for o in bpy.data.objects if o not in before]
    data = path.read_bytes()
    n = struct.unpack("<I", data[12:16])[0]
    nodes = {nd.get("name"): nd for nd in json.loads(data[20:20 + n])["nodes"]}
    shapes = {pb.custom_shape for o in new if o.type == "ARMATURE"
              for pb in o.pose.bones if pb.custom_shape}
    for o in list(new):
        if o in shapes:
            new.remove(o)
            bpy.data.objects.remove(o)
            continue
        if o.animation_data:
            o.animation_data.action = None
        nd = nodes.get(o.name.split(".")[0])  # zweiter Import derselben Datei: name.001
        if nd is None:
            continue
        t = nd.get("translation", [0, 0, 0])
        r = nd.get("rotation", [0, 0, 0, 1])
        sc = nd.get("scale", [1, 1, 1])
        o.rotation_mode = "QUATERNION"
        o.location = c.G(*t)
        o.rotation_quaternion = Quaternion((r[3], r[0], -r[2], r[1]))  # glTF xyzw -> Blender
        o.scale = c.scale_g(*sc)
        if o.type == "ARMATURE":
            for pb in o.pose.bones:
                pb.location, pb.rotation_quaternion, pb.scale = (0, 0, 0), (1, 0, 0, 0), (1, 1, 1)
    bpy.context.view_layer.update()
    return new


def check_model(name, spec):
    cat, size, budget, empties, anims, states = spec
    path = c.MODELS_DIR / cat / f"{name}.glb"
    if not path.exists():
        return ["fehlt"]
    errs = []
    objs = load(path)
    names = {o.name.split(".")[0] for o in objs}  # Import hängt bei Kollisionen .001 an
    roots = [o for o in objs if o.parent is None]
    if [r.name for r in roots] != [name]:
        errs.append(f"Wurzel {[r.name for r in roots]}")
    if size:
        _, _, sz = c.bounds_g([o for o in objs if not o.name.startswith(("antenna", "smoke"))])  # Antennen und Defekt-Rauch ragen über
        for i, (a, b) in enumerate(zip(sz, size)):
            if abs(a - b) > b * 0.05 + 1e-4:
                errs.append(f"Maß {'XYZ'[i]} {a:.3f}≠{b}")
    tris = c.tri_count()
    budget *= c.BUDGET_FACTOR  # D-022: höhere Auflösung
    if tris > budget:
        errs.append(f"Dreiecke {tris}>{budget}")
    if missing := (empties | states) - names:
        errs.append(f"fehlende Nodes {sorted(missing)}")
    got_anims = {a.name for a in bpy.data.actions}
    # Importer benennt Actions <anim>_<objekt> oder <anim>; Präfix reicht
    for a in anims:
        if not any(g == a or g.startswith(a + "_") for g in got_anims):
            errs.append(f"Animation {a} fehlt")
    for m in bpy.data.materials:
        if m.users and m.name not in ALLOWED_MATS | EXTRA_MATS:
            errs.append(f"Material {m.name}")
    for o in objs:
        if o.type in {"CAMERA", "LIGHT"}:
            errs.append(f"{o.type} {o.name}")
        if not o.name.endswith("_glow") and any(s < 0 for s in o.scale):
            errs.append(f"negative Skalierung {o.name}")
    return errs + [f"(info: {tris} tris)"] if not errs else errs


def main():
    bad = 0
    for name, spec in SPEC.items():
        errs = check_model(name, spec)
        real = [e for e in errs if not e.startswith("(info")]
        bad += bool(real)
        print(f"{'OK  ' if not real else 'FAIL'} {name}: {'; '.join(errs)}")
    print(f"\n{len(SPEC) - bad}/{len(SPEC)} Modelle ok")
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
