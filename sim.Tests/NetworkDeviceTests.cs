using System.Text.Json.Nodes;
using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Netzwerkgeräte (docs/features/hardware-catalog/design.md Abschnitt 10, D-029).</summary>
public class NetworkDeviceTests
{
    private static GarageDevice Router(Game game) => game.Devices.First(d => d.Kind == DeviceKind.Router);

    [Fact]
    public void Catalog_has_twelve_models_with_list_prices()
    {
        Assert.Equal(12, NetworkCatalog.Models.Count);
        Assert.Equal(5, NetworkCatalog.Models.Count(m => m.Kind == DeviceKind.Router));
        Assert.Equal("Funkloch Kistchen 4", NetworkCatalog.Kistchen4.Name);
        Assert.Equal("Weichensteller Weiche 8", NetworkCatalog.Weiche8.Name);
        Assert.Equal(75m, NetworkCatalog.Weiche8.ListPriceEuro);                         // 15 × 5
        Assert.Equal(270m, NetworkCatalog.Find("Weichensteller Stellwerk 24")!.ListPriceEuro); // 90 × 3
        Assert.Equal(360m, NetworkCatalog.Find("Weichensteller Stellwerk 48")!.ListPriceEuro); // 180 × 2
        Assert.Equal(3250m, NetworkCatalog.Find("Knotenpunkt Kernweiche 32Q")!.ListPriceEuro);  // 2500 × 1,3
        Assert.Equal(52, NetworkCatalog.Find("Weichensteller Stellwerk 48")!.Ports);
        Assert.All(NetworkCatalog.Models.Where(m => m.Form == DeviceForm.Rack19), m => Assert.NotEqual("1", m.Stage)); // 19″ ab Stufe 2
        Assert.All(NetworkCatalog.Models.Where(m => m.Maker != "Funkloch"), m => Assert.Equal(0, m.HangsPerWeek));
        Assert.All(NetworkCatalog.Models.Where(m => m.Maker == "Knotenpunkt" || m.Model.StartsWith("Stellwerk")),
            m => Assert.True(m.Managed || m.Kind == DeviceKind.Router));
    }

