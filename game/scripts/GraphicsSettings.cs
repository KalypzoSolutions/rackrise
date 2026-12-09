using Godot;

namespace RackRise.Client;

/// <summary>
/// Grafik-Einstellungen (docs/features/graphics/design.md, Regeln 1, 4 und Edge case „schwacher Rechner“):
/// Kantenglättung, Schattenqualität, Vollbild; dazu Steuerung (Maus-Empfindlichkeit, Y umkehren) und Lautstärke.
/// Liegen in user://settings.cfg, nicht im Spielstand (gehören zum Rechner).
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

    /// <summary>Faktor auf die Mausbewegung beim Umschauen, im Gehen und in der Nahansicht (0,25–3).</summary>
    public static float MouseSensitivity { get; set; } = 1f;
    public static bool InvertY { get; set; }
    /// <summary>Hinweise zeigen Maussymbole statt Tasten, wo es einen Maus-Weg gibt (D-024).</summary>
    public static bool MouseHints { get; set; } = true;
    /// <summary>Eigene Tastenbelegung: Aktion → Keycode (nur geänderte; <see cref="Controls"/>).</summary>
    public static Dictionary<string, long> KeyBindings { get; } = [];
    /// <summary>Gesamtlautstärke 0–100 %.</summary>
    public static int Volume { get; set; } = 100;

    /// <summary>Vorzeichen für die senkrechte Mausbewegung (−1 bei „Y umkehren“).</summary>
    public static float YSign => InvertY ? -1f : 1f;

    public static void Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok) return;
        Msaa = Mathf.Clamp((int)cfg.GetValue("grafik", "msaa", Msaa), 0, 3);
        Fxaa = (bool)cfg.GetValue("grafik", "fxaa", Fxaa);
        Shadows = Mathf.Clamp((int)cfg.GetValue("grafik", "schatten", Shadows), 0, 1);
        Fullscreen = (bool)cfg.GetValue("grafik", "vollbild", Fullscreen);
        Quality = Mathf.Clamp((int)cfg.GetValue("grafik", "stufe", Quality), 0, 2);
        MouseSensitivity = Mathf.Clamp((float)cfg.GetValue("steuerung", "maus", MouseSensitivity), 0.25f, 3f);
        InvertY = (bool)cfg.GetValue("steuerung", "y_umkehren", InvertY);
        MouseHints = (bool)cfg.GetValue("steuerung", "maussymbole", MouseHints);
        KeyBindings.Clear();
        if (cfg.HasSection("tasten"))
            foreach (var id in cfg.GetSectionKeys("tasten")) KeyBindings[id] = (long)cfg.GetValue("tasten", id);
        Volume = Mathf.Clamp((int)cfg.GetValue("ton", "lautstaerke", Volume), 0, 100);
    }

    public static void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("grafik", "msaa", Msaa);
        cfg.SetValue("grafik", "fxaa", Fxaa);
        cfg.SetValue("grafik", "schatten", Shadows);
        cfg.SetValue("grafik", "vollbild", Fullscreen);
        cfg.SetValue("grafik", "stufe", Quality);
        cfg.SetValue("steuerung", "maus", MouseSensitivity);
        cfg.SetValue("steuerung", "y_umkehren", InvertY);
        cfg.SetValue("steuerung", "maussymbole", MouseHints);
        foreach (var (id, key) in KeyBindings) cfg.SetValue("tasten", id, key);
        cfg.SetValue("ton", "lautstaerke", Volume);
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

    public static void ApplyVolume() => AudioServer.SetBusVolumeDb(0, Volume == 0 ? -80 : Mathf.LinearToDb(Volume / 100f));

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
        ApplyVolume();
        // Nur umschalten, wenn nötig: ein maximiertes Fenster bleibt maximiert.
        var isFull = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (Fullscreen != isFull)
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }
}
