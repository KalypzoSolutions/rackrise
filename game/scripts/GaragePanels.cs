using Godot;
using RackRise.Sim;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>Gemeinsame Basis für Dialoge in der Garage: Kärtchen in der Mitte, Esc schließt (über Main).</summary>
public abstract partial class GarageDialog(string title, float width = 520, string? icon = null) : Control
{
    protected VBoxContainer Content = null!;
    private Label _message = null!;
    private double _timer;
    protected virtual double RefreshSeconds => 0.5;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.25f), AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
        var (root, box) = Ui.Dialog(title, width, icon);
        AddChild(root);
        Content = new VBoxContainer();
        Content.AddThemeConstantOverride("separation", 8);
        box.AddChild(Content);
        _message = Ui.Label("");
        box.AddChild(_message);
        box.AddChild(Ui.KeyHint("Esc", "schließen"));
        Refresh();
    }

    public override void _Process(double delta)
    {
        if ((_timer -= delta) > 0) return;
        _timer = RefreshSeconds;
        Refresh();
    }

    protected void Refresh()
    {
        Ui.Clear(Content);
        Build();
    }

    protected abstract void Build();

    protected void Say(ActionResult result, string success)
    {
        _message.Text = result.Ok ? success : result.Reason!;
        _message.Modulate = result.Ok ? Ui.Good : Ui.Bad;
        if (!result.Ok) Sfx.Play("beep", -14);
        Refresh();
    }
}

/// <summary>
/// Regal von hinten (docs/features/server-assembly/design.md, Regeln 12–13): 12 Plätze, getragenen Server einschieben,
/// Strom- und Netzkabel stecken, Einschaltknopf, Server herausnehmen. Dazu Steckdosenleiste und Router mit ihren Plätzen.
/// </summary>
public partial class RackPanel(Sim.Game game, Action<string> arms, Action<Server> service, Action<Server, bool> takeCable) : GarageDialog("Regal (Rückseite)", 780, "device/server")
{
    protected override void Build()
    {
        Content.AddChild(Ui.Label($"Steckdosenleiste: {game.UsedPowerSockets}/{game.PowerSockets} belegt · Router/Switch: {game.UsedNetworkPorts}/{game.NetworkPorts} Ports belegt", Ui.Muted));
        if (game.CarriedServer is { } carried)
            Content.AddChild(Ui.Label($"Du trägst {carried.Name}. Klick auf einen freien Platz, um ihn einzuschieben.", Ui.Blue));

        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        for (var slot = Tuning.ShelfSlots - 1; slot >= 0; slot--)
        {
            // Ebenen von oben nach unten, wie man vor dem Regal steht
            var level = slot / 3;
            var place = 2 - slot % 3;
            var index = level * 3 + (2 - place);
            grid.AddChild(SlotCard(index));
        }
        Content.AddChild(grid);
    }

    private Control SlotCard(int slot)
    {
        var server = game.Servers.FirstOrDefault(s => s.Location == ServerLocation.Rack && s.RackSlot == slot);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
        box.AddChild(Ui.Label($"Platz {slot + 1}", Ui.Muted, wrap: false));
        if (server is null)
        {
            if (game.CarriedServer is { } carried)
                box.AddChild(Ui.Button($"{carried.Name} einschieben", () =>
                {
                    var r = game.Execute(new PlaceInRack(carried.Id, slot));
                    if (r.Ok) arms("insert");
                    Say(r, $"{carried.Name} steht. Jetzt Strom- und Netzkabel stecken.");
                }));
            else box.AddChild(Ui.Label("frei", Ui.Muted, wrap: false));
            return Ui.Card(Ui.Cream, box);
        }
        box.AddChild(ServerControls.Build(game, server, arms, Say, service, takeCable));
        return Ui.Card(Ui.Paper, box);
    }
}

