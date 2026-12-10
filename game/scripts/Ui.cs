using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace RackRise.Client;

/// <summary>
/// Gemeinsamer Comic-Stil für alle Oberflächen (D-017): dicke dunkle Ränder, kräftige Farben, eine Schrift.
/// Dazu kleine Helfer, um Oberflächen per Code zu bauen (CLAUDE.md: Szenen per Code).
/// </summary>
public static class Ui
{
    public static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    // Palette (passt zu docs/MODELLE.md 2.5)
    public static readonly Color Ink = new("1e1b2e");
    public static readonly Color Paper = new("f7f4ea");
    public static readonly Color Cream = new("e6d8b5");
    public static readonly Color Blue = new("4f7cac");
    public static readonly Color Orange = new("e8742a");
    public static readonly Color Green = new("2e9e5b");
    public static readonly Color Yellow = new("ffd23f");
    public static readonly Color Red = new("d94a4a");

    public static readonly Color Good = new(0.18f, 0.62f, 0.36f);
    public static readonly Color Bad = new(0.85f, 0.25f, 0.25f);
    public static readonly Color Muted = new(0.12f, 0.11f, 0.18f, 0.6f);
    public static readonly Color Warn = new(0.9f, 0.55f, 0.1f);

    public static readonly Font Mono = new SystemFont { FontNames = ["Consolas", "Cascadia Mono", "DejaVu Sans Mono", "monospace"] };

    /// <summary>Runde, freundliche Schrift; fällt auf die Systemschrift zurück.</summary>
    public static readonly Font Comic = new SystemFont
    {
        FontNames = ["Comic Neue", "Patrick Hand", "Nunito", "Fredoka", "Trebuchet MS", "Verdana", "DejaVu Sans", "sans-serif"],
        FontWeight = 600,
        Fallbacks = [new SystemFont { FontNames = ["Segoe UI Emoji", "Noto Color Emoji", "Apple Color Emoji", "Segoe UI Symbol", "DejaVu Sans"] }],
    };

    private static Theme? _theme;

    /// <summary>Das eine Godot-Theme für alles (D-017). Wird an das Hauptfenster gehängt.</summary>
    public static Theme Theme => _theme ??= BuildTheme();

