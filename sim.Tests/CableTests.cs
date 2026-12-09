using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>docs/features/server-assembly/design.md, Regel 13 (D-019): Kabel mit Platz und Verlauf.</summary>
public class CableTests
{
    private static readonly CablePoint[] Route = [new(0, 0, 0), new(1, 0, 0.5), new(1.5, 0, -1)];

    [Fact]
    public void Cable_goes_into_a_chosen_port_and_keeps_its_route_through_save_and_load()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        var strip = game.Devices.First(d => d.Kind == DeviceKind.PowerStrip);
        var router = game.Devices.First(d => d.Kind == DeviceKind.Router);
        Assert.NotNull(server.PowerPort); // Klick-Weg steckt automatisch
        game.DisconnectPower(server);
        game.DisconnectNetwork(server);
        Assert.False(server.IsPoweredOn);

        Assert.False(game.ConnectPower(server, new PortRef(router.Id, 0)).Ok); // Strom gehört nicht in den Router
        Assert.True(game.ConnectPower(server, new PortRef(strip.Id, 3), Route).Ok);
        Assert.True(game.ConnectNetwork(server, new PortRef(router.Id, 2), Route).Ok);
        Assert.False(game.IsPortFree(new PortRef(strip.Id, 3)));
        Assert.Same(server, game.PluggedInto(new PortRef(router.Id, 2)));

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var again = loaded.FindServer(server.Name)!;
        Assert.Equal(new PortRef(strip.Id, 3), again.PowerPort);
        Assert.Equal(new PortRef(router.Id, 2), again.NetworkPort);
        Assert.Equal(Route, again.PowerRoute);
        Assert.True(again.PowerConnected && again.NetworkConnected);
    }

    [Fact]
    public void Unplugging_the_strip_from_the_wall_kills_every_server_on_it()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        Assert.True(server.IsPoweredOn);
        var strip = game.Devices.First(d => d.Kind == DeviceKind.PowerStrip);
        Assert.Equal(new PortRef(Game.WallId, 1), strip.Uplink);

        game.UnplugDevice(strip);
        Assert.False(server.IsPoweredOn); // harter Ausfall
        Assert.False(server.PowerConnected);
        Assert.True(server.PowerPlugged); // das Kabel am Server steckt noch
        Assert.False(game.PowerOn(server).Ok);

        Assert.True(game.PlugDevice(strip, new PortRef(Game.WallId, 2)).Ok);
        Assert.True(server.PowerConnected);
    }

    [Fact]
    public void A_new_switch_needs_its_own_cable_to_the_router()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        var server = ReadyServer(game);
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        var sw = game.Devices.First(d => d.Kind == DeviceKind.Switch);
        var router = game.Devices.First(d => d.Kind == DeviceKind.Router);
        Assert.Null(sw.Uplink); // kommt ausgesteckt

        game.DisconnectNetwork(server);
        Assert.True(game.ConnectNetwork(server, new PortRef(sw.Id, 0)).Ok);
        Assert.False(server.NetworkConnected); // Switch hängt noch nirgends
        Assert.False(server.IsUp);

        Assert.False(game.PlugDevice(sw, new PortRef(sw.Id, 1)).Ok); // nicht in sich selbst
        Assert.True(game.PlugDevice(sw, new PortRef(router.Id, 3)).Ok);
        Assert.True(server.NetworkConnected);
    }

    [Fact]
    public void Daisy_chained_strips_work_but_no_circles()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        Assert.True(game.BuyEquipment(Equipment.PowerStrip).Ok);
        Assert.True(game.BuyEquipment(Equipment.PowerStrip).Ok);
        var strips = game.Devices.Where(d => d.Kind == DeviceKind.PowerStrip).ToList();
        Assert.True(game.PlugDevice(strips[1], new PortRef(strips[0].Id, 0)).Ok); // Leiste in Leiste
        Assert.True(game.PlugDevice(strips[2], new PortRef(strips[1].Id, 0)).Ok);
        Assert.True(strips[2].Live);

        game.UnplugDevice(strips[0]);
        Assert.False(game.PlugDevice(strips[0], new PortRef(strips[2].Id, 1)).Ok); // Kreis
        Assert.False(strips[2].Live);
    }

    [Fact]
    public void Picking_up_a_server_pulls_its_cables_and_frees_the_ports()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        var port = server.PowerPort!;
        server.PowerOff();
        Assert.True(game.PickUp(server).Ok);
        Assert.Null(server.PowerPort);
        Assert.Null(server.NetworkPort);
        Assert.True(game.IsPortFree(port));
    }

    [Fact]
    public void Old_saves_get_every_cable_plugged_automatically()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        var server = ReadyServer(game);
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        // Spielstand Version 6 nachstellen: keine Plätze, keine Uplinks
        var json = game.ToSaveJson().Replace("\"Version\": 7", "\"Version\": 6");
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        node["Version"] = 6;
        foreach (var s in node["Servers"]!.AsArray()) { s!["PowerPort"] = null; s["NetworkPort"] = null; }
        foreach (var d in node["Garage"]!["Devices"]!.AsArray()) d!["Uplink"] = null;

        var loaded = Game.FromSaveJson(node.ToJsonString());
        var again = loaded.FindServer(server.Name)!;
        Assert.True(again.IsPoweredOn);
        Assert.NotNull(again.PowerPort);
        Assert.NotNull(again.NetworkPort);
        Assert.All(loaded.Devices.Where(d => d.Kind != DeviceKind.Router), d => Assert.NotNull(d.Uplink));
        Assert.All(loaded.Devices, d => Assert.True(d.Live));
    }
}
