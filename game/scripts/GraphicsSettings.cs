using Godot;

namespace RackRise.Client;

/// <summary>
/// Grafik-Einstellungen (docs/features/graphics/design.md, Regeln 1, 4 und Edge case „schwacher Rechner“):
/// Kantenglättung, Schattenqualität, Vollbild. Liegen in user://settings.cfg, nicht im Spielstand (gehören zum Rechner).
/// </summary>
public static class GraphicsSettings
{
    private const string Path = "user://settings.cfg";
    public static readonly string[] MsaaNames = ["Aus", "2×", "4×", "8×"];
    public static readonly string[] ShadowNames = ["Niedrig", "Hoch"];
    public static readonly string[] QualityNames = ["Niedrig", "Mittel", "Hoch"];

    public static int Msaa { get; set; } = 2;       // 4× (Standard)
    public static bool Fxaa { get; set; } = true;
    public static int Shadows { get; set; } = 1;    // Hoch
    public static bool Fullscreen { get; set; }
    /// <summary>Grafik-Stufe (Regel 12): 0 ohne Server-Licht und Spiegelungen, 1 Probes und kleines Licht-Budget, 2 dazu SSR.</summary>
    public static int Quality { get; set; } = 1;

    public static void Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok) return;
        Msaa = Mathf.Clamp((int)cfg.GetValue("grafik", "msaa", Msaa), 0, 3);
        Fxaa = (bool)cfg.GetValue("grafik", "fxaa", Fxaa);
        Shadows = Mathf.Clamp((int)cfg.GetValue("grafik", "schatten", Shadows), 0, 1);
        Fullscreen = (bool)cfg.GetValue("grafik", "vollbild", Fullscreen);
        Quality = Mathf.Clamp((int)cfg.GetValue("grafik", "stufe", Quality), 0, 2);
    }

    public static void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("grafik", "msaa", Msaa);
        cfg.SetValue("grafik", "fxaa", Fxaa);
        cfg.SetValue("grafik", "schatten", Shadows);
        cfg.SetValue("grafik", "vollbild", Fullscreen);
        cfg.SetValue("grafik", "stufe", Quality);
        cfg.Save(Path);
    }

    /// <summary>„Grafik niedrig“: keine MSAA, kleinere und härtere Schatten, Stufe Niedrig.</summary>
    public static void Low()
    {
        Msaa = 0;
        Quality = 0;
        Fxaa = true;
        Shadows = 0;
    }

    public static void Apply(Viewport viewport)
    {
        viewport.Msaa3D = (Viewport.Msaa)Msaa;
        viewport.ScreenSpaceAA = Fxaa ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled;
        var high = Shadows == 1;
        viewport.PositionalShadowAtlasSize = high ? 4096 : 2048;
        RenderingServer.DirectionalShadowAtlasSetSize(high ? 4096 : 2048, true);
        var quality = high ? RenderingServer.ShadowQuality.SoftHigh : RenderingServer.ShadowQuality.SoftLow;
        RenderingServer.DirectionalSoftShadowFilterSetQuality(quality);
        RenderingServer.PositionalSoftShadowFilterSetQuality(quality);
        // Nur umschalten, wenn nötig: ein maximiertes Fenster bleibt maximiert.
        var isFull = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (Fullscreen != isFull)
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }
}
