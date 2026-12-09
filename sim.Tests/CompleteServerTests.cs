using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Listenpreise (Hardware-Katalog Abschnitt 7 Regel 5) und Komplettserver (Gebrauchtmarkt Regel 13, D-027).</summary>
public class CompleteServerTests
{
    private static List<Listing> CompleteListings(int seeds = 40) =>
        Enumerable.Range(0, seeds).SelectMany(seed => Game.NewGame((ulong)seed).Listings).Where(l => l.CompleteServer).ToList();

    /// <summary>Spiel mit einem kaufbaren Komplettserver-Inserat (Festpreis, versendbar).</summary>
    private static (Game Game, Listing Listing) GameWith(Func<Listing, bool> want)
    {
        for (ulong seed = 0; seed < 400; seed++)
        {
            var game = Game.NewGame(seed);
            var l = game.Listings.FirstOrDefault(l => l.CompleteServer && l.Kind == ListingKind.FixedPrice && !l.PickupOnly && l.GoneAt is null && want(l));
            if (l is null) continue;
            game.Wallet.Earn(10000, "Test");
            return (game, l);
        }
        throw new InvalidOperationException("Kein passendes Inserat gefunden.");
    }

    private static Server BuyAndDeliver(Game game, Listing listing)
    {
        var before = game.Servers.ToList();
        Assert.True(game.Buy(listing).Ok);
        game.Update(Days(5));
        return game.Servers.Except(before).Single();
    }

    [Fact]
    public void List_price_is_market_value_times_stage_factor_with_a_minimum()
    {
        Assert.Equal(150m, Catalog.ListPrice(Catalog.Find("Rechenknecht Q4")!)); // 30 € × 5
        Assert.Equal(80m, Tuning.ListPrice(10m, "1", Tuning.MinListCpu));       // 50 € < Mindestpreis CPU
        Assert.Equal(Catalog.ListPrice(Catalog.Find("Rechenknecht Q4")!), Game.DealerPrice(Catalog.Find("Rechenknecht Q4")!));
        // Bitbasar bleibt beim Marktwert: Neuware dort kostet höchstens Marktwert × Wucher-Faktor.
        Assert.True(Catalog.Find("Rechenknecht Q4")!.BasePriceEuro < 150m);
    }

    [Fact]
    public void About_eight_percent_of_listings_are_complete_servers()
    {
        var all = Enumerable.Range(0, 40).SelectMany(seed => Game.NewGame((ulong)seed).Listings).ToList();
        var share = 100.0 * all.Count(l => l.CompleteServer) / all.Count;
        Assert.InRange(share, 4, 12);
    }

    [Fact]
    public void Complete_servers_are_compatible_and_cheaper_than_the_parts()
    {
        var listings = CompleteListings();
        Assert.NotEmpty(listings);
        foreach (var l in listings)
        {
            var probe = new Server("probe");
            foreach (var p in l.Parts) Assert.True(probe.TryInstall(p).Ok, $"{l.Title}: {p.Name} passt nicht");
            Assert.NotNull(probe.Chassis);
            Assert.NotNull(probe.Board);
            Assert.NotEmpty(probe.Cpus);
            Assert.All(l.Parts, p => Assert.InRange(p.ConditionPercent, Tuning.CompleteConditionMin, Tuning.CompleteConditionMax));
            // Ausschlacht-Faktor ≤ 0,8: Wert unter der Summe der Teile × Zustand
            Assert.True(l.ValueEuro <= l.ListedParts.Sum(p => p.PriceEuro * p.ConditionPercent) / 100m * 0.8m + 0.01m);
            if (l.Missing is not null) Assert.Contains(l.Missing, l.Title);
        }
        Assert.Contains(listings, l => l.Missing is not null);
    }

    [Fact]
    public void Low_star_sellers_only_give_a_rough_description()
    {
        var listings = CompleteListings();
        Assert.All(listings.Where(l => l.Stars >= 4), l => Assert.True(l.ShowsPartList));
        var rough = listings.Where(l => l.Stars < 4).ToList();
        Assert.NotEmpty(rough);
        Assert.All(rough, l => { Assert.False(l.ShowsPartList); Assert.Contains("Kerne", l.Rough); });
    }

