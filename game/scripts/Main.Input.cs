using Godot;
using RackRise.Sim;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Eingaben im Gehen (D-024, docs/features/controls/design.md): Aktionen aus <see cref="Controls"/> statt fester Tasten,
/// Linksklick macht, kurzer Rechtsklick öffnet das Kreismenü, Daumentasten gehen zurück/weiter, Doppelklick läuft hin.
/// Dazu der Umriss um das Objekt unter dem Fadenkreuz.
/// </summary>
public partial class Main
{
    private const float WalkClickRange = 25f;
    private RadialMenu? _radial;
    private MeshInstance3D? _focusBox;
    private ShaderMaterial? _focusMaterial;
    private CollisionObject3D? _focusShown;

    private bool Walking => _openPanel is null && _pauseMenu is null && _radial is null && !_seated;
    private bool CarryingSomething => _game.CarriedServer is not null || _game.CarriedDevice is not null;

    /// <summary>Daumentasten vor allem anderen: zurück/weiter in Pause, Desktop, Nahansicht und Dialogen.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Xbutton1 or MouseButton.Xbutton2 } thumb) return;
        if (_radial is not null) return; // das Kreismenü schließt sich selbst
        var back = thumb.ButtonIndex == MouseButton.Xbutton1;
        if (_pauseMenu is not null) { if (back && !_pauseMenu.Back()) ClosePauseMenu(); }
        else if (_seated) { if (!_desktop.Navigate(back) && back) StandUp(); }
        else if (_openPanel is not null) { if (back) ClosePanel(); }
        else return;
        GetViewport().SetInputAsHandled();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_seated) return; // Am PC gehört die Eingabe dem Desktop (Esc halten = aufstehen)
        if (_game.IsSleeping) return;

        if (@event is InputEventMouseButton mouse)
        {
            if (Walking && Input.MouseMode == Input.MouseModeEnum.Captured) WalkingMouse(mouse);
            return;
        }
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.Escape)
        {
            if (_pauseMenu is not null) { if (!_pauseMenu.Back()) ClosePauseMenu(); }
            else if (_openPanel is not null) ClosePanel();
            else OpenPauseMenu();
        }
        else if (_openPanel is LaptopPanel && Controls.Pressed(key, "laptop") && !key.CtrlPressed) ClosePanel();
        else if (!Walking) return;
        else if (Controls.Pressed(key, "benutzen")) Use();
        else if (Controls.Pressed(key, "abstellen")) PutDownOrDrop();
        else if (Controls.Pressed(key, "laptop")) OpenLaptop();
        else if (Controls.Pressed(key, "zum_pc")) WalkToPc();
    }

    // „Zum PC“ (UX-Update): hinlaufen wie beim Doppelklick, am Ziel hinsetzen; WASD bricht ab.
    private bool _walkingToPc;

    private void WalkToPc()
    {
        _player.WalkTo(PcStandPoint);
        _walkingToPc = true;
    }

    private Vector3 PcStandPoint => new(_adminPcPos.X, _player.GlobalPosition.Y, _adminPcPos.Z + 0.9f);

    private void UpdateWalkToPc()
    {
        if (!_walkingToPc || _player.AutoWalking) return;
        _walkingToPc = false;
        var off = PcStandPoint - _player.GlobalPosition;
        if (new Vector2(off.X, off.Z).Length() < 0.6f && Walking) SitDown();
    }

    private void WalkingMouse(InputEventMouseButton mouse)
    {
        switch (mouse)
        {
            case { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } when CarryingSomething:
                Rotate(mouse.ButtonIndex == MouseButton.WheelUp ? 15 : -15);
                break;
            case { Pressed: true, ButtonIndex: MouseButton.Left, DoubleClick: true }:
                WalkToCrosshair();
                break;
            case { Pressed: true, ButtonIndex: MouseButton.Left }:
                Click();
                break;
            case { Pressed: true, ButtonIndex: MouseButton.Right }:
                RightClick();
                break;
        }
    }

    /// <summary>Für Fließtext: wie man benutzt bzw. ein Kabel fallen lässt (Maus: Links-/Rechtsklick).</summary>
    private static string UseWord => Controls.Word("benutzen");
    private static string DropWord => GraphicsSettings.MouseHints ? "Rechtsklick" : Controls.KeyText("abstellen");

    private void Rotate(float degrees) => _placeYawDegrees = (_placeYawDegrees + degrees + 360) % 360;

    /// <summary>E: benutzen bzw. Kabel einstecken.</summary>
    private void Use()
    {
        var target = _player.FocusedInteractable;
        if (_hand is not null) PlugHand(target);
        else if (target is not null) Open(target);
    }

    /// <summary>Linksklick = machen: wie E am Objekt, beim Tragen ohne Ziel abstellen.</summary>
    private void Click()
    {
        if (_hand is not null || _player.FocusedInteractable is not null) Use();
        else if (CarryingSomething) PutDownOrDrop();
    }

    /// <summary>G: abstellen bzw. Kabel fallen lassen.</summary>
    private void PutDownOrDrop()
    {
        if (_hand is not null) DropCable();
        else if (_ghostSpot is not null && _ghostStackOn is { } below && ((IStackable?)_game.CarriedServer ?? _game.CarriedDevice) is { } top)
        {
            // Stapeln (Zusammenbau Regel 15): Umriss ist auf dem unteren Gerät eingerastet.
            var r = _game.Execute(new StackOn(top is Server ts ? ts.Id : 0, top is GarageDevice td ? td.Id : 0, below is Server bs ? bs.Id : 0, below is GarageDevice bd ? bd.Id : 0, _ghostSpot, _placeYawDegrees));
            if (r.Ok) _player.PlayArms("insert");
            _hud.Notify(r.Ok ? $"{top.Name} steht auf {below.Name}." : r.Reason!);
        }
        else if (_game.CarriedDevice is { } device)
        {
            if (_ghostSpot is null) _hud.Notify(_ghostStackReason ?? "Da passt es nicht hin. Freie, ebene Fläche suchen (nicht im Laufweg).");
            else if (_game.Execute(new PutDownDevice(device.Id, _ghostSpot)).Ok) _player.PlayArms("insert");
        }
        else if (_game.CarriedServer is { } carried)
        {
            if (_ghostSpot is null) _hud.Notify(_ghostStackReason ?? "Da passt er nicht hin. Freie, ebene Fläche suchen (nicht im Laufweg).");
            else if (_game.Execute(new PutDown(carried.Id, _ghostSpot)).Ok)
            {
                _player.PlayArms("insert");
                _hud.Notify($"{carried.Name} steht. {Controls.Word("benutzen")}: Kabel stecken und einschalten.");
            }
        }
    }

    private void OpenLaptop()
    {
        if (_game.OwnsLaptop) Open("laptop");
        else _hud.Notify("Du hast keinen Laptop. Die Blechbude hat einen „Klappkiste“.");
    }

    // ---------- Kreismenü (Regel 3) ----------

    /// <summary>Rechtsklick: mit Kabel in der Hand abbrechen, sonst Kreismenü am Objekt (oder allgemein).</summary>
    private void RightClick()
    {
        if (_hand is not null)
        {
            DropCable();
            _hud.Notify("Kabel fallen gelassen.");
            return;
        }
        var target = _player.FocusedInteractable;
        var items = target is null ? [] : ActionsFor(target);
        if (CarryingSomething)
        {
            var name = _game.CarriedServer?.Name ?? _game.CarriedDevice!.Name;
            items.Add(new($"{name} abstellen", "action/place", PutDownOrDrop, _ghostSpot is not null));
            items.Add(new("Nach links drehen", "action/rotate", () => Rotate(15)));
            items.Add(new("Nach rechts drehen", "action/rotate", () => Rotate(-15)));
        }
        if (items.Count == 0)
        {
            if (_game.OwnsLaptop) items.Add(new("Laptop", "device/laptop", OpenLaptop));
            items.Add(new("Speichern", "hud/save", () => Save(notify: true)));
            items.Add(new("Einstellungen", "settings/controls", () => Open("einstellungen")));
            items.Add(new("Pause", "os/pause", OpenPauseMenu));
        }
        var title = target is null ? CarryingSomething ? "Tragen" : "Was jetzt?" : TitleOf(target);
        ShowRadial(title, items);
    }

    private void ShowRadial(string title, List<RadialMenu.Item> items)
    {
        _player.ControlsEnabled = false;
        _radial = new RadialMenu(title, items, () =>
        {
            _radial = null;
            if (_openPanel is null && _pauseMenu is null && !_seated)
            {
                _player.ControlsEnabled = true;
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        });
        _ui.AddChild(_radial);
    }

    private string TitleOf(string target) => target switch
    {
        { } s when s.StartsWith("server:") => s[7..],
        { } s when s.StartsWith("device:") && FindDevice(s) is { } d => d.Name,
        _ => PromptLabel(target) ?? target,
    };

    /// <summary>Text des Benutzen-Hinweises („Tor öffnen (kühlt)“) für ein Objekt.</summary>
    private string? PromptLabel(string target)
    {
        var first = PromptFor(target)?.Split(';')[0];
        return first is not null && first.StartsWith("@benutzen|") ? first["@benutzen|".Length..] : null;
    }

    /// <summary>Alle Aktionen am Objekt: Benutzen zuerst, bei Servern und Geräten auch Aufheben, Aufschrauben, Infos.</summary>
    private List<RadialMenu.Item> ActionsFor(string target)
    {
        var items = new List<RadialMenu.Item>();
        if (PromptLabel(target) is { } use) items.Add(new(use, "action/use", () => Open(target)));
        if (target.StartsWith("server:") && _game.FindServer(target[7..]) is { } server)
        {
            items.Add(new("Aufheben", "action/pick_up", () => PickUpServer(server), !server.IsPoweredOn && !CarryingSomething));
            items.Add(new("Aufschrauben", "action/open_case", () => OpenSite(server), server.Location != ServerLocation.Workbench));
            // UX-Update: Strom/Netz, Ein/Aus und Ersatz direkt am Server
            if (server.IsPlaced && (!server.PowerPlugged || !server.NetworkPlugged))
                items.Add(new("Anschließen", "action/power_plug", () => _hud.Notify(_game.Execute(new PlugIn(server.Id)) is { Ok: false } r ? r.Reason! : $"{server.Name} hängt an Strom und Netz.")));
            if (server.IsPoweredOn)
                items.Add(new(server.IsUp ? "Herunterfahren" : "Ausschalten (hart)", "os/shutdown", () =>
                {
                    if (server.IsUp) _hud.Notify(_game.Execute(new TerminalClick(server.Id, "shutdown")) is var t && t.Ok ? t.Value! : t.Reason!);
                    else _game.Execute(new PowerOff(server.Id));
                }));
            else if (server.IsPlaced)
                items.Add(new("Einschalten", "action/power_button", () =>
                {
                    var r = _game.Execute(new PowerOn(server.Id));
                    if (r.Ok) Sfx.Play("boot", -12);
                    _hud.Notify(r.Ok ? $"{server.Name} fährt hoch." : r.Reason!);
                }));
            if (server.HasBrokenPart)
                items.Add(new("Ersatz suchen", "action/find_spare", () =>
                {
                    // shortcut: öffnet die Seite am Admin-PC; ist er aus, landet sie nach dem Anmelden hinter der Übersicht.
                    var kind = Sim.Parts.Catalog.KindOf(server.Parts.First(p => p.IsBroken));
                    _desktop.OpenUrl(Desktop.WebPages.ListAddress(kind, "preis", "alle", 1, "", server.Name));
                    SitDown();
                }));
            items.Add(new("Infos", "action/info", () => _hud.Notify(ServerInfo(server), 6)));
        }
        else if (target.StartsWith("device:") && FindDevice(target) is { } device)
        {
            items.Add(new("Aufheben", "action/pick_up", () => PickUpDevice(device), !CarryingSomething));
            if (device.Hardware is not null)
                items.Add(new("Neu starten", "action/power_button", () => { var r = _game.Execute(new RestartDevice(device.Id)); _hud.Notify(r.Reason ?? "Neu gestartet.", 4); }, !device.IsBroken));
            items.Add(new("Infos", "action/info", () => _hud.Notify(device.Hardware is null
                ? $"{device.Name}: {(device.Live ? "hat Strom" : "ohne Strom")}."
                : $"{device.Name} ({device.HostName}): {(device.IsBroken ? "kaputt" : device.Hung ? "hängt" : device.Live ? "läuft" : "kein Netz")}, Zustand {device.Hardware.ConditionPercent} %.", 5)));
        }
        return items;
    }

    private void PickUpServer(Server server)
    {
        var r = _game.Execute(new PickUp(server.Id));
        if (r.Ok) _player.PlayArms("grab");
        _hud.Notify(r.Ok ? $"{server.Name} in den Armen. {Controls.Word("abstellen")} stellt ihn ab." : r.Reason!);
    }

    private static string ServerInfo(Server s) =>
        $"{s.Name}: {(s.IsPoweredOn ? "läuft" : "aus")} · {s.Cores} Kerne · {s.RamGb} GB RAM · {s.StorageGb} GB · {s.LoadWatts} W";

    // ---------- Klick-zum-Laufen (Regel 6) ----------

    /// <summary>Doppelklick auf Boden oder Gerät: hinlaufen (gerade Linie, stoppt an Hindernissen und bei WASD).</summary>
    private void WalkToCrosshair()
    {
        var camera = _player.Camera;
        var from = camera.GlobalPosition;
        var query = PhysicsRayQueryParameters3D.Create(from, from - camera.GlobalBasis.Z * WalkClickRange);
        query.Exclude = [_player.GetRid()];
        var hit = camera.GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (hit.Count == 0) return;
        var point = hit["position"].AsVector3();
        var normal = hit["normal"].AsVector3();
        if (hit["collider"].AsGodotObject() is Node n && n.HasMeta("interact"))
        {
            var flat = new Vector3(point.X - from.X, 0, point.Z - from.Z);
            if (flat.Length() < 1.2f) return; // steht schon davor
            _player.WalkTo(point - flat.Normalized() * 1.0f);
        }
        else if (normal.Y > 0.7f) _player.WalkTo(point);
    }

    // ---------- Umriss am Objekt unter dem Fadenkreuz (Regel 2) ----------

    private void UpdateFocusHighlight()
    {
        var body = Walking && _hand is null && _player.FocusedInteractable is { } target && PromptLabel(target) is not null ? _player.FocusedBody : null;
        if (body == _focusShown) return;
        _focusShown = body;
        if (body?.GetChildren().OfType<CollisionShape3D>().FirstOrDefault(c => c.Shape is BoxShape3D) is not { } shape)
        {
            if (_focusBox is not null) _focusBox.Visible = false;
            return;
        }
        var size = ((BoxShape3D)shape.Shape).Size + Vector3.One * 0.03f;
        if (_focusBox is null)
        {
            _focusMaterial = new ShaderMaterial { Shader = new Shader { Code = FocusShader } };
            _focusBox = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = _focusMaterial };
            AddChild(_focusBox);
        }
        _focusBox.Mesh = new BoxMesh { Size = size };
        _focusMaterial!.SetShaderParameter("half_size", size / 2);
        _focusBox.GlobalTransform = shape.GlobalTransform;
        _focusBox.Visible = true;
    }

    // Kanten kräftig, Flächen ganz zart: ein Comic-Umriss um die Kiste des Objekts
    private const string FocusShader = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
        uniform vec3 half_size;
        uniform vec4 color : source_color = vec4(1.0, 0.85, 0.2, 1.0);
        varying vec3 p;
        void vertex() { p = VERTEX; }
        void fragment() {
            vec3 d = half_size - abs(p);
            float w = 0.012;
            float edges = step(d.x, w) + step(d.y, w) + step(d.z, w);
            ALBEDO = color.rgb;
            ALPHA = edges >= 2.0 ? 0.95 : 0.07;
        }
        """;
}
