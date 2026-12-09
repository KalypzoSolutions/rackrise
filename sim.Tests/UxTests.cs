using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>UX-Update: halbfertige Server tragen, umbenennen, apt mit mehreren Paketen, Bereitstellen vorab prüfen.</summary>
public class UxTests
{
    private static Contract Waiting(Game game, Product product)
    {
        var inquiry = new Inquiry("Test", product, "Hallo");
        game.AddInquiry(inquiry);
        return game.AcceptInquiry(inquiry);
    }

    [Fact]
    public void Half_built_server_can_be_carried_off_the_bench_and_finished_later()
    {
        var game = Game.NewGame(seed: 1);
        var first = game.StartServerOnWorkbench().Value!;
        var chassis = game.Inventory.OfType<Chassis>().First();
        Assert.True(game.InstallPart(first, chassis).Ok);
        Assert.True(game.InstallPart(first, game.Inventory.OfType<Motherboard>().First()).Ok);
        Assert.False(first.IsComplete);

        Assert.True(game.PickUp(first).Ok);
        Assert.True(game.PutDown(first, new Placement(1, 0, 1, 0)).Ok);
        Assert.Null(game.WorkbenchServer);
        Assert.True(game.StartServerOnWorkbench().Ok); // Werkbank frei für den nächsten

        // Board/CPU gehen weiter nur an der Werkbank (Regel 14).
        var cpu = game.Inventory.OfType<Cpu>().First();
        Assert.False(game.InstallPart(first, cpu, handsOn: true).Ok);
        Assert.False(game.PowerOn(first).Ok);
    }

    [Fact]
    public void Plug_in_connects_whatever_is_missing()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        game.DisconnectPower(server);
        game.DisconnectNetwork(server);
        Assert.True(game.PlugIn(server).Ok);
        Assert.True(server.PowerPlugged && server.NetworkPlugged);
        Assert.False(game.PlugIn(server).Ok);
        Assert.Equal([], game.SetupPackages(server).Except([Tuning.MonitoringPackage]));
    }

    [Fact]
    public void Rename_moves_forwards_and_alerts_and_survives_save()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        game.Allow(443, server.Name);
        Assert.False(game.RenameServer(server, "Kaputt Name!").Ok);
        Assert.True(game.RenameServer(server, "web-01").Ok);
        Assert.Equal("web-01", server.Name);
        Assert.Same(server, game.FindServer("web-01"));
        Assert.Contains(new PortForward(443, "web-01"), game.Router!.Forwards);

        var second = game.AddServer("kiste9");
        Assert.False(game.RenameServer(second, "web-01").Ok);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.NotNull(loaded.FindServer("web-01"));
    }

    [Fact]
    public void Hostnamectl_renames_the_current_server()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        game.Terminal.Execute("hostnamectl set-hostname db1");
        Assert.Equal("db1", server.Name);
        Assert.StartsWith("root@db1", game.Terminal.Prompt);
        Assert.Contains("db1", game.Terminal.Execute("hostnamectl"));
    }

    [Fact]
    public void Apt_installs_several_packages_in_one_job()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        var output = game.Terminal.Execute("apt install nginx mariadb");
        Assert.Contains("nginx, mariadb", output);
        Assert.Contains("E: Could not get lock", game.Terminal.Execute("apt install docker"));
        game.Update(Tuning.AptInstallSeconds * 2 + 1);
        Assert.True(server.IsServiceRunning("nginx"));
        Assert.True(server.IsServiceRunning("mariadb"));
        Assert.Contains("already", game.Terminal.Execute("apt install nginx"));
        Assert.Contains("Unable to locate", game.Terminal.Execute("apt install nginx quatsch"));
    }

    [Fact]
    public void Can_provision_explains_and_best_server_picks_one_that_fits()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        var web = Waiting(game, Product.Webhosting);
        Assert.Contains("Dienste", game.CanProvision(web, server).Reason);
        Assert.Null(game.BestServerFor(web));
        Assert.True(game.FitsExceptServices(web, server));
        Assert.Equal(["nginx", "mariadb"], game.MissingServices(web.Product, server));

        game.Terminal.Execute("apt install nginx mariadb");
        game.Update(Tuning.AptInstallSeconds * 2 + 1);
        Assert.True(game.CanProvision(web, server).Ok);
        Assert.Same(server, game.BestServerFor(web));
        Assert.Equal(ContractStatus.WaitingForProvisioning, web.Status); // Prüfen ändert nichts
        Assert.Contains(server, game.ServersWithRoomFor(Product.MiniVps));

        var off = game.AddServer("aus");
        Assert.Contains("aus", game.CanProvision(web, off).Reason);
    }
}
