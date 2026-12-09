using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Sicherungen einzeln rausmachen und Stromzähler (docs/features/power-heat/design.md Regeln 8–9).</summary>
public class BreakerTests
{
    [Fact]
    public void Shelf_breaker_cuts_servers_behind_that_socket()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        var socket = game.Devices.First(d => d.Kind == DeviceKind.PowerStrip).Uplink!.Port;
        var breaker = socket switch { 0 => Breaker.Door, 1 => Breaker.Bench, _ => Breaker.Shelf };
        var other = breaker == Breaker.Shelf ? Breaker.Door : Breaker.Shelf;

        Assert.True(game.SetBreaker(other, false).Ok);
        Assert.True(server.IsPoweredOn); // anderer Kreis
        Assert.True(game.SetBreaker(breaker, false).Ok);
        Assert.False(server.IsPoweredOn);
        Assert.False(game.PowerOn(server).Ok);
        Assert.False(game.FuseTripped);
        Assert.Equal(0, game.FuseTrips);

        Assert.True(game.SetBreaker(breaker, true).Ok);
        Assert.True(game.PowerOn(server).Ok);
    }

    [Fact]
    public void Desk_breaker_takes_pc_and_router_off()
    {
        var game = StableRouter(Game.NewGame());
        var watts = game.TotalWatts;
        game.SetBreaker(Breaker.Desk, false);
        Assert.False(game.AdminPcOn);
        Assert.False(game.Router!.Working);
        Assert.False(game.PowerOnAdminPc().Ok);
        Assert.True(game.TotalWatts < watts);
        game.SetBreaker(Breaker.Desk, true);
        Assert.True(game.Router!.Working);
        Assert.True(game.PowerOnAdminPc().Ok);
    }

    [Fact]
    public void Kitchen_breaker_stops_coffee_and_main_switch_is_manual_off()
    {
        var game = Game.NewGame();
        game.SetBreaker(Breaker.Kitchen, false);
        Assert.False(game.BrewCoffee().Ok);
        game.SetBreaker(Breaker.Kitchen, true);

        Assert.True(game.SetBreaker(Breaker.Main, false).Ok);
        Assert.True(game.FuseTripped);
        Assert.Equal(0, game.FuseTrips);
        Assert.Equal(0, game.TotalWatts);
        Assert.True(game.SetBreaker(Breaker.Main, true).Ok);
        Assert.False(game.FuseTripped);
    }

    [Fact]
    public void Meter_counts_kwh_and_breakers_survive_save()
    {
        var game = StableRouter(Game.NewGame());
        var start = game.MeterKwh;
        var watts = game.TotalWatts;
        game.Update(Days(1));
        Assert.Equal(start + watts * 24 / 1000.0, game.MeterKwh, 2);

        game.SetBreaker(Breaker.Light, false);
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.False(loaded.IsBreakerOn(Breaker.Light));
        Assert.Equal(game.MeterKwh, loaded.MeterKwh, 6);
    }
}
