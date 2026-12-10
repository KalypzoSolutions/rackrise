using RackRise.Sim.Customers;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Ein Alarm im Wachhund (docs/features/monitoring/design.md, Regel 3).</summary>
public sealed class Alert(int id, int day, string server, string text, bool critical = false)
{
    public int Id { get; } = id;
    public int Day { get; } = day;
    public string Server { get; } = server;
    public string Text { get; } = text;

    /// <summary>Kritisch: weckt beim Schlafen (docs/features/sleep/design.md, Regel 5).</summary>
    public bool Critical { get; } = critical;
    public bool Acknowledged { get; internal set; }
}

/// <summary>Monitoring mit node-exporter und dem Dashboard „Wachhund“.</summary>
public sealed partial class Game
{
    private readonly List<Alert> _alerts = [];

    /// <summary>Gerade aktive Alarm-Gründe. Ein Grund löst nur einmal aus, bis er verschwindet.</summary>
    private readonly HashSet<string> _activeAlertKeys = [];
    private int _nextAlertId = 1;

    /// <summary>Alarmhistorie, neueste zuletzt (Regel 5).</summary>
    public IReadOnlyList<Alert> Alerts => _alerts;

    public event Action<Alert>? AlertRaised;

    /// <summary>Server erscheint im Wachhund, sobald node-exporter installiert ist (Regel 1).</summary>
    public static bool IsMonitored(Server server) => server.IsServiceInstalled(Tuning.MonitoringPackage);

    /// <summary>Exporter installiert und läuft: Der Wachhund bekommt Daten.</summary>
    public static bool HasMonitoringData(Server server) => server.IsUp && server.IsServiceRunning(Tuning.MonitoringPackage);

    /// <summary>Server-Status für die Kachel.</summary>
    public static string MonitoringStatus(Server server) =>
        !server.IsPoweredOn || !server.OsInstalled ? "DOWN"
        : server.IsBooting ? "BOOTET"
        : !server.IsServiceRunning(Tuning.MonitoringPackage) ? "NO DATA"
        : server.IsDegraded ? "DEGRADED"
        : "OK";

    internal void Acknowledge(Alert alert) => alert.Acknowledged = true;

    internal void AcknowledgeAll()
    {
        foreach (var a in _alerts) a.Acknowledged = true;
    }

    /// <summary>Alarme prüfen (nach jedem Simulationsschritt). Ohne Monitoring gibt es keine Alarme (Regel 4).</summary>
    internal void CheckAlerts()
    {
        foreach (var server in _servers.Where(s => IsMonitored(s) && s.Location != ServerLocation.Storage)) // eingelagert = bewusst aus
        {
            Raise($"down:{server.Name}", !server.IsUp && !server.IsBooting, server.Name, $"{server.Name} ist nicht erreichbar!", critical: true);
            Raise($"raid:{server.Name}", server.IsUp && server.IsDegraded, server.Name, $"{server.Name}: RAID 1 degraded, eine Platte fehlt oder ist kaputt.", critical: true);
            for (var i = 0; i < server.Drives.Count; i++)
            {
                var drive = server.Drives[i];
                var device = $"/dev/sd{(char)('a' + i)}";
                Raise($"disk:{server.Name}:{i}", drive.ConditionPercent <= Tuning.SmartWarnPercent, server.Name,
                    drive.IsBroken ? $"{server.Name}: Platte {device} ist ausgefallen!" : $"{server.Name}: Platte {device} nur noch {drive.ConditionPercent} %. Ersatz bereitlegen!",
                    critical: drive.IsBroken);
            }
        }

        // Raum-Alarme brauchen mindestens einen überwachten Server (Regel 4: ohne Monitoring keine Alarme).
        if (_servers.Any(HasMonitoringData))
        {
            Raise("temp", RoomCelsius > Tuning.TemperatureAlertCelsius, "Garage", $"Garage {RoomCelsius:0} °C! Tor auf, Ventilator an oder weniger Server.");
            Raise("power", TotalWatts > Tuning.FuseLimitWatts * Tuning.PowerAlertPercent / 100, "Garage",
                $"Verbrauch {TotalWatts} W, über {Tuning.PowerAlertPercent:0} % der Sicherung. Gleich macht es Klack.");
        }
        else
        {
            _activeAlertKeys.Remove("temp");
            _activeAlertKeys.Remove("power");
        }
        if (!FuseTripped) _activeAlertKeys.Remove("fuse");
        CheckNetworkAlerts();
        CheckAdminAlerts();

        var week = Clock.Week;
        foreach (var contract in _contracts.Where(c => c is { Status: ContractStatus.Active, Server: not null } && IsMonitored(c.Server)))
        {
            var atRisk = contract.ActiveSecondsThisWeek > 0 &&
                         contract.UpSecondsThisWeek / contract.ActiveSecondsThisWeek * 100 < contract.Product.SlaPercent + Tuning.SlaAlertBufferPercent;
            Raise($"sla:{contract.CustomerName}:{week}", atRisk, contract.Server!.Name, $"SLA von {contract.CustomerName} ist diese Woche in Gefahr!");
        }
    }

    /// <summary>Kritischer Garagen-Alarm (Sicherung). Nur mit Monitoring.</summary>
    private void RaiseCritical(string key, string source, string text)
    {
        if (_servers.Any(IsMonitored)) Raise(key, true, source, text, critical: true);
    }

    private void Raise(string key, bool condition, string source, string text, bool critical = false)
    {
        if (!condition)
        {
            _activeAlertKeys.Remove(key);
            return;
        }
        if (!_activeAlertKeys.Add(key)) return;

        var alert = new Alert(_nextAlertId++, Clock.Day, source, text, critical);
        _alerts.Add(alert);
        if (_alerts.Count > Tuning.MaxAlerts) _alerts.RemoveAt(0);
        AlertRaised?.Invoke(alert);
    }
}
