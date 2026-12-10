using System.Text.Json;
using Godot;
using FileAccess = Godot.FileAccess;

namespace RackRise.Client.Desktop;

/// <summary>
/// „Garagix Desktop“ am Admin-PC (docs/features/admin-desktop/design.md, D-013, D-021): verhält sich wie ein gewohnter PC.
/// Hochfahren, Anmelden, Symbolraster, Taskleiste mit Startknopf, Suche, angehefteten und laufenden Apps, Infobereich,
/// Startmenü mit Suche, Kontextmenüs, Fenster, Benachrichtigungen mit Aktionen, Alt+Tab, Super-Taste, Esc halten zum Aufstehen.
/// Der Desktop lebt die ganze Zeit (auch wenn man aufsteht), damit herausgelöste Fenster offen und aktuell bleiben (Regel 4).
/// </summary>
public partial class GaragixDesktop : Control
{
    public const int MaxConsoles = 4;
    public const int MaxEditors = 4;
    public const float TaskbarHeight = 52;
    private const double BootSeconds = 5;
    private const double StandUpHoldSeconds = 0.5;
    private const string StatePath = "user://desktop.json";
    public static readonly int[] UiScales = [100, 125, 150];

    /// <summary>Alle Apps: Kennung, Name, Icon. Reihenfolge = Startmenü.</summary>
    public static readonly (string Id, string Name, string Icon)[] Apps =
    [
        ("uebersicht", "Übersicht", "app/overview"),
        ("dateien", "Dateien", "app/files"),
        ("konsole", "Konsole", "app/console"),
        ("serverliste", "Serverliste", "app/server_list"),
        ("auftraege", "Aufträge", "app/contracts"),
        ("wachhund", "Wachhund", "app/watchdog"),
        ("briefkasten", "Briefkasten", "app/mail"),
        ("quassel", "Quassel", "app/chat"),
        ("surfbrett", "Surfbrett", "app/browser"),
        ("einkaufen", "Einkaufen", "app/shop"),
        ("editor", "Editor", "app/editor"),
        ("rechner", "Rechner", "app/calculator"),
        ("taskmanager", "Task-Manager", "app/task_manager"),
        ("einstellungen", "Einstellungen", "app/settings"),
        ("papierkorb", "Papierkorb", "app/trash"),
    ];

    /// <summary>Symbole auf dem Desktop, gruppiert (Regel 7): System · Arbeit · Kontakt · Internet.</summary>
    private static readonly string[] DesktopIcons =
        ["papierkorb", "dateien", "uebersicht", "konsole", "serverliste", "auftraege", "wachhund", "briefkasten", "quassel", "surfbrett", "einkaufen"];

    /// <summary>In der Taskleiste angeheftet.</summary>
    private static readonly string[] Pinned = ["dateien", "surfbrett", "konsole", "briefkasten", "wachhund"];

    public static readonly string[] Wallpapers = ["Sonnenbrillen-Server", "Kabelsalat", "Nachtschicht"];

    private readonly Sim.Game _game;
    private readonly Action _standUp;
    private readonly Action _openPause;
    private readonly List<DesktopWindow> _windows = [];
    private Control _wallpaper = null!;
    private Control _iconArea = null!;
    private Control _windowArea = null!;
    private HBoxContainer _taskButtons = null!;
    private Label _clock = null!;
    private Label _date = null!;
    private Label _money = null!;
    private Label _watts = null!;
    private PanelContainer _startMenu = null!;
    private LineEdit _startSearch = null!;
    private VBoxContainer _startBody = null!;
    private VBoxContainer _notifications = null!;
    private PanelContainer _altTab = null!;
    private Control _overlay = null!;
    private Control? _menu;
    private Control? _preview;
    private Control? _previewAnchor;
    private Control _bootScreen = null!;
    private Label _bootText = null!;
    private ProgressBar _bootBar = null!;
    private Control _loginScreen = null!;
    private Button _skipBoot = null!;
    private PanelContainer? _calendar;
    private string? _selectedIcon;
    private List<DesktopWindow>? _shownBeforeDesktopPeek;
    private double _bootLeft;
    private double _escHeld;
    private bool _metaAlone;
    private int _altTabIndex = -1;
    private int _windowCounter;
    private string _taskbarSignature = "";
    private DesktopState _state = new();
    private bool _wasPcOn;

    public GaragixDesktop(Sim.Game game, Action standUp, Action openPause)
    {
        _game = game;
        _standUp = standUp;
        _openPause = openPause;
        Theme = Ui.Theme;
        _game.MailArrived += text => Notify("Briefkasten", text, "briefkasten", actions: [("Ansehen", () => Open("briefkasten"))]);
        _game.AlertRaised += a => Notify("Wachhund", a.Text, "wachhund", a.Critical, actions: a.Server.Length > 0 && _game.Servers.Any(s => s.Name == a.Server)
            ? [("Zum Server", () => OpenConsoleFor(a.Server)), ("Wachhund", () => Open("wachhund"))]
            : [("Wachhund", () => Open("wachhund"))]);
        _game.BuddyMessage += m => Notify(m.From, m.Text, "quassel", actions: [("Antworten", () => Open("quassel"))]);
        _game.PartDelivered += p => Notify("Lieferung", $"{p.Name} liegt jetzt im Lager.", null, icon: "os/delivery");
    }

    /// <summary>Sitzt der Spieler gerade am PC?</summary>
    public bool Seated { get; private set; }

    public IReadOnlyList<DesktopWindow> Windows => _windows;

    /// <summary>UI-Skalierung (1,0 / 1,25 / 1,5), bezogen auf 1080p (Regel 7).</summary>
    public float UiScale => _state.UiScale / 100f;

