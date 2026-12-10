using Godot;

namespace RackRise.Client;

/// <summary>Was das Menü „Zusammen spielen“ braucht. Host und Join geben bei Fehlern eine Meldung zurück, sonst null.</summary>
public sealed record CoopActions(Func<string?> Status, Func<string, string, string?> Host, Func<string, string, string, string?> Join, Action Leave);

/// <summary>Esc-Menü: Weiter, Speichern, Einstellungen, Zusammen spielen, Neues Spiel, Beenden. Allein steht dabei die Zeit still.</summary>
public partial class PauseMenu : Control
{
    private readonly Action _resume;
    private readonly Action _save;
    private readonly Action _newGame;
    private readonly Action _quit;
    private readonly CoopActions _coop;
    private Button _newGameButton = null!;
    private bool _confirmNewGame;
    private bool _settingsOpen;
    private bool _coopOpen;
    private string? _coopError;
    private int _settingsTab;

    public PauseMenu(Action resume, Action save, Action newGame, Action quit, CoopActions coop)
    {
        (_resume, _save, _newGame, _quit, _coop) = (resume, save, newGame, quit, coop);
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        Build();
    }

    /// <summary>Esc in den Einstellungen geht zurück zur Pause. false = Menü ist schon auf der ersten Seite.</summary>
    public bool Back()
    {
        if (!_settingsOpen && !_coopOpen) return false;
        ShowPage(settings: false);
        return true;
    }

    private void ShowCoop(string? error = null)
    {
        (_coopError, _settingsOpen, _coopOpen, _confirmNewGame) = (error, false, true, false);
        Ui.Clear(this);
        Build();
    }

    public void ShowPage(bool settings, int? tab = null)
    {
        _settingsOpen = settings;
        _coopOpen = false;
        _settingsTab = tab ?? _settingsTab;
        _confirmNewGame = false; // Rückfrage für „Neues Spiel“ gilt nach dem Neuaufbau wieder
        Ui.Clear(this);
        Build();
    }

