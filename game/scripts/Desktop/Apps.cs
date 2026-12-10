using Godot;
using RackRise.Sim.Customers;
using RackRise.Sim.Servers;

namespace RackRise.Client.Desktop;

/// <summary>Konsole: Verlauf, Eingabe, Tab-Vervollständigung, Pfeil hoch (docs/features/terminal/design.md). Mehrere Fenster = mehrere Shells.</summary>
public partial class ConsoleApp(Sim.Game game, string console) : VBoxContainer, IFocusable
{
    private readonly List<string> _history = [];
    private int _historyIndex;
    private RichTextLabel _log = null!;
    private Label _prompt = null!;
    private LineEdit _input = null!;
    private int _shownLines = -1;

    public string ConsoleName => console;
    public Sim.Console.Terminal Terminal => game.ConsoleOf(game.ActingPlayer, console);

    public override void _Ready()
    {
        var bg = Ui.Box(Ui.Ink, border: 0, radius: 6, shadow: 0, pad: 8);
        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        frame.AddThemeStyleboxOverride("panel", bg);
        AddChild(frame);
        var column = new VBoxContainer();
        frame.AddChild(column);
        _log = new RichTextLabel { SizeFlagsVertical = SizeFlags.ExpandFill, ScrollFollowing = true, SelectionEnabled = true, ContextMenuEnabled = true };
        _log.AddThemeFontOverride("normal_font", Ui.Mono);
        _log.AddThemeColorOverride("default_color", new Color("b8f5c8"));
        column.AddChild(_log);
        var row = new HBoxContainer();
        _prompt = new Label();
        _prompt.AddThemeFontOverride("font", Ui.Mono);
        _prompt.AddThemeColorOverride("font_color", Ui.Yellow);
        row.AddChild(_prompt);
        _input = new LineEdit { SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = "help", KeepEditingOnTextSubmit = true };
        _input.AddThemeFontOverride("font", Ui.Mono);
        _input.AddThemeColorOverride("font_color", Ui.Paper);
        _input.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        _input.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        _input.TextSubmitted += Submit;
        _input.GuiInput += OnKey;
        row.AddChild(_input);
        column.AddChild(row);
        if (Terminal.Log.Count == 0)
            Terminal.Log.Add("Garagix Admin-Konsole. Tipp: help\nTab ergänzt Befehle und Servernamen, Pfeil hoch holt alte Befehle.");
    }

    public void FocusInput() => _input.CallDeferred(Control.MethodName.GrabFocus);

    public override void _Process(double delta)
    {
        if (Terminal.Log.Count != _shownLines)
        {
            _shownLines = Terminal.Log.Count;
            _log.Text = string.Join("\n", Terminal.Log.TakeLast(400));
        }
        _prompt.Text = Terminal.Prompt;
        _input.Secret = Terminal.AwaitingPassword;
    }

    private void Submit(string text)
    {
        if (!string.IsNullOrWhiteSpace(text) && !Terminal.AwaitingPassword) _history.Add(text); // Passwörter nicht in den Verlauf
        _historyIndex = _history.Count;
        game.Execute(new Sim.TerminalInput(console, text));
        _input.Clear();
    }

    private void OnKey(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true } key) return;
        switch (key.Keycode)
        {
            case Key.Up when _history.Count > 0:
                _historyIndex = Math.Max(0, _historyIndex - 1);
                Set(_history[_historyIndex]);
                break;
            case Key.Down when _history.Count > 0:
                _historyIndex = Math.Min(_history.Count, _historyIndex + 1);
                Set(_historyIndex < _history.Count ? _history[_historyIndex] : "");
                break;
            case Key.Tab when !key.AltPressed:
                var (completed, options) = Complete(game, _input.Text);
                Set(completed);
                if (options.Count > 1) Terminal.Log.Add(string.Join("  ", options)); // wie Bash: Kandidaten zeigen
                break;
            case Key.L when key.CtrlPressed:
                Terminal.Log.Clear();
                break;
            default:
                return;
        }
        _input.AcceptEvent();
    }

    private void Set(string text)
    {
        _input.Text = text;
        _input.CaretColumn = text.Length;
    }

    /// <summary>
    /// Tab-Vervollständigung: erstes Wort = Befehl, danach Server, Geräte (Name/IP), Pakete und Dienste.
    /// Mehrere Treffer: gemeinsamer Anfang wird ergänzt, die Kandidaten kommen zurück.
    /// </summary>
    public static (string Text, List<string> Options) Complete(Sim.Game game, string text)
    {
        var words = text.Split(' ');
        var last = words[^1];
        IEnumerable<string> candidates = words.Length == 1
            ? ["help", "man", "ssh", "exit", "ls", "cd", "cat", "install-os", "apt", "systemctl", "top", "df", "free", "lsblk",
               "smartctl", "mdadm", "ip", "ping", "journalctl", "reboot", "shutdown", "uptime", "fortune", "hostnamectl", "wipe"]
            : game.Servers.Select(s => s.Name)
                .Concat(game.Devices.Select(d => d.HostName).Where(h => h != ""))
                .Concat(game.Devices.Select(game.AddressOf).OfType<string>().Select(ip => "admin@" + ip))
                .Concat(["set-hostname"])
                .Concat(Sim.Console.Terminal.KnownPackages)
                .Concat(["install", "status", "start", "stop", "restart", "/dev/sda", "/dev/sdb", "/dev/sdc", "/dev/sdd", "/dev/md0", "--add", "--detail", "/var/log", "/etc"]);
        var matches = candidates.Where(c => c.StartsWith(last, StringComparison.OrdinalIgnoreCase)).Distinct().Order().ToList();
        if (matches.Count == 0) return (text, matches);
        if (matches.Count == 1)
        {
            words[^1] = matches[0];
            return (string.Join(' ', words) + " ", matches);
        }
        var prefix = matches.Aggregate((x, y) => x[..x.Zip(y).TakeWhile(p => char.ToLowerInvariant(p.First) == char.ToLowerInvariant(p.Second)).Count()]);
        if (prefix.Length > last.Length) words[^1] = prefix;
        return (string.Join(' ', words), matches);
    }
}

