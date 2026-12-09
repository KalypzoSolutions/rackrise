using RackRise.Sim.Parts;
using RackRise.Sim.Customers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

public class CustomerTests
{
    private const double WeekSeconds = Tuning.DaysPerWeek * Tuning.RealSecondsPerDay;

    private static Contract AcceptLena(Game game) => game.AcceptInquiry(game.Inquiries.Single());

    [Fact]
    public void New_game_has_one_fixed_inquiry_and_the_starting_cash()
    {
        var game = Game.NewGame();
        Assert.Single(game.Inquiries);
        Assert.Equal(Product.MiniVps, game.Inquiries[0].Product);
        Assert.Equal(GameInfo.StartingCashEuro, game.Wallet.Balance);
        Assert.Equal(Tuning.StartReputation, game.Reputation.Value);
    }

    [Fact]
    public void Provisioning_needs_a_running_server_with_a_system()
    {
        var game = Game.NewGame();
        var server = BuildStarterServer(game);
        var contract = AcceptLena(game);

        Assert.False(game.Provision(contract, server).Ok); // aus
        server.PowerOn();
        Assert.Contains("install-os", game.Provision(contract, server).Reason);
    }

    [Fact]
    public void Provisioning_requires_the_products_services()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        game.AddInquiry(new Inquiry("Verein", Product.Webhosting, "Hallo"));
        var contract = game.AcceptInquiry(game.Inquiries.Single(i => i.Product == Product.Webhosting));

        Assert.Contains("nginx", game.Provision(contract, server).Reason);
        game.Terminal.Execute("apt install nginx");
        game.Update(Tuning.AptInstallSeconds);
        game.Terminal.Execute("apt install mariadb");
        game.Update(Tuning.AptInstallSeconds);
        Assert.True(game.Provision(contract, server).Ok);
    }

    [Fact]
    public void Ram_cannot_be_overbooked_but_cores_can()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game); // 4 Kerne, 16 GB
        game.Terminal.Execute("apt install minecraft-server");
        game.Update(Tuning.AptInstallSeconds);

        for (var i = 0; i < 3; i++) game.AddInquiry(new Inquiry($"Gamer {i}", Product.GameServer, "gg"));
        var contracts = game.Inquiries.Where(i => i.Product == Product.GameServer).ToList().Select(game.AcceptInquiry).ToList();

        Assert.True(game.Provision(contracts[0], server).Ok);
        Assert.True(game.Provision(contracts[1], server).Ok); // 4 von 4 Kernen, 12 GB
        Assert.Contains("RAM", game.Provision(contracts[2], server).Reason); // 18 GB > 16 GB

        for (var i = 0; i < 2; i++) game.AddInquiry(new Inquiry($"Student {i}", Product.MiniVps, "hi"));
        foreach (var inquiry in game.Inquiries.Where(i => i.CustomerName.StartsWith("Student")).ToList())
            Assert.True(game.Provision(game.AcceptInquiry(inquiry), server).Ok); // 6 Kerne auf 4: überbucht, RAM 16/16
        Assert.Equal(6, game.AllocatedCores(server));
    }

    [Fact]
    public void Missing_the_provisioning_deadline_cancels_and_costs_reputation()
    {
        var game = Game.NewGame();
        var contract = AcceptLena(game);

        game.Update(Days(Tuning.ProvisionDeadlineDays) - 1);
        Assert.Equal(ContractStatus.WaitingForProvisioning, contract.Status);
        game.Update(1);
        Assert.Equal(ContractStatus.Cancelled, contract.Status);
        Assert.Equal(Tuning.StartReputation - Tuning.ReputationLossMissedProvision, game.Reputation.Value);
    }

    [Fact]
    public void Weekly_report_sums_daily_pay_and_electricity_and_raises_reputation()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game); // läuft seit Sekunde 0, Provisionierung nach install-os
        var provisionedAt = Tuning.InstallOsSeconds;
        Assert.True(game.Provision(AcceptLena(game), server).Ok);

        game.Update(WeekSeconds - provisionedAt);

        var statement = game.LastStatement!;
        var expectedIncome = decimal.Round(Product.MiniVps.WeeklyPriceEuro * (decimal)((WeekSeconds - provisionedAt) / WeekSeconds), 2);
        // Server plus Admin-PC und Router (docs/features/power-heat/design.md, Regel 6).
        var expectedPower = decimal.Round((decimal)((server.LoadWatts + Tuning.AdminPcWatts + NetworkCatalog.Kistchen4.Watts) * 24 * 7 / 1000.0) * Tuning.ElectricityEuroPerKwh, 2);

        Assert.Equal(1, statement.Week);
        // Täglich auf Cent gerundet: Summe weicht höchstens ein paar Cent von der Wochenrechnung ab.
        Assert.InRange(statement.Income, expectedIncome - 0.07m, expectedIncome);
        Assert.Equal(0m, statement.SlaCredits);
        Assert.Equal(expectedPower, statement.Electricity);
        Assert.Equal(Tuning.ReputationPerGoodWeek, statement.ReputationChange);
        Assert.InRange(game.Wallet.Balance, GameInfo.StartingCashEuro + statement.Net - 0.05m, GameInfo.StartingCashEuro + statement.Net + 0.05m);
        Assert.Equal(7, game.Wallet.Transactions.Count(t => t.Text.StartsWith("Kunden Tag")));
    }

    [Fact]
    public void Sla_miss_gives_credit_and_two_in_a_row_cancel()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        var contract = AcceptLena(game);
        game.Provision(contract, server);
        server.PowerOff(); // ganze Woche offline

        game.Update(WeekSeconds - Tuning.InstallOsSeconds);
        Assert.InRange(game.LastStatement!.SlaCredits, game.LastStatement.Income * Tuning.SlaMissCreditFactor - 0.05m, game.LastStatement.Income * Tuning.SlaMissCreditFactor + 0.05m);
        Assert.Equal(-Tuning.ReputationLossSlaMiss, game.LastStatement.ReputationChange);
        Assert.Equal(ContractStatus.Active, contract.Status);

        game.Update(WeekSeconds);
        Assert.Equal(ContractStatus.Cancelled, contract.Status);
        Assert.Contains(contract.CustomerName, game.LastStatement.CancelledCustomers);
    }

    [Fact]
    public void Nothing_moves_while_paused()
    {
        var game = Game.NewGame();
        var server = BuildStarterServer(game);
        server.PowerOn();
        game.Terminal.Execute("ssh kiste1");
        game.Terminal.Execute("install-os");
        game.Clock.IsPaused = true;
        game.Update(1000);
        Assert.False(server.OsInstalled);
        Assert.Equal(0, game.Clock.TotalDays);
    }
}