/// <summary>Kabel, Einschalten und Aufheben für einen abgestellten Server, im Regal oder frei im Raum (Regeln 12–13).</summary>
public static class ServerControls
{
    /// <param name="takeCable">Kabelende in die Hand nehmen (Server, true = Strom), Regel 13.</param>
    public static Control Build(Sim.Game game, Server s, Action<string> arms, Action<ActionResult, string> say, Action<Server> service, Action<Server, bool> takeCable)
    {
        var box = new VBoxContainer();
        var state = !s.IsPoweredOn ? (s.PowerPlugged && !s.PowerConnected ? "aus, Leiste ohne Strom" : "aus") : s.IsBooting ? "startet" : !s.OsInstalled ? "kein System"
            : !s.NetworkConnected ? (s.NetworkPlugged ? "kein Netz, Switch hängt nirgends" : "kein Netz") : "läuft";
        box.AddChild(Ui.Label($"{s.Name} · {state}", s.IsUp ? Ui.Green : s.IsPoweredOn ? Ui.Warn : Ui.Red, wrap: false));
        var cables = new HFlowContainer();
        cables.AddChild(s.PowerPlugged
            ? Ui.Button("Strom ziehen", () => { game.Execute(new DisconnectCable(s.Id, true)); arms("pull"); say(ActionResult.Success, "Stecker raus. Der Server ist aus, das Kabel hängt noch an ihm."); }, icon: "action/power_unplug")
            : Ui.Button("Stromkabel nehmen", () => takeCable(s, true), icon: "action/power_plug"));
        cables.AddChild(s.NetworkPlugged
            ? Ui.Button("Netz ziehen", () => { game.Execute(new DisconnectCable(s.Id, false)); arms("pull"); say(ActionResult.Success, "Netzkabel raus. Kunden sehen nichts mehr."); }, icon: "action/net_unplug")
            : Ui.Button("Netzkabel nehmen", () => takeCable(s, false), icon: "action/net_plug"));
        // Neu verlegen, ohne abzuziehen (Regel 13): takeCable merkt selbst, dass das Kabel schon steckt.
        if (s.PowerPort is not null) cables.AddChild(Ui.Button("Strom neu verlegen", () => takeCable(s, true), icon: "action/cable_clip"));
        if (s.NetworkPort is not null) cables.AddChild(Ui.Button("Netz neu verlegen", () => takeCable(s, false), icon: "action/cable_clip"));
        if (!s.PowerPlugged || !s.NetworkPlugged)
            cables.AddChild(Ui.Button("Anschließen (nächster freier Platz)", () => say(game.Execute(new PlugIn(s.Id)), $"{s.Name} hängt an Strom und Netz."), icon: "action/power_plug"));
        box.AddChild(cables);
        var actions = new HFlowContainer();
        if (s.IsPoweredOn)
            actions.AddChild(Ui.Button("Ausschalten (hart)", () => { game.Execute(new PowerOff(s.Id)); say(ActionResult.Success, $"{s.Name} ist aus. Hart, aber fair."); }, icon: "os/shutdown"));
        else
        {
            actions.AddChild(Ui.Button("Einschalten", () =>
            {
                var r = game.Execute(new PowerOn(s.Id));
                if (r.Ok) Sfx.Play("boot", -12);
                say(r, $"{s.Name} fährt hoch. Weiter am Admin-PC: ssh {s.Name}");
            }, icon: "action/power_button"));
            actions.AddChild(Ui.Button("Aufheben", () =>
            {
                var r = game.Execute(new PickUp(s.Id));
                if (r.Ok) arms("grab");
                say(r, $"{s.Name} ist in deinen Armen. Zur Werkbank (E) oder abstellen (G).");
            }, icon: "action/pick_up"));
        }
        actions.AddChild(Ui.Button("Aufschrauben", () => service(s), icon: "action/open_case"));
        box.AddChild(actions);
        if (Sim.Game.HasAltar(s)) box.AddChild(Ui.IconLabel("state/altar", $"Uptime {s.UptimeDays:0} Tage. Ein Altar ist erschienen.", Ui.Orange));
        return box;
    }
}

/// <summary>Ein frei im Raum abgestellter Server von hinten (D-018): Kabel stecken, einschalten, aufheben.</summary>
public partial class ServerPanel(Sim.Game game, Server server, Action<string> arms, Action<Server> service, Action<Server, bool> takeCable) : GarageDialog($"{server.Name} (Rückseite)", 460, "device/server")
{
    protected override void Build()
    {
        Content.AddChild(Ui.Label($"Steckdosenleiste: {game.UsedPowerSockets}/{game.PowerSockets} belegt · Router/Switch: {game.UsedNetworkPorts}/{game.NetworkPorts} Ports belegt", Ui.Muted));
        if (!server.IsPlaced)
        {
            Content.AddChild(Ui.Label($"{server.Name} ist in deinen Armen. {Controls.Word("abstellen")} stellt ihn wieder ab.", Ui.Blue));
            return;
        }
        Content.AddChild(Ui.Card(Ui.Paper, ServerControls.Build(game, server, arms, Say, service, takeCable)));
    }
}

