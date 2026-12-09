using Godot;
using RackRise.Sim;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Lagerregal in der Ecke rechts vorn (Server-Bau Regel 16): eingelagerte Server auf den unteren Böden,
/// Teile in Kisten (Kleinteile) und Umzugskartons (große Teile) mit Beschriftung.
/// </summary>
public partial class Main
{
    private static readonly Vector3 StoragePos = new(2.68f, 0f, 1.55f);
    private const float StorageYaw = -90f; // Vorderseite zeigt in den Raum (−X)
    private static readonly string[] CartonKinds = ["Gehäuse", "Mainboard", "Netzteil"];
    private static readonly string[] BinKinds = ["CPU", "RAM", "Platte", "Netzwerkkarte"];

    private Node3D _storageRoot = null!;
    private Node3D? _storageShelf;
    private readonly Dictionary<Server, (Node3D Node, string Signature)> _storedServers = [];
    private readonly Dictionary<string, Label3D> _binLabels = [];

    private void BuildStorage()
    {
        _storageRoot = new Node3D { Name = "Lager", Position = StoragePos, RotationDegrees = new Vector3(0, StorageYaw, 0) };
        AddChild(_storageRoot);
        _storageShelf = Models.Spawn("furniture/storage_shelf.glb");
        if (_storageShelf is not null) _storageRoot.AddChild(_storageShelf);
        // Kollision und E für das ganze Regal (gedreht: Breite liegt auf Z)
        AddSolid("Lagerregal", new Vector3(0.55f, 1.9f, 1.2f), StoragePos + new Vector3(0, 0.95f, 0), new Color(0.7f, 0.72f, 0.75f), "lager", visible: _storageShelf is null);

        for (var i = 0; i < CartonKinds.Length; i++) AddContainer(CartonKinds[i], "props/moving_box.glb", $"carton_slot_{i}", new Vector3(-0.38f + 0.38f * i, 1.76f, 0), new Vector3(0.36f, 0.3f, 0.45f), new Color(0.72f, 0.55f, 0.35f));
        for (var i = 0; i < BinKinds.Length; i++) AddContainer(BinKinds[i], "props/parts_bin.glb", $"box_slot_{i}", new Vector3(-0.42f + 0.28f * i, 1.19f, 0), new Vector3(0.25f, 0.18f, 0.4f), new Color(0.2f, 0.4f, 0.85f));
    }

    /// <summary>Anker im Lagerregal; ohne Modell ein Platz an der berechneten Stelle.</summary>
    private Node3D StorageSlot(string anchor, Vector3 fallback)
    {
        if (_storageShelf is not null && Models.Find(_storageShelf, anchor) is { } found) return found;
        var spot = _storageRoot.GetNodeOrNull<Node3D>(anchor);
        if (spot is not null) return spot;
        spot = new Node3D { Name = anchor, Position = fallback };
        _storageRoot.AddChild(spot);
        return spot;
    }

