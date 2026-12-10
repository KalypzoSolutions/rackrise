using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Sicherungsautomaten im Sicherungskasten, von links nach rechts wie im Modell (power-heat Regel 8).</summary>
public enum Breaker { Main, Light, Door, Bench, Shelf, Desk, Kitchen }

/// <summary>
/// Sicherungen einzeln rausmachen (docs/features/power-heat/design.md Regel 8) und Stromzähler (Regel 9).
/// Hauptschalter = dieselbe Sicherung, die bei Überlast fliegt; die anderen schalten je einen Stromkreis.
/// </summary>
public sealed partial class Game
{
    private readonly HashSet<Breaker> _breakersOff = [];

    /// <summary>Zählerstand in kWh, läuft mit jedem verbrauchten Watt (Startwert vom Vormieter).</summary>
    public double MeterKwh { get; private set; } = Tuning.MeterStartKwh;

    public static string BreakerName(Breaker b) => b switch
    {
        Breaker.Main => "Hauptschalter",
        Breaker.Light => "Licht",
        Breaker.Door => "Steckdose am Tor",
        Breaker.Bench => "Steckdose Werkbank",
        Breaker.Shelf => "Steckdose Regal",
        Breaker.Desk => "Schreibtisch & Netzwerk",
        _ => "Kaffee & Klima",
    };

    /// <summary>Hebel oben (Hauptschalter: Sicherung drin).</summary>
    public bool IsBreakerOn(Breaker b) => b == Breaker.Main ? !FuseTripped : !_breakersOff.Contains(b);

    /// <summary>Stromkreis hat Strom: Hauptschalter und eigener Automat oben.</summary>
    public bool CircuitLive(Breaker b) => !FuseTripped && !_breakersOff.Contains(b);

    /// <summary>Wandsteckdose 0 = Tor, 1 = Werkbank, 2 = Regal (Tuning.WallSockets).</summary>
    private bool WallSocketLive(int socket) => CircuitLive(socket switch { 0 => Breaker.Door, 1 => Breaker.Bench, _ => Breaker.Shelf });

    internal ActionResult SetBreaker(Breaker b, bool on)
    {
        if (IsBreakerOn(b) == on) return ActionResult.Fail(on ? "Der ist schon oben." : "Der ist schon unten.");
        if (b == Breaker.Main)
        {
            if (on) return ResetFuse();
            FuseTripped = true; // von Hand: zählt nicht als „geflogen“, kein Alarm
            AdminPcOn = false;
            foreach (var server in _servers.Where(s => s.IsPoweredOn)) server.HardOff();
            return new ActionResult(true, "Klack. Alles aus. Server sind hart ausgegangen, Kunden merken das.");
        }
        if (on) _breakersOff.Remove(b);
        else
        {
            _breakersOff.Add(b);
            if (b == Breaker.Desk) AdminPcOn = false;
            if (b == Breaker.Kitchen) { FanOn = false; AirConditionerOn = false; _coffeeLeft = 0; }
        }
        RefreshLinks();
        return new ActionResult(true, on ? $"„{BreakerName(b)}“ hat wieder Strom." : $"„{BreakerName(b)}“ ist aus.");
    }

    /// <summary>Router und Switches hängen am Kreis „Schreibtisch &amp; Netzwerk“.</summary>
    private void ApplyDeskCircuit()
    {
        foreach (var d in _devices.Where(d => d.Kind is DeviceKind.Router or DeviceKind.Switch))
            d.Unpowered = _breakersOff.Contains(Breaker.Desk);
    }

    internal void RestoreBreakers(IEnumerable<Breaker>? off, double meterKwh)
    {
        _breakersOff.Clear();
        _breakersOff.UnionWith(off ?? []);
        if (meterKwh > 0) MeterKwh = meterKwh;
    }

    internal IEnumerable<Breaker> BreakersOff => _breakersOff.Order();
}
