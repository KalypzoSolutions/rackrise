namespace RackRise.Sim.Parts;

/// <summary>Fiktive Teile (D-003). Werte für den Startserver aus docs/features/server-assembly/design.md.</summary>
public static class Catalog
{
    public static Chassis Blechkiste() => new("Blechkiste 2000", 25m, FormFactor.Atx, driveBays: 2, hotSwap: false);
    public static Motherboard Bastelbrett() => new("Bastelbrett B4", 40m, FormFactor.Atx, CpuSocket.K1, MemoryGeneration.Ddr3, cpuSockets: 1, ramSlots: 4);
    public static Cpu Rechenknecht() => new("Rechenknecht Q4", 30m, CpuSocket.K1, cores: 4, watts: 95);
    public static Ram Gedaechtnisstuetze() => new("Gedächtnisstütze 4 GB DDR3", 8m, MemoryGeneration.Ddr3, sizeGb: 4);
    public static Drive Drehscheibe() => new("Drehscheibe 500", 15m, sizeGb: 500, condition: 70);
    public static PowerSupply VoltOMat() => new("Volt-O-Mat 300", 20m, capacityWatts: 300);

    /// <summary>Teile für genau einen Startserver: 4 Kerne, 16 GB, 2 × 500 GB, rund 180 W.</summary>
    public static List<Part> StarterKit() =>
    [
        Blechkiste(), Bastelbrett(), Rechenknecht(),
        Gedaechtnisstuetze(), Gedaechtnisstuetze(), Gedaechtnisstuetze(), Gedaechtnisstuetze(),
        Drehscheibe(), Drehscheibe(), VoltOMat(),
    ];
}
