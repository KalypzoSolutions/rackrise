using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Tests;

internal static class TestHelpers
{
    /// <summary>Baut den Startserver aus dem Inventar zusammen.</summary>
    public static Server BuildStarterServer(Game game, string name = "kiste1")
    {
        var server = game.AddServer(name);
        foreach (var part in game.Inventory.ToList())
            Assert.True(game.InstallPart(server, part).Ok, $"Einbau von {part} fehlgeschlagen");
        return server;
    }

    /// <summary>Startserver an, System installiert.</summary>
    public static Server ReadyServer(Game game, string name = "kiste1", bool raid1 = false)
    {
        var server = BuildStarterServer(game, name);
        Assert.True(server.PowerOn().Ok);
        game.Terminal.Execute($"ssh {name}");
        game.Terminal.Execute(raid1 ? "install-os --raid1" : "install-os");
        game.Update(Tuning.InstallOsSeconds);
        Assert.True(server.OsInstalled);
        return server;
    }

    public static double Days(double days) => days * Tuning.RealSecondsPerDay;

    public static Server EmptyServerWithBoard(out Motherboard board)
    {
        var server = new Server("test");
        board = Catalog.Bastelbrett();
        Assert.True(server.TryInstall(Catalog.Blechkiste()).Ok);
        Assert.True(server.TryInstall(board).Ok);
        return server;
    }
}
