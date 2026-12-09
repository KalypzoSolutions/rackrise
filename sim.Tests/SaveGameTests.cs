using RackRise.Sim.Customers;
using RackRise.Sim.Save;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

public class SaveGameTests
{
    /// <summary>Ein Spielstand mit möglichst viel Zustand: RAID, Dienste, laufender Job, Kunden, halbe Woche.</summary>
    private static Game BusyGame()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game, raid1: true, stableRouter: false); // echter Funkloch: muss nach dem Laden genauso hängen
        game.Terminal.Execute("apt install nginx");
        game.Update(Tuning.AptInstallSeconds);
        game.Terminal.Execute("apt install mariadb");
        game.Update(Tuning.AptInstallSeconds);
        game.Provision(game.AcceptInquiry(game.Inquiries.Single()), server);
        game.AddInquiry(new Inquiry("Verein", Product.Webhosting, "Hallo!"));
        game.Update(Days(3.3));
        game.Terminal.Execute("apt install docker"); // läuft beim Speichern noch
        game.Terminal.Execute("cd /var/log");
        game.Inventory.Add(Parts.Catalog.Drehscheibe());
        return game;
    }

    [Fact]
    public void Round_trip_keeps_the_whole_state()
    {
        var original = BusyGame();
        var loaded = Game.FromSaveJson(original.ToSaveJson());

        Assert.Equal(original.Clock.TotalDays, loaded.Clock.TotalDays, 6);
        Assert.Equal(original.Wallet.Balance, loaded.Wallet.Balance);
        Assert.Equal(original.Reputation.Value, loaded.Reputation.Value);
        Assert.Equal(original.Inventory.Select(p => p.Name), loaded.Inventory.Select(p => p.Name));

        var a = original.Servers.Single();
        var b = loaded.Servers.Single();
        Assert.Equal(a.Name, b.Name);
        Assert.Equal(a.Parts.Select(p => (p.Name, p.ConditionPercent)), b.Parts.Select(p => (p.Name, p.ConditionPercent)));
        Assert.Equal((a.IsPoweredOn, a.OsInstalled, a.StorageMode, a.StorageGb), (b.IsPoweredOn, b.OsInstalled, b.StorageMode, b.StorageGb));
        Assert.Equal(a.InstalledServices.Order(), b.InstalledServices.Order());
        Assert.Equal(a.RunningServices.Order(), b.RunningServices.Order());
        Assert.NotNull(b.Job);
        Assert.Equal(a.Job!.RemainingSeconds, b.Job!.RemainingSeconds);

        var ca = original.Contracts.Single();
        var cb = loaded.Contracts.Single();
        Assert.Equal((ca.CustomerName, ca.Product, ca.Status, ca.Server!.Name), (cb.CustomerName, cb.Product, cb.Status, cb.Server!.Name));
        Assert.Same(b, cb.Server);

        Assert.Equal(original.Inquiries, loaded.Inquiries);
        Assert.Equal(original.Terminal.Prompt, loaded.Terminal.Prompt);
        Assert.Equal(original.Terminal.Log, loaded.Terminal.Log);
    }

    [Fact]
    public void Loaded_game_continues_exactly_like_the_original()
    {
        var original = BusyGame();
        var loaded = Game.FromSaveJson(original.ToSaveJson());

        foreach (var game in new[] { original, loaded }) game.Update(Days(10));

        Assert.Equal(original.LastStatement, loaded.LastStatement with { CancelledCustomers = original.LastStatement!.CancelledCustomers });
        Assert.Equal(original.Wallet.Balance, loaded.Wallet.Balance);
        Assert.Equal(original.Reputation.Value, loaded.Reputation.Value);
        Assert.True(loaded.Servers.Single().IsServiceRunning("docker")); // Job lief nach dem Laden weiter
    }

    [Fact]
    public void Server_with_wrong_parts_in_save_is_rejected()
    {
        var json = Game.NewGame().ToSaveJson();
        var game = Game.NewGame();
        BuildStarterServer(game, stableRouter: false);
        var root = System.Text.Json.Nodes.JsonNode.Parse(game.ToSaveJson())!;
        var cpu = root["Servers"]![0]!["Parts"]!.AsArray().Single(p => (string?)p!["type"] == "cpu")!;
        cpu["Socket"] = "K3"; // passt nicht mehr aufs K1-Board
        var broken = root.ToJsonString();
        Assert.Throws<InvalidDataException>(() => Game.FromSaveJson(broken));
        Assert.NotNull(Game.FromSaveJson(json));
    }

    [Fact]
    public void Corrupt_or_foreign_saves_are_rejected()
    {
        Assert.Throws<InvalidDataException>(() => Game.FromSaveJson("{ kaputt"));
        Assert.Throws<InvalidDataException>(() => Game.FromSaveJson("null"));
        var future = Game.NewGame().ToSaveJson().Replace($"\"Version\": {SaveData.CurrentVersion}", "\"Version\": 999");
        Assert.Throws<InvalidDataException>(() => Game.FromSaveJson(future));
    }

    [Fact]
    public void Terminal_log_in_save_is_capped()
    {
        var game = Game.NewGame();
        for (var i = 0; i < Game.SavedLogLines + 50; i++) game.Terminal.Execute("help");
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(Game.SavedLogLines, loaded.Terminal.Log.Count);
        Assert.Equal(game.Terminal.Log[^1], loaded.Terminal.Log[^1]);
    }
}
