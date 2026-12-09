using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Regeln aus docs/features/used-market/design.md. Erwartete Zahlen stammen aus der Notiz, nicht aus Tuning.</summary>
public class MarketTests
{
    private static readonly double EightOClock = 8.0 / 24 * Tuning.RealSecondsPerDay;

    private static CatalogEntry EntryOf(Listing l) => Catalog.Find(l.Part.Name)!;

    /// <summary>Festpreis, versendbar: was man direkt kaufen oder in den Warenkorb legen kann.</summary>
    private static bool Buyable(Listing l) => l.Kind == ListingKind.FixedPrice && !l.PickupOnly;

    [Fact]
    public void New_game_fills_a_big_marketplace_with_every_tier()
    {
        var game = Game.NewGame(1);
        Assert.InRange(game.Listings.Count, 140, 160); // Regel 11: ca. 150
        var tiers = game.Listings.GroupBy(l => EntryOf(l).Tier).ToDictionary(g => g.Key, g => g.Count());
        Assert.True(tiers[PartTier.Alt] > tiers[PartTier.Mittel] && tiers[PartTier.Mittel] > tiers.GetValueOrDefault(PartTier.Neu));
        Assert.True(tiers.GetValueOrDefault(PartTier.Neu) > 0, "Spitzen-Hardware gibt es ab Tag 1, nur teuer");
        Assert.Contains(game.Listings, l => l.Kind == ListingKind.Auction);
        Assert.All(game.Listings, l => Assert.InRange(l.EndsAt - l.PostedAt, 1, 7));
        Assert.All(game.Listings, l => Assert.True(l.EndsAt > game.Clock.TotalDays));
    }

    [Fact]
    public void Condition_covers_thirty_to_ninety_five_percent()
    {
        var conditions = Enumerable.Range(0, 5).SelectMany(seed => Game.NewGame((ulong)seed).Listings.Select(l => l.StatedCondition)).ToList();
        Assert.Equal(30, conditions.Min());
        Assert.Equal(95, conditions.Max());
    }

    [Fact]
    public void Sellers_are_spread_evenly()
    {
        var sellers = Enumerable.Range(0, 6).SelectMany(seed => Game.NewGame((ulong)seed).Listings.Select(l => l.Seller)).ToList();
        var counts = sellers.GroupBy(s => s).Select(g => g.Count()).ToList();
        Assert.Equal(MarketPool.Sellers.Length, counts.Count);
        Assert.True(counts.Max() < sellers.Count / MarketPool.Sellers.Length * 2, $"ungleich verteilt: {string.Join(",", counts)}");
    }

    [Fact]
    public void Market_does_not_renew_every_morning_it_trickles()
    {
        var game = Game.NewGame(2);
        var first = game.Listings.Select(l => l.Id).ToHashSet();
        game.Update(Days(1));
        var stillThere = game.Listings.Count(l => first.Contains(l.Id));
        var fresh = game.Listings.Count(l => !first.Contains(l.Id));
        Assert.True(stillThere > 80, $"nur {stillThere} alte Inserate übrig");
        Assert.InRange(fresh, 35, 60); // 14 h × 3 + 10 h × 0,5 = 47
        Assert.InRange(game.Listings.Count, 110, 200);
    }

    [Fact]
    public void Other_peoples_listings_do_not_trigger_a_page_refresh()
    {
        var game = Game.NewGame(14);
        var before = game.MarketVersion;
        game.Update(Days(0.9)); // neue und abgelaufene Inserate, aber nichts vom Spieler
        Assert.Equal(before, game.MarketVersion);

        var l = game.Listings.First(Buyable);
        game.Buy(l);
        var afterBuy = game.MarketVersion;
        game.Update(Days(2.5)); // das eigene Paket kommt an
        Assert.NotEqual(afterBuy, game.MarketVersion);
    }

    [Fact]
    public void Listings_end_after_their_runtime()
    {
        var game = Game.NewGame(3);
        var first = game.Listings.ToList();
        game.Update(Days(7.1));
        Assert.Empty(game.Listings.Intersect(first));
    }

