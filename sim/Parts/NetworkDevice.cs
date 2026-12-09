using RackRise.Sim.Servers;

namespace RackRise.Sim.Parts;

/// <summary>Bauform eines Netzwerkgeräts (Hardware-Katalog Abschnitt 10 Regel 2).</summary>
public enum DeviceForm { Desktop, Rack19 }

/// <summary>Lautstärke (Hardware-Katalog „Netzwerkgeräte“). Ab <see cref="Loud"/> zählt ein Gerät zum Lärm-Pegel.</summary>
public enum Loudness { Silent, Quiet, Loud, VeryLoud }

/// <summary>
/// Ein Router- oder Switch-Modell aus dem Katalog (docs/features/hardware-catalog/design.md, Katalog „Netzwerkgeräte“, D-029).
/// Maße B × H × T in Metern wie das 3D-Modell (MODELLE.md 33), fürs Stapeln.
/// </summary>
public sealed record NetworkDeviceModel(
    string Stage, string Maker, string Model, DeviceKind Kind, DeviceForm Form, int Ports, string PortText,
    int Watts, Loudness Loudness, bool Managed, decimal BasePriceEuro, double HangsPerWeek, bool RedundantPsu,
    string ModelFile, double Width, double Height, double Depth)
{
    public string Name => $"{Maker} {Model}";

    public bool Enterprise => Stage.StartsWith('E');

    /// <summary>Stufe 1/2/3 entspricht der Markt-Generation Alt/Mittel/Neu; E1/E2 laufen im Markt als „Neu“.</summary>
    public PartTier Tier => Stage switch { "1" => PartTier.Alt, "2" => PartTier.Mittel, _ => PartTier.Neu };

    public bool IsLoud => Loudness >= Loudness.Loud;

    /// <summary>Listenpreis (UVP, Abschnitt 7 Regel 5): Marktwert × Listenfaktor der Stufe, auf 5 € gerundet.</summary>
    public decimal ListPriceEuro => Math.Max(5m, decimal.Round(BasePriceEuro * Tuning.ListFactor(Stage) / 5m, 0, MidpointRounding.AwayFromZero) * 5m);

    public string Describe => $"{(Kind == DeviceKind.Router ? "Router" : "Switch")}, {PortText}, {(Form == DeviceForm.Rack19 ? "19″ 1 HE" : "Desktop")}, {Watts} W" +
                              (Managed ? ", gemanagt" : "") + (RedundantPsu ? ", redundante Netzteile" : "") +
                              (HangsPerWeek > 0 ? ", hängt sich auf" : "");
}

/// <summary>Router oder Switch als Stück Hardware: altert, kann kaputtgehen (Abschnitt 10 Regel 5). Steht als <see cref="GarageDevice"/> in der Garage.</summary>
public sealed class NetworkDevice(NetworkDeviceModel model, int condition = 100)
    : Part(model.Name, model.BasePriceEuro, model.Watts, condition)
{
    public NetworkDeviceModel Model { get; } = model;
}

/// <summary>Alle Netzwerkgeräte. Alle Werte [ANNAHME] aus dem Katalog.</summary>
public static class NetworkCatalog
{
    private const double W19 = 0.44, H19 = 0.044, D19 = 0.30;

    public static readonly NetworkDeviceModel Kistchen4 = new("1", "Funkloch", "Kistchen 4", DeviceKind.Router, DeviceForm.Desktop, 4, "4 × 1G", 8, Loudness.Silent, false, 15m, 1, false, "props/router_kistchen4.glb", 0.25, 0.05, 0.15);
    public static readonly NetworkDeviceModel Weiche8 = new("1", "Weichensteller", "Weiche 8", DeviceKind.Switch, DeviceForm.Desktop, 8, "8 × 1G", 6, Loudness.Silent, false, 15m, 0, false, "props/switch_weiche8.glb", 0.30, 0.045, 0.18);

    public static IReadOnlyList<NetworkDeviceModel> Models { get; } =
    [
        Kistchen4,
        new("1", "Funkloch", "Kistchen 4 Plus", DeviceKind.Router, DeviceForm.Desktop, 4, "4 × 1G", 12, Loudness.Silent, false, 25m, 1, false, "props/router_kistchen4plus.glb", 0.28, 0.05, 0.17),
        new("2", "Funkloch", "Turm 8", DeviceKind.Router, DeviceForm.Desktop, 8, "8 × 1G", 15, Loudness.Silent, false, 60m, 0.5, false, "props/router_turm8.glb", 0.22, 0.06, 0.18),
        new("3", "Knotenpunkt", "Kantenrouter K1", DeviceKind.Router, DeviceForm.Rack19, 10, "8 × 1G + 2 × 10G", 40, Loudness.Quiet, false, 250m, 0, false, "rack/router_k1.glb", W19, H19, D19),
        new("E1", "Knotenpunkt", "Kantenrouter K2", DeviceKind.Router, DeviceForm.Rack19, 8, "8 × 10G", 80, Loudness.Loud, false, 600m, 0, true, "rack/router_k2.glb", W19, H19, D19),
        new("1", "Weichensteller", "Weiche 5", DeviceKind.Switch, DeviceForm.Desktop, 5, "5 × 1G", 4, Loudness.Silent, false, 10m, 0, false, "props/switch_weiche5.glb", 0.20, 0.04, 0.12),
        Weiche8,
        new("2", "Weichensteller", "Weiche 16", DeviceKind.Switch, DeviceForm.Desktop, 16, "16 × 1G", 12, Loudness.Silent, false, 40m, 0, false, "props/switch_weiche16.glb", 0.33, 0.045, 0.20),
        new("2", "Weichensteller", "Stellwerk 24", DeviceKind.Switch, DeviceForm.Rack19, 24, "24 × 1G", 25, Loudness.Quiet, true, 90m, 0, false, "rack/switch_stellwerk24.glb", W19, H19, D19),
        new("3", "Weichensteller", "Stellwerk 48", DeviceKind.Switch, DeviceForm.Rack19, 52, "48 × 1G + 4 × 10G", 45, Loudness.Loud, true, 180m, 0, false, "rack/switch_stellwerk48.glb", W19, H19, D19),
        new("E1", "Knotenpunkt", "Kernweiche 48X", DeviceKind.Switch, DeviceForm.Rack19, 48, "48 × 10G", 120, Loudness.VeryLoud, true, 900m, 0, true, "rack/switch_kernweiche48x.glb", W19, H19, D19),
        new("E2", "Knotenpunkt", "Kernweiche 32Q", DeviceKind.Switch, DeviceForm.Rack19, 32, "32 × 25G", 250, Loudness.VeryLoud, true, 2500m, 0, true, "rack/switch_kernweiche32q.glb", W19, H19, D19),
    ];

    /// <summary>Katalog-Einträge für Markt und Blechbude.</summary>
    public static IReadOnlyList<CatalogEntry> Entries { get; } = Models.Select(m => new CatalogEntry(m.Tier, c => new NetworkDevice(m, c))).ToList();

    public static NetworkDeviceModel? Find(string name) => Models.FirstOrDefault(m => m.Name == name);
}