/// <summary>Sicherungskasten (docs/features/power-heat/design.md): Verbrauch, Grenze, Hebel wieder hoch.</summary>
public partial class FusePanel(Sim.Game game) : GarageDialog("Sicherungskasten", 460, "device/fuse_box")
{
    protected override void Build()
    {
        var watts = game.TotalWatts;
        Content.AddChild(Ui.Label($"Verbrauch: {watts} W von {Tuning.FuseLimitWatts} W"));
        Content.AddChild(Ui.Bar((double)watts / Tuning.FuseLimitWatts, watts > Tuning.FuseLimitWatts * Tuning.PowerAlertPercent / 100 ? Ui.Red : Ui.Green, 400));
        Content.AddChild(Ui.Label($"Raum {game.RoomCelsius:0.0} °C · Ziel {game.TargetCelsius:0.0} °C · Sicherung schon {game.FuseTrips}× geflogen", Ui.Muted));
        Content.AddChild(Ui.Label($"Stromzähler: {game.MeterKwh:0000.0} kWh", wrap: false));
        if (game.FuseTripped) Content.AddChild(Ui.Label("Der Hauptschalter ist unten. Alles ist aus.", Ui.Red));
        else Content.AddChild(Ui.Label("Alles oben. Alles gut. Noch.", Ui.Green));
        // Sicherungen einzeln rein und raus (power-heat Regel 8)
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 16);
        foreach (var b in Enum.GetValues<Breaker>())
        {
            var on = game.IsBreakerOn(b);
            grid.AddChild(Ui.Label(Sim.Game.BreakerName(b), on ? Ui.Ink : Ui.Red, wrap: false));
            grid.AddChild(Ui.Button(on ? "Rausmachen" : "Rein (Hebel hoch)", () =>
            {
                var r = game.Execute(new SetBreaker(b, !on));
                if (r.Ok) Sfx.Play("klack", -4);
                Say(r, b == Breaker.Main && !on ? "Klack. Licht ist wieder da. Server einzeln wieder einschalten, sonst fliegt sie gleich wieder." : r.Reason ?? "Klack.");
            }, b == Breaker.Main || !game.FuseTripped));
        }
        Content.AddChild(grid);
        var climate = new HFlowContainer();
        climate.AddChild(Ui.Button(game.DoorOpen ? "Tor schließen" : "Tor öffnen", () => game.Execute(new SetDoor(!game.DoorOpen)), icon: "device/garage_door"));
        if (game.OwnsFan) climate.AddChild(Ui.Button(game.FanOn ? "Ventilator aus" : "Ventilator an", () => Say(game.Execute(new SetFan(!game.FanOn)), "Ok."), icon: "device/fan"));
        if (game.OwnsAirConditioner) climate.AddChild(Ui.Button(game.AirConditionerOn ? "Klimagerät aus" : "Klimagerät an", () => Say(game.Execute(new SetAirConditioner(!game.AirConditionerOn)), "Ok."), icon: "device/air_conditioner"));
        Content.AddChild(climate);
        if (!game.OwnsFan || !game.OwnsAirConditioner) Content.AddChild(Ui.Label("Ventilator und Klimagerät gibt's in der Blechbude (blechbude.gx).", Ui.Muted));
    }
}

/// <summary>Kaffeemaschine (docs/features/coffee/design.md).</summary>
public partial class CoffeePanel(Sim.Game game) : GarageDialog("Kaffeemaschine „Brühbert“", 440, "device/coffee_machine")
{
    protected override double RefreshSeconds => 0.2;

