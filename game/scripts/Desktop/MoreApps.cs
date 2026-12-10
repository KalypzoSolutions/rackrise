using Godot;
using RackRise.Sim.Customers;
using RackRise.Sim.Desktop;
using RackRise.Sim.Market;

namespace RackRise.Client.Desktop;

/// <summary>Übersicht (Regel 7): Kacheln für Geld, Anfragen, Alarme, Server, Lieferungen, Garage. Jede Kachel öffnet die passende App.</summary>
public partial class OverviewApp(Sim.Game game, GaragixDesktop desktop) : ListApp
{
    protected override double RefreshSeconds => 1;

    protected override string Signature =>
        $"{game.Wallet.Balance}/{game.Inquiries.Count}/{game.Contracts.Count(c => c.Status == ContractStatus.WaitingForProvisioning)}/" +
        $"{game.Alerts.Count(a => !a.Acknowledged)}/{string.Join(",", game.Servers.Select(s => $"{s.Name}{Led(s)}"))}/" +
        $"{game.Parcels.Count(p => !p.Delivered && !p.Cancelled)}/{(int)(game.HourOfDay * 4)}/{game.EarnedToday}/{game.Loans.Count}/{(int)game.RoomCelsius}/{game.TotalWatts / 50}";

    protected override void Build()
    {
        var minutes = (int)(game.HourOfDay * 60);
        var greeting = minutes < 11 * 60 ? "Guten Morgen" : minutes < 18 * 60 ? "Hallo" : "Guten Abend";
        List.AddChild(Ui.Title($"{greeting}, admin. Tag {game.Clock.Day}, {minutes / 60:00}:{minutes % 60:00}", 22));
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        List.AddChild(grid);

        var hours = game.Clock.SecondsUntilNextDay / Sim.Tuning.RealSecondsPerDay * 24;
        grid.AddChild(Tile("hud/money", "Kontostand", Ui.Euro(game.Wallet.Balance),
            $"Nächste Abrechnung um Mitternacht (in {hours:0} Std.)" + (game.Loans.Count > 0 ? $" · {game.Loans.Count} Kredit(e)" : ""),
            game.Wallet.Balance < 0 ? Ui.Red : Ui.Green, () => desktop.OpenUrl("sparschwein.gx")));

        var running = game.Contracts.Where(c => c.Status == ContractStatus.Active).ToList();
        grid.AddChild(Tile("app/contracts", "Aufträge", $"heute {Ui.Euro(game.EarnedToday)}",
            running.Count == 0 ? "Noch keiner läuft." : $"{running.Count} laufen · {Ui.Euro(running.Sum(c => c.WeeklyPriceEuro) / Sim.Tuning.DaysPerWeek)} pro Tag",
            running.Any(c => !game.IsOnline(c)) ? Ui.Red : Ui.Green, () => desktop.Open("auftraege")));

        var waiting = game.Contracts.Count(c => c.Status == ContractStatus.WaitingForProvisioning);
        grid.AddChild(Tile("app/mail", "Anfragen", $"{game.Inquiries.Count} neu",
            waiting > 0 ? $"{waiting} Auftrag/Aufträge warten aufs Bereitstellen!" : "Neue kommen jeden Morgen um 08:00.",
            waiting > 0 ? Ui.Orange : Ui.Blue, () => desktop.Open("briefkasten")));

        var open = game.Alerts.Where(a => !a.Acknowledged).ToList();
        grid.AddChild(Tile("app/watchdog", "Alarme", open.Count == 0 ? "alles ruhig" : $"{open.Count} offen",
            open.Count == 0 ? "Verdächtig ruhig." : open[^1].Text, open.Any(a => a.Critical) ? Ui.Red : open.Count > 0 ? Ui.Orange : Ui.Green,
            () => desktop.Open("wachhund")));

        var servers = new VBoxContainer();
        foreach (var s in game.Servers.Take(6))
        {
            var row = new HBoxContainer();
            row.AddChild(new ColorRect { Color = Led(s), CustomMinimumSize = new Vector2(12, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            row.AddChild(Ui.Label($"{s.Name} · {ServerListApp.StateText(s)}", wrap: false));
            servers.AddChild(row);
        }
        if (game.Servers.Count == 0) servers.AddChild(Ui.Label("Noch keiner. Ab an die Werkbank!", Ui.Muted));
        else if (game.Servers.Count > 6) servers.AddChild(Ui.Label($"… und {game.Servers.Count - 6} weitere", Ui.Muted));
        grid.AddChild(Tile("app/server_list", "Server", $"{game.Servers.Count(s => s.IsUp)} von {game.Servers.Count} laufen", null,
            Ui.Blue, () => desktop.Open("serverliste"), servers));

        var next = game.Parcels.Where(p => !p.Delivered && !p.Cancelled).OrderBy(p => p.ArriveAt).FirstOrDefault();
        grid.AddChild(Tile("os/delivery", "Lieferungen", next is null ? "nichts unterwegs" : next.Title,
            next is null ? "Lust auf Shopping? Bitbasar hat immer offen." : $"Von {next.From} · kommt {When(next.ArriveAt)}",
            Ui.Blue, () => desktop.OpenUrl(next is null ? "bitbasar.gx" : "bitbasar.gx/kaeufe")));

        grid.AddChild(Tile("alert/temperature", "Garage", $"{game.RoomCelsius:0.0} °C",
            $"{game.TotalWatts} von {Sim.Tuning.FuseLimitWatts} W" + (game.FuseTripped ? " · SICHERUNG RAUS" : ""),
            game.RoomCelsius > Sim.Tuning.TemperatureAlertCelsius || game.FuseTripped ? Ui.Red : Ui.Green, () => desktop.Open("wachhund")));
    }

    private string When(double day)
    {
        var d = (int)Math.Floor(day) + 1;
        var minutes = (int)((day - Math.Floor(day)) * 24 * 60);
        return d == game.Clock.Day ? $"heute {minutes / 60:00}:{minutes % 60:00}" : d == game.Clock.Day + 1 ? $"morgen {minutes / 60:00}:{minutes % 60:00}" : $"Tag {d}";
    }

    private static Color Led(Sim.Servers.Server s) =>
        s.HasBrokenPart || s.IsPoweredOn && !s.IsBooting && !s.IsUp ? Ui.Red : s.IsDegraded || s.IsBooting ? Ui.Orange : s.IsUp ? Ui.Green : new Color("9a96a8");

    private static Control Tile(string icon, string title, string big, string? small, Color accent, Action open, Control? extra = null)
    {
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddChild(Ui.IconLabel(icon, title, Ui.Muted, 28));
        var value = Ui.Title(big, 26);
        value.AddThemeColorOverride("font_color", accent);
        value.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        box.AddChild(value);
        if (small is not null) box.AddChild(Ui.Label(small, Ui.Muted));
        if (extra is not null) box.AddChild(extra);
        SetIgnore(box);
        var card = new PanelContainer { CustomMinimumSize = new Vector2(270, 150), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = "Klick öffnet" };
        var normal = Ui.Box(Ui.Paper, border: 3, radius: 12, shadow: 4, pad: 14);
        var hover = Ui.Box(Ui.Yellow.Lightened(0.55f), border: 3, radius: 12, shadow: 6, pad: 14);
        card.AddThemeStyleboxOverride("panel", normal);
        card.MouseEntered += () => card.AddThemeStyleboxOverride("panel", hover);
        card.MouseExited += () => card.AddThemeStyleboxOverride("panel", normal);
        card.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) open(); };
        card.AddChild(box);
        return card;
    }

    private static void SetIgnore(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Control c) c.MouseFilter = MouseFilterEnum.Ignore;
            SetIgnore(child);
        }
    }
}