/// <summary>Kleine Basis: Inhalt in einer Scroll-Liste, regelmäßig neu aufgebaut, mit Meldungszeile.</summary>
public abstract partial class ListApp : VBoxContainer
{
    protected VBoxContainer List = null!;
    private Label _message = null!;
    private double _timer;
    protected virtual double RefreshSeconds => 0.5;

    /// <summary>Konsolen-Befehl per Knopf; gibt die Ausgabe (oder den Grund, warum es nicht ging) zurück.</summary>
    protected static string Click(Sim.Game game, Server server, string command) =>
        game.Execute(new Sim.TerminalClick(server.Id, command)) is var r && r.Ok ? r.Value! : r.Reason!;
    protected virtual string Signature => "";
    private string? _shownSignature;

    public override void _Ready()
    {
        List = new VBoxContainer();
        List.AddThemeConstantOverride("separation", 8);
        AddChild(Ui.Scroll(List));
        _message = Ui.Label("");
        AddChild(_message);
        Refresh();
    }

    public override void _Process(double delta)
    {
        if ((_timer -= delta) > 0) return;
        _timer = RefreshSeconds;
        var signature = Signature;
        if (signature.Length > 0 && signature == _shownSignature) return;
        _shownSignature = signature;
        Refresh();
    }

    protected void Refresh()
    {
        var scroll = List.GetParent<ScrollContainer>();
        var v = scroll.ScrollVertical;
        Ui.Clear(List);
        Build();
        scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, v);
    }

    protected abstract void Build();

    protected void Say(string text, bool ok)
    {
        _message.Text = text;
        _message.Modulate = ok ? Ui.Good : Ui.Bad;
        Sfx.Play(ok ? "click" : "beep", -14);
    }

    protected void Report(ActionResult result, string success) => Say(result.Ok ? success : result.Reason!, result.Ok);

    /// <summary>Doppelklick auf eine Server-Karte öffnet eine Konsole mit „ssh &lt;server&gt;“ (Regel 7).</summary>
    protected static Control SshOnDoubleClick(Control card, string server, GaragixDesktop desktop)
    {
        card.MouseFilter = MouseFilterEnum.Stop;
        card.TooltipText = $"Doppelklick: ssh {server}";
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { DoubleClick: true, ButtonIndex: MouseButton.Left }) desktop.OpenConsoleFor(server);
        };
        return card;
    }
}

/// <summary>Briefkasten: Anfragen annehmen/ablehnen, Aufträge bereitstellen, Mails (docs/features/customers/design.md).</summary>
public partial class MailApp(Sim.Game game) : ListApp
{
    protected override string Signature =>
        $"{game.Inquiries.Count}/{game.Contracts.Count}/{game.Mails.Count}/{(int)(game.Clock.TotalDays * 24)}/{game.Servers.Count(s => s.IsUp)}/" +
        string.Join(",", game.Contracts.Select(c => (int)c.Status)) + "/" + string.Join(",", game.Servers.Select(s => $"{s.Name}{s.Job is null}{game.FreeRamGb(s)}"));

