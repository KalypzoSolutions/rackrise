using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>docs/features/power-heat/design.md und der Rest von docs/features/monitoring/design.md</summary>
public class PowerHeatTests
{
    /// <summary>Server mit gegebener Last: Startteile plus Zusatz-CPUs geht nicht, also viele Startserver.</summary>
    private static List<Server> ManyServers(Game game, int count)
    {
        var list = new List<Server>();
        for (var i = 0; i < count; i++)
        {
            var server = game.AddServer($"s{i}");
            foreach (var part in Catalog.StarterKit()) Assert.True(server.TryInstall(part).Ok);
            list.Add(server);
        }
        return list;
    }

    [Fact]
    public void Total_watts_count_servers_admin_pc_and_extras()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        Assert.Equal(server.LoadWatts + Tuning.AdminPcWatts + NetworkCatalog.Kistchen4.Watts, game.TotalWatts);

        game.ShutDownAdminPc();
        Assert.Equal(server.LoadWatts + NetworkCatalog.Kistchen4.Watts, game.TotalWatts);
    }

    [Fact]
    public void Fuse_trips_over_3000_watts_and_switches_everything_off()
    {
        var game = Game.NewGame(seed: 1);
        var servers = ManyServers(game, 20);
        var blown = false;
        game.FuseBlown += () => blown = true;

        foreach (var s in servers)
        {
            var result = game.PowerOn(s);
            if (!result.Ok) break;
        }

        Assert.True(blown);
        Assert.True(game.FuseTripped);
        Assert.All(servers, s => Assert.False(s.IsPoweredOn));
        Assert.False(game.AdminPcOn);
        Assert.Equal(0, game.TotalWatts);
        Assert.False(game.PowerOn(servers[0]).Ok);

        Assert.True(game.ResetFuse().Ok);
        Assert.True(game.PowerOn(servers[0]).Ok); // einzeln wieder einschalten
    }

    [Fact]
    public void Coffee_can_be_the_last_drop()
    {
        var game = Game.NewGame(seed: 1);
        game.Energy = 50;
        foreach (var s in ManyServers(game, 20))
            if (game.TotalWatts + s.LoadWatts <= Tuning.FuseLimitWatts) Assert.True(game.PowerOn(s).Ok);
        Assert.False(game.FuseTripped);

        Assert.True(game.BrewCoffee().Ok); // +1000 W
        Assert.True(game.FuseTripped);

        // Kaffee ist trotzdem fertig („Prioritäten.“)
        var before = game.Energy;
        game.Tick(Tuning.CoffeeBrewSeconds + 0.1);
        Assert.True(game.Energy > before);
    }

    [Fact]
    public void Room_temperature_approaches_target_by_half_per_game_hour()
    {
        var game = Game.NewGame(seed: 1);
        ReadyServer(game);
        var target = game.TargetCelsius;
        Assert.Equal(Tuning.OutsideCelsius + Tuning.CelsiusPer100Watts * game.TotalWatts / 100.0, target, 6);

        var start = game.RoomCelsius;
        game.Update(Tuning.RealSecondsPerDay / 24); // 1 Spielstunde
        Assert.Equal(start + (target - start) / 2, game.RoomCelsius, 3);
    }

    [Fact]
    public void Door_fan_and_air_conditioner_cool()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(1000);
        var hot = game.TargetCelsius;

        game.SetDoor(true);
        Assert.Equal(hot - Tuning.DoorCoolingCelsius, game.TargetCelsius, 6);

        Assert.False(game.SetFan(true).Ok);
        Assert.True(game.BuyFan().Ok);
        Assert.True(game.SetFan(true).Ok);
        Assert.True(game.BuyAirConditioner().Ok);
        Assert.True(game.SetAirConditioner(true).Ok);
        var watts = game.TotalWatts;
        Assert.Equal(Tuning.AdminPcWatts + Tuning.FanWatts + Tuning.AirConditionerWatts + NetworkCatalog.Kistchen4.Watts, watts);
        Assert.Equal(Tuning.OutsideCelsius + Tuning.CelsiusPer100Watts * watts / 100.0
                     - Tuning.DoorCoolingCelsius - Tuning.FanCoolingCelsius - Tuning.AirConditionerCoolingCelsius, game.TargetCelsius, 6);
    }

    [Fact]
    public void Heat_doubles_wear_above_35_degrees()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        var drive = server.Drives[0];
        Assert.Equal(1, game.WearFactorOf(server, drive));

        HeatUp(game, 40);
        Assert.Equal(Tuning.HotWearFactor, game.WearFactorOf(server, drive));
    }

    [Fact]
    public void Cpus_throttle_above_45_degrees()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        Assert.True(game.Provision(game.AcceptInquiry(game.Inquiries[0]), server).Ok);
        var normal = game.CpuLoadPercent(server);

        HeatUp(game, 50);
        Assert.True(game.Throttling);
        Assert.Equal(normal * Tuning.ThrottleLoadFactor, game.CpuLoadPercent(server), 6);
    }

    [Fact]
    public void Servers_switch_off_above_55_degrees_and_refuse_to_start()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        HeatUp(game, 60);
        game.Update(1);
        Assert.False(server.IsPoweredOn);
        Assert.False(game.PowerOn(server).Ok);
    }

    [Fact]
    public void Electricity_includes_coffee_and_admin_pc()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Tuning.RealSecondsPerDay * 7);
        var expected = decimal.Round((decimal)((Tuning.AdminPcWatts + NetworkCatalog.Kistchen4.Watts) * 24 * 7 / 1000.0) * Tuning.ElectricityEuroPerKwh, 2);
        Assert.Equal(expected, game.LastStatement!.Electricity);
    }

    [Fact]
    public void Monitoring_alerts_on_heat_and_power()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        game.Terminal.Execute("apt install node-exporter");
        game.Update(Tuning.AptInstallSeconds + 1);

        HeatUp(game, 42);
        game.Update(0.1);
        Assert.Contains(game.Alerts, a => a.Text.Contains("°C") && a.Server == "Garage");
        Assert.DoesNotContain(game.Alerts, a => a.Critical && a.Server == "Garage");
    }

    [Fact]
    public void History_keeps_one_point_per_game_hour_for_24_hours()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Tuning.RealSecondsPerDay * 2);
        Assert.Equal(Tuning.HistoryHours, game.History.Count);
        Assert.All(game.History, p => Assert.Equal(Tuning.AdminPcWatts + NetworkCatalog.Kistchen4.Watts, p.Watts));
    }

    [Fact]
    public void Top_shows_room_temperature()
    {
        var game = Game.NewGame(seed: 1);
        ReadyServer(game);
        Assert.Contains("Room:", game.Terminal.Execute("top"));
    }

    [Fact]
    public void Interrupted_rebuild_restarts_after_power_on()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game, raid1: true);
        game.BreakPart(server, server.Drives[1]);
        server.PowerOff();
        var broken = server.Drives[1];
        Assert.True(server.TryRemove(broken).Ok);
        var fresh = Catalog.Drehscheibe(100);
        Assert.True(server.TryInstall(fresh).Ok);
        Assert.True(game.PowerOn(server).Ok);
        Assert.True(game.StartRebuild(server, fresh).Ok);

        server.PowerOff(); // z. B. Sicherung
        Assert.Null(server.Job);
        Assert.True(game.PowerOn(server).Ok);
        Assert.Equal(JobKind.RaidRebuild, server.Job?.Kind);
    }

    /// <summary>Garage direkt auf eine Temperatur setzen (sonst bräuchte es zig Server und viel Geduld).</summary>
    private static void HeatUp(Game game, double celsius) => game.RoomCelsius = celsius;
}
