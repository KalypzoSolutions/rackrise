using Godot;

namespace RackRise.Client;

/// <summary>
/// Kreismenü (D-024, docs/features/controls/design.md Regel 3): kurzer Rechtsklick zeigt alle Aktionen am Objekt rund um die Bildmitte.
/// Klick wählt, Rechtsklick, Esc, Daumentaste oder Klick daneben schließt.
/// </summary>
public partial class RadialMenu(string title, IReadOnlyList<RadialMenu.Item> items, Action closed) : Control
{
    public sealed record Item(string Text, string Icon, Action Run, bool Enabled = true);

    private const float Radius = 150;
    private bool _closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        MouseFilter = MouseFilterEnum.Stop;
        var center = GetViewportRect().Size / 2;
        var name = Ui.Label(title, Ui.Ink, wrap: false);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        var card = Ui.Card(Ui.Paper, name);
        AddChild(card);
        Place(card, center);
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var angle = -Mathf.Pi / 2 + i * Mathf.Tau / items.Count;
            var button = Ui.Button(item.Text, () => Choose(item), item.Enabled, item.Icon);
            button.AddThemeFontSizeOverride("font_size", 18);
            AddChild(button);
            Place(button, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius * (items.Count > 6 ? 1.25f : 1f));
        }
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Input.WarpMouse(center);
    }

    private static void Place(Control c, Vector2 at) =>
        Callable.From(() => c.Position = at - c.Size / 2).CallDeferred(); // erst nach dem Layout ist die Größe bekannt

    public override void _Draw()
    {
        var center = GetViewportRect().Size / 2;
        DrawCircle(center, Radius * 1.5f, new Color(Ui.Ink, 0.35f));
        DrawArc(center, Radius * 1.5f, 0, Mathf.Tau, 96, new Color(Ui.Paper, 0.6f), 4, true);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true }) Close(); // Klick daneben
        AcceptEvent();
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right or MouseButton.Xbutton1 }
            || e is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Choose(Item item)
    {
        Close();
        item.Run();
    }

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        QueueFree();
        closed();
    }
}
