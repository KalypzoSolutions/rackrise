using System.Text.Json.Nodes;
using RackRise.Sim.Customers;
using RackRise.Sim.Save;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>M2-Regeln 9–14 aus docs/features/customers/design.md.</summary>
public class CustomerFlowTests
{
    private const double WeekSeconds = Tuning.DaysPerWeek * Tuning.RealSecondsPerDay;
    private static readonly double InquiryTime = Tuning.InquiryHour / 24 * Tuning.RealSecondsPerDay;

    private static Game GameWithoutLena(ulong seed = 42, bool stableRouter = true)
    {
        var game = Game.NewGame(seed);
        if (stableRouter) StableRouter(game);
        game.DeclineInquiry(game.Inquiries.Single());
        return game;
    }

    [Fact]
    public void First_day_only_has_lena_then_inquiries_arrive_at_eight_every_morning()
    {
        var game = GameWithoutLena();
        game.Update(Days(1) + InquiryTime - 0.01);
        Assert.Empty(game.Inquiries);

        game.Update(0.02);
        Assert.Equal(Tuning.InquiriesBase + Tuning.StartReputation / Tuning.ReputationPerExtraInquiry, game.Inquiries.Count);
        Assert.All(game.Inquiries, i => Assert.Equal(game.Clock.TotalDays + 1, i.ExpiresAtDay!.Value, 3)); // Design: 1 Spieltag
    }

    [Fact]
    public void Unanswered_inquiries_expire_without_reputation_loss_and_lena_never_expires()
    {
        var game = Game.NewGame(1);
        game.Update(Days(1) + InquiryTime + 1);
        var first = game.Inquiries.Where(i => i.ExpiresAtDay is not null).ToList();
        Assert.NotEmpty(first);

        game.Update(Days(1)); // Design: Annahmefrist 1 Spieltag
        Assert.DoesNotContain(game.Inquiries, first.Contains);
        Assert.Contains(game.Inquiries, i => i.CustomerName.StartsWith("Lena"));
        Assert.Equal(Tuning.StartReputation, game.Reputation.Value);
    }

    [Fact]
    public void More_reputation_brings_more_inquiries()
    {
        var game = GameWithoutLena();
        game.Reputation.Change(40 - Tuning.StartReputation);
        game.Update(Days(1) + InquiryTime + 1);
        Assert.Equal(Tuning.InquiriesBase + 40 / Tuning.ReputationPerExtraInquiry, game.Inquiries.Count);
    }

    [Fact]
    public void Inbox_keeps_at_most_six_and_drops_the_oldest()
    {
        var game = GameWithoutLena();
        for (var i = 0; i < Tuning.MaxOpenInquiries + 1; i++)
            game.AddInquiry(new Inquiry($"Kunde {i}", Product.MiniVps, "hi", 4, 5));
        Assert.Equal(Tuning.MaxOpenInquiries, game.Inquiries.Count);
        Assert.DoesNotContain(game.Inquiries, i => i.CustomerName == "Kunde 0");
    }

    [Fact]
    public void Products_unlock_with_reputation()
    {
        Assert.DoesNotContain(Product.CompanyVps, Product.AvailableAt(Tuning.ReputationSmallBusiness - 1));
        Assert.DoesNotContain(Product.DedicatedServer, Product.AvailableAt(Tuning.ReputationSmallBusiness - 1));
        Assert.Contains(Product.CompanyVps, Product.AvailableAt(Tuning.ReputationSmallBusiness));
        Assert.Contains(Product.DedicatedServer, Product.AvailableAt(Tuning.ReputationSmallBusiness));

        var game = GameWithoutLena();
        var seen = new HashSet<Product>();
        for (var day = 0; day < 20; day++)
        {
            game.Update(Days(1));
            foreach (var i in game.Inquiries) seen.Add(i.Product);
        }
        Assert.DoesNotContain(Product.CompanyVps, seen);
        Assert.Contains(Product.MiniVps, seen);
        Assert.All(seen, p => Assert.True(p.MinReputation <= game.Reputation.Value));
    }

    [Fact]
    public void Generated_inquiries_have_a_duration_between_four_and_twelve_weeks()
    {
        var game = GameWithoutLena();
        var durations = new List<int>();
        for (var day = 0; day < 30; day++)
        {
            game.Update(Days(1));
            durations.AddRange(game.Inquiries.Select(i => i.DurationWeeks));
        }
        Assert.All(durations, d => Assert.InRange(d, Tuning.MinContractWeeks, Tuning.MaxContractWeeks));
        Assert.True(durations.Distinct().Count() > 3);
    }

