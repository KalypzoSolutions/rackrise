namespace RackRise.Sim.Parts;

/// <summary>Teile-Generation (docs/features/used-market/design.md, Regel 6).</summary>
public enum PartTier { Alt, Mittel, Neu }

/// <summary>Ein Eintrag im Teilekatalog: Generation und Bauplan für ein neues Stück mit gegebenem Zustand.</summary>
public sealed class CatalogEntry(PartTier tier, Func<int, Part> create)
{
    public PartTier Tier { get; } = tier;
    private readonly Part _sample = create(100);
    public string Name => _sample.Name;
    public decimal BasePriceEuro => _sample.PriceEuro;

    /// <summary>Art des Teils für Anzeigen (Gehäuse, Board …).</summary>
    public string Kind => Catalog.KindOf(_sample);

    public Part Create(int condition) => create(condition);
}

/// <summary>Fiktive Teile (D-003). Werte für den Startserver aus docs/features/server-assembly/design.md, die übrigen aus used-market.</summary>
public static class Catalog
{
    public static Chassis Blechkiste(int c = 100) => new("Blechkiste 2000", 25m, FormFactor.Atx, driveBays: 2, hotSwap: false, condition: c);
    public static Motherboard Bastelbrett(int c = 100) => new("Bastelbrett B4", 40m, FormFactor.Atx, CpuSocket.K1, MemoryGeneration.Ddr3, cpuSockets: 1, ramSlots: 4, condition: c);
    public static Cpu Rechenknecht(int c = 100) => new("Rechenknecht Q4", 30m, CpuSocket.K1, cores: 4, watts: 95, condition: c);
    public static Ram Gedaechtnisstuetze(int c = 100) => new("Gedächtnisstütze 4 GB DDR3", 8m, MemoryGeneration.Ddr3, sizeGb: 4, condition: c);
    public static Drive Drehscheibe(int c = 70) => new("Drehscheibe 500", 15m, sizeGb: 500, condition: c);
    public static PowerSupply VoltOMat(int c = 100) => new("Volt-O-Mat 300", 20m, capacityWatts: 300, condition: c);

    /// <summary>Teile für genau einen Startserver: 4 Kerne, 16 GB, 2 × 500 GB, rund 180 W.</summary>
    public static List<Part> StarterKit() =>
    [
        Blechkiste(), Bastelbrett(), Rechenknecht(),
        Gedaechtnisstuetze(), Gedaechtnisstuetze(), Gedaechtnisstuetze(), Gedaechtnisstuetze(),
        Drehscheibe(), Drehscheibe(), VoltOMat(),
    ];

