using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Gebrauchtmarkt „Bitbasar“ und Händler „Blechbude“ (docs/features/used-market/design.md, Regeln 4–12, D-025):
/// dauerhafter Marktplatz mit Laufzeiten, Auktionen und allen Hardware-Stufen; eigene Warenkörbe je Shop, Versandarten, Pakete.
/// </summary>
public sealed partial class Game
{
    private readonly List<Listing> _listings = [];
    private readonly List<Parcel> _parcels = [];
    private readonly List<int> _bitbasarCart = [];
    private readonly List<string> _blechbudeCart = [];
    private readonly List<string> _savedSearches = [];
    private int _nextListingId = 1;
    private int _nextParcelId = 1;
    private double _spawnCarry;
    private double _marketClock = -1;

    /// <summary>Alle Inserate, die gerade online sind (ca. 150).</summary>
    public IReadOnlyList<Listing> Listings => _listings;

    /// <summary>Alle Pakete, auch zugestellte (für „Meine Käufe“).</summary>
    public IReadOnlyList<Parcel> Parcels => _parcels;

    /// <summary>Teile, die noch unterwegs sind.</summary>
    public IReadOnlyList<Delivery> Deliveries =>
        _parcels.Where(p => !p.Delivered && !p.Cancelled).SelectMany(p => p.Parts.Select(part => new Delivery(part, (int)Math.Floor(p.ArriveAt) + 1, p.From))).ToList();

    public IReadOnlyList<int> BitbasarCart => _bitbasarCart;
    public IReadOnlyList<string> BlechbudeCart => _blechbudeCart;
    public IReadOnlyList<string> SavedSearches => _savedSearches;

    /// <summary>Bis wann nach einer unbezahlten Auktion nicht geboten werden darf.</summary>
    public double BidBanUntil { get; private set; }

    /// <summary>Ein bestelltes Teil liegt jetzt im Lager (für Benachrichtigungen).</summary>
    public event Action<Part>? PartDelivered;

    /// <summary>Ein Paket steht vor dem Tor (Client stellt einen Karton hin).</summary>
    public event Action<Parcel>? ParcelArrived;

    /// <summary>Hinweise vom Marktplatz: überboten, Auktion endet bald, neuer Treffer einer gespeicherten Suche.</summary>
    public event Action<string>? MarketNotice;

    /// <summary>Zählt bei jeder Änderung am Markt hoch (damit die Oberfläche nur dann neu zeichnet).</summary>
    public int MarketVersion { get; private set; }

    /// <summary>Händler mit Neuware offen?</summary>
    public bool DealerOpen => Reputation.Value >= Tuning.ReputationDealer;

    /// <summary>Was der Händler gerade anbietet: alle freigeschalteten Teile, dazu Netzwerkgeräte Stufe 1–3 (Hardware-Katalog Abschnitt 10 Regel 6).</summary>
    public IReadOnlyList<CatalogEntry> DealerOffers => DealerOpen
        ? Catalog.AvailableAt(Reputation.Value).Concat(NetworkCatalog.Entries.Where(e => e.Create(100) is NetworkDevice { Model.Enterprise: false } && IsCommon(e.Tier))).ToList()
        : [];

    /// <summary>Blechbude-Preis = Listenpreis (Hardware-Katalog Abschnitt 7 Regel 5, D-027).</summary>
    public static decimal DealerPrice(CatalogEntry entry) => Catalog.ListPrice(entry);

    /// <summary>Was ein Teil beim Verkauf bringt: 50 % × Grundpreis × Zustand.</summary>
    public static decimal SellPrice(Part part) => decimal.Round(part.PriceEuro * Tuning.SellFactor * part.ConditionPercent / 100m, 2);

    public Listing? FindListing(int id) => _listings.FirstOrDefault(l => l.Id == id);

    /// <summary>Stufe ist durch den Ruf „marktüblich“ (sonst Neuheit: seltener, × 1,5).</summary>
    public bool IsCommon(PartTier tier) => Catalog.ReputationFor(tier) <= Reputation.Value;

    // ---------- Angebot ----------

    /// <summary>Neues Spiel oder alter Spielstand: Marktplatz mit ca. 150 Inseraten in verschiedenen Laufzeit-Phasen füllen.</summary>
    private void FillMarket()
    {
        _listings.Clear();
        var now = Clock.TotalDays;
        _marketClock = now;
        for (var i = 0; i < Tuning.MarketListingsTarget; i++) _listings.Add(NewListing(now, initial: true));
        MarketVersion++;
    }