    [Fact]
    public void Same_seed_gives_the_same_inquiries()
    {
        static List<string> Run(ulong seed)
        {
            var game = GameWithoutLena(seed);
            game.Update(Days(3));
            return game.Inquiries.Select(i => $"{i.CustomerName}|{i.Product.Name}|{i.Message}|{i.DurationWeeks}").ToList();
        }
        Assert.Equal(Run(7), Run(7));
        Assert.NotEqual(Run(7), Run(8));
    }

    private static Contract ProvisionMiniVps(Game game, Servers.Server server, int weeks, string name = "Kunde")
    {
        game.AddInquiry(new Inquiry(name, Product.MiniVps, "hi", weeks));
        var contract = game.AcceptInquiry(game.Inquiries.Last());
        Assert.True(game.Provision(contract, server).Ok);
        return contract;
    }

    [Fact]
    public void About_seventy_percent_renew_after_a_clean_term()
    {
        var renewed = 0;
        const int runs = 200;
        for (ulong seed = 0; seed < runs; seed++)
        {
            var game = GameWithoutLena(seed);
            var contract = ProvisionMiniVps(game, ReadyServer(game), Tuning.MinContractWeeks);
            game.Update(Days(Tuning.MinContractWeeks * Tuning.DaysPerWeek) + 1);
            if (contract.Renewals == 1) renewed++;
            else Assert.Equal(ContractStatus.Ended, contract.Status);
        }
        Assert.InRange(renewed * 100.0 / runs, 60, 80); // Design: 70 %
    }

    [Fact]
    public void After_an_sla_miss_only_about_thirty_percent_renew()
    {
        var renewed = 0;
        const int runs = 200;
        for (ulong seed = 0; seed < runs; seed++)
        {
            var game = GameWithoutLena(seed);
            var server = ReadyServer(game);
            var contract = ProvisionMiniVps(game, server, Tuning.MinContractWeeks);
            server.PowerOff();
            game.Update(WeekSeconds - Tuning.InstallOsSeconds); // eine Woche offline: ein Verstoß
            server.PowerOn();
            game.Update(Days(3 * Tuning.DaysPerWeek) + Tuning.InstallOsSeconds + 1); // knapp über das Laufzeit-Ende
            Assert.True(contract.Renewals == 1 || contract.Status == ContractStatus.Ended);
            if (contract.Renewals == 1) renewed++;
        }
        Assert.InRange(renewed * 100.0 / runs, 20, 40); // Design: 30 %
    }

    [Fact]
    public void Ended_contract_frees_the_server_and_pays_its_last_partial_week()
    {
        // Seed suchen, bei dem der Kunde nicht verlängert.
        for (ulong seed = 0; ; seed++)
        {
            var game = GameWithoutLena(seed);
            var server = ReadyServer(game);
            var contract = ProvisionMiniVps(game, server, Tuning.MinContractWeeks);
            var termEnd = contract.TermEndDay!.Value;
            game.Update(Days(termEnd) - Tuning.InstallOsSeconds + Days(1)); // bis einen Tag nach dem Ende
            if (contract.Status != ContractStatus.Ended) continue;

            Assert.Empty(game.ContractsOn(server));
            Assert.Contains(game.Mails, m => m.From == contract.CustomerName && m.Subject == "Laufzeit endet");

            game.Update(WeekSeconds * 2);
            // Laufzeit endet in Woche 5 kurz nach Beginn (install-os-Sekunden): Woche 5 zahlt nur diesen Rest.
            Assert.Equal(0m, game.LastStatement!.Income);
            return;
        }
    }

    [Fact]
    public void Overload_above_ninety_percent_cuts_availability()
    {
        var game = GameWithoutLena();
        var server = ReadyServer(game); // 4 Kerne, 16 GB
        for (var i = 0; i < 6; i++) ProvisionMiniVps(game, server, 8, $"VPS {i}");
        Assert.Equal(90, game.CpuLoadPercent(server), 6); // 6 × 0,6 ÷ 4
        Assert.Equal(1, game.AvailabilityFactor(server));

        var seventh = ProvisionMiniVps(game, server, 8, "VPS 6");
        Assert.Equal(105, game.CpuLoadPercent(server), 6);
        Assert.Equal(0.5, game.AvailabilityFactor(server), 6);

        ProvisionMiniVps(game, server, 8, "VPS 7");
        Assert.Equal(0, game.AvailabilityFactor(server));

        game.Update(WeekSeconds - Tuning.InstallOsSeconds);
        Assert.True(game.LastStatement!.SlaCredits > 0);
        Assert.True(seventh.SlaMissedThisTerm);
    }

