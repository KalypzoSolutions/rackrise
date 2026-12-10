using Godot;
using RackRise.Sim;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Nahansicht an der Werkbank und beim Warten am Aufstellort (D-004, D-023, docs/features/server-assembly/design.md Regeln 9–11, 14).
/// Kamera kreist mit rechter Maustaste um den Server, Mausrad zoomt zum Mauszeiger, mittlere Maustaste/Leertaste verschiebt;
/// A/D dreht den Server, W/S kippt ihn, Q/E dreht stufenlos, R setzt zurück, Tab springt zum nächsten Schritt.
/// Teile aus dem Lager auf leuchtende Steckplätze ziehen; mögliche Schritte (Schrauben, Hebel, Paste, Kühler, Kabel, Seitenteil) leuchten
/// als Punkte am Teil und lassen sich anklicken; F = Sichtprüfung. Jede Handlung dauert so lange wie in der Feature-Notiz.
/// </summary>
public partial class WorkbenchView : Control
{
    private readonly Sim.Game _game;
    private readonly Func<IReadOnlyDictionary<Part, Node3D>> _models;
    private readonly Func<Node3D?> _benchServer;
    private readonly Func<Server?> _server;
    private readonly Node3D _anchor;
    private readonly Camera3D _camera;
    private readonly Action<string, double> _notify;
    private readonly Action<string> _arms;
    private readonly Action<Transform3D> _moveCamera;
    private readonly string _title;
    private PanelContainer _keyBar = null!;

    // Kamera (Regel 14, Zahlen in docs/features/server-assembly/design.md): Kugel um _target
    private const float MinDistance = 0.08f, MaxDistance = 1.2f, DefaultDistance = 0.5f;
    private static readonly float MinPitch = Mathf.DegToRad(-10), MaxPitch = Mathf.DegToRad(85), DefaultPitch = Mathf.Atan2(0.30f, 0.40f);
    private const float OrbitSpeed = 0.006f, FlyToSeconds = 0.4f;
    private Vector3 _target;
    private float _distance = DefaultDistance, _yaw, _pitch = DefaultPitch;
    private double _controlIn = 0.65; // erst nach der Kamerafahrt von Main übernehmen
    private bool _orbiting, _panning;
    private Tween? _fly;

    // Server drehen: A/D 90°, W/S kippen, Q/E 120°/s; animiert 0,3 s mit Nachfedern
    private const float ServerHeight = 0.5f, ServerWidth = 0.22f, TurnSeconds = 0.3f, SpinDegreesPerSecond = 120f;
    private float _serverYaw, _serverTilt, _shownYaw, _shownTilt;
    private Tween? _turn;
    private VBoxContainer _inventory = null!;
    private VBoxContainer _steps = null!;
    private Label _stats = null!;
    private Control _psuWarning = null!;
    private Label _message = null!;
    private ProgressBar _progress = null!;
    private CheckButton _undo = null!;
    private VBoxContainer _inspection = null!;
    private readonly List<Node3D> _hotspots = [];
    private string _signature = "";
    private Action? _pendingAction;
    private double _busyLeft, _busyTotal;
    private Part? _dragging;

    public WorkbenchView(Sim.Game game, Func<Server?> server, Node3D anchor, Camera3D camera, Func<IReadOnlyDictionary<Part, Node3D>> models,
        Func<Node3D?> benchServer, Action<string, double> notify, Action<string> arms, Action<Transform3D> moveCamera, string title)
    {
        _game = game;
        _server = server;
        _anchor = anchor;
        _camera = camera;
        _models = models;
        _benchServer = benchServer;
        _notify = notify;
        _arms = arms;
        _moveCamera = moveCamera;
        _title = title;
    }

    private Server? Server => _server();

    /// <summary>Schritte, die hier gehen: an der Werkbank alle, vor Ort nur Seitenteil, Platten, RAM (Regel 14).</summary>
    private IEnumerable<AssemblyIssue> Steps(Server s) =>
        s.AvailableSteps(_undo.ButtonPressed).Where(i => AtWorkbench || Sim.Game.CanWorkOn(s, i.Part).Ok);