    /// <summary>UI-Skalierung hat sich geändert: Main passt die Ebene an.</summary>
    public event Action? ScaleChanged;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        _wallpaper = new Wallpaper();
        _wallpaper.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_wallpaper);

        _iconArea = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _iconArea.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _iconArea.OffsetBottom = -TaskbarHeight;
        _iconArea.Resized += LayoutIcons;
        AddChild(_iconArea);
        foreach (var id in DesktopIcons) _iconArea.AddChild(DesktopIcon(id));

        _windowArea = new Control { MouseFilter = MouseFilterEnum.Pass };
        _windowArea.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _windowArea.OffsetBottom = -TaskbarHeight;
        _windowArea.Resized += () => { foreach (var w in _windows.Where(w => !w.PoppedOut)) w.FitToArea(); };
        AddChild(_windowArea);

        BuildTaskbar();
        BuildStartMenu();

        _notifications = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore };
        _notifications.AddThemeConstantOverride("separation", 8);
        _notifications.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        _notifications.OffsetLeft = -380; _notifications.OffsetTop = -560; _notifications.OffsetRight = -12; _notifications.OffsetBottom = -TaskbarHeight - 10;
        _notifications.GrowHorizontal = GrowDirection.Begin;
        AddChild(_notifications);

        _altTab = new PanelContainer { Visible = false };
        AddChild(_altTab);

        _overlay = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_overlay);

        BuildBootAndLogin();
        LoadState();
        _wasPcOn = _game.AdminPcOn;
        if (_game.AdminPcOn) ShowDesktopDirectly();
        else ShowOff();
    }

    private static (string Id, string Name, string Icon) Info(string id) => Apps.First(a => a.Id == id);

    // ---------- Desktop-Symbole (Raster, spaltenweise wie gewohnt) ----------

    private Control DesktopIcon(string id)
    {
        var (_, name, icon) = Info(id);
        // Eigene Kachel statt Button: Symbol oben, Beschriftung darunter (umbrechend), Auswahl wie gewohnt hervorgehoben
        var tile = new PanelContainer { Name = id, Size = new Vector2(96, 96), CustomMinimumSize = new Vector2(96, 96), MouseFilter = MouseFilterEnum.Stop, TooltipText = $"{name} · Doppelklick öffnet" };
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 2);
        var image = Ui.IconRect(icon, 48);
        image.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        column.AddChild(image);
        var label = new Label { Text = name, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeColorOverride("font_color", Ui.Paper);
        label.AddThemeColorOverride("font_outline_color", Ui.Ink);
        label.AddThemeConstantOverride("outline_size", 5);
        column.AddChild(label);
        tile.AddChild(column);
        SetIconStyle(tile, selected: false, hover: false);
        tile.MouseEntered += () => SetIconStyle(tile, _selectedIcon == id, hover: true);
        tile.MouseExited += () => SetIconStyle(tile, _selectedIcon == id, hover: false);
        tile.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true } mb) return;
            tile.AcceptEvent();
            if (mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.DoubleClick) Open(id);
                else Select(id);
            }
            else if (mb.ButtonIndex == MouseButton.Right)
            {
                Select(id);
                var menu = new List<MenuItem> { new("Öffnen", icon, () => Open(id)) };
                if (id == "papierkorb") menu.Add(new("Papierkorb leeren", null, () => Notify("Papierkorb", "Der Papierkorb ist schon leer. Wie dein Urlaubskonto.", null)));
                if (id is "konsole" or "editor") menu.Add(new("Neues Fenster", null, () => Open(id, newWindow: true)));
                ShowMenu(ToLocal(tile.GetGlobalTransform() * mb.Position), menu);
            }
        };
        return tile;
    }

    private static void SetIconStyle(PanelContainer tile, bool selected, bool hover)
    {
        var style = selected
            ? Ui.Box(new Color(Ui.Blue, hover ? 0.6f : 0.5f), border: 2, radius: 8, borderColor: new Color(Ui.Paper, 0.85f), shadow: 0, pad: 4)
            : hover ? Ui.Box(new Color(Ui.Paper, 0.25f), border: 2, radius: 8, borderColor: new Color(Ui.Paper, 0.5f), shadow: 0, pad: 4)
            : Ui.Box(Colors.Transparent, border: 0, radius: 8, shadow: 0, pad: 4);
        tile.AddThemeStyleboxOverride("panel", style);
    }

    private void Select(string? id)
    {
        _selectedIcon = id;
        foreach (var tile in _iconArea.GetChildren().OfType<PanelContainer>()) SetIconStyle(tile, id is not null && tile.Name == id, hover: false);
    }

    private void LayoutIcons()
    {
        const float cellW = 100, cellH = 100, margin = 10;
        var rows = Math.Max(1, (int)((_iconArea.Size.Y - margin) / cellH));
        var i = 0;
        foreach (var tile in _iconArea.GetChildren().OfType<PanelContainer>())
        {
            tile.Position = new Vector2(margin + i / rows * cellW, margin + i % rows * cellH);
            i++;
        }
    }

    private Vector2 ToLocal(Vector2 global) => GetGlobalTransform().AffineInverse() * global;

    // ---------- eigene Menüs (Kontextmenü, Fenstermenü, Taskleiste); im Desktop gezeichnet, damit sie mitskalieren ----------

    public readonly record struct MenuItem(string Text, string? Icon, Action? Action, bool Enabled = true);

    /// <summary>Kontextmenü an der Maus, im Desktop gezeichnet (skaliert mit, auch für Apps).</summary>
    public void ShowMenuAtMouse(IEnumerable<MenuItem> items) => ShowMenu(GetLocalMousePosition(), items);

    private void ShowMenu(Vector2 at, IEnumerable<MenuItem> items, bool above = false)
    {
        CloseMenus();
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 3, radius: 10, shadow: 5, pad: 6));
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 2);
        panel.AddChild(list);
        foreach (var item in items)
        {
            if (item.Text == "-")
            {
                list.AddChild(new HSeparator());
                continue;
            }
            var b = new Button { Text = item.Text, Icon = item.Icon is null ? null : Ui.Icon(item.Icon, 20), Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None, Disabled = !item.Enabled, CustomMinimumSize = new Vector2(220, 34) };
            b.AddThemeConstantOverride("icon_max_width", 20);
            b.AddThemeStyleboxOverride("normal", Ui.Box(Colors.Transparent, border: 0, radius: 6, shadow: 0, pad: 8));
            b.AddThemeStyleboxOverride("hover", Ui.Box(Ui.Yellow, border: 0, radius: 6, shadow: 0, pad: 8));
            b.AddThemeStyleboxOverride("pressed", Ui.Box(Ui.Orange, border: 0, radius: 6, shadow: 0, pad: 8));
            b.AddThemeStyleboxOverride("disabled", Ui.Box(Colors.Transparent, border: 0, radius: 6, shadow: 0, pad: 8));
            var action = item.Action;
            b.Pressed += () =>
            {
                CloseMenus();
                action?.Invoke();
            };
            list.AddChild(b);
        }
        _overlay.AddChild(panel);
        _menu = panel;
        // Nach dem Layout an die Stelle schieben und im Bild halten
        Callable.From(() =>
        {
            if (!IsInstanceValid(panel)) return;
            var size = panel.GetCombinedMinimumSize();
            var pos = above ? at - new Vector2(0, size.Y) : at;
            panel.Position = pos.Clamp(Vector2.Zero, Size - size);
        }).CallDeferred();
    }

    private void CloseMenus()
    {
        HidePreview();
        _menu?.QueueFree();
        _menu = null;
        _startMenu.Visible = false;
        _calendar?.QueueFree();
        _calendar = null;
    }

    public override void _GuiInput(InputEvent e)
    {
        // Klick ins Leere: Auswahl weg; Rechtsklick: Desktop-Menü
        if (e is not InputEventMouseButton { Pressed: true } mb) return;
        Select(null);
        if (mb.ButtonIndex == MouseButton.Right && !_bootScreen.Visible && !_loginScreen.Visible)
            ShowMenu(mb.Position, [
                new("Aktualisieren", null, () => { Sfx.Play("click", -14); LayoutIcons(); }),
                new("-", null, null),
                new("Anzeigeeinstellungen", "settings/display", () => OpenSettings("anzeige")),
                new("Hintergrund ändern", "app/settings", () => OpenSettings("personalisierung")),
                new("-", null, null),
                new("Übersicht öffnen", "app/overview", () => Open("uebersicht")),
                new("Konsole hier öffnen", "app/console", () => Open("konsole", newWindow: true)),
            ]);
    }

    // ---------- Taskleiste ----------

    private void BuildTaskbar()
    {
        var bar = new PanelContainer { CustomMinimumSize = new Vector2(0, TaskbarHeight) };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        bar.OffsetTop = -TaskbarHeight;
        var style = Ui.Box(new Color(Ui.Ink, 0.94f), border: 0, radius: 0, shadow: 0, pad: 4);
        style.BorderWidthTop = 3;
        style.BorderColor = new Color("38344f");
        bar.AddThemeStyleboxOverride("panel", style);
        AddChild(bar);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        bar.AddChild(row);

        var start = TaskbarButton("os/logo", "Start (Super-Taste)", 32);
        start.Pressed += () => ToggleStartMenu();
        row.AddChild(start);

        var search = new LineEdit { PlaceholderText = "Suchen", CustomMinimumSize = new Vector2(220, 0), RightIcon = Ui.Icon("os/search", 10), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        search.AddThemeStyleboxOverride("normal", Ui.Box(new Color("38344f"), border: 2, radius: 18, borderColor: new Color("4a4760"), shadow: 0, pad: 12));
        search.AddThemeStyleboxOverride("focus", Ui.Box(Colors.Transparent, border: 2, radius: 18, borderColor: Ui.Yellow, shadow: 0, pad: 12));
        search.AddThemeColorOverride("font_color", Ui.Paper);
        search.AddThemeColorOverride("font_placeholder_color", new Color(Ui.Paper, 0.6f));
        search.FocusEntered += () =>
        {
            search.ReleaseFocus();
            ToggleStartMenu(open: true);
        };
        row.AddChild(search);

        _taskButtons = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _taskButtons.AddThemeConstantOverride("separation", 2);
        row.AddChild(_taskButtons);

        var tray = new HBoxContainer();
        tray.AddThemeConstantOverride("separation", 12);
        row.AddChild(tray);
        _money = TrayLabel(tray, "hud/money", "Kontostand");
        _watts = TrayLabel(tray, "alert/power", "Stromverbrauch der Garage");
        var net = TaskbarButton("os/network", "Netz: verbunden (das Kabel hält, solange keiner stolpert)", 20, 34);
        tray.AddChild(net);
        var volume = TaskbarButton("os/volume", "Lautstärke", 20, 34);
        volume.Pressed += () => ShowVolume(volume);
        tray.AddChild(volume);

        var clockBox = new VBoxContainer { MouseFilter = MouseFilterEnum.Stop, TooltipText = "Kalender", Alignment = BoxContainer.AlignmentMode.Center };
        clockBox.AddThemeConstantOverride("separation", -4);
        _clock = new Label { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore };
        _date = new Label { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore };
        foreach (var l in new[] { _clock, _date })
        {
            l.AddThemeColorOverride("font_color", Ui.Paper);
            l.AddThemeFontSizeOverride("font_size", 15);
            clockBox.AddChild(l);
        }
        clockBox.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) ToggleCalendar(); };
        tray.AddChild(clockBox);

        // Schmaler Streifen ganz rechts: Desktop anzeigen
        var peek = new Button { CustomMinimumSize = new Vector2(10, 0), FocusMode = FocusModeEnum.None, TooltipText = "Desktop anzeigen" };
        peek.AddThemeStyleboxOverride("normal", Ui.Box(Colors.Transparent, border: 0, radius: 0, shadow: 0, pad: 0));
        peek.AddThemeStyleboxOverride("hover", Ui.Box(new Color(Ui.Paper, 0.2f), border: 0, radius: 0, shadow: 0, pad: 0));
        var line = Ui.Box(Colors.Transparent, border: 0, radius: 0, shadow: 0, pad: 0);
        line.BorderWidthLeft = 2;
        line.BorderColor = new Color(Ui.Paper, 0.35f);
        peek.AddThemeStyleboxOverride("normal", line);
        peek.Pressed += ShowDesktopPeek;
        row.AddChild(peek);
    }

    private static Button TaskbarButton(string icon, string tooltip, int iconSize = 28, float width = 48)
    {
        var b = new Button { Icon = Ui.Icon(icon, iconSize), IconAlignment = HorizontalAlignment.Center, TooltipText = tooltip, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(width, 44) };
        b.AddThemeConstantOverride("icon_max_width", iconSize);
        b.AddThemeStyleboxOverride("normal", Ui.Box(Colors.Transparent, border: 0, radius: 8, shadow: 0, pad: 4));
        b.AddThemeStyleboxOverride("hover", Ui.Box(new Color(Ui.Paper, 0.14f), border: 0, radius: 8, shadow: 0, pad: 4));
        b.AddThemeStyleboxOverride("pressed", Ui.Box(new Color(Ui.Paper, 0.24f), border: 0, radius: 8, shadow: 0, pad: 4));
        return b;
    }

    private static Label TrayLabel(HBoxContainer tray, string icon, string tooltip)
    {
        var box = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop, TooltipText = tooltip };
        box.AddThemeConstantOverride("separation", 4);
        var rect = Ui.IconRect(icon, 20);
        box.AddChild(rect);
        var label = new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", Ui.Paper);
        label.AddThemeFontSizeOverride("font_size", 15);
        box.AddChild(label);
        tray.AddChild(box);
        return label;
    }

    /// <summary>Ein Knopf je App (angeheftet oder offen); Strich darunter = läuft, langer gelber Strich = aktiv.</summary>
    private void RefreshTaskbar()
    {
        var running = _windows.Select(w => AppOf(w.Id)).Distinct().ToList();
        var apps = Pinned.Concat(running.Where(a => !Pinned.Contains(a))).ToList();
        var active = _windows.LastOrDefault(w => w.Visible && !w.PoppedOut);
        var signature = string.Join(",", apps.Select(a => $"{a}:{_windows.Count(w => AppOf(w.Id) == a)}:{_windows.Count(w => AppOf(w.Id) == a && w.PoppedOut)}")) + "|" + active?.Id + "|" + string.Join(",", _windows.Select(w => w.TitleText));
        if (signature == _taskbarSignature) return;
        _taskbarSignature = signature;
        Ui.Clear(_taskButtons);
        foreach (var app in apps)
        {
            var appId = app;
            var windows = _windows.Where(w => AppOf(w.Id) == app).OrderBy(w => w.Id).ToList();
            var info = Info(app);
            var holder = new VBoxContainer();
            holder.AddThemeConstantOverride("separation", 0);
            // Mit offenen Fenstern zeigt die Vorschau (Bild + Titel) statt eines Tooltips
            var b = TaskbarButton(windows.Any(w => w.PoppedOut) ? "os/popout" : info.Icon, windows.Count == 0 ? info.Name : "");
            b.CustomMinimumSize = new Vector2(52, 40);
            b.Pressed += () => { HidePreview(); TaskbarClick(appId); };
            b.MouseEntered += () => ShowPreview(appId, b);
            b.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } mb) return;
                HidePreview();
                var items = windows.Select(w => new MenuItem(w.TitleText, w.Icon, w.Restore)).ToList();
                if (items.Count > 0) items.Add(new("-", null, null));
                items.Add(new(windows.Count > 0 && appId is "konsole" or "editor" ? "Neues Fenster" : info.Name, info.Icon, () => Open(appId, newWindow: true)));
                if (windows.Count > 0) items.Add(new(windows.Count > 1 ? "Alle Fenster schließen" : "Fenster schließen", "os/close", () => { foreach (var w in windows) w.Close(); }));
                ShowMenu(ToLocal(b.GetGlobalTransform() * mb.Position) - new Vector2(0, 8), items, above: true);
                b.AcceptEvent();
            };
            holder.AddChild(b);
            var isActive = windows.Contains(active!);
            var line = new ColorRect
            {
                Color = isActive ? Ui.Yellow : new Color(Ui.Paper, 0.7f),
                CustomMinimumSize = new Vector2(isActive ? 22 : windows.Count > 0 ? 8 : 0, 3),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            holder.AddChild(line);
            _taskButtons.AddChild(holder);
        }
    }

    /// <summary>Vorschaubilder aller Fenster einer App über ihrem Taskleisten-Knopf (Regel 7); Klick holt das Fenster nach vorn.</summary>
    private void ShowPreview(string app, Control anchor)
    {
        var windows = _windows.Where(w => AppOf(w.Id) == app).OrderBy(w => w.Id).ToList();
        if (windows.Count == 0 || _menu is not null || _startMenu.Visible || _calendar is not null) return;
        // Bild vor dem Einblenden schneiden: das letzte Bild zeigt die neue Vorschau noch nicht, eine alte wird ausgespart
        var covering = _preview?.GetGlobalRect() ?? default;
        foreach (var w in windows) w.TakeSnapshot(covering);
        HidePreview();
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Ui.Box(new Color(Ui.Ink, 0.94f), border: 2, radius: 10, borderColor: new Color("4a4760"), shadow: 5, pad: 8));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        panel.AddChild(row);
        foreach (var w in windows)
        {
            var window = w;
            var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, TooltipText = w.TitleText };
            var normal = Ui.Box(Colors.Transparent, border: 0, radius: 8, shadow: 0, pad: 6);
            var hover = Ui.Box(new Color(Ui.Paper, 0.16f), border: 0, radius: 8, shadow: 0, pad: 6);
            card.AddThemeStyleboxOverride("panel", normal);
            card.MouseEntered += () => card.AddThemeStyleboxOverride("panel", hover);
            card.MouseExited += () => card.AddThemeStyleboxOverride("panel", normal);
            card.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
                HidePreview();
                window.Restore();
            };
            var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            var title = Ui.IconLabel(w.PoppedOut ? "os/popout" : w.Icon, w.TitleText, Ui.Paper);
            title.MouseFilter = MouseFilterEnum.Ignore;
            title.CustomMinimumSize = new Vector2(200, 0);
            var label = (Label)title.GetChild(1);
            label.ClipText = true;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            column.AddChild(title);
            column.AddChild(w.Snapshot is { } shot
                ? new TextureRect { Texture = shot, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(200, 120), MouseFilter = MouseFilterEnum.Ignore }
                : Ui.IconRect(w.Icon, 64)); // noch kein Bild (z. B. minimiert geladen): App-Symbol
            card.AddChild(column);
            row.AddChild(card);
        }
        _overlay.AddChild(panel);
        _preview = panel;
        _previewAnchor = anchor;
        var at = ToLocal(anchor.GetGlobalRect().GetCenter());
        Callable.From(() =>
        {
            if (!IsInstanceValid(panel)) return;
            var size = panel.GetCombinedMinimumSize();
            panel.Position = new Vector2(Mathf.Clamp(at.X - size.X / 2, 8, Mathf.Max(8, Size.X - size.X - 8)), Size.Y - TaskbarHeight - size.Y - 6);
        }).CallDeferred();
    }

    private void HidePreview()
    {
        _preview?.QueueFree();
        _preview = null;
        _previewAnchor = null;
    }

    /// <summary>Maus über Control (mit etwas Spielraum für die Lücke zwischen Knopf und Vorschau)?</summary>
    private static bool MouseOver(Control? c) => c is not null && IsInstanceValid(c) && new Rect2(Vector2.Zero, c.Size).Grow(10).HasPoint(c.GetLocalMousePosition());

    private void TaskbarClick(string app)
    {
        var windows = _windows.Where(w => AppOf(w.Id) == app).OrderBy(w => w.Id).ToList();
        if (windows.Count == 0)
        {
            Open(app);
            return;
        }
        var top = _windows.LastOrDefault(w => w.Visible && !w.PoppedOut);
        if (windows.Count == 1)
        {
            // Klick auf das aktive Fenster minimiert, sonst nach vorn
            if (top == windows[0]) windows[0].Minimize();
            else windows[0].Restore();
            return;
        }
        // Mehrere Fenster: reihum nach vorn holen
        var next = top is not null && windows.Contains(top) ? windows[(windows.IndexOf(top) + 1) % windows.Count] : windows[0];
        next.Restore();
    }

    private static string AppOf(string windowId) => windowId.Split('-')[0];

    private void ShowVolume(Control anchor)
    {
        var slider = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = GraphicsSettings.Volume, CustomMinimumSize = new Vector2(220, 24) };
        var label = Ui.Label(GraphicsSettings.Volume == 0 ? "stumm" : $"{GraphicsSettings.Volume} %", wrap: false);
        slider.ValueChanged += v =>
        {
            GraphicsSettings.Volume = (int)v;
            GraphicsSettings.ApplyVolume();
            GraphicsSettings.Save();
            label.Text = v == 0 ? "stumm" : $"{v:0} %";
        };
        CloseMenus();
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 3, radius: 10, shadow: 5, pad: 10));
        var row = new HBoxContainer();
        row.AddChild(Ui.IconRect("os/volume", 24));
        row.AddChild(slider);
        row.AddChild(label);
        panel.AddChild(row);
        _overlay.AddChild(panel);
        _menu = panel;
        var at = ToLocal(anchor.GetGlobalRect().Position);
        Callable.From(() =>
        {
            if (!IsInstanceValid(panel)) return;
            var size = panel.GetCombinedMinimumSize();
            panel.Position = new Vector2(Mathf.Min(at.X, Size.X - size.X - 8), Size.Y - TaskbarHeight - size.Y - 8);
        }).CallDeferred();
    }

    /// <summary>Alle Fenster weg (und beim zweiten Klick wieder da), wie der Streifen ganz rechts.</summary>
    private void ShowDesktopPeek()
    {
        if (_shownBeforeDesktopPeek is { } list)
        {
            foreach (var w in list.Where(w => IsInstanceValid(w) && _windows.Contains(w))) w.Restore();
            _shownBeforeDesktopPeek = null;
            return;
        }
        _shownBeforeDesktopPeek = _windows.Where(w => w.Visible && !w.PoppedOut).ToList();
        foreach (var w in _shownBeforeDesktopPeek) w.Minimize();
    }

    // ---------- Startmenü mit Suche ----------

    private void BuildStartMenu()
    {
        _startMenu = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(680, 0) };
        _startMenu.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 3, radius: 14, shadow: 8, pad: 16));
        _startMenu.SetAnchorsPreset(LayoutPreset.BottomLeft);
        _startMenu.GrowVertical = GrowDirection.Begin;
        _startMenu.OffsetBottom = -TaskbarHeight - 8;
        _startMenu.OffsetLeft = 8;
        AddChild(_startMenu);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 12);
        _startMenu.AddChild(column);

        _startSearch = new LineEdit { PlaceholderText = "Apps und Webseiten durchsuchen", RightIcon = Ui.Icon("os/search", 10), ClearButtonEnabled = true };
        _startSearch.AddThemeStyleboxOverride("normal", Ui.Box(Colors.White, border: 3, radius: 18, shadow: 0, pad: 14));
        _startSearch.AddThemeStyleboxOverride("focus", Ui.Box(Colors.Transparent, border: 3, radius: 18, borderColor: Ui.Blue, shadow: 0, pad: 14));
        _startSearch.TextChanged += _ => BuildStartBody();
        _startSearch.TextSubmitted += _ => LaunchFirstResult();
        column.AddChild(_startSearch);

        _startBody = new VBoxContainer { CustomMinimumSize = new Vector2(0, 340) };
        _startBody.AddThemeConstantOverride("separation", 8);
        column.AddChild(_startBody);

        column.AddChild(new HSeparator());
        var bottom = new HBoxContainer();
        bottom.AddChild(Ui.IconLabel("hud/reputation", "admin"));
        bottom.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var standUp = Ui.Button("Aufstehen", () => { CloseMenus(); _standUp(); }, icon: "os/stand_up");
        bottom.AddChild(standUp);
        var power = Ui.Button("", () => { }, icon: "os/shutdown");
        power.TooltipText = "Ein/Aus";
        power.Pressed += () =>
        {
            var at = ToLocal(power.GetGlobalRect().Position);
            ShowMenu(at, [
                new("Spiel (Pause, Speichern)", "os/pause", _openPause),
                new("Aufstehen", "os/stand_up", _standUp),
                new("-", null, null),
                new("Herunterfahren", "os/shutdown", ShutDown),
            ], above: true);
        };
        bottom.AddChild(power);
        column.AddChild(bottom);
        BuildStartBody();
    }

    private void BuildStartBody()
    {
        Ui.Clear(_startBody);
        var q = _startSearch.Text.Trim().ToLowerInvariant();
        if (q.Length == 0)
        {
            _startBody.AddChild(Ui.Title("Angeheftet", 18));
            var grid = new GridContainer { Columns = 6 };
            grid.AddThemeConstantOverride("h_separation", 4);
            grid.AddThemeConstantOverride("v_separation", 4);
            foreach (var (id, name, icon) in Apps)
            {
                var appId = id;
                var tile = new Button { Text = name, Icon = Ui.Icon(icon, 40), IconAlignment = HorizontalAlignment.Center, VerticalIconAlignment = VerticalAlignment.Top, CustomMinimumSize = new Vector2(104, 88), FocusMode = FocusModeEnum.None, ClipText = true };
                tile.AddThemeConstantOverride("icon_max_width", 40);
                tile.AddThemeFontSizeOverride("font_size", 13);
                tile.AddThemeStyleboxOverride("normal", Ui.Box(Colors.Transparent, border: 0, radius: 8, shadow: 0, pad: 4));
                tile.AddThemeStyleboxOverride("hover", Ui.Box(Ui.Yellow, border: 2, radius: 8, shadow: 0, pad: 4));
                tile.AddThemeStyleboxOverride("pressed", Ui.Box(Ui.Orange, border: 2, radius: 8, shadow: 0, pad: 4));
                tile.Pressed += () => { CloseMenus(); Open(appId); };
                grid.AddChild(tile);
            }
            _startBody.AddChild(grid);
            _startBody.AddChild(Ui.Label("Tipp: Einfach lostippen, Enter startet den ersten Treffer.", Ui.Muted));
            return;
        }
        var results = SearchResults(q).Take(8).ToList();
        _startBody.AddChild(Ui.Title(results.Count == 0 ? "Nichts gefunden" : "Beste Treffer", 18));
        foreach (var (text, icon, action) in results)
        {
            var b = Ui.Button(text, () => { CloseMenus(); action(); }, icon: icon);
            b.Alignment = HorizontalAlignment.Left;
            _startBody.AddChild(b);
        }
        if (results.Count == 0) _startBody.AddChild(Ui.Label("Findefix fragen? Enter sucht im Surfbrett.", Ui.Muted));
    }

    private IEnumerable<(string Text, string Icon, Action Action)> SearchResults(string q)
    {
        foreach (var (id, name, icon) in Apps.Where(a => a.Name.ToLowerInvariant().Contains(q) || a.Id.Contains(q)))
        {
            var appId = id;
            yield return ($"{name} · App", icon, () => Open(appId));
        }
        foreach (var (address, name) in WebPages.Sites(_game).Where(s => s.Name.ToLowerInvariant().Contains(q) || s.Address.Contains(q)))
        {
            var url = address;
            yield return ($"{name} · {address}", "app/browser", () => OpenUrl(url));
        }
        foreach (var s in _game.Servers.Where(s => s.Name.ToLowerInvariant().Contains(q)))
        {
            var name = s.Name;
            yield return ($"ssh {name} · Konsole", "app/console", () => OpenConsoleFor(name));
        }
    }

    private void LaunchFirstResult()
    {
        var q = _startSearch.Text.Trim().ToLowerInvariant();
        if (q.Length == 0) return;
        var first = SearchResults(q).FirstOrDefault();
        CloseMenus();
        if (first.Action is not null) first.Action();
        else OpenUrl("findefix.gx/suche?q=" + q);
    }

    public void ShowStartMenu() => ToggleStartMenu(open: true);

    private void ToggleStartMenu(bool? open = null)
    {
        var show = open ?? !_startMenu.Visible;
        CloseMenus();
        if (!show || _bootScreen.Visible || _loginScreen.Visible) return;
        _startSearch.Text = "";
        BuildStartBody();
        _startMenu.Visible = true;
        _startSearch.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void ToggleCalendar()
    {
        if (_calendar is not null)
        {
            CloseMenus();
            return;
        }
        CloseMenus();
        _calendar = new PanelContainer();
        _calendar.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper, border: 3, radius: 12, shadow: 6, pad: 14));
        _calendar.SetAnchorsPreset(LayoutPreset.BottomRight);
        _calendar.GrowHorizontal = GrowDirection.Begin;
        _calendar.GrowVertical = GrowDirection.Begin;
        _calendar.OffsetRight = -8; _calendar.OffsetBottom = -TaskbarHeight - 8;
        var grid = new GridContainer { Columns = 7 };
        grid.AddThemeConstantOverride("h_separation", 14);
        var week = _game.Clock.Week;
        var firstDay = (week - 1) * Sim.Tuning.DaysPerWeek + 1;
        foreach (var name in new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" }) grid.AddChild(Ui.Label(name, Ui.Muted, wrap: false));
        for (var d = firstDay; d < firstDay + Sim.Tuning.DaysPerWeek * 2; d++)
        {
            var billing = d % Sim.Tuning.DaysPerWeek == 0;
            var label = Ui.Label(billing ? $"[{d}]" : $"{d}", d == _game.Clock.Day ? Ui.Orange : billing ? Ui.Blue : null, wrap: false);
            label.TooltipText = billing ? "Wochenbericht (SLA, Ruf)" : "Abrechnung um Mitternacht";
            grid.AddChild(label);
        }
        var box = new VBoxContainer();
        box.AddChild(Ui.Title($"Woche {week}", 18));
        box.AddChild(grid);
        box.AddChild(Ui.Label("Geld kommt jeden Tag um Mitternacht. [x] = Wochenbericht", Ui.Muted, wrap: false));
        _calendar.AddChild(box);
        _overlay.AddChild(_calendar);
    }

    // ---------- Hochfahren und Anmelden ----------

    private void BuildBootAndLogin()
    {
        _bootScreen = new ColorRect { Color = Ui.Ink };
        _bootScreen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bootBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        bootBox.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        bootBox.GrowHorizontal = GrowDirection.Both;
        bootBox.GrowVertical = GrowDirection.Both;
        var logoIcon = Ui.IconRect("os/logo", 96);
        logoIcon.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        bootBox.AddChild(logoIcon);
        var logo = Ui.Title("Garagix", 54);
        logo.AddThemeColorOverride("font_color", Ui.Yellow);
        logo.HorizontalAlignment = HorizontalAlignment.Center;
        bootBox.AddChild(logo);
        _bootText = Ui.Label("Piep!", Ui.Paper, wrap: false);
        _bootText.HorizontalAlignment = HorizontalAlignment.Center;
        bootBox.AddChild(_bootText);
        _bootBar = Ui.Bar(0, Ui.Yellow, 320);
        bootBox.AddChild(_bootBar);
        _skipBoot = Ui.Button("Überspringen", () => _bootLeft = 0);
        bootBox.AddChild(_skipBoot);
        _bootScreen.AddChild(bootBox);
        AddChild(_bootScreen);

        _loginScreen = new Wallpaper(dim: true);
        _loginScreen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var (panel, content) = Ui.Dialog("Anmelden", 360, icon: "hud/reputation");
        content.AddChild(Ui.Label("Benutzer", Ui.Muted));
        content.AddChild(new LineEdit { Text = "admin", Editable = false });
        content.AddChild(Ui.Label("Passwort", Ui.Muted));
        var password = new LineEdit { Text = "admin", Secret = true };
        content.AddChild(password);
        content.AddChild(Ui.Label("(Sicherheit ist uns wichtig. Irgendwann.)", Ui.Muted));
        content.AddChild(Ui.Button("Anmelden", Login));
        password.TextSubmitted += _ => Login();
        _loginScreen.VisibilityChanged += () => { if (_loginScreen.Visible) password.CallDeferred(Control.MethodName.GrabFocus); };
        _loginScreen.AddChild(panel);
        AddChild(_loginScreen);
    }

    // ---------- Zustände: aus, Hochfahren, Anmelden, Desktop ----------

    private void ShowOff()
    {
        CloseMenus();
        _bootScreen.Visible = true;
        _bootText.Text = "Der PC ist aus. Klick auf den Knopf, um ihn hochzufahren.";
        _bootBar.Visible = false;
        _skipBoot.Text = "Einschalten";
        _skipBoot.Visible = true;
        _loginScreen.Visible = false;
        _bootLeft = -1;
        ReplaceSkipAction(PowerOn);
    }

    private Action? _skipAction;

    private void ReplaceSkipAction(Action action)
    {
        if (_skipAction is not null) _skipBoot.Pressed -= _skipAction;
        _skipAction = action;
        _skipBoot.Pressed += action;
    }

    private void PowerOn()
    {
        var result = _game.Execute(new Sim.PowerOnAdminPc());
        if (!result.Ok)
        {
            _bootText.Text = result.Reason!;
            return;
        }
        StartBoot();
    }

    private void StartBoot()
    {
        Sfx.Play("boot", -10);
        _bootScreen.Visible = true;
        _loginScreen.Visible = false;
        _bootBar.Visible = true;
        _bootText.Text = "Piep! Garagix startet …";
        _bootLeft = BootSeconds;
        _skipBoot.Text = "Überspringen";
        _skipBoot.Visible = true; // UX-Update: Warten ist kein Spielinhalt
        ReplaceSkipAction(() => _bootLeft = 0);
    }

    private void Login()
    {
        _loginScreen.Visible = false;
        _state.BootSeen = true;
        SaveState();
        RestoreWindows();
        Open("uebersicht"); // Startseite beim Anmelden (Regel 7)
    }

    private void ShowDesktopDirectly()
    {
        _bootScreen.Visible = false;
        _loginScreen.Visible = false;
        _bootLeft = -1;
        RestoreWindows();
    }

    public void ShutDown()
    {
        SaveState();
        foreach (var w in _windows.ToList()) w.Close();
        _game.Execute(new Sim.ShutDownAdminPc());
        ShowOff();
        _bootText.Text = "Heruntergefahren. Die Server laufen weiter. (Der Kaffee leider auch nicht.)";
    }

    // ---------- Hinsetzen / Aufstehen ----------

    public void SitDown()
    {
        Seated = true;
        Visible = true;
        MouseFilter = MouseFilterEnum.Stop;
        _escHeld = 0;
        if (_game.AdminPcOn && !_wasPcOn) StartBoot();
        if (_windows.LastOrDefault(w => w.Visible) is { } top) Focus(top);
    }

    public void StandUp()
    {
        Seated = false;
        CloseMenus();
        SaveState();
    }

    public override void _Process(double delta)
    {
        // Strom weg (Sicherung): der PC geht aus, offene Fenster gehen verloren.
        if (_wasPcOn && !_game.AdminPcOn)
        {
            foreach (var w in _windows.ToList()) w.Close();
            ShowOff();
            _bootText.Text = _game.FuseTripped ? "Kein Strom. Die Sicherung ist raus." : "Der PC ist aus.";
        }
        _wasPcOn = _game.AdminPcOn;

        if (_bootLeft > 0)
        {
            _bootLeft -= delta;
            _bootBar.Value = 1 - _bootLeft / BootSeconds;
            if (_bootLeft <= 0)
            {
                _bootScreen.Visible = false;
                _loginScreen.Visible = true;
            }
        }
        else if (_bootLeft == 0 && _bootScreen.Visible && _game.AdminPcOn)
        {
            _bootScreen.Visible = false;
            _loginScreen.Visible = true;
            _bootLeft = -1;
        }

        var minutes = (int)(_game.HourOfDay * 60);
        _clock.Text = $"{minutes / 60:00}:{minutes % 60:00}";
        _date.Text = $"Tag {_game.Clock.Day} · W{_game.Clock.Week}";
        _money.Text = Ui.Euro(_game.Wallet.Balance);
        _money.AddThemeColorOverride("font_color", _game.Wallet.Balance < 0 ? Ui.Red.Lightened(0.3f) : Ui.Paper);
        _watts.Text = $"{_game.TotalWatts} W";
        _watts.AddThemeColorOverride("font_color", _game.TotalWatts > Sim.Tuning.FuseLimitWatts * 0.85 ? Ui.Orange : Ui.Paper);

        if (Seated)
        {
            if (Input.IsKeyPressed(Key.Escape))
            {
                _escHeld += delta;
                if (_escHeld >= StandUpHoldSeconds)
                {
                    _escHeld = double.NegativeInfinity;
                    _standUp();
                }
            }
            else _escHeld = 0;
        }
        RefreshTaskbar();
        if (_preview is not null && !MouseOver(_preview) && !MouseOver(_previewAnchor)) HidePreview();
    }

    public override void _Input(InputEvent e)
    {
        if (!Seated || !Visible) return;
        if (e is InputEventKey key)
        {
            // Super-Taste allein (beim Loslassen) öffnet das Startmenü, wie gewohnt
            if (key.Keycode == Key.Meta)
            {
                if (key.Pressed && !key.Echo) _metaAlone = true;
                else if (!key.Pressed && _metaAlone)
                {
                    ToggleStartMenu();
                    GetViewport().SetInputAsHandled();
                }
                return;
            }
            if (key.Pressed) _metaAlone = false;
            // F1–F4 (UX-Update, frei belegbar): Arbeits-Apps ohne Suchen öffnen
            if (_loginScreen.Visible || _bootScreen.Visible) { }
            else if (AppHotkey(key) is { } app)
            {
                Open(app);
                GetViewport().SetInputAsHandled();
                return;
            }
            if (key.Keycode == Key.Tab && key.AltPressed)
            {
                if (key.Pressed) CycleAltTab();
                GetViewport().SetInputAsHandled();
            }
            else if (key.Keycode == Key.Alt && !key.Pressed && _altTab.Visible) FinishAltTab();
            else if (key.Keycode == Key.Escape && key.Pressed && !key.Echo && (_startMenu.Visible || _menu is not null || _calendar is not null))
            {
                CloseMenus();
                GetViewport().SetInputAsHandled();
            }
            else if (key.Pressed && key.Keycode == Key.Enter && _selectedIcon is { } sel && GetViewport().GuiGetFocusOwner() is null)
            {
                Open(sel);
                GetViewport().SetInputAsHandled();
            }
        }
        else if (e is InputEventMouseButton { Pressed: true })
        {
            var mouse = GetLocalMousePosition();
            if (_menu is not null && !_menu.GetRect().HasPoint(mouse)) { _menu.QueueFree(); _menu = null; }
            if (_calendar is not null && !_calendar.GetRect().HasPoint(mouse) && mouse.Y < Size.Y - TaskbarHeight) { _calendar.QueueFree(); _calendar = null; }
            if (_startMenu.Visible && !_startMenu.GetRect().HasPoint(mouse) && _menu is null) _startMenu.Visible = false;
        }
    }

    private static string? AppHotkey(InputEventKey key) =>
        Controls.Pressed(key, "pc_serverliste") ? "serverliste"
        : Controls.Pressed(key, "pc_konsole") ? "konsole"
        : Controls.Pressed(key, "pc_briefkasten") ? "briefkasten"
        : Controls.Pressed(key, "pc_wachhund") ? "wachhund"
        : null;

    private void CycleAltTab()
    {
        var list = _windows.Where(w => !w.PoppedOut).Reverse().ToList();
        if (list.Count == 0) return;
        _altTabIndex = (_altTabIndex + 1) % list.Count;
        if (_altTabIndex == 0 && list.Count > 1) _altTabIndex = 1;
        Ui.Clear(_altTab);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        for (var i = 0; i < list.Count; i++)
        {
            var cardBox = new VBoxContainer();
            var cardIcon = Ui.IconRect(list[i].Icon, 40);
            cardIcon.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            cardBox.AddChild(cardIcon);
            cardBox.AddChild(Ui.Label(list[i].TitleText, wrap: false));
            var card = Ui.Card(i == _altTabIndex ? Ui.Yellow : Ui.Cream, cardBox);
            row.AddChild(card);
        }
        _altTab.AddChild(row);
        _altTab.Visible = true;
        _altTab.Size = Vector2.Zero;
        _altTab.Position = (Size - _altTab.GetCombinedMinimumSize()) / 2;
    }

    private void FinishAltTab()
    {
        var list = _windows.Where(w => !w.PoppedOut).Reverse().ToList();
        if (_altTabIndex >= 0 && _altTabIndex < list.Count) list[_altTabIndex].Restore();
        _altTab.Visible = false;
        _altTabIndex = -1;
    }

    // ---------- Fenster ----------

    /// <summary>App öffnen. Gibt es schon ein Fenster, kommt das nach vorn; newWindow öffnet bei Konsole/Editor ein weiteres.</summary>
    public DesktopWindow? Open(string app, bool newWindow = false)
    {
        if (!_game.AdminPcOn || _bootScreen.Visible || _loginScreen.Visible) return null;
        CloseMenus();
        switch (app)
        {
            case "papierkorb":
                Notify("Papierkorb", "Hier liegt nur deine Hoffnung auf Urlaub.", null, icon: "app/trash");
                return null;
            case "einkaufen":
                return OpenUrl("bitbasar.gx");
        }
        // Die meisten Apps gibt es einmal; Konsole und Editor mehrfach.
        var multi = app is "konsole" or "editor";
        if ((!multi || !newWindow) && _windows.LastOrDefault(w => AppOf(w.Id) == app) is { } existing)
        {
            existing.Restore();
            return existing;
        }
        var max = app == "konsole" ? MaxConsoles : MaxEditors;
        if (multi && _windows.Count(w => AppOf(w.Id) == app) >= max)
        {
            Notify(Info(app).Name, app == "konsole" ? $"Mehr als {MaxConsoles} Konsolen? Du hast doch nur zwei Hände." : $"Mehr als {MaxEditors} Editoren? Schreib lieber einen Roman.", null);
            return null;
        }
        var info = Info(app);
        var number = multi ? NextNumber(app) : 0;
        var id = multi ? $"{app}-{number}" : app;
        var content = CreateApp(app, id);
        var window = new DesktopWindow(id, info.Name + (multi && number > 1 ? $" {number}" : ""), info.Icon, content);
        var size = DefaultSize(app);
        // Beim Laden hat der Desktop noch keine Größe: dann mit Full HD rechnen
        var area = _windowArea.Size.X > 0 ? _windowArea.Size : new Vector2(1920, 1080 - TaskbarHeight);
        size = new Vector2(Mathf.Min(size.X, area.X - 40), Mathf.Min(size.Y, area.Y - 40));
        var offset = 28 * (_windowCounter++ % 8);
        var x = Mathf.Max(20, (area.X - size.X) / 2 - 120 + offset);
        var y = Mathf.Max(10, (area.Y - size.Y) / 2 - 60 + offset);
        // Ganz sichtbar halten: nicht rechts aus dem Bild, nicht unter die Taskleiste
        window.Position = new Vector2(Mathf.Clamp(x, 0, Mathf.Max(0, area.X - size.X)), Mathf.Clamp(y, 0, Mathf.Max(0, area.Y - size.Y)));
        window.Size = size;
        if (content is EditorApp editor) editor.TitleChanged += window.SetTitle; // vor AddWindow: _Ready setzt schon den ersten Titel
        AddWindow(window);
        return window;
    }

    /// <summary>Surfbrett öffnen (oder nach vorn holen) und eine Adresse aufrufen.</summary>
    public DesktopWindow? OpenUrl(string url)
    {
        var window = Open("surfbrett");
        if (window?.Content is BrowserApp browser) browser.Navigate(url);
        return window;
    }

    /// <summary>Neue Konsole mit „ssh &lt;server&gt;“ (Doppelklick in Serverliste, Wachhund, Suche, Alarm).</summary>
    public void OpenConsoleFor(string server)
    {
        if (Open("konsole", newWindow: true)?.Content is ConsoleApp console) _game.Execute(new Sim.TerminalInput(console.ConsoleName, $"ssh {server}"));
    }

    /// <summary>Einstellungen auf einer Seite öffnen (anzeige, personalisierung, …).</summary>
    public void OpenSettings(string page)
    {
        if (Open("einstellungen")?.Content is SettingsApp settings) settings.ShowPage(page);
    }

    /// <summary>Datei im Editor öffnen (eigenes Fenster je Datei; schon offen = nach vorn).</summary>
    public void OpenFile(string path)
    {
        if (_windows.FirstOrDefault(w => w.Content is EditorApp e && e.Path == path) is { } open)
        {
            open.Restore();
            return;
        }
        if (Open("editor", newWindow: true)?.Content is EditorApp editor) editor.Load(path);
    }

    private int NextNumber(string app)
    {
        for (var n = 1; ; n++)
            if (_windows.All(w => w.Id != $"{app}-{n}")) return n;
    }

    private static Vector2 DefaultSize(string app) => app switch
    {
        "surfbrett" => new Vector2(1180, 760),
        "konsole" => new Vector2(820, 500),
        "wachhund" => new Vector2(980, 680),
        "quassel" => new Vector2(460, 580),
        "einstellungen" => new Vector2(820, 560),
        "uebersicht" => new Vector2(900, 600),
        "dateien" => new Vector2(860, 540),
        "editor" => new Vector2(720, 520),
        "rechner" => new Vector2(340, 520),
        "taskmanager" => new Vector2(720, 520),
        _ => new Vector2(820, 580),
    };

    private Control CreateApp(string app, string id) => app switch
    {
        "konsole" => new ConsoleApp(_game, id),
        "surfbrett" => new BrowserApp(_game),
        "briefkasten" => new MailApp(_game),
        "wachhund" => new WatchdogApp(_game, this),
        "quassel" => new ChatApp(_game),
        "serverliste" => new ServerListApp(_game, this),
        "auftraege" => new ContractsApp(_game, this),
        "uebersicht" => new OverviewApp(_game, this),
        "dateien" => new FilesApp(_game, this),
        "editor" => new EditorApp(_game),
        "rechner" => new CalculatorApp(),
        "taskmanager" => new TaskManagerApp(_game, this),
        _ => new SettingsApp(_game, this),
    };

    private void AddWindow(DesktopWindow window)
    {
        _windows.Add(window);
        _windowArea.AddChild(window);
        window.Focused += Focus;
        window.Closed += w => { _windows.Remove(w); UpdateActive(); SaveState(); };
        window.Changed += _ => { UpdateActive(); SaveState(); };
        window.MenuRequested += (w, at) => ShowMenu(at, [
            new(w.Maximized ? "Wiederherstellen" : "Maximieren", w.Maximized ? "os/restore" : "os/maximize", w.ToggleMaximize),
            new("Minimieren", "os/minimize", w.Minimize),
            new("Links andocken", null, () => w.SnapTo(DesktopWindow.Zone.Left)),
            new("Rechts andocken", null, () => w.SnapTo(DesktopWindow.Zone.Right)),
            new("Herauslösen", "os/popout", w.PopOut),
            new("-", null, null),
            new("Schließen", "os/close", w.Close),
        ]);
        Focus(window);
    }

    private void Focus(DesktopWindow window)
    {
        if (!_windows.Contains(window)) return;
        _windows.Remove(window);
        _windows.Add(window);
        if (window.GetParent() == _windowArea) _windowArea.MoveChild(window, -1);
        _shownBeforeDesktopPeek = null;
        UpdateActive();
        if (window.Content is IFocusable f) f.FocusInput();
    }

    private void UpdateActive()
    {
        var top = _windows.LastOrDefault(w => w.Visible && !w.PoppedOut);
        foreach (var w in _windows) w.SetActive(w == top);
    }

    // ---------- Benachrichtigungen mit Aktionen (Regel 7) ----------

    public void Notify(string title, string text, string? app, bool critical = false, string? icon = null, (string Label, Action Action)[]? actions = null)
    {
        if (!_game.AdminPcOn || _notifications is null) return;
        icon ??= critical ? "alert/critical" : Apps.FirstOrDefault(a => a.Id == app).Icon ?? "alert/info";
        var box = new VBoxContainer();
        var head = new HBoxContainer();
        var name = Ui.IconLabel(icon, title, critical ? Ui.Red : Ui.Blue);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(name);
        PanelContainer? card = null;
        var close = new Button { Icon = Ui.Icon("os/close", 14), FocusMode = FocusModeEnum.None, TooltipText = "Schließen" };
        close.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        close.AddThemeStyleboxOverride("hover", Ui.Box(new Color(Ui.Ink, 0.1f), border: 0, radius: 6, shadow: 0, pad: 2));
        close.Pressed += () => card?.QueueFree();
        head.AddChild(close);
        box.AddChild(head);
        box.AddChild(Ui.Label(text.Length > 160 ? text[..160] + " …" : text));
        if (actions is { Length: > 0 })
        {
            var row = new HBoxContainer();
            foreach (var (label, action) in actions)
            {
                var act = action;
                row.AddChild(Ui.Button(label, () => { card?.QueueFree(); act(); }));
            }
            box.AddChild(row);
        }
        card = Ui.Card(critical ? new Color("ffe1dc") : Ui.Paper, box);
        card.CustomMinimumSize = new Vector2(360, 0);
        card.MouseFilter = MouseFilterEnum.Stop;
        card.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            if (app is not null) Open(app);
            card.QueueFree();
        };
        _notifications.AddChild(card);
        while (_notifications.GetChildCount() > 4)
        {
            var oldest = _notifications.GetChild(0);
            _notifications.RemoveChild(oldest); // QueueFree allein entfernt erst später: sonst Endlosschleife
            oldest.QueueFree();
        }
        var shown = card;
        GetTree().CreateTimer(critical ? 12 : 7).Timeout += () => { if (IsInstanceValid(shown)) shown.QueueFree(); };
    }

    // ---------- desktop.json (Regel 5) ----------

    public int WallpaperIndex
    {
        get => _state.Wallpaper;
        set
        {
            _state.Wallpaper = value;
            ((Wallpaper)_wallpaper).Index = value;
            SaveState();
        }
    }

    /// <summary>UI-Skalierung in Prozent (100, 125, 150).</summary>
    public int UiScalePercent
    {
        get => _state.UiScale;
        set
        {
            _state.UiScale = UiScales.Contains(value) ? value : 100;
            SaveState();
            ScaleChanged?.Invoke();
        }
    }

    private void LoadState()
    {
        try
        {
            if (FileAccess.FileExists(StatePath))
                _state = JsonSerializer.Deserialize<DesktopState>(FileAccess.GetFileAsString(StatePath)) ?? new DesktopState();
        }
        catch (JsonException)
        {
            _state = new DesktopState();
        }
        if (!UiScales.Contains(_state.UiScale)) _state.UiScale = 100;
        ((Wallpaper)_wallpaper).Index = _state.Wallpaper;
    }

    public void SaveState()
    {
        if (_windows.Count > 0 || _bootScreen is { Visible: false })
            _state.Windows = _windows.Select(w => new WindowState(w.Id, w.Position.X, w.Position.Y, w.Size.X, w.Size.Y, w.Minimized, w.Maximized,
                w.PoppedOut, w.Native?.CurrentScreen ?? -1, w.Native?.Position.X ?? 0, w.Native?.Position.Y ?? 0,
                w.Native?.Size.X ?? 0, w.Native?.Size.Y ?? 0, (w.Content as EditorApp)?.Path,
                w.RestoreRect.Position.X, w.RestoreRect.Position.Y, w.RestoreRect.Size.X, w.RestoreRect.Size.Y, w.Snapped)).ToList();
        using var file = FileAccess.Open(StatePath, FileAccess.ModeFlags.Write);
        file?.StoreString(JsonSerializer.Serialize(_state));
    }

    private void RestoreWindows()
    {
        if (_windows.Count > 0) return;
        var saved = _state.Windows;
        if (saved.Count == 0)
        {
            Open("uebersicht");
            return;
        }
        foreach (var s in saved)
        {
            var app = AppOf(s.Id);
            if (Apps.All(a => a.Id != app)) continue;
            var window = Open(app);
            if (window is null) continue;
            if (s.File is { } file && window.Content is EditorApp editor) editor.Load(file);
            // Maximiert: erst die alte Größe setzen, dann maximieren, damit „Wiederherstellen“ sie zurückholt
            var restore = new Rect2(s.RX, s.RY, s.RW, s.RH);
            var rect = s.Maximized && s.RW > 0 ? restore : new Rect2(s.X, s.Y, s.W, s.H);
            window.Position = rect.Position;
            window.Size = rect.Size.Max(DesktopWindow.MinSize);
            if (s.Snapped && s.RW > 0)
            {
                window.RestoreRect = restore;
                window.Snapped = true;
            }
            Callable.From(window.FitToArea).CallDeferred();
            if (s.Maximized) window.CallDeferred(DesktopWindow.MethodName.ToggleMaximize);
            if (s.PoppedOut)
            {
                // Fehlt der Bildschirm, kommt das Fenster auf den Hauptbildschirm (Regel 5).
                var w = window;
                Callable.From(() => w.PopOut(new Vector2I(s.NX, s.NY), new Vector2I(Math.Max(s.NW, 320), Math.Max(s.NH, 200)), s.Screen)).CallDeferred();
            }
            else if (s.Minimized) window.Minimize();
        }
    }

    private sealed class DesktopState
    {
        public int Wallpaper { get; set; }
        public bool BootSeen { get; set; }
        public int UiScale { get; set; } = 100;
        public List<WindowState> Windows { get; set; } = [];
    }

    private sealed record WindowState(string Id, float X, float Y, float W, float H, bool Minimized, bool Maximized,
        bool PoppedOut, int Screen, int NX, int NY, int NW, int NH, string? File = null,
        float RX = 0, float RY = 0, float RW = 0, float RH = 0, bool Snapped = false);
}