    [Fact]
    public void Buying_delivers_a_closed_server_without_system_that_can_be_salvaged()
    {
        var (game, listing) = GameWith(l => !l.Untested && l.Stars < 4 && l.Missing is null);
        var server = BuyAndDeliver(game, listing);
        Assert.Contains(game.Parcels, p => p.CompleteServer);
        Assert.False(server.OsInstalled);
        Assert.True(server.IsClosed);
        Assert.False(server.PartsRevealed);
        Assert.Equal(listing.Parts.Count, server.Parts.Count());

        // Aufschrauben an der Werkbank deckt auf; alle Teile lassen sich ausbauen.
        Assert.True(game.PickUp(server).Ok);
        Assert.True(game.PutOnWorkbench(server).Ok);
        Assert.True(server.PartsRevealed);
        var stock = game.Inventory.Count;
        // Von außen nach innen: Platten, Karten, Netzteil, RAM, CPU, zuletzt das Board.
        foreach (var part in server.Parts.Where(p => p is not Chassis).OrderBy(p => p is Motherboard ? 2 : p is Cpu ? 1 : 0).ToList())
            Assert.True(game.RemovePart(server, part).Ok, part.Name);
        Assert.True(game.Inventory.Count > stock);
    }

    [Fact]
    public void Untested_complete_servers_have_broken_parts_sometimes()
    {
        var broken = 0;
        for (var i = 0; i < 6; i++)
        {
            var (game, listing) = GameWith(l => l.Untested && l.Id % 6 == i % 6 || l.Untested && i > 3);
            var server = BuyAndDeliver(game, listing);
            broken += server.Parts.Count(p => p.IsBroken);
        }
        Assert.True(broken > 0);
    }

    [Fact]
    public void Old_data_shows_on_first_power_on_and_wipe_removes_it()
    {
        var (game, listing) = GameWith(l => l.Unwiped && !l.Untested && l.Missing is null);
        StableRouter(game);
        var server = BuyAndDeliver(game, listing);
        Assert.NotNull(server.OldData);
        Assert.True(game.PickUp(server).Ok);
        Assert.True(game.PlaceInRack(server, FreeSlot(game)).Ok);
        var plugged = game.ConnectPower(server);
        Assert.True(plugged.Ok, plugged.Reason);
        Assert.True(game.ConnectNetwork(server).Ok);
        var power = game.PowerOn(server);
        Assert.True(power.Ok, power.Reason);
        Assert.Contains($"olddata:{server.Name}", game.SentTips);

        game.Update(Days(0.01)); // booten
        var term = game.Terminal;
        Assert.Contains("Rettungssystem", term.Execute($"ssh {server.Name}"));
        Assert.Contains("altplatte", term.Execute("ls /mnt"));
        Assert.Contains("Vorbesitzer", term.Execute("cat /mnt/altplatte/FUND.txt"));
        Assert.Contains("Wiping", term.Execute("wipe"));
        game.Update(Days(Tuning.WipeGameMinutes / (24 * 60) * 1.5));
        Assert.Null(server.OldData);
        Assert.Contains("nothing to wipe", term.Execute("wipe"));
    }

    [Fact]
    public void Complete_server_listing_and_server_state_survive_save()
    {
        var (game, listing) = GameWith(l => l.Unwiped && l.Stars < 4);
        var copy = Game.FromSaveJson(game.ToSaveJson());
        var l = copy.Listings.Single(x => x.Id == listing.Id);
        Assert.True(l.CompleteServer);
        Assert.Equal(listing.Rough, l.Rough);
        Assert.Equal(listing.Missing, l.Missing);
        Assert.Equal(listing.BonusIndex, l.BonusIndex);
        Assert.True(l.Unwiped);

        var server = BuyAndDeliver(game, listing);
        var loaded = Game.FromSaveJson(game.ToSaveJson()).FindServer(server.Name)!;
        Assert.False(loaded.PartsRevealed);
        Assert.Equal(server.OldData, loaded.OldData);
    }

    private static int FreeSlot(Game game) =>
        Enumerable.Range(0, Tuning.ShelfSlots).First(i => !game.Servers.Any(s => s.Location == ServerLocation.Rack && s.RackSlot == i));
}