    /// <summary>Im Regal ist kein Platz zum Drehen und Kippen.</summary>
    private bool CanTurn => AtWorkbench || Server?.Location != ServerLocation.Rack;
    private bool AtWorkbench => _title == "Werkbank";
    private Vector3 Center => _anchor.GlobalPosition + _anchor.GlobalBasis.Y * (ServerHeight / 2);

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
        header.AddChild(Ui.Title(_title, 22));
        header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        header.AddChild(Ui.KeyHint("Esc", "aufstehen"));
        rightBox.AddChild(header);
        _stats = Ui.Label("");
        _stats.AddThemeFontOverride("font", Ui.Mono);
        _stats.AddThemeFontSizeOverride("font_size", 14);
        rightBox.AddChild(_stats);
        _psuWarning = Ui.IconLabel("bench/warning", "Netzteil zu schwach!", Ui.Red);
        rightBox.AddChild(_psuWarning);
        _undo = new CheckButton { Text = "Lösen statt festmachen" };
        _undo.Toggled += _ => Rebuild(force: true);
        rightBox.AddChild(_undo);
        // Maus-Weg für jede Taste (D-024): Drehen, Kippen, Ansicht, nächster Schritt, Prüfen
        var view = new HFlowContainer();
        view.AddChild(ViewButton("⟲", "Nach links drehen", () => TurnBy(90)));
        view.AddChild(ViewButton("⟳", "Nach rechts drehen", () => TurnBy(-90)));
        view.AddChild(ViewButton("Kippen", "Auf die Seite legen / aufrichten", () => TiltToggle()));
        view.AddChild(Ui.Button("", () => ResetView(), icon: "bench/reset_view"));
        view.AddChild(Ui.Button("Weiter", NextStep, icon: "bench/next_step"));
        view.AddChild(Ui.Button("Prüfen", Inspect, icon: "action/inspect"));
        rightBox.AddChild(view);
        _steps = new VBoxContainer();
        rightBox.AddChild(Ui.Scroll(_steps));
        _inspection = new VBoxContainer();
        rightBox.AddChild(_inspection);
        _progress = Ui.Bar(0, Ui.Orange, 340);
        _progress.Visible = false;
        rightBox.AddChild(_progress);
        _message = Ui.Label("");
        rightBox.AddChild(_message);
        // Tastenleiste unten (H blendet sie aus)
        _keyBar = new PanelContainer();
        _keyBar.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        _keyBar.GrowHorizontal = GrowDirection.Both;
        _keyBar.GrowVertical = GrowDirection.Begin;
        _keyBar.OffsetBottom = -12;
        var keys = new HFlowContainer { CustomMinimumSize = new Vector2(400, 0) }; // passt zwischen Lager und Schritte
        static string K(string id) => Controls.KeyText(id);
        var hints = GraphicsSettings.MouseHints
            ? new[] { ("RMT", "schauen"), ("Rad", "zoom"), ("MMT", "schieben"), ("Doppelklick", "heran / zurück"), ("Ziehen", "einbauen"), ("M4", "aufstehen") }
            : new[]
            {
                ("RMT", "schauen"), ("Rad", "zoom"), (K("nah_schieben"), "schieben"), ($"{K("nah_drehen_links")}/{K("nah_drehen_rechts")}", "drehen"),
                ($"{K("nah_kippen")}/{K("nah_aufrichten")}", "kippen"), ($"{K("nah_frei_links")}/{K("nah_frei_rechts")}", "frei"),
                (K("nah_ansicht"), "zurück"), (K("nah_weiter"), "weiter"), (K("nah_loesen"), "lösen"), (K("nah_pruefen"), "prüfen"), (K("nah_leiste"), "aus"),
            };
        foreach (var (key, text) in hints)
            keys.AddChild(Ui.KeyHint(key, text));
        _keyBar.AddChild(keys);
        AddChild(_keyBar);