    protected override void Build()
    {
        List.AddChild(Ui.Title($"Neue Anfragen ({game.Inquiries.Count})", 20));
        List.AddChild(Ui.Label("Jeden Morgen um 08:00 kommen neue.", Ui.Muted));
        foreach (var inquiry in game.Inquiries.ToList())
        {
            var i = inquiry;
            var expires = i.ExpiresAtDay is { } e ? $" · verfällt in {Math.Max(0, (e - game.Clock.TotalDays) * 24):0} Std." : "";
            var box = new VBoxContainer();
            box.AddChild(Ui.Label($"Von: {i.CustomerName}", Ui.Blue));
            box.AddChild(Ui.Label($"„{i.Message}“"));
            box.AddChild(Ui.Label($"{i.Product.Name}: {i.Product.NeedsText} · {i.PriceText} · SLA {i.Product.SlaPercent} % · {i.DurationWeeks} Wochen{expires}", Ui.Muted));
            var buttons = new HBoxContainer();
            var can = game.CanAccept(i);
            buttons.AddChild(Ui.Button("Annehmen", () =>
            {
                if (game.Execute(new Sim.AcceptInquiry(i.Id)) is { Ok: false } r) { Say(r.Reason!, false); return; }
                Say("Angenommen. Jetzt innerhalb eines Spieltags bereitstellen!", true);
                Refresh();
            }, can.Ok));
            buttons.AddChild(Ui.Button("Ablehnen", () => { game.Execute(new Sim.DeclineInquiry(i.Id)); Say($"{i.CustomerName} abgelehnt. Kostet nichts.", true); Refresh(); }));
            if (!can.Ok) buttons.AddChild(Ui.Label(can.Reason!, Ui.Bad, wrap: false));
            box.AddChild(buttons);
            // Vorab sehen, ob ein Server Platz hat (UX-Update)
            if (i.Product.ServerCount <= 1)
            {
                var room = game.ServersWithRoomFor(i.Product);
                box.AddChild(room.Count > 0
                    ? Ui.Label($"Passt auf: {string.Join(", ", room.Select(s => s.Name))}", Ui.Green)
                    : Ui.Label(i.Product.Dedicated ? "Kein freier Server für einen dedizierten Kunden." : "Kein Server hat gerade genug freien RAM und Platz.", Ui.Warn));
            }
            List.AddChild(Ui.Card(Ui.Paper, box));
        }
        if (game.Inquiries.Count == 0) List.AddChild(Ui.Label("Keine neuen Anfragen.", Ui.Muted));

        List.AddChild(Ui.Title("Aufträge", 20));
        foreach (var contract in game.Contracts.Reverse().Take(30))
        {
            var c = contract;
            var box = new VBoxContainer();
            box.AddChild(Ui.Label($"{c.CustomerName} · {c.Product.Name}{(c.OwnNetwork ? " · eigenes Netz" : "")} · {Ui.Euro(c.WeeklyPriceEuro)}/Woche · {StatusText(c)}"));
            if (c.Status == ContractStatus.Active)
            {
                // „Erreichbarkeit prüfen“ (Netzwerk-Verwaltung Regel 8): fehlende Portfreigaben mit einem Klick setzen.
                var problems = game.ReachabilityProblems(c);
                foreach (var p in problems) box.AddChild(Ui.Label("⚠ " + p, Ui.Bad));
                box.AddChild(Ui.Button("Erreichbarkeit prüfen", () =>
                {
                    var r = game.Execute(new Sim.FixReachability(c.Id));
                    Say(r.Reason ?? "", r.Ok);
                    Refresh();
                }));
            }
            if (c.Status == ContractStatus.WaitingForProvisioning)
            {
                var row = new HFlowContainer();
                if (c.Product.ServerCount > 1)
                {
                    var free = game.Servers.Where(s => s.IsUp && !game.ContractsOn(s).Any()).Take(c.Product.ServerCount).ToList();
                    row.AddChild(Ui.Button($"Bereitstellen auf {string.Join(", ", free.Select(s => s.Name))}", () =>
                    {
                        var r = game.Execute(new Sim.Provision(c.Id, free.Select(s => s.Id).ToList()));
                        Report(r, $"{c.CustomerName} läuft jetzt im Cluster.");
                        Refresh();
                    }, free.Count == c.Product.ServerCount));
                }
                else
                {
                    // UX-Update: bester Server zuerst; sonst nur Server, die passen, oder denen nur Dienste fehlen.
                    if (game.BestServerFor(c) is { } best)
                        row.AddChild(Ui.Button($"Bereitstellen auf {best.Name} (am meisten frei)", () =>
                        {
                            Report(game.Execute(new Sim.Provision(c.Id, [best.Id])), $"{c.CustomerName} läuft jetzt auf {best.Name}.");
                            Refresh();
                        }, icon: "state/ok"));
                    foreach (var server in game.Servers)
                    {
                        var s = server;
                        if (s == game.BestServerFor(c)) continue;
                        if (game.CanProvision(c, s).Ok)
                            row.AddChild(Ui.Button($"auf {s.Name}", () =>
                            {
                                Report(game.Execute(new Sim.Provision(c.Id, [s.Id])), $"{c.CustomerName} läuft jetzt auf {s.Name}.");
                                Refresh();
                            }));
                        else if (game.FitsExceptServices(c, s) && game.MissingServices(c.Product, s) is { Count: > 0 } missing)
                            row.AddChild(Ui.Button($"{s.Name}: {string.Join(", ", missing)} installieren", () =>
                            {
                                var install = missing.Where(m => !s.IsServiceInstalled(m)).ToList();
                                var output = install.Count > 0 ? Click(game, s, "apt install " + string.Join(' ', install))
                                    : string.Join("\n", missing.Select(m => Click(game, s, "systemctl start " + m)));
                                Say(output, true);
                                Refresh();
                            }, s.Job is null));
                    }
                    if (row.GetChildCount() == 0)
                        row.AddChild(Ui.Label("Kein Server passt gerade: " + (game.Servers.FirstOrDefault() is { } any ? game.CanProvision(c, any).Reason : "noch keiner gebaut."), Ui.Warn));
                }
                box.AddChild(row);
            }
            List.AddChild(box);
        }

        if (game.Mails.Count > 0)
        {
            List.AddChild(Ui.Title("Mails", 20));
            foreach (var m in game.Mails.Reverse().Take(15))
                List.AddChild(Ui.Card(Ui.Cream, Ui.Label($"Tag {m.Day} · {m.From}: {m.Subject}\n„{m.Body}“")));
        }
    }

    private string StatusText(Contract c) => c.Status switch
    {
        ContractStatus.WaitingForProvisioning =>
            $"wartet (Frist noch {Math.Max(0, (c.AcceptedAtDay + Sim.Tuning.ProvisionDeadlineDays - game.Clock.TotalDays) * 24):0} Std.)",
        ContractStatus.Active => (game.IsOnline(c) ? $"läuft auf {string.Join(", ", c.Servers.Select(s => s.Name))}" : "OFFLINE!") +
                                 (c.TermEndDay is { } end ? $" · noch {Math.Max(0, (end - game.Clock.TotalDays) / Sim.Tuning.DaysPerWeek):0.#} Wochen" : ""),
        ContractStatus.Ended => "beendet",
        _ => $"gekündigt: {c.CancelReason}",
    };
}

