using Godot;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Die Garage mit den 3D-Modellen aus docs/MODELLE.md (Greybox, falls Modelle fehlen). Die Szene wird komplett per Code aufgebaut (siehe CLAUDE.md).
/// Kommandozeile (nach "--"): --screenshot=&lt;pfad.png&gt; [--open=werkbank|admin|postfach|server|pause] [--look=…] [--licht=aus] [--demo] [--demo-bau] [--demo-wachhund].
/// Mit --screenshot wird kein Spielstand gelesen oder geschrieben.
/// </summary>
public partial class Main : Node3D
{
    private static readonly Vector3 GarageSize = new(6f, 2.6f, 6f);
    private static readonly Vector3 WorkbenchPos = new(-1.5f, 0f, -2.5f);
    private static readonly Vector3 RackPos = new(1.8f, 0f, -2.6f);
    private Vector3 _adminPcPos = new(-1.5f, 1.2f, -2.75f);

    private const double AutosaveSeconds = 30;

    private Sim.Game _game = null!;
    private bool _saveEnabled = true;
    private double _autosaveTimer = AutosaveSeconds;
    private PauseMenu? _pauseMenu;
    private readonly Dictionary<Server, RackVisual> _rackServers = [];
    private Node3D? _workbench;
    private Node3D? _shelf;
    private Node3D? _workbenchServer;
    private string? _workbenchSignature;
    private Player _player = null!;
    private Hud _hud = null!;
    private CanvasLayer _ui = null!;
    private Control? _openPanel;

    // Licht: Schalter-Zustand ist nur Optik und wird nicht gespeichert.
    private const float LampEnergy = 1.0f;
    private const float FlickerSeconds = 1.2f;
    private const string FlickerPattern = "100100110111"; // je 0,1 s: Neonröhre stottert sich an
    private Node3D? _room;
    private OmniLight3D _lamp = null!;
    private SpotLight3D _workLamp = null!;
    private bool _lampOn, _workLampOn;
    private float _flickerLeft;

    private string? _screenshotPath;
    private int _framesUntilScreenshot = 30;

    public override void _Ready()
    {
        _saveEnabled = !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--screenshot="));
        string notice;
        if (_saveEnabled) _game = SaveSystem.LoadOrNew(out notice);
        else (_game, notice) = (Sim.Game.NewGame(), "");
        GetTree().AutoAcceptQuit = false;

        BuildGarage();

        _player = new Player { Position = new Vector3(0, 0.05f, 1.2f) };
        AddChild(_player);
        _player.LookAtPoint(new Vector3(0, 1.0f, -3f));

        _hud = new Hud(_game);
        AddChild(_hud);
        _ui = new CanvasLayer { Layer = 2 };
        AddChild(_ui);

        Input.MouseMode = Input.MouseModeEnum.Captured;
        if (notice.Length > 0) _hud.Notify(notice, 6);
        GD.Print($"{Sim.GameInfo.Title}: Garage geladen.");
        HandleCommandLine();
    }