    protected override void Build()
    {
        Content.AddChild(Ui.Label($"Energie {game.Energy:0}/100 · heute {game.CupsToday} Tassen{(game.Jittery ? " · du zitterst" : "")}", Ui.Muted));
        if (game.RepairingCoffeeMachine) Content.AddChild(Ui.Label("Du schraubst an der Maschine herum …", Ui.Blue));
        else if (game.CoffeeMachineBroken)
        {
            Content.AddChild(Ui.Label("Kaputt. Sie röchelt nur noch.", Ui.Red));
            Content.AddChild(Ui.Button($"Reparieren ({Ui.Euro(Tuning.CoffeeRepairEuro)}, {Tuning.CoffeeRepairSeconds:0} s)", () => Say(game.Execute(new RepairCoffeeMachine()), "Du schraubst …")));
            Content.AddChild(Ui.Label($"Oder eine neue im Bitbasar ({Ui.Euro(Tuning.CoffeeMachineEuro)}).", Ui.Muted));
        }
        else if (game.CoffeeBrewing)
        {
            Content.AddChild(Ui.Label("Blubb … blubb …", Ui.Blue));
            Content.AddChild(Ui.Bar(game.CoffeeProgress, Ui.Orange, 380));
        }
        else
            Content.AddChild(Ui.Button($"Kaffee kochen ({Ui.Euro(Tuning.CoffeeEuro)}, +{Tuning.CoffeeEnergy:0} Energie, {Tuning.CoffeeBrewWatts} W)", () =>
            {
                var r = game.Execute(new BrewCoffee());
                if (r.Ok) Sfx.Play("brew", -8);
                Say(r, "Die Maschine röchelt los.");
            }));
    }
}

/// <summary>Schlafplatz (docs/features/sleep/design.md): bis morgen oder Nickerchen.</summary>
public partial class SleepPanel(Sim.Game game, Action<SleepPlan> sleep) : GarageDialog("Schlafplatz", 440, "device/bed")
{
    protected override void Build()
    {
        Content.AddChild(Ui.Label($"{Sim.Game.BedName(game.Bed)} · +{Sim.Game.EnergyPerHour(game.Bed):0} Energie pro Stunde · Energie jetzt {game.Energy:0}"));
        var can = game.CanLieDown();
        if (!can.Ok) Content.AddChild(Ui.Label(can.Reason!, Ui.Muted));
        Content.AddChild(Ui.Button($"Bis morgen {Tuning.WakeUpHour:00}:00 schlafen", () => sleep(SleepPlan.UntilMorning), can.Ok, "hud/night"));
        Content.AddChild(Ui.Button($"Nickerchen ({Tuning.NapHours:0} Std.)", () => sleep(SleepPlan.Nap), can.Ok));
        var wake = new CheckBox { Text = "Bei kritischem Alarm wecken", ButtonPressed = game.WakeOnCriticalAlert };
        wake.Toggled += on => game.Execute(new SetWakeOnCriticalAlert(on));
        Content.AddChild(wake);
        Content.AddChild(Ui.Label("Die Server laufen im Zeitraffer weiter. Hoffentlich.", Ui.Muted));
    }
}

/// <summary>Dunkler Bildschirm beim Schlafen mit Zeitraffer-Uhr; danach der Bericht mit Traum.</summary>
public partial class SleepOverlay(Sim.Game game) : Control
{
    private Label _clock = null!;
    private VBoxContainer _box = null!;