/// <summary>Serverliste: Klick-Wege für die Konsolen-Aktionen (D-002), dazu Stecker und Ort. Doppelklick: Konsole mit ssh (Regel 7).</summary>
public partial class ServerListApp(Sim.Game game, GaragixDesktop desktop) : ListApp
{
    private enum Sort { Name, Load, Problems }
    private Sort _sort = Sort.Problems;
    private Server? _renaming; // solange umbenannt wird, nicht neu aufbauen (sonst ist das Eingabefeld weg)
    private string _frozen = "";

    protected override string Signature => _renaming is not null ? _frozen : _frozen =
        _sort + string.Join("|", game.Servers.Select(s => $"{s.Name}{s.IsPoweredOn}{s.IsBooting}{s.OsInstalled}{s.Job?.Progress:0.00}{s.IsDegraded}{s.HasBrokenPart}{s.Location}{s.PowerConnected}{s.NetworkConnected}{Sim.Game.IsMonitored(s)}{s.IsClosed}{s.IsComplete}{game.ContractsOn(s).Count()}{game.FreeRamGb(s)}"));

    private IEnumerable<Server> Sorted() => _sort switch
    {
        Sort.Load => game.Servers.OrderBy(s => game.FreeRamGb(s)).ThenBy(s => s.Name),
        Sort.Problems => game.Servers.OrderBy(s => s.HasBrokenPart || s.IsDegraded || (s.IsPoweredOn && !s.IsUp && !s.IsBooting) ? 0 : !s.IsUp ? 1 : 2).ThenBy(s => s.Name),
        _ => game.Servers.OrderBy(s => s.Name, StringComparer.Ordinal),
    };

    /// <summary>Kurzer Zustand eines Servers; Serverliste, Übersicht und Task-Manager zeigen denselben Text.</summary>
    public static string StateText(Sim.Servers.Server s) =>
        !s.IsPoweredOn ? "aus" : s.IsBooting ? "startet …" : !s.OsInstalled ? "an, kein System" : !s.NetworkConnected ? "an, KEIN NETZ" : "läuft";

    protected override void Build()
    {
        if (game.Servers.Count == 0) List.AddChild(Ui.Label("Noch keine Server. Bau einen an der Werkbank.", Ui.Muted));
        else
        {
            var sorting = new HFlowContainer();
            sorting.AddChild(Ui.Label("Sortieren:", Ui.Muted, wrap: false));
            foreach (var (sort, label) in new[] { (Sort.Problems, "Probleme zuerst"), (Sort.Load, "Am vollsten"), (Sort.Name, "Name") })
            {
                var button = Ui.Button(label, () => { _sort = sort; Refresh(); }, _sort != sort);
                sorting.AddChild(button);
            }
            List.AddChild(sorting);
        }
        foreach (var server in Sorted())
        {
            var s = server;
            var state = StateText(s);
            if (s.Job is { } job) state += $" · {job.Description} {(job.Progress * 100):0} %";
            if (s.IsDegraded) state += " · RAID DEGRADED";
            if (s.HasBrokenPart) state += " · Kaputt: " + string.Join(", ", s.Parts.Where(p => p.IsBroken).Select(p => p.Name));
            var where = s.Location switch
            {
                ServerLocation.Rack => $"Regal{(s.RackSlot is { } slot ? $" Platz {slot + 1}" : "")}",
                ServerLocation.Workbench => "Werkbank",
                ServerLocation.Carried => "in deinen Armen",
                ServerLocation.Storage => "im Lager",
                _ => "frei im Raum",
            };
            if (!s.IsComplete) state += " · unfertig";
            else if (!s.IsClosed) state += " · offen";
            var box = new VBoxContainer();
            box.AddChild(Ui.Label($"{s.Name} ({game.AddressOf(s)}) · {where} · {state}", s.IsUp ? Ui.Green : s.IsPoweredOn ? Ui.Warn : Ui.Muted));
            if (_renaming == s) box.AddChild(RenameRow(s));
            var customers = game.ContractsOn(s).Select(c => c.CustomerName).ToList();
            box.AddChild(Ui.Label((customers.Count == 0 ? "Keine Kunden" : $"Kunden: {string.Join(", ", customers)}") +
                                  $" · frei: {s.Cores - game.AllocatedCores(s):0.#}/{s.Cores} Kerne, {game.FreeRamGb(s)}/{s.RamGb} GB RAM, {game.FreeStorageGb(s)}/{s.StorageGb} GB Platte",
                                  customers.Count == 0 ? Ui.Muted : null));
            var cables = new HBoxContainer();
            cables.AddThemeConstantOverride("separation", 12);
            cables.AddChild(Ui.IconLabel(s.PowerConnected ? "state/ok" : "state/fail", "Strom", Ui.Muted, 18));
            cables.AddChild(Ui.IconLabel(s.NetworkConnected ? "state/ok" : "state/fail", "Netz", Ui.Muted, 18));
            box.AddChild(cables);
            box.AddChild(Ui.Label($"{s.LoadWatts} W · CPU {game.CpuCelsius(s):0} °C · Uptime {s.UptimeDays:0.0} Tage", Ui.Muted));
            var row = new HFlowContainer();
            row.AddChild(Ui.Button("System installieren", () => Click(s, s.Drives.Count >= 2 ? "install-os --raid1" : "install-os"), s.IsPoweredOn && s.NetworkConnected && !s.OsInstalled && s.Job is null));
            row.AddChild(Ui.Button("Neustart", () => Click(s, "reboot"), s.IsUp));
            row.AddChild(Ui.Button("Herunterfahren", () => Click(s, "shutdown"), s.IsUp));
            // Einrichten (UX-Update): Wachhund-Exporter und fehlende Kundendienste in einem apt-Lauf
            if (s.IsUp && game.SetupPackages(s) is { Count: > 0 } setup)
                row.AddChild(Ui.Button($"Einrichten: {string.Join(", ", setup)}", () => Click(s, "apt install " + string.Join(' ', setup)), s.Job is null));
            row.AddChild(Ui.Button("Umbenennen", () => { _renaming = s; Refresh(); }, _renaming is null));
            // Umziehen (Kunden Regel 16): je Kunde auf den passenden Server mit dem meisten freien RAM
            foreach (var c in game.ContractsOn(s).Where(c => c.Product.ServerCount == 1))
                if (game.Servers.Where(t => game.CanMigrate(c, t).Ok).MaxBy(game.FreeRamGb) is { } target)
                    row.AddChild(Ui.Button($"{c.CustomerName} → {target.Name}", () => Report(game.Execute(new Sim.Migrate(c.Id, target.Id)), $"{c.CustomerName} zieht auf {target.Name} um.")));
            foreach (var pkg in new[] { "nginx", "mariadb", "minecraft-server" })
                if (s.IsUp && !s.IsServiceInstalled(pkg))
                {
                    var p = pkg;
                    row.AddChild(Ui.Button($"{p} installieren", () => Click(s, "apt install " + p), s.Job is null));
                }
            var unsynced = s.Drives.Select((d, i) => (d, i)).FirstOrDefault(x => !x.d.IsBroken && !s.IsDriveSynced(x.d));
            if (s.IsUp && s.IsDegraded && unsynced.d is not null)
                row.AddChild(Ui.Button("RAID reparieren", () => Click(s, $"mdadm --add /dev/md0 /dev/sd{(char)('a' + unsynced.i)}"), s.Job is null));
            foreach (var button in ReplacementButtons(s, desktop)) row.AddChild(button);
            box.AddChild(row);
            List.AddChild(SshOnDoubleClick(Ui.Card(Ui.Paper, box), s.Name, desktop));
        }
        List.AddChild(Ui.Label("Knöpfe tippen den Befehl für dich, brauchen aber doppelt so lange. Selbst tippen ist schneller! Doppelklick auf einen Server öffnet eine Konsole mit ssh.", Ui.Muted));
    }