    public override void _Process(double delta)
    {
        _game.Update(delta);
        UpdateRack();
        UpdateWorkbenchModel();
        if (_flickerLeft > 0)
        {
            _flickerLeft -= (float)delta;
            ShowLamp(_flickerLeft <= 0 || FlickerPattern[Mathf.Clamp((int)((FlickerSeconds - _flickerLeft) * 10), 0, FlickerPattern.Length - 1)] == '1');
        }

        if (_saveEnabled && (_autosaveTimer -= delta) <= 0)
        {
            _autosaveTimer = AutosaveSeconds;
            Save(notify: false);
        }

        var walking = _openPanel is null && _pauseMenu is null;
        _hud.SetPrompt(walking ? PromptFor(_player.FocusedInteractable) : null, walking);

        if (_screenshotPath is not null && --_framesUntilScreenshot == 0)
        {
            GetViewport().GetTexture().GetImage().SavePng(_screenshotPath);
            GD.Print($"Screenshot gespeichert: {_screenshotPath}");
            GetTree().Quit();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;

        if (key.Keycode == Key.Escape)
        {
            if (_pauseMenu is not null) ClosePauseMenu();
            else if (_openPanel is not null) ClosePanel();
            else OpenPauseMenu();
        }
        else if (key.Keycode == Key.E && _openPanel is null && _pauseMenu is null && _player.FocusedInteractable is { } target)
        {
            Open(target);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) SaveAndQuit();
    }

    // ---------- Speichern und Pause ----------

    private void Save(bool notify)
    {
        if (!_saveEnabled) return;
        try
        {
            SaveSystem.Save(_game);
            if (notify) _hud.Notify("Gespeichert.");
        }
        catch (IOException e)
        {
            _hud.Notify($"Speichern fehlgeschlagen: {e.Message}", 6);
        }
    }

    private void SaveAndQuit()
    {
        Save(notify: false);
        GetTree().Quit();
    }

    private void OpenPauseMenu()
    {
        _pauseMenu = new PauseMenu(
            resume: ClosePauseMenu,
            save: () => Save(notify: true),
            newGame: () =>
            {
                if (_saveEnabled) SaveSystem.Delete();
                GetTree().ReloadCurrentScene();
            },
            quit: SaveAndQuit);
        _ui.AddChild(_pauseMenu);
        _game.Clock.IsPaused = true;
        _player.ControlsEnabled = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void ClosePauseMenu()
    {
        _pauseMenu?.QueueFree();
        _pauseMenu = null;
        _game.Clock.IsPaused = false;
        if (_openPanel is null)
        {
            _player.ControlsEnabled = true;
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    private static string? PromptFor(string? interactable) => interactable switch
    {
        "werkbank" => "[E] Werkbank: Server zusammenbauen",
        "admin" => "[E] Admin-PC: Konsole und Postfach",
        "regal" => "[E] Regal: Server-Übersicht",
        "licht_tor" => "[E] Licht an/aus (Strom kostet, Dunkelheit auch)",
        "licht_werkbank" => "[E] Werkbanklicht an/aus",
        _ => null,
    };

    private void Open(string target)
    {
        if (target == "pause")
        {
            OpenPauseMenu();
            return;
        }
        if (target == "licht_tor") { SetLamp(!_lampOn); return; }
        if (target == "licht_werkbank") { SetWorkLamp(!_workLampOn); return; }
        ClosePanel();
        Control panel;
        switch (target)
        {
            case "werkbank":
                panel = new WorkbenchPanel(_game);
                break;
            default:
                var admin = new AdminPcPanel(_game);
                panel = admin;
                _ui.AddChild(panel);
                admin.ShowTab(target switch { "postfach" => 1, "regal" or "server" => 2, "markt" => 3, "wachhund" => 4, _ => 0 });
                admin.FocusInput();
                Activate(panel);
                return;
        }
        _ui.AddChild(panel);
        Activate(panel);
    }

    private void Activate(Control panel)
    {
        _openPanel = panel;
        _player.ControlsEnabled = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void ClosePanel()
    {
        _openPanel?.QueueFree();
        _openPanel = null;
        _player.ControlsEnabled = true;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    // ---------- Garage ----------

    private void BuildGarage()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.55f, 0.78f, 0.95f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.75f, 0.72f, 0.7f),
                AmbientLightEnergy = 0.3f, // niedrig, damit die Schalter etwas ausmachen; Tageslicht hält den Raum lesbar
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                GlowEnabled = true,
            },
        });
        // Kollision bleibt als unsichtbare Kästen, die Modelle sind nur Optik.
        var w = GarageSize;
        var room = Models.Spawn("garage/garage_room.glb", outline: false);
        if (room is not null) AddChild(room);
        _room = room;
        BuildLights();
        var hidden = room is not null;
        AddSolid("Boden", new Vector3(w.X, 0.1f, w.Z), new Vector3(0, -0.05f, 0), new Color(0.35f, 0.35f, 0.35f), visible: !hidden);
        AddSolid("Decke", new Vector3(w.X, 0.1f, w.Z), new Vector3(0, w.Y + 0.05f, 0), new Color(0.4f, 0.4f, 0.42f), visible: !hidden);
        AddSolid("Rückwand", new Vector3(w.X, w.Y, 0.1f), new Vector3(0, w.Y / 2, -w.Z / 2), new Color(0.5f, 0.5f, 0.52f), visible: !hidden);
        AddSolid("Wand links", new Vector3(0.1f, w.Y, w.Z), new Vector3(-w.X / 2, w.Y / 2, 0), new Color(0.48f, 0.48f, 0.5f), visible: !hidden);
        AddSolid("Wand rechts", new Vector3(0.1f, w.Y, w.Z), new Vector3(w.X / 2, w.Y / 2, 0), new Color(0.48f, 0.48f, 0.5f), visible: !hidden);
        AddSolid("Garagentor", new Vector3(w.X, w.Y, 0.1f), new Vector3(0, w.Y / 2, w.Z / 2), new Color(0.3f, 0.36f, 0.45f), visible: !hidden);

        _workbench = Models.Spawn("furniture/workbench.glb");
        if (_workbench is not null)
        {
            _workbench.Position = WorkbenchPos;
            AddChild(_workbench);
            var monitor = Models.Attach(_workbench, "anchor_monitor", Models.Spawn("furniture/admin_monitor.glb"));
            Models.Attach(_workbench, "anchor_keyboard", Models.Spawn("furniture/keyboard.glb"));
            Models.Attach(_workbench, "anchor_pc_tower", Models.Spawn("furniture/admin_pc_tower.glb"));
            Models.Attach(_workbench, "anchor_power_strip", Models.Spawn("props/power_strip.glb"));
            Models.Attach(_workbench, "anchor_coffee", Models.Spawn("props/coffee_machine.glb"));
            Models.Attach(_workbench, "anchor_mug", Models.Spawn("props/coffee_mug.glb"));
            Models.Attach(_workbench, "anchor_duck", Models.Spawn("props/rubber_duck.glb"));
            if (monitor is not null)
            {
                if (Models.Find(monitor, "screen") is MeshInstance3D screen)
                    screen.MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(0.05f, 0.15f, 0.08f),
                        EmissionEnabled = true,
                        Emission = new Color(0.15f, 0.6f, 0.3f),
                        EmissionEnergyMultiplier = 0.6f,
                    };
                Models.SetGlow(monitor, "led_power", true);
                _adminPcPos = monitor.GlobalPosition + new Vector3(0, 0.25f, 0);
            }
        }
        AddSolid("Werkbank", new Vector3(1.8f, 0.9f, 0.7f), WorkbenchPos + new Vector3(0, 0.45f, 0), new Color(0.55f, 0.4f, 0.25f), "werkbank", visible: _workbench is null);
        AddSolid("Admin-PC", new Vector3(0.55f, 0.45f, 0.25f), _adminPcPos, new Color(0.1f, 0.1f, 0.12f), "admin", visible: _workbench is null);

        _shelf = Models.Spawn("furniture/heavy_shelf.glb");
        if (_shelf is not null)
        {
            _shelf.Position = RackPos;
            AddChild(_shelf);
        }
        AddSolid("Regal", new Vector3(1.0f, 1.8f, 0.5f), RackPos + new Vector3(0, 0.9f, 0), new Color(0.3f, 0.3f, 0.32f), "regal", visible: _shelf is null);

        if (room is not null)
        {
            Models.Attach(room, "anchor_chair", Models.Spawn("furniture/office_chair.glb"));
            Models.Attach(room, "anchor_coffee_corner", Models.Spawn("props/pizza_box.glb"));
            Models.Attach(room, "anchor_coffee_corner", Models.Spawn("props/cable_pile.glb"))?.Translate(new Vector3(0.6f, 0, 0.4f));
        }
        if (room is null) AddBox("Bildschirm", new Vector3(0.48f, 0.32f, 0.01f), _adminPcPos + new Vector3(0, 0, 0.13f), new Color(0.15f, 0.45f, 0.3f));
    }

