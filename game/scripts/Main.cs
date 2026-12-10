using Godot;
using RackRise.Client.Desktop;
using RackRise.Sim;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Die Garage mit den 3D-Modellen aus docs/MODELLE.md (Greybox, falls Modelle fehlen). Die Szene wird komplett per Code aufgebaut (siehe CLAUDE.md).
/// Kommandozeile (nach "--"): --screenshot=&lt;pfad.png&gt; [--open=werkbank|admin|regal|sicherung|kaffee|schlafen|laptop|pause|einstellungen|steuerung|kreismenue] [--app=surfbrett|wachhund|dateien|startmenue|…]
/// [--url=bitbasar.gx] [--look=werkbank|regal|tor|nah] [--licht=aus] [--tor=auf] [--name=Pia] [--passwort=…] [--host] [--join=192.168.1.20[:port]] [--uhr=21] [--demo] [--demo-bau] [--demo-wachhund] [--demo-hitze] [--demo-schlaf] [--demo-einkauf] [--demo-netz].
/// Mit --screenshot wird kein Spielstand gelesen oder geschrieben.
/// </summary>
public partial class Main : Node3D
{
    private static readonly Vector3 GarageSize = new(6f, 2.6f, 6f);
    private static readonly Vector3 WorkbenchPos = new(-1.5f, 0f, -2.5f);
    private static readonly Vector3 RackPos = new(1.8f, 0f, -2.6f);
    private static readonly Vector3 BedPos = new(-2.5f, 0f, 1.53f); // Ecke links vorn, Kopfende zur Hauswand-Tür (−Z)
    private Vector3 _adminPcPos = new(-1.5f, 1.2f, -2.75f);

    private const double AutosaveSeconds = 30;

    private Sim.Game _game = null!;
    private bool _saveEnabled = true;
    private double _autosaveTimer = AutosaveSeconds;
    private PauseMenu? _pauseMenu;
    private readonly Dictionary<Server, RackVisual> _rackServers = [];
    // Abstellen mit Vorschau (docs/features/server-assembly/design.md, Regel 12, D-018)
    private static readonly Vector3 ServerSize = new(0.22f, 0.5f, 0.48f);
    private const float PlaceRange = 3f;
    private MeshInstance3D? _ghost;
    private StandardMaterial3D _ghostMaterial = null!;
    private Placement? _ghostSpot;
    private IStackable? _ghostStackOn;   // Umriss rastet auf diesem Gerät ein (Zusammenbau Regel 15)
    private string? _ghostStackReason; // rot: warum nicht
    private float _placeYawDegrees;
    // Offenes Gehäuse mit Teilen: auf der Werkbank und beim Warten am Aufstellort (Regel 14, D-023)
    private readonly OpenModel _bench = new();
    private readonly OpenModel _site = new();
    private Server? _siteServer;
    private Node3D? _siteAnchor;
    private Node3D? _workbench;
    private Node3D? _shelf;
    private Player _player = null!;
    private Hud _hud = null!;
    private Sfx _sfx = null!;
    private CanvasLayer _ui = null!;
    private Control? _openPanel;
    private object? _shownCarried;
    private readonly Dictionary<GarageDevice, (Node3D Node, string Where)> _devices = [];

    // Admin-PC: stehend lebt der Desktop in einem SubViewport (Textur auf dem Monitor), sitzend direkt im Spielfenster
    // in voller Auflösung (D-013, Regel 7). _desktopHost skaliert ihn: 1080p × UI-Skalierung.
    private SubViewport _desktopViewport = null!;
    private Control _desktopHost = null!;
    private CanvasLayer _desktopLayer = null!;
    private GaragixDesktop _desktop = null!;
    private MeshInstance3D? _screen;
    private bool _seated;

    // Modelle mit Zuständen
    private Node3D? _coffee;
    private Node3D? _duck;
    private Node3D? _flyers;
    private Node3D? _laptop;
    private Node3D? _fanModel;
    private Node3D? _acModel;
    private double _fanSwing;
    private AnimationPlayer? _roomAnim;
    private bool _doorShownOpen;
    private ColorRect _flash = null!;

    // Licht: Schalter-Zustand ist nur Optik und wird nicht gespeichert.
    private const float LampEnergy = 1.0f;
    private const float FlickerSeconds = 1.2f;
    private const string FlickerPattern = "100100110111"; // je 0,1 s: Neonröhre stottert sich an
    private Node3D? _room;
    private OmniLight3D _lamp = null!;
    private SpotLight3D _workLamp = null!;
    private bool _lampOn, _workLampOn;
    private float _flickerLeft;
    private bool _powerShown = true;

    private string? _screenshotPath;
    private int _framesUntilScreenshot = 30;

