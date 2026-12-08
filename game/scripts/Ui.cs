using System.Globalization;
using Godot;

namespace RackRise.Client;

/// <summary>Kleine Helfer, um Oberflächen per Code zu bauen (CLAUDE.md: Szenen per Code).</summary>
public static class Ui
{
    public static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    public static readonly Font Mono = new SystemFont { FontNames = ["Consolas", "Cascadia Mono", "DejaVu Sans Mono", "monospace"] };

    public static string Euro(decimal amount) => amount.ToString("#,##0.00 €", German);

    /// <summary>Großes Fenster in der Bildschirmmitte mit Titel, Schließen-Hinweis und Inhaltsbereich.</summary>
    public static (PanelContainer Root, VBoxContainer Content) Window(string title)
    {
        var root = new PanelContainer();
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.OffsetLeft = 60; root.OffsetTop = 50; root.OffsetRight = -60; root.OffsetBottom = -50;

        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride($"margin_{side}", 14);
        root.AddChild(margin);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        margin.AddChild(box);

        var header = new HBoxContainer();
        var titleLabel = new Label { Text = title, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        titleLabel.AddThemeFontSizeOverride("font_size", 22);
        header.AddChild(titleLabel);
        header.AddChild(new Label { Text = "[Esc] schließen", Modulate = new Color(1, 1, 1, 0.6f) });
        box.AddChild(header);

        var content = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("separation", 8);
        box.AddChild(content);
        return (root, content);
    }

    public static Button Button(string text, System.Action onPressed, bool enabled = true)
    {
        var button = new Button { Text = text, Disabled = !enabled };
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>Text. <paramref name="wrap"/> nur in senkrechten Listen nutzen; in Zeilen (HBox) bricht er sonst jeden Buchstaben um.</summary>
    public static Label Label(string text, Color? color = null, bool wrap = true)
    {
        var label = new Label { Text = text, AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        if (color is { } c) label.Modulate = c;
        return label;
    }

    public static ScrollContainer Scroll(Control child)
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        child.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(child);
        return scroll;
    }

    public static void Clear(Node node)
    {
        foreach (var child in node.GetChildren()) child.QueueFree();
    }

    public static readonly Color Good = new(0.55f, 0.9f, 0.55f);
    public static readonly Color Bad = new(1f, 0.55f, 0.5f);
    public static readonly Color Muted = new(1, 1, 1, 0.65f);
}
