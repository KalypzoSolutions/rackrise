using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Lagerregal (Server-Bau Regel 16): ganze Server einlagern, Teile in Kisten; Ausbauen mit einem Klick (Regel 17);
/// Versandhandel Packpferd (Gebrauchtmarkt Regel 14).
/// </summary>
public sealed partial class Game
{
    // ---------- Lagerregal ----------

    /// <summary>Eingelagerte Server (aus, ohne Kabel). Ihr Platz steht in <see cref="Server.RackSlot"/>.</summary>
    public IEnumerable<Server> StoredServers => _servers.Where(s => s.Location == ServerLocation.Storage);

    public int? FreeStorageSlot() =>
        Enumerable.Range(0, Tuning.StorageServerSlots).Cast<int?>().FirstOrDefault(i => StoredServers.All(s => s.RackSlot != i));

    /// <summary>Getragenen Server ins Lagerregal stellen.</summary>
    public ActionResult StoreServer(Server server)
    {
        if (server.Location != ServerLocation.Carried) return ActionResult.Fail("Den Server trägst du gerade nicht.");
        if (ContractsOn(server).Any()) return ActionResult.Fail($"Auf {server.Name} laufen noch Kunden. Erst umziehen oder kündigen, dann einlagern.");
        if (FreeStorageSlot() is not { } slot) return ActionResult.Fail($"Das Lagerregal ist voll ({Tuning.StorageServerSlots} Server). Erst einen rausholen oder ausschlachten.");
        server.Location = ServerLocation.Storage;
        server.RackSlot = slot;
        return ActionResult.Success;
    }

    /// <summary>Lagerkiste, in der ein Teil liegt (für die Kisten im Lagerregal).</summary>
    public static string BinOf(Part part) => Catalog.KindOf(part);

    // ---------- Ausbauen mit einem Klick ----------

    /// <summary>Was vor <paramref name="part"/> raus muss, in Reihenfolge, das Teil zuletzt (Board: CPU, RAM, NIC; Gehäuse: alles).</summary>
    public static IReadOnlyList<Part> StripOrder(Server server, Part part)
    {
        if (!server.Parts.Contains(part)) return [];
        IEnumerable<Part> BoardChain() => server.Board is { } b ? server.Cpus.Cast<Part>().Concat(server.RamModules).Concat(server.Nic is { } n ? [n] : []).Append(b) : [];
        return part switch
        {
            Chassis => server.Drives.Cast<Part>().Concat(server.Psu is { } p ? [p] : []).Concat(BoardChain()).Append(part).ToList(),
            Motherboard => BoardChain().ToList(),
            _ => [part],
        };
    }

    private bool NeedsPanelOff(Server server, IEnumerable<Part> parts) =>
        server.SidePanelOn && parts.Any(p => p is Chassis || !(p is Drive && server.Chassis?.HotSwap == true));

    /// <summary>Wie lange „Ausbauen“ dauert: jeder gesteckte Stecker, jede Schraube, jedes Teil.</summary>
    public double StripSeconds(Server server, Part part)
    {
        var order = StripOrder(server, part);
        var steps = order.SelectMany(p => server.DoneSteps(p)).ToList();
        if (NeedsPanelOff(server, order) && !order.Contains(server.Chassis!)) steps.AddRange(server.DoneSteps(server.Chassis!));
        return steps.Sum(s => Assembly.IsScrew(s) ? ScrewSeconds : Assembly.IsCable(s) ? CableSeconds : InstallSeconds * 0.5) + order.Count * InstallSeconds;
    }