    /// <summary>Alle Teile, die es im Spiel zu kaufen gibt.</summary>
    public static IReadOnlyList<CatalogEntry> All { get; } =
    [
        // Alt: K1, DDR3
        new(PartTier.Alt, c => Blechkiste(c)),
        new(PartTier.Alt, c => new Chassis("Kellerkasten Mini", 15m, FormFactor.MicroAtx, driveBays: 1, hotSwap: false, condition: c)),
        new(PartTier.Alt, c => Bastelbrett(c)),
        new(PartTier.Alt, c => new Motherboard("Sparbrett µ2", 25m, FormFactor.MicroAtx, CpuSocket.K1, MemoryGeneration.Ddr3, cpuSockets: 1, ramSlots: 2, condition: c)),
        new(PartTier.Alt, c => Rechenknecht(c)),
        new(PartTier.Alt, c => new Cpu("Rechenknecht D2", 15m, CpuSocket.K1, cores: 2, watts: 65, condition: c)),
        new(PartTier.Alt, c => Gedaechtnisstuetze(c)),
        new(PartTier.Alt, c => new Ram("Gedächtnisstütze 8 GB DDR3", 15m, MemoryGeneration.Ddr3, sizeGb: 8, condition: c)),
        new(PartTier.Alt, c => Drehscheibe(c)),
        new(PartTier.Alt, c => new Drive("Drehscheibe 1000", 25m, sizeGb: 1000, condition: c)),
        new(PartTier.Alt, c => new Drive("Flitzplatte 120", 20m, sizeGb: 120, watts: 3, condition: c, ssd: true)),
        new(PartTier.Alt, c => VoltOMat(c)),
        new(PartTier.Alt, c => new PowerSupply("Volt-O-Mat 450", 30m, capacityWatts: 450, condition: c)),
        new(PartTier.Alt, c => new NetworkCard("Netzflitzer 1G", 10m, gbit: 1, condition: c)),

        // Mittel: K2, DDR4
        new(PartTier.Mittel, c => new Chassis("Schnellwechsler HS4", 60m, FormFactor.Atx, driveBays: 4, hotSwap: true, condition: c)),
        new(PartTier.Mittel, c => new Chassis("Blechkiste 3000", 40m, FormFactor.Atx, driveBays: 3, hotSwap: false, condition: c)),
        new(PartTier.Mittel, c => new Motherboard("Werkelbrett W8", 90m, FormFactor.Atx, CpuSocket.K2, MemoryGeneration.Ddr4, cpuSockets: 1, ramSlots: 8, condition: c)),
        new(PartTier.Mittel, c => new Motherboard("Doppelherz DH2", 160m, FormFactor.Atx, CpuSocket.K2, MemoryGeneration.Ddr4, cpuSockets: 2, ramSlots: 8, condition: c)),
        new(PartTier.Mittel, c => new Cpu("Rechenknecht X8", 80m, CpuSocket.K2, cores: 8, watts: 110, condition: c)),
        new(PartTier.Mittel, c => new Cpu("Rechenknecht X12", 140m, CpuSocket.K2, cores: 12, watts: 140, condition: c)),
        new(PartTier.Mittel, c => new Ram("Merkhilfe 8 GB DDR4", 20m, MemoryGeneration.Ddr4, sizeGb: 8, condition: c)),
        new(PartTier.Mittel, c => new Ram("Merkhilfe 16 GB DDR4", 35m, MemoryGeneration.Ddr4, sizeGb: 16, condition: c)),
        new(PartTier.Mittel, c => new Drive("Drehscheibe 2000", 40m, sizeGb: 2000, condition: c)),
        new(PartTier.Mittel, c => new Drive("Flitzplatte 480", 45m, sizeGb: 480, watts: 3, condition: c, ssd: true)),
        new(PartTier.Mittel, c => new Drive("Flitzplatte 1000", 80m, sizeGb: 1000, watts: 4, condition: c, ssd: true)),
        new(PartTier.Mittel, c => new PowerSupply("Volt-O-Mat 600", 45m, capacityWatts: 600, condition: c)),
        new(PartTier.Mittel, c => new PowerSupply("Ampère-Monster 800", 70m, capacityWatts: 800, condition: c)),
        new(PartTier.Mittel, c => new NetworkCard("Netzflitzer 10G", 60m, gbit: 10, condition: c)),

        // Neu: K3, DDR5
        new(PartTier.Neu, c => new Chassis("Schnellwechsler HS8", 120m, FormFactor.Atx, driveBays: 8, hotSwap: true, condition: c)),
        new(PartTier.Neu, c => new Chassis("Turmbau T6", 90m, FormFactor.Atx, driveBays: 6, hotSwap: false, condition: c)),
        new(PartTier.Neu, c => new Motherboard("Profibrett P16", 220m, FormFactor.Atx, CpuSocket.K3, MemoryGeneration.Ddr5, cpuSockets: 1, ramSlots: 8, condition: c)),
        new(PartTier.Neu, c => new Motherboard("Zwillingswerk Z2", 380m, FormFactor.Atx, CpuSocket.K3, MemoryGeneration.Ddr5, cpuSockets: 2, ramSlots: 16, onboardNicGbit: 10, condition: c)),
        new(PartTier.Neu, c => new Cpu("Denkmaschine 16", 220m, CpuSocket.K3, cores: 16, watts: 150, condition: c)),
        new(PartTier.Neu, c => new Cpu("Denkmaschine 32", 450m, CpuSocket.K3, cores: 32, watts: 220, condition: c)),
        new(PartTier.Neu, c => new Ram("Elefantengedächtnis 16 GB DDR5", 45m, MemoryGeneration.Ddr5, sizeGb: 16, condition: c)),
        new(PartTier.Neu, c => new Ram("Elefantengedächtnis 32 GB DDR5", 80m, MemoryGeneration.Ddr5, sizeGb: 32, condition: c)),
        new(PartTier.Neu, c => new Drive("Flitzplatte 2000", 140m, sizeGb: 2000, watts: 5, condition: c, ssd: true)),
        new(PartTier.Neu, c => new Drive("Drehscheibe 8000", 120m, sizeGb: 8000, watts: 9, condition: c)),
        new(PartTier.Neu, c => new Drive("Blitzplatte NV 1000", 110m, sizeGb: 1000, watts: 6, condition: c, ssd: true)),
        new(PartTier.Neu, c => new PowerSupply("Volt-O-Mat 1000", 90m, capacityWatts: 1000, condition: c)),
        new(PartTier.Neu, c => new PowerSupply("Ampère-Monster 1200", 120m, capacityWatts: 1200, condition: c)),
        new(PartTier.Neu, c => new NetworkCard("Netzflitzer 25G", 150m, gbit: 25, condition: c)),
    ];

