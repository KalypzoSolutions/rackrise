using Godot;

namespace RackRise.Client.Desktop;

/// <summary>
/// Ein Fenster auf dem Garagix-Desktop (docs/features/admin-desktop/design.md, Regeln 2 und 7): Titelleiste mit Symbol,
/// verschieben, Größe an allen Kanten und Ecken ändern, minimieren, maximieren/wiederherstellen, schließen,
/// an den Rand ziehen (halb, Viertel, oben = maximiert) mit Vorschau, herauslösen (Regel 3).
/// </summary>
public partial class DesktopWindow : Control
{
    public static readonly Vector2 MinSize = new(320, 200);
    public const float TitleHeight = 36;
    private const float Grip = 7;
    private const float SnapEdge = 6;

    /// <summary>Andock-Ziele wie beim gewohnten Desktop.</summary>
    public enum Zone { None, Left, Right, Top, TopLeft, TopRight, BottomLeft, BottomRight }

    private static readonly Color ActiveTitle = new("e9dfc6");
    private static readonly Color InactiveTitle = new("f7f4ea");

    private readonly Control _content;
    private Label _titleLabel = null!;
    private PanelContainer _titleBar = null!;
    private Button _maxButton = null!;
    private PanelContainer _frame = null!;
    private Panel? _snapPreview;
    private bool _dragging;
    private bool _active = true;
    private int _resizing; // Bits: 1 rechts, 2 unten, 4 links, 8 oben
    private Vector2 _dragOffset;
    private Rect2 _restoreRect;
    private bool _snapped;
    private Zone _pendingZone;
    private Window? _native;