    public event Action? Finished;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        AddChild(new ColorRect { Color = new Color(0.05f, 0.04f, 0.1f, 0.94f), AnchorRight = 1, AnchorBottom = 1 });
        _box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _box.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        _box.GrowHorizontal = GrowDirection.Both;
        _box.GrowVertical = GrowDirection.Both;
        _box.CustomMinimumSize = new Vector2(520, 0);
        AddChild(_box);
        _clock = Ui.Title("", 48);
        _clock.AddThemeColorOverride("font_color", Ui.Paper);
        _clock.HorizontalAlignment = HorizontalAlignment.Center;
        _box.AddChild(_clock);
        var z = Ui.Label("Zzz …", Ui.Cream, wrap: false);
        z.HorizontalAlignment = HorizontalAlignment.Center;
        _box.AddChild(z);
        _box.AddChild(Ui.Button("Aufwachen", () => game.Execute(new WakeUp())));
        game.WokeUp += ShowReport;
    }

    public override void _ExitTree() => game.WokeUp -= ShowReport;

    public override void _Process(double delta)
    {
        if (!game.IsSleeping) return;
        var m = (int)(game.HourOfDay * 60);
        _clock.Text = $"{m / 60:00}:{m % 60:00}";
    }

    private void ShowReport(SleepReport r)
    {
        if (r.Player != game.LocalPlayer) return; // ein Mitspieler ist aufgewacht
        Ui.Clear(_box);
        var (panel, content) = Ui.Dialog(r.WokenByAlarm ? "Piep! Piep! Piep!" : "Guten Morgen!", 520);
        if (r.WokenByAlarm)
        {
            Sfx.Play("beep3", -4);
            content.AddChild(Ui.Label($"Geweckt vom Wachhund: {r.Alarm}", Ui.Red));
        }
        content.AddChild(Ui.Label($"Geschlafen: {r.Hours:0.#} Std. · Geld {(r.MoneyChange >= 0 ? "+" : "")}{Ui.Euro(r.MoneyChange)} · {r.NewMails} neue Mails · {r.NewAlerts} Alarme"));
        content.AddChild(Ui.Label($"Traum: „{r.Dream}“", Ui.Muted));
        content.AddChild(Ui.Button("Aufstehen", () => Finished?.Invoke()));
        _box.AddChild(panel);
    }
}

/// <summary>Laptop „Klappkiste“ (D-005): Konsole überall in der Garage, Taste L.</summary>
public partial class LaptopPanel(Sim.Game game) : Control
{
    private Desktop.ConsoleApp _console = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        var (root, content) = Ui.Window("Klappkiste (Laptop)");
        root.OffsetLeft = 160; root.OffsetRight = -160; root.OffsetTop = 120; root.OffsetBottom = -80;
        AddChild(root);
        _console = new Desktop.ConsoleApp(game, "laptop") { SizeFlagsVertical = SizeFlags.ExpandFill };
        content.AddChild(_console);
        content.AddChild(Ui.Label("Aufkleber: „Ich ❤ RAID“. L oder Esc klappt zu.", Ui.Muted));
        _console.FocusInput();
    }
}