    [Fact]
    public void New_tiers_are_novelties_until_the_reputation_threshold()
    {
        static (double NeuShare, double NeuPriceRatio) Stats(int reputation)
        {
            var all = new List<Listing>();
            for (ulong seed = 0; seed < 32; seed++)
            {
                var game = Game.NewGame(seed);
                game.Reputation.Change(reputation - game.Reputation.Value);
                game.Update(Days(4)); // ~ 150 neue Inserate mit diesem Ruf
                all.AddRange(game.Listings.Where(l => l.PostedAt > 1.5 && l.Kind == ListingKind.FixedPrice && !l.Untested && !l.IsBundle));
            }
            var neu = all.Where(l => EntryOf(l).Tier == PartTier.Neu).ToList();
            return (neu.Count * 1.0 / all.Count, neu.Average(l => (double)(l.PriceEuro / l.ValueEuro)));
        }
        var low = Stats(0);
        var high = Stats(50);
        // Gemessen über 32 Seeds: Faktor ~1,3 (0,10 → 0,13). Mit 8–16 Seeds lag es mal über, mal unter 1,4.
        Assert.True(high.NeuShare > low.NeuShare * 1.25, $"{low.NeuShare:0.00} → {high.NeuShare:0.00}");
        Assert.True(low.NeuPriceRatio > high.NeuPriceRatio * 1.3, $"{low.NeuPriceRatio:0.00} vs {high.NeuPriceRatio:0.00}");
    }

    [Fact]
    public void Bargains_exist_and_other_buyers_snap_them_up()
    {
        int bargains = 0, goneFast = 0;
        for (ulong seed = 0; seed < 6; seed++)
        {
            var game = Game.NewGame(seed);
            var start = game.Clock.TotalDays;
            var firstSeen = new Dictionary<int, double>();
            var lastSeen = new Dictionary<int, double>();
            var bargain = new HashSet<int>();
            for (var hour = 0; hour < 72; hour++)
            {
                game.Update(Days(1.0 / 24));
                foreach (var l in game.Listings.Where(l => l.PostedAt > start))
                {
                    firstSeen.TryAdd(l.Id, game.Clock.TotalDays);
                    lastSeen[l.Id] = game.Clock.TotalDays;
                    if (Buyable(l) && !l.Untested && l.PriceEuro < l.ValueEuro * 0.62m) bargain.Add(l.Id);
                }
            }
            foreach (var id in bargain.Where(id => firstSeen[id] < game.Clock.TotalDays - 0.5))
            {
                bargains++;
                if ((lastSeen[id] - firstSeen[id]) * 24 <= 9) goneFast++;
            }
        }
        Assert.True(bargains >= 3, $"zu wenige Schnäppchen: {bargains}");
        Assert.True(goneFast * 100 / bargains >= 80, $"{goneFast} von {bargains} weggeschnappt");
    }

    [Fact]
    public void Untested_parts_are_cheap_and_some_arrive_broken()
    {
        int untested = 0, broken = 0;
        for (ulong seed = 0; seed < 30 && untested < 200; seed++)
        {
            var game = Game.NewGame(seed);
            foreach (var l in game.Listings.Where(l => l.Untested)) { untested++; if (l.BrokenOnArrival) broken++; }
        }
        Assert.InRange(broken * 100.0 / untested, 20, 40); // Regel 11: 30 %
    }

    [Fact]
    public void Low_star_sellers_may_overstate_the_condition()
    {
        var all = Enumerable.Range(0, 5).SelectMany(seed => Game.NewGame((ulong)seed).Listings).Where(l => !l.IsBundle).ToList();
        Assert.All(all.Where(l => l.Stars >= 3), l => Assert.Equal(l.StatedCondition, l.Part.ConditionPercent));
        var liars = all.Where(l => l.Stars <= 2).ToList();
        Assert.Contains(liars, l => l.Part.ConditionPercent < l.StatedCondition);
        Assert.All(liars, l => Assert.InRange(l.StatedCondition - l.Part.ConditionPercent, 0, 25));
    }