    /// <summary>Position eines Nodes im Raum-Modell; fehlt er (altes glb), gilt die Position aus dem Modell-Auftrag.</summary>
    private Vector3 RoomPos(string node, Vector3 fallback) =>
        _room is not null && Models.Find(_room, node) is { } n ? n.GlobalPosition : fallback;

    /// <summary>
    /// Drei Lichter, nur die Deckenlampe wirft Schatten. Ausgeschaltete Lichter sind unsichtbar und kosten nichts;
    /// die Distanz-Ausblendung (relativ zur Kamera) spart Licht und Schatten, sobald der Spieler weit weg ist.
    /// </summary>
    private void BuildLights()
    {
        // Neonröhre: Licht etwas unter der Leuchte, damit die Decke nicht ausbrennt. Würfel-Schatten, weil
        // Dual-Paraboloid an den großen Wandflächen verzerrt; in der ruhigen Garage wird die Schattenkarte kaum neu gezeichnet.
        _lamp = new OmniLight3D
        {
            Position = RoomPos("lamp", new Vector3(0, 2.555f, 0)) + new Vector3(0, -0.45f, 0),
            OmniRange = 7, OmniAttenuation = 0.8f, LightEnergy = LampEnergy, LightColor = new Color(0.9f, 0.96f, 1f),
            ShadowEnabled = true, OmniShadowMode = OmniLight3D.ShadowMode.Cube, ShadowBias = 0.06f,
            DistanceFadeEnabled = true, DistanceFadeBegin = 12, DistanceFadeShadow = 9, DistanceFadeLength = 4,
        };
        AddChild(_lamp);

        // Pendel-LED-Leiste über der Werkbank: gerade nach unten.
        _workLamp = new SpotLight3D
        {
            Transform = new Transform3D(Basis.LookingAt(Vector3.Down, Vector3.Forward), RoomPos("work_lamp", new Vector3(-1.5f, 2.25f, -2.35f)) + new Vector3(0, -0.05f, 0)),
            SpotRange = 3f, SpotAngle = 50, SpotAttenuation = 0.7f, LightEnergy = 2f, LightColor = new Color(1f, 0.97f, 0.9f),
            DistanceFadeEnabled = true, DistanceFadeBegin = 8, DistanceFadeLength = 3,
        };
        AddChild(_workLamp);

        // Tageslicht durchs Fenster auf den Boden (dort liegt der Sonnenfleck), warm, ohne Schatten und Glanzlicht.
        var window = RoomPos("window", new Vector3(2.94f, 2.0f, -0.6f)) + new Vector3(-0.15f, 0, 0);
        AddChild(new SpotLight3D
        {
            Transform = new Transform3D(Basis.LookingAt(new Vector3(0.5f, 0, window.Z) - window), window),
            SpotRange = 7, SpotAngle = 50, SpotAttenuation = 0.5f, LightEnergy = 1.6f, LightSpecular = 0, LightColor = new Color(1f, 0.9f, 0.72f),
            DistanceFadeEnabled = true, DistanceFadeBegin = 10, DistanceFadeLength = 4,
        });

        // Schalter: unsichtbare Kästen etwas größer als das Modell, damit man sie mit dem Fadenkreuz trifft.
        var size = new Vector3(0.28f, 0.3f, 0.3f); // tief genug, um aus der Wand herauszuragen
        AddSolid("Lichtschalter Tor", size, RoomPos("light_switch_door", new Vector3(1.76f, 1.22f, 2.92f)), Colors.White, "licht_tor", visible: false);
        AddSolid("Lichtschalter Werkbank", size, RoomPos("light_switch_bench", new Vector3(-0.6f, 1.1f, -2.98f)), Colors.White, "licht_werkbank", visible: false);

        SetLamp(true, flicker: false);
        SetWorkLamp(true);
    }

