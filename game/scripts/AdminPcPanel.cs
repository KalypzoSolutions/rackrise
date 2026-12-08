using Godot;
using RackRise.Sim.Customers;

namespace RackRise.Client;

/// <summary>Admin-PC: Konsole, Postfach (Kunden) und Server-Übersicht mit Klick-Weg (D-002).</summary>
public partial class AdminPcPanel : Control
{
    private readonly Sim.Game _game;
    private readonly List<string> _history = [];
    private int _historyIndex;
    private TabContainer _tabs = null!;
    private RichTextLabel _log = null!;
    private Label _prompt = null!;
    private LineEdit _input = null!;
    private VBoxContainer _mail = null!;
    private VBoxContainer _servers = null!;
    private Label _message = null!;
    private int _shownLogLines = -1;
    private double _refreshTimer;

    public AdminPcPanel(Sim.Game game) => _game = game;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var (root, content) = Ui.Window("Admin-PC");
        AddChild(root);

        _tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        content.AddChild(_tabs);

        // Konsole
        var console = new VBoxContainer { Name = "Konsole" };
        _log = new RichTextLabel { SizeFlagsVertical = SizeFlags.ExpandFill, ScrollFollowing = true, SelectionEnabled = true };
        _log.AddThemeFontOverride("normal_font", Ui.Mono);
        console.AddChild(_log);
        var inputRow = new HBoxContainer();
        _prompt = new Label();
        _prompt.AddThemeFontOverride("font", Ui.Mono);
        inputRow.AddChild(_prompt);
        _input = new LineEdit { SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = "Befehl eingeben … (help)", KeepEditingOnTextSubmit = true };
        _input.AddThemeFontOverride("font", Ui.Mono);
        _input.TextSubmitted += Submit;
        _input.GuiInput += OnInputKey;
        inputRow.AddChild(_input);
        console.AddChild(inputRow);
        _tabs.AddChild(console);

        // Postfach
        _mail = new VBoxContainer();
        var mailScroll = Ui.Scroll(_mail);
        mailScroll.Name = "Postfach";
        _tabs.AddChild(mailScroll);

        // Server
        _servers = new VBoxContainer();
        var serverScroll = Ui.Scroll(_servers);
        serverScroll.Name = "Server";
        _tabs.AddChild(serverScroll);

        _message = Ui.Label("");
        content.AddChild(_message);

