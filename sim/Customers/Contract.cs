using RackRise.Sim.Servers;

namespace RackRise.Sim.Customers;

public enum ContractStatus { WaitingForProvisioning, Active, Cancelled, Ended }

/// <summary>Ein angenommener Kundenauftrag.</summary>
public sealed class Contract(string customerName, Product product, double acceptedAtDay, int durationWeeks = Tuning.DefaultContractWeeks)
{
    /// <summary>Feste Kennung für Befehle.</summary>
    public int Id { get; internal set; }

    public string CustomerName { get; } = customerName;
    public Product Product { get; } = product;
    public double AcceptedAtDay { get; } = acceptedAtDay;

    /// <summary>Laufzeit in Spielwochen ab Bereitstellung (Regel 11).</summary>
    public int DurationWeeks { get; } = durationWeeks;

    public ContractStatus Status { get; internal set; } = ContractStatus.WaitingForProvisioning;

    /// <summary>Server des Kunden; beim Firmen-Cluster drei (docs/features/customers/design.md, Regel 10).</summary>
    public List<Server> Servers { get; } = [];

    /// <summary>Erster (bei normalen Kunden einziger) Server.</summary>
    public Server? Server => Servers.Count > 0 ? Servers[0] : null;
    public string? CancelReason { get; internal set; }

    /// <summary>Preis pro Woche. Bei dedizierten Servern erst bei der Bereitstellung fest.</summary>
    public decimal WeeklyPriceEuro { get; internal set; } = product.WeeklyPriceEuro;

    /// <summary>Beginn der laufenden Laufzeit (Spieltage); null = noch nicht bereitgestellt.</summary>
    public double? TermStartDay { get; internal set; }

    public double? TermEndDay => TermStartDay + DurationWeeks * Tuning.DaysPerWeek;

    /// <summary>Wie oft der Kunde schon verlängert hat.</summary>
    public int Renewals { get; internal set; }

    /// <summary>Verstöße gegen das SLA in Folge.</summary>
    public int SlaMissesInARow { get; internal set; }

    /// <summary>Irgendein SLA-Verstoß in der laufenden Laufzeit (für die Verlängerung).</summary>
    public bool SlaMissedThisTerm { get; internal set; }

    // Messung für die laufende Woche
    internal double ActiveSecondsThisWeek;
    internal double UpSecondsThisWeek;
    /// <summary>Aktive Zeit seit Mitternacht (Tagesabrechnung, Regel 5).</summary>
    internal double ActiveSecondsToday;

    /// <summary>„Nicht verlängern“: endet zum Laufzeitende ohne Ruf-Verlust (Regel 17).</summary>
    public bool NoRenewal { get; internal set; }

    /// <summary>Umzug läuft bis zu diesem Zeitpunkt (Spieltage); so lange ist der Dienst weg (Regel 16).</summary>
    public double? MigrationEndsAt { get; internal set; }

    /// <summary>Echtzeit-Sekunden seit dem letzten Mal, als der Dienst lief.</summary>
    internal double OfflineSeconds;
    /// <summary>Kunde verlangt ein eigenes VLAN (Netzwerk-Verwaltung Regel 5, +20 %).</summary>
    public bool OwnNetwork { get; init; }

    /// <summary>Echtzeit-Sekunden, die der laufende Dienst schon von außen nicht erreichbar ist (Portfreigabe/VLAN fehlt).</summary>
    public double UnreachableSeconds { get; internal set; }

    /// <summary>Für den laufenden Ausfall wurde schon eine Beschwerde geschickt.</summary>
    public bool ComplaintSent { get; internal set; }

    /// <summary>Dienst läuft so, wie der Kunde ihn braucht.</summary>
    public bool IsServed =>
        Servers.Count > 0 && Servers.All(s => s.IsUp && Product.RequiredServices.All(s.IsServiceRunning));
}

/// <summary>Eine Anfrage im Postfach, noch nicht angenommen.</summary>
/// <param name="ExpiresAtDay">Verfällt zu diesem Zeitpunkt (Spieltage); null = verfällt nie (Lena).</param>
public sealed record Inquiry(
    string CustomerName,
    Product Product,
    string Message,
    int DurationWeeks = Tuning.DefaultContractWeeks,
    double? ExpiresAtDay = null,
    bool OwnNetwork = false)
{
    /// <summary>Feste Kennung für Befehle.</summary>
    public int Id { get; internal set; }

    /// <summary>Preis pro Woche als Text, mit Aufschlag für das eigene Netz.</summary>
    public string PriceText => OwnNetwork ? $"{Product.PriceText} + 20 % für das eigene Netz" : Product.PriceText;
}

/// <summary>Eine Mail im Postfach, die keine Anfrage ist (Beschwerde, Dank, Kündigung).</summary>
public sealed record Mail(string From, string Subject, string Body, int Day);