/// <summary>Leiste, Router oder Switch (Regel 13, D-029): Modell, Zustand, belegte Plätze, Neustart, eigenes Kabel, aufheben.</summary>
public partial class DevicePanel(Sim.Game game, GarageDevice device, Action<string> arms, Action<GarageDevice> takeCable, Action<GarageDevice> pickUp)
    : GarageDialog(device.Name, 460, device.Kind switch { DeviceKind.PowerStrip => "device/power_strip", DeviceKind.Router => "device/router", _ => "device/switch" })
{
    protected override void Build()
    {
        var used = Enumerable.Range(0, game.PortCount(device.Id)).Count(p => !game.IsPortFree(new PortRef(device.Id, p)));
        var what = device.Kind == DeviceKind.PowerStrip ? "Steckdosen" : "Ports";
        if (device.Model is { } m)
        {
            Content.AddChild(Ui.Label($"{device.HostName} · {m.Describe}", Ui.Muted));
            Content.AddChild(Ui.Label($"Zustand {device.Hardware!.ConditionPercent} % · {(m.IsLoud ? "laut" : m.Loudness == Loudness.Quiet ? "leise" : "still")}", device.Hardware.ConditionPercent < 25 ? Ui.Red : Ui.Muted));
        }
        // Typenschild (Netzwerk-Verwaltung Regeln 1–2): Adresse und Standard-Zugang vom Aufkleber
        if (device.Manageable)
        {
            var (user, pw) = Sim.Game.DefaultLogin(device);
            var ip = game.AddressOf(device);
            Content.AddChild(Ui.Label($"Typenschild: S/N {device.Serial}" + (ip is null ? "" : $" · http://{ip}") + $" · Aufkleber: {user} / {pw}"
                + (Sim.Game.UsesDefaultPassword(device) ? " (noch aktiv!)" : " (geändert)"), Sim.Game.UsesDefaultPassword(device) ? Ui.Red : Ui.Muted));
        }
        Content.AddChild(Ui.Label($"{used}/{game.PortCount(device.Id)} {what} belegt" + (device.DeadPorts.Count > 0 ? $" · tot: Port {string.Join(", ", device.DeadPorts.Order().Select(p => p + 1))}" : ""), Ui.Muted));
        Content.AddChild(device switch
        {
            { IsBroken: true } => Ui.Label("Kaputt. Alles dahinter ist offline. Ersatz gibt's bei Blechbude oder Bitbasar.", Ui.Red),
            { Hung: true } => Ui.Label("Hängt. Lämpchen leuchten alle gleichzeitig, nichts geht. Neu starten!", Ui.Red),
            { Kind: DeviceKind.Router } => device.Live ? Ui.Label("Hängt am Internet. Lämpchen blinkt zufrieden.", Ui.Green) : Ui.Label("Steckt nicht an der Internet-Dose.", Ui.Red),
            { Kind: DeviceKind.PowerStrip } => Ui.Label(device.Live ? "Hat Strom." : device.Uplink is null ? "Steckt nirgends. Kein Strom." : "Hängt an einer Leiste ohne Strom.", device.Live ? Ui.Green : Ui.Red),
            _ => Ui.Label(device.Live ? "Verbunden mit dem Router." : device.Uplink is null ? "Steckt nirgends. Kein Netz." : "Hängt an einem Gerät ohne Netz.", device.Live ? Ui.Green : Ui.Red),
        });
        // Gemanagte Switches zeigen ihre Ports (Abschnitt 10 Regel 4), ungemanagte sind stumm.
        if (device.Model?.Managed == true && device.Live)
        {
            var ports = game.PortStatuses(device).Where(p => p.Connected is not null || p.Dead).ToList();
            foreach (var p in ports.Take(8))
                Content.AddChild(Ui.Label($"Port {p.Port + 1}: {(p.Dead ? "defekt" : p.Traffic ? "Verkehr" : p.Link ? "Link" : "kein Link")} · {p.Connected ?? "–"}", p.Dead ? Ui.Red : p.Traffic ? Ui.Green : Ui.Muted));
            if (ports.Count > 8) Content.AddChild(Ui.Label($"… und {ports.Count - 8} weitere (Konsole: switch status {device.HostName})", Ui.Muted));
        }
        var row = new HFlowContainer();
        if (device.Hardware is not null)
            row.AddChild(Ui.Button("Neu starten", () => { var r = game.Execute(new RestartDevice(device.Id)); arms("pull"); Say(r, r.Reason ?? ""); }, icon: "action/power_button"));
        // Reset-Knopf hinten (Regel 5): Werkszustand, falls man sich ausgesperrt hat
        if (device.Manageable)
            row.AddChild(Ui.Button("Reset (Knopf hinten)", () => { var r = game.Execute(new ResetDevice(device.Id)); arms("insert"); Say(r, r.Reason ?? ""); }, icon: "action/power_button"));
        if (device.Kind == DeviceKind.Router)
            row.AddChild(device.Uplink is null
                ? Ui.Button("An die Internet-Dose", () => { var r = game.Execute(new PlugDevice(device.Id, Sim.Game.InternetPort)); arms("insert"); Say(r, "Steckt. Das Internet ist wieder da. Oder zumindest das Lämpchen."); }, icon: "action/net_plug")
                : Ui.Button("Von der Dose abziehen", () => { game.Execute(new UnplugDevice(device.Id)); arms("pull"); Say(ActionResult.Success, "Abgezogen. Kein Internet mehr, für niemanden."); }, icon: "action/net_unplug"));
        else
            row.AddChild(device.Uplink is null
                ? Ui.Button("Kabel nehmen", () => takeCable(device), icon: device.Kind == DeviceKind.PowerStrip ? "action/power_plug" : "action/net_plug")
                : Ui.Button("Kabel ziehen", () => { game.Execute(new UnplugDevice(device.Id)); arms("pull"); Say(ActionResult.Success, "Stecker raus. Alles, was dranhängt, hat jetzt Pause."); }, icon: device.Kind == DeviceKind.PowerStrip ? "action/power_unplug" : "action/net_unplug"));
        if (device.Uplink is not null && device.Kind != DeviceKind.Router) row.AddChild(Ui.Button("Neu verlegen", () => takeCable(device), icon: "action/cable_clip"));
        row.AddChild(Ui.Button("Aufheben", () => pickUp(device), icon: "action/pick_up"));
        Content.AddChild(row);
    }
}
