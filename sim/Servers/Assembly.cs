using RackRise.Sim.Parts;

namespace RackRise.Sim.Servers;

/// <summary>
/// Schrauben, Hebel und Kabel je Teil (docs/features/server-assembly/design.md, Regeln 9–11, D-015).
/// Jeder Schritt hat eine feste Kennung. „Erledigt“ heißt: festgeschraubt, eingesteckt, geschlossen, aufgetragen.
/// </summary>
public static class Assembly
{
    // Gehäuse
    public const string Panel = "panel";
    public const string PanelScrew = "panel_screw_";

    // Mainboard
    public const string IoShield = "io_shield";
    public const string Screw = "screw_";
    public const string Frontpanel = "cable_frontpanel";

    // CPU
    public const string Lever = "lever";
    public const string Paste = "paste";
    public const string Cooler = "cooler";
    public const string CoolerScrew = "cooler_screw_";
    public const string CpuFan = "cable_cpu_fan";

    // Platte
    public const string SataData = "cable_sata_data";
    public const string SataPower = "cable_sata_power";

    // Netzteil
    public const string Atx24 = "cable_atx24";
    public const string Cpu8 = "cable_cpu8";

    public const int PanelScrews = 2;
    public const int CoolerScrews = 4;
    public const int DriveScrews = 4;
    public const int PsuScrews = 4;
    public const int NicScrews = 1;

    /// <summary>Board-Schrauben je Formfaktor (4–6).</summary>
    public static int BoardScrews(FormFactor formFactor) => formFactor switch
    {
        FormFactor.MiniItx => 4,
        FormFactor.MicroAtx => 5,
        _ => 6,
    };

    /// <summary>Alle Schritte, die ein Teil in diesem Gehäuse braucht, in Einbau-Reihenfolge.</summary>
    public static IReadOnlyList<string> StepsFor(Part part, Chassis? chassis) => part switch
    {
        Chassis => [Panel, .. Numbered(PanelScrew, PanelScrews)],
        Motherboard b => [IoShield, .. Numbered(Screw, BoardScrews(b.FormFactor)), Frontpanel],
        Cpu => [Lever, Paste, Cooler, .. Numbered(CoolerScrew, CoolerScrews), CpuFan],
        Drive when chassis?.HotSwap == true => [], // werkzeuglos im Schlitten, Backplane statt Kabel
        Drive => [.. Numbered(Screw, DriveScrews), SataData, SataPower],
        PowerSupply => [.. Numbered(Screw, PsuScrews), Atx24, Cpu8],
        NetworkCard => [.. Numbered(Screw, NicScrews)],
        _ => [],
    };

    private static IEnumerable<string> Numbered(string prefix, int count) => Enumerable.Range(1, count).Select(i => prefix + i);

    public static bool IsScrew(string step) => step.StartsWith(Screw, StringComparison.Ordinal) ||
                                               step.StartsWith(PanelScrew, StringComparison.Ordinal) ||
                                               step.StartsWith(CoolerScrew, StringComparison.Ordinal);

    public static bool IsCable(string step) => step.StartsWith("cable_", StringComparison.Ordinal);

    /// <summary>Anzeigename eines Schritts für Hinweise und Sichtprüfung.</summary>
    public static string Describe(string step) => step switch
    {
        Panel => "Seitenteil",
        IoShield => "I/O-Blende",
        Frontpanel => "Frontpanel-Kabel (Einschaltknopf)",
        Lever => "Sockelhebel",
        Paste => "Wärmeleitpaste",
        Cooler => "CPU-Kühler",
        CpuFan => "Lüfterkabel an CPU_FAN",
        SataData => "SATA-Datenkabel",
        SataPower => "SATA-Stromkabel",
        Atx24 => "24-Pin-Stecker",
        Cpu8 => "8-Pin-CPU-Strom",
        _ when step.StartsWith(PanelScrew, StringComparison.Ordinal) => "Rändelschraube " + step[PanelScrew.Length..],
        _ when step.StartsWith(CoolerScrew, StringComparison.Ordinal) => "Kühlerschraube " + step[CoolerScrew.Length..],
        _ when step.StartsWith(Screw, StringComparison.Ordinal) => "Schraube " + step[Screw.Length..],
        _ => step,
    };
}

/// <summary>Ein offener Schritt an einem Teil (für die Sichtprüfung, Taste F).</summary>
public sealed record AssemblyIssue(Part Part, string Step)
{
    public override string ToString() => $"{Part.Name}: {Assembly.Describe(Step)}";
}

/// <summary>Wo ein Server gerade ist (Regel 12). Floor = frei im Raum abgestellt (D-018), Ort siehe <see cref="Placement"/>.</summary>
public enum ServerLocation { Rack, Workbench, Carried, Floor }

/// <summary>Freier Aufstellort in Garagen-Koordinaten (Meter, Y oben) und Drehung um die senkrechte Achse in Grad.</summary>
public sealed record Placement(double X, double Y, double Z, double YawDegrees);

/// <summary>Ein Platz, in dem ein Kabel steckt: Gerät (Id, 0 = Wandsteckdosen der Garage) und Platznummer (Zusammenbau Regel 13, D-019).</summary>
public sealed record PortRef(int DeviceId, int Port);

/// <summary>Stützpunkt eines verlegten Kabels in Garagen-Koordinaten (Meter, Y oben). Nur Optik, ohne Einfluss auf die Funktion.</summary>
public sealed record CablePoint(double X, double Y, double Z);

/// <summary>Tragbare Netz- und Stromgeräte in der Garage (D-018).</summary>
public enum DeviceKind { PowerStrip, Router, Switch }

/// <summary>Steckdosenleiste, Router oder Switch. Position null = Standardplatz des Clients; Carried = in den Armen.</summary>
public sealed class GarageDevice(int id, DeviceKind kind)
{
    public int Id { get; } = id;
    public DeviceKind Kind { get; } = kind;
    public Placement? Position { get; internal set; }
    public bool Carried { get; internal set; }

    /// <summary>Wo das eigene Kabel steckt: Leiste an der Wand oder in einer anderen Leiste, Switch am Router oder Switch. Router: immer null (hängt am Internet).</summary>
    public PortRef? Uplink { get; internal set; }
    public IReadOnlyList<CablePoint> UplinkRoute { get; internal set; } = [];

    /// <summary>Leiste hat Strom bzw. Switch hat Verbindung zum Router (über die Kette der Uplinks).</summary>
    public bool Live { get; internal set; }

    public string Name => Kind switch
    {
        DeviceKind.PowerStrip => "Steckdosenleiste",
        DeviceKind.Router => "Router",
        _ => "Switch",
    };
}
