using Godot;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Greybox-Garage. Die Szene wird komplett per Code aufgebaut (siehe CLAUDE.md).
/// Kommandozeile (nach "--"): --screenshot=&lt;pfad.png&gt; [--open=werkbank|admin|postfach|server|pause] [--look=…] [--demo].
/// Mit --screenshot wird kein Spielstand gelesen oder geschrieben.
/// </summary>
public partial class Main : Node3D
{
    private static readonly Vector3 GarageSize = new(6f, 2.6f, 6f);
    private static readonly Vector3 WorkbenchPos = new(-1.5f, 0f, -2.5f);
    private static readonly Vector3 RackPos = new(1.8f, 0f, -2.6f);
    private static readonly Vector3 AdminPcPos = new(-1.5f, 0.9f, -2.75f);

    private const double AutosaveSeconds = 30;

    private Sim.Game _game = null!;
    private bool _saveEnabled = true;
    private double _autosaveTimer = AutosaveSeconds;
    private PauseMenu? _pauseMenu;
    private readonly Dictionary<Server, (MeshInstance3D Box, StandardMaterial3D Led)> _rackServers = [];
    private Player _player = null!;
    private Hud _hud = null!;
    private CanvasLayer _ui = null!;
    private Control? _openPanel;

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
        _ => null,
    };

    private void Open(string target)
    {
        if (target == "pause")
        {
            OpenPauseMenu();
            return;
        }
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
                admin.ShowTab(target switch { "postfach" => 1, "regal" or "server" => 2, _ => 0 });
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
                BackgroundColor = new Color(0.08f, 0.09f, 0.11f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.65f, 0.65f, 0.7f),
                AmbientLightEnergy = 0.8f,
            },
        });
        AddChild(new OmniLight3D { Position = new Vector3(0, 2.4f, 0), OmniRange = 8, LightEnergy = 1.4f, ShadowEnabled = true });

        var w = GarageSize;
        AddSolid("Boden", new Vector3(w.X, 0.1f, w.Z), new Vector3(0, -0.05f, 0), new Color(0.35f, 0.35f, 0.35f));
        AddSolid("Decke", new Vector3(w.X, 0.1f, w.Z), new Vector3(0, w.Y + 0.05f, 0), new Color(0.4f, 0.4f, 0.42f));
        AddSolid("Rückwand", new Vector3(w.X, w.Y, 0.1f), new Vector3(0, w.Y / 2, -w.Z / 2), new Color(0.5f, 0.5f, 0.52f));
        AddSolid("Wand links", new Vector3(0.1f, w.Y, w.Z), new Vector3(-w.X / 2, w.Y / 2, 0), new Color(0.48f, 0.48f, 0.5f));
        AddSolid("Wand rechts", new Vector3(0.1f, w.Y, w.Z), new Vector3(w.X / 2, w.Y / 2, 0), new Color(0.48f, 0.48f, 0.5f));
        AddSolid("Garagentor", new Vector3(w.X, w.Y, 0.1f), new Vector3(0, w.Y / 2, w.Z / 2), new Color(0.3f, 0.36f, 0.45f));

        AddSolid("Werkbank", new Vector3(1.8f, 0.9f, 0.7f), WorkbenchPos + new Vector3(0, 0.45f, 0), new Color(0.55f, 0.4f, 0.25f), "werkbank");
        AddSolid("Regal", new Vector3(1.0f, 1.8f, 0.5f), RackPos + new Vector3(0, 0.9f, 0), new Color(0.3f, 0.3f, 0.32f), "regal");
        AddSolid("Admin-PC", new Vector3(0.55f, 0.4f, 0.08f), AdminPcPos + new Vector3(0, 0.3f, 0), new Color(0.1f, 0.1f, 0.12f), "admin");
        AddBox("Bildschirm", new Vector3(0.48f, 0.32f, 0.01f), AdminPcPos + new Vector3(0, 0.3f, 0.045f), new Color(0.15f, 0.45f, 0.3f));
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

    private void AddSolid(string name, Vector3 size, Vector3 position, Color color, string? interact = null)
    {
        var body = new StaticBody3D { Name = name, Position = position };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = color } });
        if (interact is not null) body.SetMeta("interact", interact);
        AddChild(body);
    }

    /// <summary>Jeder vollständige Server steht als Kiste im Regal; die LED zeigt den Zustand.</summary>
    private void UpdateRack()
    {
        var index = 0;
        foreach (var server in _game.Servers.Where(s => s.IsComplete))
        {
            if (!_rackServers.TryGetValue(server, out var visual))
            {
                var box = AddBox($"Server {server.Name}", new Vector3(0.45f, 0.18f, 0.4f), Vector3.Zero, new Color(0.2f, 0.2f, 0.22f));
                var led = new StandardMaterial3D { EmissionEnabled = true };
                box.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.03f, 0.01f) },
                    Position = new Vector3(0.17f, 0.04f, 0.205f),
                    MaterialOverride = led,
                });
                visual = (box, led);
                _rackServers[server] = visual;
            }

            visual.Box.Position = RackPos + new Vector3(index % 2 == 0 ? -0.24f : 0.24f, 0.35f + index / 2 * 0.45f, 0.3f);
            var color = !server.IsPoweredOn ? new Color(0.9f, 0.15f, 0.1f)
                : server.IsBooting || !server.OsInstalled ? new Color(1f, 0.75f, 0.1f)
                : new Color(0.2f, 1f, 0.3f);
            visual.Led.AlbedoColor = color;
            visual.Led.Emission = color;
            index++;
        }
    }

    // ---------- Kommandozeile (Screenshots für Tests) ----------

    private void HandleCommandLine()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--screenshot=")) _screenshotPath = arg["--screenshot=".Length..];
            else if (arg == "--demo") Demo();
        }
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--open=")) Open(arg["--open=".Length..]);
            else if (arg.StartsWith("--look=")) _player.LookAtPoint(arg["--look=".Length..] switch
            {
                "werkbank" => WorkbenchPos + new Vector3(0, 0.9f, 0),
                "regal" => RackPos + new Vector3(0, 0.6f, 0),
                _ => AdminPcPos + new Vector3(0, 0.3f, 0),
            });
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
}