    [Fact]
    public void New_game_starts_with_kistchen_4_and_ports_come_from_the_models()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        Assert.Equal("Funkloch Kistchen 4", Router(game).Name);
        Assert.Equal("router1", Router(game).HostName);
        Assert.Equal(Game.InternetPort, Router(game).Uplink);
        Assert.Equal(4, game.NetworkPorts);
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        var sw = game.Devices.Single(d => d.Kind == DeviceKind.Switch);
        Assert.Equal("Weichensteller Weiche 8", sw.Name);
        Assert.Equal("switch1", sw.HostName);
        Assert.Equal(12, game.NetworkPorts);
    }

    [Fact]
    public void Device_watts_count_for_power_and_loud_devices_for_noise()
    {
        var game = Game.NewGame(seed: 1);
        Assert.Equal(Tuning.AdminPcWatts + 8, game.TotalWatts);
        Assert.Equal(0, game.NoiseLevel);
        var loud = new NetworkDevice(NetworkCatalog.Find("Knotenpunkt Kernweiche 48X")!);
        var quiet = new NetworkDevice(NetworkCatalog.Find("Weichensteller Stellwerk 24")!);
        game.ReceiveDevice(loud);
        game.ReceiveDevice(quiet);
        Assert.Equal(Tuning.AdminPcWatts + 8 + 120 + 25, game.TotalWatts);
        Assert.Equal(1, game.NoiseLevel);
    }

    [Fact]
    public void Funkloch_hangs_about_once_a_week_and_takes_servers_offline_until_restarted()
    {
        var hangs = 0;
        const int runs = 100;
        for (ulong seed = 0; seed < runs; seed++)
        {
            var game = Game.NewGame(seed);
            game.Update(Days(Tuning.DaysPerWeek));
            if (Router(game).Hung) hangs++;
        }
        // Mindestens einmal in einer Woche: 1 − e^−1 ≈ 63 %
        Assert.InRange(hangs * 100.0 / runs, 50, 76);

        var g = Game.NewGame(seed: 5);
        var server = ReadyServer(g, stableRouter: false);
        for (var i = 0; i < 1000 && !Router(g).Hung; i++) g.Update(Tuning.RealSecondsPerDay / 24);
        Assert.True(Router(g).Hung);
        Assert.False(server.IsUp);
        Assert.False(Router(g).Live);
        Assert.True(g.RestartDevice(Router(g)).Ok);
        Assert.True(server.IsUp);
    }

    [Fact]
    public void Knotenpunkt_never_hangs_and_turm_hangs_half_as_often()
    {
        var turm = NetworkCatalog.Find("Funkloch Turm 8")!;
        Assert.Equal(0.5, turm.HangsPerWeek);
        var game = Game.NewGame(seed: 2);
        Router(game).Hardware = new NetworkDevice(NetworkCatalog.Find("Knotenpunkt Kantenrouter K1")!);
        game.Update(Days(30));
        Assert.False(Router(game).Hung);
    }

    [Fact]
    public void Network_devices_wear_at_half_the_psu_rate()
    {
        var game = StableRouter(Game.NewGame(seed: 1));
        game.Update(Days(10));
        Assert.Equal(100 - Tuning.WearPsuPerDay * Tuning.NetworkWearFactor * 10, Router(game).Hardware!.Condition, 3);
    }

    [Fact]
    public void Broken_switch_takes_everything_behind_offline_and_a_dead_port_only_its_cable()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        var sw = game.Devices.Single(d => d.Kind == DeviceKind.Switch);
        Assert.True(game.PlugDevice(sw, new PortRef(Router(game).Id, 0)).Ok);
        var a = ReadyServer(game, "a");
        game.Inventory.AddRange(Catalog.StarterKit());
        var b = ReadyServer(game, "b");
        game.DisconnectNetwork(a);
        game.DisconnectNetwork(b);
        Assert.True(game.ConnectNetwork(a, new PortRef(sw.Id, 0)).Ok);
        Assert.True(game.ConnectNetwork(b, new PortRef(sw.Id, 1)).Ok);
        Assert.True(a.IsUp && b.IsUp);

        sw.DeadPorts.Add(0); // wie RollNetworkFailures
        game.RefreshLinks();
        Assert.False(a.IsUp);
        Assert.True(b.IsUp);

        sw.Hardware!.Condition = 0;
        for (var day = 0; day < 3 && !sw.IsBroken; day++) game.Update(Days(1));
        Assert.True(sw.IsBroken);
        Assert.False(b.IsUp);
        Assert.Equal(0, game.NetworkWatts - Router(game).Model!.Watts); // kaputt = kein Strom
    }

    [Fact]
    public void Router_alert_in_the_watchdog_needs_monitoring()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game, stableRouter: false);
        game.Terminal.Execute("apt install node-exporter");
        game.Update(Tuning.AptInstallSeconds + 1);
        Assert.True(Game.IsMonitored(server));
        Router(game).Hung = true;
        game.Update(1);
        Assert.Contains(game.Alerts, a => a.Text.StartsWith("Router antwortet nicht") && a.Critical);
    }

    [Fact]
    public void Switch_status_works_only_for_managed_switches()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        var server = ReadyServer(game);
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        var terminal = game.Terminal;
        terminal.Execute("exit");
        Assert.Contains("unmanaged", terminal.Execute("switch status switch1"));
        Assert.Contains("router1", terminal.Execute("switch status"));
        Assert.Contains("no such device", terminal.Execute("switch status nix"));

        var managed = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Find("Weichensteller Stellwerk 24")!));
        Assert.True(game.PlugDevice(managed, new PortRef(Router(game).Id, 1)).Ok);
        game.DisconnectNetwork(server);
        Assert.True(game.ConnectNetwork(server, new PortRef(managed.Id, 4)).Ok);
        var output = terminal.Execute($"switch status {managed.HostName}");
        Assert.Contains("1/24 ports up", output);
        Assert.Contains("   5  up     yes      kiste1", output);
        Assert.True(game.PortStatuses(managed)[4].Traffic);
    }

    [Fact]
    public void Bitbasar_has_about_ten_percent_network_listings_and_sometimes_a_bundle()
    {
        var listings = Enumerable.Range(0, 10).SelectMany(s => Game.NewGame((ulong)s).Listings).ToList();
        var network = listings.Count(l => l.Part is NetworkDevice);
        Assert.InRange(network * 100.0 / listings.Count, 6, 14);
        var bundle = listings.First(l => l.Parts.Count == 2 && l.Parts.All(p => p is NetworkDevice));
        Assert.Contains("Switch + Router", bundle.Title);
        Assert.Equal(DeviceKind.Router, ((NetworkDevice)bundle.Parts[0]).Model.Kind);
        Assert.Equal(DeviceKind.Switch, ((NetworkDevice)bundle.Parts[1]).Model.Kind);
    }

    [Fact]
    public void Blechbude_sells_stage_one_to_three_at_list_price_and_delivers_next_to_the_gate()
    {
        var game = Game.NewGame(seed: 1);
        game.Reputation.Restore(100);
        game.Wallet.Earn(5000, "Test");
        var devices = game.DealerOffers.Where(e => e.Create(100) is NetworkDevice).ToList();
        Assert.Equal(9, devices.Count); // Stufe 1–3, ohne E1/E2
        var stellwerk = devices.Single(e => e.Name == "Weichensteller Stellwerk 24");
        Assert.Equal(270m, Game.DealerPrice(stellwerk));
        Assert.True(game.AddToCart(stellwerk).Ok);
        Assert.True(game.CheckoutBlechbude(Shipping.Courier).Ok);
        game.Update(Days(1));
        var delivered = game.Devices.Single(d => d.Name == "Weichensteller Stellwerk 24");
        Assert.Null(delivered.Uplink);
        Assert.DoesNotContain(game.Inventory, p => p is NetworkDevice);
    }

    [Fact]
    public void Only_one_router_at_the_internet_socket()
    {
        var game = Game.NewGame(seed: 1);
        var second = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Find("Funkloch Turm 8")!));
        Assert.False(second.Live);
        Assert.False(game.PlugDevice(second, Game.InternetPort).Ok);
        game.UnplugDevice(Router(game));
        Assert.True(game.PlugDevice(second, Game.InternetPort).Ok);
        Assert.True(second.Live);
        Assert.False(Router(game).Live);
    }

    [Fact]
    public void Save_keeps_models_condition_and_dead_ports()
    {
        var game = Game.NewGame(seed: 1);
        var sw = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Find("Weichensteller Stellwerk 48")!, 80));
        sw.DeadPorts.Add(7);
        Router(game).Hung = true;
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var again = loaded.DeviceById(sw.Id)!;
        Assert.Equal("Weichensteller Stellwerk 48", again.Name);
        Assert.Equal(80, again.Hardware!.ConditionPercent);
        Assert.Contains(7, again.DeadPorts);
        Assert.True(Router(loaded).Hung);
    }

    [Fact]
    public void Old_saves_get_kistchen_4_and_weiche_8_and_the_router_at_the_internet_socket()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        var server = ReadyServer(game);
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        var node = JsonNode.Parse(game.ToSaveJson())!;
        node["Version"] = 10;
        foreach (var d in node["Garage"]!["Devices"]!.AsArray())
        {
            d!.AsObject().Remove("Model");
            if (d["Kind"]!.GetValue<string>() == "Router") d["Uplink"] = null;
        }
        var loaded = Game.FromSaveJson(node.ToJsonString());
        Assert.Equal("Funkloch Kistchen 4", Router(loaded).Name);
        Assert.Equal(Game.InternetPort, Router(loaded).Uplink);
        Assert.Equal("Weichensteller Weiche 8", loaded.Devices.Single(d => d.Kind == DeviceKind.Switch).Name);
        Assert.True(loaded.FindServer(server.Name)!.IsUp);
    }
}
