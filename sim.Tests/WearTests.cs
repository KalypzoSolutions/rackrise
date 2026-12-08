using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>docs/features/wear/design.md</summary>
public class WearTests
{
    private static Drive DriveOf(Server s, int i) => s.Drives[i];

    [Fact]
    public void Running_parts_age_at_their_daily_rate()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        var hdd = DriveOf(server, 0);
        var before = server.Parts.ToDictionary(p => p, p => p.Condition);

        game.Update(Days(10));

        Assert.Equal(8.0, before[hdd] - hdd.Condition, 3);                      // 0,8 % pro Tag
        Assert.Equal(2.0, before[server.Psu!] - server.Psu!.Condition, 3);      // 0,2 % pro Tag
        Assert.Equal(0.5, before[server.Cpus[0]] - server.Cpus[0].Condition, 3); // 0,05 % pro Tag
        Assert.Equal(0.5, before[server.RamModules[0]] - server.RamModules[0].Condition, 3);
        Assert.Equal(0.0, before[server.Chassis!] - server.Chassis!.Condition, 3);
    }

    [Fact]
    public void Ssd_ages_at_half_the_hdd_rate()
    {
        Assert.Equal(0.4, Game.WearPerDay(new Drive("SSD", 10m, 100, ssd: true)));
        Assert.Equal(0.8, Game.WearPerDay(new Drive("HDD", 10m, 100)));
    }

    [Fact]
    public void Switched_off_servers_do_not_age()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        server.PowerOff();
        var before = DriveOf(server, 0).Condition;
        game.Update(Days(5));
        Assert.Equal(before, DriveOf(server, 0).Condition);
    }

    [Fact]
    public void Failure_chance_follows_condition_bands()
    {
        double Chance(int c) => Game.FailureChance(new Drive("x", 1m, 100, condition: c));
        Assert.Equal(0, Chance(26));
        Assert.Equal(10, Chance(25));
        Assert.Equal(10, Chance(11));
        Assert.Equal(40, Chance(10));
        Assert.Equal(40, Chance(1));
        Assert.Equal(100, Chance(0));
    }

    [Fact]
    public void Healthy_parts_never_fail()
    {
        var game = Game.NewGame(seed: 7);
        var server = ReadyServer(game);
        foreach (var p in server.Parts) p.Condition = 100;
        game.Update(Days(30)); // Platte fällt auf 76 %, immer noch über 25 %
        Assert.False(server.HasBrokenPart);
    }

    [Fact]
    public void Part_at_zero_breaks_on_the_next_day_and_single_disk_loses_the_system()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        DriveOf(server, 0).Condition = 0;

        game.Update(Days(1));

        Assert.True(DriveOf(server, 0).IsBroken);
        Assert.Equal(0, DriveOf(server, 0).ConditionPercent);
        Assert.False(server.OsInstalled);
        game.Terminal.Execute("ssh kiste1");
        Assert.Contains("I/O error", game.Terminal.Execute("install-os"));
    }

    [Fact]
    public void Low_condition_fails_eventually_with_the_seeded_dice()
    {
        var game = Game.NewGame(seed: 3);
        var server = ReadyServer(game);
        DriveOf(server, 0).Condition = 20; // 10 % pro Tag
        game.Update(Days(60));
        Assert.True(DriveOf(server, 0).IsBroken);
    }

    [Fact]
    public void Raid1_survives_one_disk_and_rebuilds_with_mdadm()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game, raid1: true);
        var terminal = game.Terminal;
        game.BreakPart(server, DriveOf(server, 1));

        Assert.True(server.IsUp);
        Assert.True(server.IsDegraded);
        var lsblk = terminal.Execute("lsblk");
        Assert.Contains("[FAILED]", lsblk);
        Assert.Contains("[degraded]", lsblk);
        Assert.Contains("faulty", terminal.Execute("mdadm --detail /dev/md0"));
        Assert.Contains("degraded", terminal.Execute("journalctl"));
        Assert.Contains("FAILED", terminal.Execute("smartctl -a /dev/sdb"));

        // Tausch: aus, kaputte Platte raus, neue rein, an.
        server.PowerOff();
        var broken = DriveOf(server, 1);
        Assert.True(game.RemovePart(server, broken).Ok);
        var fresh = new Drive("Neu", 20m, 500);
        game.Inventory.Add(fresh);
        Assert.True(game.InstallPart(server, fresh).Ok);
        Assert.True(server.PowerOn().Ok);
        game.Update(Tuning.RebootSeconds + 1);
        Assert.True(server.IsDegraded); // neue Platte ist noch leer
        terminal.Execute("ssh kiste1");
        Assert.Contains("[not in raid]", terminal.Execute("lsblk"));

        Assert.Contains("added /dev/sdb", terminal.Execute("mdadm --add /dev/md0 /dev/sdb"));
        game.Update(59);
        Assert.True(server.IsDegraded);
        Assert.Contains("rebuilding", terminal.Execute("lsblk"));
        game.Update(2); // Rebuild 60 s
        Assert.False(server.IsDegraded);
        Assert.DoesNotContain("degraded", terminal.Execute("mdadm --detail /dev/md0"));
    }

    [Fact]
    public void Second_disk_failing_before_rebuild_loses_the_system()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game, raid1: true);
        game.BreakPart(server, DriveOf(server, 1));
        Assert.True(server.OsInstalled);
        game.BreakPart(server, DriveOf(server, 0));
        Assert.False(server.OsInstalled);
    }

    [Fact]
    public void Source_disk_failing_during_rebuild_loses_the_system()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game, raid1: true);
        server.PowerOff();
        var old = DriveOf(server, 1);
        Assert.True(game.RemovePart(server, old).Ok);
        Assert.True(game.InstallPart(server, old).Ok); // wieder rein = muss neu gespiegelt werden
        server.PowerOn();
        game.Update(Tuning.RebootSeconds + 1);
        Assert.True(game.StartRebuild(server, DriveOf(server, 1)).Ok);
        game.BreakPart(server, DriveOf(server, 0));
        Assert.False(server.OsInstalled);
        Assert.Null(server.Job);
    }

    [Fact]
    public void Broken_psu_switches_off_and_blocks_power_on()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        game.BreakPart(server, server.Psu!);
        Assert.False(server.IsPoweredOn);
        var result = server.PowerOn();
        Assert.False(result.Ok);
        Assert.Contains("Kaputt", result.Reason);
    }

    [Fact]
    public void Broken_cpu_blocks_power_on()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        game.BreakPart(server, server.Cpus[0]);
        Assert.False(server.IsPoweredOn);
        Assert.False(server.PowerOn().Ok);
    }

    [Fact]
    public void Broken_ram_causes_random_reboots()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        game.BreakPart(server, server.RamModules[0]);
        Assert.True(server.IsPoweredOn);

        var reboots = 0;
        var wasBooting = false;
        for (var i = 0; i < 240; i++) // 1 Spieltag in 1-s-Schritten
        {
            game.Update(1);
            if (server.IsBooting && !wasBooting) reboots++;
            wasBooting = server.IsBooting;
        }
        // 20 % pro Spielstunde: im Schnitt knapp 5 Neustarts pro Tag
        Assert.InRange(reboots, 1, 12);
    }

    [Fact]
    public void Dusting_needs_spray_and_a_switched_off_server()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        server.Psu!.Condition = 60;
        server.Cpus[0].Condition = 80;
        var drive = DriveOf(server, 0).Condition;

        Assert.False(game.Dust(server).Ok); // läuft noch
        server.PowerOff();
        Assert.False(game.Dust(server).Ok); // kein Spray

        var cash = game.Wallet.Balance;
        Assert.True(game.BuyDustSpray().Ok);
        Assert.Equal(cash - 5m, game.Wallet.Balance);
        Assert.True(game.Dust(server).Ok);

        Assert.Equal(80, server.Psu.Condition, 3);     // +20
        Assert.Equal(90, server.Cpus[0].Condition, 3); // höchstens 90
        Assert.Equal(drive, DriveOf(server, 0).Condition);
        Assert.Equal(0, game.DustSprays);
    }

    [Fact]
    public void Broken_parts_cannot_be_sold_but_disposed_for_two_euro()
    {
        var game = Game.NewGame(seed: 1);
        var part = new Drive("Kaputt", 10m, 500);
        part.Break();
        game.Inventory.Add(part);

        Assert.False(game.Sell(part).Ok);
        var cash = game.Wallet.Balance;
        Assert.True(game.Dispose(part).Ok);
        Assert.Equal(cash - 2m, game.Wallet.Balance);
        Assert.DoesNotContain(part, game.Inventory);

        var healthy = new Drive("Heil", 10m, 500);
        game.Inventory.Add(healthy);
        Assert.False(game.Dispose(healthy).Ok);
    }

    [Fact]
    public void Wear_state_survives_save_and_load()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game, raid1: true);
        game.BreakPart(server, DriveOf(server, 1));
        server.PowerOff();
        var broken = DriveOf(server, 1);
        game.RemovePart(server, broken);
        var fresh = new Drive("Neu", 20m, 500);
        game.Inventory.Add(fresh);
        game.InstallPart(server, fresh);
        server.PowerOn();
        game.Update(Tuning.RebootSeconds + 1);
        game.BuyDustSpray();
        DriveOf(server, 0).Condition = 42.5;

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var s = loaded.FindServer("kiste1")!;

        Assert.True(s.IsDegraded);
        Assert.False(s.IsDriveSynced(s.Drives[1]));
        Assert.Equal(42.5, s.Drives[0].Condition, 3);
        Assert.Contains(loaded.Inventory, p => p.IsBroken && p.ConditionPercent == 0);
        Assert.Equal(1, loaded.DustSprays);
        Assert.True(loaded.StartRebuild(s, s.Drives[1]).Ok);
    }
}