        ResetView(fly: false);
        _moveCamera(OrbitTransform());
        Rebuild(force: true);
    }

    // ---------- Kamera und Drehen (Regel 14) ----------

    private float AnchorYaw()
    {
        var z = _anchor.GlobalBasis.Z;
        return Mathf.Atan2(z.X, z.Z);
    }

    private Transform3D OrbitTransform()
    {
        var offset = new Vector3(Mathf.Cos(_pitch) * Mathf.Sin(_yaw), Mathf.Sin(_pitch), Mathf.Cos(_pitch) * Mathf.Cos(_yaw)) * _distance;
        var eye = _target + offset;
        eye.Y = Mathf.Max(eye.Y, _anchor.GlobalPosition.Y + 0.03f); // nie durch die Tischplatte oder den Boden
        return new Transform3D(Basis.Identity, eye).LookingAt(_target, Vector3.Up);
    }

    private void ResetView(bool fly = true)
    {
        Turn(0, 0);
        FlyTo(Center, DefaultDistance, AnchorYaw(), DefaultPitch, fly);
    }

    private void FlyTo(Vector3 target, float distance, float? yaw = null, float? pitch = null, bool fly = true)
    {
        _fly?.Kill();
        var (t0, d0, y0, p0) = (_target, _distance, _yaw, _pitch);
        var (t1, d1, y1, p1) = (target, Mathf.Clamp(distance, MinDistance, MaxDistance), yaw ?? _yaw, pitch ?? _pitch);
        y1 = y0 + Mathf.Wrap(y1 - y0, -Mathf.Pi, Mathf.Pi); // kürzester Weg
        void Set(float k) => (_target, _distance, _yaw, _pitch) = (t0.Lerp(t1, k), Mathf.Lerp(d0, d1, k), Mathf.Lerp(y0, y1, k), Mathf.Lerp(p0, p1, k));
        if (!fly) { Set(1); return; }
        _fly = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _fly.TweenMethod(Callable.From<float>(Set), 0f, 1f, FlyToSeconds);
    }

    private void Turn(float yaw, float tilt)
    {
        _serverYaw = yaw;
        _serverTilt = tilt;
        _turn?.Kill();
        var (y0, t0) = (_shownYaw, _shownTilt);
        _turn = CreateTween().SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _turn.TweenMethod(Callable.From<float>(k => (_shownYaw, _shownTilt) = (Mathf.Lerp(y0, yaw, k), Mathf.Lerp(t0, tilt, k))), 0f, 1f, TurnSeconds);
        _turn.TweenCallback(Callable.From(() => RebuildHotspots()));
    }

    /// <summary>Server um seine Mitte drehen; gekippt liegt er auf der Seite, offene Seite nach oben.</summary>
    private void ApplyServerTurn()
    {
        if (_benchServer() is not { } node || !IsInstanceValid(node)) return;
        var lying = Mathf.Clamp(_shownTilt / 90f, 0f, 1.2f);
        var centerHeight = Mathf.Lerp(ServerHeight / 2, ServerWidth / 2, lying);
        var basis = new Basis(Vector3.Up, Mathf.DegToRad(90 + _shownYaw)) * new Basis(Vector3.Back, Mathf.DegToRad(-_shownTilt));
        node.Transform = new Transform3D(Basis.Identity, new Vector3(0, centerHeight, 0)) * new Transform3D(basis, Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3(0, -ServerHeight / 2, 0));
    }

    /// <summary>Teil unter dem Mauszeiger (am nächsten auf dem Bildschirm, höchstens 60 px).</summary>
    private Part? PartNear(Vector2 screen)
    {
        Part? best = null;
        var bestDistance = 60f;
        foreach (var (part, node) in _models())
        {
            if (!IsInstanceValid(node) || part is Chassis || _camera.IsPositionBehind(node.GlobalPosition)) continue;
            var d = _camera.UnprojectPosition(node.GlobalPosition).DistanceTo(screen);
            if (d < bestDistance) (best, bestDistance) = (part, d);
        }
        return best;
    }

    private void Frame(Part part)
    {
        if (_models().TryGetValue(part, out var node) && IsInstanceValid(node)) FlyTo(node.GlobalPosition, 0.22f);
    }

    private void NextStep()
    {
        if (Server is not { } s) return;
        var next = Steps(s).FirstOrDefault();
        if (next is null)
        {
            Say("Hier gibt es gerade nichts zu tun.", true);
            return;
        }
        Turn(0, 0);
        Frame(next.Part);
        Say($"Als Nächstes: {next}", true);
    }

    /// <summary>Punkt auf der Ebene durch das Ziel, senkrecht zur Blickrichtung, unter dem Mauszeiger.</summary>
    private Vector3 CursorOnFocusPlane(Vector2 screen)
    {
        var origin = _camera.ProjectRayOrigin(screen);
        var normal = _camera.ProjectRayNormal(screen);
        var plane = new Plane(-_camera.GlobalBasis.Z, _target);
        return plane.IntersectsRay(origin, normal) ?? _target;
    }

    public override void _ExitTree()
    {
        ClearHotspots();
        ClearXRay();
    }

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
            _psuWarning.Visible = false;
            _steps.AddChild(Ui.Label("Die Werkbank ist leer.", Ui.Muted));
            _steps.AddChild(Ui.Button("+ Neuen Server anfangen", () =>
            {
                var r = _game.Execute(new StartServerOnWorkbench());
                Say(r.Ok ? $"{r.Value!.Name} liegt bereit. Zuerst ein Gehäuse drauf." : r.Reason!, r.Ok);
                Rebuild(force: true);
            }));
            var floor = _game.Servers.Where(x => x.Location == ServerLocation.Floor).ToList();
            if (_game.CarriedServer is { } carried)
                _steps.AddChild(Ui.Button($"{carried.Name} aus den Armen ablegen", () => Do(_game.Execute(new PutOnWorkbench(carried.Id)), $"{carried.Name} liegt auf der Werkbank.")));
            foreach (var f in floor) _steps.AddChild(Ui.Label($"{f.Name} steht im Raum. Aufheben (am Server) und herbringen.", Ui.Muted));
            return;
        }

        _stats.Text =
            $"{s.Name}: {(s.IsComplete ? "vollständig" : "unvollständig")}{(s.Chassis is null ? "" : s.SidePanelOn ? ", zu" : ", offen")}\n" +
            $"{s.Cores} Kerne · {s.RamGb} GB · {s.StorageGb} GB · {s.LoadWatts}/{s.Psu?.CapacityWatts ?? 0} W";
        _psuWarning.Visible = s.Psu is not null && !s.PsuSufficient;

        var undo = _undo.ButtonPressed;
        var steps = Steps(s).ToList();
        foreach (var group in steps.GroupBy(i => i.Part))
        {
            _steps.AddChild(Ui.Label($"{Catalog.KindOf(group.Key)} · {group.Key.Name}", Ui.Blue, wrap: false));
            var flow = new HFlowContainer();
            foreach (var issue in group)
            {
                var i = issue;
                var b = Ui.Button(Assembly.Describe(i.Step), () => StartStep(i.Part, i.Step), icon: Icon(i.Step));
                b.AddThemeFontSizeOverride("font_size", 14);
                flow.AddChild(b);
            }
            _steps.AddChild(flow);
        }
        if (steps.Count == 0) _steps.AddChild(Ui.Label(undo ? "Nichts zu lösen." : "Nichts mehr zu tun. Fertig? Dann aufheben und ins Regal!", Ui.Muted));

        _steps.AddChild(new HSeparator());
        // Ausschlachten (Server-Bau Regel 17): jedes Teil mit Wert; ein Klick löst Stecker und Schrauben und baut es samt Abhängigen aus.
        var removable = s.Parts.Where(p => (AtWorkbench || Sim.Game.CanWorkOn(s, p).Ok) && (p is not Chassis || AtWorkbench)).ToList();
        if (removable.Count > 0)
        {
            var header = Ui.Label($"Ausbauen · Teilewert bei Schrotti {Ui.Euro(Sim.Game.StripValue(s))}", Ui.Muted);
            _steps.AddChild(header);
            var flow = new HFlowContainer();
            foreach (var part in removable.Where(p => p is not Chassis))
            {
                var p = part;
                var with = Sim.Game.StripOrder(s, p).Count - 1;
                flow.AddChild(Ui.Button($"{p.Name} ({Ui.Euro(Sim.Game.SellPrice(p))}){(with > 0 ? $" +{with}" : "")}", () => Strip(s, p), true, "bench/remove"));
            }
            if (s.Chassis is { } chassis && removable.Contains(chassis))
                flow.AddChild(Ui.Button($"Alles ausbauen ({s.Parts.Count()} Teile, {_game.StripSeconds(s, chassis):0} s)", () => Strip(s, chassis), true, "bench/remove"));
            _steps.AddChild(flow);
            // Fertig gebaut oder „Lösen“ an: Ausschlachten ist gerade das Thema, also nach oben
            if (undo || s.IsComplete)
            {
                _steps.MoveChild(header, 0);
                _steps.MoveChild(flow, 1);
                var line = new HSeparator();
                _steps.AddChild(line);
                _steps.MoveChild(line, 2);
            }
        }
        var actions = new HFlowContainer();
        actions.AddChild(Ui.Button($"Entstauben ({_game.DustSprays})", () => Do(_game.Execute(new Dust(s.Id)), "Pffft! Staubwolke."), _game.DustSprays > 0, "bench/dust"));
        if (AtWorkbench) // vor Ort bleibt der Server stehen; Aufheben geht im Fenster des Servers
            actions.AddChild(Ui.Button("Aufheben", () =>
            {
                var r = _game.Execute(new PickUp(s.Id));
                Do(r, s.IsClosed && s.IsComplete ? $"{s.Name} ist in deinen Armen. Ab ins Regal." : $"{s.Name} ist in deinen Armen, halb offen. Nichts verlieren!");
                if (r.Ok) _arms("grab");
            }, true, "action/pick_up"));
        _steps.AddChild(actions);
        if (_game.LeftoverScrews > 0) _steps.AddChild(Ui.Label($"Übrige Schrauben: {_game.LeftoverScrews}. Das ist normal. Glaube ich.", Ui.Muted));
    }

    private static string Icon(string step) =>
        Assembly.IsScrew(step) ? "bench/screw" : Assembly.IsCable(step) ? "bench/cable" : step switch
        {
            Assembly.Panel => "bench/panel",
            Assembly.Lever => "bench/lever",
            Assembly.Paste => "bench/paste",
            Assembly.Cooler => "bench/cooler",
            Assembly.IoShield => "bench/io_shield",
            _ => "bench/next_step",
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
        var center = _benchServer() is { } open && IsInstanceValid(open) ? open.GlobalPosition : Center;

        // Schritte als leuchtende Punkte am Teil
        var undo = _undo.ButtonPressed;
        foreach (var group in Steps(s).GroupBy(i => i.Part))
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

        // Beim Ziehen: passende Steckplätze leuchten grün (unpassend: keine, Grund steht rot unten, D-024)
        if (_dragging is { } part && DragCheck(part).Ok)
            foreach (var (name, pos) in SlotsFor(part, models, center))
                AddHotspot(pos, 0.04f, Ui.Green, "slot", name);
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
        // Am offenen Gehäuse, damit die Punkte beim Drehen mitwandern.
        Node parent = _benchServer() is { } open && IsInstanceValid(open) ? open : GetTree().CurrentScene;
        parent.AddChild(area);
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
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } right:
                _orbiting = right.Pressed;
                AcceptEvent();
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } middle:
                _panning = middle.Pressed;
                AcceptEvent();
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel:
            {
                _fly?.Kill();
                var closer = wheel.ButtonIndex == MouseButton.WheelUp;
                var before = _distance;
                _distance = Mathf.Clamp(_distance * (closer ? 0.85f : 1.18f), MinDistance, MaxDistance);
                // Zum Mauszeiger hin zoomen: Ziel rutscht anteilig zum Punkt unter der Maus.
                if (closer && _distance < before) _target = _target.Lerp(CursorOnFocusPlane(wheel.Position), 1 - _distance / before);
                AcceptEvent();
                return;
            }
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true } dbl:
                if (PartNear(dbl.Position) is { } near) Frame(near);
                else ResetView();
                AcceptEvent();
                return;
            case InputEventMouseMotion motion when _orbiting:
                _fly?.Kill();
                _yaw -= motion.Relative.X * OrbitSpeed * GraphicsSettings.MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch + motion.Relative.Y * OrbitSpeed * GraphicsSettings.MouseSensitivity * GraphicsSettings.YSign, MinPitch, MaxPitch);
                AcceptEvent();
                return;
            case InputEventMouseMotion motion when _panning || Input.IsActionPressed("nah_schieben"):
                _fly?.Kill();
                var basis = _camera.GlobalBasis;
                _target += (-basis.X * motion.Relative.X + basis.Y * motion.Relative.Y) * _distance * 0.0015f;
                AcceptEvent();
                return;
        }
        if (e is InputEventMouseMotion hover) Hover(PartNear(hover.Position));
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

    // ---------- Teil unter der Maus durchsichtig umreißen, auch wenn es verdeckt ist (Regel 14 „Hilfen“) ----------

    private Part? _hovered;
    private readonly Dictionary<MeshInstance3D, Material?> _xRayed = [];
    private static readonly ShaderMaterial XRay = new()
    {
        Shader = new Shader
        {
            Code = """
                shader_type spatial;
                render_mode unshaded, depth_test_disabled, depth_draw_never, cull_back, shadows_disabled;
                uniform vec4 color : source_color = vec4(0.3, 0.75, 1.0, 1.0);
                void fragment() {
                    float rim = 1.0 - abs(dot(normalize(NORMAL), normalize(VIEW)));
                    ALBEDO = color.rgb;
                    ALPHA = 0.12 + 0.75 * pow(rim, 2.0);
                }
                """,
        },
    };

    private void Hover(Part? part)
    {
        if (part == _hovered) return;
        ClearXRay();
        _hovered = part;
        TooltipText = part is null ? "" : $"{Catalog.KindOf(part)} · {part.Name}";
        if (part is null || !_models().TryGetValue(part, out var node) || !IsInstanceValid(node)) return;
        foreach (var mesh in node.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Append(node as MeshInstance3D))
        {
            if (mesh is null) continue;
            _xRayed[mesh] = mesh.MaterialOverlay;
            mesh.MaterialOverlay = XRay;
        }
    }

    private void ClearXRay()
    {
        foreach (var (mesh, old) in _xRayed)
            if (IsInstanceValid(mesh)) mesh.MaterialOverlay = old;
        _xRayed.Clear();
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

    /// <summary>Passt das gezogene Teil? Ohne Server geht nur ein Gehäuse (an der Werkbank).</summary>
    private ActionResult DragCheck(Part part) => Server is { } s
        ? _game.CanInstallPart(s, part, handsOn: true)
        : AtWorkbench && part is Chassis ? ActionResult.Success : ActionResult.Fail("Erst ein Gehäuse auf die Werkbank legen.");

    public ActionResult BeginDrag(Part part)
    {
        _dragging = part;
        var check = DragCheck(part);
        if (!check.Ok) Say($"Passt nicht: {check.Reason}", false);
        Rebuild(force: true);
        return check;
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
            if (!AtWorkbench) return;
            var r = _game.Execute(new StartServerOnWorkbench());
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
            var result = _game.Execute(new InstallPart(s.Id, part.Id, HandsOn: true));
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
            var r = _game.Execute(new ToggleStep(s.Id, part.Id, step, undo));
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

    /// <summary>Teil samt allem, was davor raus muss, ausbauen; dauert so lange wie die Einzelschritte.</summary>
    private void Strip(Server s, Part part)
    {
        if (_busyLeft > 0) return;
        _arms("pull");
        Sfx.Play("screw", -10);
        Busy(_game.StripSeconds(s, part), () =>
        {
            var r = _game.Execute(new StripPart(s.Id, part.Id));
            Say(r.Reason ?? "", r.Ok);
            if (r.Ok) Sfx.Play("click", -8);
            Rebuild(force: true);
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

        // Q/E dreht stufenlos, solange gedrückt
        var spin = _controlIn > 0 || !CanTurn ? 0 : (Input.IsActionPressed("nah_frei_rechts") ? 1 : 0) - (Input.IsActionPressed("nah_frei_links") ? 1 : 0); // E vom Öffnen nicht als Drehen werten
        if (spin != 0)
        {
            _turn?.Kill();
            _serverYaw = _shownYaw += spin * SpinDegreesPerSecond * (float)delta;
            _spun = true;
        }
        else if (_spun)
        {
            _spun = false;
            RebuildHotspots();
        }
        // Main baut das offene Gehäuse neu, wenn sich Teile ändern; die Punkte hängen daran und müssen mit.
        var open = _benchServer();
        if (open != _shownOpen)
        {
            _shownOpen = open;
            RebuildHotspots();
        }
        ApplyServerTurn();

        if (_controlIn > 0) _controlIn -= delta;
        else _camera.GlobalTransform = OrbitTransform();
    }

    private bool _spun;
    private Node3D? _shownOpen;

    // Tasten in _Input, damit fokussierte Knöpfe Leertaste und Tab nicht schlucken. Belegung aus Controls (D-024).
    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false }) return;
        bool Is(string id) => Controls.Pressed(e, id);
        if (Is("nah_pruefen")) Inspect();
        else if (Is("nah_loesen")) _undo.ButtonPressed = !_undo.ButtonPressed;
        else if (Is("nah_drehen_links")) TurnBy(90);
        else if (Is("nah_drehen_rechts")) TurnBy(-90);
        else if (Is("nah_kippen")) TiltTo(90);
        else if (Is("nah_aufrichten")) TiltTo(0);
        else if (Is("nah_ansicht")) ResetView();
        else if (Is("nah_weiter")) NextStep();
        else if (Is("nah_leiste")) _keyBar.Visible = !_keyBar.Visible;
        else if (!(Is("nah_schieben") || Is("nah_frei_links") || Is("nah_frei_rechts"))) return; // gehalten: in _GuiInput/_Process
        GetViewport().SetInputAsHandled();
    }

    private static Button ViewButton(string text, string tooltip, Action run)
    {
        var b = Ui.Button(text, run);
        b.TooltipText = tooltip;
        return b;
    }

    private void TurnBy(float degrees)
    {
        if (CanTurn) Turn(_serverYaw + degrees, _serverTilt);
        else Say("Im Regal ist kein Platz zum Drehen. Zum Drehen frei hinstellen.", false);
    }

    private void TiltTo(float tilt)
    {
        if (CanTurn) Turn(_serverYaw, tilt);
        else Say("Im Regal ist kein Platz zum Drehen. Zum Drehen frei hinstellen.", false);
    }

    private void TiltToggle() => TiltTo(_serverTilt > 45 ? 0 : 90);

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
            Icon = Ui.Photo(Models.Photo(part));
            AddThemeConstantOverride("icon_max_width", 64);
            Pressed += () => view.Insert(part);
        }

        public override Variant _GetDragData(Vector2 atPosition)
        {
            var check = view.BeginDrag(part);
            var text = Ui.Label(check.Ok ? part.Name : $"{part.Name}\n{check.Reason}", wrap: false);
            SetDragPreview(Ui.Card(check.Ok ? Ui.Green : Ui.Red, text));
            return part.Name;
        }
    }
}
