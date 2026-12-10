namespace RackRise.Sim.Parts;

public enum FormFactor { MiniItx, MicroAtx, Atx }

/// <summary>Fiktive CPU-Sockel (D-003).</summary>
public enum CpuSocket { K1, K2, K3 }

public enum MemoryGeneration { Ddr3, Ddr4, Ddr5 }

/// <summary>Ein einzelnes Bauteil. Jede Instanz ist ein eigenes Stück Hardware.</summary>
public abstract class Part(string name, decimal priceEuro, int watts, int conditionPercent)
{
    /// <summary>Feste Kennung für Befehle (Mehrspieler Technik 1); 0 = noch nicht vergeben, siehe <see cref="Game.AssignIds"/>.</summary>
    public int Id { get; internal set; }

    public string Name { get; } = name;
    public decimal PriceEuro { get; } = priceEuro;

    /// <summary>Verbrauch unter Last.</summary>
    public int Watts { get; } = watts;

    private double _condition = Math.Clamp(conditionPercent, 0, 100);

    /// <summary>Zustand 0–100 % als ganze Zahl (für Anzeigen und Regeln).</summary>
    public int ConditionPercent
    {
        get => (int)Math.Ceiling(_condition - 1e-9);
        internal set => _condition = Math.Clamp(value, 0, 100);
    }

    /// <summary>Zustand mit Nachkommastellen; Verschleiß zieht hier kleine Beträge ab.</summary>
    public double Condition
    {
        get => _condition;
        internal set => _condition = Math.Clamp(value, 0, 100);
    }

    /// <summary>Kaputt (docs/features/wear/design.md, Regel 3). Kaputte Teile haben Zustand 0.</summary>
    public bool IsBroken { get; internal set; }

    internal void Break()
    {
        IsBroken = true;
        _condition = 0;
    }

    public override string ToString() => Name;
}

public sealed class Chassis(string name, decimal priceEuro, FormFactor maxBoard, int driveBays, bool hotSwap, int watts = 10, int condition = 100)
    : Part(name, priceEuro, watts, condition)
{
    public FormFactor MaxBoard { get; } = maxBoard;
    public int DriveBays { get; } = driveBays;
    public bool HotSwap { get; } = hotSwap;
}

public sealed class Motherboard(string name, decimal priceEuro, FormFactor formFactor, CpuSocket socket, MemoryGeneration memory,
    int cpuSockets, int ramSlots, int onboardNicGbit = 1, int watts = 35, int condition = 100)
    : Part(name, priceEuro, watts, condition)
{
    public FormFactor FormFactor { get; } = formFactor;
    public CpuSocket Socket { get; } = socket;
    public MemoryGeneration Memory { get; } = memory;
    public int CpuSockets { get; } = cpuSockets;
    public int RamSlots { get; } = ramSlots;
    public int OnboardNicGbit { get; } = onboardNicGbit;
}

public sealed class Cpu(string name, decimal priceEuro, CpuSocket socket, int cores, int watts, int condition = 100)
    : Part(name, priceEuro, watts, condition)
{
    public CpuSocket Socket { get; } = socket;
    public int Cores { get; } = cores;
}

public sealed class Ram(string name, decimal priceEuro, MemoryGeneration generation, int sizeGb, int watts = 4, int condition = 100)
    : Part(name, priceEuro, watts, condition)
{
    public MemoryGeneration Generation { get; } = generation;
    public int SizeGb { get; } = sizeGb;
}

public sealed class Drive(string name, decimal priceEuro, int sizeGb, int watts = 8, int condition = 100, bool ssd = false)
    : Part(name, priceEuro, watts, condition)
{
    public int SizeGb { get; } = sizeGb;

    /// <summary>SSD statt Drehplatte: altert halb so schnell.</summary>
    public bool Ssd { get; } = ssd;
}

public sealed class PowerSupply(string name, decimal priceEuro, int capacityWatts, int condition = 100)
    : Part(name, priceEuro, 0, condition)
{
    /// <summary>Was das Netzteil liefern kann (es verbraucht selbst nichts Nennenswertes).</summary>
    public int CapacityWatts { get; } = capacityWatts;
}

public sealed class NetworkCard(string name, decimal priceEuro, int gbit, int watts = 10, int condition = 100)
    : Part(name, priceEuro, watts, condition)
{
    public int Gbit { get; } = gbit;
}