/// <summary>Dateien (Regel 8): Ordner des Admin-PCs wie im gewohnten Datei-Explorer. Doppelklick öffnet Ordner oder Datei im Editor.</summary>
public partial class FilesApp(Sim.Game game, GaragixDesktop desktop) : VBoxContainer
{
    private string _path = Sim.Game.AdminHome;
    private readonly Stack<string> _back = new();
    private LineEdit _address = null!;
    private ItemList _items = null!;
    private Label _status = null!;
    private Button _backButton = null!;
    private List<string> _shownPaths = [];
    private string _signature = "";

    public override void _Ready()
    {
        var bar = new HBoxContainer();
        _backButton = IconButton("web/back", "Zurück", GoBack);
        bar.AddChild(_backButton);
        var up = Ui.Button("Nach oben", () => { if (_path != "/") Navigate(Parent(_path)); });
        up.TooltipText = "Übergeordneter Ordner";
        bar.AddChild(up);
        _address = new LineEdit { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _address.TextSubmitted += t => Navigate(t.Trim().Length == 0 ? Sim.Game.AdminHome : t.Trim().TrimEnd('/'));
        bar.AddChild(_address);
        bar.AddChild(Ui.Button("Neues Dokument", () => desktop.Open("editor", newWindow: true), icon: "app/editor"));
        AddChild(bar);

        var split = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(split);
        var nav = new VBoxContainer { CustomMinimumSize = new Vector2(180, 0) };
        nav.AddChild(Ui.Label("Schnellzugriff", Ui.Muted));
        foreach (var (name, path) in new[] { ("admin", Sim.Game.AdminHome), ("Dokumente", Sim.Game.DocumentsFolder), ("Downloads", Sim.Game.AdminHome + "/Downloads") })
        {
            var target = path;
            var b = Ui.Button(name, () => Navigate(target), icon: "os/folder");
            b.Alignment = HorizontalAlignment.Left;
            nav.AddChild(b);
        }
        var trash = Ui.Button("Papierkorb", () => desktop.Open("papierkorb"), icon: "app/trash");
        trash.Alignment = HorizontalAlignment.Left;
        nav.AddChild(trash);
        split.AddChild(nav);

        _items = new ItemList
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
            MaxColumns = 0, IconMode = ItemList.IconModeEnum.Top, FixedColumnWidth = 120, FixedIconSize = new Vector2I(48, 48),
            SameColumnWidth = true, AllowRmbSelect = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MaxTextLines = 2,
        };
        _items.AddThemeStyleboxOverride("panel", Ui.Box(Colors.White, border: 2, radius: 8, shadow: 0, pad: 8));
        _items.AddThemeStyleboxOverride("selected", Ui.Box(new Color(Ui.Blue, 0.25f), border: 2, radius: 6, borderColor: Ui.Blue, shadow: 0, pad: 2));
        _items.AddThemeStyleboxOverride("selected_focus", Ui.Box(new Color(Ui.Blue, 0.3f), border: 2, radius: 6, borderColor: Ui.Blue, shadow: 0, pad: 2));
        _items.AddThemeStyleboxOverride("hovered", Ui.Box(new Color(Ui.Yellow, 0.35f), border: 0, radius: 6, shadow: 0, pad: 2));
        _items.AddThemeColorOverride("font_color", Ui.Ink);
        _items.AddThemeColorOverride("font_selected_color", Ui.Ink);
        _items.AddThemeColorOverride("font_hovered_color", Ui.Ink);
        _items.ItemActivated += i => Activate(_shownPaths[(int)i]);
        _items.ItemClicked += (i, at, button) => { if (button == (long)MouseButton.Right) ItemMenu(_shownPaths[(int)i]); };
        split.AddChild(_items);

        _status = Ui.Label("", Ui.Muted);
        AddChild(_status);
        Navigate(Sim.Game.AdminHome, remember: false);
    }

