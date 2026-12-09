using RackRise.Sim.Servers;
using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>docs/features/coffee/design.md, docs/features/sleep/design.md, docs/features/side-jobs/design.md, Firmen-Cluster</summary>
public class PlayerTests
{
    private const double Hour = Tuning.RealSecondsPerDay / 24;

    // ---------- Kaffee & Energie ----------

    [Fact]
    public void Energy_drains_one_point_every_ten_seconds()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Hour * 10); // 10:00, Tag
        game.Tick(50);
        Assert.Equal(Tuning.EnergyStart - 5, game.Energy, 6);
    }

    [Fact]
    public void Energy_drains_twice_as_fast_at_night_and_without_coffee_machine()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Hour * 23.5);
        Assert.True(game.IsNight);
        game.Tick(10);
        Assert.Equal(Tuning.EnergyStart - 2, game.Energy, 6);
    }

    [Fact]
    public void Coffee_takes_ten_seconds_costs_50_cent_and_gives_35_energy()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Hour * 10);
        game.Energy = 40;
        var money = game.Wallet.Balance;
        Assert.True(game.BrewCoffee().Ok);
        Assert.True(game.CoffeeBrewing);
        Assert.Equal(money - Tuning.CoffeeEuro, game.Wallet.Balance);
        Assert.Equal(Tuning.AdminPcWatts + Tuning.CoffeeBrewWatts + NetworkCatalog.Kistchen4.Watts, game.TotalWatts);

        game.Tick(Tuning.CoffeeBrewSeconds);
        Assert.False(game.CoffeeBrewing);
        Assert.Equal(40 - 1 + Tuning.CoffeeEnergy, game.Energy, 6);
    }

    [Fact]
    public void More_than_four_cups_a_day_makes_you_jittery()
    {
        var game = Game.NewGame(seed: 7);
        game.Update(Hour * 1);
        for (var i = 0; i < 5; i++)
        {
            game.Energy = 50; // nicht müde, sonst brüht es 1,5 × so lang
            if (game.CoffeeMachineBroken)
            {
                game.RepairCoffeeMachine();
                game.Tick(Tuning.CoffeeRepairSeconds + 0.1); // (5 Tassen + Reparaturen passen locker in einen Spieltag)
            }
            Assert.True(game.BrewCoffee().Ok);
            game.Tick(Tuning.CoffeeBrewSeconds + 0.1);
        }
        Assert.Equal(5, game.CupsToday);
        Assert.True(game.Jittery);
    }

    [Fact]
    public void Tired_players_work_one_and_a_half_times_slower()
    {
        var game = Game.NewGame(seed: 1);
        Assert.Equal(1, game.WorkFactor);
        game.Energy = 20;
        Assert.True(game.Tired);
        Assert.Equal(Tuning.TiredFactor, game.WorkFactor);
        Assert.Equal(Tuning.PartInstallSeconds * Tuning.TiredFactor, game.InstallSeconds, 6);

        var server = BuildStarterServer(game);
        server.PowerOn();
        game.Terminal.Execute("ssh kiste1");
        game.Terminal.Execute("install-os");
        Assert.Equal(Tuning.InstallOsSeconds * Tuning.TiredFactor, server.Job!.TotalSeconds, 6);
    }

    [Fact]
    public void Passing_out_skips_a_quarter_day_and_leaves_60_energy()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Hour * 10);
        var server = ReadyServer(game);
        var passed = false;
        game.PassedOut += () => passed = true;
        game.Energy = 0.5;
        var before = game.Clock.TotalDays;

        game.Tick(10);
        Assert.True(passed);
        Assert.Equal(Tuning.EnergyAfterPassOut, game.Energy);
        Assert.InRange(game.Clock.TotalDays - before, Tuning.PassOutDays, Tuning.PassOutDays + 0.1);
        Assert.True(server.IsPoweredOn); // Server laufen weiter
    }

    [Fact]
    public void Broken_coffee_machine_can_be_repaired_or_replaced()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Hour * 10);
        var cups = 0;
        while (!game.CoffeeMachineBroken && cups++ < 500)
        {
            game.Energy = 10;
            game.BrewCoffee();
            game.Tick(Tuning.CoffeeBrewSeconds + 0.1);
        }
        Assert.True(game.CoffeeMachineBroken);
        Assert.False(game.BrewCoffee().Ok);

        Assert.True(game.RepairCoffeeMachine().Ok);
        game.Tick(Tuning.CoffeeRepairSeconds + 0.1);
        Assert.False(game.CoffeeMachineBroken);

        Assert.False(game.BuyEquipment(Equipment.CoffeeMachine).Ok); // läuft ja
    }

    // ---------- Schlafen ----------

    [Fact]
    public void Lying_down_while_carrying_puts_the_server_on_a_free_shelf_slot()
    {
        var game = Game.NewGame(seed: 1);
        var server = game.AddServer("kiste9");
        Assert.True(game.PickUp(server).Ok);
        game.Energy = 50;
        Assert.True(game.LieDown(SleepPlan.Nap).Ok);
        Assert.Null(game.CarriedServer);
        Assert.Equal(ServerLocation.Rack, server.Location); // nicht irgendwo in den Laufweg
        Assert.NotNull(server.RackSlot);
    }

    [Fact]
    public void Lying_down_needs_energy_below_80()
    {
        var game = Game.NewGame(seed: 1);
        Assert.False(game.LieDown(SleepPlan.Nap).Ok);
        game.Energy = 50;
        Assert.True(game.LieDown(SleepPlan.Nap).Ok);
        Assert.True(game.IsSleeping);
    }

    [Fact]
    public void Sleeping_until_morning_runs_the_world_in_time_lapse_and_restores_energy()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        game.Update(Hour * 22 - game.Clock.TotalDays * Tuning.RealSecondsPerDay);
        game.Energy = 20;
        SleepReport? report = null;
        game.WokeUp += r => report = r;

        Assert.True(game.LieDown(SleepPlan.UntilMorning).Ok);
        // 9 Spielstunden à 0,5 s Echtzeit
        for (var i = 0; i < 100 && game.IsSleeping; i++) game.Tick(0.25);

        Assert.False(game.IsSleeping);
        Assert.NotNull(report);
        Assert.Equal(2, game.Clock.Day);
        Assert.Equal(Tuning.WakeUpHour, game.HourOfDay, 1);
        Assert.Equal(Math.Min(100, 20 + 9 * Tuning.EnergyPerHourMat), game.Energy, 1);
        Assert.True(server.UptimeDays > 0.3);
        Assert.Contains(report!.Dream, Game.Dreams);
    }

    [Fact]
    public void Nap_lasts_two_game_hours()
    {
        var game = Game.NewGame(seed: 1);
        game.Update(Hour * 13);
        game.Energy = 40;
        game.LieDown(SleepPlan.Nap);
        for (var i = 0; i < 20 && game.IsSleeping; i++) game.Tick(0.25);
        Assert.Equal(15, game.HourOfDay, 1);
        Assert.Equal(40 + 2 * Tuning.EnergyPerHourMat, game.Energy, 1);
    }

    [Fact]
    public void Critical_alarm_wakes_the_player()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        game.Terminal.Execute("apt install node-exporter");
        game.Update(Tuning.AptInstallSeconds + 1);
        game.Energy = 20;
        SleepReport? report = null;
        game.WokeUp += r => report = r;
        game.LieDown(SleepPlan.UntilMorning);
        game.Tick(0.5);

        server.PowerOff(); // Ausfall in der Nacht
        game.Tick(0.5);

        Assert.False(game.IsSleeping);
        Assert.True(report!.WokenByAlarm);
        Assert.Contains("nicht erreichbar", report.Alarm);
    }

    [Fact]
    public void Better_beds_give_more_energy()
    {
        var game = Game.NewGame(seed: 1);
        Assert.Equal(Bed.Mat, game.Bed);
        Assert.True(game.BuyEquipment(Equipment.Cot).Ok);
        Assert.Equal(Tuning.EnergyPerHourCot, Game.EnergyPerHour(game.Bed));
        Assert.True(game.BuyEquipment(Equipment.Sofa).Ok);
        Assert.Equal(Tuning.EnergyPerHourSofa, Game.EnergyPerHour(game.Bed));
    }

    // ---------- Nebenjobs ----------

    [Fact]
    public void Three_jobs_a_day_one_can_be_done_and_time_jumps()
    {
        var game = Game.NewGame(seed: 1);
        Assert.Equal(Tuning.SideJobsPerDay, game.SideJobOffers.Count);
        var job = game.SideJobOffers[0];
        var money = game.Wallet.Balance;
        var before = game.Clock.TotalDays;

        var result = game.DoSideJob(job, 0);
        Assert.True(result.Ok);
        Assert.Equal(Tuning.SideJobDays, game.Clock.TotalDays - before, 6);
        Assert.True(game.Wallet.Balance > money);
        Assert.False(game.DoSideJob(game.SideJobOffers[0], 0).Ok); // einer pro Tag
    }

    [Fact]
    public void Side_jobs_work_in_overdraft()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Charge(1200);
        Assert.True(game.Wallet.Balance < 0);
        Assert.True(game.DoSideJob(game.SideJobOffers[0], 0).Ok);
    }

    [Fact]
    public void Flyers_bring_two_extra_inquiries_tomorrow()
    {
        var game = Game.NewGame(seed: 1);
        Force(game, "flyer");
        var flyer = game.SideJobOffers.First(j => j.Id == "flyer");
        var normal = game.InquiriesPerDay;
        Assert.True(game.DoSideJob(flyer, 0).Ok);
        Assert.Equal(normal + Tuning.FlyerExtraInquiries, game.InquiriesPerDay);
    }

    [Fact]
    public void Oma_gives_cake_and_neighbour_gives_reputation()
    {
        var game = Game.NewGame(seed: 1);
        Force(game, "oma");
        game.Energy = 30;
        Assert.True(game.DoSideJob(game.SideJobOffers.First(j => j.Id == "oma"), 0).Ok);
        Assert.Equal(30 + Tuning.CakeEnergy, game.Energy, 6);

        var other = Game.NewGame(seed: 2);
        Force(other, "nachbar");
        var rep = other.Reputation.Value;
        Assert.True(other.DoSideJob(other.SideJobOffers.First(j => j.Id == "nachbar"), 0).Ok);
        Assert.Equal(rep + 1, other.Reputation.Value);
    }

    [Fact]
    public void Nephew_adds_a_market_listing()
    {
        var game = Game.NewGame(seed: 1);
        Force(game, "neffe");
        Assert.DoesNotContain(game.Listings, l => l.Seller == "Neffe_vom_Bäcker");
        Assert.True(game.DoSideJob(game.SideJobOffers.First(j => j.Id == "neffe"), 0).Ok);
        Assert.Contains(game.Listings, l => l.Seller == "Neffe_vom_Bäcker");
    }

    /// <summary>Job ins heutige Angebot setzen, damit Tests nicht vom Zufall abhängen.</summary>
    private static void Force(Game game, string id)
    {
        var field = typeof(Game).GetField("_sideJobOffers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var offers = (List<string>)field.GetValue(game)!;
        if (!offers.Contains(id)) offers[0] = id;
    }

    // ---------- Firmen-Cluster ----------

    [Fact]
    public void Cluster_needs_three_free_servers_to_accept()
    {
        var game = Game.NewGame(seed: 1);
        var inquiry = new Inquiry("Versandhaus Paketwunder AG", Product.CompanyCluster, "Drei Server, bitte.", Tuning.ClusterWeeks, 5);
        game.AddInquiry(inquiry);
        Assert.False(game.CanAccept(inquiry).Ok);
        Assert.Contains("3 freie Server", game.CanAccept(inquiry).Reason);

        var servers = ThreeReadyServers(game);
        Assert.True(game.CanAccept(inquiry).Ok);
        var contract = game.AcceptInquiry(inquiry);
        Assert.False(game.Provision(contract, servers[0]).Ok);
        Assert.True(game.Provision(contract, servers).Ok);
        Assert.All(servers, s => Assert.Single(game.ContractsOn(s)));
        Assert.Equal(Tuning.ClusterEuroPerWeek, contract.WeeklyPriceEuro);
        Assert.Equal(Tuning.ClusterWeeks, contract.DurationWeeks);
    }

    [Fact]
    public void Cluster_is_down_when_one_server_is_down()
    {
        var game = Game.NewGame(seed: 1);
        var inquiry = new Inquiry("Stadtwerke", Product.CompanyCluster, "…", Tuning.ClusterWeeks, 5);
        game.AddInquiry(inquiry);
        var servers = ThreeReadyServers(game);
        var contract = game.AcceptInquiry(inquiry);
        game.Provision(contract, servers);
        Assert.True(contract.IsServed);
        servers[2].PowerOff();
        Assert.False(contract.IsServed);
    }

    [Fact]
    public void Cluster_survives_save_and_load()
    {
        var game = Game.NewGame(seed: 1);
        var inquiry = new Inquiry("Stadtwerke", Product.CompanyCluster, "…", Tuning.ClusterWeeks, 5);
        game.AddInquiry(inquiry);
        var servers = ThreeReadyServers(game);
        game.Provision(game.AcceptInquiry(inquiry), servers);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var contract = loaded.Contracts.Single(c => c.Product == Product.CompanyCluster);
        Assert.Equal(servers.Select(s => s.Name), contract.Servers.Select(s => s.Name));
    }

    [Fact]
    public void Clusters_are_offered_from_reputation_60()
    {
        Assert.DoesNotContain(Product.CompanyCluster, Product.AvailableAt(59));
        Assert.Contains(Product.CompanyCluster, Product.AvailableAt(60));
    }

    private static List<Servers.Server> ThreeReadyServers(Game game)
    {
        var list = new List<Servers.Server>();
        for (var i = 1; i <= 3; i++)
        {
            var server = game.AddServer($"node{i}");
            foreach (var part in Catalog.StarterKit()) Assert.True(server.TryInstall(part).Ok);
            Assert.True(server.PowerOn().Ok);
            game.Terminal.Execute($"ssh node{i}");
            game.Terminal.Execute("install-os");
            game.Update(Tuning.InstallOsSeconds);
            game.Terminal.Execute("exit");
            list.Add(server);
        }
        return list;
    }
}