    /// <summary>Mindest-Ruf, ab dem eine Generation im Markt auftaucht.</summary>
    public static int ReputationFor(PartTier tier) => tier switch
    {
        PartTier.Mittel => Tuning.ReputationTierMittel,
        PartTier.Neu => Tuning.ReputationTierNeu,
        _ => 0,
    };

    public static IReadOnlyList<CatalogEntry> AvailableAt(int reputation) =>
        All.Where(e => ReputationFor(e.Tier) <= reputation).ToList();

    /// <summary>Stufe 1/2/3 der Markt-Generation (Hardware-Katalog Abschnitt 3).</summary>
    public static string StageOf(PartTier tier) => tier switch { PartTier.Alt => "1", PartTier.Mittel => "2", _ => "3" };

    public static decimal MinListPrice(Part part) => part switch
    {
        Cpu => Tuning.MinListCpu,
        Motherboard => Tuning.MinListBoard,
        Ram => Tuning.MinListRam,
        Drive => Tuning.MinListDrive,
        PowerSupply => Tuning.MinListPsu,
        Chassis => Tuning.MinListChassis,
        NetworkCard => Tuning.MinListNic,
        _ => 0m,
    };

    /// <summary>Listenpreis (UVP, D-027): Neuware bei Blechbude, auf dem Datenblatt. Bitbasar und Verkaufen bleiben beim Marktwert.</summary>
    public static decimal ListPrice(CatalogEntry entry) => entry.Create(100) switch
    {
        NetworkDevice n => n.Model.ListPriceEuro,
        var part => Tuning.ListPrice(entry.BasePriceEuro, StageOf(entry.Tier), MinListPrice(part)),
    };

    public static CatalogEntry? Find(string name) => All.Concat(NetworkCatalog.Entries).FirstOrDefault(e => e.Name == name);

    public static string KindOf(Part part) => part switch
    {
        Chassis => "Gehäuse",
        Motherboard => "Mainboard",
        Cpu => "CPU",
        Ram => "RAM",
        Drive => "Platte",
        PowerSupply => "Netzteil",
        NetworkCard => "Netzwerkkarte",
        NetworkDevice { Model.Kind: Servers.DeviceKind.Router } => "Router",
        NetworkDevice => "Switch",
        _ => "Teil",
    };

    /// <summary>Kurze technische Beschreibung für Markt und Werkbank.</summary>
    public static string Describe(Part part) => part switch
    {
        Chassis c => $"{c.MaxBoard}, {c.DriveBays} Schächte{(c.HotSwap ? ", Hot-Swap" : "")}",
        Motherboard b => $"{b.FormFactor}, Sockel {b.Socket} ×{b.CpuSockets}, {b.RamSlots} × {b.Memory}",
        Cpu c => $"Sockel {c.Socket}, {c.Cores} Kerne, {c.Watts} W",
        Ram r => $"{r.SizeGb} GB {r.Generation}",
        Drive d => $"{d.SizeGb} GB",
        PowerSupply p => $"{p.CapacityWatts} W",
        NetworkCard n => $"{n.Gbit} Gbit",
        NetworkDevice n => n.Model.Describe,
        _ => "",
    };
}