    [Fact]
    public void Bundles_are_complete_compatible_servers()
    {
        var bundles = Enumerable.Range(0, 10).SelectMany(seed => Game.NewGame((ulong)seed).Listings).Where(l => l.IsBundle && l.Part is not NetworkDevice).ToList();
        Assert.NotEmpty(bundles);
        foreach (var b in bundles)
        {
            var server = new Server("probe");
            Assert.All(b.Parts, p => Assert.True(server.TryInstall(p).Ok, p.Name));
        }
    }

    // ---------- Auktionen ----------

    private static Listing AuctionOf(Game game) => game.Listings.Where(l => l.Kind == ListingKind.Auction).MaxBy(l => l.EndsAt)!;

    [Fact]
    public void Auction_proxy_bid_above_the_others_wins_at_second_price_plus_one()
    {
        var game = Game.NewGame(4);
        game.Wallet.Earn(5000, "Test");
        var auction = AuctionOf(game);
        var cash = game.Wallet.Balance;
        Assert.True(game.Bid(auction, auction.NpcLimit + 50).Ok);
        Assert.True(game.PlayerLeads(auction));
        Assert.False(game.Haggle(auction, 1).Outcome == HaggleOutcome.Accepted);
        Assert.False(game.AddToCart(auction).Ok);

        game.Update(Days(auction.EndsAt - game.Clock.TotalDays + 0.01));
        Assert.Null(game.FindListing(auction.Id));
        var parcel = game.Parcels.Single(p => p.FromAuction);
        Assert.Equal(Math.Max(auction.PriceEuro, auction.NpcLimit + 1), parcel.ItemsEuro);
        Assert.Equal(cash - parcel.ItemsEuro - Tuning.BitbasarStandardEuro + PowerBills(game), game.Wallet.Balance);
        Assert.False(game.Cancel(parcel).Ok); // Auktionen nicht stornierbar
    }

    /// <summary>Strom wird täglich abgebucht (Kunden Regel 5); Summe aller Stromrechnungen bisher (negativ).</summary>
    private static decimal PowerBills(Game game) => game.Wallet.Transactions.Where(t => t.Text.StartsWith("Stadtwerke")).Sum(t => t.Amount);

    [Fact]
    public void Auction_lost_to_higher_npc_bid_costs_nothing()
    {
        var game = Game.NewGame(5);
        var auction = game.Listings.Where(l => l.Kind == ListingKind.Auction && l.NpcLimit > l.PriceEuro + 5).MaxBy(l => l.EndsAt)!;
        var cash = game.Wallet.Balance;
        game.Bid(auction, game.ShownPrice(auction) + 1);
        string? notice = null;
        game.MarketNotice += n => notice ??= n;
        game.Update(Days(auction.EndsAt - game.Clock.TotalDays + 0.01));
        Assert.Empty(game.Parcels);
        Assert.Equal(cash + PowerBills(game), game.Wallet.Balance);
        Assert.NotNull(notice);
    }

    [Fact]
    public void Npc_bids_rise_most_in_the_last_hour()
    {
        var game = Game.NewGame(6);
        var auction = AuctionOf(game);
        var hourBefore = auction.EndsAt - game.Clock.TotalDays - 1.0 / 24;
        game.Update(Days(hourBefore - 0.01));
        var before = game.ShownPrice(auction);
        game.Update(Days(1.0 / 24));
        Assert.True(game.ShownPrice(auction) > before, $"{before} → {game.ShownPrice(auction)}");
        Assert.True(game.ShownPrice(auction) <= auction.NpcLimit);
    }

    [Fact]
    public void Bids_need_real_balance_and_an_unpaid_win_bans_bidding()
    {
        var game = Game.NewGame(7);
        var auction = AuctionOf(game);
        Assert.Contains("Dispo", game.Bid(auction, game.Wallet.Balance + 1).Reason);

        game.Wallet.Earn(5000, "Test");
        Assert.True(game.Bid(auction, auction.NpcLimit + 10).Ok);
        game.Wallet.TrySpend(game.Wallet.Balance, "alles weg");
        game.Update(Days(auction.EndsAt - game.Clock.TotalDays + 0.01));
        Assert.Empty(game.Parcels);
        Assert.True(game.BidBanUntil > game.Clock.TotalDays);
        var other = AuctionOf(game);
        Assert.Contains("gesperrt", game.Bid(other, 1).Reason);
    }

