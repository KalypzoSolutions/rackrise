using RackRise.Sim.Servers;

namespace RackRise.Sim.Customers;

public enum ContractStatus { WaitingForProvisioning, Active, Cancelled }

/// <summary>Ein angenommener Kundenauftrag.</summary>
public sealed class Contract(string customerName, Product product, double acceptedAtDay)
{
    public string CustomerName { get; } = customerName;
    public Product Product { get; } = product;
    public double AcceptedAtDay { get; } = acceptedAtDay;
    public ContractStatus Status { get; internal set; } = ContractStatus.WaitingForProvisioning;
    public Server? Server { get; internal set; }
    public string? CancelReason { get; internal set; }

    /// <summary>Verstöße gegen das SLA in Folge.</summary>
    public int SlaMissesInARow { get; internal set; }

    // Messung für die laufende Woche
    internal double ActiveSecondsThisWeek;
    internal double UpSecondsThisWeek;

    /// <summary>Dienst läuft so, wie der Kunde ihn braucht.</summary>
    public bool IsServed =>
        Server is { IsUp: true } s && Product.RequiredServices.All(s.IsServiceRunning);
}

/// <summary>Eine Anfrage im Postfach, noch nicht angenommen.</summary>
public sealed record Inquiry(string CustomerName, Product Product, string Message);
