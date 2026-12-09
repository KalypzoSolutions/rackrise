using System.Text.Json;
using Godot;
using FileAccess = Godot.FileAccess;

namespace RackRise.Client.Desktop;

/// <summary>
/// „Garagix Desktop“ am Admin-PC (docs/features/admin-desktop/design.md, D-013): Hochfahren, Anmelden, Taskleiste, Startmenü,
/// Fenster, Benachrichtigungen, Alt+Tab, Super-Taste, Esc halten zum Aufstehen, Herunterfahren.
/// Der Desktop lebt die ganze Zeit (auch wenn man aufsteht), damit herausgelöste Fenster offen und aktuell bleiben (Regel 4).
/// </summary>
public partial class GaragixDesktop : Control
{
    public const int MaxConsoles = 4;
    private const double BootSeconds = 5;
    private const double StandUpHoldSeconds = 0.5;
    private const string StatePath = "user://desktop.json";

    private static readonly (string Id, string Name, string Icon)[] Apps =
    [
        ("konsole", "Konsole", "app/console"),
        ("surfbrett", "Surfbrett", "app/browser"),
        ("briefkasten", "Briefkasten", "app/mail"),
        ("wachhund", "Wachhund", "app/watchdog"),
        ("quassel", "Quassel", "app/chat"),
        ("serverliste", "Serverliste", "app/server_list"),
        ("papierkorb", "Papierkorb", "app/trash"),
        ("einstellungen", "Einstellungen", "app/settings"),
    ];

    public static readonly string[] Wallpapers = ["Sonnenbrillen-Server", "Kabelsalat", "Nachtschicht"];

    private readonly Sim.Game _game;
    private readonly Action _standUp;
    private readonly Action _openPause;
    private readonly List<DesktopWindow> _windows = [];
    private Control _wallpaper = null!;
    private Control _windowArea = null!;
    private HBoxContainer _taskButtons = null!;
    private Label _clock = null!;
    private Label _money = null!;
    private PanelContainer _startMenu = null!;
    private VBoxContainer _notifications = null!;
    private PanelContainer _altTab = null!;
    private Control _bootScreen = null!;
    private Label _bootText = null!;
    private ProgressBar _bootBar = null!;
    private Control _loginScreen = null!;
    private Button _skipBoot = null!;
    private PanelContainer? _calendar;
    private double _bootLeft;
    private double _escHeld;
    private int _altTabIndex = -1;
    private int _windowCounter;
    private DesktopState _state = new();
    private bool _wasPcOn;

    public GaragixDesktop(Sim.Game game, Action standUp, Action openPause)
    {
        _game = game;
        _standUp = standUp;
        _openPause = openPause;
        Theme = Ui.Theme;
        _game.MailArrived += text => Notify("Briefkasten", text, "briefkasten");
        _game.AlertRaised += a => Notify("Wachhund", a.Text, "wachhund", a.Critical);
        _game.BuddyMessage += m => Notify(m.From, m.Text, "quassel");
        _game.PartDelivered += p => Notify("Lieferung", $"{p.Name} liegt jetzt im Lager.", null, icon: "os/delivery");
    }

    /// <summary>Sitzt der Spieler gerade am PC?</summary>
    public bool Seated { get; private set; }