    private static Button IconButton(string icon, string tooltip, Action action)
    {
        var b = Ui.Button("", action, icon: icon);
        b.TooltipText = tooltip;
        if (b.Icon is null) b.Text = tooltip;
        return b;
    }

    public override void _Process(double delta)
    {
        // Neue Dokumente oder Lieferscheine: Ansicht nachziehen
        var signature = $"{game.Documents.Count}/{string.Join(",", game.Documents.Keys)}/{game.Parcels.Count(p => p.Delivered)}/{game.LastStatement?.Week}";
        if (signature != _signature)
        {
            _signature = signature;
            ShowFolder();
        }
    }

    private void Navigate(string path, bool remember = true)
    {
        var files = game.AdminFiles();
        if (!files.TryGetValue(path, out var content))
        {
            _status.Text = $"„{path}“ gibt es nicht. Vielleicht im anderen Paralleluniversum.";
            _address.Text = _path;
            return;
        }
        if (content is not null)
        {
            desktop.OpenFile(path);
            return;
        }
        if (remember && path != _path) _back.Push(_path);
        _path = path;
        ShowFolder();
    }

    private void GoBack()
    {
        if (_back.Count > 0) Navigate(_back.Pop(), remember: false);
    }

    /// <summary>Daumentaste zurück (D-024); false, wenn es nichts gibt.</summary>
    public bool NavigateBack()
    {
        if (_back.Count == 0) return false;
        GoBack();
        return true;
    }

