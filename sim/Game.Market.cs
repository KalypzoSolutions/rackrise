using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Gebrauchtmarkt „Bitbasar“ und Händler „Blechbude“ (docs/features/used-market/design.md).</summary>
public sealed partial class Game
{
    private readonly List<Listing> _listings = [];
    private readonly List<Delivery> _deliveries = [];
    private int _nextListingId = 1;

    /// <summary>Heutige Inserate.</summary>
    public IReadOnlyList<Listing> Listings => _listings;

    /// <summary>Gekaufte Teile, die noch unterwegs sind.</summary>
    public IReadOnlyList<Delivery> Deliveries => _deliveries;

    /// <summary>Ein bestelltes Teil liegt jetzt im Lager (für Benachrichtigungen).</summary>
    public event Action<Part>? PartDelivered;

    /// <summary>Zählt bei jeder Änderung am Markt hoch (damit die Oberfläche nur dann neu zeichnet).</summary>
    public int MarketVersion { get; private set; }

    /// <summary>Händler mit Neuware offen?</summary>
    public bool DealerOpen => Reputation.Value >= Tuning.ReputationDealer;

    /// <summary>Was der Händler gerade anbietet (alle freigeschalteten Teile).</summary>
    public IReadOnlyList<CatalogEntry> DealerOffers => DealerOpen ? Catalog.AvailableAt(Reputation.Value) : [];

    public static decimal DealerPrice(CatalogEntry entry) => decimal.Round(entry.BasePriceEuro * Tuning.DealerMarkup, 0);

    /// <summary>Was ein Teil beim Verkauf bringt: 50 % × Grundpreis × Zustand.</summary>
    public static decimal SellPrice(Part part) => decimal.Round(part.PriceEuro * Tuning.SellFactor * part.ConditionPercent / 100m, 2);

    /// <summary>Neue Inserate für heute; die alten verschwinden (Regel 1).</summary>
    private void RefreshMarket()
    {
        _listings.Clear();
        var entries = Catalog.AvailableAt(Reputation.Value);
        for (var i = 0; i < Tuning.MarketListingsPerDay; i++)
        {
            var entry = Random.Pick(entries);
            var condition = Random.Range(Tuning.MarketConditionMin, Tuning.MarketConditionMax);
            var factor = Tuning.MarketPriceFactorMin + Random.NextDouble() * (Tuning.MarketPriceFactorMax - Tuning.MarketPriceFactorMin);
            var price = Math.Max(1m, decimal.Round(entry.BasePriceEuro * condition / 100m * (decimal)factor, 0));
            _listings.Add(new Listing(_nextListingId++, entry.Create(condition), price,
                Random.Pick(MarketPool.Sellers), Random.Pick(MarketPool.Texts)));
        }
        MarketVersion++;
    }

    /// <summary>Morgens: Lieferungen von gestern kommen an.</summary>
    private void DeliverParts()
    {
        var arrived = _deliveries.Where(d => d.ArrivesOnDay <= Clock.Day).ToList();
        if (arrived.Count == 0) return;
        foreach (var d in arrived)
        {
            _deliveries.Remove(d);
            Inventory.Add(d.Part);
            PartDelivered?.Invoke(d.Part);
        }
        MarketVersion++;
        MailArrived?.Invoke(arrived.Count == 1
            ? $"Paket ist da: {arrived[0].Part.Name}."
            : $"{arrived.Count} Pakete sind da. Der Paketbote guckt komisch.");
    }

    /// <summary>Inserat zum angegebenen Preis kaufen. Lieferung am nächsten Morgen.</summary>
    public ActionResult Buy(Listing listing) => BuyAt(listing, listing.PriceEuro);

