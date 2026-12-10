using Godot;
using RackRise.Sim.Parts;

namespace RackRise.Client;

/// <summary>
/// Lädt die 3D-Modelle aus game/assets/models (Auftrag: docs/MODELLE.md) und gibt ihnen den Comic-Look:
/// Toon-Beleuchtung und dunkle Umrisse per Shader (D-008).
/// </summary>
public static class Models
{
    public const string Root = "res://assets/models/";

    private static readonly Dictionary<string, PackedScene> Cache = [];
    private static readonly HashSet<Material> Tooned = [];
    private static ShaderMaterial? _outline;

    /// <summary>Teilename aus dem Katalog → Modell im Ordner parts/.</summary>
    private static readonly Dictionary<string, string> PartModels = new()
    {
        ["Blechkiste 2000"] = "parts/blechkiste_2000.glb",
        ["Schnellwechsler HS4"] = "parts/schnellwechsler_hs4.glb",
        ["Bastelbrett B4"] = "parts/bastelbrett_b4.glb",
        ["Rechenknecht Q4"] = "parts/rechenknecht_q4.glb",
        ["Gedächtnisstütze 4 GB DDR3"] = "parts/gedaechtnisstuetze_4gb_ddr3.glb",
        ["Drehscheibe 500"] = "parts/drehscheibe_500.glb",
        ["Volt-O-Mat 300"] = "parts/volt_o_mat_300.glb",
        ["Netzflitzer 1G"] = "parts/netzflitzer_1g.glb",
        // Varianten (MODELLE.md 4.9): ein Modell je Bauart, Größe/Leistung sieht man nicht
        ["Rechenknecht X8"] = "parts/rechenknecht_x.glb",
        ["Rechenknecht X12"] = "parts/rechenknecht_x.glb",
        ["Denkmaschine 16"] = "parts/denkmaschine.glb",
        ["Denkmaschine 32"] = "parts/denkmaschine.glb",
        ["Merkhilfe 8 GB DDR4"] = "parts/merkhilfe_ddr4.glb",
        ["Merkhilfe 16 GB DDR4"] = "parts/merkhilfe_ddr4.glb",
        ["Elefantengedächtnis 16 GB DDR5"] = "parts/elefantengedaechtnis_ddr5.glb",
        ["Elefantengedächtnis 32 GB DDR5"] = "parts/elefantengedaechtnis_ddr5.glb",
        ["Flitzplatte 120"] = "parts/flitzplatte.glb",
        ["Flitzplatte 480"] = "parts/flitzplatte.glb",
        ["Flitzplatte 1000"] = "parts/flitzplatte.glb",
        ["Flitzplatte 2000"] = "parts/flitzplatte.glb",
        ["Blitzplatte NV 1000"] = "parts/blitzplatte_nv.glb",
        ["Ampère-Monster 800"] = "parts/ampere_monster.glb",
        ["Ampère-Monster 1200"] = "parts/ampere_monster.glb",
        ["Netzflitzer 10G"] = "parts/netzflitzer_10g.glb",
        ["Netzflitzer 25G"] = "parts/netzflitzer_10g.glb",
        // Gehäuse und Mainboards (MODELLE.md 4.10)
        ["Kellerkasten Mini"] = "parts/kellerkasten_mini.glb",
        ["Blechkiste 3000"] = "parts/blechkiste_3000.glb",
        ["Turmbau T6"] = "parts/turmbau_t6.glb",
        ["Schnellwechsler HS8"] = "parts/schnellwechsler_hs8.glb",
        ["Sparbrett µ2"] = "parts/sparbrett_mu2.glb",
        ["Werkelbrett W8"] = "parts/werkelbrett_w8.glb",
        ["Doppelherz DH2"] = "parts/doppelherz_dh2.glb",
        ["Profibrett P16"] = "parts/profibrett_p16.glb",
        ["Zwillingswerk Z2"] = "parts/zwillingswerk_z2.glb",
    };

    private static ShaderMaterial Outline => _outline ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shaders/outline.gdshader") };

