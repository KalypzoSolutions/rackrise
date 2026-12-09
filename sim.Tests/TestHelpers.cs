using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Tests;

internal static class TestHelpers
{
    /// <summary>Start-Router, der sich nie aufhängt (gleiche Ports und Watt): für Tests, in denen es nicht ums Netz geht.</summary>
    public static Game StableRouter(Game game)
    {
        foreach (var router in game.Devices.Where(d => d.Kind == DeviceKind.Router))
        {
            router.Hardware = new NetworkDevice(NetworkCatalog.Kistchen4 with { HangsPerWeek = 0 });
            router.Password = "test-geheim"; // keine Standard-Passwort-Warnung im Wachhund (Netzwerk-Verwaltung Regel 2)
        }
        return game;
    }

    /// <summary>Baut den Startserver aus dem Inventar zusammen.</summary>
    /// <param name="stableRouter">false = echter Funkloch, der sich aufhängen kann (Speichern/Laden muss genau gleich weiterlaufen).</param>
    public static Server BuildStarterServer(Game game, string name = "kiste1", bool stableRouter = true)
    {
        if (stableRouter) StableRouter(game);
        var server = game.AddServer(name);
        foreach (var part in game.Inventory.ToList())
            Assert.True(game.InstallPart(server, part).Ok, $"Einbau von {part} fehlgeschlagen");
        return server;
    }

    /// <summary>Startserver an, System installiert.</summary>
    public static Server ReadyServer(Game game, string name = "kiste1", bool raid1 = false, bool stableRouter = true)
    {
        var server = BuildStarterServer(game, name, stableRouter);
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