    public IReadOnlyList<DesktopWindow> Windows => _windows;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        _wallpaper = new Wallpaper();
        _wallpaper.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_wallpaper);

        var icons = new VBoxContainer { Position = new Vector2(18, 18) };
        icons.AddThemeConstantOverride("separation", 6);
        foreach (var (id, name, icon) in Apps) icons.AddChild(DesktopIcon(id, name, icon));
        AddChild(icons);

        _windowArea = new Control { MouseFilter = MouseFilterEnum.Pass };
        _windowArea.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _windowArea.OffsetBottom = -48;
        AddChild(_windowArea);

        BuildTaskbar();
        BuildStartMenu();

        _notifications = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore };
        _notifications.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        _notifications.OffsetLeft = -360; _notifications.OffsetTop = -420; _notifications.OffsetRight = -12; _notifications.OffsetBottom = -58;
        _notifications.GrowHorizontal = GrowDirection.Begin;
        AddChild(_notifications);

        _altTab = new PanelContainer { Visible = false };
        _altTab.SetAnchorsPreset(LayoutPreset.Center);
        AddChild(_altTab);

        BuildBootAndLogin();
        LoadState();
        _wasPcOn = _game.AdminPcOn;
        if (_game.AdminPcOn) ShowDesktopDirectly();
        else ShowOff();
    }

    // ---------- Aufbau ----------

    private Control DesktopIcon(string id, string name, string icon)
    {
        var button = new Button
        {
            Text = name, Icon = Ui.Icon(icon, 48), IconAlignment = HorizontalAlignment.Center, VerticalIconAlignment = VerticalAlignment.Top,
            CustomMinimumSize = new Vector2(96, 88), FocusMode = FocusModeEnum.None, TooltipText = "Doppelklick öffnet",
        };
        button.AddThemeConstantOverride("icon_max_width", 48);
        button.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        button.AddThemeStyleboxOverride("hover", Ui.Box(new Color(Ui.Paper, 0.35f), border: 2, radius: 10, shadow: 0, pad: 4));
        button.AddThemeStyleboxOverride("pressed", Ui.Box(new Color(Ui.Yellow, 0.6f), border: 2, radius: 10, shadow: 0, pad: 4));
        button.AddThemeColorOverride("font_color", Ui.Paper);
        button.AddThemeColorOverride("font_hover_color", Ui.Paper);
        button.AddThemeColorOverride("font_outline_color", Ui.Ink);
        button.AddThemeConstantOverride("outline_size", 5);
        button.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, DoubleClick: true }) Open(id);
            else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } rb) ContextMenu(id, button.GetScreenPosition() + rb.Position);
        };
        return button;
    }

    private void ContextMenu(string id, Vector2 at)
    {
        var popup = new PopupMenu();
        popup.AddItem("Öffnen", 0);
        if (id == "papierkorb") popup.AddItem("Leeren", 1);
        popup.IdPressed += item =>
        {
            if (item == 0) Open(id);
            else Notify("Papierkorb", "Der Papierkorb ist schon leer. Wie dein Urlaubskonto.", null);
        };
        AddChild(popup);
        popup.Position = (Vector2I)at;
        popup.Popup();
    }

    private void BuildTaskbar()
    {
        var bar = new PanelContainer { CustomMinimumSize = new Vector2(0, 48) };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        bar.OffsetTop = -48;
        bar.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Ink, border: 0, radius: 0, shadow: 0, pad: 6));
        AddChild(bar);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        bar.AddChild(row);
        var start = new Button { Text = "Garagix", Icon = Ui.Icon("os/logo"), FocusMode = FocusModeEnum.None };
        start.Pressed += ToggleStartMenu;
        row.AddChild(start);

        _taskButtons = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _taskButtons.AddThemeConstantOverride("separation", 6);
        row.AddChild(_taskButtons);

        _money = new Label { VerticalAlignment = VerticalAlignment.Center };
        _money.AddThemeColorOverride("font_color", Ui.Paper);
        row.AddChild(_money);
        var tray = new HBoxContainer { TooltipText = "Netz: verbunden · Lautstärke: ja", MouseFilter = MouseFilterEnum.Stop };
        tray.AddChild(Ui.IconRect("os/network", 20));
        tray.AddChild(Ui.IconRect("os/volume", 20));
        row.AddChild(tray);
        _clock = new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Stop, TooltipText = "Kalender" };
        _clock.AddThemeColorOverride("font_color", Ui.Paper);
        _clock.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) ToggleCalendar(); };
        row.AddChild(_clock);
    }

    private void BuildStartMenu()
    {
        _startMenu = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(260, 0) };
        _startMenu.SetAnchorsPreset(LayoutPreset.BottomLeft);
        _startMenu.GrowVertical = GrowDirection.Begin;
        _startMenu.OffsetBottom = -54;
        _startMenu.OffsetLeft = 6;
        AddChild(_startMenu);
        var list = new VBoxContainer();
        _startMenu.AddChild(list);
        list.AddChild(Ui.Title("Garagix", 20));
        foreach (var (id, name, icon) in Apps)
        {
            var appId = id;
            list.AddChild(Ui.Button(name, () => { _startMenu.Visible = false; Open(appId); }, icon: icon));
        }
        list.AddChild(new HSeparator());
        list.AddChild(Ui.Button("Spiel (Pause, Speichern)", () => { _startMenu.Visible = false; _openPause(); }, icon: "os/pause"));
        list.AddChild(Ui.Button("Aufstehen", () => { _startMenu.Visible = false; _standUp(); }, icon: "os/stand_up"));
        list.AddChild(Ui.Button("Herunterfahren", () => { _startMenu.Visible = false; ShutDown(); }, icon: "os/shutdown"));
    }

    private void ToggleStartMenu() => _startMenu.Visible = !_startMenu.Visible;

    private void ToggleCalendar()
    {
        if (_calendar is not null)
        {
            _calendar.QueueFree();
            _calendar = null;
            return;
        }
        _calendar = new PanelContainer();
        _calendar.SetAnchorsPreset(LayoutPreset.BottomRight);
        _calendar.GrowHorizontal = GrowDirection.Begin;
        _calendar.GrowVertical = GrowDirection.Begin;
        _calendar.OffsetRight = -8; _calendar.OffsetBottom = -54;
        var grid = new GridContainer { Columns = 7 };
        var week = _game.Clock.Week;
        var firstDay = (week - 1) * Sim.Tuning.DaysPerWeek + 1;
        foreach (var name in new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" }) grid.AddChild(Ui.Label(name, Ui.Muted, wrap: false));
        for (var d = firstDay; d < firstDay + Sim.Tuning.DaysPerWeek * 2; d++)
        {
            var billing = d % Sim.Tuning.DaysPerWeek == 0;
            var label = Ui.Label(billing ? $"[{d}]" : $"{d}", d == _game.Clock.Day ? Ui.Orange : billing ? Ui.Blue : null, wrap: false);
            label.TooltipText = billing ? "Abrechnungstag" : "";
            grid.AddChild(label);
        }
        var box = new VBoxContainer();
        box.AddChild(Ui.Title($"Woche {week}", 18));
        box.AddChild(grid);
        box.AddChild(Ui.Label("[x] = Abrechnung um Mitternacht", Ui.Muted, wrap: false));
        _calendar.AddChild(box);
        AddChild(_calendar);
    }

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
        var (panel, content) = Ui.Dialog("Anmelden", 360);
        content.AddChild(Ui.Label("Benutzer", Ui.Muted));
        content.AddChild(new LineEdit { Text = "admin", Editable = false });
        content.AddChild(Ui.Label("Passwort", Ui.Muted));
        var password = new LineEdit { Text = "admin", Secret = true };
        content.AddChild(password);
        content.AddChild(Ui.Label("(Sicherheit ist uns wichtig. Irgendwann.)", Ui.Muted));
        content.AddChild(Ui.Button("Anmelden", Login));
        password.TextSubmitted += _ => Login();
        _loginScreen.AddChild(panel);
        AddChild(_loginScreen);
    }

    // ---------- Zustände: aus, Hochfahren, Anmelden, Desktop ----------

    private void ShowOff()
    {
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
        var result = _game.PowerOnAdminPc();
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
        _skipBoot.Visible = _state.BootSeen;
        ReplaceSkipAction(() => _bootLeft = 0);
    }

    private void Login()
    {
        _loginScreen.Visible = false;
        _state.BootSeen = true;
        SaveState();
        RestoreWindows();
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
        _game.ShutDownAdminPc();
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
        if (_windows.FirstOrDefault(w => w.Visible) is { } top) Focus(top);
    }

    public void StandUp()
    {
        Seated = false;
        _startMenu.Visible = false;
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
        _clock.Text = $"Tag {_game.Clock.Day} · {minutes / 60:00}:{minutes % 60:00}";
        _money.Text = Ui.Euro(_game.Wallet.Balance);
        _money.AddThemeColorOverride("font_color", _game.Wallet.Balance < 0 ? Ui.Red.Lightened(0.3f) : Ui.Paper);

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
    }

    public override void _Input(InputEvent e)
    {
        if (!Seated || !Visible) return;
        if (e is InputEventKey key)
        {
            if (key.Keycode == Key.Tab && key.AltPressed)
            {
                if (key.Pressed) CycleAltTab();
                GetViewport().SetInputAsHandled();
            }
            else if (key.Keycode == Key.Alt && !key.Pressed && _altTab.Visible) FinishAltTab();
            else if (key.Keycode == Key.Meta && key.Pressed && !key.Echo)
            {
                ToggleStartMenu();
                GetViewport().SetInputAsHandled();
            }
            else if (key.Keycode == Key.Escape && key.Pressed && !key.Echo && _startMenu.Visible)
            {
                _startMenu.Visible = false;
                GetViewport().SetInputAsHandled();
            }
        }
        else if (e is InputEventMouseButton { Pressed: true } && _startMenu.Visible && !_startMenu.GetGlobalRect().HasPoint(GetGlobalMousePosition()))
            _startMenu.Visible = false;
    }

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

    public DesktopWindow? Open(string app)
    {
        if (!_game.AdminPcOn || _bootScreen.Visible || _loginScreen.Visible) return null;
        if (app == "papierkorb")
        {
            Notify("Papierkorb", "Hier liegt nur deine Hoffnung auf Urlaub.", null);
            return null;
        }
        // Die meisten Apps gibt es einmal; Konsolen bis zu vier.
        if (app != "konsole" && _windows.FirstOrDefault(w => w.Id.StartsWith(app)) is { } existing)
        {
            existing.Restore();
            return existing;
        }
        var consoles = _windows.Count(w => w.Id.StartsWith("konsole"));
        if (app == "konsole" && consoles >= MaxConsoles)
        {
            Notify("Konsole", $"Mehr als {MaxConsoles} Konsolen? Du hast doch nur zwei Hände.", null);
            return null;
        }
        var info = Apps.First(a => a.Id == app);
        var id = app == "konsole" ? $"konsole-{NextConsoleNumber()}" : app;
        var content = CreateApp(app, id);
        var window = new DesktopWindow(id, info.Name + (app == "konsole" && id != "konsole-1" ? $" {id[^1]}" : ""), info.Icon, content);
        var offset = 30 * (_windowCounter++ % 8);
        window.Position = new Vector2(140 + offset, 40 + offset);
        window.Size = DefaultSize(app);
        AddWindow(window);
        return window;
    }

    private int NextConsoleNumber()
    {
        for (var n = 1; ; n++)
            if (_windows.All(w => w.Id != $"konsole-{n}")) return n;
    }

    private static Vector2 DefaultSize(string app) => app switch
    {
        "surfbrett" => new Vector2(980, 640),
        "konsole" => new Vector2(760, 460),
        "wachhund" => new Vector2(900, 600),
        "quassel" => new Vector2(420, 520),
        "einstellungen" => new Vector2(480, 420),
        _ => new Vector2(760, 520),
    };

    private Control CreateApp(string app, string id) => app switch
    {
        "konsole" => new ConsoleApp(_game, id == "konsole-1" ? _game.Terminal : new Sim.Console.Terminal(_game)),
        "surfbrett" => new BrowserApp(_game),
        "briefkasten" => new MailApp(_game),
        "wachhund" => new WatchdogApp(_game),
        "quassel" => new ChatApp(_game),
        "serverliste" => new ServerListApp(_game),
        _ => new SettingsApp(_game, this),
    };

    private void AddWindow(DesktopWindow window)
    {
        _windows.Add(window);
        _windowArea.AddChild(window);
        window.Focused += Focus;
        window.Closed += w => { _windows.Remove(w); SaveState(); };
        window.Changed += _ => SaveState();
        Focus(window);
    }

    private void Focus(DesktopWindow window)
    {
        if (!_windows.Contains(window)) return;
        _windows.Remove(window);
        _windows.Add(window);
        if (window.GetParent() == _windowArea) _windowArea.MoveChild(window, -1);
        if (window.Content is IFocusable f) f.FocusInput();
    }

    private void RefreshTaskbar()
    {
        if (_taskButtons.GetChildCount() == _windows.Count && _windows.Select((w, i) => ((Button)_taskButtons.GetChild(i)).Text == Caption(w)).All(x => x)) return;
        Ui.Clear(_taskButtons);
        foreach (var w in _windows.OrderBy(w => w.Id))
        {
            var window = w;
            var b = new Button { Text = Caption(w), Icon = Ui.Icon(w.PoppedOut ? "os/popout" : w.Icon), FocusMode = FocusModeEnum.None, ClipText = true, CustomMinimumSize = new Vector2(150, 0) };
            b.Pressed += () =>
            {
                if (window.Visible && _windows[^1] == window && !window.PoppedOut) window.Minimize();
                else window.Restore();
            };
            _taskButtons.AddChild(b);
        }
    }

    // Herausgelöst zeigt der Knopf das Icon os/popout statt des App-Icons; der Text wechselt mit, damit RefreshTaskbar neu baut.
    private static string Caption(DesktopWindow w) => $"{w.TitleText}{(w.PoppedOut ? " " : w.Minimized ? " _" : "")}";

    // ---------- Benachrichtigungen ----------

    public void Notify(string title, string text, string? app, bool critical = false, string? icon = null)
    {
        if (!_game.AdminPcOn || _notifications is null) return;
        icon ??= critical ? "alert/critical" : Apps.FirstOrDefault(a => a.Id == app).Icon ?? "alert/info";
        var box = new VBoxContainer();
        box.AddChild(Ui.IconLabel(icon, title, critical ? Ui.Red : Ui.Blue));
        box.AddChild(Ui.Label(text.Length > 140 ? text[..140] + " …" : text));
        var card = Ui.Card(critical ? new Color("ffe1dc") : Ui.Paper, box);
        card.CustomMinimumSize = new Vector2(340, 0);
        card.MouseFilter = MouseFilterEnum.Stop;
        card.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true }) return;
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
        GetTree().CreateTimer(critical ? 10 : 6).Timeout += () => { if (IsInstanceValid(card)) card.QueueFree(); };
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
        ((Wallpaper)_wallpaper).Index = _state.Wallpaper;
    }

    public void SaveState()
    {
        if (_windows.Count > 0 || _bootScreen is { Visible: false })
            _state.Windows = _windows.Select(w => new WindowState(w.Id, w.Position.X, w.Position.Y, w.Size.X, w.Size.Y, w.Minimized, w.Maximized,
                w.PoppedOut, w.Native?.CurrentScreen ?? -1, w.Native?.Position.X ?? 0, w.Native?.Position.Y ?? 0,
                w.Native?.Size.X ?? 0, w.Native?.Size.Y ?? 0)).ToList();
        using var file = FileAccess.Open(StatePath, FileAccess.ModeFlags.Write);
        file?.StoreString(JsonSerializer.Serialize(_state));
    }

    private void RestoreWindows()
    {
        if (_windows.Count > 0) return;
        var saved = _state.Windows;
        if (saved.Count == 0)
        {
            Open("konsole");
            return;
        }
        foreach (var s in saved)
        {
            var app = s.Id.Split('-')[0];
            if (Apps.All(a => a.Id != app)) continue;
            var window = Open(app);
            if (window is null) continue;
            window.Position = new Vector2(s.X, s.Y);
            window.Size = new Vector2(Mathf.Max(s.W, DesktopWindow.MinSize.X), Mathf.Max(s.H, DesktopWindow.MinSize.Y));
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
        public List<WindowState> Windows { get; set; } = [];
    }

    private sealed record WindowState(string Id, float X, float Y, float W, float H, bool Minimized, bool Maximized,
        bool PoppedOut, int Screen, int NX, int NY, int NW, int NH);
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
        switch (_index)
        {
            case 0: // Server mit Sonnenbrille
                DrawRect(new Rect2(Vector2.Zero, s), new Color("ffb347"));
                DrawCircle(new Vector2(s.X * 0.8f, s.Y * 0.25f), s.Y * 0.16f, Ui.Yellow);
                for (var i = 0; i < 12; i++)
                {
                    var a = i * Mathf.Tau / 12;
                    var c = new Vector2(s.X * 0.8f, s.Y * 0.25f);
                    DrawLine(c + Vector2.FromAngle(a) * s.Y * 0.19f, c + Vector2.FromAngle(a) * s.Y * 0.26f, Ui.Yellow, 6);
                }
                var box = new Rect2(s.X * 0.42f, s.Y * 0.42f, s.X * 0.22f, s.Y * 0.38f);
                DrawRect(box, new Color("6c7a89"));
                DrawRect(box, Ui.Ink, false, 6);
                for (var i = 1; i < 4; i++) DrawLine(new Vector2(box.Position.X, box.Position.Y + box.Size.Y * i / 4), new Vector2(box.End.X, box.Position.Y + box.Size.Y * i / 4), Ui.Ink, 3);
                var g = new Vector2(box.GetCenter().X, box.Position.Y + box.Size.Y * 0.12f);
                DrawRect(new Rect2(g.X - 60, g.Y - 14, 52, 28), Ui.Ink);
                DrawRect(new Rect2(g.X + 8, g.Y - 14, 52, 28), Ui.Ink);
                DrawLine(new Vector2(g.X - 8, g.Y - 6), new Vector2(g.X + 8, g.Y - 6), Ui.Ink, 4);
                DrawCircle(box.Position + new Vector2(18, box.Size.Y - 18), 7, Ui.Green);
                break;
            case 1: // Kabelsalat
                DrawRect(new Rect2(Vector2.Zero, s), new Color("4f7cac"));
                var rnd = new Random(7);
                Color[] colors = [Ui.Yellow, Ui.Orange, Ui.Green, Ui.Red, Ui.Paper];
                for (var i = 0; i < 9; i++)
                {
                    var pts = new Vector2[24];
                    var y = (float)rnd.NextDouble() * s.Y;
                    for (var k = 0; k < pts.Length; k++)
                        pts[k] = new Vector2(s.X * k / (pts.Length - 1), y + Mathf.Sin(k * 0.6f + i) * 60 + (float)rnd.NextDouble() * 20);
                    DrawPolyline(pts, Ui.Ink, 14, true);
                    DrawPolyline(pts, colors[i % colors.Length], 8, true);
                }
                break;
            default: // Nachtschicht
                DrawRect(new Rect2(Vector2.Zero, s), new Color("1e1b2e"));
                var stars = new Random(3);
                for (var i = 0; i < 80; i++) DrawCircle(new Vector2((float)stars.NextDouble() * s.X, (float)stars.NextDouble() * s.Y * 0.7f), 2, Ui.Paper);
                DrawCircle(new Vector2(s.X * 0.2f, s.Y * 0.2f), 50, Ui.Cream);
                DrawCircle(new Vector2(s.X * 0.2f + 22, s.Y * 0.2f - 10), 44, new Color("1e1b2e"));
                for (var i = 0; i < 5; i++)
                {
                    var r = new Rect2(s.X * (0.35f + i * 0.12f), s.Y * 0.55f, s.X * 0.08f, s.Y * 0.45f);
                    DrawRect(r, new Color("2c2a40"));
                    DrawRect(r, Ui.Ink, false, 4);
                    for (var k = 0; k < 6; k++) DrawCircle(r.Position + new Vector2(14, 20 + k * 30), 4, k % 3 == 0 ? Ui.Orange : Ui.Green);
                }
                break;
        }
        if (dim) DrawRect(new Rect2(Vector2.Zero, s), new Color(0, 0, 0, 0.35f));
    }
}
