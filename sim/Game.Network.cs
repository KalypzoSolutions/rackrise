using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using RackRise.Sim.Time;

namespace RackRise.Sim;

/// <summary>Zustand eines Ports für Wachhund und <c>switch status</c> (Hardware-Katalog Abschnitt 10 Regel 4).</summary>
public sealed record PortStatus(int Port, string? Connected, bool Link, bool Traffic, bool Dead);

/// <summary>Netzwerkgeräte im Betrieb (docs/features/hardware-catalog/design.md Abschnitt 10, D-029).</summary>
public sealed partial class Game
{
    /// <summary>Router/Switches, die gerade laufen (für Strom, Lärm, Licht).</summary>
    public IEnumerable<GarageDevice> NetworkDevices => _devices.Where(d => d.Hardware is not null);

    /// <summary>Verbrauch aller heilen Netzwerkgeräte (sie hängen ohne eigenen Schalter immer am Strom).</summary>
    public int NetworkWatts => NetworkDevices.Where(d => !d.IsBroken && !d.Unpowered).Sum(d => d.Model!.Watts);

    /// <summary>Lärm-Pegel: laute und sehr laute Geräte, die laufen (Abschnitt 8 Regel 4, Abschnitt 10).</summary>
    public int NoiseLevel => FuseTripped ? 0 : NetworkDevices.Count(d => !d.IsBroken && d.Model!.IsLoud);

    /// <summary>Geliefertes Gerät steht ausgesteckt neben dem Tor (wie Leisten, Zusammenbau Regel 13).</summary>
    internal GarageDevice ReceiveDevice(NetworkDevice hardware) => AddDevice(hardware.Model.Kind, hardware);

    /// <summary>Gerät aus- und wieder einschalten: hilft gegen Aufhängen (Abschnitt 10 Regel 3).</summary>
    internal ActionResult RestartDevice(GarageDevice device)
    {
        if (device.Hardware is null) return ActionResult.Fail("Eine Steckdosenleiste startet man nicht neu. Man steckt sie höchstens um.");
        if (device.IsBroken) return ActionResult.Fail($"{device.Name} ist kaputt. Neu starten hilft da auch nicht mehr.");
        var wasHung = device.Hung;
        device.Hung = false;
        RefreshLinks();
        return new ActionResult(true, wasHung ? "Aus, bis drei zählen, an. Die Lämpchen blinken wieder." : "Neu gestartet. Lief vorher eigentlich auch.");
    }

    /// <summary>Ports eines Geräts: was steckt, Link, Verkehr, tot.</summary>
    public IReadOnlyList<PortStatus> PortStatuses(GarageDevice device) =>
        Enumerable.Range(0, device.Ports).Select(i =>
        {
            var port = new PortRef(device.Id, i);
            var plugged = PluggedInto(port);
            var dead = device.DeadPorts.Contains(i);
            var link = plugged is not null && device.Live && !device.PortOff(i) && plugged switch
            {
                Server s => s.IsPoweredOn,
                GarageDevice d => d.Working,
                _ => false,
            };
            var traffic = link && plugged switch { Server s => s.IsUp, GarageDevice d => d.Live, _ => false };
            return new PortStatus(i, plugged switch { Server s => s.Name, GarageDevice d => d.HostName, _ => null }, link, traffic, dead);
        }).ToList();

    /// <summary>Aufhängen und Verschleiß der Netzwerkgeräte für einen Simulationsschritt.</summary>
    private void SimulateNetwork(double seconds)
    {
        if (FuseTripped) return;
        var days = seconds / Tuning.RealSecondsPerDay;
        var changed = false;
        foreach (var d in NetworkDevices.Where(d => !d.IsBroken))
        {
            d.Hardware!.Condition -= Tuning.WearPsuPerDay * Tuning.NetworkWearFactor * HeatWearFactor * days;
            // Im Schnitt HangsPerWeek-mal pro Spielwoche (Poisson); nur ein laufender, verbundener Router kann hängen.
            if (d.Model!.HangsPerWeek > 0 && d.Live && Random.Chance((1 - Math.Exp(-d.Model.HangsPerWeek * days / Tuning.DaysPerWeek)) * 100))
            {
                d.Hung = true;
                changed = true;
            }
        }
        if (changed) RefreshLinks();
    }

    /// <summary>Einmal pro Spieltag: Ausfallwürfel wie bei Teilen (Verschleiß Regel 3); ein Treffer killt das Gerät oder einen Port.</summary>
    private void RollNetworkFailures()
    {
        if (FuseTripped) return;
        foreach (var d in NetworkDevices.Where(d => !d.IsBroken).ToList())
        {
            var chance = FailureChance(d.Hardware!);
            if (chance <= 0 || !Random.Chance(chance)) continue;
            var alive = Enumerable.Range(0, d.Ports).Where(p => !d.DeadPorts.Contains(p)).ToList();
            if (d.Hardware!.ConditionPercent > 0 && alive.Count > 1 && Random.Chance(Tuning.NetworkPortFailurePercent))
                d.DeadPorts.Add(Random.Pick(alive));
            else
                d.Hardware.Break();
        }
        RefreshLinks();
    }

    /// <summary>Wachhund: Router antwortet nicht / Gerät kaputt / Port tot. Nur mit Monitoring (Monitoring Regel 4).</summary>
    private void CheckNetworkAlerts()
    {
        var monitored = _servers.Any(IsMonitored);
        foreach (var d in NetworkDevices)
        {
            Raise($"net:{d.Id}", monitored && (d.Hung || d.IsBroken), d.HostName,
                d.IsBroken ? $"{d.Name} ({d.HostName}) ist ausgefallen! Alles dahinter ist offline."
                : d.Kind == DeviceKind.Router ? $"Router antwortet nicht ({d.Name}). Aus- und einschalten hilft meistens."
                : $"{d.Name} ({d.HostName}) antwortet nicht.", critical: true);
            // Port-Ausfälle sieht nur, wer einen gemanagten Switch hat; sonst merkt man es am Server.
            foreach (var p in d.DeadPorts)
                Raise($"port:{d.Id}:{p}", monitored && d.Model!.Managed, d.HostName, $"{d.HostName}: Port {p + 1} ist tot. Kabel umstecken.");
        }
    }
}