    private void Click(Server server, string command) => Say(Click(game, server, command), true);

    private HBoxContainer RenameRow(Server s)
    {
        var row = new HBoxContainer();
        var input = new LineEdit { Text = s.Name, CustomMinimumSize = new Vector2(180, 0), MaxLength = 15 };
        void Done(bool save)
        {
            if (save && game.Execute(new Sim.RenameServer(s.Id, input.Text)) is { Ok: false } r) { Say(r.Reason!, false); return; }
            _renaming = null;
            Refresh();
        }
        input.TextSubmitted += _ => Done(true);
        row.AddChild(input);
        row.AddChild(Ui.Button("OK", () => Done(true)));
        row.AddChild(Ui.Button("Abbrechen", () => Done(false)));
        input.CallDeferred(Control.MethodName.GrabFocus);
        input.CallDeferred(LineEdit.MethodName.SelectAll);
        return row;
    }

    /// <summary>„Ersatz suchen“ je defekter Teileart: Bitbasar mit Filter auf die Art und „Passt zu“ auf diesen Server (Gebrauchtmarkt Regel 10).</summary>
    public static IEnumerable<Button> ReplacementButtons(Server s, GaragixDesktop desktop) =>
        s.Parts.Where(p => p.IsBroken).Select(Sim.Parts.Catalog.KindOf).Distinct().Select(kind =>
            Ui.Button($"Ersatz suchen: {kind}", () => desktop.OpenUrl(WebPages.ListAddress(kind, "preis", "alle", 1, "", s.Name)), icon: "web/filter"));
}

/// <summary>Wachhund: Raum, Verlauf über 24 Std., Kacheln je Server, Alarme (docs/features/monitoring/design.md).</summary>
public partial class WatchdogApp(Sim.Game game, GaragixDesktop desktop) : ListApp
{
    protected override double RefreshSeconds => 1;

