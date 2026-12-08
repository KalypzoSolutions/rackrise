using Godot;
using RackRise.Sim.Customers;
using RackRise.Sim.Market;
using RackRise.Sim.Parts;

namespace RackRise.Client;

/// <summary>Admin-PC: Konsole, Postfach (Kunden), Server-Übersicht mit Klick-Weg (D-002), Bitbasar (Gebrauchtmarkt) und Wachhund (Monitoring).</summary>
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
    private VBoxContainer _market = null!;
    private VBoxContainer _watchdog = null!;
    private int _shownMarketVersion = -1;
    private int _shownReputation = -1;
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

        // Bitbasar
        _market = new VBoxContainer();
        var marketScroll = Ui.Scroll(_market);
        marketScroll.Name = "Bitbasar";
        _tabs.AddChild(marketScroll);

        // Wachhund
        _watchdog = new VBoxContainer();
        var watchScroll = Ui.Scroll(_watchdog);
        watchScroll.Name = "Wachhund";
        _tabs.AddChild(watchScroll);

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
        if (_game.MarketVersion != _shownMarketVersion || _game.Reputation.Value != _shownReputation) RefreshMarket();

        if ((_refreshTimer -= delta) <= 0)
        {
            _refreshTimer = 0.5;
            RefreshMail();
            RefreshServers();
            RefreshWatchdog();
        }
    }

    private void RefreshAll()
    {
        _shownLogLines = -1;
        RefreshMail();
        RefreshServers();
        RefreshWatchdog();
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
               "smartctl", "mdadm", "ip", "ping", "journalctl", "reboot", "shutdown"]
            : _game.Servers.Select(s => s.Name)
                .Concat(Sim.Console.Terminal.KnownPackages)
                .Concat(["install", "status", "start", "stop", "restart", "/dev/sda", "/dev/sdb", "/dev/sdc", "/dev/sdd", "/dev/md0", "--add", "--detail", "/var/log", "/etc"]);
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

    /// <summary>Bitbasar: Inserate mit Kaufen und Feilschen, Lieferungen, Händler, Verkauf (docs/features/used-market/design.md).</summary>
    private void RefreshMarket()
    {
        _shownMarketVersion = _game.MarketVersion;
        _shownReputation = _game.Reputation.Value;
        Ui.Clear(_market);
        _market.AddChild(Ui.Label("Bitbasar · Kleinanzeigen für Schrauber · jeden Morgen um 08:00 neue Inserate, Lieferung am nächsten Morgen", Ui.Muted));

        foreach (var listing in _game.Listings.ToList())
        {
            var l = listing;
            _market.AddChild(Ui.Label(
                $"{Catalog.KindOf(l.Part)} · {l.Part.Name} ({Catalog.Describe(l.Part)}) · Zustand {l.Part.ConditionPercent} % · {Ui.Euro(l.PriceEuro)}\n" +
                $"{l.Seller}: „{l.Text}“"));
            var row = new HBoxContainer();
            row.AddChild(Ui.Button($"Kaufen für {Ui.Euro(l.PriceEuro)}", () => Report(_game.Buy(l), $"Gekauft! {l.Part.Name} kommt morgen früh.")));
            var offer = new LineEdit
            {
                PlaceholderText = $"Gebot, z. B. {decimal.Round(l.PriceEuro * 0.85m, 0)}",
                CustomMinimumSize = new Vector2(170, 0),
                Editable = !l.Haggled,
            };
            row.AddChild(offer);
            row.AddChild(Ui.Button(l.Haggled ? "Schon gefeilscht" : "Bieten", () => Bid(l, offer.Text), !l.Haggled));
            _market.AddChild(row);
            _market.AddChild(new HSeparator());
        }
        if (_game.Listings.Count == 0) _market.AddChild(Ui.Label("Heute nichts mehr da. Morgen um 08:00 gibt's neue Inserate.", Ui.Muted));

        if (_game.Deliveries.Count > 0)
        {
            _market.AddChild(Ui.Label("Unterwegs", Ui.Muted));
            foreach (var d in _game.Deliveries)
                _market.AddChild(Ui.Label($"{d.Part.Name} von {d.From} · kommt an Tag {d.ArrivesOnDay} um 08:00"));
        }

        _market.AddChild(new HSeparator());
        if (_game.DealerOpen)
        {
            _market.AddChild(Ui.Label("Blechbude · Neuware, Zustand 100 %, sofort im Lager", Ui.Muted));
            foreach (var entry in _game.DealerOffers)
            {
                var e = entry;
                var price = Sim.Game.DealerPrice(e);
                _market.AddChild(Ui.Button($"{e.Kind} · {e.Name} ({Catalog.Describe(e.Create(100))}) · {Ui.Euro(price)}",
                    () => Report(_game.BuyNew(e), $"{e.Name} liegt jetzt im Lager.")));
            }
        }
        else
            _market.AddChild(Ui.Label($"Die Blechbude (Neuware) verkauft erst ab Ruf {Sim.Tuning.ReputationDealer} an dich. Dein Ruf: {_game.Reputation.Value}.", Ui.Muted));

        _market.AddChild(new HSeparator());
        _market.AddChild(Ui.Button($"Druckluftspray kaufen · {Ui.Euro(Sim.Tuning.DustSprayEuro)} (im Lager: {_game.DustSprays})",
            () => { Report(_game.BuyDustSpray(), "Druckluftspray gekauft. Entstauben geht an der Werkbank, Server aus."); RefreshMarket(); }));

        _market.AddChild(new HSeparator());
        _market.AddChild(Ui.Label("Aus dem Lager verkaufen (50 % vom Grundpreis × Zustand) · Kaputtes zum Wertstoffhof", Ui.Muted));
        foreach (var part in _game.Inventory.ToList())
        {
            var p = part;
            _market.AddChild(p.IsBroken
                ? Ui.Button($"{p.Name} · KAPUTT · zum Wertstoffhof für {Ui.Euro(Sim.Tuning.DisposalEuro)}",
                    () => Report(_game.Dispose(p), $"{p.Name} ist entsorgt. Ruhe in Frieden."))
                : Ui.Button($"{p.Name} · Zustand {p.ConditionPercent} % · verkaufen für {Ui.Euro(Sim.Game.SellPrice(p))}",
                    () => Report(_game.Sell(p), $"{p.Name} verkauft.")));
        }
        if (_game.Inventory.Count == 0) _market.AddChild(Ui.Label("Das Lager ist leer.", Ui.Muted));
    }

    private void Bid(Listing listing, string text)
    {
        if (!decimal.TryParse(text.Replace("€", "").Trim(), System.Globalization.NumberStyles.Number, Ui.German, out var offer))
        {
            Say("Bitte einen Betrag in Euro eingeben, z. B. 25.", false);
            return;
        }
        var result = _game.Haggle(listing, offer);
        Say(result.Message, result.Outcome is HaggleOutcome.Accepted or HaggleOutcome.Countered);
    }

    private void Report(Sim.Servers.ActionResult result, string success) => Say(result.Ok ? success : result.Reason!, result.Ok);

    private void RefreshServers()
    {
        Ui.Clear(_servers);
        if (_game.Servers.Count == 0) _servers.AddChild(Ui.Label("Noch keine Server. Bau einen an der Werkbank.", Ui.Muted));
        foreach (var server in _game.Servers)
        {
            var s = server;
            var state = !s.IsPoweredOn ? "aus" : s.IsBooting ? "startet neu …" : !s.OsInstalled ? "an, kein System" : "läuft";
            if (s.Job is { } job) state += $" · {job.Description} {(job.Progress * 100):0} %";
            if (s.IsDegraded) state += " · RAID DEGRADED";
            if (s.HasBrokenPart) state += " · Kaputt: " + string.Join(", ", s.Parts.Where(p => p.IsBroken).Select(p => p.Name));
            var row = new HBoxContainer();
            row.AddChild(Ui.Label($"{s.Name} ({_game.AddressOf(s)}) · {state}", wrap: false));
            row.AddChild(Ui.Button("System installieren", () => Click(s, "install-os"), s.IsPoweredOn && !s.OsInstalled && s.Job is null));
            row.AddChild(Ui.Button("Neustart", () => Click(s, "reboot"), s.IsUp));
            if (s.IsUp && !Sim.Game.IsMonitored(s))
                row.AddChild(Ui.Button("Wachhund-Exporter", () => Click(s, "apt install " + Sim.Tuning.MonitoringPackage), s.Job is null));
            var unsynced = s.Drives.Select((d, i) => (d, i)).FirstOrDefault(x => !x.d.IsBroken && !s.IsDriveSynced(x.d));
            if (s.IsUp && s.IsDegraded && unsynced.d is not null)
                row.AddChild(Ui.Button("RAID reparieren", () => Click(s, $"mdadm --add /dev/md0 /dev/sd{(char)('a' + unsynced.i)}"), s.Job is null));
            _servers.AddChild(row);
        }
        _servers.AddChild(Ui.Label("Knöpfe tippen den Befehl für dich in die Konsole, brauchen aber doppelt so lange. Selbst tippen ist schneller!", Ui.Muted));
    }

    /// <summary>Wachhund: Kachel pro überwachtem Server und Alarmliste (docs/features/monitoring/design.md).</summary>
    private void RefreshWatchdog()
    {
        Ui.Clear(_watchdog);
        var monitored = _game.Servers.Where(Sim.Game.IsMonitored).ToList();
        _watchdog.AddChild(Ui.Label($"Wachhund · {monitored.Count} von {_game.Servers.Count} Servern überwacht · " +
            $"Gesamtverbrauch {_game.Servers.Where(s => s.IsPoweredOn).Sum(s => s.LoadWatts)} W", Ui.Muted));
        if (monitored.Count == 0)
            _watchdog.AddChild(Ui.Label("Noch kein Server meldet sich. Auf jedem Server: apt install node-exporter. Ohne Wachhund keine Alarme, nur wütende Kundenmails.", Ui.Muted));

        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var server in monitored) grid.AddChild(Tile(server));
        _watchdog.AddChild(grid);

        _watchdog.AddChild(new HSeparator());
        var header = new HBoxContainer();
        var open = _game.Alerts.Count(a => !a.Acknowledged);
        header.AddChild(Ui.Label($"Alarme · {open} offen", Ui.Muted, wrap: false));
        header.AddChild(Ui.Button("Alle quittieren", () => { _game.AcknowledgeAll(); RefreshWatchdog(); }, open > 0));
        _watchdog.AddChild(header);
        foreach (var alert in _game.Alerts.Reverse().Take(20))
        {
            var a = alert;
            var row = new HBoxContainer();
            row.AddChild(Ui.Label($"Tag {a.Day} · {a.Text}", a.Acknowledged ? Ui.Muted : Ui.Bad, wrap: false));
            if (!a.Acknowledged) row.AddChild(Ui.Button("Quittieren", () => { _game.Acknowledge(a); RefreshWatchdog(); }));
            _watchdog.AddChild(row);
        }
        if (_game.Alerts.Count == 0) _watchdog.AddChild(Ui.Label("Alles ruhig. Verdächtig ruhig.", Ui.Muted));
    }

    private Control Tile(Sim.Servers.Server s)
    {
        var status = Sim.Game.MonitoringStatus(s);
        var color = status switch
        {
            "OK" => Ui.Good,
            "DEGRADED" or "BOOTET" => new Color(1f, 0.8f, 0.35f),
            "NO DATA" => Ui.Muted,
            _ => Ui.Bad,
        };
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(300, 0) };
        var box = new VBoxContainer();
        panel.AddChild(box);
        var title = Ui.Label($"{s.Name} · {status}", color, wrap: false);
        title.AddThemeFontSizeOverride("font_size", 18);
        box.AddChild(title);

        if (Sim.Game.HasMonitoringData(s))
        {
            var worst = s.Drives.Count == 0 ? 0 : s.Drives.Min(d => d.ConditionPercent);
            box.AddChild(Ui.Label(
                $"CPU {_game.CpuLoadPercent(s):0} % · RAM {s.RamGb - _game.FreeRamGb(s)}/{s.RamGb} GB\n" +
                $"Platte {s.StorageGb - _game.FreeStorageGb(s)}/{s.StorageGb} GB · schlechteste {worst} %\n" +
                $"Verbrauch {s.LoadWatts} W", wrap: false));
        }
        else if (status == "NO DATA")
            box.AddChild(Ui.Label("Exporter läuft nicht.\nTipp: systemctl start node-exporter", Ui.Muted, wrap: false));
        else
            box.AddChild(Ui.Label(status == "DOWN" ? "Keine Antwort. Ist er aus oder kaputt?" : "Startet gerade …", Ui.Muted, wrap: false));
        return panel;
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