    /// <summary>Markt bis <paramref name="now"/> weiterlaufen lassen: Nachschub, Ablauf, andere Käufer, Auktionsende, Lieferungen.</summary>
    private void SimulateMarket(double now)
    {
        if (_marketClock < 0) _marketClock = now;
        var from = _marketClock;
        if (now <= from) return;
        _marketClock = now;
        // „changed“ nur bei Dingen, die den Spieler betreffen: Sonst lädt die offene Shop-Seite alle paar Spielminuten neu.
        // Fremde neue oder abgelaufene Inserate sieht man beim nächsten Klick.
        var changed = false;

        // Nachschub: tagsüber mehr als nachts, Bruchteile werden mitgenommen.
        for (var t = from; t < now;)
        {
            var hour = t % 1 * 24;
            var dayTime = hour >= Tuning.MarketDayStartHour && hour < Tuning.MarketDayEndHour;
            var next = Math.Min(now, Math.Floor(t * 24 + 1e-9) / 24 + 1.0 / 24);
            if (next <= t) next = Math.Min(now, t + 1.0 / 24);
            _spawnCarry += (next - t) * 24 * (dayTime ? Tuning.MarketNewPerHourDay : Tuning.MarketNewPerHourNight);
            while (_spawnCarry >= 1)
            {
                _spawnCarry -= 1;
                var listing = NewListing(next, initial: false);
                _listings.Add(listing);
                foreach (var search in _savedSearches.Where(s => Matches(listing, s)))
                    MarketNotice?.Invoke($"Neu bei Bitbasar ({search}): {listing.Title} für {ShownPrice(listing, now)} €");
            }
            t = next;
        }

        foreach (var l in _listings.ToList())
        {
            if (l.Kind == ListingKind.Auction)
            {
                if (l.PlayerMaxBid > 0 && !l.OutbidNotified && NpcBid(l, now) >= l.PlayerMaxBid && now < l.EndsAt)
                {
                    l.OutbidNotified = true;
                    changed = true;
                    MarketNotice?.Invoke($"Überboten: {l.Title}. Aktuell {ShownPrice(l, now)} €.");
                }
                if (!l.EndingNotified && (l.PlayerMaxBid > 0 || IsWatched(l.Id)) && l.EndsAt - now <= 1.0 / 24 && now < l.EndsAt)
                {
                    l.EndingNotified = true;
                    MarketNotice?.Invoke($"Auktion endet in unter 1 Std: {l.Title}, aktuell {ShownPrice(l, now)} €.");
                }
                if (now >= l.EndsAt)
                {
                    changed |= l.PlayerMaxBid > 0;
                    EndAuction(l);
                }
            }
            else if (now >= l.EndsAt || l.GoneAt is { } gone && now >= gone)
            {
                _listings.Remove(l);
                changed |= _bitbasarCart.Remove(l.Id);
            }
        }

        foreach (var p in _parcels.Where(p => !p.Delivered && !p.Cancelled && p.ArriveAt <= now).ToList())
        {
            Deliver(p);
            changed = true;
        }
        if (changed) MarketVersion++;
    }

    private Listing NewListing(double now, bool initial)
    {
        var duration = Tuning.ListingMinDays + Random.NextDouble() * (Tuning.ListingMaxDays - Tuning.ListingMinDays);
        var posted = initial ? now - Random.NextDouble() * duration * 0.9 : now;
        var ends = posted + duration;

        var tier = PickTier();
        var bundle = Random.Chance(Tuning.BundleChance) ? BuildBundle(tier) : null;
        var stated = Random.Range(Tuning.MarketConditionMin, Tuning.MarketConditionMax);
        var stars = PickStars();
        var actual = stars <= 2 ? Math.Max(1, stated - Random.Range(0, Tuning.LowStarsLieMax)) : stated;
        var untested = bundle is null && Random.Chance(Tuning.UntestedChance);
        List<Part> parts = bundle?.Select(e => e.Create(actual)).ToList() ?? [Random.Pick(Catalog.All.Where(e => e.Tier == tier).ToList()).Create(actual)];
        // Netzwerk (~10 %, Hardware-Katalog Abschnitt 10 Regel 6): alle Regeln für Einzelteile; manchmal Switch + Router aus Firmenauflösung.
        var network = bundle is null && Random.Chance(Tuning.NetworkListingPercent);
        var networkBundle = network && Random.Chance(Tuning.NetworkBundlePercent);
        if (network)
        {
            var entries = NetworkCatalog.Entries.Where(e => e.Tier == tier).ToList();
            CatalogEntry Of(DeviceKind kind) => Random.Pick(entries.Where(e => ((NetworkDevice)e.Create(100)).Model.Kind == kind).ToList());
            parts = networkBundle ? [Of(DeviceKind.Router).Create(actual), Of(DeviceKind.Switch).Create(actual)] : [Random.Pick(entries).Create(actual)];
            untested &= !networkBundle;
        }
        // Komplettserver (~8 %, Gebrauchtmarkt Regel 13): fertig montiert, Zustand je Teil, Preis mit Ausschlacht-Faktor.
        var complete = bundle is null && !network && Random.Chance(Tuning.CompleteServerPercent) ? BuildCompleteServer(tier) : null;
        var value = parts.Sum(p => p.PriceEuro) * stated / 100m;
        List<int> defects = [];
        if (complete is not null)
        {
            parts = complete.Parts;
            var listed = parts.Where((_, i) => i != complete.BonusIndex).ToList();
            stated = (int)Math.Round(listed.Average(p => p.ConditionPercent));
            var salvage = (decimal)(Tuning.SalvageFactorMin + Random.NextDouble() * (Tuning.SalvageFactorMax - Tuning.SalvageFactorMin));
            value = listed.Sum(p => p.PriceEuro * p.ConditionPercent) / 100m * salvage;
            if (untested)
                for (var i = 0; i < parts.Count; i++)
                    if (Random.Chance(Tuning.CompleteDefectPercent)) defects.Add(i);
        }
        var roll = Random.NextDouble() * 100;
        var (min, max, bargain, rip) = roll < Tuning.BargainChance ? (Tuning.BargainFactorMin, Tuning.BargainFactorMax, true, false)
            : roll < Tuning.BargainChance + Tuning.RipOffChance ? (Tuning.RipOffFactorMin, Tuning.RipOffFactorMax, false, true)
            : (Tuning.MarketPriceFactorMin, Tuning.MarketPriceFactorMax, false, false);
        var factor = (decimal)(min + Random.NextDouble() * (max - min));
        if (!IsCommon(tier)) factor *= (decimal)Tuning.NoveltyPriceFactor;
        if (untested) factor *= (decimal)Tuning.UntestedPriceFactor;
        var price = Math.Max(1m, decimal.Round(value * factor, 0));

        var auction = Random.Chance(Tuning.AuctionChance);
        double? gone = null;
        if (!auction)
        {
            if (bargain) gone = Math.Max(now, posted) + Exponential(Tuning.BargainGoneHours) / 24;
            else if (!rip && Random.Chance(Tuning.NormalSoldChance)) gone = posted + Random.NextDouble() * duration;
            if (gone is { } g && initial && g <= now) gone = now + Exponential(Tuning.BargainGoneHours) / 24;
        }
        return new Listing(_nextListingId++, parts, auction ? Math.Max(1m, decimal.Round(value * (decimal)(Random.NextDouble() * Tuning.AuctionStartMaxFactor), 0)) : price,
            Random.Pick(MarketPool.Sellers),
            networkBundle ? "Aus Firmenauflösung. Switch + Router im Paket, Kabel hab ich behalten."
            : complete is not null ? (untested ? "Ungetestet. Hab ihn nie angemacht, der Lüfter sah gefährlich aus." : Random.Pick(MarketPool.CompleteTexts))
            : bundle is not null ? Random.Pick(MarketPool.BundleTexts) : untested ? Random.Pick(MarketPool.UntestedTexts) : Random.Pick(MarketPool.Texts))
        {
            Title = networkBundle ? $"Switch + Router im Paket: {parts[0].Name}, {parts[1].Name}"
                : complete is not null ? $"Komplettserver: {Random.Pick(MarketPool.CompleteStories)}" + (complete.Missing is { } miss ? $" ({miss})" : "")
                : bundle is not null ? $"Teile-Bausatz: {parts.OfType<Cpu>().First().Name}, {parts.OfType<Ram>().Sum(r => r.SizeGb)} GB" : parts[0].Name,
            CompleteServer = complete is not null,
            Missing = complete?.Missing,
            Rough = complete is null ? "" : RoughDescription(parts.Where((_, i) => i != complete.BonusIndex).ToList()),
            BonusIndex = complete?.BonusIndex,
            DefectParts = defects,
            Unwiped = complete?.Unwiped == true,
            Kind = auction ? ListingKind.Auction : ListingKind.FixedPrice,
            PostedAt = posted,
            EndsAt = ends,
            Stars = stars,
            StatedCondition = stated,
            Untested = untested,
            BrokenOnArrival = untested && complete is null && Random.Chance(Tuning.UntestedBrokenChance),
            ExpressOffered = Random.Chance(Tuning.ExpressSellerChance),
            PickupOnly = !auction && Random.Chance(Tuning.PickupOnlyChance),
            GoneAt = gone,
            ValueEuro = value,
            NpcLimit = Math.Max(1m, decimal.Round(value * (decimal)(Tuning.NpcBidMin + Random.NextDouble() * (Tuning.NpcBidMax - Tuning.NpcBidMin)), 0)),
        };
    }

