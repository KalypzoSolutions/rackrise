using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using RackRise.Sim.Time;

namespace RackRise.Sim;

/// <summary>Ein Messpunkt für den Verlauf im Wachhund (docs/features/monitoring/design.md, Regel 2).</summary>
public sealed record HistoryPoint(double Day, double RoomCelsius, int Watts);

/// <summary>Strom & Wärme (docs/features/power-heat/design.md).</summary>
public sealed partial class Game
{
    private readonly List<HistoryPoint> _history = [];
    private double _historyTimer;

    /// <summary>Raumtemperatur der Garage in °C.</summary>
    public double RoomCelsius { get; internal set; } = Tuning.OutsideCelsius;

    /// <summary>Garagentor offen (kühlt, Regel 4).</summary>
    public bool DoorOpen { get; private set; }

    public bool OwnsFan { get; private set; }
    public bool FanOn { get; private set; }
    public bool OwnsAirConditioner { get; private set; }
    public bool AirConditionerOn { get; private set; }

    /// <summary>Admin-PC läuft (150 W). Geht mit der Sicherung aus und wird am Schreibtisch hochgefahren.</summary>
    public bool AdminPcOn { get; private set; } = true;

    /// <summary>Sicherung ist rausgeflogen: kein Strom in der Garage, bis sie zurückgesetzt wird.</summary>
    public bool FuseTripped { get; private set; }

    /// <summary>Wie oft die Sicherung schon geflogen ist (für Kalle und Statistik).</summary>
    public int FuseTrips { get; private set; }

    /// <summary>Verlauf von Temperatur und Verbrauch, ein Punkt pro Spielstunde, höchstens 24.</summary>
    public IReadOnlyList<HistoryPoint> History => _history;

    /// <summary>Sicherung geflogen (für Ton „Klack“, Licht aus).</summary>
    public event Action? FuseBlown;

    /// <summary>Server hat sich wegen Hitze abgeschaltet (Raum über 55 °C oder CPU ohne Kühlung).</summary>
    public event Action<Server, string>? ServerOverheated;

    /// <summary>Gesamtverbrauch aller eingeschalteten Geräte in Watt (Regel 1).</summary>
    public int TotalWatts
    {
        get
        {
            if (FuseTripped) return 0;
            var watts = _servers.Where(s => s.IsPoweredOn).Sum(s => s.LoadWatts);
            if (AdminPcOn) watts += Tuning.AdminPcWatts;
            watts += NetworkWatts; // Router und Switches (D-029)
            if (CoffeeBrewing) watts += Tuning.CoffeeBrewWatts;
            if (FanOn) watts += Tuning.FanWatts;
            if (AirConditionerOn) watts += Tuning.AirConditionerWatts;
            return watts;
        }
    }

    /// <summary>Kühlung in °C (Regel 4).</summary>
    public double CoolingCelsius =>
        (DoorOpen ? Tuning.DoorCoolingCelsius : 0) +
        (FanOn && !FuseTripped ? Tuning.FanCoolingCelsius : 0) +
        (AirConditionerOn && !FuseTripped ? Tuning.AirConditionerCoolingCelsius : 0);

    /// <summary>Zieltemperatur, der sich der Raum langsam nähert (Regel 3).</summary>
    public double TargetCelsius => Tuning.OutsideCelsius + Tuning.CelsiusPer100Watts * TotalWatts / 100.0 - CoolingCelsius;

    /// <summary>Verschleiß-Faktor durch Hitze (Verschleiß Regel 2).</summary>
    private double HeatWearFactor => RoomCelsius > Tuning.HotWearCelsius ? Tuning.HotWearFactor : 1;

    /// <summary>CPUs drosseln (Regel 5): Last zählt × 1,5.</summary>
    public bool Throttling => RoomCelsius > Tuning.ThrottleCelsius;

    /// <summary>Sicherung zurücksetzen (Sicherungskasten neben dem Tor).</summary>
    internal ActionResult ResetFuse()
    {
        if (!FuseTripped) return ActionResult.Fail("Die Sicherung ist drin. Alles gut.");
        FuseTripped = false;
        return ActionResult.Success;
    }

    /// <summary>Server einschalten (am Regal): prüft Sicherung und Hitze, dann die Fehlerbilder des Servers.</summary>
    internal ActionResult PowerOn(Server server)
    {
        if (FuseTripped) return ActionResult.Fail("Kein Strom. Die Sicherung ist rausgeflogen. Sicherungskasten neben dem Tor!");
        if (RoomCelsius > Tuning.ShutdownCelsius)
            return ActionResult.Fail($"Der Server weigert sich: {RoomCelsius:0} °C in der Garage. Erst runterkühlen.");
        if (!server.IsPlaced) return ActionResult.Fail("Erst abstellen und anschließen.");
        var result = server.PowerOn();
        if (!result.Ok && !server.IsPoweredOn && server.PowerConnected && server.IsComplete &&
            server.Board is { } b && !server.IsDone(b, Assembly.Frontpanel))
            BuddyTrigger("frontpanel");
        if (result.Ok)
        {
            CheckFuse();
            OnPoweredOnWithOldData(server);
        }
        return result;
    }

    /// <summary>Admin-PC hochfahren (am Schreibtisch).</summary>
    internal ActionResult PowerOnAdminPc()
    {
        if (FuseTripped) return ActionResult.Fail("Kein Strom. Die Sicherung ist raus.");
        if (!CircuitLive(Breaker.Desk)) return ActionResult.Fail("Kein Strom am Schreibtisch. Sicherung „Schreibtisch & Netzwerk“ ist unten.");
        AdminPcOn = true;
        CheckFuse();
        return AdminPcOn ? ActionResult.Success : ActionResult.Fail("Klack. Das war wohl zu viel für die Sicherung.");
    }

