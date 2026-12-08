namespace RackRise.Sim.Customers;

/// <summary>Ein Angebot an Kunden (docs/features/customers/design.md, Regel 2).</summary>
public sealed record Product(
    string Name,
    double Cores,
    int RamGb,
    int StorageGb,
    IReadOnlyList<string> RequiredServices,
    decimal WeeklyPriceEuro,
    double SlaPercent)
{
    public static Product MiniVps { get; } = new("Mini-VPS", 1, 2, 20, [], 12m, 95);
    public static Product Webhosting { get; } = new("Webhosting", 0.5, 1, 10, ["nginx", "mariadb"], 8m, 95);
    public static Product GameServer { get; } = new("Game-Server", 2, 6, 20, ["minecraft-server"], 30m, 97);

    public static IReadOnlyList<Product> All { get; } = [MiniVps, Webhosting, GameServer];

    public static Product ByName(string name) =>
        All.FirstOrDefault(p => p.Name == name) ?? throw new InvalidDataException($"Unbekanntes Produkt im Spielstand: {name}");
}