    private double Exponential(double mean) => -mean * Math.Log(1 - Random.NextDouble() * 0.999);

    private PartTier PickTier()
    {
        var tiers = new[] { PartTier.Alt, PartTier.Mittel, PartTier.Neu };
        var weights = tiers.Select((t, i) => Tuning.TierWeights[i] * (IsCommon(t) ? 2 : 1)).ToArray();
        var roll = Random.NextDouble() * weights.Sum();
        for (var i = 0; i < tiers.Length; i++)
            if ((roll -= weights[i]) < 0) return tiers[i];
        return tiers[^1];
    }

    private int PickStars()
    {
        var roll = Random.Range(1, 100);
        return roll <= 10 ? 1 : roll <= 25 ? 2 : roll <= 55 ? 3 : roll <= 80 ? 4 : 5;
    }

    /// <summary>Komplett-Server aus einer Stufe, immer kompatibel (Probe-Einbau in einen leeren Server).</summary>
    private List<CatalogEntry>? BuildBundle(PartTier tier)
    {
        var entries = Catalog.All.Where(e => e.Tier == tier).ToList();
        List<CatalogEntry> Of<T>() where T : Part => entries.Where(e => e.Create(100) is T).ToList();
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var pick = new List<CatalogEntry>
            {
                Random.Pick(Of<Chassis>()), Random.Pick(Of<Motherboard>()), Random.Pick(Of<Cpu>()),
                Random.Pick(Of<Ram>()), Random.Pick(Of<Drive>()), Random.Pick(Of<PowerSupply>()),
            };
            var probe = new Server("probe");
            if (pick.All(e => probe.TryInstall(e.Create(100)).Ok)) return pick;
        }
        return null;
    }

    /// <summary>Suchtreffer für Suchseite und gespeicherte Suchen (Titel, Teileart, Beschreibung).</summary>
    public static bool Matches(Listing l, string query)
    {
        var q = query.Trim().ToLowerInvariant();
        return q.Length > 0 && (l.Title.ToLowerInvariant().Contains(q)
            || l.Parts.Any(p => Catalog.KindOf(p).ToLowerInvariant().Contains(q) || Catalog.Describe(p).ToLowerInvariant().Contains(q)));
    }

    internal void SaveSearch(string query)
    {
        if (query.Trim().Length > 0 && !_savedSearches.Contains(query.Trim())) _savedSearches.Add(query.Trim());
        MarketVersion++;
    }

    internal void RemoveSearch(string query)
    {
        _savedSearches.Remove(query);
        MarketVersion++;
    }

    // ---------- Auktionen ----------

    /// <summary>Was die anderen Bieter gerade bieten: steigt langsam, in der letzten Spielstunde stark (Regel 11).</summary>
    private static decimal NpcBid(Listing l, double now)
    {
        var span = Math.Max(1e-6, l.EndsAt - l.PostedAt);
        var progress = Math.Clamp((now - l.PostedAt) / span, 0, 1);
        var hoursLeft = (l.EndsAt - now) * 24;
        var f = 0.4 * progress + (hoursLeft < 1 ? 0.6 * Math.Clamp(1 - hoursLeft, 0, 1) : 0);
        return Math.Max(l.PriceEuro, decimal.Round(l.PriceEuro + (l.NpcLimit - l.PriceEuro) * (decimal)f, 0));
    }

    /// <summary>Angezeigter Preis: Festpreis oder aktuelles Gebot (zweithöchstes + 1 €).</summary>
    public decimal ShownPrice(Listing l, double? at = null)
    {
        if (l.Kind == ListingKind.FixedPrice) return l.PriceEuro;
        var npc = NpcBid(l, at ?? Clock.TotalDays);
        return l.PlayerMaxBid > npc ? Math.Min(l.PlayerMaxBid, npc + 1) : npc;
    }

    public bool PlayerLeads(Listing l) => l.Kind == ListingKind.Auction && l.PlayerMaxBid > NpcBid(l, Clock.TotalDays);

    /// <summary>Höchstgebot abgeben; ein Bietagent erhöht bis dahin. Nur mit Guthaben (Dispo zählt nicht).</summary>
    internal ActionResult Bid(Listing listing, decimal maxBid)
    {
        var now = Clock.TotalDays;
        if (!_listings.Contains(listing) || now >= listing.EndsAt) return ActionResult.Fail("Die Auktion ist schon vorbei.");
        if (listing.Kind != ListingKind.Auction) return ActionResult.Fail("Das ist keine Auktion. Sofort kaufen oder Preisvorschlag.");
        if (now < BidBanUntil) return ActionResult.Fail("Bitbasar: „Erst die letzte Auktion bezahlen.“ Bieten ist bis morgen gesperrt.");
        var current = ShownPrice(listing, now);
        if (maxBid <= current && !PlayerLeads(listing)) return ActionResult.Fail($"Dein Gebot muss über {current} € liegen.");
        if (maxBid <= listing.PlayerMaxBid) return ActionResult.Fail("Du hast schon mehr geboten.");
        // Gewinnen kostet Gebot + Standardversand (EndAuction)
        if (Wallet.Balance < maxBid + Tuning.BitbasarStandardEuro) return ActionResult.Fail("So viel Guthaben hast du nicht. Bitbasar nimmt keinen Dispo.");
        listing.PlayerMaxBid = maxBid;
        listing.PlayerBids.Add(new(now, maxBid));
        listing.OutbidNotified = false;
        MarketVersion++;
        return PlayerLeads(listing)
            ? ActionResult.Success
            : ActionResult.Fail($"Sofort überboten. Jemand will das mehr als {maxBid} €.");
    }

    /// <summary>
    /// Gebotsverlauf, neueste zuerst: die eigenen Höchstgebote und die Schritte der anderen Bieter.
    /// Die fremden Gebote folgen aus der Bieterkurve (NpcBid), abgetastet stündlich und in der letzten Stunde alle 5 Minuten.
    /// </summary>
    public IReadOnlyList<BidEntry> BidHistory(Listing l)
    {
        if (l.Kind != ListingKind.Auction) return [];
        var now = Math.Min(Clock.TotalDays, l.EndsAt);
        var entries = l.PlayerBids.Where(b => b.At <= now).Select(b => new BidEntry(b.At, "Du", b.Euro, true)).ToList();
        var last = l.PriceEuro;
        var lastHour = l.EndsAt - 1.0 / 24;
        for (var (t, i) = (l.PostedAt + 1.0 / 24, 0); t <= now; t += t < lastHour ? 1.0 / 24 : 5.0 / 24 / 60, i++)
        {
            var bid = NpcBid(l, t);
            if (bid <= last) continue;
            last = bid;
            entries.Add(new BidEntry(t, MarketPool.Bidders[(l.Id + i) % MarketPool.Bidders.Length], bid, false));
        }
        return entries.OrderByDescending(e => e.At).ThenByDescending(e => e.Euro).ToList();
    }

    private void EndAuction(Listing l)
    {
        _listings.Remove(l);
        if (l.PlayerMaxBid <= 0) return;
        if (l.PlayerMaxBid <= l.NpcLimit)
        {
            MarketNotice?.Invoke($"Auktion verloren: {l.Title} ging für {l.NpcLimit} € an {Random.Pick(MarketPool.Bidders)}.");
            return;
        }
        var price = Math.Max(l.PriceEuro, Math.Min(l.PlayerMaxBid, l.NpcLimit + 1));
        var shipping = BitbasarShippingEuro(Shipping.Standard);
        if (Wallet.Balance < price + shipping || !Wallet.TrySpend(price + shipping, $"Bitbasar-Auktion: {l.Title} von {l.Seller}"))
        {
            BidBanUntil = Clock.TotalDays + Tuning.BidBanDays;
            MarketNotice?.Invoke($"Auktion gewonnen, aber das Geld reicht nicht: {l.Title}. Bitbasar sperrt das Bieten bis morgen.");
            return;
        }
        // shortcut: gewonnene Auktionen gehen immer mit Standardversand raus; eigene Wahl erst, wenn es eine Bezahl-Seite für Auktionen gibt.
        AddBitbasarParcel([l], Shipping.Standard, price, auction: true);
        MarketNotice?.Invoke($"Auktion gewonnen: {l.Title} für {price} € (+ {shipping} € Versand).");
    }

    // ---------- Warenkörbe und Kasse ----------

    internal ActionResult AddToCart(Listing listing)
    {
        if (!_listings.Contains(listing)) return ActionResult.Fail("Schon verkauft. An einen Typen namens Kevin.");
        if (listing.Kind == ListingKind.Auction) return ActionResult.Fail("Auktionen kann man nicht in den Warenkorb legen. Bieten!");
        if (listing.PickupOnly) return ActionResult.Fail($"{listing.Seller}: „Nur Abholung in Wanne-Kleinschrott.“ Leider zu weit.");
        if (!_bitbasarCart.Contains(listing.Id)) _bitbasarCart.Add(listing.Id);
        MarketVersion++;
        return ActionResult.Success;
    }

    internal void RemoveFromCart(Listing listing)
    {
        _bitbasarCart.Remove(listing.Id);
        MarketVersion++;
    }

    internal ActionResult AddToCart(CatalogEntry entry)
    {
        if (!DealerOpen) return ActionResult.Fail($"Die Blechbude verkauft erst ab Ruf {Tuning.ReputationDealer} an dich.");
        if (!DealerOffers.Contains(entry)) return ActionResult.Fail("Das hat die Blechbude (noch) nicht.");
        _blechbudeCart.Add(entry.Name);
        MarketVersion++;
        return ActionResult.Success;
    }

    internal void RemoveFromCart(string entryName)
    {
        _blechbudeCart.Remove(entryName);
        MarketVersion++;
    }

    public IReadOnlyList<Listing> BitbasarCartListings => _bitbasarCart.Select(FindListing).OfType<Listing>().ToList();

    public static decimal BitbasarShippingEuro(Shipping s) => s switch
    {
        Shipping.Spar => Tuning.BitbasarSparEuro,
        Shipping.Express => Tuning.BitbasarExpressEuro,
        _ => Tuning.BitbasarStandardEuro,
    };

    /// <summary>Versandart, mit der ein Verkäufer tatsächlich schickt (Express nicht bei jedem, dann Standard).</summary>
    public static Shipping SellerShipping(IEnumerable<Listing> fromSeller, Shipping wanted) =>
        wanted == Shipping.Express && fromSeller.Any(l => !l.ExpressOffered) ? Shipping.Standard
        : wanted == Shipping.Courier ? Shipping.Express : wanted;

    public decimal BitbasarCartItemsEuro => BitbasarCartListings.Sum(l => l.PriceEuro);

    public decimal BitbasarCartShippingEuro(Shipping wanted) =>
        BitbasarCartListings.GroupBy(l => l.Seller).Sum(g => BitbasarShippingEuro(SellerShipping(g, wanted)));

    public decimal BlechbudeCartItemsEuro => _blechbudeCart.Select(Catalog.Find).OfType<CatalogEntry>().Sum(DealerPrice);

    public decimal BlechbudeShippingEuro(Shipping s, decimal items) => s switch
    {
        Shipping.Express => Tuning.BlechbudeExpressEuro,
        Shipping.Courier => Tuning.CourierEuro,
        _ => items >= Tuning.BlechbudeFreeFromEuro ? 0m : Tuning.BlechbudeStandardEuro,
    };

    /// <summary>Teile im Warenkorb, die nicht zu <paramref name="target"/> passen, mit Grund (rot im Warenkorb, blockiert nichts).</summary>
    public IReadOnlyList<(Part Part, string Reason)> CartConflicts(IEnumerable<Part> parts, Server? target) =>
        target is null ? [] : parts.Select(p => (p, FitsReason(p, target))).Where(x => x.Item2 is not null).Select(x => (x.p, x.Item2!)).ToList();

    /// <summary>Warum ein Teil nicht in den Server passt (null = passt oder Art nicht prüfbar).</summary>
    public static string? FitsReason(Part part, Server target) => part switch
    {
        Cpu c when target.Board is { } b && c.Socket != b.Socket => $"Sockel {c.Socket}, das Board von {target.Name} hat {b.Socket}",
        Ram r when target.Board is { } b && r.Generation != b.Memory => $"{r.Generation}, das Board von {target.Name} will {b.Memory}",
        Motherboard m when target.Chassis is { } ch && m.FormFactor > ch.MaxBoard => $"{m.FormFactor} passt nicht in {ch.Name}",
        Motherboard m when target.Cpus.FirstOrDefault() is { } cpu && cpu.Socket != m.Socket => $"Sockel {m.Socket}, die CPU in {target.Name} braucht {cpu.Socket}",
        _ => null,
    };

    /// <summary>„Passt zu“-Filter der Ergebnisliste (Regel 10): jedes Teil des Inserats passt zu <paramref name="target"/>.</summary>
    public static bool Fits(Listing listing, Server target) => listing.Parts.All(p => FitsReason(p, target) is null);

    // ---------- Feste Bausätze der Blechbude (Regel 10) ----------

    /// <summary>Je freigeschalteter Stufe zwei feste Bausätze: „Sparfuchs“ (günstigste Teile) und „Volle Hütte“ (teuerste), immer kompatibel.</summary>
    public IReadOnlyList<DealerKit> DealerKits =>
        DealerOffers.Select(e => e.Tier).Distinct()
            .SelectMany(t => new[] { BuildKit(t, cheap: true), BuildKit(t, cheap: false) })
            .OfType<DealerKit>().DistinctBy(k => string.Join("|", k.Parts.Select(e => e.Name))).ToList();

    public static decimal DealerKitPrice(DealerKit kit) => kit.Parts.Sum(DealerPrice);

    private DealerKit? BuildKit(PartTier tier, bool cheap)
    {
        var offers = DealerOffers.Where(e => e.Tier == tier).ToList();
        var ordered = cheap ? offers.OrderBy(e => e.BasePriceEuro).ToList() : offers.OrderByDescending(e => e.BasePriceEuro).ToList();
        var probe = new Server("kit");
        var pick = new List<CatalogEntry>();
        foreach (var kind in new[] { "Gehäuse", "Mainboard", "CPU", "RAM", "Platte" })
        {
            // TryInstall baut nur bei Erfolg ein, also bleibt der Probe-Server sauber
            var entry = ordered.FirstOrDefault(e => e.Kind == kind && probe.TryInstall(e.Create(100)).Ok);
            if (entry is null) return null;
            pick.Add(entry);
        }
        // Netzteil: immer das günstigste, das reicht
        var psu = offers.OrderBy(e => e.BasePriceEuro).FirstOrDefault(e => e.Create(100) is PowerSupply p && p.CapacityWatts >= probe.LoadWatts);
        if (psu is null) return null;
        pick.Add(psu);
        return new DealerKit($"Bausatz {tier} „{(cheap ? "Sparfuchs" : "Volle Hütte")}“", pick);
    }

    /// <summary>Bausatz in den Blechbude-Warenkorb: alle Teile einzeln (Summenpreis, Regel 10).</summary>
    internal ActionResult AddToCart(DealerKit kit)
    {
        if (!DealerKits.Any(k => k.Name == kit.Name)) return ActionResult.Fail("Den Bausatz hat die Blechbude (noch) nicht.");
        foreach (var e in kit.Parts) AddToCart(e);
        return ActionResult.Success;
    }

    internal ActionResult CheckoutBitbasar(Shipping wanted)
    {
        var listings = BitbasarCartListings.ToList();
        if (listings.Count == 0) return ActionResult.Fail("Der Warenkorb ist leer.");
        var gone = _bitbasarCart.Count - listings.Count;
        var total = BitbasarCartItemsEuro + BitbasarCartShippingEuro(wanted);
        if (!Wallet.TrySpend(total, $"Bitbasar: {listings.Count} Artikel"))
            return ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");
        foreach (var group in listings.GroupBy(l => l.Seller))
        {
            foreach (var l in group) _listings.Remove(l);
            AddBitbasarParcel(group.ToList(), SellerShipping(group, wanted), group.Sum(l => l.PriceEuro), auction: false);
        }
        _bitbasarCart.Clear();
        MarketVersion++;
        return gone > 0 ? new ActionResult(true, $"Bestellt. {gone} Artikel war schon weg (Kevin).") : ActionResult.Success;
    }

    /// <summary>Sofort kaufen: ein Inserat allein mit Versandart (Klick-Weg, Bot).</summary>
    internal ActionResult Buy(Listing listing, Shipping shipping = Shipping.Standard) => BuyAt(listing, listing.PriceEuro, shipping);

    private ActionResult BuyAt(Listing listing, decimal price, Shipping wanted = Shipping.Standard)
    {
        if (!_listings.Contains(listing)) return ActionResult.Fail("Schon verkauft. An einen Typen namens Kevin.");
        if (listing.Kind == ListingKind.Auction) return ActionResult.Fail("Das ist eine Auktion. Bieten!");
        if (listing.PickupOnly) return ActionResult.Fail($"{listing.Seller}: „Nur Abholung in Wanne-Kleinschrott.“ Leider zu weit.");
        var shipping = SellerShipping([listing], wanted);
        if (!Wallet.TrySpend(price + BitbasarShippingEuro(shipping), $"Bitbasar: {listing.Title} von {listing.Seller}"))
            return ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");
        _listings.Remove(listing);
        _bitbasarCart.Remove(listing.Id);
        AddBitbasarParcel([listing], shipping, price, auction: false);
        MarketVersion++;
        return ActionResult.Success;
    }

    private void AddBitbasarParcel(IReadOnlyList<Listing> listings, Shipping shipping, decimal items, bool auction)
    {
        // Komplettserver kommen je in einem eigenen großen Karton (Regel 13); Versand ist schon bezahlt.
        if (listings.Count > 1 && listings.Any(l => l.CompleteServer))
        {
            var first = true;
            foreach (var group in listings.GroupBy(l => l.CompleteServer ? l.Id : 0))
            {
                var part = group.ToList();
                AddBitbasarParcel(part, shipping, part.Sum(l => l.PriceEuro), auction);
                if (!first) _parcels[^1] = WithoutShippingFee(_parcels[^1]);
                first = false;
            }
            return;
        }
        var now = Clock.TotalDays;
        var days = shipping switch
        {
            Shipping.Spar => Random.Range(Tuning.SparMinDays, Tuning.SparMaxDays),
            Shipping.Express => Tuning.ExpressDays,
            _ => Tuning.StandardDays,
        };
        var parts = listings.SelectMany(l => l.Parts).ToList();
        foreach (var l in listings.Where(l => l.BrokenOnArrival)) foreach (var p in l.Parts) p.Break();
        var dented = shipping == Shipping.Spar && Random.Chance(Tuning.DentChance);
        if (dented) foreach (var p in parts.Where(p => !p.IsBroken)) p.ConditionPercent = Math.Max(1, p.ConditionPercent - Tuning.DentPoints);
        foreach (var l in listings) foreach (var i in l.DefectParts) l.Parts[i].Break(); // ungetestete Komplettserver: Teile einzeln defekt
        var complete = listings.FirstOrDefault(l => l.CompleteServer);
        _parcels.Add(new Parcel(_nextParcelId++, Shop.Bitbasar, listings[0].Seller, parts, shipping)
        {
            CompleteServer = complete is not null,
            Unwiped = complete?.Unwiped == true,
            Revealed = complete is null || complete.ShowsPartList,
            ItemsEuro = items,
            ShippingEuro = BitbasarShippingEuro(shipping),
            OrderedAt = now,
            ShipAt = now + (shipping == Shipping.Express ? 0.05 : 0.15),
            ArriveAt = MorningOf(Clock.Day + days),
            FromAuction = auction,
            Dented = dented,
        });
    }

    internal ActionResult CheckoutBlechbude(Shipping shipping)
    {
        var entries = _blechbudeCart.Select(Catalog.Find).OfType<CatalogEntry>().ToList();
        if (entries.Count == 0) return ActionResult.Fail("Der Warenkorb ist leer.");
        // Warenkorb überlebt Speichern/Laden, Ruf kann inzwischen gefallen sein
        if (!DealerOpen) return ActionResult.Fail($"Die Blechbude verkauft erst ab Ruf {Tuning.ReputationDealer} an dich.");
        if (entries.Any(e => !DealerOffers.Contains(e))) return ActionResult.Fail("Das hat die Blechbude (noch) nicht. Bitte aus dem Warenkorb nehmen.");
        if (shipping == Shipping.Spar) shipping = Shipping.Standard;
        var items = entries.Sum(DealerPrice);
        var fee = BlechbudeShippingEuro(shipping, items);
        if (!Wallet.TrySpend(items + fee, $"Blechbude: {entries.Count} Artikel"))
            return ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");
        var now = Clock.TotalDays;
        _parcels.Add(new Parcel(_nextParcelId++, Shop.Blechbude, "Blechbude", entries.Select(e => e.Create(100)).ToList(), shipping)
        {
            ItemsEuro = items,
            ShippingEuro = fee,
            OrderedAt = now,
            ShipAt = now + (shipping == Shipping.Courier ? 0.01 : 0.04),
            ArriveAt = BlechbudeArrival(shipping, now),
        });
        _blechbudeCart.Clear();
        MarketVersion++;
        return ActionResult.Success;
    }

    /// <summary>Wann ein Blechbude-Paket kommt (Standard morgen 08:00, Express heute 18:00 bis 14:00 bestellt, Kurier in 2 Std).</summary>
    public double BlechbudeArrival(Shipping shipping, double now) => shipping switch
    {
        Shipping.Courier => now + Tuning.CourierHours / 24,
        Shipping.Express when HourOfDay < Tuning.ExpressOrderBeforeHour => Clock.Day - 1 + Tuning.ExpressArriveHour / 24,
        _ => MorningOf(Clock.Day + 1),
    };

    /// <summary>08:00 an Spieltag <paramref name="day"/> als TotalDays.</summary>
    public static double MorningOf(int day) => day - 1 + Tuning.InquiryHour / 24;

    /// <summary>Stornieren bis zum Verschicken: Geld komplett zurück (nicht bei Auktionen).</summary>
    internal ActionResult Cancel(Parcel parcel)
    {
        if (parcel.FromAuction) return ActionResult.Fail("Gewonnene Auktionen kann man nicht stornieren. Gekauft ist gekauft.");
        if (parcel.Delivered || parcel.Cancelled || Clock.TotalDays >= parcel.ShipAt) return ActionResult.Fail("Schon verschickt. Zu spät.");
        parcel.Cancelled = true;
        Wallet.Earn(parcel.ItemsEuro + parcel.ShippingEuro, $"Storno: {parcel.Title}");
        MarketVersion++;
        return ActionResult.Success;
    }

    private static Parcel WithoutShippingFee(Parcel p) => new(p.Id, p.Shop, p.From, p.Parts, p.Shipping)
    {
        CompleteServer = p.CompleteServer, Unwiped = p.Unwiped, Revealed = p.Revealed, ItemsEuro = p.ItemsEuro, ShippingEuro = 0,
        OrderedAt = p.OrderedAt, ShipAt = p.ShipAt, ArriveAt = p.ArriveAt, FromAuction = p.FromAuction, Dented = p.Dented,
    };

    private void Deliver(Parcel p)
    {
        p.Delivered = true;
        if (p.CompleteServer) DeliverCompleteServer(p);
        else foreach (var part in p.Parts)
        {
            // Router und Switches stehen gleich ausgesteckt neben dem Tor (wie Leisten, Regel 13).
            if (part is NetworkDevice nd) ReceiveDevice(nd);
            else Inventory.Add(part);
            PartDelivered?.Invoke(part);
        }
        ParcelArrived?.Invoke(p);
        var note = p.CompleteServer ? " Großer Karton, der Server steht schon neben dem Regal."
            : p.Parts.Any(x => x.IsBroken) ? " Eins davon ist tot. „Ungetestet“ halt."
            : p.Dented ? " Der Karton ist eingedellt (Sparversand)." : "";
        MailArrived?.Invoke(p.Shipping == Shipping.Courier
            ? $"Ding-dong! Der Blitzbote bringt: {p.Title}.{note}"
            : $"Paket von {p.From} ist da: {p.Title}.{note}");
    }

    // ---------- Feilschen, Verkaufen ----------

    /// <summary>Feilschen (Regel 4): ≥ 90 % angenommen, 70–90 % halbe Chance sonst Gegenangebot, darunter beleidigt.</summary>
    internal HaggleResult Haggle(Listing listing, decimal offer)
    {
        if (!_listings.Contains(listing)) return new(HaggleOutcome.NotAllowed, "Schon verkauft. An einen Typen namens Kevin.");
        if (listing.Kind == ListingKind.Auction) return new(HaggleOutcome.NotAllowed, "Bei Auktionen wird geboten, nicht gefeilscht.");
        if (listing.PickupOnly) return new(HaggleOutcome.NotAllowed, $"{listing.Seller}: „Nur Abholung.“");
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
        _bitbasarCart.Remove(listing.Id);
        return new(HaggleOutcome.Rejected, $"{listing.Seller}: „Frechheit! Für den Preis behalte ich's.“ Das Inserat ist weg.");
    }

    private HaggleResult Bought(Listing listing, decimal price, string message)
    {
        var result = BuyAt(listing, price);
        return result.Ok
            ? new(HaggleOutcome.Accepted, $"{message} Für {price} € gekauft (+ Standardversand).")
            : new(HaggleOutcome.NotAllowed, result.Reason!);
    }

    /// <summary>Teil aus dem Lager verkaufen (Regel 7).</summary>
    internal ActionResult Sell(Part part)
    {
        if (part.IsBroken) return ActionResult.Fail("Kaputtes kauft keiner. Ab zum Wertstoffhof (2 €).");
        if (!Inventory.Remove(part)) return ActionResult.Fail("Das Teil liegt nicht im Lager.");
        Wallet.Earn(SellPrice(part), $"Schrotti kauft: {part.Name}");
        MarketVersion++;
        return ActionResult.Success;
    }
}