    [Fact]
    public void Customers_complain_once_after_two_game_hours_offline()
    {
        var game = GameWithoutLena();
        var server = ReadyServer(game);
        var contract = ProvisionMiniVps(game, server, 8, "Mia");
        server.PowerOff();

        var twoHours = 2.0 / 24 * Tuning.RealSecondsPerDay; // Design: 2 Spielstunden
        game.Update(twoHours - 0.5);
        Assert.DoesNotContain(game.Mails, m => m.From == "Mia");
        game.Update(1);
        Assert.Single(game.Mails, m => m.From == "Mia" && m.Subject == "Störung!!!");
        game.Update(twoHours * 3);
        Assert.Single(game.Mails, m => m.From == "Mia" && m.Subject == "Störung!!!");
        Assert.True(contract.ComplaintSent);
    }

    [Fact]
    public void Dedicated_server_needs_an_empty_server_and_costs_by_cores()
    {
        var game = GameWithoutLena();
        var server = ReadyServer(game);
        ProvisionMiniVps(game, server, 8);

        game.AddInquiry(new Inquiry("Socken24", Product.DedicatedServer, "alles meins"));
        var dedicated = game.AcceptInquiry(game.Inquiries.Last());
        Assert.Contains("für sich allein", game.Provision(dedicated, server).Reason);

        game.Inventory.AddRange(Parts.Catalog.StarterKit());
        var second = ReadyServer(game, "kiste2");
        Assert.True(game.Provision(dedicated, second).Ok);
        Assert.Equal(Tuning.DedicatedBaseEuro + Tuning.DedicatedEuroPerCore * second.Cores, dedicated.WeeklyPriceEuro);
        Assert.Equal(second.Cores, game.AllocatedCores(second));
        Assert.Equal(0, game.FreeRamGb(second));

        game.AddInquiry(new Inquiry("Noch wer", Product.MiniVps, "hi"));
        Assert.Contains("dedizierten", game.Provision(game.AcceptInquiry(game.Inquiries.Last()), second).Reason);
    }

    [Fact]
    public void Save_keeps_random_state_mails_and_contract_terms()
    {
        var game = GameWithoutLena(3, stableRouter: false);
        var server = ReadyServer(game, stableRouter: false);
        var contract = ProvisionMiniVps(game, server, 5, "Mia");
        server.PowerOff();
        game.Update(Days(2.2));

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(game.Random.State, loaded.Random.State);
        Assert.Equal(game.Mails, loaded.Mails);
        Assert.Equal(game.Inquiries, loaded.Inquiries);
        var c = loaded.Contracts.Single();
        Assert.Equal((contract.DurationWeeks, contract.TermStartDay, contract.WeeklyPriceEuro, contract.ComplaintSent),
            (c.DurationWeeks, c.TermStartDay, c.WeeklyPriceEuro, c.ComplaintSent));

        game.Update(Days(5));
        loaded.Update(Days(5));
        Assert.Equal(game.Inquiries, loaded.Inquiries);
        Assert.Equal(game.Mails, loaded.Mails);
    }

    [Fact]
    public void Version_one_saves_still_load()
    {
        var game = Game.NewGame(5);
        var server = ReadyServer(game);
        Assert.True(game.Provision(game.AcceptInquiry(game.Inquiries.Single()), server).Ok);

        var node = JsonNode.Parse(game.ToSaveJson())!.AsObject();
        node["Version"] = 1;
        node.Remove("RandomState");
        node.Remove("Mails");
        foreach (var c in node["Contracts"]!.AsArray())
            foreach (var key in new[] { "DurationWeeks", "WeeklyPrice", "TermStartDay", "Renewals", "SlaMissedThisTerm", "OfflineSeconds", "ComplaintSent" })
                c!.AsObject().Remove(key);

        var loaded = Game.FromSaveJson(node.ToJsonString());
        var contract = loaded.Contracts.Single();
        Assert.Equal(Tuning.DefaultContractWeeks, contract.DurationWeeks);
        Assert.Equal(Product.MiniVps.WeeklyPriceEuro, contract.WeeklyPriceEuro);
        Assert.Equal(loaded.Clock.TotalDays, contract.TermStartDay!.Value, 6);
        Assert.NotEqual(0UL, loaded.Random.State);
        Assert.Equal(SaveData.CurrentVersion, JsonNode.Parse(loaded.ToSaveJson())!["Version"]!.GetValue<int>());
    }
}