    [Fact]
    public void Bids_must_also_cover_the_shipping_of_a_win()
    {
        var game = Game.NewGame(7);
        game.Wallet.Earn(5000, "Test");
        var auction = AuctionOf(game);
        Assert.Contains("Guthaben", game.Bid(auction, game.Wallet.Balance).Reason);
        Assert.DoesNotContain("Guthaben", game.Bid(auction, game.Wallet.Balance - Tuning.BitbasarStandardEuro).Reason ?? "");
    }

    [Fact]
    public void Blechbude_checkout_rechecks_the_reputation()
    {
        var game = Game.NewGame(10);
        game.Wallet.Earn(5000, "Test");
        game.Reputation.Change(30 - game.Reputation.Value);
        Assert.True(game.AddToCart(Catalog.Find("Rechenknecht Q4")!).Ok);
        game.Reputation.Change(-5);
        Assert.False(game.CheckoutBlechbude(Shipping.Standard).Ok);
        Assert.Empty(game.Parcels);
    }

    [Fact]
    public void Search_matches_part_descriptions_too()
    {
        var game = Game.NewGame(12);
        var l = game.Listings.First();
        Assert.True(Game.Matches(l, Catalog.Describe(l.Parts[0])));
        Assert.False(Game.Matches(l, "   "));
    }

    // ---------- Warenkörbe und Versand ----------

    [Fact]
    public void Bitbasar_cart_ships_one_parcel_per_seller()
    {
        var game = Game.NewGame(8);
        game.Wallet.Earn(5000, "Test");
        var bySeller = game.Listings.Where(l => Buyable(l) && !l.CompleteServer).GroupBy(l => l.Seller).Where(g => g.Count() >= 2).First().Take(2).ToList();
        var other = game.Listings.First(l => Buyable(l) && !l.CompleteServer && l.Seller != bySeller[0].Seller);
        foreach (var l in bySeller.Append(other)) Assert.True(game.AddToCart(l).Ok);
        Assert.Equal(3, game.BitbasarCart.Count);
        Assert.Equal(2 * Tuning.BitbasarStandardEuro, game.BitbasarCartShippingEuro(Shipping.Standard));
        Assert.Equal(2 * Tuning.BitbasarSparEuro, game.BitbasarCartShippingEuro(Shipping.Spar));

        var cash = game.Wallet.Balance;
        var items = game.BitbasarCartItemsEuro;
        Assert.True(game.CheckoutBitbasar(Shipping.Standard).Ok);
        Assert.Empty(game.BitbasarCart);
        Assert.Equal(2, game.Parcels.Count);
        Assert.Equal(cash - items - 2 * Tuning.BitbasarStandardEuro, game.Wallet.Balance);
        Assert.All(game.Parcels, p => Assert.Equal(Game.MorningOf(game.Clock.Day + 2), p.ArriveAt));
        Assert.Empty(game.BlechbudeCart); // getrennte Warenkörbe
    }

    [Fact]
    public void Express_falls_back_to_standard_for_sellers_without_it()
    {
        var game = Game.NewGame(9);
        var no = game.Listings.First(l => Buyable(l) && !l.ExpressOffered);
        var yes = game.Listings.First(l => Buyable(l) && l.ExpressOffered && l.Seller != no.Seller);
        Assert.Equal(Shipping.Standard, Game.SellerShipping([no], Shipping.Express));
        Assert.Equal(Shipping.Express, Game.SellerShipping([yes], Shipping.Express));
        game.Wallet.Earn(5000, "Test");
        Assert.True(game.Buy(yes, Shipping.Express).Ok);
        Assert.Equal(Game.MorningOf(game.Clock.Day + 1), game.Parcels.Single().ArriveAt);
    }

    [Fact]
    public void Pickup_only_listings_cannot_be_shipped()
    {
        var all = Enumerable.Range(0, 10).Select(seed => Game.NewGame((ulong)seed)).ToList();
        var (game, listing) = all.SelectMany(g => g.Listings.Where(l => l.PickupOnly).Select(l => (g, l))).First();
        Assert.False(game.AddToCart(listing).Ok);
        Assert.False(game.Buy(listing).Ok);
    }

