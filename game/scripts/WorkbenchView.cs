using Godot;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Werkbank-Nahansicht (D-004, docs/features/server-assembly/design.md Regeln 9–11): Die Kamera schaut von oben auf das offene Gehäuse.
/// Teile aus dem Lager auf leuchtende Steckplätze ziehen; mögliche Schritte (Schrauben, Hebel, Paste, Kühler, Kabel, Seitenteil) leuchten
/// als Punkte am Teil und lassen sich anklicken; F = Sichtprüfung. Jede Handlung dauert so lange wie in der Feature-Notiz.
/// </summary>
public partial class WorkbenchView : Control
{
    private readonly Sim.Game _game;
    private readonly Func<IReadOnlyDictionary<Part, Node3D>> _models;
    private readonly Func<Node3D?> _benchServer;
    private readonly Node3D _workbench;
    private readonly Camera3D _camera;
    private readonly Action<string, double> _notify;
    private readonly Action<string> _arms;
    private VBoxContainer _inventory = null!;
    private VBoxContainer _steps = null!;
    private Label _stats = null!;
    private Label _message = null!;
    private ProgressBar _progress = null!;
    private CheckButton _undo = null!;
    private VBoxContainer _inspection = null!;
    private readonly List<Node3D> _hotspots = [];
    private string _signature = "";
    private Action? _pendingAction;
    private double _busyLeft, _busyTotal;
    private Part? _dragging;

    public WorkbenchView(Sim.Game game, Node3D workbench, Camera3D camera, Func<IReadOnlyDictionary<Part, Node3D>> models, Func<Node3D?> benchServer,
        Action<string, double> notify, Action<string> arms)
    {
        _game = game;
        _workbench = workbench;
        _camera = camera;
        _models = models;
        _benchServer = benchServer;
        _notify = notify;
        _arms = arms;
    }

    private Server? Server => _game.WorkbenchServer;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        MouseFilter = MouseFilterEnum.Stop; // Klicks in die 3D-Ansicht landen hier (siehe _GuiInput)

        var left = new PanelContainer { CustomMinimumSize = new Vector2(330, 0) };
        left.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        left.OffsetLeft = 12; left.OffsetTop = 12; left.OffsetBottom = -12; left.OffsetRight = 342;
        AddChild(left);
        var leftBox = new VBoxContainer();
        left.AddChild(leftBox);
        leftBox.AddChild(Ui.Title("Lager", 22));
        leftBox.AddChild(Ui.Label("Teil auf einen leuchtenden Platz ziehen (oder klicken).", Ui.Muted));
        _inventory = new VBoxContainer();
        leftBox.AddChild(Ui.Scroll(_inventory));

        var right = new PanelContainer { CustomMinimumSize = new Vector2(380, 0) };
        right.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        right.OffsetRight = -12; right.OffsetTop = 12; right.OffsetBottom = -12; right.OffsetLeft = -392;
        AddChild(right);
        var rightBox = new VBoxContainer();
        right.AddChild(rightBox);
        var header = new HBoxContainer();
        header.AddChild(Ui.Title("Werkbank", 22));
        header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        header.AddChild(Ui.KeyHint("Esc", "aufstehen"));
        rightBox.AddChild(header);
        _stats = Ui.Label("");
        _stats.AddThemeFontOverride("font", Ui.Mono);
        _stats.AddThemeFontSizeOverride("font_size", 14);
        rightBox.AddChild(_stats);
        _undo = new CheckButton { Text = "Lösen statt festmachen" };
        _undo.Toggled += _ => Rebuild(force: true);
        rightBox.AddChild(_undo);
        _steps = new VBoxContainer();
        rightBox.AddChild(Ui.Scroll(_steps));
        _inspection = new VBoxContainer();
        rightBox.AddChild(_inspection);
        _progress = Ui.Bar(0, Ui.Orange, 340);
        _progress.Visible = false;
        rightBox.AddChild(_progress);
        _message = Ui.Label("");
        rightBox.AddChild(_message);
        var hints = new HBoxContainer();
        hints.AddChild(Ui.KeyHint("F", "Sichtprüfung"));
        hints.AddChild(Ui.KeyHint("R", "lösen/festmachen"));
        rightBox.AddChild(hints);