    protected override void Build()
    {
        var monitored = game.Servers.Where(Sim.Game.IsMonitored).ToList();
        var room = new VBoxContainer();
        room.AddChild(Ui.Label($"Garage · {game.RoomCelsius:0.0} °C (Ziel {game.TargetCelsius:0.0} °C) · {game.TotalWatts} / {Sim.Tuning.FuseLimitWatts} W" +
                               (game.FuseTripped ? " · SICHERUNG RAUS" : "") + (game.Throttling ? " · CPUs drosseln!" : ""),
            game.RoomCelsius > Sim.Tuning.TemperatureAlertCelsius ? Ui.Bad : Ui.Ink));
        room.AddChild(new HistoryChart(game) { CustomMinimumSize = new Vector2(0, 150) });
        room.AddChild(Ui.Label("Verlauf der letzten 24 Spielstunden: orange = Temperatur, blau = Watt", Ui.Muted));
        List.AddChild(Ui.Card(Ui.Paper, room));

        var wake = new CheckBox { Text = "Bei kritischem Alarm aus dem Schlaf wecken", ButtonPressed = game.WakeOnCriticalAlert };
        wake.Toggled += on => game.Execute(new Sim.SetWakeOnCriticalAlert(on));
        List.AddChild(wake);

        List.AddChild(Ui.Label($"{monitored.Count} von {game.Servers.Count} Servern überwacht", Ui.Muted));
        if (monitored.Count == 0)
            List.AddChild(Ui.Label("Noch kein Server meldet sich. Auf jedem Server: apt install node-exporter. Ohne Wachhund keine Alarme, nur wütende Kundenmails.", Ui.Muted));
        var grid = new HFlowContainer();
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var server in monitored) grid.AddChild(Tile(server));
        List.AddChild(grid);

        var open = game.Alerts.Count(a => !a.Acknowledged);
        var header = new HBoxContainer();
        header.AddChild(Ui.Title($"Alarme · {open} offen", 20));
        header.AddChild(Ui.Button("Alle quittieren", () => { game.Execute(new Sim.AcknowledgeAll()); Refresh(); }, open > 0));
        List.AddChild(header);
        foreach (var alert in game.Alerts.Reverse().Take(20))
        {
            var a = alert;
            var row = new HBoxContainer();
            row.AddChild(Ui.Label($"{(a.Critical ? "‼" : "•")} Tag {a.Day} · {a.Text}", a.Acknowledged ? Ui.Muted : Ui.Bad, wrap: false));
            if (!a.Acknowledged) row.AddChild(Ui.Button("Quittieren", () => { game.Execute(new Sim.Acknowledge(a.Id)); Refresh(); }));
            List.AddChild(row);
        }
        if (game.Alerts.Count == 0) List.AddChild(Ui.Label("Alles ruhig. Verdächtig ruhig.", Ui.Muted));
    }

    private Control Tile(Server s)
    {
        var status = Sim.Game.MonitoringStatus(s);
        var color = status switch { "OK" => Ui.Green, "DEGRADED" or "BOOTET" => Ui.Warn, "NO DATA" => Ui.Muted, _ => Ui.Bad };
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(260, 0) };
        var title = Ui.Label($"{s.Name} · {status}", color, wrap: false);
        title.AddThemeFontSizeOverride("font_size", 18);
        box.AddChild(title);
        if (Sim.Game.HasMonitoringData(s))
        {
            var worst = s.Drives.Count == 0 ? 0 : s.Drives.Min(d => d.ConditionPercent);
            box.AddChild(Ui.Label(
                $"CPU {game.CpuLoadPercent(s):0} % · {game.CpuCelsius(s):0} °C\nRAM {s.RamGb - game.FreeRamGb(s)}/{s.RamGb} GB\n" +
                $"Platte {s.StorageGb - game.FreeStorageGb(s)}/{s.StorageGb} GB · schlechteste {worst} %\nVerbrauch {s.LoadWatts} W", wrap: false));
            box.AddChild(Ui.Bar(game.CpuLoadPercent(s) / 100.0, game.CpuLoadPercent(s) > 90 ? Ui.Red : Ui.Green, 220));
        }
        else if (status == "NO DATA")
            box.AddChild(Ui.Label("Exporter läuft nicht.\nTipp: systemctl start node-exporter", Ui.Muted, wrap: false));
        else
            box.AddChild(Ui.Label(status == "DOWN" ? "Keine Antwort. Ist er aus oder kaputt?" : "Startet gerade …", Ui.Muted, wrap: false));
        foreach (var button in ServerListApp.ReplacementButtons(s, desktop)) box.AddChild(button);
        return SshOnDoubleClick(Ui.Card(Ui.Paper, box), s.Name, desktop);
    }
}

/// <summary>Linien für Temperatur und Watt der letzten 24 Spielstunden.</summary>
public partial class HistoryChart(Sim.Game game) : Control
{
    public override void _Draw()
    {
        var h = game.History;
        var s = Size;
        DrawRect(new Rect2(Vector2.Zero, s), Colors.White);
        DrawRect(new Rect2(Vector2.Zero, s), Ui.Ink, false, 2);
        // Schwelle 40 °C
        var maxC = 60f;
        var yAlert = s.Y - (float)(Sim.Tuning.TemperatureAlertCelsius / maxC) * s.Y;
        DrawDashedLine(new Vector2(0, yAlert), new Vector2(s.X, yAlert), new Color(Ui.Red, 0.6f), 2, 6);
        if (h.Count < 2)
        {
            DrawString(Ui.Comic, new Vector2(10, s.Y / 2), "Noch keine Daten. Kommt jede Spielstunde ein Punkt dazu.", HorizontalAlignment.Left, -1, 14, Ui.Muted);
            return;
        }
        var maxW = Math.Max(Sim.Tuning.FuseLimitWatts, h.Max(p => p.Watts));
        var temps = new Vector2[h.Count];
        var watts = new Vector2[h.Count];
        for (var i = 0; i < h.Count; i++)
        {
            var x = s.X * i / (Sim.Tuning.HistoryHours - 1);
            temps[i] = new Vector2(x, s.Y - (float)(h[i].RoomCelsius / maxC) * s.Y);
            watts[i] = new Vector2(x, s.Y - (float)h[i].Watts / maxW * s.Y);
        }
        DrawPolyline(watts, Ui.Blue, 3, true);
        DrawPolyline(temps, Ui.Orange, 3, true);
    }