    public override void _Ready()
    {
        // Spieltexte überall mit deutschen Zahlen, sonst rechnen Mitspieler mit anderer Systemsprache abweichende Prüfsummen (D-032).
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        _saveEnabled =!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--screenshot="));
        string notice;
        if (Coop.Client is { } client) (_game, notice, _saveEnabled) = (client.Game, $"Du spielst in der Garage von {client.Game.Players[0].Name}.", false);
        else if (_saveEnabled) _game = SaveSystem.LoadOrNew(out notice);
        else (_game, notice) = (Sim.Game.NewGame(), "");
        if (PendingNotice is not null) (notice, PendingNotice) = (PendingNotice, null);
        if (Coop.Client is not null) GD.Print($"Coop: joined as player {_game.LocalPlayer}.");
        GetTree().AutoAcceptQuit = false;
        if (_saveEnabled) GraphicsSettings.Load(); // Screenshots immer mit Standard-Grafik
        Controls.Apply();
        GraphicsSettings.Apply(GetViewport());
        GetTree().Root.Theme = Ui.Theme;

        _sfx = new Sfx();
        AddChild(_sfx);

        BuildGarage();

        _player = new Player { Position = new Vector3(0, 0.05f, 1.2f) };
        AddChild(_player);
        _player.LookAtPoint(new Vector3(0, 1.0f, -3f));

        _hud = new Hud(_game);
        AddChild(_hud);
        _ui = new CanvasLayer { Layer = 2 };
        AddChild(_ui);
        _flash = new ColorRect { Color = new Color(1, 0.97f, 0.85f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        _flash.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var flashLayer = new CanvasLayer { Layer = 5 };
        flashLayer.AddChild(_flash);
        AddChild(flashLayer);

        BuildDesktop();
        HookEvents();
        HookParcels();

        Input.MouseMode = Input.MouseModeEnum.Captured;
        if (notice.Length > 0) _hud.Notify(notice, 6);
        GD.Print($"{GameInfo.Title}: garage loaded.");
        HandleCommandLine();
    }

    private void HookEvents()
    {
        _game.FuseBlown += () =>
        {
            Sfx.Play("klack", 0);
            _hud.Notify("KLACK. Die Sicherung ist raus. Alles aus. Sicherungskasten neben dem Tor.", 6, critical: true);
        };
        _game.SunBlinded += () =>
        {
            if (_game.ActingPlayer.Id != _game.LocalPlayer) return; // nur wer das Tor aufmacht
            _player.PlayArms("shield_eyes");
            _flash.Color = _flash.Color with { A = 1 };
            CreateTween().TweenProperty(_flash, "color:a", 0f, 1.6);
            _hud.Notify("AAAH! Die Sonne! Du warst zu lange drin.", 4);
        };
        _game.CoffeeReady += who =>
        {
            if (who != _game.LocalPlayer) return;
            Sfx.Play("ding", -6);
            _player.PlayArms("drink");
            _hud.Notify("Kaffee! Schlürf. Die Welt ist wieder scharf.", 3);
        };
        _game.CoffeeMachineBroke += () =>
        {
            Sfx.Play("klack", -10);
            _hud.Notify("Die Kaffeemaschine röchelt, raucht und schweigt. Reparieren oder neu kaufen.", 5, critical: true);
        };
        _game.PassedOut += who =>
        {
            if (who != _game.LocalPlayer) return;
            _flash.Color = new Color(0, 0, 0, 1);
            CreateTween().TweenProperty(_flash, "color:a", 0f, 2.5);
            _hud.Notify("Du bist am Schreibtisch eingeschlafen. Ein paar Stunden sind weg. Der Nacken auch.", 6, critical: true);
        };
        _game.ServerOverheated += (server, text) => _hud.Notify($"{server.Name}: {text}", 5, critical: true);
        _game.PartFailed += (server, part) => Sfx.Play("beep3", -10);
    }

    public override void _Process(double delta)
    {
        if (!TickCoop(delta)) return;
        UpdateWalkToPc();
        UpdateRack();
        UpdateStorage();
        UpdateServerLights();
        UpdateDevices();
        UpdateCarried();
        UpdateWobble();
        UpdateCables();
        UpdateWorkbenchModel();
        UpdateProps();
        UpdateMeter(delta);
        UpdateOutdoors();
        if (_flickerLeft > 0)
        {
            _flickerLeft -= (float)delta;
            ShowLamp(_flickerLeft <= 0 || FlickerPattern[Mathf.Clamp((int)((FlickerSeconds - _flickerLeft) * 10), 0, FlickerPattern.Length - 1)] == '1');
        }
        if (_powerShown != _game.CircuitLive(Breaker.Light))
        {
            // Sicherung raus (Hauptschalter oder „Licht“): Licht aus; wieder drin: Licht wie geschaltet.
            _powerShown = _game.CircuitLive(Breaker.Light);
            ShowLamp(_lampOn && _powerShown);
            _workLamp.Visible = _workLampOn && _powerShown;
        }

        if (_saveEnabled && (_autosaveTimer -= delta) <= 0)
        {
            _autosaveTimer = AutosaveSeconds;
            Save(notify: false);
        }

        _hud.SetPrompt(Walking ? PromptFor(_player.FocusedInteractable) : null, Walking);
        UpdateFocusHighlight();

        if (_screenshotPath is not null && --_framesUntilScreenshot == 0)
        {
            // Ohne Grafik (--headless) gibt es kein Bild; dann nur beenden (für Laufzeit-Tests).
            if (DisplayServer.GetName() != "headless" && GetViewport().GetTexture().GetImage() is { } image)
            {
                image.SavePng(_screenshotPath);
                GD.Print($"Screenshot saved: {_screenshotPath}");
            }
            else GD.Print("Screenshot skipped (no renderer).");
            GetTree().Quit();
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
            _desktop.SaveState();
            if (notify) _hud.Notify("Gespeichert.");
        }
        catch (IOException e)
        {
            _hud.Notify($"Speichern fehlgeschlagen: {e.Message}", 6);
        }
    }

    private void SaveAndQuit()
    {
        // Erst die Sitzung beenden: Was Mitspieler tragen, wird abgestellt, bevor gespeichert wird.
        Coop.Host?.Dispose();
        Coop.Client?.Dispose();
        Save(notify: false);
        GetTree().Quit();
    }

    private void OpenPauseMenu()
    {
        if (_pauseMenu is not null) return;
        _pauseMenu = new PauseMenu(
            resume: ClosePauseMenu,
            save: () => Save(notify: true),
            newGame: () =>
            {
                if (Coop.Client is not null)
                {
                    LeaveSession("Neues Spiel geht nur in der eigenen Garage. Hier ist sie.");
                    return;
                }
                if (Coop.Host is not null) LeaveSession(null);
                if (_saveEnabled) SaveSystem.Delete();
                GetTree().ReloadCurrentScene();
            },
            quit: SaveAndQuit,
            coop: CoopMenu());
        var layer = new CanvasLayer { Layer = 10 };
        layer.AddChild(_pauseMenu);
        AddChild(layer);
        if (!_game.Online) _game.Clock.IsPaused = true; // zusammen läuft die Zeit weiter
        _player.ControlsEnabled = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void ClosePauseMenu()
    {
        _pauseMenu?.GetParent().QueueFree();
        _pauseMenu = null;
        _game.Clock.IsPaused = false;
        if (_openPanel is null && !_seated)
        {
            _player.ControlsEnabled = true;
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    private string? PromptFor(string? interactable)
    {
        if (_hand is not null) return HandPrompt(interactable);
        var carriedName = _game.CarriedServer?.Name ?? _game.CarriedDevice?.Name;
        var carrying = carriedName is null ? ""
            : _ghostStackOn is { } on ? $";@abstellen|auf {on.Name} stellen;Rad|drehen"
            : _ghostStackReason is { } why ? $";Stapeln: {why};Rad|drehen"
            : $";@abstellen|{carriedName} abstellen;Rad|drehen";
        var text = interactable switch
        {
            "werkbank" => _game.CarriedServer is not null ? "@benutzen|Server auf die Werkbank legen" : "@benutzen|Werkbank: Server zusammenbauen",
            "admin" => _game.AdminPcOn ? "@benutzen|Hinsetzen: Admin-PC" : "@benutzen|Admin-PC einschalten",
            "regal" => _game.CarriedServer is not null ? "@benutzen|Server ins Regal schieben" : "@benutzen|Regal: Kabel, Einschalten",
            "licht_tor" => "@benutzen|Licht an/aus",
            "licht_werkbank" => "@benutzen|Werkbanklicht an/aus",
            "sicherung" => _game.FuseTripped ? "@benutzen|Sicherung wieder rein!" : "@benutzen|Sicherungskasten",
            "tor" => _game.DoorOpen ? "@benutzen|Tor schließen" : "@benutzen|Tor öffnen (kühlt)",
            "grenze" => "Weiter geht's nicht. Deine Server brauchen dich.",
            "haustuer" => "@benutzen|Verbindungstür zum Haus",
            "kaffee" => _game.CoffeeMachineBroken ? "@benutzen|Kaffeemaschine reparieren" : "@benutzen|Kaffee kochen",
            "ente" => "@benutzen|Quietscheente fragen",
            "ventilator" => _game.FanOn ? "@benutzen|Ventilator aus" : "@benutzen|Ventilator an",
            "klima" => _game.AirConditionerOn ? "@benutzen|Klimagerät aus" : "@benutzen|Klimagerät an",
            "schlafplatz" => "@benutzen|Hinlegen",
            "lager" => _game.CarriedServer is not null ? "@benutzen|Server einlagern" : "@benutzen|Lager: Teile und Server",
            "flyer" => "@benutzen|Flyer ansehen",
            { } s when s.StartsWith("paket:") => "@benutzen|Karton aufreißen",
            { } s when s.StartsWith("device:") && FindDevice(s) is { } d => $"@benutzen|{d.Name}: Kabel, Aufheben",
            { } s when s.StartsWith("server:") => $"@benutzen|{s[7..]}: Kabel, Einschalten, Aufheben",
            _ => null,
        };
        if (text is null) return carriedName is not null ? carrying.TrimStart(';') : null;
        return text + carrying;
    }

    private void Open(string target)
    {
        switch (target)
        {
            case "pause": OpenPauseMenu(); return;
            case "kreismenue": CallDeferred(MethodName.RightClick); return; // Screenshot: Kreismenü am Objekt unter dem Fadenkreuz
            case "einstellungen": OpenPauseMenu(); _pauseMenu?.ShowPage(settings: true); return;
            case "steuerung": OpenPauseMenu(); _pauseMenu?.ShowPage(settings: true, tab: 1); return;
            case "licht_tor": SetLamp(!_lampOn); return;
            case "licht_werkbank": SetWorkLamp(!_workLampOn); return;
            case "haustuer": _hud.Notify("Kalle: Da wohnt jetzt Pingel. Lass den Mann in Ruhe.", 4); return;
            case "admin": SitDown(); return;
            case "tor":
                if (_game.DoorOpen && Mathf.Abs(_player.GlobalPosition.Z - GarageSize.Z / 2) < 0.4f)
                {
                    _hud.Notify("Erst aus dem Tor gehen, sonst gibt's Beule.");
                    return;
                }
                _game.Execute(new SetDoor(!_game.DoorOpen));
                return;
            case "ventilator":
                if (_game.Execute(new SetFan(!_game.FanOn)) is { Ok: false } fanFail) _hud.Notify(fanFail.Reason!);
                return;
            case "klima":
                if (_game.Execute(new SetAirConditioner(!_game.AirConditionerOn)) is { Ok: false } acFail) _hud.Notify(acFail.Reason!);
                return;
            case "ente":
                Sfx.Play("squeak", -4);
                PlayAnim(_duck, "squeak");
                _hud.Notify(_game.Execute(new AskDuck()).Value ?? "Quak?", 6);
                return;
            case { } p when p.StartsWith("paket:"):
                OpenParcel(p);
                return;
            case "lager" when _game.CarriedServer is { } carried:
                StoreCarried(carried);
                return;
            case "flyer":
                _hud.Notify(_game.FlyerJobsDone > 0
                    ? $"Schon {_game.FlyerJobsDone}× Flyer verteilt. „{_game.CompanyName} – Hosting aus der Garage“."
                    : "Ein Stapel Flyer. Verteilen kannst du sie als Nebenjob (nebenher.gx).", 5);
                return;
        }
        ClosePanel();
        Control panel = target switch
        {
            { } t when t.StartsWith("device:") && FindDevice(t) is { } device => new DevicePanel(_game, device, _player.PlayArms, TakeDeviceCable, PickUpDevice),
            { } t when t.StartsWith("server:") && _game.FindServer(t[7..]) is { } placed => new ServerPanel(_game, placed, _player.PlayArms, OpenSite, TakeCable),
            "werkbank" => OpenWorkbench(),
            "regal" => new RackPanel(_game, _player.PlayArms, OpenSite, TakeCable),
            "sicherung" => new FusePanel(_game),
            "kaffee" => new CoffeePanel(_game),
            "schlafplatz" => new SleepPanel(_game, Sleep),
            "lager" => new StoragePanel(_game, TakeOutOfStorage),
            "laptop" => new LaptopPanel(_game),
            _ => new FusePanel(_game),
        };
        _ui.AddChild(panel);
        Activate(panel);
        if (panel is ServerPanel && target.Length > 7 && _game.FindServer(target[7..]) is { Location: ServerLocation.Floor } back) ShowServerBack(back);
    }

    /// <summary>Kamera schwenkt hinter einen frei stehenden Server, damit man Buchsen und Kabel sieht (Regel 13).</summary>
    private void ShowServerBack(Server server)
    {
        if (!_rackServers.TryGetValue(server, out var visual)) return;
        var node = visual.Node.GlobalTransform;
        var behind = -node.Basis.Z.Normalized();
        var look = node.Origin + new Vector3(0, 0.3f, 0);
        var eye = look + behind * 0.85f + new Vector3(0, 0.35f, 0);
        _player.MoveCameraTo(new Transform3D(Basis.Identity, eye).LookingAt(look, Vector3.Up), 0.5f);
    }

    private void PickUpDevice(GarageDevice device)
    {
        ClosePanel();
        var r = _game.Execute(new PickUpDevice(device.Id));
        if (r.Ok) _player.PlayArms("grab");
        _hud.Notify(r.Ok ? $"{device.Name} in der Hand. Die Kabel kommen mit. {Controls.Word("abstellen")} stellt sie ab." : r.Reason!);
    }

    private Control OpenWorkbench()
    {
        if (_game.CarriedServer is { } carried && _game.WorkbenchServer is null) _game.Execute(new PutOnWorkbench(carried.Id));
        UpdateWorkbenchModel();
        _hud.ShowHud(false);
        var anchor = (_workbench is not null ? Models.Find(_workbench, "anchor_server") : null) ?? _workbench ?? this;
        return new WorkbenchView(_game, () => _game.WorkbenchServer, anchor, _player.Camera, () => _bench.Parts, () => _bench.Node,
            (t, s) => _hud.Notify(t, s), _player.PlayArms, t => _player.MoveCameraTo(t, 0.6f), "Werkbank");
    }

    /// <summary>Server dort aufschrauben, wo er steht (Regel 14): offenes Gehäuse an seiner Stelle, geschlossenes Modell ausgeblendet.</summary>
    private void OpenSite(Server server)
    {
        if (!_rackServers.TryGetValue(server, out var visual)) return;
        ClosePanel(restoreCamera: false); // die Nahansicht fährt gleich selbst hin
        _siteServer = server;
        _siteAnchor = new Node3D { Name = "Wartung" };
        AddChild(_siteAnchor);
        _siteAnchor.GlobalTransform = visual.Node.GlobalTransform;
        UpdateOpenModel(_site, server, _siteAnchor);
        _hud.ShowHud(false);
        var view = new WorkbenchView(_game, () => _siteServer, _siteAnchor, _player.Camera, () => _site.Parts, () => _site.Node,
            (t, s) => _hud.Notify(t, s), _player.PlayArms, t => _player.MoveCameraTo(t, 0.6f), $"{server.Name} warten");
        _ui.AddChild(view);
        Activate(view);
    }

    private void Activate(Control panel)
    {
        _openPanel = panel;
        _player.ControlsEnabled = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void ClosePanel(bool restoreCamera = true)
    {
        if (_openPanel is WorkbenchView)
        {
            _player.RestoreCamera();
            _hud.ShowHud(true);
        }
        else if (_openPanel is ServerPanel && restoreCamera) _player.RestoreCamera();
        if (_siteAnchor is not null)
        {
            _siteAnchor.QueueFree();
            _siteAnchor = null;
            _siteServer = null;
            _site.Clear();
        }
        _openPanel?.QueueFree();
        _openPanel = null;
        _player.ControlsEnabled = true;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    // ---------- Schlafen ----------

    private void Sleep(SleepPlan plan)
    {
        var r = _game.Execute(new LieDown(plan));
        if (!r.Ok)
        {
            _hud.Notify(r.Reason!);
            return;
        }
        ClosePanel();
        var overlay = new SleepOverlay(_game);
        var layer = new CanvasLayer { Layer = 6 };
        layer.AddChild(overlay);
        AddChild(layer);
        _player.ControlsEnabled = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        overlay.Finished += () =>
        {
            layer.QueueFree();
            _player.ControlsEnabled = true;
            Input.MouseMode = Input.MouseModeEnum.Captured;
        };
    }

    // ---------- Admin-PC (D-013) ----------

    private void BuildDesktop()
    {
        _desktopViewport = new SubViewport
        {
            Size = new Vector2I(1920, 1080),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            GuiEmbedSubwindows = true,
            HandleInputLocally = true,
        };
        AddChild(_desktopViewport);
        _desktopHost = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _desktopLayer = new CanvasLayer { Layer = 4 };
        _desktopLayer.AddChild(_desktopHost);
        AddChild(_desktopLayer);
        GetViewport().SizeChanged += FitDesktopHost;

        _desktop = new GaragixDesktop(_game, StandUp, OpenPauseMenu);
        _desktop.ScaleChanged += FitDesktopHost;
        _desktopViewport.AddChild(_desktop);

        if (_screen is not null)
        {
            var texture = _desktopViewport.GetTexture();
            _screen.MaterialOverride = new StandardMaterial3D
            {
                AlbedoTexture = texture,
                EmissionEnabled = true,
                EmissionTexture = texture,
                EmissionEnergyMultiplier = 0.6f,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Uv1Scale = new Vector3(-1, 1, 1), // Modell-UVs laufen gespiegelt
            };
        }
    }

    /// <summary>
    /// Sitzend: Desktop pixelgenau im Spielfenster. Das Spiel-UI skaliert mit canvas_items; der Host rechnet das heraus,
    /// sodass 1 Desktop-Einheit = (Fensterhöhe / 1080) × UI-Skalierung Pixel (Regel 7, 100/125/150 %).
    /// </summary>
    private void FitDesktopHost()
    {
        if (_desktopHost is null) return;
        var logical = GetViewport().GetVisibleRect().Size;
        var pixels = (Vector2)GetWindow().Size;
        if (logical.X <= 0 || pixels.Y <= 0) return;
        var unit = pixels.Y / 1080f * _desktop.UiScale; // Pixel je Desktop-Einheit
        var canvas = pixels.X / logical.X;                // Pixel je Einheit des Spiel-UIs
        _desktopHost.Scale = Vector2.One * (unit / canvas);
        _desktopHost.Size = pixels / unit;
    }

    private void SitDown()
    {
        if (!_game.AdminPcOn && _game.FuseTripped)
        {
            _hud.Notify("Kein Strom. Die Sicherung ist raus.");
            return;
        }
        if (!_game.AdminPcOn) _game.Execute(new PowerOnAdminPc());
        _seated = true;
        _player.Seated = true;
        _player.ControlsEnabled = false;
        _hud.ShowHud(false);
        _player.PlayArms("type_loop");
        var target = _screen is not null ? ScreenView(_screen) : new Transform3D(Basis.LookingAt(Vector3.Forward), _adminPcPos + new Vector3(0, 0, 0.6f));
        _player.MoveCameraTo(target, 0.6f);
        GetTree().CreateTimer(0.6).Timeout += () =>
        {
            if (!_seated) return;
            _desktop.Reparent(_desktopHost, keepGlobalTransform: false);
            FitDesktopHost();
            _desktopHost.Visible = true;
            _desktopHost.Modulate = new Color(1, 1, 1, 0);
            CreateTween().TweenProperty(_desktopHost, "modulate:a", 1f, 0.15);
            Input.MouseMode = Input.MouseModeEnum.Visible;
            Input.SetCustomMouseCursor(Cursor, Input.CursorShape.Arrow, new Vector2(2, 2));
            _desktop.SitDown();
        };
    }

    /// <summary>Kamera so vor den Bildschirm, dass er das Bild füllt (Regel 0).</summary>
    private Transform3D ScreenView(MeshInstance3D screen)
    {
        var aabb = screen.GetAabb();
        var center = screen.GlobalTransform * aabb.GetCenter();
        var height = aabb.Size.Y * screen.GlobalTransform.Basis.Scale.Y;
        var normal = screen.GlobalTransform.Basis.Z.Normalized();
        if (normal.Dot(_player.GlobalPosition - center) < 0) normal = -normal;
        var distance = height / 2 / Mathf.Tan(Mathf.DegToRad(_player.Camera.Fov / 2));
        var eye = center + normal * distance;
        return new Transform3D(Basis.LookingAt(center - eye), eye);
    }

    private void StandUp()
    {
        if (!_seated) return;
        _seated = false;
        _player.Seated = false;
        _desktop.StandUp();
        _desktopHost.Visible = false;
        _desktop.Reparent(_desktopViewport, keepGlobalTransform: false);
        Input.SetCustomMouseCursor(null);
        _player.RestoreCamera();
        _player.PlayArms("idle_loop");
        _hud.ShowHud(true);
        if (_pauseMenu is null)
        {
            _player.ControlsEnabled = true;
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    private static ImageTexture? _cursor;

    /// <summary>Eigener Comic-Mauszeiger (gelber Pfeil mit dunklem Rand), per Code gezeichnet.</summary>
    private static ImageTexture Cursor
    {
        get
        {
            if (_cursor is not null) return _cursor;
            const int size = 28;
            var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
            Vector2[] arrow = [new(2, 2), new(2, 22), new(8, 17), new(12, 26), new(16, 24), new(12, 16), new(20, 16)];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    if (!Geometry2D.IsPointInPolygon(p, arrow)) continue;
                    var edge = arrow.Select((a, i) => Geometry2D.GetClosestPointToSegment(p, a, arrow[(i + 1) % arrow.Length]).DistanceTo(p)).Min();
                    image.SetPixel(x, y, edge < 1.8f ? Ui.Ink : Ui.Yellow);
                }
            return _cursor = ImageTexture.CreateFromImage(image);
        }
    }

    // ---------- Garage ----------

    private void BuildGarage()
    {
        AddChild(new WorldEnvironment { Environment = _env = BuildSkyEnvironment() });
        // Kollision bleibt als unsichtbare Kästen, die Modelle sind nur Optik.
        var w = GarageSize;
        var room = Models.Spawn("garage/garage_room.glb", outline: false);
        if (room is not null) AddChild(room);
        _room = room;
        _roomAnim = room?.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
        BuildLights();
        BuildCables();
        var hidden = room is not null;
        AddSolid("Boden", new Vector3(w.X, 0.1f, w.Z), new Vector3(0, -0.05f, 0), new Color(0.35f, 0.35f, 0.35f), visible: !hidden);
        AddSolid("Decke", new Vector3(w.X, 0.1f, w.Z), new Vector3(0, w.Y + 0.05f, 0), new Color(0.4f, 0.4f, 0.42f), visible: !hidden);
        AddSolid("Rückwand", new Vector3(w.X, w.Y, 0.1f), new Vector3(0, w.Y / 2, -w.Z / 2), new Color(0.5f, 0.5f, 0.52f), visible: !hidden);
        AddSolid("Wand links", new Vector3(0.1f, w.Y, w.Z), new Vector3(-w.X / 2, w.Y / 2, 0), new Color(0.48f, 0.48f, 0.5f), visible: !hidden);
        AddSolid("Wand rechts", new Vector3(0.1f, w.Y, w.Z), new Vector3(w.X / 2, w.Y / 2, 0), new Color(0.48f, 0.48f, 0.5f), visible: !hidden);
        _doorBody = AddSolid("Garagentor", new Vector3(w.X, w.Y, 0.1f), new Vector3(0, w.Y / 2, w.Z / 2), new Color(0.3f, 0.36f, 0.45f), "tor", visible: !hidden);
        BuildOutdoors(room);

        // Sicherungskasten rechts neben dem Tor (MODELLE.md 8: fuse_box)
        var fuse = RoomPos("fuse_box", new Vector3(2.4f, 1.5f, 2.9f));
        AddSolid("Sicherungskasten", new Vector3(0.4f, 0.5f, 0.3f), fuse, new Color(0.85f, 0.85f, 0.8f), "sicherung", visible: !hidden);

        _workbench = Models.Spawn("furniture/workbench.glb");
        if (_workbench is not null)
        {
            _workbench.Position = WorkbenchPos;
            AddChild(_workbench);
            var monitor = Models.Attach(_workbench, "anchor_monitor", Models.Spawn("furniture/admin_monitor.glb"));
            Models.Attach(_workbench, "anchor_keyboard", Models.Spawn("furniture/keyboard.glb"));
            Models.Attach(_workbench, "anchor_pc_tower", Models.Spawn("furniture/admin_pc_tower.glb"));
            _coffee = Models.Attach(_workbench, "anchor_coffee", Models.Spawn("props/coffee_machine.glb"));
            Models.Attach(_workbench, "anchor_mug", Models.Spawn("props/coffee_mug.glb"));
            _duck = Models.Attach(_workbench, "anchor_duck", Models.Spawn("props/rubber_duck.glb"));
            if (monitor is not null)
            {
                _screen = Models.Find(monitor, "screen") as MeshInstance3D;
                Models.SetGlow(monitor, "led_power", true);
                _adminPcPos = monitor.GlobalPosition + new Vector3(0, 0.25f, 0);
            }
        }
        AddSolid("Werkbank", new Vector3(1.8f, 0.9f, 0.7f), WorkbenchPos + new Vector3(0, 0.45f, 0), new Color(0.55f, 0.4f, 0.25f), "werkbank", visible: _workbench is null);
        AddSolid("Admin-PC", new Vector3(0.55f, 0.45f, 0.25f), _adminPcPos, new Color(0.1f, 0.1f, 0.12f), "admin", visible: _workbench is null);
        var coffeePos = _coffee?.GlobalPosition + new Vector3(0, 0.18f, 0) ?? WorkbenchPos + new Vector3(-0.7f, 1.08f, -0.2f);
        AddSolid("Kaffeemaschine", new Vector3(0.26f, 0.38f, 0.3f), coffeePos, new Color(0.7f, 0.2f, 0.2f), "kaffee", visible: _coffee is null);
        var duckPos = _duck?.GlobalPosition + new Vector3(0, 0.05f, 0) ?? WorkbenchPos + new Vector3(-0.75f, 0.95f, 0.2f);
        AddSolid("Ente", new Vector3(0.14f, 0.14f, 0.14f), duckPos, Ui.Yellow, "ente", visible: _duck is null);

        _shelf = Models.Spawn("furniture/heavy_shelf.glb");
        if (_shelf is not null)
        {
            _shelf.Position = RackPos;
            AddChild(_shelf);
        }
        AddSolid("Regal", new Vector3(1.0f, 1.8f, 0.5f), RackPos + new Vector3(0, 0.9f, 0), new Color(0.3f, 0.3f, 0.32f), "regal", visible: _shelf is null);

        // Schlafplatz: richtiges Einzelbett in der Ecke (Schlafen Regel 1)
        var bed = Models.Spawn("furniture/bed.glb");
        if (bed is not null)
        {
            bed.Position = BedPos;
            AddChild(bed);
        }
        AddSolid("Schlafplatz", new Vector3(0.95f, 0.5f, 2.05f), BedPos + new Vector3(0, 0.25f, 0), new Color(0.25f, 0.55f, 0.75f), "schlafplatz", visible: bed is null);

        BuildStorage();
        BuildMeter();

        // Flyer-Stapel neben dem Tor
        _flyers = Models.Spawn("props/flyer_stack.glb");
        var flyerPos = new Vector3(-2.5f, 0.0f, 2.72f); // vor dem Fußende des Betts
        if (_flyers is not null)
        {
            _flyers.Position = flyerPos;
            AddChild(_flyers);
        }
        AddSolid("Flyer", new Vector3(0.3f, 0.12f, 0.3f), flyerPos + new Vector3(0, 0.06f, 0), new Color(0.95f, 0.8f, 0.2f), "flyer", visible: _flyers is null);

        if (room is not null)
        {
            Models.Attach(room, "anchor_chair", Models.Spawn("furniture/office_chair.glb"));
            Models.Attach(room, "anchor_coffee_corner", Models.Spawn("props/pizza_box.glb"));
            Models.Attach(room, "anchor_coffee_corner", Models.Spawn("props/cable_pile.glb"))?.Translate(new Vector3(0.6f, 0, 0.4f));
        }
        if (room is null) AddBox("Bildschirm", new Vector3(0.48f, 0.32f, 0.01f), _adminPcPos + new Vector3(0, 0, 0.13f), new Color(0.15f, 0.45f, 0.3f));
        BuildLighting();
    }

    /// <summary>Position eines Nodes im Raum-Modell; fehlt er (altes glb), gilt die Position aus dem Modell-Auftrag.</summary>
    private Vector3 RoomPos(string node, Vector3 fallback) =>
        _room is not null && Models.Find(_room, node) is { } n ? n.GlobalPosition : fallback;

    /// <summary>Ventilator/Klimagerät als anklickbarer Körper; Kollision nur um das Gerät, nicht um Kabel und Schlauch.</summary>
    private Node3D? SpawnClimate(string file, string interact, Vector3 pos, float yaw, Vector3 size)
    {
        if (Models.Spawn(file) is not { } model) return null;
        var body = new StaticBody3D { Name = interact, Position = pos, RotationDegrees = new Vector3(0, yaw, 0) };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(0, size.Y / 2, 0) });
        body.SetMeta("interact", interact);
        body.AddChild(model);
        AddChild(body);
        return model;
    }

    /// <summary>Läuft das Gerät, spielt die Schleife; beim Einschalten erst die Anlauf-Animation (Klimagerät rüttelt).</summary>
    private static void PlayClimate(Node3D? model, bool on, string loop, string? start = null)
    {
        if (model?.FindChild("AnimationPlayer", true, false) is not AnimationPlayer anim || !anim.HasAnimation(loop)) return;
        if (on && !anim.IsPlaying())
        {
            if (start is not null && anim.HasAnimation(start) && anim.CurrentAnimation != loop)
            {
                anim.Play(start);
                anim.Queue(loop);
            }
            else anim.Play(loop);
        }
        else if (!on && anim.IsPlaying())
        {
            anim.Stop(); // nächstes Einschalten rüttelt wieder
            anim.ClearQueue();
        }
    }

    private static void PlayAnim(Node? root, string animation)
    {
        if (root?.FindChild("AnimationPlayer", true, false) is AnimationPlayer anim && anim.HasAnimation(animation)) anim.Play(animation);
    }

    /// <summary>Zustände der Modelle: Tor, Kaffeemaschine, Flyer, Laptop, Töne.</summary>
    private void UpdateProps()
    {
        if (_doorShownOpen != _game.DoorOpen)
        {
            _doorShownOpen = _game.DoorOpen;
            if (_roomAnim is not null && _roomAnim.HasAnimation(_doorShownOpen ? "door_open" : "door_close")) _roomAnim.Play(_doorShownOpen ? "door_open" : "door_close");
            else if (_room is not null && Models.Find(_room, "door_panel") is { } door) door.RotationDegrees = door.RotationDegrees with { X = _doorShownOpen ? -90 : 0 };
            Sfx.Play("whoosh", -6);
        }

        if (_coffee is not null)
        {
            if (Models.Find(_coffee, "state_ok") is { } ok) ok.Visible = !_game.CoffeeMachineBroken;
            if (Models.Find(_coffee, "state_kaputt") is { } broken) broken.Visible = _game.CoffeeMachineBroken;
            var anim = _coffee.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            var wanted = _game.CoffeeBrewing ? "brew" : _game.CoffeeMachineBroken ? "broken_idle_loop" : null;
            if (anim is not null && wanted is not null && anim.HasAnimation(wanted) && anim.CurrentAnimation != wanted) anim.Play(wanted);
        }

        if (_flyers is not null)
        {
            if (Models.Find(_flyers, "state_voll") is { } full) full.Visible = _game.FlyerJobsDone < 3;
            if (Models.Find(_flyers, "state_wenig") is { } few) few.Visible = _game.FlyerJobsDone >= 3;
        }

        if (_game.OwnsLaptop && _laptop is null && _workbench is not null)
        {
            _laptop = Models.Spawn("props/laptop.glb");
            if (_laptop is not null)
            {
                _workbench.AddChild(_laptop);
                _laptop.Position = new Vector3(0.35f, 0.9f, 0.15f);
                PlayAnim(_laptop, "lid_open");
            }
        }

        // Strom & Wärme: Geräte stehen erst da, wenn sie gekauft sind; laufen nur mit Strom.
        _fanModel ??= _game.OwnsFan ? SpawnClimate("props/ventilator.glb", "ventilator", new Vector3(0.45f, 0, -2.45f), 90, new Vector3(0.45f, 1.25f, 0.45f)) : null;
        _acModel ??= _game.OwnsAirConditioner ? SpawnClimate("props/klimageraet.glb", "klima", new Vector3(-1.65f, 0, 2.35f), 180, new Vector3(0.45f, 0.75f, 0.4f)) : null;
        var fanOn = _game.FanOn && !_game.FuseTripped;
        PlayClimate(_fanModel, fanOn, "fan_spin_loop");
        // Schwenken per Code: der AnimationPlayer spielt nur eine Animation, und die gehört dem Rotor (wie oscillate_loop im Modell)
        if (fanOn && _fanModel is not null && Models.Find(_fanModel, "head") is { } head)
        {
            _fanSwing += GetProcessDeltaTime();
            head.RotationDegrees = new Vector3(-6, 30 * Mathf.Sin((float)_fanSwing * Mathf.Tau / 4), 4);
        }
        PlayClimate(_acModel, _game.AirConditionerOn && !_game.FuseTripped, "flap_swing_loop", "power_on");
        if (_acModel is not null) Models.SetGlow(_acModel, "led_power", _game.AirConditionerOn && !_game.FuseTripped);

        // Lüfter werden lauter mit Servern und Staub; altes Netzteil fiept (wear Regel 5).
        var running = _game.Servers.Where(s => s.IsPoweredOn).ToList();
        var fan = running.Count == 0 ? 0 : Math.Min(1, running.Count / 6f + running.Average(s => 1 - (s.Psu?.ConditionPercent ?? 100) / 100f) * 0.5f);
        var whine = running.Any(s => s.Psu is { ConditionPercent: < 30 }) ? 1 : 0;
        _sfx.SetAmbience(_seated ? fan * 0.5f : fan, whine);
    }

    /// <summary>
    /// Drei Lichter, nur die Deckenlampe wirft Schatten. Ausgeschaltete Lichter sind unsichtbar und kosten nichts;
    /// die Distanz-Ausblendung (relativ zur Kamera) spart Licht und Schatten, sobald der Spieler weit weg ist.
    /// </summary>
    private void BuildLights()
    {
        _lamp = new OmniLight3D
        {
            Position = RoomPos("lamp", new Vector3(0, 2.555f, 0)) + new Vector3(0, -0.45f, 0),
            OmniRange = 7, OmniAttenuation = 0.8f, LightEnergy = LampEnergy, LightColor = new Color(0.9f, 0.96f, 1f),
            ShadowEnabled = true, OmniShadowMode = OmniLight3D.ShadowMode.Cube, ShadowBias = 0.06f,
            DistanceFadeEnabled = true, DistanceFadeBegin = 12, DistanceFadeShadow = 9, DistanceFadeLength = 4,
        };
        AddChild(_lamp);

        _workLamp = new SpotLight3D
        {
            Transform = new Transform3D(Basis.LookingAt(Vector3.Down, Vector3.Forward), RoomPos("work_lamp", new Vector3(-1.5f, 2.25f, -2.35f)) + new Vector3(0, -0.05f, 0)),
            SpotRange = 3f, SpotAngle = 50, SpotAttenuation = 0.7f, LightEnergy = 2f, LightColor = new Color(1f, 0.97f, 0.9f),
            DistanceFadeEnabled = true, DistanceFadeBegin = 8, DistanceFadeLength = 3,
        };
        AddChild(_workLamp);

        var window = RoomPos("window", new Vector3(2.94f, 2.0f, -0.6f)) + new Vector3(-0.15f, 0, 0);
        AddChild(_windowLight = new SpotLight3D
        {
            Transform = new Transform3D(Basis.LookingAt(new Vector3(0.5f, 0, window.Z) - window), window),
            SpotRange = 7, SpotAngle = 50, SpotAttenuation = 0.5f, LightEnergy = 1.6f, LightSpecular = 0, LightColor = new Color(1f, 0.9f, 0.72f),
            DistanceFadeEnabled = true, DistanceFadeBegin = 10, DistanceFadeLength = 4,
        });

        var size = new Vector3(0.28f, 0.3f, 0.3f);
        AddSolid("Lichtschalter Tor", size, RoomPos("light_switch_door", new Vector3(1.76f, 1.22f, 2.92f)), Colors.White, "licht_tor", visible: false);
        AddSolid("Lichtschalter Werkbank", size, RoomPos("light_switch_bench", new Vector3(-0.6f, 1.1f, -2.98f)), Colors.White, "licht_werkbank", visible: false);

        SetLamp(true, flicker: false);
        SetWorkLamp(true);
    }

    private void SetLamp(bool on, bool flicker = true)
    {
        _lampOn = on;
        _flickerLeft = on && flicker ? FlickerSeconds : 0;
        if (on && flicker && _roomAnim is not null && _roomAnim.HasAnimation("lamp_flicker")) _roomAnim.Play("lamp_flicker");
        ShowLamp(on && (!flicker || FlickerPattern[0] == '1'));
        TiltRocker("light_switch_door_rocker", on);
        Sfx.Play("click", -10);
    }

    private void ShowLamp(bool lit)
    {
        lit &= _game?.CircuitLive(Breaker.Light) ?? true;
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

    private StaticBody3D AddSolid(string name, Vector3 size, Vector3 position, Color color, string? interact = null, bool visible = true)
    {
        var body = new StaticBody3D { Name = name, Position = position };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        if (visible)
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = color } });
        if (interact is not null) body.SetMeta("interact", interact);
        AddChild(body);
        return body;
    }

    // ---------- Server im Regal, auf dem Boden, in den Armen ----------

    /// <summary>Regalplätze 0–11: Ebene 0–3 von unten, je 3 Plätze (shelf_slot_ebene_platz).</summary>
    private static string ShelfSlotName(int slot) => $"shelf_slot_{slot / 3}_{slot % 3}";

    private void UpdateRack()
    {
        foreach (var gone in _rackServers.Keys.Where(s => !s.IsPlaced || !_game.Servers.Contains(s)).ToList())
        {
            _rackServers[gone].Node.QueueFree();
            _rackServers.Remove(gone);
        }
        var defaultSpot = 0;
        foreach (var server in _game.Servers.Where(s => s.IsPlaced))
        {
            var where = $"{server.Location}:{server.RackSlot}:{server.Position}:{server.IsClosed && server.IsComplete}:{server.Parts.Count()}";
            if (!_rackServers.TryGetValue(server, out var visual) || visual.Where != where)
            {
                visual?.Node.QueueFree();
                visual = new RackVisual(SpawnServer(server, defaultSpot), where);
                _rackServers[server] = visual;
            }
            if (server.Location == ServerLocation.Floor && server.Position is null) defaultSpot++;
            visual.Node.Visible = server != _siteServer;

            var state = !server.IsPoweredOn ? RackState.Off
                : server.IsBooting || !server.OsInstalled || !server.NetworkConnected ? RackState.Busy
                : RackState.Up;
            if (state != visual.State)
            {
                if (visual.State is not null)
                {
                    if (state == RackState.Off) PlayAnim(visual.Node, "power_off");
                    else if (visual.State == RackState.Off) PlayAnim(visual.Node, "power_on");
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

            // Uptime-Altar (Eastereggs): erscheint nach 7 Tagen ohne Neustart, verschwindet beim Neustart.
            var altar = Sim.Game.HasAltar(server);
            if (altar && visual.Altar is null)
            {
                visual.Altar = Models.Attach(visual.Node, "anchor_altar", Models.Spawn("props/server_altar.glb"));
                PlayAnim(visual.Altar, "appear");
                if (visual.Altar is not null) visual.Altar.Visible = true;
            }
            else if (!altar && visual.Altar is not null)
            {
                visual.Altar.QueueFree();
                visual.Altar = null;
            }
        }
    }

    private enum RackState { Off, Busy, Up }

    private sealed class RackVisual((Node3D Node, StandardMaterial3D? Led) v, string where)
    {
        public Node3D Node { get; } = v.Node;
        public StandardMaterial3D? Greybox { get; } = v.Led;
        public string Where { get; } = where;
        public RackState? State { get; set; }
        public Node3D? Altar { get; set; }
    }

    /// <summary>Server im Regal (auf shelf_slot_*) oder frei im Raum (D-018) mit Kollision und E für das Anschluss-Fenster.</summary>
    private (Node3D, StandardMaterial3D?) SpawnServer(Server server, int defaultSpot)
    {
        // Fertiges Servermodell mit LEDs je Gehäuse (Models.SpawnServer, sonst Blechkiste); Hot-Swap-Gehäuse zeigen ihr eigenes Modell.
        // Offen oder unfertig abgestellt (UX-Update): Gehäuse mit den eingebauten Teilen, wie auf der Werkbank.
        var model = !server.IsClosed || !server.IsComplete ? BuildOpenServer(server, [])
            : server.Chassis is { } closed ? Models.SpawnServer(closed) : null;
        StandardMaterial3D? led = null;
        if (model is null)
        {
            // Hülle mit Pivot unten, damit Models.Attach (setzt Identity) die Kiste nicht ins Regalbrett schiebt.
            model = new Node3D();
            var box = new MeshInstance3D { Mesh = new BoxMesh { Size = ServerSize }, Position = new Vector3(0, ServerSize.Y / 2, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.2f, 0.22f) } };
            model.AddChild(box);
            led = new StandardMaterial3D { EmissionEnabled = true };
            box.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.03f, 0.01f) },
                Position = new Vector3(0.06f, 0.2f, ServerSize.Z / 2 + 0.005f),
                MaterialOverride = led,
            });
        }
        model.Name = $"Server {server.Name}";

        if (server.Location == ServerLocation.Rack)
        {
            var slot = server.RackSlot ?? 0;
            if (_shelf is not null && Models.Find(_shelf, ShelfSlotName(slot)) is not null) Models.Attach(_shelf, ShelfSlotName(slot), model);
            else
            {
                model.Position += RackPos + new Vector3(-0.32f + slot % 3 * 0.32f, 0.02f + slot / 3 * 0.45f, 0f);
                AddChild(model);
            }
            return (model, led);
        }

        // Ohne Ort (alte Spielstände, Regal voll beim Einschlafen): an der rechten Wand vor dem Regal, außerhalb des Laufwegs.
        var spot = server.Position ?? new Placement(2.6, 0, RackPos.Z + 0.9 + defaultSpot * 0.4, -90);
        var body = new StaticBody3D { Name = $"Frei {server.Name}", Position = new Vector3((float)spot.X, (float)spot.Y, (float)spot.Z), RotationDegrees = new Vector3(0, (float)spot.YawDegrees, 0) };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = ServerSize }, Position = new Vector3(0, ServerSize.Y / 2, 0) });
        body.SetMeta("interact", $"server:{server.Name}");
        body.AddChild(model);
        AddChild(body);
        return (body, led);
    }

    private Node3D SpawnServerModel(Server server) =>
        (server.Chassis is not null ? BuildOpenServer(server, []) : null)
        ?? new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.22f, 0.45f, 0.45f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.42f, 0.45f) } };

    private GarageDevice? FindDevice(string interact) =>
        int.TryParse(interact["device:".Length..], out var id) ? _game.Devices.FirstOrDefault(d => d.Id == id) : null;

    /// <summary>Maße wie das Modell (Sim: Katalog bzw. Leiste), fürs Abstellen und Stapeln.</summary>
    private static Vector3 DeviceSize(GarageDevice device) => new((float)device.Width, (float)device.Height, (float)device.Depth);

    /// <summary>Leiste, Router und Switch: frei aufgestellt oder auf ihrem Standardplatz (Werkbank, Regal oben, neben dem Tor).</summary>
    private void UpdateDevices()
    {
        foreach (var gone in _devices.Keys.Where(d => d.Carried || !_game.Devices.Contains(d)).ToList())
        {
            _devices[gone].Node.QueueFree();
            _devices.Remove(gone);
        }
        var extra = 0;
        foreach (var device in _game.Devices.Where(d => !d.Carried))
        {
            var anchor = device.Id == 1 && _workbench is not null ? Models.Find(_workbench, "anchor_power_strip") : null;
            var byGate = device.Position is null && anchor is null && !(device.Kind == DeviceKind.Router && device.Id == 2);
            var index = byGate ? extra++ : 0;
            // Zustand mit in der Signatur: LEDs zeigen Links, Aufhängen und Defekt (D-029).
            var where = $"{device.Position}:{index}:{device.Live}:{device.Hung}:{device.IsBroken}:{device.DeadPorts.Count}:{UsedPortsKey(device)}";
            if (_devices.TryGetValue(device, out var shown) && shown.Where == where) continue;
            if (shown.Node is not null) shown.Node.QueueFree();

            Transform3D spot;
            if (device.Position is { } p)
                spot = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad((float)p.YawDegrees)), new Vector3((float)p.X, (float)p.Y, (float)p.Z));
            else if (anchor is not null)
                spot = anchor.GlobalTransform;
            else if (!byGate)
                spot = new Transform3D(Basis.Identity, RackPos + new Vector3(0, 1.82f, 0));
            else
                spot = new Transform3D(Basis.Identity, new Vector3(-2.4f + index * 0.45f, 0, 2.2f));

            var size = DeviceSize(device);
            var body = new StaticBody3D { Name = $"Gerät {device.Id}", Transform = spot };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(0, size.Y / 2, 0) });
            body.SetMeta("interact", $"device:{device.Id}");
            body.AddChild(SpawnDeviceModel(device));
            AddChild(body); // Main liegt im Ursprung: Transform = Weltlage
            _devices[device] = (body, where);
        }
    }

    private string UsedPortsKey(GarageDevice device) =>
        string.Concat(Enumerable.Range(0, device.Ports).Select(p => _game.IsPortFree(new PortRef(device.Id, p)) ? '0' : '1'));

    /// <summary>Modell je Gerät (MODELLE.md 33); LEDs: Power an, wenn es läuft, Port-LED bei Link. Fehlt das Modell: Kiste mit LEDs.</summary>
    private Node3D SpawnDeviceModel(GarageDevice device)
    {
        if (device.Kind == DeviceKind.PowerStrip && Models.Spawn("props/power_strip.glb") is { } strip) return strip;
        var ports = device.Ports;
        var links = device.Hardware is null ? [] : _game.PortStatuses(device);
        var file = device.Model?.ModelFile ?? (device.Kind == DeviceKind.Router ? "props/router_kistchen4.glb" : "props/switch_weiche8.glb");
        if (Models.Spawn(file) is { } model)
        {
            // Aufgehängt: alle LEDs an, nichts tut sich (wie in echt). Kaputt: alles dunkel.
            Models.SetGlow(model, "led_power", !device.IsBroken);
            for (var i = 0; i < ports; i++) Models.SetGlow(model, $"led_port_{i}", device.Hung || i < links.Count && links[i].Link);
            return model;
        }
        var size = DeviceSize(device);
        var box = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            Position = new Vector3(0, size.Y / 2, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = device.Kind == DeviceKind.Router ? new Color(0.92f, 0.92f, 0.88f) : new Color(0.25f, 0.3f, 0.4f) },
        };
        for (var i = 0; i < ports; i++)
            box.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.012f, 0.012f, 0.005f) },
                Position = new Vector3(-size.X / 2 + 0.03f + i * (size.X - 0.06f) / Math.Max(1, ports - 1), size.Y / 4, size.Z / 2 + 0.003f),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 1f, 0.3f), EmissionEnabled = true, Emission = new Color(0.2f, 1f, 0.3f) },
            });
        return box;
    }

    private void UpdateCarried()
    {
        object? carried = (object?)_game.CarriedServer ?? _game.CarriedDevice;
        if (carried != _shownCarried)
        {
            _shownCarried = carried;
            _player.Hold(carried switch
            {
                Server server => SpawnServerModel(server),
                GarageDevice device => SpawnDeviceModel(device),
                _ => null,
            });
        }
        var size = carried switch { GarageDevice d => DeviceSize(d), Server => ServerSize, _ => (Vector3?)null };
        UpdateGhost(carried as IStackable, size, _openPanel is null && !_seated);
    }

    // Laufweg vom Tor zur Werkbank und zum Admin-PC; dort darf nichts auf dem Boden stehen (Regel 12).
    private static readonly Rect2[] Walkways =
    [
        new(new Vector2(-0.45f, -2.0f), new Vector2(0.9f, 5.0f)),  // Mitte: Tor bis Rückwand (x, z)
        new(new Vector2(-2.3f, -2.05f), new Vector2(1.9f, 0.75f)), // vor Werkbank und Stuhl
    ];

    private static bool InWalkway(Vector3 point, Vector3 size, float yaw)
    {
        if (point.Y > 0.3f) return false; // auf Tischen und Regalen egal
        // Umschließendes Rechteck der gedrehten Grundfläche
        var (sin, cos) = (Mathf.Abs(Mathf.Sin(yaw)), Mathf.Abs(Mathf.Cos(yaw)));
        var extent = new Vector2(cos * size.X + sin * size.Z, sin * size.X + cos * size.Z);
        var foot = new Rect2(new Vector2(point.X, point.Z) - extent / 2, extent);
        return Walkways.Any(w => w.Intersects(foot));
    }

    /// <summary>
    /// Durchsichtiger Umriss, wo das Getragene landet: auf einer ebenen Fläche im Blick, grün wenn frei, rot wenn
    /// es etwas berührt oder im Laufweg steht. Mausrad dreht in 15°-Schritten (docs/features/server-assembly/design.md, Regel 12).
    /// </summary>
    private void UpdateGhost(IStackable? carried, Vector3? carriedSize, bool show)
    {
        _ghostSpot = null;
        _ghostStackOn = null;
        _ghostStackReason = null;
        if (_ghost is null)
        {
            _ghostMaterial = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            _ghost = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = _ghostMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(_ghost);
        }
        _ghost.Visible = false;
        if (!show || carriedSize is not { } size) return;
        ((BoxMesh)_ghost.Mesh).Size = size;

        var camera = _player.Camera;
        var from = camera.GlobalPosition;
        var ray = PhysicsRayQueryParameters3D.Create(from, from - camera.GlobalBasis.Z * PlaceRange);
        ray.Exclude = [_player.GetRid()];
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        if (hit.Count == 0) return;
        var point = hit["position"].AsVector3();
        var tag = hit["collider"].AsGodotObject() is Node n && n.HasMeta("interact") ? n.GetMeta("interact").AsString() : "";
        if (carried is not null && StackTarget(tag, hit["collider"].AsGodotObject() as Node3D, point) is var (below, belowNode))
        {
            ShowStackGhost(carried, size, below, belowNode);
            return;
        }
        var onItem = tag.StartsWith("server:") || tag.StartsWith("device:");
        var flat = hit["normal"].AsVector3().Y > 0.7f && !onItem;

        var yaw = _player.Rotation.Y + Mathf.DegToRad(_placeYawDegrees);
        var center = new Transform3D(new Basis(Vector3.Up, yaw), point + new Vector3(0, size.Y / 2 + 0.01f, 0));
        var overlap = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = size - new Vector3(0.02f, 0.02f, 0.02f) }, Transform = center };
        overlap.Exclude = [_player.GetRid()];
        var free = flat && !InWalkway(point, size, yaw) && GetWorld3D().DirectSpaceState.IntersectShape(overlap, 1).Count == 0;

        _ghost.GlobalTransform = center;
        _ghost.Visible = true;
        _ghostMaterial.AlbedoColor = free ? new Color(0.3f, 1f, 0.4f, 0.35f) : new Color(1f, 0.25f, 0.2f, 0.35f);
        if (free) _ghostSpot = new Placement(point.X, point.Y, point.Z, Mathf.RadToDeg(yaw));
    }

    /// <summary>Ab der 4. Ebene wackelt der Stapel leicht, wenn man vorbeiläuft (Zusammenbau Regel 15, nur Optik).</summary>
    private void UpdateWobble()
    {
        var t = (float)Time.GetTicksMsec() / 1000f;
        var nodes = _devices.Select(kv => ((IStackable)kv.Key, kv.Value.Node))
            .Concat(_rackServers.Where(kv => kv.Key.Location == ServerLocation.Floor).Select(kv => ((IStackable)kv.Key, kv.Value.Node)));
        foreach (var (item, node) in nodes)
        {
            if (item.StackedOn is null) continue;
            var near = _game.Wobbles(item) && node.GlobalPosition.DistanceTo(_player.GlobalPosition) < 1.5f;
            node.Rotation = node.Rotation with { Z = near ? Mathf.Sin(t * 9f) * 0.015f : 0f };
        }
    }

    /// <summary>Worauf man zielt: abgestellter Server oder Gerät, im Regal der Server unter dem Fadenkreuz.</summary>
    private (IStackable, Node3D)? StackTarget(string tag, Node3D? collider, Vector3 point)
    {
        if (tag.StartsWith("server:") && _game.FindServer(tag[7..]) is { } s && collider is not null) return (s, collider);
        if (tag.StartsWith("device:") && FindDevice(tag) is { } d && collider is not null) return (d, collider);
        if (tag != "regal") return null;
        // Regal: nächster Server, dessen Oberseite knapp unter dem Treffer liegt.
        var best = _rackServers.Where(kv => kv.Key.Location == ServerLocation.Rack)
            .Select(kv => (Server: kv.Key, Node: kv.Value.Node, Top: StackAnchor(kv.Value.Node, kv.Key)))
            .Where(x => x.Top.DistanceTo(point) < 0.3f)
            .OrderBy(x => x.Top.DistanceTo(point)).FirstOrDefault();
        return best.Server is null ? null : (best.Server, best.Node);
    }

    private static Vector3 StackAnchor(Node3D node, IStackable item) =>
        Models.Find(node, "anchor_stack_top") is Node3D a ? a.GlobalPosition : node.GlobalPosition + Vector3.Up * (float)item.Height;

    /// <summary>Umriss rastet mittig auf <c>anchor_stack_top</c> ein; Mausrad dreht relativ zum unteren Gerät. Grün oder rot mit Grund.</summary>
    private void ShowStackGhost(IStackable carried, Vector3 size, IStackable below, Node3D belowNode)
    {
        var top = StackAnchor(belowNode, below);
        var yaw = belowNode.GlobalRotation.Y + Mathf.DegToRad(_placeYawDegrees);
        var check = _game.CanStack(carried, below, _placeYawDegrees);
        _ghost!.GlobalTransform = new Transform3D(new Basis(Vector3.Up, yaw), top + new Vector3(0, size.Y / 2 + 0.002f, 0));
        _ghost.Visible = true;
        _ghostMaterial!.AlbedoColor = check.Ok ? new Color(0.3f, 1f, 0.4f, 0.35f) : new Color(1f, 0.25f, 0.2f, 0.35f);
        if (!check.Ok)
        {
            _ghostStackReason = check.Reason;
            return;
        }
        _ghostStackOn = below;
        _ghostSpot = new Placement(top.X, top.Y, top.Z, Mathf.RadToDeg(yaw));
    }

    /// <summary>
    /// Auf der Werkbank liegt der Server, der gerade gebaut wird, offen mit allen eingebauten Teilen in ihren Slots.
    /// Wird nur neu gebaut, wenn sich Teile oder Seitenteil ändern.
    /// </summary>
    private void UpdateWorkbenchModel()
    {
        if (_workbench is not null) UpdateOpenModel(_bench, _game.WorkbenchServer, Models.Find(_workbench, "anchor_server") ?? _workbench);
        if (_siteAnchor is not null) UpdateOpenModel(_site, _siteServer, _siteAnchor);
    }

    /// <summary>Offenes Gehäuse mit allen eingebauten Teilen in ihren Slots; neu gebaut, wenn sich Teile oder Seitenteil ändern.</summary>
    private static void UpdateOpenModel(OpenModel open, Server? server, Node3D anchor)
    {
        var signature = server is null ? "" : server.Name + ":" + string.Join(",", server.Parts.Select(p => p.Name + (p.IsBroken ? "!" : ""))) + ":" + server.SidePanelOn + ":" + server.IsPoweredOn;
        if (signature == open.Signature) return;
        open.Clear();
        open.Signature = signature;
        if (server?.Chassis is null) return;

        var chassis = BuildOpenServer(server, open.Parts);
        if (chassis is null) return;
        anchor.AddChild(chassis);
        chassis.RotationDegrees = new Vector3(0, 90, 0); // offene Seite (−X) nach vorn; die Nahansicht dreht es danach selbst
        open.Node = chassis;
    }

    /// <summary>Gehäuse mit allen eingebauten Teilen in ihren Slots (Werkbank, Nahansicht, offen abgestellt oder getragen).</summary>
    private static Node3D? BuildOpenServer(Server server, Dictionary<Part, Node3D> parts)
    {
        if (server.Chassis is null || Models.SpawnPart(server.Chassis) is not { } chassis) return null;
        if (Models.Find(chassis, "side_panel") is { } side) side.Visible = server.SidePanelOn;
        parts[server.Chassis] = chassis;

        void Put(Node3D parent, string slot, Part part)
        {
            if (Models.Attach(parent, slot, Models.SpawnPart(part)) is { } model)
            {
                parts[part] = model;
                if (part is Cpu) Models.SetGlow(model, "bulb", server.IsPoweredOn && !part.IsBroken); // Denkmaschine: Idee leuchtet, solange sie rechnet
            }
        }
        if (server.Board is not null) Put(chassis, "slot_board", server.Board);
        if (server.Psu is not null) Put(chassis, "slot_psu", server.Psu);
        for (var i = 0; i < server.Drives.Count; i++) Put(chassis, $"bay_{i}", server.Drives[i]);
        if (server.Board is null || !parts.TryGetValue(server.Board, out var board)) return chassis;
        for (var i = 0; i < server.Cpus.Count; i++) Put(board, $"slot_cpu_{i}", server.Cpus[i]);
        for (var i = 0; i < server.RamModules.Count; i++) Put(board, $"slot_ram_{i}", server.RamModules[i]);
        if (server.Nic is not null) Put(board, "slot_nic", server.Nic);
        // Slotblende dort weg, wo das NIC-Blech durch die Rückwand geht: Doppelsockel-Boards haben slot_nic weiter außen
        var low = Models.Find(board, "slot_nic") is { } nic && nic.Position.X < -0.1f;
        if (Models.Find(chassis, "slot_cover_mid") is { } mid) mid.Visible = server.Nic is null || low;
        if (Models.Find(chassis, "slot_cover_low") is { } lower) lower.Visible = server.Nic is null || !low;
        return chassis;
    }

    private sealed class OpenModel
    {
        public Node3D? Node { get; set; }
        public string? Signature { get; set; }
        public Dictionary<Part, Node3D> Parts { get; } = [];

        public void Clear()
        {
            Node?.QueueFree();
            Node = null;
            Signature = null;
            Parts.Clear();
        }
    }

    // ---------- Kommandozeile (Screenshots für Tests) ----------

    private static bool _commandLineDone;

    private void HandleCommandLine()
    {
        // Nach dem Neuladen (Beitritt, Abgleich, neues Spiel) nicht noch mal: Demos und --uhr würden sonst die gemeinsame Welt verstellen.
        if (_commandLineDone) return;
        _commandLineDone = true;
        var args = OS.GetCmdlineUserArgs();
        foreach (var arg in args)
        {
            if (arg.StartsWith("--screenshot=")) _screenshotPath = arg["--screenshot=".Length..];
            else if (arg.StartsWith("--frames=")) _framesUntilScreenshot = int.Parse(arg["--frames=".Length..]);
            else if (arg == "--licht=aus") { SetLamp(false); SetWorkLamp(false); }
            else if (arg == "--demo") Demo();
            else if (arg == "--demo-bau") DemoHalfBuilt();
            else if (arg == "--demo-offen") DemoOpenOnFloor();
            else if (arg == "--demo-lager") DemoStorage();
            else if (arg == "--demo-wachhund") DemoWatchdog();
            else if (arg == "--demo-kabel") DemoCables();
            else if (arg == "--demo-stapel") DemoStack();
            else if (arg == "--demo-netz") Desktop.DevicePages.DemoLogin(_game);
            else if (arg == "--demo-einkauf") DemoShopping();
            else if (arg == "--tor=auf") _game.Execute(new SetDoor(true));
            else if (arg.StartsWith("--name=")) Coop.Name = arg["--name=".Length..];
            else if (arg.StartsWith("--passwort=")) Coop.Password = arg["--passwort=".Length..];
            else if (arg == "--host" && Coop.Host is null && Coop.Client is null && StartHosting(Coop.Name, Coop.Password) is { } hostError) _hud.Notify(hostError, 8);
            else if (arg.StartsWith("--join=") && Coop.Client is null && Coop.Host is null)
            {
                if (JoinHost(arg["--join=".Length..], Coop.Name, Coop.Password) is { } joinError) _hud.Notify(joinError, 8);
                else break; // der Rest würde die eigene, gleich verlassene Welt treffen
            }
            else if (arg.StartsWith("--uhr=")) _game.Tick((double.Parse(arg["--uhr=".Length..], System.Globalization.CultureInfo.InvariantCulture) - _game.HourOfDay + 24) % 24 / 24 * Sim.Tuning.RealSecondsPerDay);
            else if (arg == "--demo-hitze") DemoHeat();
            else if (arg == "--demo-schlaf") { _game.Tick(600); Sleep(SleepPlan.UntilMorning); }
        }
        foreach (var arg in args)
            if (arg.StartsWith("--open=")) Open(arg["--open=".Length..]);
            else if (arg == "--look=nah")
            {
                _player.Position = WorkbenchPos + new Vector3(0.9f, 0.05f, 0.9f);
                _player.LookAtPoint(WorkbenchPos + new Vector3(0.5f, 1.1f, 0));
            }
            else if (arg == "--look=stapel")
            {
                _player.Position = new Vector3(0.5f, 0.05f, 0.3f);
                _player.LookAtPoint(new Vector3(1.5f, 0.55f, -0.9f));
            }
            else if (arg.StartsWith("--look=")) _player.LookAtPoint(arg["--look=".Length..] switch
            {
                "werkbank" => WorkbenchPos + new Vector3(0, 0.9f, 0),
                "regal" => RackPos + new Vector3(0, 0.6f, 0),
                "tor" => new Vector3(0, 1.2f, 3f),
                "schlafplatz" => BedPos,
                "lager" => StoragePos + new Vector3(0, 1.0f, 0),
                "ecke" => new Vector3(-2.9f, 1.3f, -2.9f), // hintere linke Ecke (Lichtfehler-Kontrolle)
                _ => _adminPcPos,
            });
        // Desktop-Apps erst nach dem Hinsetzen öffnen
        var apps = args.Where(a => a.StartsWith("--app=")).Select(a => a["--app=".Length..]).ToList();
        var url = args.FirstOrDefault(a => a.StartsWith("--url="))?["--url=".Length..];
        if (apps.Count > 0 || url is not null)
            GetTree().CreateTimer(0.8).Timeout += () =>
            {
                foreach (var app in apps)
                    if (app == "startmenue") _desktop.ShowStartMenu();
                    else _desktop.Open(app);
                if (url is not null && (_desktop.Open("surfbrett")?.Content is BrowserApp browser)) browser.Navigate(url);
            };
    }

    /// <summary>Halb gebauter Server auf der Werkbank (Gehäuse offen, Board, CPU, RAM, Netzteil, noch keine Platte) für Screenshots.</summary>
    private void DemoHalfBuilt()
    {
        var server = _game.Execute(new StartServerOnWorkbench("kiste1")).Value!;
        var chassis = _game.Inventory.OfType<Chassis>().First();
        _game.Execute(new InstallPart(server.Id, chassis.Id, HandsOn: true));
        foreach (var step in new[] { Assembly.PanelScrew + 1, Assembly.PanelScrew + 2, Assembly.Panel }) _game.Execute(new ToggleStep(server.Id, chassis.Id, step, Undo: true));
        foreach (var part in _game.Inventory.Where(p => p is not Drive).OrderBy(p => p is Motherboard ? 0 : 1).ToList()) _game.Execute(new InstallPart(server.Id, part.Id, HandsOn: true));
    }

    /// <summary>Lagerregal: ein fertiger und ein halb gebauter Server eingelagert, Startteile in den Kisten.</summary>
    private void DemoStorage()
    {
        var full = _game.Execute(new AddServer("alt1")).Value!;
        foreach (var part in _game.Inventory.Where(p => p is not Chassis).Take(4).ToList()) _game.Execute(new InstallPart(full.Id, part.Id));
        _game.Execute(new PickUp(full.Id));
        _game.Execute(new StoreServer(full.Id));
        _player.Position = StoragePos + new Vector3(-2.2f, 0.05f, 0);
        _player.LookAtPoint(StoragePos + new Vector3(0, 1.6f, 0));
    }

    /// <summary>UX-Update: halb gebauter Server von der Werkbank geholt und offen auf den Boden gestellt.</summary>
    private void DemoOpenOnFloor()
    {
        DemoHalfBuilt();
        var server = _game.FindServer("kiste1")!;
        _game.Execute(new PickUp(server.Id));
        var spot = WorkbenchPos + new Vector3(0, 0, 0.9f);
        _game.Execute(new PutDown(server.Id, new Placement(spot.X, 0, spot.Z, 90))); // offene Seite (−X) zeigt dann nach +Z, zur Kamera
        _player.Position = spot + new Vector3(0.3f, 0.05f, 1.4f);
        _player.LookAtPoint(spot + new Vector3(0, 0.25f, 0));
    }

    /// <summary>Spielt den M1-Ablauf im Schnelldurchlauf durch, damit Screenshots etwas zeigen.</summary>
    private void Demo()
    {
        var server = _game.Execute(new AddServer("kiste1")).Value!;
        foreach (var part in _game.Inventory.ToList()) _game.Execute(new InstallPart(server.Id, part.Id));
        _game.Execute(new PowerOn(server.Id));
        DemoConsole("ssh kiste1");
        DemoConsole("install-os --raid1");
        _game.Update(Tuning.InstallOsSeconds);
        DemoConsole("df -h");
        DemoConsole("smartctl -a /dev/sda");
        var contract = _game.Execute(new AcceptInquiry(_game.Inquiries.First().Id)).Value!;
        _game.Execute(new Provision(contract.Id, [server.Id]));
        _game.Update(Tuning.RealSecondsPerDay * 1.4); // Tag 2, 08:00 ist vorbei: neue Anfragen im Postfach
        DemoConsole("top");
    }

    private void DemoConsole(string line) => _game.Execute(new TerminalInput(Sim.Game.MainConsole, line));

    /// <summary>Demo fürs Stapeln (Regel 15, D-029): kiste1 frei, Stellwerk 24 quer drauf, Weiche 8 obendrauf; Turm 8 neben dem Tor.</summary>
    private void DemoStack()
    {
        DemoCables();
        _game.Execute(new Cheat(Money: 2000, Reputation: 100));
        foreach (var name in new[] { "Weichensteller Stellwerk 24", "Funkloch Turm 8" })
            _game.Execute(new AddDealerItemToCart(name));
        _game.Execute(new CheckoutBlechbude(Sim.Market.Shipping.Courier));
        _game.Tick(Sim.Tuning.RealSecondsPerDay / 6);
        IStackable below = _game.FindServer("kiste1")!;
        var y = 0.5;
        foreach (var device in new[] { _game.Devices.First(d => d.Name == "Weichensteller Stellwerk 24"), _game.Devices.First(d => d.Kind == DeviceKind.Switch) })
        {
            _game.Execute(new PickUpDevice(device.Id));
            var yaw = device.Model!.Form == DeviceForm.Rack19 ? 90 : 0;
            _game.Execute(new StackOn(0, device.Id, below is Server bs ? bs.Id : 0, below is GarageDevice bd ? bd.Id : 0, new Placement(1.5, y, -0.9, 200 + yaw), yaw));
            y += device.Height;
            below = device;
        }
    }

    /// <summary>Demo für Kabel (Regel 13): kiste1 frei im Raum, Kabel quer durch die Garage, ein Switch hängt noch nirgends.</summary>
    private void DemoCables()
    {
        Demo();
        var server = _game.FindServer("kiste1")!;
        _game.Execute(new PowerOff(server.Id));
        _game.Execute(new PickUp(server.Id));
        _game.Execute(new PutDown(server.Id, new Placement(1.5, 0, -0.9, 200)));
        var strip = _game.Devices.First(d => d.Kind == DeviceKind.PowerStrip);
        var router = _game.Devices.First(d => d.Kind == DeviceKind.Router);
        _game.Execute(new ConnectCable(server.Id, Power: true, new PortRef(strip.Id, 2), [new(1.0, 0.012, 0.2), new(0.2, 0.012, -0.8), new(-0.9, 0.012, -2.3)]));
        _game.Execute(new ConnectCable(server.Id, Power: false, new PortRef(router.Id, 1), [new(1.6, 0.012, 0.1), new(2.2, 0.012, -1.5)]));
        _game.Execute(new PowerOn(server.Id));
        _game.Execute(new Cheat(Money: 100));
        _game.Execute(new BuyEquipment(Equipment.NetworkSwitch));
        var sw = _game.Devices.First(d => d.Kind == DeviceKind.Switch);
        _game.Execute(new PlugDevice(sw.Id, new PortRef(router.Id, 3), [new(-2.0, 0.012, 1.6), new(0.5, 0.012, -0.4), new(2.3, 0.012, -1.9)]));
    }

    /// <summary>Demo für den Wachhund: Exporter läuft, eine Platte stirbt, RAID degraded.</summary>
    private void DemoWatchdog()
    {
        Demo();
        DemoConsole("apt install node-exporter");
        _game.Update(Tuning.AptInstallSeconds + 1);
        _game.Execute(new Cheat(WearOutPart: _game.FindServer("kiste1")!.Drives[1].Id));
        _game.Update(Tuning.RealSecondsPerDay);
        DemoConsole("mdadm --detail /dev/md0");
    }

    /// <summary>Demo für Strom und Wärme: viele Server, warme Garage, Verlauf im Wachhund.</summary>
    private void DemoHeat()
    {
        DemoWatchdog();
        for (var i = 2; i <= 8; i++)
        {
            var s = _game.Execute(new AddServer($"kiste{i}")).Value!;
            var before = _game.Inventory.ToList();
            _game.Execute(new Cheat(StarterKit: true));
            foreach (var part in _game.Inventory.Except(before).ToList()) _game.Execute(new InstallPart(s.Id, part.Id));
            if (_game.TotalWatts + s.LoadWatts < Tuning.FuseLimitWatts) _game.Execute(new PowerOn(s.Id));
        }
        _game.Update(Tuning.RealSecondsPerDay);
    }
}