    private ActionResult BuyAt(Listing listing, decimal price)
    {
        if (!_listings.Contains(listing)) return ActionResult.Fail("Schon verkauft. An einen Typen namens Kevin.");
        if (!Wallet.TrySpend(price, $"Bitbasar: {listing.Part.Name} von {listing.Seller}"))
            return ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");
        _listings.Remove(listing);
        _deliveries.Add(new Delivery(listing.Part, Clock.Day + Tuning.DeliveryDays, listing.Seller));
        _purchases.Add(new Purchase(listing.Id, listing.Part.Name, price, listing.Seller, Clock.Day, Clock.Day + Tuning.DeliveryDays));
        MarketVersion++;
        return ActionResult.Success;
    }

    /// <summary>Feilschen (Regel 4): ≥ 90 % angenommen, 70–90 % halbe Chance sonst Gegenangebot, darunter beleidigt.</summary>
    public HaggleResult Haggle(Listing listing, decimal offer)
    {
        if (!_listings.Contains(listing)) return new(HaggleOutcome.NotAllowed, "Schon verkauft. An einen Typen namens Kevin.");
        if (listing.Haggled) return new(HaggleOutcome.NotAllowed, $"{listing.Seller}: „Ich hab dir schon ein Angebot gemacht.“");
        if (offer <= 0) return new(HaggleOutcome.NotAllowed, "Ein Gebot muss mehr als 0 € sein.");
        if (offer >= listing.PriceEuro) return Bought(listing, listing.PriceEuro, $"{listing.Seller}: „Gekauft! Mehr will ich auch gar nicht.“");
        if (Wallet.Balance - offer < Tuning.OverdraftLimitEuro)
            return new(HaggleOutcome.NotAllowed, "So viel Geld hast du nicht, auch nicht mit Dispo.");

        listing.Haggled = true;
        MarketVersion++;
        var percent = (double)(offer / listing.PriceEuro * 100);
        if (percent >= Tuning.HaggleSurePercent || (percent >= Tuning.HaggleRiskPercent && Random.Chance(Tuning.HaggleLuckChance)))
            return Bought(listing, offer, $"{listing.Seller}: „Na gut, weil du's bist.“");

        if (percent >= Tuning.HaggleRiskPercent)
        {
            listing.PriceEuro = decimal.Round((offer + listing.PriceEuro) / 2, 0);
            return new(HaggleOutcome.Countered, $"{listing.Seller}: „Treffen wir uns in der Mitte: {listing.PriceEuro} €.“");
        }

        _listings.Remove(listing);
        return new(HaggleOutcome.Rejected, $"{listing.Seller}: „Frechheit! Für den Preis behalte ich's.“ Das Inserat ist weg.");
    }

    private HaggleResult Bought(Listing listing, decimal price, string message)
    {
        var result = BuyAt(listing, price);
        return result.Ok
            ? new(HaggleOutcome.Accepted, $"{message} Für {price} € gekauft, Lieferung morgen früh.")
            : new(HaggleOutcome.NotAllowed, result.Reason!);
    }

    /// <summary>Teil aus dem Lager verkaufen (Regel 7).</summary>
    public ActionResult Sell(Part part)
    {
        if (part.IsBroken) return ActionResult.Fail("Kaputtes kauft keiner. Ab zum Wertstoffhof (2 €).");
        if (!Inventory.Remove(part)) return ActionResult.Fail("Das Teil liegt nicht im Lager.");
        Wallet.Earn(SellPrice(part), $"Schrotti kauft: {part.Name}");
        MarketVersion++;
        return ActionResult.Success;
    }

    /// <summary>Neuware beim Händler: Zustand 100 %, Preis × 1,4, sofort im Lager (Regel 8).</summary>
    public ActionResult BuyNew(CatalogEntry entry)
    {
        if (!DealerOpen) return ActionResult.Fail($"Die Blechbude verkauft erst ab Ruf {Tuning.ReputationDealer} an dich.");
        if (!DealerOffers.Contains(entry)) return ActionResult.Fail("Das hat die Blechbude (noch) nicht.");
        if (!Wallet.TrySpend(DealerPrice(entry), $"Blechbude: {entry.Name}"))
            return ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");
        Inventory.Add(entry.Create(100));
        MarketVersion++;
        return ActionResult.Success;
    }
}
