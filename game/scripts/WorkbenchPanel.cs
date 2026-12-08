using Godot;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Werkbank: Teile aus dem Inventar in einen Server bauen und wieder ausbauen.
/// Greybox-Version als Fenster; die 3D-Nahansicht mit Ziehen auf Steckplätze (D-004) kommt mit den Modellen.
/// </summary>
public partial class WorkbenchPanel : Control
{
    private readonly Sim.Game _game;
    private Server? _server;
    private VBoxContainer _inventory = null!;
    private VBoxContainer _installed = null!;
    private Label _stats = null!;
    private Label _message = null!;
    private HBoxContainer _serverBar = null!;

    public WorkbenchPanel(Sim.Game game) => _game = game;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var (root, content) = Ui.Window("Werkbank");
        AddChild(root);

        _serverBar = new HBoxContainer();
        content.AddChild(_serverBar);

        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 24);
        content.AddChild(columns);

        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        left.AddChild(Ui.Label("Inventar (klicken = einbauen)", Ui.Muted));
        _inventory = new VBoxContainer();
        left.AddChild(Ui.Scroll(_inventory));
        columns.AddChild(left);

        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        right.AddChild(Ui.Label("Im Server (klicken = ausbauen)", Ui.Muted));
        _installed = new VBoxContainer();
        right.AddChild(Ui.Scroll(_installed));
        _stats = new Label();
        _stats.AddThemeFontOverride("font", Ui.Mono);
        right.AddChild(_stats);
        columns.AddChild(right);

        _message = Ui.Label("");
        content.AddChild(_message);

        _server = _game.Servers.FirstOrDefault();
        Refresh();
    }

    private void Refresh()
    {
        Ui.Clear(_serverBar);
        _serverBar.AddChild(Ui.Label("Server auf der Werkbank: ", wrap: false));
        foreach (var server in _game.Servers)
        {
            var s = server;
            var button = Ui.Button(s.Name, () => { _server = s; Refresh(); });
            button.Disabled = ReferenceEquals(s, _server);
            _serverBar.AddChild(button);
        }
        _serverBar.AddChild(Ui.Button("+ Neuer Server", () =>
        {
            _server = _game.AddServer($"kiste{_game.Servers.Count + 1}");
            Refresh();
        }));

        Ui.Clear(_inventory);
        foreach (var part in _game.Inventory.OrderBy(p => p.GetType().Name).ThenBy(p => p.Name))
        {
            var p = part;
            _inventory.AddChild(Ui.Button($"{Describe(p)}", () => Install(p), _server is not null));
        }
        if (_game.Inventory.Count == 0) _inventory.AddChild(Ui.Label("Leer. Der Gebrauchtmarkt kommt in M2.", Ui.Muted));

        Ui.Clear(_installed);
        if (_server is null)
        {
            _installed.AddChild(Ui.Label("Noch kein Server. Leg mit „+ Neuer Server“ einen an.", Ui.Muted));
            _stats.Text = "";
            return;
        }

        foreach (var part in _server.Parts)
        {
            var p = part;
            _installed.AddChild(Ui.Button(Describe(p), () => Remove(p)));
        }

        _stats.Text =
            $"{_server.Name}: {(_server.IsComplete ? "vollständig" : "unvollständig")}, {(_server.IsPoweredOn ? "läuft" : "aus")}\n" +
            $"Kerne {_server.Cores} · RAM {_server.RamGb} GB · Platte {_server.StorageGb} GB · Netz {_server.NetworkGbit} Gbit\n" +
            $"Verbrauch {_server.LoadWatts} W / Netzteil {_server.Psu?.CapacityWatts ?? 0} W" +
            (_server.Psu is not null && !_server.PsuSufficient ? "  ⚠ Netzteil zu schwach!" : "");

        var power = _server.IsPoweredOn
            ? Ui.Button("Ausschalten", () => { _server.PowerOff(); Refresh(); })
            : Ui.Button("Einschalten", () => Report(_server.PowerOn(), "Läuft! Weiter geht's am Admin-PC: ssh " + _server.Name));
        _installed.AddChild(new HSeparator());
        _installed.AddChild(power);
    }

    private static string Describe(Part part) => part switch
    {
        Chassis c => $"Gehäuse · {c.Name} ({c.MaxBoard}, {c.DriveBays} Schächte{(c.HotSwap ? ", Hot-Swap" : "")})",
        Motherboard b => $"Board · {b.Name} ({b.Socket}, {b.Memory}, {b.RamSlots} RAM-Slots)",
        Cpu c => $"CPU · {c.Name} ({c.Socket}, {c.Cores} Kerne, {c.Watts} W)",
        Ram r => $"RAM · {r.Name}",
        Drive d => $"Platte · {d.Name} ({d.SizeGb} GB, Zustand {d.ConditionPercent} %)",
        PowerSupply p => $"Netzteil · {p.Name} ({p.CapacityWatts} W)",
        NetworkCard n => $"Netzwerkkarte · {n.Name} ({n.Gbit} Gbit)",
        _ => part.Name,
    };

    private void Install(Part part)
    {
        if (_server is null) return;
        Report(_game.InstallPart(_server, part), $"{part.Name} eingebaut.");
    }

    private void Remove(Part part)
    {
        if (_server is null) return;
        Report(_game.RemovePart(_server, part), $"{part.Name} ausgebaut.");
    }

    private void Report(ActionResult result, string success)
    {
        _message.Text = result.Ok ? success : result.Reason;
        _message.Modulate = result.Ok ? Ui.Good : Ui.Bad;
        Refresh();
    }
}
