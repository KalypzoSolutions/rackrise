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

    [Fact]
    public void New_game_offers_eight_old_listings_with_condition_and_fair_prices()
    {
        var game = Game.NewGame(1);
        Assert.Equal(8, game.Listings.Count);
        foreach (var l in game.Listings)
        {
            var entry = EntryOf(l);
            Assert.Equal(PartTier.Alt, entry.Tier);
            Assert.InRange(l.Part.ConditionPercent, 30, 95);
            var fair = entry.BasePriceEuro * l.Part.ConditionPercent / 100m;
            Assert.InRange(l.PriceEuro, Math.Max(1, decimal.Floor(fair * 0.7m)), decimal.Ceiling(fair * 1.3m));
        }
    }

    [Fact]
    public void Condition_covers_thirty_to_ninety_five_percent()
    {
        var game = Game.NewGame(11);
        var conditions = new List<int>();
        for (var day = 0; day < 40; day++)
        {
            conditions.AddRange(game.Listings.Select(l => l.Part.ConditionPercent));
            game.Update(Days(1));
        }
        Assert.Equal(30, conditions.Min());
        Assert.Equal(95, conditions.Max());
    }

    [Fact]
    public void Sellers_and_texts_are_spread_evenly()
    {
        var game = Game.NewGame(12);
        var sellers = new List<string>();
        for (var day = 0; day < 60; day++)
        {
            sellers.AddRange(game.Listings.Select(l => l.Seller));
            game.Update(Days(1));
        }
        var counts = sellers.GroupBy(s => s).Select(g => g.Count()).ToList();
        Assert.Equal(MarketPool.Sellers.Length, counts.Count);
        Assert.True(counts.Max() < sellers.Count / MarketPool.Sellers.Length * 2, $"ungleich verteilt: {string.Join(",", counts)}");
    }

    [Fact]
    public void Listings_are_replaced_every_morning_at_eight()
    {
        var game = Game.NewGame(2);
        var first = game.Listings.Select(l => l.Id).ToList();
        game.Update(EightOClock - 0.1);
        Assert.Equal(first, game.Listings.Select(l => l.Id));
        game.Update(0.2);
        Assert.Equal(8, game.Listings.Count);
        Assert.Empty(game.Listings.Select(l => l.Id).Intersect(first));
    }

    [Fact]
    public void Newer_generations_unlock_with_reputation()
    {
        static HashSet<PartTier> TiersSeen(int reputation)
        {
            var game = Game.NewGame(3);
            game.Reputation.Change(reputation - game.Reputation.Value);
            var seen = new HashSet<PartTier>();
            for (var day = 0; day < 15; day++)
            {
                game.Update(Days(1));
                foreach (var l in game.Listings) seen.Add(EntryOf(l).Tier);
            }
            return seen;
        }
        Assert.Equal([PartTier.Alt], TiersSeen(19));
        Assert.Equal([PartTier.Alt, PartTier.Mittel], TiersSeen(20).Order());
        Assert.Equal([PartTier.Alt, PartTier.Mittel, PartTier.Neu], TiersSeen(45).Order());
    }

    [Fact]
    public void Bought_parts_cost_money_and_arrive_next_morning()
    {
        var game = Game.NewGame(4);
        var listing = game.Listings[0];
        var cash = game.Wallet.Balance;
        var inventory = game.Inventory.Count;

        Assert.True(game.Buy(listing).Ok);
        Assert.Equal(cash - listing.PriceEuro, game.Wallet.Balance);
        Assert.DoesNotContain(listing, game.Listings);
        Assert.Single(game.Deliveries);

        game.Update(Days(1) + EightOClock - 0.1); // Tag 2, kurz vor 08:00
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
        var listing = game.Listings.First(l => l.PriceEuro > 1);
        Assert.Contains("Dispo", game.Buy(listing).Reason);
        Assert.Contains(listing, game.Listings);
    }

    [Fact]
    public void Offers_of_ninety_percent_are_always_accepted_at_the_offer()
    {
        for (ulong seed = 0; seed < 20; seed++)
        {
            var game = Game.NewGame(seed);
            var listing = game.Listings.MaxBy(l => l.PriceEuro)!;
            var offer = decimal.Ceiling(listing.PriceEuro * 0.9m);
            var cash = game.Wallet.Balance;
            Assert.Equal(HaggleOutcome.Accepted, game.Haggle(listing, offer).Outcome);
            Assert.Equal(cash - offer, game.Wallet.Balance);
        }
    }

    [Fact]
    public void Offers_below_seventy_percent_insult_the_seller_and_the_listing_is_gone()
    {
        var game = Game.NewGame(6);
        var listing = game.Listings.MaxBy(l => l.PriceEuro)!;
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
            var listing = game.Listings.MaxBy(l => l.PriceEuro)!;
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
    public void Dealer_opens_at_reputation_thirty_and_sells_new_parts_at_plus_forty_percent()
    {
        var game = Game.NewGame(8);
        var entry = Catalog.Find("Rechenknecht Q4")!;
        game.Reputation.Change(29 - game.Reputation.Value);
        Assert.False(game.DealerOpen);
        Assert.False(game.BuyNew(entry).Ok);

        game.Reputation.Change(1);
        Assert.True(game.DealerOpen);
        Assert.Contains(entry, game.DealerOffers);
        Assert.DoesNotContain(game.DealerOffers, e => e.Tier == PartTier.Neu);
        var cash = game.Wallet.Balance;
        Assert.True(game.BuyNew(entry).Ok);
        Assert.Equal(cash - 42m, game.Wallet.Balance); // 30 € × 1,4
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
    public void Market_and_deliveries_survive_saving()
    {
        var game = Game.NewGame(9);
        game.Buy(game.Listings[0]);
        game.Haggle(game.Listings[0], decimal.Round(game.Listings[0].PriceEuro * 0.8m, 0));

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(game.Listings.Select(l => (l.Id, l.Part.Name, l.Part.ConditionPercent, l.PriceEuro, l.Seller, l.Haggled)),
            loaded.Listings.Select(l => (l.Id, l.Part.Name, l.Part.ConditionPercent, l.PriceEuro, l.Seller, l.Haggled)));
        Assert.Equal(game.Deliveries.Select(d => (d.Part.Name, d.ArrivesOnDay)), loaded.Deliveries.Select(d => (d.Part.Name, d.ArrivesOnDay)));

        game.Update(Days(2));
        loaded.Update(Days(2));
        Assert.Equal(game.Listings.Select(l => (l.Id, l.Part.Name, l.PriceEuro)), loaded.Listings.Select(l => (l.Id, l.Part.Name, l.PriceEuro)));
        Assert.Equal(game.Inventory.Select(p => p.Name), loaded.Inventory.Select(p => p.Name));
    }
}
