using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Stapeln (docs/features/server-assembly/design.md Regel 15, D-029).</summary>
public class StackingTests
{
    private static readonly Placement Floor = new(0, 0, 0, 0);

    /// <summary>Leerer Server frei auf dem Boden (ohne Teile darf man ihn tragen).</summary>
    private static Server FloorServer(Game game, string name)
    {
        var s = game.AddServer(name);
        Assert.True(game.PickUp(s).Ok);
        Assert.True(game.PutDown(s, Floor).Ok);
        return s;
    }

    private static GarageDevice Carry(Game game, string model)
    {
        var d = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Find(model)!));
        Assert.True(game.PickUpDevice(d).Ok);
        return d;
    }

    private static Server CarryServer(Game game, string name)
    {
        var s = game.AddServer(name);
        Assert.True(game.PickUp(s).Ok);
        return s;
    }

    [Fact]
    public void Flat_device_on_server_is_fine_but_a_server_on_a_desktop_switch_is_not()
    {
        var game = Game.NewGame(seed: 1);
        var server = FloorServer(game, "unten");
        var sw = Carry(game, "Weichensteller Weiche 8");
        Assert.True(game.StackOn(sw, server, Floor).Ok);
        Assert.Same(sw, game.TopOf(server));
        Assert.Equal(2, Game.StackLevel(sw));

        var other = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Weiche8));
        var top = CarryServer(game, "oben");
        var result = game.CanStack(top, other);
        Assert.False(result.Ok);
        Assert.Contains("kein Hocker", result.Reason);
    }

    [Fact]
    public void At_least_seventy_percent_must_rest_on_the_device_below()
    {
        var game = Game.NewGame(seed: 1);
        var bottom = FloorServer(game, "unten");
        var top = CarryServer(game, "oben");
        Assert.Equal(1, Game.OverlapShare(top, bottom, 0, 0, 0), 6);
        Assert.Equal(1, Game.OverlapShare(top, bottom, 180, 0, 0), 6);
        Assert.True(game.CanStack(top, bottom, offsetZ: 0.1).Ok);       // 0,38 / 0,48 ≈ 79 %
        var result = game.CanStack(top, bottom, offsetZ: 0.2);          // 0,28 / 0,48 ≈ 58 %
        Assert.False(result.Ok);
        Assert.Contains("58 %", result.Reason);
        Assert.True(game.PutDown(top, new Placement(2, 0, 0, 0)).Ok);
        // Quer gedreht liegt ein 19″-Gerät (0,44 × 0,30) auf einem Tower (0,22 × 0,48) nur halb auf.
        var rack = Carry(game, "Weichensteller Stellwerk 24");
        Assert.False(game.CanStack(rack, bottom).Ok);                      // 0,22 / 0,44 = 50 %
        Assert.True(game.CanStack(rack, bottom, relYawDegrees: 90).Ok);    // längs: 0,22 / 0,30 ≈ 73 %
    }

    [Fact]
    public void At_most_four_levels_and_top_edge_at_one_point_nine_metres()
    {
        var game = Game.NewGame(seed: 1);
        var below = (IStackable)FloorServer(game, "s1");
        for (var i = 2; i <= 3; i++)
        {
            var s = CarryServer(game, $"s{i}");
            Assert.True(game.StackOn(s, below, Floor).Ok);
            below = s;
        }
        Assert.Equal(1.5, Game.StackTopMeters(below), 6);
        var fourth = CarryServer(game, "s4");
        var tooHigh = game.CanStack(fourth, below);
        Assert.False(tooHigh.Ok); // 2,0 m
        Assert.Contains("Zu hoch", tooHigh.Reason);
        game.PutDown(fourth, Floor);

        var sw = Carry(game, "Weichensteller Weiche 8");
        Assert.True(game.StackOn(sw, below, Floor).Ok); // 4. Ebene: wackelt
        Assert.True(game.Wobbles(sw));
        var fifth = Carry(game, "Weichensteller Weiche 5");
        var result = game.CanStack(fifth, sw);
        Assert.False(result.Ok);
        Assert.Contains("4 Ebenen", result.Reason);
    }

    [Fact]
    public void Only_the_top_device_can_be_lifted()
    {
        var game = Game.NewGame(seed: 1);
        var bottom = FloorServer(game, "unten");
        var sw = Carry(game, "Weichensteller Weiche 8");
        Assert.True(game.StackOn(sw, bottom, Floor).Ok);
        var blocked = game.PickUp(bottom);
        Assert.False(blocked.Ok);
        Assert.Contains("Turm abbauen", blocked.Reason);
        Assert.True(game.PickUpDevice(sw).Ok);
        Assert.Null(sw.StackedOn);
        Assert.Null(game.TopOf(bottom));
        Assert.True(game.PutDownDevice(sw, Floor).Ok);
        Assert.True(game.PickUp(bottom).Ok);
    }

    [Fact]
    public void Stacked_running_devices_heat_the_server_below()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        var cpu = server.Cpus[0];
        var before = game.WearFactorOf(server, cpu);

        var desktop = Carry(game, "Weichensteller Weiche 8");
        Assert.True(game.StackOn(desktop, server, Floor).Ok); // flach im Regal auf dem Server
        Assert.False(game.HasStackHeat(server));              // Desktop-Geräte zählen nicht

        Assert.True(game.PickUpDevice(desktop).Ok);
        Assert.True(game.PutDownDevice(desktop, Floor).Ok);
        var drive = game.WearFactorOf(server, server.Drives[0]);
        var rack = Carry(game, "Weichensteller Stellwerk 24");
        Assert.True(game.StackOn(rack, server, Floor, relYawDegrees: 90).Ok);
        Assert.True(game.HasStackHeat(server));
        Assert.Equal(before * Tuning.StackHeatWearFactor, game.WearFactorOf(server, cpu), 6);
        Assert.Equal(drive, game.WearFactorOf(server, server.Drives[0]), 6); // Platten nicht
    }

    [Fact]
    public void In_the_shelf_only_a_flat_device_fits_on_a_server()
    {
        var game = Game.NewGame(seed: 1);
        var server = game.AddServer("regal"); // steht im Regal
        var top = CarryServer(game, "oben");
        Assert.Contains("flaches Gerät", game.CanStack(top, server).Reason);
        game.PutDown(top, Floor);
        var router = Carry(game, "Funkloch Turm 8");
        Assert.True(game.StackOn(router, server, Floor).Ok);
        var more = Carry(game, "Weichensteller Weiche 5");
        Assert.False(game.CanStack(more, router).Ok);
    }

    [Fact]
    public void Save_keeps_who_stands_on_whom()
    {
        var game = Game.NewGame(seed: 1);
        var bottom = FloorServer(game, "unten");
        var top = CarryServer(game, "oben");
        Assert.True(game.StackOn(top, bottom, new Placement(0, 0.5, 0, 0)).Ok);
        var sw = Carry(game, "Weichensteller Weiche 8");
        Assert.True(game.StackOn(sw, top, new Placement(0, 1.0, 0, 0)).Ok);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var lb = loaded.FindServer("unten")!;
        var lt = loaded.FindServer("oben")!;
        Assert.Same(lb, lt.StackedOn);
        Assert.Same(lt, loaded.DeviceById(sw.Id)!.StackedOn);
        Assert.Equal(3, Game.StackLevel(loaded.DeviceById(sw.Id)!));
    }
}