    private void ShowFolder()
    {
        if (_items is null) return;
        var files = game.AdminFiles();
        if (!files.ContainsKey(_path)) _path = Sim.Game.AdminHome;
        _address.Text = _path;
        _backButton.Disabled = _back.Count == 0;
        var prefix = _path == "/" ? "/" : _path + "/";
        var children = files.Where(f => f.Key.StartsWith(prefix) && f.Key != _path && !f.Key[prefix.Length..].Contains('/'))
            .OrderBy(f => f.Value is not null).ThenBy(f => f.Key, StringComparer.OrdinalIgnoreCase).ToList();
        _items.Clear();
        _shownPaths = children.Select(f => f.Key).ToList();
        foreach (var (path, content) in children)
        {
            var name = path[prefix.Length..];
            var i = _items.AddItem(name, Ui.Icon(content is null ? "os/folder" : "os/file", 48));
            _items.SetItemTooltip(i, content is null ? "Ordner" : $"Textdatei · {Math.Max(1, content.Length / 1024)} KB");
        }
        _status.Text = $"{children.Count} Elemente · {(_path.StartsWith(Sim.Game.DocumentsFolder) ? "eigene Dateien (bearbeitbar)" : "nur lesen")}";
    }

    private void Activate(string path)
    {
        if (game.AdminFiles().TryGetValue(path, out var content) && content is null) Navigate(path);
        else desktop.OpenFile(path);
    }

    private void ItemMenu(string path)
    {
        var name = path[(path.LastIndexOf('/') + 1)..];
        var own = Parent(path) == Sim.Game.DocumentsFolder && game.Documents.ContainsKey(name);
        var items = new List<GaragixDesktop.MenuItem> { new("Öffnen", null, () => Activate(path)) };
        if (own) items.Add(new("Löschen", null, () =>
        {
            if (!game.Execute(new Sim.DeleteDocument(name)).Ok) return;
            ShowFolder();
            _status.Text = $"{name} gelöscht. Ganz ohne Papierkorb. Mutig.";
        }));
        desktop.ShowMenuAtMouse(items);
    }

    private static string Parent(string path)
    {
        var i = path.LastIndexOf('/');
        return i <= 0 ? "/" : path[..i];
    }
}

/// <summary>Editor (Regel 8): Textdatei öffnen, bearbeiten, speichern. Eigene Dateien liegen in „Dokumente“; andere sind schreibgeschützt.</summary>
public partial class EditorApp(Sim.Game game) : VBoxContainer, IFocusable
{
    private TextEdit _text = null!;
    private LineEdit _name = null!;
    private Label _status = null!;
    private string _saved = "";
    private bool _readOnly;

    /// <summary>Pfad der offenen Datei, null = neues Dokument.</summary>
    public string? Path { get; private set; }

    public event Action<string>? TitleChanged;