    public static StyleBoxFlat Box(Color bg, int border = 3, int radius = 10, Color? borderColor = null, int shadow = 4, int pad = 10)
    {
        var box = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = borderColor ?? Ink,
            ShadowColor = new Color(Ink, 0.35f),
            ShadowSize = 0,
            ShadowOffset = new Vector2(shadow, shadow),
            ContentMarginLeft = pad, ContentMarginRight = pad, ContentMarginTop = pad * 0.6f, ContentMarginBottom = pad * 0.6f,
            AntiAliasing = true,
        };
        box.SetBorderWidthAll(border);
        box.SetCornerRadiusAll(radius);
        if (shadow > 0) box.ShadowSize = 1;
        return box;
    }

    private static Theme BuildTheme()
    {
        var t = new Theme { DefaultFont = Comic, DefaultFontSize = 17 };

        t.SetColor("font_color", "Label", Ink);
        t.SetColor("font_color", "Button", Ink);
        t.SetColor("font_hover_color", "Button", Ink);
        t.SetColor("font_pressed_color", "Button", Paper);
        t.SetColor("font_disabled_color", "Button", new Color(Ink, 0.4f));
        t.SetColor("font_focus_color", "Button", Ink);
        t.SetStylebox("normal", "Button", Box(Yellow, radius: 12, pad: 12));
        t.SetStylebox("hover", "Button", Box(Yellow.Lightened(0.25f), radius: 12, pad: 12));
        t.SetStylebox("pressed", "Button", Box(Orange, radius: 12, pad: 12, shadow: 0));
        t.SetStylebox("disabled", "Button", Box(new Color("d8d2c2"), radius: 12, pad: 12, borderColor: new Color(Ink, 0.4f), shadow: 0));
        t.SetStylebox("focus", "Button", Box(Colors.Transparent, border: 2, radius: 12, borderColor: Blue, shadow: 0));
        t.SetConstant("icon_max_width", "Button", IconSize);
        t.SetConstant("h_separation", "Button", 8);

        t.SetStylebox("panel", "PanelContainer", Box(Paper, border: 4, radius: 16, shadow: 6, pad: 14));
        t.SetStylebox("panel", "Panel", Box(Paper, border: 4, radius: 16, shadow: 6));

        t.SetColor("font_color", "LineEdit", Ink);
        t.SetColor("font_placeholder_color", "LineEdit", new Color(Ink, 0.45f));
        t.SetColor("caret_color", "LineEdit", Ink);
        t.SetStylebox("normal", "LineEdit", Box(Colors.White, border: 3, radius: 8, shadow: 0, pad: 8));
        t.SetStylebox("focus", "LineEdit", Box(Colors.Transparent, border: 3, radius: 8, borderColor: Blue, shadow: 0));
        t.SetStylebox("read_only", "LineEdit", Box(new Color("eeeeee"), border: 2, radius: 8, shadow: 0, pad: 8));

        t.SetColor("default_color", "RichTextLabel", Ink);
        t.SetStylebox("normal", "RichTextLabel", new StyleBoxEmpty());

        t.SetStylebox("panel", "TabContainer", Box(Paper, border: 3, radius: 10, shadow: 0));
        t.SetStylebox("tab_selected", "TabContainer", Box(Yellow, border: 3, radius: 8, shadow: 0, pad: 10));
        t.SetStylebox("tab_unselected", "TabContainer", Box(Cream, border: 3, radius: 8, shadow: 0, pad: 10));
        t.SetStylebox("tab_hovered", "TabContainer", Box(Yellow.Lightened(0.3f), border: 3, radius: 8, shadow: 0, pad: 10));
        t.SetColor("font_selected_color", "TabContainer", Ink);
        t.SetColor("font_unselected_color", "TabContainer", Ink);
        t.SetColor("font_hovered_color", "TabContainer", Ink);

        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(Ink, 0.25f), Thickness = 2 });
        t.SetConstant("separation", "HSeparator", 10);

        var bar = Box(new Color("d8d2c2"), border: 3, radius: 8, shadow: 0, pad: 0);
        t.SetStylebox("background", "ProgressBar", bar);
        t.SetStylebox("fill", "ProgressBar", Box(Green, border: 0, radius: 6, shadow: 0, pad: 0));
        t.SetColor("font_color", "ProgressBar", Ink);

        t.SetColor("font_color", "CheckBox", Ink);
        t.SetColor("font_hover_color", "CheckBox", Ink);
        t.SetColor("font_pressed_color", "CheckBox", Ink);
        t.SetStylebox("normal", "CheckBox", new StyleBoxEmpty());
        t.SetStylebox("hover", "CheckBox", new StyleBoxEmpty());
        t.SetStylebox("pressed", "CheckBox", new StyleBoxEmpty());

        t.SetColor("font_color", "LinkButton", Blue);
        t.SetColor("font_hover_color", "LinkButton", Orange);

        t.SetStylebox("panel", "PopupPanel", Box(Paper, border: 3, radius: 10));
        t.SetStylebox("panel", "TooltipPanel", Box(Yellow, border: 2, radius: 6, shadow: 0, pad: 6));
        t.SetColor("font_color", "TooltipLabel", Ink);
        return t;
    }

    public static string Euro(decimal amount) => amount.ToString("#,##0.00 €", German);

    /// <summary>Panel mit Titel in der Bildschirmmitte (für Dialoge in der Garage).</summary>
    public static (PanelContainer Root, VBoxContainer Content) Window(string title, string? hint = "[Esc] schließen")
    {
        var root = new PanelContainer();
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.OffsetLeft = 60; root.OffsetTop = 50; root.OffsetRight = -60; root.OffsetBottom = -50;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        root.AddChild(box);

        var header = new HBoxContainer();
        var titleLabel = Title(title);
        titleLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(titleLabel);
        if (hint is not null) header.AddChild(KeyHint("Esc", "schließen"));
        box.AddChild(header);

        var content = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("separation", 8);
        box.AddChild(content);
        return (root, content);
    }

    /// <summary>Kleiner Dialog in der Mitte mit fester Breite.</summary>
    public static (PanelContainer Root, VBoxContainer Content) Dialog(string title, float width = 460, string? icon = null)
    {
        var root = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        root.SetAnchorsPreset(Control.LayoutPreset.Center);
        root.GrowHorizontal = Control.GrowDirection.Both;
        root.GrowVertical = Control.GrowDirection.Both;
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        root.AddChild(box);
        if (icon is null) box.AddChild(Title(title));
        else
        {
            var header = new HBoxContainer();
            header.AddThemeConstantOverride("separation", 10);
            header.AddChild(IconRect(icon, 36));
            header.AddChild(Title(title));
            box.AddChild(header);
        }
        return (root, box);
    }

    public static Label Title(string text, int size = 24)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    /// <summary>Maus-Kürzel in Hinweisen und ihr Icon (docs/UI-ICONS.md 2.2); alles andere ist eine Taste.</summary>
    private static readonly Dictionary<string, string> MouseIcons = new()
    {
        ["LMT"] = "input/mouse_left", ["RMT"] = "input/mouse_right_hold", ["RMT kurz"] = "input/mouse_right",
        ["MMT"] = "input/mouse_middle", ["Rad"] = "input/mouse_wheel", ["Doppelklick"] = "input/mouse_double",
        ["Ziehen"] = "input/mouse_drag", ["M4"] = "input/mouse_back", ["M5"] = "input/mouse_forward",
    };

    private const int KeySize = 32;

    public static bool IsMouseToken(string token) => MouseIcons.ContainsKey(token);

    /// <summary>
    /// Eingabe-Symbol: Maus-Icon für „RMT“, „Rad“ usw., sonst Tastenkappe (input/key, breit für Esc, Tab …) mit Beschriftung.
    /// „@aktion“ zeigt die belegte Taste oder den Maus-Weg der Aktion (<see cref="Controls.Token"/>).
    /// </summary>
    public static Control Key(string key)
    {
        if (key.StartsWith('@')) key = Controls.Token(key[1..]);
        if (MouseIcons.TryGetValue(key, out var mouse))
        {
            var icon = IconRect(mouse, KeySize);
            icon.TooltipText = key;
            return icon;
        }
        // Kappe als Hintergrund, Beschriftung auf der hellen Oberseite (key.svg: Oberseite y 11–47 von 64).
        // Icon(…, 16) ergibt eine 32-px-Textur, Ränder unten in Texturpixeln
        var wide = key.Length > 1;
        var cap = Icon(wide ? "input/key_wide" : "input/key", 16);
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        if (cap is null) panel.AddThemeStyleboxOverride("panel", Box(Paper, border: 3, radius: 6, shadow: 3, pad: 6));
        else
            panel.AddThemeStyleboxOverride("panel", new StyleBoxTexture
            {
                Texture = cap,
                TextureMarginLeft = 9, TextureMarginRight = 9,
                TextureMarginTop = wide ? 13 : 9, TextureMarginBottom = wide ? 13 : 11,
                ContentMarginLeft = 8, ContentMarginRight = 8,
                ContentMarginTop = wide ? 6 : 2, ContentMarginBottom = wide ? 9 : 9,
            });
        panel.CustomMinimumSize = new Vector2(KeySize, KeySize);
        var label = new Label { Text = key, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeColorOverride("font_color", Ink);
        panel.AddChild(label);
        return panel;
    }

    /// <summary>Taste plus Beschreibung nebeneinander.</summary>
    public static HBoxContainer KeyHint(string key, string text, Color? textColor = null)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(Key(key));
        var label = Label(text, textColor, wrap: false);
        label.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(label);
        return row;
    }

    public static Button Button(string text, System.Action onPressed, bool enabled = true, string? icon = null)
    {
        var button = new Button { Text = text, Disabled = !enabled, Icon = icon is null ? null : Icon(icon) };
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>Normale Icon-Größe in Knöpfen und Zeilen.</summary>
    public const int IconSize = 24;

    private static readonly Dictionary<(string, int), Texture2D?> IconCache = new();

    /// <summary>
    /// Icon aus docs/UI-ICONS.md (game/assets/ui/icons/&lt;name&gt;.svg), doppelt so groß gerastert wie angezeigt,
    /// damit es auch bei hochskalierter Oberfläche scharf bleibt. Fehlt die Datei, null (Knopf zeigt dann nur Text).
    /// </summary>
    // SVGs werden zur Laufzeit gelesen; ihre .import-Dateien (importer="keep", von make_icons.py) packen sie unverändert in den Export.
    public static Texture2D? Icon(string name, int size = IconSize)
    {
        if (IconCache.TryGetValue((name, size), out var cached)) return cached;
        var path = $"res://assets/ui/icons/{name}.svg";
        Texture2D? texture = null;
        var image = new Image();
        if (!Godot.FileAccess.FileExists(path)) GD.PushWarning($"Icon fehlt: {name}");
        else if (image.LoadSvgFromString(Godot.FileAccess.GetFileAsString(path), size * 2 / 64f) == Error.Ok) texture = ImageTexture.CreateFromImage(image);
        return IconCache[(name, size)] = texture;
    }

    /// <summary>Icon als Control in fester Größe.</summary>
    public static TextureRect IconRect(string name, int size = IconSize) => new()
    {
        Texture = Icon(name, size),
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private static readonly Dictionary<string, Texture2D?> PhotoCache = new();

    /// <summary>
    /// Teile-Foto (tools/blender/thumbs.py): Katalogfoto, oder mit <paramref name="used"/> das Kleinanzeigen-Foto
    /// aus Keller, Dachboden oder vom Teppich. Fertige Server ohne eigenes Foto zeigen die Blechkiste. Fehlt das Foto, null.
    /// </summary>
    // WebPs werden wie die Icons zur Laufzeit gelesen (importer="keep"), damit sie ohne Godot-Import ins Spiel kommen.
    public static Texture2D? Photo(string name, string? used = null)
    {
        var path = used is null ? $"res://assets/ui/parts/{name}.webp" : $"res://assets/ui/parts/used/{name}_{used}.webp";
        if (PhotoCache.TryGetValue(path, out var cached)) return cached;
        Texture2D? texture = null;
        var image = new Image();
        if (Godot.FileAccess.FileExists(path) && image.LoadWebpFromBuffer(Godot.FileAccess.GetFileAsBytes(path)) == Error.Ok)
            texture = ImageTexture.CreateFromImage(image);
        else if (name.StartsWith("server_") && name != "server_blechkiste_2000")
            texture = Photo("server_blechkiste_2000", used);
        return PhotoCache[path] = texture;
    }

    /// <summary>Teile-Foto in fester Größe (4:3), mit dünnem Rahmen; Platzhalter-Fläche, falls das Foto fehlt.</summary>
    public static Control PhotoRect(string name, float width, string? used = null)
    {
        var size = new Vector2(width, width * 0.75f);
        var frame = new PanelContainer { CustomMinimumSize = size, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("dfe4ea"), BorderColor = new Color("9aa3ad"), BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1 });
        frame.AddChild(new TextureRect
        {
            Texture = Photo(name, used),
            CustomMinimumSize = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        return frame;
    }

    /// <summary>Icon plus Text nebeneinander.</summary>
    public static HBoxContainer IconLabel(string icon, string text, Color? color = null, int size = IconSize)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(IconRect(icon, size));
        var label = Label(text, color, wrap: false);
        label.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(label);
        return row;
    }

    /// <summary>Text. <paramref name="wrap"/> nur in senkrechten Listen nutzen; in Zeilen (HBox) bricht er sonst jeden Buchstaben um.</summary>
    public static Label Label(string text, Color? color = null, bool wrap = true)
    {
        var label = new Label { Text = text, AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        if (color is { } c) label.AddThemeColorOverride("font_color", c);
        return label;
    }

    public static ScrollContainer Scroll(Control child)
    {
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        child.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(child);
        return scroll;
    }

    public static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Farbiges Kärtchen (z. B. für Kacheln und Inserate).</summary>
    public static PanelContainer Card(Color bg, Control content, int border = 3)
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", Box(bg, border: border, radius: 10, shadow: 3, pad: 10));
        card.AddChild(content);
        return card;
    }

    /// <summary>Waagerechter Balken 0–1, z. B. Zustand.</summary>
    public static ProgressBar Bar(double value, Color fill, float width = 120)
    {
        var bar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = value, ShowPercentage = false, CustomMinimumSize = new Vector2(width, 14) };
        bar.AddThemeStyleboxOverride("fill", Box(fill, border: 0, radius: 6, shadow: 0, pad: 0));
        return bar;
    }
}