    /// <summary>
    /// Teil samt allem, was davor raus muss, ausbauen: Seitenteil ab, Stecker ab, Schrauben raus, ins Lager.
    /// Prüft vorher, ob alles hier erlaubt ist (Regel 14), und ändert dann nichts, wenn nicht.
    /// </summary>
    public ActionResult StripPart(Server server, Part part)
    {
        var order = StripOrder(server, part);
        if (order.Count == 0) return ActionResult.Fail("Das Teil ist nicht in diesem Server.");
        if (server.IsPoweredOn && !(part is Drive && server.Chassis?.HotSwap == true)) return ActionResult.Fail("Erst ausschalten.");
        foreach (var p in order)
            if (CanWorkOn(server, p) is { Ok: false } where) return where;

        if (NeedsPanelOff(server, order) && !Loosen(server, server.Chassis!, untilPanelOff: true))
            return ActionResult.Fail("Das Seitenteil geht nicht ab.");
        var chassis = server.Chassis;
        foreach (var p in order)
        {
            if (!Loosen(server, p)) return ActionResult.Fail($"{p.Name} hängt noch fest: {string.Join(", ", server.DoneSteps(p).Select(Assembly.Describe))}.");
            if (RemovePart(server, p, handsOn: true) is { Ok: false } r) return r;
        }
        return new ActionResult(true, order.Count == 1 ? $"{part.Name} ist raus und liegt im Lager." :
            $"{order.Count} Teile sind raus und liegen im Lager{(part == chassis ? "" : $", zuletzt {part.Name}")}.");
    }

    /// <summary>Alle erledigten Schritte am Teil lösen; blockiert ein Stecker an einem anderen Teil, wird der zuerst gezogen.</summary>
    private bool Loosen(Server server, Part part, bool untilPanelOff = false)
    {
        for (var guard = 0; guard < 100; guard++)
        {
            if (untilPanelOff ? !server.SidePanelOn : server.DoneSteps(part).Count == 0) return true;
            var available = server.AvailableSteps(undo: true).ToList();
            var next = available.FirstOrDefault(i => i.Part == part);
            if (next is null) next = available.FirstOrDefault(i => Assembly.IsCable(i.Step));
            if (next is null) return false;
            if (!ToggleStep(server, next.Part, next.Step, undo: true).Ok) return false;
        }
        return false;
    }

    /// <summary>Was ein Teil bei Schrotti bringt (Ausschlachten-Ansicht).</summary>
    public static decimal StripValue(Server server) => server.Parts.Sum(SellPrice);

    // ---------- Packpferd: alles zum Listenpreis, immer offen ----------

    /// <summary>Packpferd hat alles aus dem Katalog, ohne Ruf-Grenze (Gebrauchtmarkt Regel 14).</summary>
    public static IReadOnlyList<CatalogEntry> PackpferdOffers { get; } = Catalog.All.Concat(NetworkCatalog.Entries).ToList();

    public static decimal PackpferdShippingEuro(bool gallop, decimal items) =>
        gallop ? Tuning.PackpferdGallopEuro : items >= Tuning.PackpferdFreeFromEuro ? 0m : Tuning.PackpferdStandardEuro;

    /// <summary>„Jetzt kaufen mit 1-Klick“: ein Paket je Kauf, Standard übermorgen 08:00, Galopp morgen 08:00.</summary>
    public ActionResult BuyPackpferd(CatalogEntry entry, bool gallop = false)
    {
        if (!PackpferdOffers.Contains(entry)) return ActionResult.Fail("Das führt Packpferd nicht.");
        var price = Catalog.ListPrice(entry);
        var fee = PackpferdShippingEuro(gallop, price);
        if (!Wallet.TrySpend(price + fee, $"Packpferd: {entry.Name}"))
            return ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");
        var now = Clock.TotalDays;
        _parcels.Add(new Parcel(_nextParcelId++, Shop.Packpferd, "Packpferd", [entry.Create(100)], gallop ? Shipping.Express : Shipping.Standard)
        {
            ItemsEuro = price,
            ShippingEuro = fee,
            OrderedAt = now,
            ShipAt = now + 0.04,
            ArriveAt = MorningOf(Clock.Day + (gallop ? Tuning.PackpferdGallopDays : Tuning.PackpferdStandardDays)),
        });
        MarketVersion++;
        return new ActionResult(true, $"Bestellt: {entry.Name}. Kommt {(gallop ? "morgen" : "übermorgen")} um 08:00.");
    }
}