/// <summary>Apps, deren Eingabefeld beim Fokussieren den Cursor bekommen soll.</summary>
public interface IFocusable
{
    void FocusInput();
}

/// <summary>Drei Comic-Hintergründe, gezeichnet statt Bilddateien (Regel 6).</summary>
public partial class Wallpaper(bool dim = false) : Control
{
    private int _index;

    public Wallpaper() : this(false) { }

    public int Index
    {
        get => _index;
        set
        {
            _index = Math.Clamp(value, 0, GaragixDesktop.Wallpapers.Length - 1);
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        var s = Size;
        var k = s.Y / 1080f; // Linien wachsen mit (Vorschau in den Einstellungen ist klein)
        switch (_index)
        {
            case 0: // Server mit Sonnenbrille
                DrawRect(new Rect2(Vector2.Zero, s), new Color("ffb347"));
                DrawCircle(new Vector2(s.X * 0.8f, s.Y * 0.25f), s.Y * 0.16f, Ui.Yellow);
                for (var i = 0; i < 12; i++)
                {
                    var a = i * Mathf.Tau / 12;
                    var c = new Vector2(s.X * 0.8f, s.Y * 0.25f);
                    DrawLine(c + Vector2.FromAngle(a) * s.Y * 0.19f, c + Vector2.FromAngle(a) * s.Y * 0.26f, Ui.Yellow, 6 * k);
                }
                var box = new Rect2(s.X * 0.42f, s.Y * 0.42f, s.X * 0.22f, s.Y * 0.38f);
                DrawRect(box, new Color("6c7a89"));
                DrawRect(box, Ui.Ink, false, 6 * k);
                for (var i = 1; i < 4; i++) DrawLine(new Vector2(box.Position.X, box.Position.Y + box.Size.Y * i / 4), new Vector2(box.End.X, box.Position.Y + box.Size.Y * i / 4), Ui.Ink, 3 * k);
                var g = new Vector2(box.GetCenter().X, box.Position.Y + box.Size.Y * 0.12f);
                DrawRect(new Rect2(g.X - 60 * k, g.Y - 14 * k, 52 * k, 28 * k), Ui.Ink);
                DrawRect(new Rect2(g.X + 8 * k, g.Y - 14 * k, 52 * k, 28 * k), Ui.Ink);
                DrawLine(new Vector2(g.X - 8 * k, g.Y - 6 * k), new Vector2(g.X + 8 * k, g.Y - 6 * k), Ui.Ink, 4 * k);
                DrawCircle(box.Position + new Vector2(18, box.Size.Y - 18) * k, 7 * k, Ui.Green);
                break;
            case 1: // Kabelsalat
                DrawRect(new Rect2(Vector2.Zero, s), new Color("4f7cac"));
                var rnd = new Random(7);
                Color[] colors = [Ui.Yellow, Ui.Orange, Ui.Green, Ui.Red, Ui.Paper];
                for (var i = 0; i < 9; i++)
                {
                    var pts = new Vector2[24];
                    var y = (float)rnd.NextDouble() * s.Y;
                    for (var n = 0; n < pts.Length; n++)
                        pts[n] = new Vector2(s.X * n / (pts.Length - 1), y + (Mathf.Sin(n * 0.6f + i) * 60 + (float)rnd.NextDouble() * 20) * k);
                    DrawPolyline(pts, Ui.Ink, 14 * k, true);
                    DrawPolyline(pts, colors[i % colors.Length], 8 * k, true);
                }
                break;
            default: // Nachtschicht
                DrawRect(new Rect2(Vector2.Zero, s), new Color("1e1b2e"));
                var stars = new Random(3);
                for (var i = 0; i < 80; i++) DrawCircle(new Vector2((float)stars.NextDouble() * s.X, (float)stars.NextDouble() * s.Y * 0.7f), 2 * k, Ui.Paper);
                DrawCircle(new Vector2(s.X * 0.2f, s.Y * 0.2f), 50 * k, Ui.Cream);
                DrawCircle(new Vector2(s.X * 0.2f + 22 * k, s.Y * 0.2f - 10 * k), 44 * k, new Color("1e1b2e"));
                for (var i = 0; i < 5; i++)
                {
                    var r = new Rect2(s.X * (0.35f + i * 0.12f), s.Y * 0.55f, s.X * 0.08f, s.Y * 0.45f);
                    DrawRect(r, new Color("2c2a40"));
                    DrawRect(r, Ui.Ink, false, 4 * k);
                    for (var n = 0; n < 6; n++) DrawCircle(r.Position + new Vector2(14, 20 + n * 30) * k, 4 * k, n % 3 == 0 ? Ui.Orange : Ui.Green);
                }
                break;
        }
        if (dim) DrawRect(new Rect2(Vector2.Zero, s), new Color(0, 0, 0, 0.35f));
    }
}