    /// <summary>Instanz eines Modells, z. B. "furniture/workbench.glb". Null, wenn die Datei fehlt.</summary>
    public static Node3D? Spawn(string path, bool outline = true)
    {
        if (!Cache.TryGetValue(path, out var scene))
        {
            if (!ResourceLoader.Exists(Root + path)) return null;
            scene = GD.Load<PackedScene>(Root + path);
            Cache[path] = scene;
        }
        var node = scene.Instantiate<Node3D>();
        ApplyLook(node, outline);
        return node;
    }

    /// <summary>Modelldatei eines Teils. Hat das Teil kein eigenes Modell, kommt das Modell seiner Art (z. B. jede Platte als Drehscheibe).</summary>
    public static string PartFile(Part part) => PartModels.TryGetValue(part.Name, out var path) ? path : part switch
    {
        NetworkDevice device => device.Model.ModelFile,
        Chassis { HotSwap: true } => "parts/schnellwechsler_hs4.glb",
        Chassis => "parts/blechkiste_2000.glb",
        Motherboard => "parts/bastelbrett_b4.glb",
        Cpu => "parts/rechenknecht_q4.glb",
        Ram => "parts/gedaechtnisstuetze_4gb_ddr3.glb",
        Drive => "parts/drehscheibe_500.glb",
        PowerSupply => "parts/volt_o_mat_300.glb",
        _ => "parts/netzflitzer_1g.glb",
    };

    /// <summary>Name des Teile-Fotos (game/assets/ui/parts, tools/blender/thumbs.py): gleich der Modelldatei.</summary>
    public static string Photo(Part part) => System.IO.Path.GetFileNameWithoutExtension(PartFile(part));

    /// <summary>Foto für Werkzeug und Garagen-Kram mit eigenem Modell; sonst null (Angebot ohne Bild).</summary>
    public static string? Photo(Sim.Equipment item) => item switch
    {
        Sim.Equipment.Fan => "ventilator",
        Sim.Equipment.AirConditioner => "klimageraet",
        Sim.Equipment.PowerStrip => "power_strip",
        Sim.Equipment.NetworkSwitch => "switch_weiche8",
        Sim.Equipment.Laptop => "laptop",
        Sim.Equipment.CoffeeMachine => "coffee_machine",
        Sim.Equipment.Cot => "bed",
        _ => null,
    };

    /// <summary>Foto für mehrere Teile: zusammengebaut der fertige Server (Hot-Swap zeigt sein Gehäuse), lose das Gehäuse.</summary>
    public static string Photo(IReadOnlyList<Part> parts, bool assembled)
    {
        if (parts.Count == 0) return ""; // leerer Server: kein Foto
        var chassis = parts.OfType<Chassis>().FirstOrDefault();
        if (chassis is null) return Photo(parts[0]);
        return assembled && !chassis.HotSwap ? "server_" + Photo(chassis) : Photo(chassis);
    }

    /// <summary>Modell für ein Teil; kaputte Teile zeigen state_defekt (Brandfleck, Rauch), heile state_ok (MODELLE.md 4.11).</summary>
    public static Node3D? SpawnPart(Part part)
    {
        var model = Spawn(PartFile(part));
        if (model is null) return null;
        SetBroken(model, part.IsBroken);
        SetGlow(model, "bulb", false);
        return model;
    }

    public static void SetBroken(Node root, bool broken)
    {
        if (Find(root, "state_ok") is { } ok) ok.Visible = !broken;
        if (Find(root, "state_defekt") is { } bad) bad.Visible = broken;
    }

    /// <summary>Fertiger, geschlossener Server: Hot-Swap-Gehäuse zeigen sich selbst, sonst servers/server_&lt;gehäuse&gt;.glb,
    /// ohne eigenes Modell der Blechkiste-Server.</summary>
    public static Node3D? SpawnServer(Chassis chassis)
    {
        if (chassis.HotSwap) return SpawnPart(chassis);
        var own = PartModels.TryGetValue(chassis.Name, out var path) ? "servers/server_" + path["parts/".Length..] : null;
        return (own is not null ? Spawn(own) : null) ?? Spawn("servers/server_blechkiste_2000.glb");
    }