    public DesktopWindow(string id, string title, string icon, Control content)
    {
        Id = id;
        TitleText = title;
        Icon = icon;
        _content = content;
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <summary>Kennung für desktop.json (z. B. "konsole-1").</summary>
    public string Id { get; }
    public string TitleText { get; private set; }
    /// <summary>Icon-Name aus docs/UI-ICONS.md, z. B. "app/console".</summary>
    public string Icon { get; }
    public Control Content => _content;
    public bool Maximized { get; private set; }
    public bool Minimized => !Visible && !PoppedOut;
    public bool PoppedOut => _native is not null;
    public Window? Native => _native;
    /// <summary>Größe vor dem Maximieren/Andocken; steht in desktop.json, damit „Wiederherstellen“ nach dem Neustart wirkt.</summary>
    public Rect2 RestoreRect { get => _restoreRect; set => _restoreRect = value; }
    /// <summary>Halb/Viertel angedockt (Herausziehen holt <see cref="RestoreRect"/> zurück).</summary>
    public bool Snapped { get => _snapped; set => _snapped = value; }
    /// <summary>Letztes Vorschaubild für die Taskleiste (Regel 7); bleibt für minimierte Fenster erhalten.</summary>
    public ImageTexture? Snapshot { get; private set; }

    public event Action<DesktopWindow>? Closed;
    public event Action<DesktopWindow>? Focused;
    public event Action<DesktopWindow>? Changed;
    /// <summary>Rechtsklick auf die Titelleiste: Fenstermenü an dieser Stelle (in Desktop-Koordinaten).</summary>
    public event Action<DesktopWindow, Vector2>? MenuRequested;

    public override void _Ready()
    {
        _frame = new PanelContainer();
        _frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _frame.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 3, radius: 10, shadow: 6, pad: 0));
        _frame.MouseFilter = MouseFilterEnum.Pass;
        AddChild(_frame);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 0);
        _frame.AddChild(column);

        _titleBar = new PanelContainer { CustomMinimumSize = new Vector2(0, TitleHeight) };
        _titleBar.GuiInput += OnTitleInput;
        column.AddChild(_titleBar);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 0);
        _titleBar.AddChild(row);
        var icon = Ui.IconRect(Icon, 20);
        icon.CustomMinimumSize = new Vector2(36, 20);
        row.AddChild(icon);
        _titleLabel = new Label { Text = TitleText, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(_titleLabel);
        row.AddChild(CaptionButton("os/popout", "Herauslösen: als eigenes Fenster auf einen echten Bildschirm", PopOut));
        row.AddChild(CaptionButton("os/minimize", "Minimieren", Minimize));
        _maxButton = CaptionButton("os/maximize", "Maximieren", ToggleMaximize);
        row.AddChild(_maxButton);
        row.AddChild(CaptionButton("os/close", "Schließen", Close, closeButton: true));

        var margin = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var side in new[] { "left", "right", "bottom" }) margin.AddThemeConstantOverride($"margin_{side}", 8);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddChild(_content);
        _content.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(margin);

        SetActive(_active);
        // Kurze Squash-Animation beim Öffnen (Regel 7)
        PivotOffset = Size / 2;
        Scale = new Vector2(0.94f, 0.9f);
        Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "scale", Vector2.One, 0.16);
        tween.TweenProperty(this, "modulate:a", 1f, 0.1);
    }

    private static Button CaptionButton(string icon, string tooltip, Action action, bool closeButton = false)
    {
        var b = new Button
        {
            Icon = Ui.Icon(icon, 16), IconAlignment = HorizontalAlignment.Center, TooltipText = tooltip,
            CustomMinimumSize = new Vector2(44, TitleHeight - 4), FocusMode = FocusModeEnum.None,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        b.AddThemeConstantOverride("icon_max_width", 16);
        if (b.Icon is null) b.Text = tooltip.Split(' ', ':')[0]; // Icon fehlt: lieber Wort als leerer Knopf
        b.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        b.AddThemeStyleboxOverride("hover", Ui.Box(closeButton ? Ui.Red : new Color(Ui.Ink, 0.12f), border: 0, radius: 6, shadow: 0, pad: 4));
        b.AddThemeStyleboxOverride("pressed", Ui.Box(closeButton ? Ui.Red.Darkened(0.2f) : new Color(Ui.Ink, 0.22f), border: 0, radius: 6, shadow: 0, pad: 4));
        b.Pressed += action;
        return b;
    }

    public void SetTitle(string title)
    {
        TitleText = title;
        if (_titleLabel is not null) _titleLabel.Text = title;
        if (_native is not null) _native.Title = title;
    }

    /// <summary>Aktives Fenster: Titelleiste kräftiger, Schrift dunkel; inaktive blass (wie gewohnt).</summary>
    public void SetActive(bool active)
    {
        _active = active;
        if (_titleBar is null) return;
        var style = Ui.Box(active ? ActiveTitle : InactiveTitle, border: 0, radius: 8, shadow: 0, pad: 2);
        style.CornerRadiusBottomLeft = 0;
        style.CornerRadiusBottomRight = 0;
        _titleBar.AddThemeStyleboxOverride("panel", style);
        _titleLabel.AddThemeColorOverride("font_color", active ? Ui.Ink : new Color(Ui.Ink, 0.5f));
        _frame.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 3, radius: 10, shadow: active ? 8 : 3, pad: 0,
            borderColor: active ? Ui.Ink : new Color(Ui.Ink, 0.55f)));
    }

    // ---------- Maus: Größe ändern an allen Kanten, Ziehen an der Titelleiste ----------

    public override void _GuiInput(InputEvent e) => Pointer(e, Vector2.Zero);

    private void OnTitleInput(InputEvent e)
    {
        var offset = _titleBar.Position + _frame.Position; // Titelleiste → Fensterkoordinaten
        if (_resizing == 0 && e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press
            && EdgeAt(press.Position + offset) == 0)
        {
            if (press.DoubleClick)
            {
                ToggleMaximize();
                return;
            }
            Focused?.Invoke(this);
            _dragging = true;
            _dragOffset = press.Position + offset;
            return;
        }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } right)
        {
            Focused?.Invoke(this);
            MenuRequested?.Invoke(this, Position + right.Position + offset);
            return;
        }
        if (_dragging)
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) EndDrag();
            else if (e is InputEventMouseMotion) Drag();
            return;
        }
        Pointer(e, offset);
    }

    private void Pointer(InputEvent e, Vector2 offset)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb)
        {
            if (mb.Pressed)
            {
                Focused?.Invoke(this);
                var edge = EdgeAt(mb.Position + offset);
                if (edge != 0 && !Maximized)
                {
                    _resizing = edge;
                    _snapped = false;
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
            if (_resizing != 0) Resize();
            else
            {
                var shape = Maximized ? CursorShape.Arrow : EdgeAt(mm.Position + offset) switch
                {
                    3 or 12 => CursorShape.Fdiagsize,
                    6 or 9 => CursorShape.Bdiagsize,
                    1 or 4 => CursorShape.Hsize,
                    2 or 8 => CursorShape.Vsize,
                    _ => CursorShape.Arrow,
                };
                MouseDefaultCursorShape = shape;
                _titleBar.MouseDefaultCursorShape = shape;
            }
        }
    }

    private int EdgeAt(Vector2 p)
    {
        if (PoppedOut) return 0;
        var edge = 0;
        if (p.X >= Size.X - Grip) edge |= 1;
        if (p.Y >= Size.Y - Grip) edge |= 2;
        if (p.X <= Grip) edge |= 4;
        if (p.Y <= Grip * 0.7f) edge |= 8;
        return edge;
    }

    private void Resize()
    {
        var mouse = GetParentControl().GetLocalMousePosition();
        var rect = new Rect2(Position, Size);
        float left = rect.Position.X, top = rect.Position.Y, right = rect.End.X, bottom = rect.End.Y;
        if ((_resizing & 1) != 0) right = Mathf.Max(mouse.X, left + MinSize.X);
        if ((_resizing & 2) != 0) bottom = Mathf.Max(mouse.Y, top + MinSize.Y);
        if ((_resizing & 4) != 0) left = Mathf.Min(mouse.X, right - MinSize.X);
        if ((_resizing & 8) != 0) top = Mathf.Clamp(mouse.Y, 0, bottom - MinSize.Y);
        Position = new Vector2(left, top);
        Size = new Vector2(right - left, bottom - top);
    }

    private void Drag()
    {
        var parent = GetParentControl();
        var mouse = parent.GetLocalMousePosition();
        if (Maximized || _snapped)
        {
            // Aus Maximierung/Andocken herausziehen: alte Größe, Maus bleibt anteilig auf der Titelleiste
            var ratio = _dragOffset.X / Mathf.Max(Size.X, 1);
            Maximized = false;
            _snapped = false;
            Size = _restoreRect.Size;
            _dragOffset = new Vector2(Size.X * ratio, TitleHeight / 2);
            UpdateMaxButton();
        }
        Position = (mouse - _dragOffset).Clamp(new Vector2(-Size.X + 80, 0), parent.Size - new Vector2(80, TitleHeight));
        ShowSnapPreview(ZoneAt(mouse, parent.Size));
    }

    private void EndDrag()
    {
        _dragging = false;
        var zone = _pendingZone;
        ShowSnapPreview(Zone.None);
        if (zone != Zone.None) SnapTo(zone);
        else Changed?.Invoke(this);
    }

    private static Zone ZoneAt(Vector2 m, Vector2 area)
    {
        bool left = m.X <= SnapEdge, right = m.X >= area.X - SnapEdge, top = m.Y <= SnapEdge, bottom = m.Y >= area.Y - SnapEdge;
        var corner = 80f; // nahe einer Ecke: Viertel
        if (left && m.Y < corner || top && m.X < corner) return Zone.TopLeft;
        if (right && m.Y < corner || top && m.X > area.X - corner) return Zone.TopRight;
        if (left && m.Y > area.Y - corner || bottom && m.X < corner) return Zone.BottomLeft;
        if (right && m.Y > area.Y - corner || bottom && m.X > area.X - corner) return Zone.BottomRight;
        if (left) return Zone.Left;
        if (right) return Zone.Right;
        return top ? Zone.Top : Zone.None;
    }

    private Rect2 ZoneRect(Zone zone)
    {
        var a = GetParentControl().Size;
        var (w, h) = (a.X / 2, a.Y / 2);
        return zone switch
        {
            Zone.Left => new Rect2(0, 0, w, a.Y),
            Zone.Right => new Rect2(w, 0, w, a.Y),
            Zone.TopLeft => new Rect2(0, 0, w, h),
            Zone.TopRight => new Rect2(w, 0, w, h),
            Zone.BottomLeft => new Rect2(0, h, w, h),
            Zone.BottomRight => new Rect2(w, h, w, h),
            _ => new Rect2(Vector2.Zero, a),
        };
    }

    private void ShowSnapPreview(Zone zone)
    {
        _pendingZone = zone;
        if (zone == Zone.None)
        {
            _snapPreview?.QueueFree();
            _snapPreview = null;
            return;
        }
        if (_snapPreview is null)
        {
            _snapPreview = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            _snapPreview.AddThemeStyleboxOverride("panel", Ui.Box(new Color(Ui.Blue, 0.25f), border: 3, radius: 12, borderColor: new Color(Ui.Blue, 0.8f), shadow: 0));
            GetParent().AddChild(_snapPreview);
            GetParent().MoveChild(_snapPreview, GetIndex());
        }
        var r = ZoneRect(zone).Grow(-6);
        _snapPreview.Position = r.Position;
        _snapPreview.Size = r.Size;
    }

    /// <summary>Andocken (Maus am Rand oder Super+Pfeil). Top = maximieren.</summary>
    public void SnapTo(Zone zone)
    {
        if (PoppedOut || zone == Zone.None) return;
        if (zone == Zone.Top)
        {
            if (!Maximized) ToggleMaximize();
            return;
        }
        if (!Maximized && !_snapped) _restoreRect = new Rect2(Position, Size);
        Maximized = false;
        _snapped = true;
        var r = ZoneRect(zone);
        Position = r.Position;
        Size = r.Size;
        UpdateMaxButton();
        Changed?.Invoke(this);
    }

    /// <summary>Super+Pfeil runter: angedockt/maximiert → zurück, sonst minimieren.</summary>
    public void SnapDown()
    {
        if (Maximized) ToggleMaximize();
        else if (_snapped)
        {
            _snapped = false;
            Position = _restoreRect.Position;
            Size = _restoreRect.Size;
            Changed?.Invoke(this);
        }
        else Minimize();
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
            if (!_snapped) _restoreRect = new Rect2(Position, Size);
            _snapped = false;
            Maximized = true;
            Position = Vector2.Zero;
            Size = parent.Size;
        }
        UpdateMaxButton();
        Changed?.Invoke(this);
    }

    /// <summary>Maximiert: an neue Desktopgröße anpassen (UI-Skalierung, Fenstergröße).</summary>
    public void FitToArea()
    {
        var area = GetParentControl().Size;
        if (area.X < 400 || area.Y < 300) return; // Layout noch nicht fertig (Laden, Umhängen)
        if (Maximized) Size = area;
        else Position = Position.Clamp(Vector2.Zero, (area - new Vector2(120, TitleHeight)).Max(Vector2.Zero));
    }

    private void UpdateMaxButton()
    {
        if (_maxButton is null) return;
        _maxButton.Icon = Ui.Icon(Maximized ? "os/restore" : "os/maximize", 16);
        _maxButton.TooltipText = Maximized ? "Verkleinern" : "Maximieren";
    }

    public void Minimize()
    {
        if (PoppedOut) return;
        TakeSnapshot();
        Visible = false;
        Changed?.Invoke(this);
    }

    /// <summary>
    /// Vorschaubild aus dem zuletzt gezeichneten Bild des Viewports schneiden (SubViewport oder Spielfenster, je nachdem wo der
    /// Desktop gerade hängt). Ist das Fenster verdeckt (anderes Fenster oder <paramref name="alsoCovering"/>), bleibt das alte Bild.
    /// </summary>
    public void TakeSnapshot(Rect2 alsoCovering = default)
    {
        if (!IsInsideTree() || !PoppedOut && !Visible) return;
        var rect = GetGlobalRect();
        if (!PoppedOut && (alsoCovering.Intersects(rect)
            || GetParent().GetChildren().Skip(GetIndex() + 1).Any(n => n is Control { Visible: true } c && c.GetGlobalRect().Intersects(rect))))
            return;
        Viewport viewport = PoppedOut ? _native! : GetViewport();
        var image = viewport.GetTexture()?.GetImage();
        if (image is null || image.IsEmpty()) return;
        if (!PoppedOut)
        {
            var px = (viewport.GetFinalTransform() * GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, Size))
                .Intersection(new Rect2(Vector2.Zero, image.GetSize()));
            if (px.Size.X < 16 || px.Size.Y < 16) return;
            image = image.GetRegion(new Rect2I((Vector2I)px.Position, (Vector2I)px.Size));
        }
        if (image.GetWidth() > 480) image.Resize(480, Math.Max(1, image.GetHeight() * 480 / image.GetWidth()), Image.Interpolation.Bilinear);
        Snapshot = ImageTexture.CreateFromImage(image);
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
        _snapPreview?.QueueFree();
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