        Rebuild(force: true);
    }

    public override void _ExitTree() => ClearHotspots();

    // ---------- Aufbau ----------

    private void Rebuild(bool force = false)
    {
        var s = Server;
        var signature = s is null ? $"-{_game.Inventory.Count}" :
            $"{s.Name}:{string.Join(",", s.Parts.Select(p => p.Name + "#" + s.DoneSteps(p).Count))}:{_game.Inventory.Count}:{_undo.ButtonPressed}:{_dragging?.Name}";
        if (!force && signature == _signature) return;
        _signature = signature;
        RebuildInventory();
        RebuildSteps();
        CallDeferred(MethodName.RebuildHotspots);
    }

    private void RebuildInventory()
    {
        Ui.Clear(_inventory);
        foreach (var part in _game.Inventory.OrderBy(p => p.GetType().Name).ThenBy(p => p.Name))
        {
            var item = new PartItem(part, this);
            _inventory.AddChild(item);
        }
        if (_game.Inventory.Count == 0) _inventory.AddChild(Ui.Label("Leer. Teile gibt's im Bitbasar (Surfbrett am Admin-PC).", Ui.Muted));
    }

    private void RebuildSteps()
    {
        Ui.Clear(_steps);
        var s = Server;
        if (s is null)
        {
            _stats.Text = "";
            _steps.AddChild(Ui.Label("Die Werkbank ist leer.", Ui.Muted));
            _steps.AddChild(Ui.Button("+ Neuen Server anfangen", () =>
            {
                var r = _game.StartServerOnWorkbench();
                Say(r.Ok ? $"{r.Value!.Name} liegt bereit. Zuerst ein Gehäuse drauf." : r.Reason!, r.Ok);
                Rebuild(force: true);
            }));
            var floor = _game.Servers.Where(x => x.Location == ServerLocation.Floor).ToList();
            if (_game.CarriedServer is { } carried)
                _steps.AddChild(Ui.Button($"{carried.Name} aus den Armen ablegen", () => Do(_game.PutOnWorkbench(carried), $"{carried.Name} liegt auf der Werkbank.")));
            foreach (var f in floor) _steps.AddChild(Ui.Label($"{f.Name} steht im Raum. Aufheben (E am Server) und herbringen.", Ui.Muted));
            return;
        }

        _stats.Text =
            $"{s.Name}: {(s.IsComplete ? "vollständig" : "unvollständig")}{(s.Chassis is null ? "" : s.SidePanelOn ? ", zu" : ", offen")}\n" +
            $"{s.Cores} Kerne · {s.RamGb} GB · {s.StorageGb} GB · {s.LoadWatts}/{s.Psu?.CapacityWatts ?? 0} W" +
            (s.Psu is not null && !s.PsuSufficient ? "\n⚠ Netzteil zu schwach!" : "");

        var undo = _undo.ButtonPressed;
        var steps = s.AvailableSteps(undo).ToList();
        foreach (var group in steps.GroupBy(i => i.Part))
        {
            _steps.AddChild(Ui.Label($"{Catalog.KindOf(group.Key)} · {group.Key.Name}", Ui.Blue, wrap: false));
            var flow = new HFlowContainer();
            foreach (var issue in group)
            {
                var i = issue;
                var b = Ui.Button(Icon(i.Step) + " " + Assembly.Describe(i.Step), () => StartStep(i.Part, i.Step));
                b.AddThemeFontSizeOverride("font_size", 14);
                flow.AddChild(b);
            }
            _steps.AddChild(flow);
        }
        if (steps.Count == 0) _steps.AddChild(Ui.Label(undo ? "Nichts zu lösen." : "Nichts mehr zu tun. Fertig? Dann aufheben und ins Regal!", Ui.Muted));

        _steps.AddChild(new HSeparator());
        var removable = s.Parts.Where(p => s.DoneSteps(p).Count == 0 && (p is not Chassis || s.Parts.Count() == 1)).ToList();
        if (removable.Count > 0)
        {
            _steps.AddChild(Ui.Label("Ausbauen (alles gelöst):", Ui.Muted));
            var flow = new HFlowContainer();
            foreach (var part in removable)
            {
                var p = part;
                flow.AddChild(Ui.Button($"↑ {p.Name}", () => Busy(_game.InstallSeconds, () => Do(_game.RemovePart(s, p, handsOn: true), $"{p.Name} ist raus.")), true));
            }
            _steps.AddChild(flow);
        }
        var actions = new HFlowContainer();
        actions.AddChild(Ui.Button($"Entstauben ({_game.DustSprays})", () => Do(_game.Dust(s), "Pffft! Staubwolke."), _game.DustSprays > 0));
        actions.AddChild(Ui.Button("Aufheben", () =>
        {
            var r = _game.PickUp(s);
            Do(r, $"{s.Name} ist in deinen Armen. Ab ins Regal (E am Regal).");
            if (r.Ok) _arms("grab");
        }, s.IsClosed && s.IsComplete));
        _steps.AddChild(actions);
        if (_game.LeftoverScrews > 0) _steps.AddChild(Ui.Label($"Übrige Schrauben: {_game.LeftoverScrews}. Das ist normal. Glaube ich.", Ui.Muted));
    }

    private static string Icon(string step) =>
        Assembly.IsScrew(step) ? "⊕" : Assembly.IsCable(step) ? "⌁" : step switch
        {
            Assembly.Panel => "□",
            Assembly.Lever => "↓",
            Assembly.Paste => "●",
            Assembly.Cooler => "❄",
            Assembly.IoShield => "▭",
            _ => "•",
        };

    // ---------- Hotspots in 3D ----------

    private void ClearHotspots()
    {
        foreach (var h in _hotspots) if (IsInstanceValid(h)) h.QueueFree();
        _hotspots.Clear();
    }

    private void RebuildHotspots()
    {
        ClearHotspots();
        var s = Server;
        if (s is null) return;
        var models = _models();
        var center = _benchServer()?.GlobalPosition ?? _workbench.GlobalPosition + new Vector3(0, 0.95f, 0);

        // Schritte als leuchtende Punkte am Teil
        var undo = _undo.ButtonPressed;
        foreach (var group in s.AvailableSteps(undo).GroupBy(i => i.Part))
        {
            var basePos = models.TryGetValue(group.Key, out var node) ? node.GlobalPosition : center;
            var list = group.ToList();
            for (var k = 0; k < list.Count; k++)
            {
                var angle = k * Mathf.Tau / Math.Max(list.Count, 1);
                var pos = basePos + new Vector3(Mathf.Cos(angle) * 0.06f, 0.06f + 0.01f * (k % 2), Mathf.Sin(angle) * 0.06f);
                var color = Assembly.IsScrew(list[k].Step) ? Ui.Yellow : Assembly.IsCable(list[k].Step) ? Ui.Orange : Ui.Green;
                AddHotspot(pos, 0.018f, color, "step", $"{s.Parts.ToList().IndexOf(list[k].Part)}|{list[k].Step}");
            }
        }

        // Beim Ziehen: passende Steckplätze leuchten
        if (_dragging is { } part)
            foreach (var (name, pos) in SlotsFor(part, models, center))
                AddHotspot(pos, 0.04f, Ui.Blue, "slot", name);
    }

    /// <summary>Wo das Teil hin könnte: Modell-Slots (slot_board, slot_psu, bay_N, slot_cpu_N, slot_ram_N, slot_nic) oder die Gehäusemitte.</summary>
    private IEnumerable<(string Name, Vector3 Pos)> SlotsFor(Part part, IReadOnlyDictionary<Part, Node3D> models, Vector3 center)
    {
        var s = Server;
        if (s is null) yield break;
        if (s.Chassis is null)
        {
            if (part is Chassis) yield return ("chassis", center);
            yield break;
        }
        var chassis = models.TryGetValue(s.Chassis, out var c) ? c : null;
        var board = s.Board is not null && models.TryGetValue(s.Board, out var b) ? b : null;
        Vector3 At(Node3D? root, string slot, Vector3 fallback) => root is not null && Models.Find(root, slot) is { } n ? n.GlobalPosition : fallback;
        switch (part)
        {
            case Motherboard when s.Board is null: yield return ("board", At(chassis, "slot_board", center)); break;
            case PowerSupply when s.Psu is null: yield return ("psu", At(chassis, "slot_psu", center + new Vector3(0.1f, 0, 0))); break;
            case Drive: yield return ("drive", At(chassis, $"bay_{s.Drives.Count}", center + new Vector3(-0.1f, 0, 0.05f * s.Drives.Count))); break;
            case Cpu when board is not null: yield return ("cpu", At(board, $"slot_cpu_{s.Cpus.Count}", board.GlobalPosition)); break;
            case Ram when board is not null: yield return ("ram", At(board, $"slot_ram_{s.RamModules.Count}", board.GlobalPosition + new Vector3(0.05f, 0, 0))); break;
            case NetworkCard when board is not null && s.Nic is null: yield return ("nic", At(board, "slot_nic", board.GlobalPosition + new Vector3(-0.05f, 0, 0))); break;
        }
    }

    private void AddHotspot(Vector3 position, float radius, Color color, string kind, string data)
    {
        var area = new Area3D { InputRayPickable = true };
        area.SetMeta("kind", kind);
        area.SetMeta("data", data);
        area.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = radius * 1.6f } });
        area.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = radius, Height = radius * 2 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = color, EmissionEnabled = true, Emission = color, EmissionEnergyMultiplier = 2f,
                NoDepthTest = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        });
        _workbench.GetParent().AddChild(area);
        area.GlobalPosition = position;
        _hotspots.Add(area);
        var tween = area.CreateTween().SetLoops();
        tween.TweenProperty(area, "scale", Vector3.One * 1.3f, 0.5);
        tween.TweenProperty(area, "scale", Vector3.One, 0.5);
    }

    private Area3D? Pick(Vector2 screen)
    {
        var from = _camera.ProjectRayOrigin(screen);
        var to = from + _camera.ProjectRayNormal(screen) * 4;
        var query = PhysicsRayQueryParameters3D.Create(from, to);
        query.CollideWithAreas = true;
        query.CollideWithBodies = false;
        var hit = _camera.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 && hit["collider"].AsGodotObject() is Area3D a && a.HasMeta("kind") ? a : null;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mb && Pick(mb.Position) is { } area && area.GetMeta("kind").AsString() == "step")
        {
            var data = area.GetMeta("data").AsString().Split('|');
            var s = Server;
            if (s is null) return;
            var part = s.Parts.ElementAtOrDefault(int.Parse(data[0]));
            if (part is not null) StartStep(part, data[1]);
            AcceptEvent();
        }
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => _dragging is not null;

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        var part = _dragging;
        EndDrag();
        if (part is null) return;
        if (Pick(atPosition) is { } area && area.GetMeta("kind").AsString() == "slot") Insert(part);
        else Say("Daneben. Zieh das Teil auf einen leuchtenden Platz.", false);
    }

    public void BeginDrag(Part part)
    {
        _dragging = part;
        Rebuild(force: true);
    }

    public void EndDrag()
    {
        _dragging = null;
        Rebuild(force: true);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd && _dragging is not null) EndDrag();
    }

    // ---------- Handlungen ----------

    public void Insert(Part part)
    {
        if (_busyLeft > 0) return;
        if (Server is null)
        {
            var r = _game.StartServerOnWorkbench();
            if (!r.Ok)
            {
                Say(r.Reason!, false);
                return;
            }
        }
        var s = Server!;
        _arms("insert");
        Busy(_game.InstallSeconds, () =>
        {
            var result = _game.InstallPart(s, part, handsOn: true);
            Do(result, part is Chassis ? $"{part.Name} liegt bereit. Seitenteil ist zu: erst die Rändelschrauben lösen (Häkchen „Lösen“)." : $"{part.Name} sitzt. Jetzt festmachen!");
            if (result.Ok) Sfx.Play("click", -8);
        });
    }

    private void StartStep(Part part, string step)
    {
        if (_busyLeft > 0 || Server is not { } s) return;
        var seconds = Assembly.IsScrew(step) ? _game.ScrewSeconds : Assembly.IsCable(step) ? _game.CableSeconds : _game.InstallSeconds * 0.5;
        var undo = _undo.ButtonPressed;
        _arms(Assembly.IsCable(step) ? (undo ? "pull" : "insert") : "grab");
        if (Assembly.IsScrew(step)) Sfx.Play("screw", -10);
        Busy(seconds, () =>
        {
            var r = _game.ToggleStep(s, part, step, undo);
            if (!r.Ok)
            {
                Say(r.Reason!, false);
                return;
            }
            Sfx.Play("click", -10);
            if (r.Value)
            {
                Sfx.Play("drop", -6);
                Say("Pling … pling … pling. Die Schraube ist runtergefallen. Suchen …", false);
                Busy(Sim.Tuning.ScrewSearchSeconds, () => Say("Gefunden! Unter der Werkbank, natürlich.", true));
                return;
            }
            Say($"{(undo ? "Gelöst" : "Erledigt")}: {Assembly.Describe(step)}", true);
        });
    }

    private void Busy(double seconds, Action then)
    {
        _busyLeft = _busyTotal = seconds;
        _pendingAction = then;
        _progress.Visible = true;
    }

    private void Inspect()
    {
        if (Server is not { } s || _busyLeft > 0) return;
        Busy(Sim.Tuning.InspectionSeconds * _game.WorkFactor, () =>
        {
            Ui.Clear(_inspection);
            var issues = Sim.Game.Inspect(s);
            _inspection.AddChild(Ui.Label(issues.Count == 0 ? "Sichtprüfung: alles fest, alles gesteckt. Top!" : $"Sichtprüfung: {issues.Count} offen", issues.Count == 0 ? Ui.Green : Ui.Warn));
            foreach (var i in issues.Take(8)) _inspection.AddChild(Ui.Label($"• {i}", Ui.Muted));
            if (issues.Count > 8) _inspection.AddChild(Ui.Label($"… und {issues.Count - 8} weitere", Ui.Muted));
        });
    }

    public override void _Process(double delta)
    {
        if (_busyLeft > 0)
        {
            _busyLeft -= delta;
            _progress.Value = 1 - _busyLeft / _busyTotal;
            if (_busyLeft <= 0)
            {
                _progress.Visible = false;
                var action = _pendingAction;
                _pendingAction = null;
                action?.Invoke();
            }
        }
        Rebuild();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.F) Inspect();
        else if (key.Keycode == Key.R) _undo.ButtonPressed = !_undo.ButtonPressed;
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void Do(ActionResult result, string success)
    {
        Say(result.Ok ? success : result.Reason!, result.Ok);
        Rebuild(force: true);
    }

    private void Say(string text, bool ok)
    {
        _message.Text = text;
        _message.Modulate = ok ? Ui.Good : Ui.Bad;
        if (!ok) Sfx.Play("beep", -16);
    }

    /// <summary>Eintrag im Lager: ziehbar, Klick baut direkt ein.</summary>
    private partial class PartItem(Part part, WorkbenchView view) : Button
    {
        public override void _Ready()
        {
            Text = $"{Catalog.KindOf(part)} · {part.Name}\n{Catalog.Describe(part)} · " + (part.IsBroken ? "KAPUTT" : $"{part.ConditionPercent} %");
            Alignment = HorizontalAlignment.Left;
            AddThemeFontSizeOverride("font_size", 14);
            if (part.IsBroken) Modulate = Ui.Bad;
            Pressed += () => view.Insert(part);
        }

        public override Variant _GetDragData(Vector2 atPosition)
        {
            var preview = Ui.Card(Ui.Yellow, Ui.Label(part.Name, wrap: false));
            SetDragPreview(preview);
            view.BeginDrag(part);
            return part.Name;
        }
    }
}