    /// <summary>Kind-Node mit diesem Namen irgendwo unterhalb.</summary>
    public static Node3D? Find(Node root, string name) => root.FindChild(name, true, false) as Node3D;

    /// <summary>Toon-Shading und Umriss für alle Meshes; Leucht-Meshes (*_glow), Bildschirme und Leuchtflächen ohne Umriss.</summary>
    private static void ApplyLook(Node node, bool outline)
    {
        if (node is MeshInstance3D mesh && mesh.Mesh is not null)
        {
            var name = mesh.Name.ToString();
            // Leuchtteile, Glanzstreifen und Lichtkegel (MODELLE.md 2.4, D-026) bekommen keinen Umriss.
            var glowingName = name.EndsWith("_glow") || name == "screen" || name == "sun_patch" || name.Contains("_cone");
            var glowing = glowingName;
            for (var i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is not BaseMaterial3D m) continue;
                var mat = m.ResourceName;
                var surfaceGlow = glowingName || mat.StartsWith("mat_glow_") || mat == "mat_glanz"; // je Fläche, sonst steckt eine Leuchtfläche die übrigen an
                glowing |= surfaceGlow;
                if (name.Contains("_cone"))
                {
                    // Laternen-Lichtkegel: eigene, halbtransparente Kopie (das Glow-Material teilen sich auch die Fenster).
                    var cone = (BaseMaterial3D)m.Duplicate();
                    cone.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
                    cone.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
                    cone.AlbedoColor = m.AlbedoColor with { A = 0.07f };
                    cone.EmissionEnabled = false;
                    cone.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
                    mesh.SetSurfaceOverrideMaterial(i, cone);
                    continue;
                }
                if (!Tooned.Add(m)) continue;
                if (mat == "mat_glanz") MakeShine(m);
                if (surfaceGlow) continue;
                m.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon;
                m.SpecularMode = BaseMaterial3D.SpecularModeEnum.Toon;
                if (Gloss.TryGetValue(mat, out var roughness))
                {
                    m.Roughness = roughness;
                    m.MetallicSpecular = 0.6f;
                }
            }
            if (outline && !glowing) mesh.MaterialOverlay = Outline;
        }
        foreach (var child in node.GetChildren()) ApplyLook(child, outline);
    }

    /// <summary>Glanz-Ausnahmen (MODELLE.md 2.4): nur diese Materialien weichen von Roughness 1 ab; Spiegelung kommt aus Probes/SSR.</summary>
    private static readonly Dictionary<string, float> Gloss = new()
    {
        ["mat_glas"] = 0.1f, ["mat_lack_blau"] = 0.3f, ["mat_lack_gelb"] = 0.3f, ["mat_auto_rot"] = 0.3f,
        ["mat_chrom"] = 0.25f, ["mat_pfuetze"] = 0.05f,
    };

    /// <summary>Gemalter Comic-Glanz auf Glas: weiß, unbeleuchtet, 30 % deckend (design.md Numbers).</summary>
    private static void MakeShine(BaseMaterial3D m)
    {
        m.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        m.AlbedoColor = Colors.White with { A = 0.3f };
        m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
    }

    /// <summary>Setzt ein Modell an einen Anker/Slot: Anker wird Eltern-Node, lokale Transformation = Einheitsmatrix (MODELLE.md 3.1).</summary>
    public static Node3D? Attach(Node3D parent, string anchor, Node3D? child)
    {
        if (child is null) return null;
        var target = Find(parent, anchor) ?? parent;
        target.AddChild(child);
        child.Transform = Transform3D.Identity;
        return child;
    }

    /// <summary>LED an/aus: Leucht-Mesh skalieren (MODELLE.md 2.4).</summary>
    public static void SetGlow(Node root, string led, bool on)
    {
        if (Find(root, led + "_glow") is { } glow) glow.Scale = on ? Vector3.One : Vector3.Zero;
    }
}