    public override void _Process(double delta) => QueueRedraw();
}

/// <summary>Quassel: Chat mit Kalle (docs/features/buddy/design.md). Befehle in Nachrichten lassen sich anklicken.</summary>
public partial class ChatApp(Sim.Game game) : VBoxContainer, IFocusable
{
    private VBoxContainer _list = null!;
    private Label _typing = null!;
    private LineEdit _input = null!;
    private int _shown = -1;

    public override void _Ready()
    {
        var header = new HBoxContainer();
        header.AddChild(Ui.Label($"{Sim.Game.BuddyName} · Nachbar, hat „früher auch Server gehabt“", Ui.Muted, wrap: false));
        AddChild(header);
        _list = new VBoxContainer();
        _list.AddThemeConstantOverride("separation", 6);
        var scroll = Ui.Scroll(_list);
        AddChild(scroll);
        _typing = Ui.Label("", Ui.Muted);
        AddChild(_typing);
        var row = new HBoxContainer();
        _input = new LineEdit { SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = "Nachricht an Kalle …" };
        _input.TextSubmitted += Send;
        row.AddChild(_input);
        row.AddChild(Ui.Button("Senden", () => Send(_input.Text)));
        AddChild(row);
    }

    public void FocusInput() => _input.CallDeferred(Control.MethodName.GrabFocus);

    private void Send(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        game.Execute(new Sim.ChatToBuddy(text));
        _input.Clear();
    }

    public override void _Process(double delta)
    {
        _typing.Text = game.BuddyTyping && !game.BuddyMuted ? $"{Sim.Game.BuddyName} tippt …" : "";
        if (game.Chat.Count == _shown) return;
        _shown = game.Chat.Count;
        Ui.Clear(_list);
        foreach (var m in game.Chat)
        {
            var mine = m.From != Sim.Game.BuddyName;
            var box = new VBoxContainer();
            box.AddChild(Ui.Label(m.Text));
            if (m.Command is { } cmd)
            {
                var b = Ui.Button(cmd, () =>
                {
                    DisplayServer.ClipboardSet(cmd);
                    Sfx.Play("click", -12);
                }, icon: "app/console");
                b.TooltipText = "In die Zwischenablage kopieren (Strg+V in der Konsole)";
                b.AddThemeFontOverride("font", Ui.Mono);
                box.AddChild(b);
            }
            var card = Ui.Card(mine ? new Color("d7f0ff") : Ui.Paper, box);
            card.SizeFlagsHorizontal = mine ? SizeFlags.ShrinkEnd : SizeFlags.ShrinkBegin;
            card.CustomMinimumSize = new Vector2(220, 0);
            _list.AddChild(card);
        }
        // Ans Ende scrollen, sobald die neue Größe feststeht.
        var scroll = _list.GetParent<ScrollContainer>();
        Callable.From(() => scroll.ScrollVertical = (int)scroll.GetVScrollBar().MaxValue).CallDeferred();
    }
}

/// <summary>
/// Einstellungen wie gewohnt: links die Bereiche, rechts die Seite. Anzeige (UI-Skalierung, Vollbild), Personalisierung
/// (Hintergrund), Ton, Garage (Firmenname, Kalle, Wecker), Info.
/// </summary>
public partial class SettingsApp(Sim.Game game, GaragixDesktop desktop) : HBoxContainer
{
    private static readonly (string Id, string Name, string Icon)[] Pages =
    [
        ("anzeige", "Anzeige", "settings/display"),
        ("personalisierung", "Personalisierung", "settings/graphics"),
        ("ton", "Ton", "settings/audio"),
        ("garage", "Garage", "hud/reputation"),
        ("info", "Info", "os/logo"),
    ];