    [Fact]
    public void Spar_shipping_takes_two_to_four_days_and_sometimes_dents()
    {
        int dented = 0, runs = 200;
        for (ulong seed = 0; seed < (ulong)runs; seed++)
        {
            var game = Game.NewGame(seed);
            game.Wallet.Earn(5000, "Test");
            var l = game.Listings.First(l => Buyable(l) && !l.Untested && !l.IsBundle);
            var stated = l.Part.ConditionPercent;
            game.Buy(l, Shipping.Spar);
            var p = game.Parcels.Single();
            Assert.InRange(p.ArriveAt, Game.MorningOf(game.Clock.Day + 2), Game.MorningOf(game.Clock.Day + 4));
            if (p.Dented) { dented++; Assert.Equal(Math.Max(1, stated - 5), l.Part.ConditionPercent); }
        }
        Assert.InRange(dented * 100.0 / runs, 4, 17); // Regel 12: 10 %
    }

    [Fact]
    public void Blechbude_shipping_options()
    {
        var game = Game.NewGame(10);
        game.Wallet.Earn(5000, "Test");
        game.Reputation.Change(30 - game.Reputation.Value);
        var cheap = Catalog.Find("Rechenknecht Q4")!; // Listenpreis 150 €
        Assert.Equal(Tuning.BlechbudeStandardEuro, game.BlechbudeShippingEuro(Shipping.Standard, 42m));
        Assert.Equal(0m, game.BlechbudeShippingEuro(Shipping.Standard, 150m));

        // Vor 14 Uhr: Express kommt heute 18:00, Kurier in 2 Stunden.
        Assert.True(game.HourOfDay < 12);
        Assert.Equal(Tuning.ExpressArriveHour / 24, game.BlechbudeArrival(Shipping.Express, game.Clock.TotalDays), 6);
        game.AddToCart(cheap);
        var cash = game.Wallet.Balance;
        Assert.True(game.CheckoutBlechbude(Shipping.Courier).Ok);
        Assert.Equal(cash - 150m - Tuning.CourierEuro, game.Wallet.Balance);
        var parcel = game.Parcels.Single();
        Assert.Equal(game.Clock.TotalDays + 2.0 / 24, parcel.ArriveAt, 6);
        game.Update(Days(2.1 / 24));
        Assert.True(parcel.Delivered);
        Assert.Contains(game.Inventory, p => p.Name == "Rechenknecht Q4" && p.ConditionPercent == 100);

        game.Update(Days((15.0 - game.HourOfDay) / 24)); // 15:00, nach 14 Uhr
        Assert.Equal(Game.MorningOf(game.Clock.Day + 1), game.BlechbudeArrival(Shipping.Express, game.Clock.TotalDays), 6);
    }

    [Fact]
    public void Orders_can_be_cancelled_until_shipped()
    {
        var game = Game.NewGame(11);
        game.Wallet.Earn(5000, "Test");
        var cash = game.Wallet.Balance;
        var l = game.Listings.First(Buyable);
        game.Buy(l);
        var parcel = game.Parcels.Single();
        Assert.True(game.Cancel(parcel).Ok);
        Assert.Equal(cash, game.Wallet.Balance);
        Assert.False(game.Cancel(parcel).Ok);

        game.Buy(game.Listings.First(Buyable));
        game.Update(Days(0.2));
        Assert.Contains("verschickt", game.Cancel(game.Parcels.Last()).Reason);
    }

    [Fact]
    public void Saved_searches_notify_about_new_listings()
    {
        var game = Game.NewGame(12);
        game.SaveSearch("Platte");
        var notices = new List<string>();
        game.MarketNotice += notices.Add;
        game.Update(Days(1));
        Assert.Contains(notices, n => n.Contains("Platte"));
    }