        if (_game.Terminal.Log.Count == 0)
            _game.Terminal.Log.Add("Garagix Admin-Konsole. Tipp: help\nTab ergänzt Befehle und Servernamen, Pfeil hoch holt alte Befehle.");
        RefreshAll();
    }

    public void ShowTab(int index) => _tabs.CurrentTab = index;

    public void FocusInput() => _input.CallDeferred(Control.MethodName.GrabFocus);

    public override void _Process(double delta)
    {
        if (_game.Terminal.Log.Count != _shownLogLines)
        {
            _shownLogLines = _game.Terminal.Log.Count;
            _log.Text = string.Join("\n", _game.Terminal.Log.TakeLast(400));
        }
        _prompt.Text = _game.Terminal.Prompt;

        if ((_refreshTimer -= delta) <= 0)
        {
            _refreshTimer = 0.5;
            RefreshMail();
            RefreshServers();
        }
    }

    private void RefreshAll()
    {
        _shownLogLines = -1;
        RefreshMail();
        RefreshServers();
    }

    private void Submit(string text)
    {
        if (!string.IsNullOrWhiteSpace(text)) _history.Add(text);
        _historyIndex = _history.Count;
        _game.Terminal.Execute(text);
        _input.Clear();
    }

    private void OnInputKey(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true } key) return;
        switch (key.Keycode)
        {
            case Key.Up when _history.Count > 0:
                _historyIndex = Math.Max(0, _historyIndex - 1);
                SetInput(_history[_historyIndex]);
                break;
            case Key.Down when _history.Count > 0:
                _historyIndex = Math.Min(_history.Count, _historyIndex + 1);
                SetInput(_historyIndex < _history.Count ? _history[_historyIndex] : "");
                break;
            case Key.Tab:
                SetInput(Complete(_input.Text));
                break;
            default:
                return;
        }
        _input.AcceptEvent();
    }

    private void SetInput(string text)
    {
        _input.Text = text;
        _input.CaretColumn = text.Length;
    }

    /// <summary>Tab-Vervollständigung: erstes Wort = Befehl, danach Servernamen, Pakete und Dienste.</summary>
    private string Complete(string text)
    {
        var words = text.Split(' ');
        var last = words[^1];
        IEnumerable<string> candidates = words.Length == 1
            ? ["help", "man", "ssh", "exit", "ls", "cd", "cat", "install-os", "apt", "systemctl", "top", "df", "free", "lsblk",
               "smartctl", "ip", "ping", "journalctl", "reboot", "shutdown"]
            : _game.Servers.Select(s => s.Name)
                .Concat(Sim.Console.Terminal.KnownPackages)
                .Concat(["install", "status", "start", "stop", "restart", "/dev/sda", "/dev/sdb", "/var/log", "/etc"]);
        var matches = candidates.Where(c => c.StartsWith(last, StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
        if (matches.Count != 1) return text;
        words[^1] = matches[0];
        return string.Join(' ', words) + " ";
    }

    private void RefreshMail()
    {
        Ui.Clear(_mail);
        _mail.AddChild(Ui.Label($"Neue Anfragen ({_game.Inquiries.Count}) · jeden Morgen um 08:00 kommen neue", Ui.Muted));
        foreach (var inquiry in _game.Inquiries.ToList())
        {
            var i = inquiry;
            var expires = i.ExpiresAtDay is { } e ? $" · verfällt in {Math.Max(0, (e - _game.Clock.TotalDays) * 24):0} Std." : "";
            _mail.AddChild(Ui.Label($"Von: {i.CustomerName}\n„{i.Message}“\n→ {Describe(i.Product)} · Laufzeit {i.DurationWeeks} Wochen{expires}"));
            var buttons = new HBoxContainer();
            buttons.AddChild(Ui.Button("Annehmen", () => { _game.AcceptInquiry(i); Say("Angenommen. Jetzt innerhalb eines Spieltags bereitstellen!", true); RefreshMail(); }));
            buttons.AddChild(Ui.Button("Ablehnen", () => { _game.DeclineInquiry(i); Say($"{i.CustomerName} abgelehnt. Kostet nichts.", true); RefreshMail(); }));
            _mail.AddChild(buttons);
            _mail.AddChild(new HSeparator());
        }
        if (_game.Inquiries.Count == 0) _mail.AddChild(Ui.Label("Keine neuen Anfragen.", Ui.Muted));

        _mail.AddChild(Ui.Label("Aufträge", Ui.Muted));
        foreach (var contract in _game.Contracts.Reverse().Take(30))
        {
            var c = contract;
            var row = new HBoxContainer();
            row.AddChild(Ui.Label($"{c.CustomerName} · {c.Product.Name} · {Ui.Euro(c.WeeklyPriceEuro)}/Woche · {StatusText(c)}", wrap: false));
            if (c.Status == ContractStatus.WaitingForProvisioning)
                foreach (var server in _game.Servers)
                {
                    var s = server;
                    row.AddChild(Ui.Button($"Bereitstellen auf {s.Name}", () =>
                    {
                        var result = _game.Provision(c, s);
                        Say(result.Ok ? $"{c.CustomerName} läuft jetzt auf {s.Name}." : result.Reason!, result.Ok);
                        RefreshMail();
                    }));
                }
            _mail.AddChild(row);
        }

        if (_game.Mails.Count > 0)
        {
            _mail.AddChild(new HSeparator());
            _mail.AddChild(Ui.Label("Mails", Ui.Muted));
            foreach (var m in _game.Mails.Reverse().Take(10))
                _mail.AddChild(Ui.Label($"Tag {m.Day} · {m.From}: {m.Subject}\n„{m.Body}“"));
        }
    }

    private string StatusText(Contract c) => c.Status switch
    {
        ContractStatus.WaitingForProvisioning =>
            $"wartet (Frist noch {Math.Max(0, (c.AcceptedAtDay + Sim.Tuning.ProvisionDeadlineDays - _game.Clock.TotalDays) * 24):0} Std.)",
        ContractStatus.Active => (c.IsServed ? $"läuft auf {c.Server!.Name}" : $"OFFLINE auf {c.Server!.Name}!") + RemainingWeeks(c),
        ContractStatus.Ended => "beendet",
        _ => $"gekündigt: {c.CancelReason}",
    };

    private string RemainingWeeks(Contract c) =>
        c.TermEndDay is { } end ? $" · noch {Math.Max(0, (end - _game.Clock.TotalDays) / Sim.Tuning.DaysPerWeek):0.#} Wochen" : "";

    private static string Describe(Product p) =>
        $"{p.Name}: {p.NeedsText} · {p.PriceText} · SLA {p.SlaPercent} %";

    private void RefreshServers()
    {
        Ui.Clear(_servers);
        if (_game.Servers.Count == 0) _servers.AddChild(Ui.Label("Noch keine Server. Bau einen an der Werkbank.", Ui.Muted));
        foreach (var server in _game.Servers)
        {
            var s = server;
            var state = !s.IsPoweredOn ? "aus" : s.IsBooting ? "startet neu …" : !s.OsInstalled ? "an, kein System" : "läuft";
            if (s.Job is { } job) state += $" · {job.Description} {(job.Progress * 100):0} %";
            var row = new HBoxContainer();
            row.AddChild(Ui.Label($"{s.Name} ({_game.AddressOf(s)}) · {state}", wrap: false));
            row.AddChild(Ui.Button("System installieren", () => Click(s, "install-os"), s.IsPoweredOn && !s.OsInstalled && s.Job is null));
            row.AddChild(Ui.Button("Neustart", () => Click(s, "reboot"), s.IsUp));
            _servers.AddChild(row);
        }
        _servers.AddChild(Ui.Label("Knöpfe tippen den Befehl für dich in die Konsole, brauchen aber doppelt so lange. Selbst tippen ist schneller!", Ui.Muted));
    }

    private void Click(Sim.Servers.Server server, string command)
    {
        var output = _game.Terminal.ExecuteViaClick(server, command);
        Say(output, true);
    }

    private void Say(string text, bool ok)
    {
        _message.Text = text;
        _message.Modulate = ok ? Ui.Good : Ui.Bad;
    }
}