    public override void _Ready()
    {
        var bar = new HBoxContainer();
        bar.AddChild(Ui.Label("Name:", Ui.Muted, wrap: false));
        _name = new LineEdit { Text = "Notiz", CustomMinimumSize = new Vector2(200, 0) };
        _name.TextSubmitted += _ => Save();
        bar.AddChild(_name);
        bar.AddChild(Ui.Button("Speichern", Save, icon: "hud/save"));
        bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        bar.AddChild(Ui.Button("Neu", NewDocument, icon: "app/editor"));
        AddChild(bar);

        _text = new TextEdit { SizeFlagsVertical = SizeFlags.ExpandFill, WrapMode = TextEdit.LineWrappingMode.Boundary, PlaceholderText = "Hier tippen. Ideen, Passwörter (bitte nicht), Einkaufsliste …" };
        _text.AddThemeFontOverride("font", Ui.Mono);
        _text.AddThemeStyleboxOverride("normal", Ui.Box(Colors.White, border: 2, radius: 6, shadow: 0, pad: 10));
        _text.AddThemeStyleboxOverride("focus", Ui.Box(Colors.White, border: 2, radius: 6, borderColor: Ui.Blue, shadow: 0, pad: 10));
        _text.AddThemeStyleboxOverride("read_only", Ui.Box(new Color("f2efe6"), border: 2, radius: 6, shadow: 0, pad: 10));
        _text.AddThemeColorOverride("font_color", Ui.Ink);
        _text.AddThemeColorOverride("font_readonly_color", Ui.Ink);
        _text.TextChanged += UpdateTitle;
        _text.CaretChanged += UpdateStatus;
        _text.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.S, CtrlPressed: true })
            {
                Save();
                _text.AcceptEvent();
            }
        };
        AddChild(_text);
        _status = Ui.Label("", Ui.Muted);
        AddChild(_status);
        UpdateTitle();
        UpdateStatus();
    }

    public void FocusInput() => _text.CallDeferred(Control.MethodName.GrabFocus);

    /// <summary>Datei laden (Pfad aus game.AdminFiles()).</summary>
    public void Load(string path)
    {
        if (!game.AdminFiles().TryGetValue(path, out var content) || content is null) return;
        Path = path;
        var name = path[(path.LastIndexOf('/') + 1)..];
        _readOnly = !(path == $"{Sim.Game.DocumentsFolder}/{name}" && game.Documents.ContainsKey(name));
        _name.Text = _readOnly ? name.Replace(".txt", "") + " (Kopie)" : name;
        _text.Text = content;
        _text.Editable = !_readOnly;
        _saved = content;
        UpdateTitle();
        UpdateStatus();
    }

    private void NewDocument()
    {
        Path = null;
        _readOnly = false;
        _text.Editable = true;
        _text.Text = "";
        _saved = "";
        _name.Text = "Notiz";
        UpdateTitle();
        UpdateStatus();
    }

    private void Save()
    {
        var own = Path is { } p && !_readOnly && p.StartsWith(Sim.Game.DocumentsFolder + "/") ? p[(Sim.Game.DocumentsFolder.Length + 1)..] : null;
        var result = game.Execute(new Sim.SaveDocument(_name.Text, _text.Text, Replacing: own));
        if (!result.Ok)
        {
            _status.Text = result.Reason!;
            _status.Modulate = Ui.Bad;
            return;
        }
        Path = $"{Sim.Game.DocumentsFolder}/{result.Value}";
        _name.Text = result.Value!;
        _readOnly = false;
        _text.Editable = true;
        _saved = _text.Text;
        Sfx.Play("click", -14);
        UpdateTitle();
        _status.Modulate = Ui.Good;
        _status.Text = $"Gespeichert unter Dokumente/{result.Value}";
    }

    private void UpdateTitle()
    {
        var name = Path is null ? "Unbenannt" : Path[(Path.LastIndexOf('/') + 1)..];
        var dirty = !_readOnly && _text.Text != _saved;
        TitleChanged?.Invoke($"{(dirty ? "*" : "")}{name} – Editor");
    }

    private void UpdateStatus()
    {
        _status.Modulate = Colors.White;
        _status.Text = _readOnly
            ? "Schreibgeschützt. „Speichern“ legt eine Kopie in Dokumente an."
            : $"Zeile {_text.GetCaretLine() + 1}, Spalte {_text.GetCaretColumn() + 1} · Strg+S speichert";
    }
}

/// <summary>Rechner (Regel 8): Logik in RackRise.Sim.Desktop.Calculator, hier nur Tasten und Tastatur.</summary>
public partial class CalculatorApp : VBoxContainer, IFocusable
{
    private readonly Calculator _calc = new();
    private Label _expression = null!;
    private Label _display = null!;