    /// <summary>„Herunterfahren“ im Startmenü: Der PC ist wirklich aus, die Server laufen weiter.</summary>
    internal void ShutDownAdminPc() => AdminPcOn = false;

    internal void SetDoor(bool open)
    {
        if (open && !DoorOpen) OnDoorOpened();
        DoorOpen = open;
    }

    internal ActionResult SetFan(bool on)
    {
        if (!OwnsFan) return ActionResult.Fail("Du hast keinen Ventilator. Gibt's in der Blechbude.");
        if (on && !CircuitLive(Breaker.Kitchen)) return ActionResult.Fail("Kein Strom. Sicherung „Kaffee & Klima“ ist unten.");
        FanOn = on;
        if (on) CheckFuse();
        return ActionResult.Success;
    }

    internal ActionResult SetAirConditioner(bool on)
    {
        if (!OwnsAirConditioner) return ActionResult.Fail("Du hast kein Klimagerät. Gibt's in der Blechbude.");
        if (on && !CircuitLive(Breaker.Kitchen)) return ActionResult.Fail("Kein Strom. Sicherung „Kaffee & Klima“ ist unten.");
        AirConditionerOn = on;
        if (on) CheckFuse();
        return ActionResult.Success;
    }

    internal ActionResult BuyFan()
    {
        if (OwnsFan) return ActionResult.Fail("Ein Ventilator reicht. Zwei machen nur mehr Wind um nichts.");
        if (!Wallet.TrySpend(Tuning.FanEuro, "Blechbude: Standventilator")) return NoMoney();
        OwnsFan = true;
        return ActionResult.Success;
    }

    internal ActionResult BuyAirConditioner()
    {
        if (OwnsAirConditioner) return ActionResult.Fail("Du hast schon ein Klimagerät.");
        if (!Wallet.TrySpend(Tuning.AirConditionerEuro, "Blechbude: Mobiles Klimagerät")) return NoMoney();
        OwnsAirConditioner = true;
        return ActionResult.Success;
    }

    private static ActionResult NoMoney() =>
        ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");

    /// <summary>Über 3000 W fliegt die Sicherung (Regel 2).</summary>
    private void CheckFuse()
    {
        if (FuseTripped || TotalWatts <= Tuning.FuseLimitWatts) return;
        FuseTripped = true;
        FuseTrips++;
        AdminPcOn = false;
        foreach (var server in _servers.Where(s => s.IsPoweredOn)) server.HardOff();
        RaiseCritical("fuse", "Garage", "Sicherung rausgeflogen! Alles ist aus.");
        FuseBlown?.Invoke();
    }

    /// <summary>Strom, Temperatur, Hitze-Folgen und Verlauf für einen Simulationsschritt.</summary>
    private void SimulatePower(double seconds)
    {
        CheckFuse();
        var hours = GameClock.ToGameHours(seconds);
        var cost = (decimal)(TotalWatts * hours / 1000) * Tuning.ElectricityEuroPerKwh;
        _electricityThisWeek += cost;
        _electricityToday += cost;
        MeterKwh += TotalWatts * hours / 1000;

        // Halbe Strecke zum Ziel pro Spielstunde (Regel 3).
        RoomCelsius += (TargetCelsius - RoomCelsius) * (1 - Math.Pow(0.5, hours));

        if (RoomCelsius > Tuning.ShutdownCelsius)
            foreach (var server in _servers.Where(s => s.IsPoweredOn).ToList())
            {
                server.HardOff();
                ServerOverheated?.Invoke(server, $"{server.Name} hat sich bei {RoomCelsius:0} °C zum Schutz abgeschaltet.");
            }

        // CPU ohne Kühler oder Lüfterkabel: nach 5 min Notabschaltung (Zusammenbau Regel 10).
        foreach (var server in _servers.Where(s => s.IsPoweredOn && !s.IsBooting))
        {
            if (server.CpusCooled) continue;
            server.OverheatSeconds += seconds;
            if (server.OverheatSeconds >= Tuning.CpuFanMissingShutdownSeconds)
            {
                server.HardOff();
                ServerOverheated?.Invoke(server, $"{server.Name}: Notabschaltung, CPU zu heiß! Dreht der CPU-Lüfter überhaupt?");
            }
        }

        _historyTimer += seconds;
        var hourSeconds = Tuning.RealSecondsPerDay / 24;
        while (_historyTimer >= hourSeconds)
        {
            _historyTimer -= hourSeconds;
            _history.Add(new HistoryPoint(Clock.TotalDays, Math.Round(RoomCelsius, 1), TotalWatts));
            if (_history.Count > Tuning.HistoryHours) _history.RemoveAt(0);
        }
    }

    /// <summary>CPU-Temperatur für den Wachhund: Raum + Last, ohne Paste +15 °C, ohne Kühlung steil nach oben.</summary>
    public double CpuCelsius(Server server)
    {
        if (!server.IsPoweredOn) return RoomCelsius;
        var load = Math.Min(1.5, CpuLoadPercent(server) / 100);
        var t = RoomCelsius + 15 + 30 * load;
        if (server.MissingPaste) t += Tuning.MissingPasteCelsius;
        if (!server.CpusCooled) t += 60 * Math.Min(1, server.OverheatSeconds / Tuning.CpuFanMissingShutdownSeconds);
        return Math.Round(t, 1);
    }
}
