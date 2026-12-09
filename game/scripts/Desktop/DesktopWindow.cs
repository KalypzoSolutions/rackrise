using Godot;

namespace RackRise.Client.Desktop;

/// <summary>
/// Ein Fenster auf dem Garagix-Desktop (docs/features/admin-desktop/design.md, Regel 2): Titelleiste mit Symbol,
/// verschieben, Größe ändern, minimieren, maximieren, schließen, an den Rand ziehen (halb/halb), herauslösen (Regel 3).
/// </summary>
public partial class DesktopWindow : Control
{
    public static readonly Vector2 MinSize = new(320, 200);
    private const float TitleHeight = 34;
    private const float Grip = 8;

    private readonly Control _content;
    private Label _titleLabel = null!;
    private Button _popButton = null!;
    private PanelContainer _frame = null!;
    private bool _dragging;
    private int _resizing; // Bits: 1 rechts, 2 unten, 4 links
    private Vector2 _dragOffset;
    private Rect2 _restoreRect;
    private Window? _native;

    public DesktopWindow(string id, string title, string icon, Control content)
    {
        Id = id;
        TitleText = title;
        Icon = icon;
        _content = content;
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <summary>Kennung für desktop.json (z. B. "console-1").</summary>
    public string Id { get; }
    public string TitleText { get; private set; }
    /// <summary>Icon-Name aus docs/UI-ICONS.md, z. B. "app/console".</summary>
    public string Icon { get; }
    public Control Content => _content;
    public bool Maximized { get; private set; }
    public bool Minimized => !Visible && !PoppedOut;
    public bool PoppedOut => _native is not null;
    public Window? Native => _native;

    public event Action<DesktopWindow>? Closed;
    public event Action<DesktopWindow>? Focused;
    public event Action<DesktopWindow>? Changed;

    public override void _Ready()
    {
        _frame = new PanelContainer();
        _frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _frame.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 4, radius: 12, shadow: 6, pad: 0));
        _frame.MouseFilter = MouseFilterEnum.Pass;
        AddChild(_frame);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 0);
        _frame.AddChild(column);

        var titleBar = new PanelContainer { CustomMinimumSize = new Vector2(0, TitleHeight) };
        var titleStyle = Ui.Box(Ui.Blue, border: 0, radius: 9, shadow: 0, pad: 6);
        titleStyle.CornerRadiusBottomLeft = 0;
        titleStyle.CornerRadiusBottomRight = 0;
        titleBar.AddThemeStyleboxOverride("panel", titleStyle);
        titleBar.GuiInput += OnTitleInput;
        column.AddChild(titleBar);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        titleBar.AddChild(row);
        row.AddChild(Ui.IconRect(Icon, 20));
        _titleLabel = new Label { Text = TitleText, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, MouseFilter = MouseFilterEnum.Pass };
        _titleLabel.AddThemeColorOverride("font_color", Ui.Paper);
        row.AddChild(_titleLabel);
        _popButton = SmallButton("os/popout", "Herauslösen: als eigenes Fenster auf einen echten Bildschirm", PopOut);
        row.AddChild(_popButton);
        row.AddChild(SmallButton("os/minimize", "Minimieren", Minimize));
        row.AddChild(SmallButton("os/maximize", "Maximieren", ToggleMaximize));
        row.AddChild(SmallButton("os/close", "Schließen", Close));

        var margin = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var side in new[] { "left", "right", "bottom" }) margin.AddThemeConstantOverride($"margin_{side}", 8);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddChild(_content);
        _content.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(margin);
    }

    private static Button SmallButton(string icon, string tooltip, Action action)
    {
        var b = new Button { Icon = Ui.Icon(icon, 16), IconAlignment = HorizontalAlignment.Center, TooltipText = tooltip, CustomMinimumSize = new Vector2(28, 24), FocusMode = FocusModeEnum.None };
        b.AddThemeConstantOverride("icon_max_width", 16);
        if (b.Icon is null) b.Text = tooltip.Split(' ', ':')[0]; // Icon fehlt: lieber Wort als leerer Knopf
        b.AddThemeStyleboxOverride("normal", Ui.Box(Ui.Paper, border: 2, radius: 6, shadow: 0, pad: 4));
        b.AddThemeStyleboxOverride("hover", Ui.Box(Ui.Yellow, border: 2, radius: 6, shadow: 0, pad: 4));
        b.AddThemeStyleboxOverride("pressed", Ui.Box(Ui.Orange, border: 2, radius: 6, shadow: 0, pad: 4));
        b.Pressed += action;
        return b;
    }

    public void SetTitle(string title)
    {
        TitleText = title;
        if (_titleLabel is not null) _titleLabel.Text = title;
        if (_native is not null) _native.Title = title;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb)
        {
            if (mb.Pressed)
            {
                Focused?.Invoke(this);
                var edge = EdgeAt(mb.Position);
                if (edge != 0 && !Maximized)
                {
                    _resizing = edge;
                    AcceptEvent();
                }
            }
            else if (_resizing != 0)
            {
                _resizing = 0;
                Changed?.Invoke(this);
            }
        }
        else if (e is InputEventMouseMotion mm)
        {
            if (_resizing != 0) Resize(mm.Relative);
            else MouseDefaultCursorShape = EdgeAt(mm.Position) switch
            {
                3 => CursorShape.Fdiagsize,
                1 or 4 => CursorShape.Hsize,
                2 => CursorShape.Vsize,
                6 => CursorShape.Bdiagsize,
                _ => CursorShape.Arrow,
            };
        }
    }

    private int EdgeAt(Vector2 p)
    {
        var edge = 0;
        if (p.X >= Size.X - Grip) edge |= 1;
        if (p.Y >= Size.Y - Grip) edge |= 2;
        if (p.X <= Grip && p.Y > TitleHeight) edge |= 4;
        return edge;
    }

    private void Resize(Vector2 delta)
    {
        var rect = new Rect2(Position, Size);
        if ((_resizing & 1) != 0) rect.Size = rect.Size with { X = Mathf.Max(MinSize.X, rect.Size.X + delta.X) };
        if ((_resizing & 2) != 0) rect.Size = rect.Size with { Y = Mathf.Max(MinSize.Y, rect.Size.Y + delta.Y) };
        if ((_resizing & 4) != 0)
        {
            var w = Mathf.Max(MinSize.X, rect.Size.X - delta.X);
            rect.Position = rect.Position with { X = rect.End.X - w };
            rect.Size = rect.Size with { X = w };
        }
        Position = rect.Position;
        Size = rect.Size;
    }

    private void OnTitleInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb)
        {
            if (mb.DoubleClick && mb.Pressed)
            {
                ToggleMaximize();
                return;
            }
            Focused?.Invoke(this);
            _dragging = mb.Pressed;
            _dragOffset = mb.Position;
            if (!mb.Pressed) Snap(GetParentControl().GetLocalMousePosition());
        }
        else if (e is InputEventMouseMotion && _dragging)
        {
            var parent = GetParentControl();
            var mouse = parent.GetLocalMousePosition();
            if (Maximized)
            {
                // Aus der Maximierung herausziehen
                Maximized = false;
                Size = _restoreRect.Size;
                _dragOffset = new Vector2(Size.X / 2, TitleHeight / 2);
            }
            Position = (mouse - _dragOffset).Clamp(new Vector2(-Size.X + 80, 0), parent.Size - new Vector2(80, TitleHeight));
        }
    }

    /// <summary>Fenster an den Rand ziehen: links/rechts halb, oben maximiert (Regel 0).</summary>
    private void Snap(Vector2 mouse)
    {
        var area = GetParentControl().Size;
        if (mouse.X <= 4) SetRect(new Rect2(0, 0, area.X / 2, area.Y));
        else if (mouse.X >= area.X - 4) SetRect(new Rect2(area.X / 2, 0, area.X / 2, area.Y));
        else if (mouse.Y <= 2) ToggleMaximize();
        Changed?.Invoke(this);
    }

    private void SetRect(Rect2 rect)
    {
        _restoreRect = new Rect2(Position, Size);
        Position = rect.Position;
        Size = rect.Size;
        Maximized = false;
    }

    public void ToggleMaximize()
    {
        if (PoppedOut) return;
        var parent = GetParentControl();
        if (Maximized)
        {
            Maximized = false;
            Position = _restoreRect.Position;
            Size = _restoreRect.Size;
        }
        else
        {
            _restoreRect = new Rect2(Position, Size);
            Maximized = true;
            Position = Vector2.Zero;
            Size = parent.Size;
        }
        Changed?.Invoke(this);
    }

    public void Minimize()
    {
        if (PoppedOut) return;
        Visible = false;
        Changed?.Invoke(this);
    }

    public void Restore()
    {
        if (PoppedOut)
        {
            _native!.GrabFocus();
            return;
        }
        Visible = true;
        Focused?.Invoke(this);
    }

    public void Close()
    {
        if (_native is not null) PopIn();
        Closed?.Invoke(this);
        QueueFree();
    }

    /// <summary>Herauslösen: Inhalt wandert in ein echtes Betriebssystem-Fenster (Regel 3).</summary>
    public void PopOut() => PopOut(null, null);

    public void PopOut(Vector2I? position, Vector2I? size, int screen = -1)
    {
        if (_native is not null) return;
        var root = GetTree().Root;
        root.GuiEmbedSubwindows = false;
        _native = new Window
        {
            Title = TitleText,
            Size = size ?? new Vector2I((int)Mathf.Max(Size.X, 480), (int)Mathf.Max(Size.Y, 320)),
            MinSize = (Vector2I)MinSize,
            Theme = Ui.Theme,
            Transient = false,
            Exclusive = false,
            Unresizable = false,
            WrapControls = false,
        };
        var screens = DisplayServer.GetScreenCount();
        if (screen >= screens) screen = -1; // Bildschirm fehlt: Hauptbildschirm (Regel 5)
        _native.CurrentScreen = screen >= 0 ? screen : DisplayServer.WindowGetCurrentScreen();
        if (position is { } p && screen >= 0) _native.Position = p;
        else _native.InitialPosition = Window.WindowInitialPosition.CenterScreenWithMouseFocus;

        var bg = new PanelContainer();
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        bg.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 0, radius: 0, shadow: 0, pad: 8));
        var column = new VBoxContainer();
        bg.AddChild(column);
        var bar = new HBoxContainer();
        bar.AddChild(Ui.IconLabel(Icon, $"{TitleText} · herausgelöst", Ui.Muted));
        bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        bar.AddChild(Ui.Button("Zurückholen", PopIn));
        column.AddChild(bar);
        _content.GetParent().RemoveChild(_content);
        column.AddChild(_content);
        _native.AddChild(bg);
        _native.CloseRequested += PopIn;
        root.AddChild(_native);
        _native.Show();
        Visible = false;
        Changed?.Invoke(this);
    }

    /// <summary>Zurückholen in den Desktop.</summary>
    public void PopIn()
    {
        if (_native is null) return;
        var margin = _frame.GetChild(0).GetChild(1);
        _content.GetParent().RemoveChild(_content);
        margin.AddChild(_content);
        var native = _native;
        _native = null;
        native.QueueFree();
        Visible = true;
        Focused?.Invoke(this);
        Changed?.Invoke(this);
    }
}