    public override void _Ready()
    {
        FocusMode = FocusModeEnum.All;
        var screen = new VBoxContainer();
        _expression = new Label { HorizontalAlignment = HorizontalAlignment.Right };
        _expression.AddThemeColorOverride("font_color", Ui.Muted);
        _display = new Label { HorizontalAlignment = HorizontalAlignment.Right, ClipText = true };
        _display.AddThemeFontSizeOverride("font_size", 40);
        screen.AddChild(_expression);
        screen.AddChild(_display);
        AddChild(Ui.Card(Colors.White, screen));

        var grid = new GridContainer { Columns = 4, SizeFlagsVertical = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        string[] keys = ["%", "CE", "C", "⌫", "7", "8", "9", "/", "4", "5", "6", "*", "1", "2", "3", "-", "±", "0", ",", "+"];
        foreach (var key in keys) grid.AddChild(KeyButton(key));
        AddChild(grid);
        var equals = KeyButton("=");
        equals.SizeFlagsVertical = SizeFlags.Fill;
        equals.CustomMinimumSize = new Vector2(0, 52);
        equals.AddThemeStyleboxOverride("normal", Ui.Box(Ui.Orange, radius: 10, pad: 8));
        AddChild(equals);
        ShowDisplay();
    }

    private Button KeyButton(string key)
    {
        var label = key switch { "*" => "×", "/" => "÷", "-" => "−", _ => key };
        var b = new Button { Text = label, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 44) };
        b.AddThemeFontSizeOverride("font_size", 22);
        var digit = key.Length == 1 && char.IsAsciiDigit(key[0]);
        b.AddThemeStyleboxOverride("normal", Ui.Box(digit ? Colors.White : Ui.Cream, radius: 10, pad: 8));
        b.Pressed += () => Press(key);
        return b;
    }

    public void FocusInput() => CallDeferred(Control.MethodName.GrabFocus);

    private void Press(string key)
    {
        _calc.Press(key);
        ShowDisplay();
        GrabFocus();
    }

    private void ShowDisplay()
    {
        _display.Text = _calc.Display;
        _display.AddThemeFontSizeOverride("font_size", _calc.Display.Length > 14 ? 22 : 40);
        _expression.Text = _calc.Expression;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true } k) return;
        var key = k.Keycode switch
        {
            >= Key.Key0 and <= Key.Key9 when !k.ShiftPressed => ((char)('0' + (k.Keycode - Key.Key0))).ToString(),
            >= Key.Kp0 and <= Key.Kp9 => ((char)('0' + (k.Keycode - Key.Kp0))).ToString(),
            Key.Plus or Key.KpAdd => "+",
            Key.Minus or Key.KpSubtract => "-",
            Key.Asterisk or Key.KpMultiply => "*",
            Key.Slash or Key.KpDivide => "/",
            Key.Key7 when k.ShiftPressed => "/",
            Key.Key0 when k.ShiftPressed => "=",
            Key.Comma or Key.Period or Key.KpPeriod => ",",
            Key.Enter or Key.KpEnter or Key.Equal => "=",
            Key.Backspace => "⌫",
            Key.Delete => "CE",
            Key.Escape => "C",
            Key.Percent => "%",
            _ => null,
        };
        if (k.Unicode == '+') key = "+";
        else if (k.Unicode == '*') key = "*";
        if (key is null) return;
        Press(key);
        AcceptEvent();
    }
}

/// <summary>Task-Manager (Regel 8): Prozesse des Admin-PCs (offene Fenster) und eine Leistungsliste der Server.</summary>
public partial class TaskManagerApp(Sim.Game game, GaragixDesktop desktop) : VBoxContainer
{
    private static readonly (string Name, double Cpu, int Ram)[] Background =
        [("Garagix-Desktop", 2, 180), ("Kaffee-Dienst", 0.4, 12), ("Druckerwarteschlange (kein Drucker)", 0, 4), ("Updater (sucht seit 2019)", 1.5, 64)];

    private Tree _processes = null!;
    private Tree _servers = null!;
    private Label _message = null!;
    private double _timer;

    public override void _Ready()
    {
        var tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(tabs);

        var processPage = new VBoxContainer { Name = "Prozesse" };
        _processes = NewTree(["Name", "CPU", "Arbeitsspeicher"]);
        processPage.AddChild(_processes);
        var row = new HBoxContainer();
        _message = Ui.Label("", Ui.Muted);
        _message.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(_message);
        row.AddChild(Ui.Button("Task beenden", EndTask, icon: "os/close"));
        processPage.AddChild(row);
        tabs.AddChild(processPage);

        var serverPage = new VBoxContainer { Name = "Server" };
        _servers = NewTree(["Server", "Status", "CPU", "Temperatur", "Strom"]);
        _servers.ItemActivated += () => { if (_servers.GetSelected() is { } item) desktop.OpenConsoleFor(item.GetText(0)); };
        serverPage.AddChild(_servers);
        serverPage.AddChild(Ui.Label("Doppelklick öffnet eine Konsole mit ssh.", Ui.Muted));
        tabs.AddChild(serverPage);
        Refresh();
    }