    private void Build()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.55f), AnchorRight = 1, AnchorBottom = 1 });
        if (_settingsOpen) BuildSettings();
        else if (_coopOpen) BuildCoop();
        else BuildMain();
    }

    private void BuildCoop()
    {
        var (root, box) = Ui.Dialog("Zusammen spielen", 460);
        AddChild(root);
        if (_coop.Status() is { } status)
        {
            box.AddChild(Ui.Label(status));
            box.AddChild(Ui.Button("Sitzung verlassen", () => { _coop.Leave(); ShowPage(settings: false); }, icon: "os/shutdown"));
        }
        else
        {
            var name = new LineEdit { Text = Coop.Name, PlaceholderText = "Dein Name", MaxLength = 16 };
            box.AddChild(Ui.Label("Dein Name"));
            box.AddChild(name);
            var password = new LineEdit { Text = Coop.Password, PlaceholderText = "Passwort (empfohlen, sonst kommt jeder rein)", Secret = true };
            box.AddChild(password);
            box.AddChild(Ui.Button("Sitzung hosten", () => ShowCoop(_coop.Host(name.Text, password.Text))));
            box.AddChild(Ui.Label($"Dein Spielstand ist die gemeinsame Garage. Mitspieler brauchen deine IP-Adresse; übers Internet Port {Sim.Net.HostSession.DefaultPort} (TCP) im Router freigeben.", Ui.Muted));
            var ip = new LineEdit { Text = Coop.LastHost, PlaceholderText = "IP-Adresse des Hosts, z. B. 192.168.1.20" };
            box.AddChild(ip);
            box.AddChild(Ui.Button("Beitreten", () => ShowCoop(_coop.Join(ip.Text.Trim(), name.Text, password.Text))));
            box.AddChild(Ui.Label("Beim Beitreten spielst du in der Garage des Hosts. Dein eigener Spielstand bleibt unangetastet.", Ui.Muted));
        }
        if (_coopError is not null) box.AddChild(Ui.Label(_coopError, Ui.Bad));
        box.AddChild(Ui.KeyHint("Esc", "zurück"));
        box.AddChild(Ui.Button("Zurück", () => ShowPage(settings: false)));
    }

    private void BuildMain()
    {
        var (root, box) = Ui.Dialog(_coop.Status() is null ? "Pause" : "Menü (die Zeit läuft weiter)", 360);
        AddChild(root);
        box.AddChild(Ui.Button("Weiter", _resume));
        box.AddChild(Ui.Button("Speichern", _save, icon: "hud/save"));
        box.AddChild(Ui.Button("Einstellungen", () => ShowPage(settings: true), icon: "app/settings"));
        box.AddChild(Ui.Button(_coop.Status() is null ? "Zusammen spielen" : "Mitspieler", () => ShowCoop()));
        _newGameButton = Ui.Button("Neues Spiel", OnNewGame);
        box.AddChild(_newGameButton);
        box.AddChild(Ui.Button("Speichern und beenden", _quit, icon: "os/shutdown"));
        box.AddChild(Ui.Label("Das Spiel speichert auch automatisch alle 30 Sekunden.", Ui.Muted));
    }

    private void BuildSettings()
    {
        var (root, box) = Ui.Dialog("Einstellungen", 560);
        AddChild(root);
        var tabs = new TabContainer();
        box.AddChild(tabs);
        AddTab(tabs, "Grafik", "settings/graphics", GraphicsTab());
        AddTab(tabs, "Steuerung", "settings/controls", ControlsTab());
        AddTab(tabs, "Ton", "settings/audio", AudioTab());
        tabs.CurrentTab = _settingsTab;
        tabs.TabChanged += i => _settingsTab = (int)i;
        box.AddChild(Ui.KeyHint("Esc", "zurück"));
        box.AddChild(Ui.Button("Zurück", () => ShowPage(settings: false)));
    }

    private static void AddTab(TabContainer tabs, string name, string icon, Control page)
    {
        page.Name = name;
        tabs.AddChild(page);
        tabs.SetTabIcon(tabs.GetTabCount() - 1, Ui.Icon(icon));
    }

    private VBoxContainer GraphicsTab()
    {
        var box = new VBoxContainer();
        box.AddChild(Choice("Kantenglättung", GraphicsSettings.MsaaNames, GraphicsSettings.Msaa, i => GraphicsSettings.Msaa = i));
        box.AddChild(Choice("Schatten", GraphicsSettings.ShadowNames, GraphicsSettings.Shadows, i => GraphicsSettings.Shadows = i));
        box.AddChild(Choice("Licht & Spiegelungen", GraphicsSettings.QualityNames, GraphicsSettings.Quality, i => GraphicsSettings.Quality = i));
        box.AddChild(Toggle("Vollbild", GraphicsSettings.Fullscreen, on => GraphicsSettings.Fullscreen = on));
        box.AddChild(Ui.Button("Grafik niedrig (schwacher Rechner)", () =>
        {
            Change(GraphicsSettings.Low);
            ShowPage(settings: true); // Auswahl neu anzeigen
        }));
        return box;
    }

    private VBoxContainer ControlsTab()
    {
        var box = new VBoxContainer();
        box.AddChild(Slider("Maus-Empfindlichkeit", 0.25, 3, 0.05, GraphicsSettings.MouseSensitivity,
            v => $"{v:0.00}×", v => GraphicsSettings.MouseSensitivity = (float)v));
        box.AddChild(Toggle("Y umkehren", GraphicsSettings.InvertY, on => GraphicsSettings.InvertY = on));
        box.AddChild(Ui.Label("Gilt beim Umschauen im Gehen und in der Nahansicht an der Werkbank.", Ui.Muted));
        box.AddChild(Toggle("Hinweise mit Maussymbolen", GraphicsSettings.MouseHints, on => GraphicsSettings.MouseHints = on));
        box.AddChild(Ui.Label("Zeigt „Linksklick“ statt „E“, wo es einen Maus-Weg gibt (D-024).", Ui.Muted));

        // Tastenbelegung: Klick auf eine Taste, dann die neue drücken (Esc bricht ab)
        var list = new VBoxContainer();
        foreach (var area in Controls.All.GroupBy(a => a.Area))
        {
            list.AddChild(Ui.Title(area.Key, 18));
            foreach (var action in area)
            {
                var row = new HBoxContainer();
                var name = Ui.Label(action.Name, wrap: false);
                name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                row.AddChild(name);
                row.AddChild(Ui.Label(Ui.IsMouseToken(action.Mouse) ? "" : action.Mouse, Ui.Muted, wrap: false));
                if (Ui.IsMouseToken(action.Mouse)) row.AddChild(Ui.Key(action.Mouse));
                var key = new Button { Text = Controls.KeyText(action.Id), CustomMinimumSize = new Vector2(120, 0), ToggleMode = true };
                key.Pressed += () => Listen(action.Id, key);
                row.AddChild(key);
                list.AddChild(row);
            }
        }
        var scroll = Ui.Scroll(list);
        scroll.CustomMinimumSize = new Vector2(0, 170);
        box.AddChild(scroll);
        box.AddChild(Ui.Button("Standardbelegung", () =>
        {
            Controls.ResetAll();
            ShowPage(settings: true);
        }));
        return box;
    }

    private string? _listening;
    private Button? _listenButton;

    private void Listen(string id, Button button)
    {
        if (_listenButton is not null && _listenButton != button) _listenButton.ButtonPressed = false;
        _listening = id;
        _listenButton = button;
        button.Text = "Taste drücken …";
    }

    public override void _Input(InputEvent e)
    {
        if (_listening is null || e is not InputEventKey { Pressed: true, Echo: false } key) return;
        GetViewport().SetInputAsHandled(); // weder Esc-Menü noch Spiel bekommt die Taste
        if (key.Keycode != Key.Escape) Controls.Bind(_listening, key.Keycode);
        _listenButton!.ButtonPressed = false;
        _listenButton.Text = Controls.KeyText(_listening);
        _listening = null;
        _listenButton = null;
    }

    private VBoxContainer AudioTab()
    {
        var box = new VBoxContainer();
        box.AddChild(Slider("Lautstärke", 0, 100, 5, GraphicsSettings.Volume,
            v => v == 0 ? "stumm" : $"{v:0} %", v => GraphicsSettings.Volume = (int)v));
        return box;
    }

    private void Change(Action set)
    {
        set();
        GraphicsSettings.Apply(GetViewport());
        GraphicsSettings.Save();
    }

    private Control Toggle(string label, bool on, Action<bool> set)
    {
        var check = new CheckButton { Text = label, ButtonPressed = on };
        check.Toggled += value => Change(() => set(value));
        return check;
    }

    private Control Choice(string label, string[] names, int selected, Action<int> set)
    {
        var row = new HBoxContainer();
        row.AddChild(Ui.Label(label, wrap: false));
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var options = new OptionButton();
        foreach (var name in names) options.AddItem(name);
        options.Selected = selected;
        options.ItemSelected += i => Change(() => set((int)i));
        row.AddChild(options);
        return row;
    }

    private Control Slider(string label, double min, double max, double step, double value, Func<double, string> format, Action<double> set)
    {
        var row = new HBoxContainer();
        row.AddChild(Ui.Label(label, wrap: false));
        var slider = new HSlider
        {
            MinValue = min, MaxValue = max, Step = step, Value = value,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(160, 0),
        };
        var shown = Ui.Label(format(value), wrap: false);
        shown.CustomMinimumSize = new Vector2(64, 0);
        slider.ValueChanged += v =>
        {
            shown.Text = format(v);
            set(v);
            GraphicsSettings.ApplyVolume(); // ohne volles Apply: das baut bei jedem Schritt den Schatten-Atlas neu
            GraphicsSettings.Save(); // kleine Datei, auch beim Ziehen billig
        };
        row.AddChild(slider);
        row.AddChild(shown);
        return row;
    }

    private void OnNewGame()
    {
        if (!_confirmNewGame)
        {
            _confirmNewGame = true;
            _newGameButton.Text = "Wirklich? Der Spielstand ist dann weg!";
            _newGameButton.Modulate = Ui.Bad;
            return;
        }
        _newGame();
    }
}
