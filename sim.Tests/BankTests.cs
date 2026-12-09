using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Phase 28: Tagesabrechnung, Kredite, Umziehen, Kündigen (Kunden Regeln 5, 15–17; Bank).</summary>
public class BankTests
{
    private static (Game Game, Server Server, Contract Lena) Running()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        var lena = game.AcceptInquiry(game.Inquiries.Single());
        Assert.True(game.Provision(lena, server).Ok);
        return (game, server, lena);
    }

    private static void ToMidnight(Game game) => game.Update(game.Clock.SecondsUntilNextDay + 0.01);

    [Fact]
    public void Customers_pay_every_midnight_with_power_and_a_mail()
    {
        var (game, _, lena) = Running();
        var before = game.Wallet.Balance;
        ToMidnight(game);

        var day = game.LastDailyStatement!;
        Assert.Equal(1, day.Day);
        var (customer, amount) = Assert.Single(day.Customers);
        Assert.Equal(lena.CustomerName, customer);
        Assert.InRange(amount, 0.01m, lena.WeeklyPriceEuro / 7);
        Assert.True(day.Electricity > 0);
        Assert.Equal(before + day.Net, game.Wallet.Balance);
        Assert.Contains(game.Mails, m => m.Subject == "Tagesabrechnung Tag 1");

        ToMidnight(game); // voller Tag
        Assert.Equal(decimal.Round(lena.WeeklyPriceEuro / 7, 2), game.LastDailyStatement!.Customers.Single().Amount);
        Assert.Equal(0m, game.EarnedToday);
    }

    [Fact]
    public void Loan_respects_limit_and_count_and_is_paid_back_daily()
    {
        var game = Game.NewGame();
        Assert.Equal(500m, game.CreditLimit); // Startruf 10
        Assert.False(game.TakeLoan(600, 2).Ok);
        Assert.False(game.TakeLoan(120, 2).Ok); // nur 50er-Schritte
        Assert.False(game.TakeLoan(100, 3).Ok);

        var cash = game.Wallet.Balance;
        Assert.True(game.TakeLoan(300, 1).Ok);
        Assert.Equal(cash + 300, game.Wallet.Balance);
        Assert.True(game.TakeLoan(100, 2).Ok);
        Assert.False(game.TakeLoan(50, 1).Ok); // höchstens 2
        var loan = game.Loans[0];
        Assert.Equal(9m, loan.Interest); // 300 € × 3 % × 1 Woche

        for (var i = 0; i < 7; i++) ToMidnight(game);
        Assert.DoesNotContain(loan, game.Loans); // abbezahlt
        var paid = -game.Wallet.Transactions.Where(t => t.Text == "Sparschwein: Rate Kredit 1").Sum(t => t.Amount);
        Assert.Equal(309m, paid);
    }

    [Fact]
    public void Early_repayment_drops_the_remaining_interest()
    {
        var game = Game.NewGame();
        Assert.True(game.TakeLoan(350, 1).Ok);
        ToMidnight(game);
        var loan = game.Loans.Single();
        Assert.Equal(300m, loan.PayoffEuro); // 6 von 7 Tagen Tilgung, keine Zinsen
        Assert.True(game.RepayLoan(loan).Ok);
        Assert.Empty(game.Loans);
    }

    [Fact]
    public void Missed_rates_cost_a_fee_and_block_after_three()
    {
        var game = Game.NewGame();
        game.TakeLoan(500, 1);
        game.Wallet.Charge(game.Wallet.Balance - Tuning.OverdraftLimitEuro); // bis an die Dispo-Grenze
        for (var i = 0; i < 3; i++) ToMidnight(game);

        Assert.Equal(3, game.MissedLoanRates);
        Assert.True(game.LoansBlocked);
        Assert.True(game.Loans.Single().Overdue > 0);
        Assert.Equal(3, game.Mails.Count(m => m.Subject == "Mahnung"));
        Assert.Equal(1, game.PiggyScore);
        Assert.False(game.CanTakeLoan(50, 1).Ok);
    }

    [Fact]
    public void Overdraft_costs_interest_at_midnight()
    {
        var game = Game.NewGame();
        game.Wallet.Charge(game.Wallet.Balance + 200);
        ToMidnight(game);
        Assert.True(game.LastDailyStatement!.OverdraftInterest >= 1.00m); // 0,5 % von gut 200 €
        Assert.Contains(game.Wallet.Transactions, t => t.Text.StartsWith("Sparschwein: Dispozinsen"));
    }

    [Fact]
    public void Migrate_checks_the_target_and_takes_the_service_down_meanwhile()
    {
        var (game, first, lena) = Running();
        game.Inventory.AddRange(Catalog.StarterKit());
        var second = ReadyServer(game, "kiste2");
        Assert.False(game.Migrate(lena, first).Ok); // läuft schon dort

        second.PowerOff();
        Assert.False(game.Migrate(lena, second).Ok);
        Assert.True(second.PowerOn().Ok);
        game.Update(Tuning.RebootSeconds + 1);

        Assert.Equal("Migrating Lena", game.Terminal.Execute($"migrate lena kiste2")[..14]);
        Assert.Equal(second, lena.Server);
        Assert.False(game.IsOnline(lena));
        game.Update(Days((Game.MigrationMinutes(lena) + 1) / (24 * 60)));
        Assert.True(game.IsOnline(lena));
        Assert.Empty(game.ContractsOn(first));
        Assert.Empty(game.MissingForwards(lena)); // Portfreigaben sind mit umgezogen
    }

    [Fact]
    public void Cancel_costs_reputation_and_no_renewal_does_not()
    {
        var (game, _, lena) = Running();
        var rep = game.Reputation.Value;
        Assert.True(game.SetNoRenewal(lena).Ok);
        game.Update(Days(lena.TermEndDay!.Value - game.Clock.TotalDays + 0.1));
        Assert.Equal(ContractStatus.Ended, lena.Status);
        Assert.True(game.Reputation.Value >= rep); // nur SLA-Plus, kein Abzug

        var verein = new Inquiry("Verein", Product.MiniVps, "Hallo!");
        game.AddInquiry(verein);
        var contract = game.AcceptInquiry(verein);
        rep = game.Reputation.Value;
        Assert.Contains("cancelled", game.Terminal.Execute("cancel verein"));
        Assert.Equal(ContractStatus.Cancelled, contract.Status);
        Assert.Equal(rep - Tuning.ReputationLossPlayerCancel, game.Reputation.Value);
        Assert.Contains(game.Mails, m => m.From == "Verein" && m.Subject == "Kündigung?!");
    }

    [Fact]
    public void Contracts_command_lists_running_customers()
    {
        var (game, _, lena) = Running();
        game.Update(Days(0.5));
        var output = game.Terminal.Execute("contracts");
        Assert.Contains(lena.CustomerName, output);
        Assert.Contains("kiste1", output);
        Assert.Contains("Today so far", output);
    }

    [Fact]
    public void Bank_state_survives_save_and_old_saves_still_pay()
    {
        var (game, _, _) = Running();
        game.TakeLoan(200, 2);
        ToMidnight(game);
        game.Update(Days(0.3));
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(game.Loans.Single().DaysPaid, loaded.Loans.Single().DaysPaid);
        Assert.Equal(game.EarnedToday, loaded.EarnedToday);
        Assert.Equal(game.DailyStatements.Count, loaded.DailyStatements.Count);

        // Version 13: noch keine Bank; die halbe Woche kommt mit der nächsten Tagesabrechnung
        var root = System.Text.Json.Nodes.JsonNode.Parse(game.ToSaveJson())!.AsObject();
        root["Version"] = 13;
        root.Remove("Bank");
        var old = Game.FromSaveJson(root.ToJsonString());
        Assert.Empty(old.Loans);
        Assert.True(old.EarnedToday > game.EarnedToday);
    }
}