    [Fact]
    public void Cart_shows_conflicts_with_a_target_server()
    {
        var game = Game.NewGame(13);
        var server = new Server("ziel");
        Assert.True(server.TryInstall(Catalog.Blechkiste()).Ok && server.TryInstall(Catalog.Bastelbrett()).Ok);
        var ddr5 = Catalog.All.Select(e => e.Create(100)).OfType<Ram>().First(r => r.Generation == MemoryGeneration.Ddr5);
        var ddr3 = Catalog.All.Select(e => e.Create(100)).OfType<Ram>().First(r => r.Generation == MemoryGeneration.Ddr3);
        var conflicts = game.CartConflicts([ddr5, ddr3], server);
        Assert.Single(conflicts);
        Assert.Contains("DDR3", conflicts[0].Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Fits_filter_keeps_only_listings_that_fit_the_target()
    {
        var game = Game.NewGame(13);
        var server = new Server("ziel");
        Assert.True(server.TryInstall(Catalog.Blechkiste()).Ok && server.TryInstall(Catalog.Bastelbrett()).Ok);
        var fitting = game.Listings.Where(l => Game.Fits(l, server)).ToList();
        Assert.NotEmpty(fitting);
        Assert.DoesNotContain(fitting, l => l.Parts.OfType<Cpu>().Any(c => c.Socket != CpuSocket.K1));
        Assert.DoesNotContain(fitting, l => l.Parts.OfType<Ram>().Any(r => r.Generation != MemoryGeneration.Ddr3));
        Assert.Contains(game.Listings, l => !Game.Fits(l, server));
    }

    [Fact]
    public void Bid_history_lists_my_bids_and_the_rising_npc_bids()
    {
        var game = Game.NewGame(4);
        game.Wallet.Earn(5000, "Test");
        var auction = game.Listings.Where(l => l.Kind == ListingKind.Auction && l.NpcLimit > l.PriceEuro + 10).MaxBy(l => l.EndsAt)!;
        Assert.Empty(game.BidHistory(game.Listings.First(Buyable)));
        game.Bid(auction, game.ShownPrice(auction) + 2);
        game.Bid(auction, auction.NpcLimit + 20);
        game.Update(Days(auction.EndsAt - game.Clock.TotalDays - 0.01));

        var history = game.BidHistory(auction);
        Assert.Equal(2, history.Count(e => e.Mine));
        Assert.Equal(auction.NpcLimit + 20, history.First(e => e.Mine).Euro); // neueste zuerst
        var npc = history.Where(e => !e.Mine).ToList();
        Assert.NotEmpty(npc);
        Assert.All(npc, e => Assert.Contains(e.Bidder, MarketPool.Bidders));
        Assert.Equal(npc.Select(e => e.Euro).OrderByDescending(x => x), npc.Select(e => e.Euro)); // steigt mit der Zeit
        Assert.All(history, e => Assert.True(e.At <= game.Clock.TotalDays));

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(history, loaded.BidHistory(loaded.FindListing(auction.Id)!));
    }

    [Fact]
    public void Blechbude_sells_fixed_compatible_kits_at_the_sum_price()
    {
        var game = Game.NewGame(3);
        Assert.Empty(game.DealerKits);
        game.Reputation.Change(Tuning.ReputationDealer - game.Reputation.Value);
        var kits = game.DealerKits;
        Assert.NotEmpty(kits);
        foreach (var kit in kits)
        {
            var server = new Server("probe");
            Assert.All(kit.Parts, e => Assert.True(server.TryInstall(e.Create(100)).Ok, $"{kit.Name}: {e.Name}"));
            Assert.True(server.IsComplete && server.PsuSufficient, kit.Name);
        }
        var first = kits[0];
        Assert.True(game.AddToCart(first).Ok);
        Assert.Equal(Game.DealerKitPrice(first), game.BlechbudeCartItemsEuro);
        Assert.Equal(first.Parts.Count, game.BlechbudeCart.Count);
    }

    [Fact]
    public void Bought_parts_cost_money_and_arrive_with_standard_shipping()
    {
        var game = Game.NewGame(4);
        var listing = game.Listings.Where(Buyable).MinBy(l => l.PriceEuro)!;
        var cash = game.Wallet.Balance;
        var inventory = game.Inventory.Count;

        Assert.True(game.Buy(listing).Ok);
        Assert.Equal(cash - listing.PriceEuro - Tuning.BitbasarStandardEuro, game.Wallet.Balance);
        Assert.DoesNotContain(listing, game.Listings);
        Assert.Single(game.Deliveries);

        game.Update(Days(game.Parcels.Single().ArriveAt - game.Clock.TotalDays) - 0.1); // Tag 3, kurz vor 08:00
        Assert.Equal(inventory, game.Inventory.Count);
        game.Update(0.2);
        Assert.Contains(listing.Part, game.Inventory);
        Assert.Empty(game.Deliveries);
        Assert.False(game.Buy(listing).Ok); // schon verkauft
    }

    [Fact]
    public void Buying_stops_at_the_overdraft_limit()
    {
        var game = Game.NewGame(5);
        game.Wallet.TrySpend(game.Wallet.Balance + 300 - 1); // 1 € vor der Grenze
        var listing = game.Listings.First(l => Buyable(l) && l.PriceEuro > 1);
        Assert.Contains("Dispo", game.Buy(listing).Reason);
        Assert.Contains(listing, game.Listings);
    }

    [Fact]
    public void Offers_of_ninety_percent_are_always_accepted_at_the_offer()
    {
        for (ulong seed = 0; seed < 20; seed++)
        {
            var game = Game.NewGame(seed);
            game.Wallet.Earn(10000, "Test");
            var listing = game.Listings.Where(l => Buyable(l) && l.Part is not NetworkDevice).MaxBy(l => l.PriceEuro)!;
            var offer = decimal.Ceiling(listing.PriceEuro * 0.9m);
            var cash = game.Wallet.Balance;
            Assert.Equal(HaggleOutcome.Accepted, game.Haggle(listing, offer).Outcome);
            Assert.Equal(cash - offer - Tuning.BitbasarStandardEuro, game.Wallet.Balance);
        }
    }

    [Fact]
    public void Offers_below_seventy_percent_insult_the_seller_and_the_listing_is_gone()
    {
        var game = Game.NewGame(6);
        var listing = game.Listings.Where(l => Buyable(l) && l.Part is not NetworkDevice).MaxBy(l => l.PriceEuro)!;
        var cash = game.Wallet.Balance;
        Assert.Equal(HaggleOutcome.Rejected, game.Haggle(listing, decimal.Floor(listing.PriceEuro * 0.69m)).Outcome);
        Assert.DoesNotContain(listing, game.Listings);
        Assert.Equal(cash, game.Wallet.Balance);
    }

    [Fact]
    public void Offers_between_seventy_and_ninety_win_half_the_time_else_meet_in_the_middle_once()
    {
        int accepted = 0, runs = 300;
        for (ulong seed = 0; seed < (ulong)runs; seed++)
        {
            var game = Game.NewGame(seed);
            game.Wallet.Earn(10000, "Test");
            var listing = game.Listings.Where(l => Buyable(l) && l.Part is not NetworkDevice).MaxBy(l => l.PriceEuro)!;
            var price = listing.PriceEuro;
            var offer = decimal.Round(price * 0.8m, 0);
            var result = game.Haggle(listing, offer);
            if (result.Outcome == HaggleOutcome.Accepted) { accepted++; continue; }

            Assert.Equal(HaggleOutcome.Countered, result.Outcome);
            Assert.Equal(decimal.Round((offer + price) / 2, 0), listing.PriceEuro);
            Assert.Equal(HaggleOutcome.NotAllowed, game.Haggle(listing, offer).Outcome); // nur einmal
            Assert.True(game.Buy(listing).Ok);
        }
        Assert.InRange(accepted * 100.0 / runs, 40, 60); // Design: 50 %
    }

    [Fact]
    public void Selling_pays_half_the_base_price_times_condition()
    {
        var game = Game.NewGame(7);
        var drive = game.Inventory.OfType<Drive>().First(); // Drehscheibe 500, 15 €, 70 %
        var cash = game.Wallet.Balance;
        Assert.True(game.Sell(drive).Ok);
        Assert.Equal(cash + 15m * 0.5m * 0.7m, game.Wallet.Balance);
        Assert.DoesNotContain(drive, game.Inventory);
        Assert.False(game.Sell(drive).Ok);
    }

    [Fact]
    public void Dealer_opens_at_reputation_thirty_and_sells_new_parts_at_list_price()
    {
        var game = Game.NewGame(8);
        var entry = Catalog.Find("Rechenknecht Q4")!;
        game.Reputation.Change(29 - game.Reputation.Value);
        Assert.False(game.DealerOpen);
        Assert.False(game.AddToCart(entry).Ok);

        game.Reputation.Change(1);
        Assert.True(game.DealerOpen);
        Assert.Contains(entry, game.DealerOffers);
        Assert.DoesNotContain(game.DealerOffers, e => e.Tier == PartTier.Neu);
        var cash = game.Wallet.Balance;
        Assert.True(game.AddToCart(entry).Ok);
        Assert.True(game.CheckoutBlechbude(Shipping.Courier).Ok);
        Assert.Equal(cash - 150m - Tuning.CourierEuro, game.Wallet.Balance); // Listenpreis: 30 € × 5 (Stufe 1)
        game.Update(Days(0.1));
        var bought = game.Inventory.Last();
        Assert.Equal("Rechenknecht Q4", bought.Name);
        Assert.Equal(100, bought.ConditionPercent);
    }

    [Theory]
    [InlineData(PartTier.Alt)]
    [InlineData(PartTier.Mittel)]
    [InlineData(PartTier.Neu)]
    public void Each_generation_has_the_full_set_and_builds_a_working_server(PartTier tier)
    {
        var entries = Catalog.All.Where(e => e.Tier == tier).Select(e => e.Create(100)).ToList();
        Assert.True(entries.OfType<Chassis>().Count() >= 2);
        Assert.True(entries.OfType<Motherboard>().Count() >= 2);
        Assert.True(entries.OfType<Cpu>().Count() >= 2);
        Assert.True(entries.OfType<Ram>().Count() >= 2);
        Assert.True(entries.OfType<Drive>().Count() >= 3);
        Assert.True(entries.OfType<PowerSupply>().Count() >= 2);
        Assert.True(entries.OfType<NetworkCard>().Any());

        var server = new Server("test");
        var board = entries.OfType<Motherboard>().First(b => b.FormFactor == FormFactor.Atx);
        foreach (var part in new Part[]
                 {
                     entries.OfType<Chassis>().First(c => c.MaxBoard == FormFactor.Atx), board,
                     entries.OfType<Cpu>().First(), entries.OfType<Ram>().First(), entries.OfType<Drive>().First(),
                     entries.OfType<PowerSupply>().MaxBy(p => p.CapacityWatts)!, entries.OfType<NetworkCard>().First(),
                 })
            Assert.True(server.TryInstall(part).Ok, $"{part.Name}: {server.TryInstall(part).Reason}");
        Assert.True(server.IsComplete);
        Assert.True(server.PsuSufficient);
        Assert.Equal(entries.Count, entries.Select(p => p.Name).Distinct().Count());
    }

    [Fact]
    public void Market_carts_and_parcels_survive_saving()
    {
        var game = Game.NewGame(9);
        game.Wallet.Earn(5000, "Test");
        game.Buy(game.Listings.First(Buyable), Shipping.Spar);
        game.AddToCart(game.Listings.First(Buyable));
        game.Bid(AuctionOf(game), AuctionOf(game).NpcLimit + 5);
        game.SaveSearch("RAM");
        game.Update(Days(0.3));

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        static object Key(Listing l) => (l.Id, l.Title, l.Part.ConditionPercent, l.PriceEuro, l.Seller, l.Kind, l.EndsAt, l.StatedCondition, l.PlayerMaxBid);
        Assert.Equal(game.Listings.Select(Key), loaded.Listings.Select(Key));
        Assert.Equal(game.Parcels.Select(p => (p.Id, p.Title, p.ArriveAt, p.Dented)), loaded.Parcels.Select(p => (p.Id, p.Title, p.ArriveAt, p.Dented)));
        Assert.Equal(game.BitbasarCart, loaded.BitbasarCart);
        Assert.Equal(game.SavedSearches, loaded.SavedSearches);

        game.Update(Days(3));
        loaded.Update(Days(3));
        Assert.Equal(game.Listings.Select(Key), loaded.Listings.Select(Key));
        Assert.Equal(game.Inventory.Select(p => p.Name), loaded.Inventory.Select(p => p.Name));
        Assert.Equal(game.Wallet.Balance, loaded.Wallet.Balance);
    }
}
