using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

public class ServerAssemblyTests
{
    [Fact]
    public void Starter_kit_builds_the_documented_start_server()
    {
        var server = BuildStarterServer(Game.NewGame());

        Assert.True(server.IsComplete);
        Assert.Equal(4, server.Cores);
        Assert.Equal(16, server.RamGb);
        Assert.Equal(1000, server.StorageGb);
        Assert.Equal(1, server.NetworkGbit);
        Assert.InRange(server.LoadWatts, 160, 200);
        Assert.True(server.PsuSufficient);
    }

    [Fact]
    public void Installing_moves_part_out_of_inventory_and_removing_puts_it_back()
    {
        var game = Game.NewGame();
        var server = game.AddServer("kiste1");
        var chassis = game.Inventory.OfType<Chassis>().Single();

        Assert.True(game.InstallPart(server, chassis).Ok);
        Assert.DoesNotContain(chassis, game.Inventory);

        Assert.True(game.RemovePart(server, chassis).Ok);
        Assert.Contains(chassis, game.Inventory);
    }

    [Fact]
    public void CanInstall_answers_like_TryInstall_without_changing_anything()
    {
        var server = EmptyServerWithBoard(out _);
        var wrong = new Cpu("Falsch", 10m, CpuSocket.K2, 8, 100);
        var check = server.CanInstall(wrong);
        Assert.False(check.Ok);
        Assert.Equal(server.TryInstall(wrong).Reason, check.Reason);

        var parts = server.Parts.Count();
        Assert.True(server.CanInstall(new Drive("Platte", 10m, 500)).Ok);
        Assert.Equal(parts, server.Parts.Count());
    }

    [Fact]
    public void Board_needs_a_chassis_first()
    {
        var result = new Server("x").TryInstall(Catalog.Bastelbrett());
        Assert.False(result.Ok);
        Assert.Contains("Gehäuse", result.Reason);
    }

    [Fact]
    public void Board_too_big_for_chassis_is_rejected()
    {
        var server = new Server("x");
        server.TryInstall(new Chassis("Mini", 10m, FormFactor.MiniItx, 1, false));
        Assert.False(server.TryInstall(Catalog.Bastelbrett()).Ok);
    }

    [Fact]
    public void Cpu_with_wrong_socket_is_rejected_with_reason()
    {
        var server = EmptyServerWithBoard(out _);
        var result = server.TryInstall(new Cpu("Falsch", 10m, CpuSocket.K2, 8, 100));
        Assert.False(result.Ok);
        Assert.Contains("Sockel", result.Reason);
    }

    [Fact]
    public void Cpu_sockets_are_limited()
    {
        var server = EmptyServerWithBoard(out _);
        Assert.True(server.TryInstall(Catalog.Rechenknecht()).Ok);
        Assert.False(server.TryInstall(Catalog.Rechenknecht()).Ok);
    }

    [Fact]
    public void Ram_generation_must_match_and_slots_are_limited()
    {
        var server = EmptyServerWithBoard(out var board);
        Assert.False(server.TryInstall(new Ram("DDR4", 10m, MemoryGeneration.Ddr4, 8)).Ok);
        for (var i = 0; i < board.RamSlots; i++) Assert.True(server.TryInstall(Catalog.Gedaechtnisstuetze()).Ok);
        Assert.False(server.TryInstall(Catalog.Gedaechtnisstuetze()).Ok);
    }

    [Fact]
    public void Drive_bays_are_limited()
    {
        var server = EmptyServerWithBoard(out _);
        Assert.True(server.TryInstall(Catalog.Drehscheibe()).Ok);
        Assert.True(server.TryInstall(Catalog.Drehscheibe()).Ok);
        Assert.False(server.TryInstall(Catalog.Drehscheibe()).Ok);
    }

    [Fact]
    public void Incomplete_server_does_not_power_on()
    {
        var server = EmptyServerWithBoard(out _);
        Assert.False(server.PowerOn().Ok);
    }

    [Fact]
    public void Too_weak_psu_is_detected()
    {
        var game = Game.NewGame();
        game.Inventory.RemoveAll(p => p is PowerSupply);
        game.Inventory.Add(new PowerSupply("Schwach", 5m, 100));
        var server = BuildStarterServer(game);
        Assert.False(server.PsuSufficient);
    }

    [Fact]
    public void Parts_cannot_be_swapped_while_running_except_hot_swap_drives()
    {
        var game = Game.NewGame();
        var server = BuildStarterServer(game);
        server.PowerOn();
        Assert.False(server.TryRemove(server.RamModules[0]).Ok);
        Assert.False(server.TryRemove(server.Drives[0]).Ok);

        var hot = new Server("hot");
        hot.TryInstall(new Chassis("Hot", 50m, FormFactor.Atx, 4, hotSwap: true));
        hot.TryInstall(Catalog.Bastelbrett());
        hot.TryInstall(Catalog.Rechenknecht());
        hot.TryInstall(Catalog.Gedaechtnisstuetze());
        hot.TryInstall(Catalog.Drehscheibe());
        hot.TryInstall(Catalog.VoltOMat());
        Assert.True(hot.PowerOn().Ok);
        Assert.True(hot.TryInstall(Catalog.Drehscheibe()).Ok);
    }

    [Fact]
    public void Board_can_only_be_removed_when_empty()
    {
        var server = EmptyServerWithBoard(out var board);
        server.TryInstall(Catalog.Rechenknecht());
        Assert.False(server.TryRemove(board).Ok);
    }

    [Fact]
    public void Removing_a_drive_without_raid_wipes_the_system()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        server.PowerOff();
        Assert.True(server.TryRemove(server.Drives[0]).Ok);
        Assert.False(server.OsInstalled);
    }

    [Fact]
    public void Removing_one_drive_with_raid1_keeps_the_system()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game, raid1: true);
        Assert.Equal(500, server.StorageGb);
        server.PowerOff();
        Assert.True(server.TryRemove(server.Drives[0]).Ok);
        Assert.True(server.OsInstalled);
    }
}