    private void AddContainer(string kind, string model, string anchor, Vector3 fallback, Vector3 size, Color color)
    {
        var slot = StorageSlot(anchor, fallback);
        var box = Models.Spawn(model);
        if (box is null)
        {
            box = new Node3D();
            box.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, Position = new Vector3(0, size.Y / 2, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = color } });
        }
        slot.AddChild(box);
        var label = new Label3D
        {
            FontSize = 40, PixelSize = 0.001f, Modulate = new Color(0.1f, 0.1f, 0.12f), OutlineModulate = Colors.White, OutlineSize = 8,
            Position = Models.Find(box, "label") is { } l ? l.Position + new Vector3(0, 0, 0.005f) : new Vector3(0, size.Y * 0.55f, size.Z / 2 + 0.005f),
        };
        box.AddChild(label);
        _binLabels[kind] = label;
    }

    private void UpdateStorage()
    {
        foreach (var (kind, label) in _binLabels)
        {
            var count = _game.Inventory.Count(p => Game.BinOf(p) == kind);
            var name = kind == "Netzwerkkarte" ? "NIC" : kind;
            label.Text = count == 0 ? $"{name} –" : $"{name} ×{count}";
        }

        foreach (var gone in _storedServers.Keys.Where(s => s.Location != ServerLocation.Storage || !_game.Servers.Contains(s)).ToList())
        {
            _storedServers[gone].Node.QueueFree();
            _storedServers.Remove(gone);
        }
        foreach (var server in _game.StoredServers)
        {
            var signature = $"{server.RackSlot}:{server.IsClosed && server.IsComplete}:{server.Parts.Count()}";
            if (_storedServers.TryGetValue(server, out var shown) && shown.Signature == signature) continue;
            shown.Node?.QueueFree();
            var slot = server.RackSlot ?? 0;
            var model = (!server.IsClosed || !server.IsComplete ? BuildOpenServer(server, []) : Models.Spawn("servers/server_blechkiste_2000.glb"))
                        ?? new MeshInstance3D { Mesh = new BoxMesh { Size = ServerSize }, Position = new Vector3(0, ServerSize.Y / 2, 0) };
            StorageSlot($"server_slot_{slot}", new Vector3(-0.38f + 0.38f * (slot % 3), slot < 3 ? 0.05f : 0.62f, 0)).AddChild(model);
            _storedServers[server] = (model, signature);
        }
    }

    private void StoreCarried(Server server)
    {
        var r = _game.StoreServer(server);
        if (r.Ok) _player.PlayArms("insert");
        _hud.Notify(r.Ok ? $"{server.Name} steht im Lager. Ausgeschaltet, ohne Kabel." : r.Reason!);
    }

    private void TakeOutOfStorage(Server server)
    {
        var r = _game.PickUp(server);
        if (r.Ok)
        {
            _player.PlayArms("grab");
            ClosePanel();
        }
        _hud.Notify(r.Ok ? $"{server.Name} ist in deinen Armen. Abstellen (G), Werkbank (E) oder Regal." : r.Reason!);
    }
}

/// <summary>Lager-Fenster: eingelagerte Server zum Herausnehmen, Teile nach Kisten mit Wert und Verkaufen.</summary>
public partial class StoragePanel(Game game, Action<Server> takeOut) : GarageDialog("Lagerregal", 640, "device/server")
{
    protected override double RefreshSeconds => 1;

    protected override void Build()
    {
        var stored = game.StoredServers.OrderBy(s => s.RackSlot).ToList();
        Content.AddChild(Ui.Title($"Server im Lager ({stored.Count}/{Tuning.StorageServerSlots})", 18));
        if (stored.Count == 0) Content.AddChild(Ui.Label("Keiner. Getragenen Server mit E am Regal einlagern.", Ui.Muted));
        foreach (var server in stored)
        {
            var s = server;
            var row = new HBoxContainer();
            var state = !s.IsComplete ? "unfertig" : !s.IsClosed ? "offen" : "fertig";
            row.AddChild(Ui.Label($"{s.Name} · {state} · {s.Parts.Count()} Teile · Teilewert {Ui.Euro(Game.StripValue(s))}", null, wrap: false));
            row.AddChild(Ui.Button("Herausnehmen", () => takeOut(s), game.CarriedServer is null && game.CarriedDevice is null, "action/pick_up"));
            Content.AddChild(row);
        }

        Content.AddChild(new HSeparator());
        Content.AddChild(Ui.Title($"Teile ({game.Inventory.Count})", 18));
        if (game.Inventory.Count == 0) Content.AddChild(Ui.Label("Alle Kisten leer. Nachschub: bitbasar.gx, blechbude.gx oder packpferd.gx.", Ui.Muted));
        var list = new VBoxContainer();
        foreach (var group in game.Inventory.GroupBy(Game.BinOf).OrderBy(g => g.Key))
        {
            list.AddChild(Ui.Label($"{group.Key} ({group.Count()})", Ui.Blue, wrap: false));
            foreach (var part in group.OrderBy(p => p.Name))
            {
                var p = part;
                var row = new HBoxContainer();
                row.AddChild(Ui.Label($"{p.Name} · {Catalog.Describe(p)} · {p.ConditionPercent} %{(p.IsBroken ? " · KAPUTT" : "")} · {Ui.Euro(Game.SellPrice(p))}", p.IsBroken ? Ui.Bad : null, wrap: false));
                row.AddChild(Ui.Button("Verkaufen", () => Say(game.Sell(p), $"{p.Name} an Schrotti verkauft."), !p.IsBroken));
                list.AddChild(row);
            }
        }
        var scroll = Ui.Scroll(list);
        scroll.CustomMinimumSize = new Vector2(0, 360);
        Content.AddChild(scroll);
        Content.AddChild(Ui.Label("Teile kommen aus den Lieferkartons automatisch in die Kisten. Einbauen geht an der Werkbank.", Ui.Muted));
    }
}
