namespace RackRise.Sim.Customers;

/// <summary>Ein Angebot an Kunden (docs/features/customers/design.md, Regeln 2 und 10).</summary>
public sealed record Product(
    string Name,
    double Cores,
    int RamGb,
    int StorageGb,
    IReadOnlyList<string> RequiredServices,
    decimal WeeklyPriceEuro,
    double SlaPercent,
    int MinReputation = 0,
    bool Dedicated = false,
    int ServerCount = 1,
    int? FixedWeeks = null)
{
    public static Product MiniVps { get; } = new("Mini-VPS", 1, 2, 20, [], 12m, 95);
    public static Product Webhosting { get; } = new("Webhosting", 0.5, 1, 10, ["nginx", "mariadb"], 8m, 95);
    public static Product GameServer { get; } = new("Game-Server", 2, 6, 20, ["minecraft-server"], 30m, 97);
    public static Product CompanyVps { get; } = new("Firmen-VPS", 2, 8, 100, [], 40m, 99, Tuning.ReputationSmallBusiness);

    /// <summary>Ganzer Server. Preis hängt von den Kernen ab, siehe <see cref="DedicatedPrice"/>.</summary>
    public static Product DedicatedServer { get; } = new("Dedizierter Server", 0, 0, 0, [], Tuning.DedicatedBaseEuro, 98, Tuning.ReputationSmallBusiness, Dedicated: true);

    /// <summary>Großkunde: 3 dedizierte Server, fester Preis, 12 Wochen (Regel 10).</summary>
    public static Product CompanyCluster { get; } = new("Firmen-Cluster", 0, 0, 0, [], Tuning.ClusterEuroPerWeek, Tuning.ClusterSlaPercent,
        Tuning.ReputationBigCustomers, Dedicated: true, ServerCount: Tuning.ClusterServers, FixedWeeks: Tuning.ClusterWeeks);

    public static IReadOnlyList<Product> All { get; } = [MiniVps, Webhosting, GameServer, CompanyVps, DedicatedServer, CompanyCluster];

    /// <summary>Produkte, die bei diesem Ruf angefragt werden.</summary>
    public static IReadOnlyList<Product> AvailableAt(int reputation) => All.Where(p => p.MinReputation <= reputation).ToList();

    public static decimal DedicatedPrice(int cores) => Tuning.DedicatedBaseEuro + Tuning.DedicatedEuroPerCore * cores;

    /// <summary>Preis als Text für Mails und Postfach.</summary>
    public string PriceText => ServerCount > 1
        ? $"{WeeklyPriceEuro:0} € pro Woche für alle {ServerCount} Server"
        : Dedicated
        ? $"{Tuning.DedicatedBaseEuro:0} € + {Tuning.DedicatedEuroPerCore:0} € je Kern pro Woche"
        : $"{WeeklyPriceEuro:0.##} € pro Woche";

    /// <summary>Bedarf als Text für Mails und Postfach.</summary>
    public string NeedsText => ServerCount > 1
        ? $"{ServerCount} ganze Server für sich allein (Cluster)"
        : Dedicated
        ? "einen ganzen Server für sich allein"
        : $"{Cores:0.#} Kern(e), {RamGb} GB RAM, {StorageGb} GB Speicher" +
          (RequiredServices.Count > 0 ? $", Dienste: {string.Join(", ", RequiredServices)}" : "");

    /// <summary>Ports, die am Router freigegeben sein müssen (Netzwerk-Verwaltung Regel 4). [ANNAHME] VPS und dedizierte: SSH, Cluster: HTTPS.</summary>
    public IReadOnlyList<int> ServicePorts => Name switch
    {
        "Webhosting" => [80, 443],
        "Game-Server" => [25565],
        "Firmen-Cluster" => [443],
        _ => [22],
    };

    /// <summary>„Eigenes Netz“ (VLAN) können nur Firmenkunden verlangen (Regel 5).</summary>
    public bool Business => MinReputation >= Tuning.ReputationSmallBusiness;

    public static Product ByName(string name) =>
        All.FirstOrDefault(p => p.Name == name) ?? throw new InvalidDataException($"Unbekanntes Produkt im Spielstand: {name}");
}