    private static Tree NewTree(string[] columns)
    {
        var tree = new Tree { SizeFlagsVertical = SizeFlags.ExpandFill, Columns = columns.Length, ColumnTitlesVisible = true, HideRoot = true, SelectMode = Tree.SelectModeEnum.Row };
        tree.AddThemeStyleboxOverride("panel", Ui.Box(Colors.White, border: 2, radius: 8, shadow: 0, pad: 6));
        tree.AddThemeColorOverride("font_color", Ui.Ink);
        tree.AddThemeColorOverride("font_selected_color", Ui.Ink);
        tree.AddThemeColorOverride("title_button_color", Ui.Ink);
        tree.AddThemeStyleboxOverride("selected", Ui.Box(new Color(Ui.Blue, 0.25f), border: 0, radius: 4, shadow: 0, pad: 2));
        tree.AddThemeStyleboxOverride("selected_focus", Ui.Box(new Color(Ui.Blue, 0.3f), border: 0, radius: 4, shadow: 0, pad: 2));
        for (var i = 0; i < columns.Length; i++)
        {
            tree.SetColumnTitle(i, columns[i]);
            tree.SetColumnExpand(i, i == 0);
            if (i > 0) tree.SetColumnCustomMinimumWidth(i, 120);
        }
        tree.CreateItem();
        return tree;
    }

    public override void _Process(double delta)
    {
        if ((_timer -= delta) > 0) return;
        _timer = 1;
        Refresh();
    }

    private void Refresh()
    {
        var selected = _processes.GetSelected()?.GetText(0);
        var root = _processes.GetRoot();
        foreach (var child in root.GetChildren()) child.Free();
        var t = Time.GetTicksMsec() / 1000.0;
        foreach (var w in desktop.Windows)
        {
            var seed = w.Id.Aggregate(0, (h, c) => h * 31 + c) & 0xffff;
            var cpu = Math.Max(0, (seed % 7) * 0.6 + Math.Sin(t * 0.7 + seed) * 1.5 + (w.Visible ? 2 : 0));
            Add(root, w.TitleText, $"{cpu:0.0} %", $"{60 + seed % 300} MB", w.Icon, w.Id);
        }
        foreach (var (name, cpu, ram) in Background)
            Add(root, name, $"{Math.Max(0, cpu + Math.Sin(t + ram) * 0.4):0.0} %", $"{ram} MB", "os/logo", null);
        if (selected is not null)
            foreach (var item in root.GetChildren())
                if (item.GetText(0) == selected) item.Select(0);

        var sroot = _servers.GetRoot();
        foreach (var child in sroot.GetChildren()) child.Free();
        foreach (var s in game.Servers)
        {
            var item = sroot.CreateChild();
            item.SetText(0, s.Name);
            item.SetIcon(0, Ui.Icon("app/server_list", 18));
            item.SetText(1, ServerListApp.StateText(s));
            item.SetText(2, s.IsUp ? $"{game.CpuLoadPercent(s):0} %" : "–");
            item.SetText(3, s.IsPoweredOn ? $"{game.CpuCelsius(s):0} °C" : "–");
            item.SetText(4, $"{s.LoadWatts} W");
        }
    }

    private static void Add(TreeItem root, string name, string cpu, string ram, string icon, string? windowId)
    {
        var item = root.CreateChild();
        item.SetText(0, name);
        item.SetIcon(0, Ui.Icon(icon, 18));
        item.SetText(1, cpu);
        item.SetText(2, ram);
        item.SetMetadata(0, windowId ?? "");
    }

    private void EndTask()
    {
        if (_processes.GetSelected() is not { } item)
        {
            _message.Text = "Erst einen Prozess auswählen.";
            return;
        }
        var id = item.GetMetadata(0).AsString();
        if (id.Length == 0)
        {
            _message.Text = $"„{item.GetText(0)}“ lässt sich nicht beenden. Es ist zu tief im System verwurzelt.";
            return;
        }
        if (desktop.Windows.FirstOrDefault(w => w.Id == id) is { } w)
        {
            w.Close();
            _message.Text = $"{item.GetText(0)} beendet.";
            Refresh();
        }
    }
}
