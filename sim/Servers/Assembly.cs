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
public enum ServerLocation { Rack, Workbench, Carried, Floor, Storage }

/// <summary>Freier Aufstellort in Garagen-Koordinaten (Meter, Y oben) und Drehung um die senkrechte Achse in Grad.</summary>
public sealed record Placement(double X, double Y, double Z, double YawDegrees);

/// <summary>Ein Platz, in dem ein Kabel steckt: Gerät (Id, 0 = Wandsteckdosen der Garage) und Platznummer (Zusammenbau Regel 13, D-019).</summary>
public sealed record PortRef(int DeviceId, int Port);

/// <summary>Stützpunkt eines verlegten Kabels in Garagen-Koordinaten (Meter, Y oben). Nur Optik, ohne Einfluss auf die Funktion.</summary>
public sealed record CablePoint(double X, double Y, double Z);

/// <summary>Tragbare Netz- und Stromgeräte in der Garage (D-018).</summary>
public enum DeviceKind { PowerStrip, Router, Switch }

/// <summary>Tragfähigkeit beim Stapeln (Zusammenbau Regel 15): auf ein Gerät passt nur Gleiches oder Leichteres.</summary>
public enum WeightClass { Light, Medium, Heavy }

/// <summary>Was man stapeln kann: Server, Router, Switches und Leisten (Zusammenbau Regel 15, D-029).</summary>
public interface IStackable
{
    /// <summary>Kennung im Spielstand: „server:&lt;name&gt;“ oder „device:&lt;id&gt;“.</summary>
    string StackKey { get; }
    string Name { get; }
    double Width { get; }
    double Height { get; }
    double Depth { get; }
    WeightClass Weight { get; }
    Placement? Position { get; }

    /// <summary>Worauf es steht (null = Boden, Tisch, Regal).</summary>
    IStackable? StackedOn { get; }
}

/// <summary>Steckdosenleiste, Router oder Switch. Position null = Standardplatz des Clients; Carried = in den Armen.</summary>
public sealed class GarageDevice(int id, DeviceKind kind, NetworkDevice? hardware = null) : IStackable
{
    public int Id { get; } = id;
    public DeviceKind Kind { get; } = kind;
    public Placement? Position { get; internal set; }
    public bool Carried { get; internal set; }

    /// <summary>Spieler, der es trägt (nur wenn <see cref="Carried"/>).</summary>
    public int CarriedBy { get; internal set; }

    /// <summary>Router/Switch: Modell und Zustand (Hardware-Katalog Abschnitt 10). Leiste: null.</summary>
    public NetworkDevice? Hardware { get; internal set; } = hardware ?? kind switch
    {
        DeviceKind.Router => new NetworkDevice(NetworkCatalog.Kistchen4),
        DeviceKind.Switch => new NetworkDevice(NetworkCatalog.Weiche8),
        _ => null,
    };

    public NetworkDeviceModel? Model => Hardware?.Model;

    /// <summary>Wo das eigene Kabel steckt: Leiste an der Wand oder in einer anderen Leiste, Switch am Router oder Switch, Router an der Internet-Dose.</summary>
    public PortRef? Uplink { get; internal set; }
    public IReadOnlyList<CablePoint> UplinkRoute { get; internal set; } = [];

    /// <summary>Leiste hat Strom bzw. Router/Switch hat Verbindung ins Internet (über die Kette der Uplinks), läuft und ist heil.</summary>
    public bool Live { get; internal set; }

    /// <summary>Funkloch hat sich aufgehängt: bis zum Neustart kein Netz dahinter (Abschnitt 10 Regel 3).</summary>
    public bool Hung { get; internal set; }

    /// <summary>Einzeln ausgefallene Ports (rote Port-LED, Regel 5).</summary>
    public HashSet<int> DeadPorts { get; } = [];

    public bool IsBroken => Hardware?.IsBroken == true;

    /// <summary>Gerät arbeitet: nicht kaputt, nicht aufgehängt (getragen läuft es weiter, die Kabel gehen mit).</summary>
    public bool Working => !IsBroken && !Hung && !Unpowered;

    /// <summary>Stromkreis „Schreibtisch &amp; Netzwerk“ ist aus (Router und Switches, power-heat Regel 8).</summary>
    public bool Unpowered { get; internal set; }

    public int Ports => Kind == DeviceKind.PowerStrip ? Tuning.PowerStripSockets : Model!.Ports;

    public string Name => Hardware?.Name ?? "Steckdosenleiste";

    /// <summary>Kurzname für Konsole und Wachhund (router1, switch2, strip1).</summary>
    public string HostName { get; internal set; } = "";

    public string StackKey => $"device:{Id}";
    public double Width => Model?.Width ?? Tuning.PowerStripWidth;
    public double Height => Model?.Height ?? Tuning.PowerStripHeight;
    public double Depth => Model?.Depth ?? Tuning.PowerStripDepth;
    public WeightClass Weight => Model?.Form == DeviceForm.Rack19 ? WeightClass.Medium : WeightClass.Light;
    public IStackable? StackedOn { get; internal set; }

    // ---------- Verwaltung (docs/features/network-admin/design.md Regeln 2–5, D-030) ----------

    /// <summary>Hat eine Weboberfläche und eine Konsole: jeder Router, Switches nur gemanagt.</summary>
    public bool Manageable => Kind == DeviceKind.Router || Model?.Managed == true;

    /// <summary>Seriennummer vom Typenschild (Knotenpunkt: auch das Standard-Passwort).</summary>
    public string Serial => $"{Model?.Maker[..2].ToUpperInvariant() ?? "XX"}{(Id * 7919 + 4711) % 100000:D5}";

    /// <summary>Eigenes Passwort; null = noch das Standard-Passwort vom Aufkleber.</summary>
    public string? Password { get; internal set; }

    /// <summary>Router: offene Ports (Portfreigabe bzw. Firewall „allow“).</summary>
    public List<PortForward> Forwards { get; } = [];

    /// <summary>Router: ausdrücklich gesperrt (Firewall „deny“); Funkloch-UPnP gibt die nicht wieder frei.</summary>
    public HashSet<PortForward> Denied { get; } = [];

    /// <summary>Gemanagter Switch: VLANs (1 = Standard/Verwaltung) und Zuordnung Port → VLAN.</summary>
    public SortedDictionary<int, string> Vlans { get; } = new() { [1] = "Standard" };
    public Dictionary<int, int> PortVlans { get; } = [];

    /// <summary>Per <c>port n down</c> abgeschaltete Ports.</summary>
    public HashSet<int> DisabledPorts { get; } = [];

    public int VlanOf(int port) => PortVlans.GetValueOrDefault(port, 1);

    /// <summary>Port leitet nichts weiter: tot oder abgeschaltet.</summary>
    public bool PortOff(int port) => DeadPorts.Contains(port) || DisabledPorts.Contains(port);

    /// <summary>Reset-Knopf hinten (10 s): Werkszustand, Standard-Passwort.</summary>
    internal void ResetConfig()
    {
        Password = null;
        Forwards.Clear();
        Denied.Clear();
        Vlans.Clear();
        Vlans[1] = "Standard";
        PortVlans.Clear();
        DisabledPorts.Clear();
    }
}

/// <summary>Offener Port am Router: Port <paramref name="Port"/> geht an Server <paramref name="Server"/>.</summary>
public sealed record PortForward(int Port, string Server);
