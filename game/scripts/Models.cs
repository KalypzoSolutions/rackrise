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

    /// <summary>Modell für ein Teil. Hat das Teil kein eigenes Modell, kommt das Modell seiner Art (z. B. jede Platte als Drehscheibe).</summary>
    public static Node3D? SpawnPart(Part part) => Spawn(PartModels.TryGetValue(part.Name, out var path) ? path : part switch
    {
        Chassis { HotSwap: true } => "parts/schnellwechsler_hs4.glb",
        Chassis => "parts/blechkiste_2000.glb",
        Motherboard => "parts/bastelbrett_b4.glb",
        Cpu => "parts/rechenknecht_q4.glb",
        Ram => "parts/gedaechtnisstuetze_4gb_ddr3.glb",
        Drive => "parts/drehscheibe_500.glb",
        PowerSupply => "parts/volt_o_mat_300.glb",
        _ => "parts/netzflitzer_1g.glb",
    });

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