public sealed partial class Game
{
    // Nur die zugestellten der letzten Zeit behalten, damit der Spielstand nicht wächst.
    private const int KeptDeliveredParcels = 50;

    private Save.MarketData MarketToData() => new(
        _listings.Select(l => new Save.MarketListingData(l.Id, l.Parts.Select(ToData).ToList(), l.Title, l.PriceEuro, l.Seller, l.Text, l.Haggled,
            l.Kind, l.PostedAt, l.EndsAt, l.Stars, l.StatedCondition, l.Untested, l.ExpressOffered, l.PickupOnly, l.BrokenOnArrival, l.GoneAt,
            l.NpcLimit, l.ValueEuro, l.PlayerMaxBid, l.OutbidNotified, l.EndingNotified, l.PlayerBids.ToList(),
            l.CompleteServer, l.Missing, l.Rough, l.BonusIndex, l.DefectParts.ToList(), l.Unwiped)).ToList(),
        _parcels.Where(p => !p.Delivered && !p.Cancelled)
            .Concat(_parcels.Where(p => p.Delivered || p.Cancelled).TakeLast(KeptDeliveredParcels))
            .OrderBy(p => p.Id)
            .Select(p => new Save.ParcelData(p.Id, p.Shop, p.From, p.Parts.Select(ToData).ToList(), p.Shipping, p.ItemsEuro, p.ShippingEuro,
                p.OrderedAt, p.ShipAt, p.ArriveAt, p.FromAuction, p.Dented, p.Delivered, p.Cancelled, p.CompleteServer, p.Unwiped, p.Revealed)).ToList(),
        _bitbasarCart.ToList(), _blechbudeCart.ToList(), _savedSearches.ToList(), _nextParcelId, BidBanUntil, _spawnCarry, _marketClock);