    private VBoxContainer _page = null!;
    private readonly Dictionary<string, Button> _navButtons = [];

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 14);
        var nav = new VBoxContainer { CustomMinimumSize = new Vector2(220, 0) };
        nav.AddThemeConstantOverride("separation", 4);
        foreach (var (id, name, icon) in Pages)
        {
            var pageId = id;
            var b = new Button { Text = name, Icon = Ui.Icon(icon, 24), Alignment = HorizontalAlignment.Left, ToggleMode = true, FocusMode = FocusModeEnum.None };
            b.AddThemeStyleboxOverride("normal", Ui.Box(Colors.Transparent, border: 0, radius: 8, shadow: 0, pad: 10));
            b.AddThemeStyleboxOverride("hover", Ui.Box(new Color(Ui.Yellow, 0.5f), border: 0, radius: 8, shadow: 0, pad: 10));
            b.AddThemeStyleboxOverride("pressed", Ui.Box(Ui.Yellow, border: 2, radius: 8, shadow: 0, pad: 10));
            b.AddThemeStyleboxOverride("hover_pressed", Ui.Box(Ui.Yellow, border: 2, radius: 8, shadow: 0, pad: 10));
            b.AddThemeColorOverride("font_pressed_color", Ui.Ink);
            b.AddThemeColorOverride("font_hover_pressed_color", Ui.Ink);
            b.Pressed += () => ShowPage(pageId);
            _navButtons[id] = b;
            nav.AddChild(b);
        }
        AddChild(nav);
        _page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _page.AddThemeConstantOverride("separation", 12);
        AddChild(Ui.Scroll(_page));
        ShowPage("anzeige");
    }

    public void ShowPage(string id)
    {
        if (_page is null) return;
        foreach (var (key, b) in _navButtons) b.SetPressedNoSignal(key == id);
        Ui.Clear(_page);
        var (_, name, _) = Pages.FirstOrDefault(p => p.Id == id, Pages[0]);
        _page.AddChild(Ui.Title(name, 26));
        switch (id)
        {
            case "personalisierung":
                _page.AddChild(Ui.Label("Hintergrundbild", Ui.Muted));
                var row = new HFlowContainer();
                row.AddThemeConstantOverride("h_separation", 12);
                for (var i = 0; i < GaragixDesktop.Wallpapers.Length; i++)
                {
                    var index = i;
                    var pick = new VBoxContainer();
                    var preview = new Wallpaper { Index = i, CustomMinimumSize = new Vector2(176, 99) };
                    var frame = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
                    frame.AddThemeStyleboxOverride("panel", Ui.Box(Colors.Transparent, border: desktop.WallpaperIndex == i ? 5 : 2,
                        radius: 6, borderColor: desktop.WallpaperIndex == i ? Ui.Orange : Ui.Ink, shadow: 0, pad: 0));
                    frame.AddChild(preview);
                    frame.GuiInput += e =>
                    {
                        if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
                        desktop.WallpaperIndex = index;
                        ShowPage("personalisierung");
                    };
                    pick.AddChild(frame);
                    pick.AddChild(Ui.Label(GaragixDesktop.Wallpapers[i], wrap: false));
                    row.AddChild(pick);
                }
                _page.AddChild(row);
                break;
            case "ton":
                var volume = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = GraphicsSettings.Volume, CustomMinimumSize = new Vector2(300, 24) };
                var shown = Ui.Label(GraphicsSettings.Volume == 0 ? "stumm" : $"{GraphicsSettings.Volume} %", wrap: false);
                volume.ValueChanged += v =>
                {
                    GraphicsSettings.Volume = (int)v;
                    GraphicsSettings.ApplyVolume();
                    GraphicsSettings.Save();
                    shown.Text = v == 0 ? "stumm" : $"{v:0} %";
                };
                var line = new HBoxContainer();
                line.AddChild(Ui.Label("Lautstärke", wrap: false));
                line.AddChild(volume);
                line.AddChild(shown);
                _page.AddChild(line);
                _page.AddChild(Ui.Label("Gilt für das ganze Spiel (wie im Pausemenü).", Ui.Muted));
                break;
            case "garage":
                _page.AddChild(Ui.Label("Firmenname (für deine Homepage im Surfbrett)", Ui.Muted));
                var company = new LineEdit { Text = game.CompanyName };
                company.TextSubmitted += t => { if (t.Trim().Length > 0) game.Execute(new Sim.SetCompanyName(t)); };
                company.FocusExited += () => { if (company.Text.Trim().Length > 0) game.Execute(new Sim.SetCompanyName(company.Text)); };
                _page.AddChild(company);
                var mute = new CheckBox { Text = $"{Sim.Game.BuddyName} stummschalten (er ist nicht beleidigt. Doch.)", ButtonPressed = game.BuddyMuted };
                mute.Toggled += on => game.Execute(new Sim.MuteBuddy(on));
                _page.AddChild(mute);
                var wake = new CheckBox { Text = "Bei kritischem Alarm aus dem Schlaf wecken", ButtonPressed = game.WakeOnCriticalAlert };
                wake.Toggled += on => game.Execute(new Sim.SetWakeOnCriticalAlert(on));
                _page.AddChild(wake);
                break;
            case "info":
                _page.AddChild(Ui.IconLabel("os/logo", "Garagix 1.0 „Schraubenzieher“", null, 48));
                _page.AddChild(Ui.Label("Rechner: Admin-PC (Baujahr: ja) · Prozessor: einer · Arbeitsspeicher: reicht für zwölf Tabs\n" +
                                        "Benutzer: admin · Lizenz: „hab ich vom Kumpel“", Ui.Muted));
                _page.AddChild(Ui.Label($"Bildschirme: {DisplayServer.GetScreenCount()} · Mit dem Knopf „Herauslösen“ in der Titelleiste " +
                                        "wird ein Fenster zu einem echten Fenster, das du auf einen anderen Bildschirm ziehen kannst.", Ui.Muted));
                break;
            default:
                _page.AddChild(Ui.Label("UI-Skalierung (Größe von Text, Symbolen und Fenstern)", Ui.Muted));
                var scales = new HBoxContainer();
                foreach (var percent in GaragixDesktop.UiScales)
                {
                    var p = percent;
                    var b = Ui.Button($"{p} %", () => { desktop.UiScalePercent = p; ShowPage("anzeige"); }, icon: "settings/ui_scale");
                    b.ToggleMode = true;
                    b.SetPressedNoSignal(desktop.UiScalePercent == p);
                    scales.AddChild(b);
                }
                _page.AddChild(scales);
                _page.AddChild(Ui.Label("100 % passt bei Full HD, bei großen oder sehr hohen Auflösungen lieber 125 % oder 150 %.", Ui.Muted));
                var full = new CheckBox { Text = "Vollbild", ButtonPressed = GraphicsSettings.Fullscreen };
                full.Toggled += on =>
                {
                    GraphicsSettings.Fullscreen = on;
                    GraphicsSettings.Apply(GetViewport());
                    GraphicsSettings.Save();
                };
                _page.AddChild(full);
                break;
        }
    }
}
