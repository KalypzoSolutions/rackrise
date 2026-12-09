using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Lagerregal, Ausbauen mit einem Klick, Packpferd.</summary>
public class StorageTests
{
    private static Server OnBench(Game game)
    {
        var server = BuildStarterServer(game);
        Assert.True(game.PickUp(server).Ok);
        Assert.True(game.PutOnWorkbench(server).Ok);
        return server;
    }

    [Fact]
    public void Servers_can_be_stored_and_taken_out_again_and_survive_a_save()
    {
        var game = Game.NewGame(seed: 1);
        var server = BuildStarterServer(game);
        Assert.False(game.StoreServer(server).Ok); // nicht getragen
        Assert.True(game.PickUp(server).Ok);
        Assert.True(game.StoreServer(server).Ok);
        Assert.Equal(ServerLocation.Storage, server.Location);
        Assert.Equal(0, server.RackSlot);
        Assert.False(server.IsPlaced);
        Assert.False(game.ConnectPower(server).Ok);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var again = loaded.FindServer("kiste1")!;
        Assert.Equal(ServerLocation.Storage, again.Location);
        Assert.Equal(0, again.RackSlot);
        Assert.True(loaded.PickUp(again).Ok);
        Assert.Null(again.RackSlot);
    }

    [Fact]
    public void Stored_monitored_server_raises_no_alert_and_servers_with_customers_stay_out()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        game.Terminal.Execute("apt install " + Tuning.MonitoringPackage);
        game.Update(Tuning.AptInstallSeconds + 1);
        Assert.True(Game.IsMonitored(server));
        server.PowerOff();
        Assert.True(game.PickUp(server).Ok);
        Assert.True(game.StoreServer(server).Ok);
        game.Update(60);
        Assert.DoesNotContain(game.Alerts, a => a.Server == server.Name && a.Critical);

        var second = Game.NewGame(seed: 2);
        var busy = ReadyServer(second);
        var inquiry = new Customers.Inquiry("Test", Customers.Product.MiniVps, "Hallo");
        second.AddInquiry(inquiry);
        Assert.True(second.Provision(second.AcceptInquiry(inquiry), busy).Ok);
        busy.PowerOff();
        Assert.True(second.PickUp(busy).Ok);
        Assert.False(second.StoreServer(busy).Ok);
    }

    [Fact]
    public void Storage_shelf_is_full_after_six_servers()
    {
        var game = Game.NewGame(seed: 1);
        for (var i = 0; i < Tuning.StorageServerSlots; i++)
        {
            var s = game.AddServer($"lager{i}");
            Assert.True(game.PickUp(s).Ok);
            Assert.True(game.StoreServer(s).Ok);
        }
        var extra = game.AddServer("zuviel");
        Assert.True(game.PickUp(extra).Ok);
        Assert.False(game.StoreServer(extra).Ok);
    }

    [Fact]
    public void Strip_board_takes_cpu_ram_and_nic_with_it_and_opens_the_case()
    {
        var game = Game.NewGame(seed: 1);
        var server = OnBench(game);
        var board = server.Board!;
        var expected = server.Cpus.Count + server.RamModules.Count + (server.Nic is null ? 0 : 1) + 1;
        Assert.True(game.StripSeconds(server, board) > 0);
        var before = game.Inventory.Count;

        var r = game.StripPart(server, board);
        Assert.True(r.Ok, r.Reason);
        Assert.Null(server.Board);
        Assert.Empty(server.Cpus);
        Assert.Equal(before + expected, game.Inventory.Count);
        Assert.False(server.SidePanelOn);
    }

    [Fact]
    public void Strip_chassis_empties_the_whole_server_into_storage()
    {
        var game = Game.NewGame(seed: 1);
        var server = OnBench(game);
        var parts = server.Parts.Count();
        var value = Game.StripValue(server);
        Assert.True(value > 0);

        var r = game.StripPart(server, server.Chassis!);
        Assert.True(r.Ok, r.Reason);
        Assert.Equal(parts, game.Inventory.Count);
        Assert.Null(game.WorkbenchServer); // leere Werkbank
    }

    [Fact]
    public void Strip_on_site_only_works_for_parts_allowed_there()
    {
        var game = Game.NewGame(seed: 1);
        var server = BuildStarterServer(game);
        Assert.False(game.StripPart(server, server.Board!).Ok);
        Assert.NotNull(server.Board); // nichts angefasst
        Assert.True(server.SidePanelOn);
        var ram = server.RamModules[0];
        Assert.True(game.StripPart(server, ram).Ok);
        Assert.Contains(ram, game.Inventory);
    }

    [Fact]
    public void Packpferd_sells_everything_at_list_price_from_day_one()
    {
        var game = Game.NewGame(seed: 1);
        Assert.False(game.DealerOpen);
        var entry = Game.PackpferdOffers.First(e => e.Tier == PartTier.Neu);
        var money = game.Wallet.Balance;
        var r = game.BuyPackpferd(entry);
        Assert.True(r.Ok, r.Reason);
        var price = Catalog.ListPrice(entry);
        Assert.Equal(money - price - Game.PackpferdShippingEuro(false, price), game.Wallet.Balance);
        var parcel = game.Parcels.Last();
        Assert.Equal(Shop.Packpferd, parcel.Shop);
        Assert.Equal(Game.MorningOf(game.Clock.Day + Tuning.PackpferdStandardDays), parcel.ArriveAt, 5);

        game.Update(Days(3));
        Assert.True(parcel.Delivered);
        Assert.Contains(game.Inventory, p => p.Name == entry.Name);
    }
}