    private void SetLamp(bool on, bool flicker = true)
    {
        _lampOn = on;
        _flickerLeft = on && flicker ? FlickerSeconds : 0;
        ShowLamp(on && (!flicker || FlickerPattern[0] == '1'));
        TiltRocker("light_switch_door_rocker", on);
    }

    /// <summary>Leucht-Mesh und Licht gemeinsam schalten (auch beim Flackern).</summary>
    private void ShowLamp(bool lit)
    {
        _lamp.Visible = lit;

        if (_room is not null) Models.SetGlow(_room, "lamp", lit);
    }

    private void SetWorkLamp(bool on)
    {
        _workLampOn = on;
        _workLamp.Visible = on;
        if (_room is not null) Models.SetGlow(_room, "work_lamp", on);
        TiltRocker("light_switch_bench_rocker", on);
    }

    private void TiltRocker(string node, bool on)
    {
        if (_room is not null && Models.Find(_room, node) is { } rocker)
            rocker.RotationDegrees = rocker.RotationDegrees with { X = on ? -12 : 12 };
    }

    private MeshInstance3D AddBox(string name, Vector3 size, Vector3 position, Color color)
    {
        var mesh = new MeshInstance3D
        {
            Name = name,
            Mesh = new BoxMesh { Size = size },
            Position = position,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color },
        };
        AddChild(mesh);
        return mesh;
    }

    private void AddSolid(string name, Vector3 size, Vector3 position, Color color, string? interact = null, bool visible = true)
    {
        var body = new StaticBody3D { Name = name, Position = position };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        if (visible)
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = color } });
        if (interact is not null) body.SetMeta("interact", interact);
        AddChild(body);
    }

    /// <summary>Reihenfolge der Regalplätze: erst Hüfthöhe, dann darüber, dann unten.</summary>
    private static readonly string[] ShelfSlots =
        [.. new[] { 1, 2, 0, 3 }.SelectMany(level => Enumerable.Range(0, 3).Select(place => $"shelf_slot_{level}_{place}"))];

    /// <summary>Jeder vollständige Server steht im Regal; die LEDs zeigen den Zustand (MODELLE.md 4.7).</summary>
    private void UpdateRack()
    {
        var index = 0;
        foreach (var server in _game.Servers.Where(s => s.IsComplete))
        {
            if (!_rackServers.TryGetValue(server, out var visual))
            {
                visual = new RackVisual(SpawnServer(server, index));
                _rackServers[server] = visual;
            }

            var state = !server.IsPoweredOn ? RackState.Off
                : server.IsBooting || !server.OsInstalled ? RackState.Busy
                : RackState.Up;
            if (state != visual.State)
            {
                var anim = visual.Node.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
                if (anim is not null && visual.State is not null)
                {
                    if (state == RackState.Off && anim.HasAnimation("power_off")) anim.Play("power_off");
                    else if (visual.State == RackState.Off && anim.HasAnimation("power_on")) anim.Play("power_on");
                }
                visual.State = state;
            }
            // Rote Fehler-LED blinkt bei kaputten Teilen oder RAID degraded (docs/features/monitoring/design.md, Regel 4).
            var blink = Time.GetTicksMsec() / 400 % 2 == 0;
            var error = (server.HasBrokenPart || server.IsDegraded) && blink;
            var diskBusy = (state == RackState.Busy || server.Job is not null) && Time.GetTicksMsec() / 250 % 2 == 0;
            if (visual.Greybox is { } led)
            {
                var color = error ? new Color(1f, 0f, 0.6f)
                    : state switch { RackState.Off => new Color(0.9f, 0.15f, 0.1f), RackState.Busy => new Color(1f, 0.75f, 0.1f), _ => new Color(0.2f, 1f, 0.3f) };
                led.AlbedoColor = color;
                led.Emission = color;
            }
            else
            {
                Models.SetGlow(visual.Node, "led_power", state != RackState.Off);
                Models.SetGlow(visual.Node, "led_disk", diskBusy);
                Models.SetGlow(visual.Node, "led_error", error);
            }
            index++;
        }
    }

    private enum RackState { Off, Busy, Up }

    private sealed class RackVisual(Node3D node, StandardMaterial3D? greybox = null)
    {
        public RackVisual((Node3D Node, StandardMaterial3D? Led) v) : this(v.Node, v.Led) { }
        public Node3D Node { get; } = node;
        public StandardMaterial3D? Greybox { get; } = greybox;
        public RackState? State { get; set; }
    }

    private (Node3D, StandardMaterial3D?) SpawnServer(Server server, int index)
    {
        if (_shelf is not null && index < ShelfSlots.Length && Models.Spawn("servers/server_blechkiste_2000.glb") is { } model)
        {
            model.Name = $"Server {server.Name}";
            Models.Attach(_shelf, ShelfSlots[index], model);
            return (model, null);
        }

        // Greybox, falls Modelle fehlen oder das Regal voll ist.
        var box = AddBox($"Server {server.Name}", new Vector3(0.45f, 0.18f, 0.4f), Vector3.Zero, new Color(0.2f, 0.2f, 0.22f));
        box.Position = RackPos + new Vector3(index % 2 == 0 ? -0.24f : 0.24f, 0.35f + index / 2 * 0.45f, 0.3f);
        var led = new StandardMaterial3D { EmissionEnabled = true };
        box.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.03f, 0.01f) },
            Position = new Vector3(0.17f, 0.04f, 0.205f),
            MaterialOverride = led,
        });
        return (box, led);
    }

    /// <summary>
    /// Auf der Werkbank liegt der Server, der gerade gebaut wird, offen mit allen eingebauten Teilen in ihren Slots.
    /// Wird nur neu gebaut, wenn sich die Teile ändern.
    /// </summary>
    private void UpdateWorkbenchModel()
    {
        if (_workbench is null) return;
        var server = _game.Servers.FirstOrDefault(s => !s.IsComplete);
        var signature = server is null ? "" : server.Name + ":" + string.Join(",", server.Parts.Select(p => p.Name));
        if (signature == _workbenchSignature) return;
        _workbenchSignature = signature;

        _workbenchServer?.QueueFree();
        _workbenchServer = null;
        if (server?.Chassis is null) return;

        var chassis = Models.SpawnPart(server.Chassis);
        if (chassis is null) return;
        Models.Attach(_workbench, "anchor_server", chassis);
        chassis.RotationDegrees = new Vector3(0, 90, 0); // offene Seite (−X) zum Spieler
        if (Models.Find(chassis, "side_panel") is { } side) side.Visible = false; // beim Schrauben offen
        _workbenchServer = chassis;

        var board = server.Board is null ? null : Models.Attach(chassis, "slot_board", Models.SpawnPart(server.Board));
        if (server.Psu is not null) Models.Attach(chassis, "slot_psu", Models.SpawnPart(server.Psu));
        for (var i = 0; i < server.Drives.Count; i++) Models.Attach(chassis, $"bay_{i}", Models.SpawnPart(server.Drives[i]));
        if (board is null) return;
        for (var i = 0; i < server.Cpus.Count; i++) Models.Attach(board, $"slot_cpu_{i}", Models.SpawnPart(server.Cpus[i]));
        for (var i = 0; i < server.RamModules.Count; i++) Models.Attach(board, $"slot_ram_{i}", Models.SpawnPart(server.RamModules[i]));
        if (server.Nic is not null) Models.Attach(board, "slot_nic", Models.SpawnPart(server.Nic));
    }

    // ---------- Kommandozeile (Screenshots für Tests) ----------

    private void HandleCommandLine()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--screenshot=")) _screenshotPath = arg["--screenshot=".Length..];
            else if (arg == "--licht=aus") { SetLamp(false); SetWorkLamp(false); }
            else if (arg == "--demo") Demo();
            else if (arg == "--demo-bau") DemoHalfBuilt();
            else if (arg == "--demo-wachhund") DemoWatchdog();
        }
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--open=")) Open(arg["--open=".Length..]);
            else if (arg == "--look=nah")
            {
                // Nahansicht auf das Gehäuse auf der Werkbank (für Screenshots)
                _player.Position = WorkbenchPos + new Vector3(0.9f, 0.05f, 0.9f);
                _player.LookAtPoint(WorkbenchPos + new Vector3(0.5f, 1.1f, 0));
            }
            else if (arg.StartsWith("--look=")) _player.LookAtPoint(arg["--look=".Length..] switch
            {
                "werkbank" => WorkbenchPos + new Vector3(0, 0.9f, 0),
                "regal" => RackPos + new Vector3(0, 0.6f, 0),
                _ => _adminPcPos,
            });
    }

    /// <summary>Halb gebauter Server auf der Werkbank (Gehäuse, Board, CPU, RAM, Netzteil, noch keine Platte) für Screenshots.</summary>
    private void DemoHalfBuilt()
    {
        var server = _game.AddServer("kiste1");
        foreach (var part in _game.Inventory.Where(p => p is not Sim.Parts.Drive).ToList()) _game.InstallPart(server, part);
    }

    /// <summary>Spielt den M1-Ablauf im Schnelldurchlauf durch, damit Screenshots etwas zeigen.</summary>
    private void Demo()
    {
        var server = _game.AddServer("kiste1");
        foreach (var part in _game.Inventory.ToList()) _game.InstallPart(server, part);
        server.PowerOn();
        _game.Terminal.Execute("ssh kiste1");
        _game.Terminal.Execute("install-os --raid1");
        _game.Update(Sim.Tuning.InstallOsSeconds);
        _game.Terminal.Execute("df -h");
        _game.Terminal.Execute("smartctl -a /dev/sda");
        var contract = _game.AcceptInquiry(_game.Inquiries.First());
        _game.Provision(contract, server);
        _game.Update(Sim.Tuning.RealSecondsPerDay * 1.4); // Tag 2, 08:00 ist vorbei: neue Anfragen im Postfach
        _game.Terminal.Execute("top");
    }

    /// <summary>Demo für den Wachhund: Exporter läuft, eine Platte stirbt, RAID degraded.</summary>
    private void DemoWatchdog()
    {
        Demo();
        _game.Terminal.Execute("apt install node-exporter");
        _game.Update(Sim.Tuning.AptInstallSeconds + 1);
        _game.FindServer("kiste1")!.Drives[1].ConditionPercent = 0;
        _game.Update(Sim.Tuning.RealSecondsPerDay);
        _game.Terminal.Execute("mdadm --detail /dev/md0");
    }
}