    private void RestoreMarket(Save.SaveData data)
    {
        if (data.Market is { } m)
        {
            _listings.AddRange(m.Listings.Select(l => new Listing(l.Id, l.Parts.Select(FromData).ToList(), l.Price, l.Seller, l.Text)
            {
                Haggled = l.Haggled, Title = l.Title, Kind = l.Kind, PostedAt = l.PostedAt, EndsAt = l.EndsAt, Stars = l.Stars,
                StatedCondition = l.StatedCondition, Untested = l.Untested, ExpressOffered = l.ExpressOffered, PickupOnly = l.PickupOnly,
                BrokenOnArrival = l.BrokenOnArrival, GoneAt = l.GoneAt, NpcLimit = l.NpcLimit, ValueEuro = l.ValueEuro,
                PlayerMaxBid = l.PlayerMaxBid, OutbidNotified = l.OutbidNotified, EndingNotified = l.EndingNotified,
                PlayerBids = l.PlayerBids ?? (l.PlayerMaxBid > 0 ? [new(l.PostedAt, l.PlayerMaxBid)] : []),
                CompleteServer = l.CompleteServer, Missing = l.Missing, Rough = l.Rough, BonusIndex = l.BonusIndex,
                DefectParts = l.DefectParts ?? [], Unwiped = l.Unwiped,
            }));
            _parcels.AddRange(m.Parcels.Select(p => new Parcel(p.Id, p.Shop, p.From, p.Parts.Select(FromData).ToList(), p.Shipping)
            {
                ItemsEuro = p.ItemsEuro, ShippingEuro = p.ShippingEuro, OrderedAt = p.OrderedAt, ShipAt = p.ShipAt, ArriveAt = p.ArriveAt,
                FromAuction = p.FromAuction, Dented = p.Dented, Delivered = p.Delivered, Cancelled = p.Cancelled,
                CompleteServer = p.CompleteServer, Unwiped = p.Unwiped, Revealed = p.Revealed,
            }));
            _bitbasarCart.AddRange(m.BitbasarCart);
            _blechbudeCart.AddRange(m.BlechbudeCart);
            _savedSearches.AddRange(m.SavedSearches);
            _nextParcelId = Math.Max(1, m.NextParcelId);
            BidBanUntil = m.BidBanUntil;
            _spawnCarry = m.SpawnCarry;
            _marketClock = m.MarketClock;
            return;
        }

        // Version 1–7: Marktplatz neu füllen (die alten 8 Tagesinserate entfallen), Lieferungen werden Standard-Pakete für 08:00.
        FillMarket();
        foreach (var d in data.Deliveries ?? [])
            _parcels.Add(new Parcel(_nextParcelId++, Shop.Bitbasar, d.From, [FromData(d.Part)], Shipping.Standard)
            {
                OrderedAt = Clock.TotalDays, ShipAt = Clock.TotalDays, ArriveAt = MorningOf(d.ArrivesOnDay),
            });
    }
}
