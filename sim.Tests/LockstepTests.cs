using System.Diagnostics;
using System.Text.Json;
using RackRise.Sim.Market;
using RackRise.Sim.Parts;

namespace RackRise.Sim.Tests;

/// <summary>
/// Lockstep-Grundlage (Mehrspieler Technik 1 und 3, AUFGABEN Phase 29): Ein Bot spielt nur über Befehle; ein zweiter
/// Prozess spielt dieselben Befehle zur selben Spielzeit nach. Die Prüfsummen müssen jede Spielstunde gleich sein.
/// Ein eigener Prozess, weil String-Hashes je Prozess anders sind (Reihenfolge-Fehler fielen sonst nicht auf).
/// </summary>
public class LockstepTests
{
    private const int Hours = 72;
    private static readonly double Hour = Tuning.RealSecondsPerDay / 24;

    /// <summary>Was der zweite Prozess braucht: Startstand und Befehle je Spielstunde.</summary>
    public sealed record Script(string Save, List<List<string>> Commands);

    [Fact]
    public void Second_process_replaying_the_commands_gets_the_same_hash_every_hour()
    {
        var (script, hashes) = PlayBot(seed: 7);
        Assert.True(script.Commands.Sum(c => c.Count) > 20, "Der Bot hat zu wenig getan, der Test sagt dann nichts.");

        var file = Path.GetTempFileName();
        File.WriteAllText(file, JsonSerializer.Serialize(script));
        try
        {
            var psi = new ProcessStartInfo("dotnet", [typeof(LockstepTests).Assembly.Location, "replay", file]) { RedirectStandardOutput = true, RedirectStandardError = true };
            using var process = Process.Start(psi)!;
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            Assert.True(process.ExitCode == 0, error);
            Assert.Equal(hashes, output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse).ToList());
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void Replay_in_the_same_process_matches_too()
    {
        var (script, hashes) = PlayBot(seed: 8);
        Assert.Equal(hashes, Replay(script));
    }

    [Fact]
    public void Hash_changes_when_the_world_changes()
    {
        var game = Game.NewGame(1);
        var before = game.StateHash();
        game.Execute(new SetDoor(true));
        Assert.NotEqual(before, game.StateHash());
    }

    /// <summary>Nachspielen: jede Stunde erst die Zeit, dann die Befehle dieser Stunde, dann die Prüfsumme.</summary>
    public static List<ulong> Replay(Script script)
    {
        var game = Game.FromSaveJson(script.Save);
        var hashes = new List<ulong>();
        foreach (var hour in script.Commands)
        {
            game.Update(Hour);
            foreach (var json in hour) game.Execute(GameCommand.FromJson(json));
            hashes.Add(game.StateHash());
        }
        return hashes;
    }

    private static (Script, List<ulong>) PlayBot(ulong seed)
    {
        var save = Game.NewGame(seed).ToSaveJson();
        var game = Game.FromSaveJson(save);
        var script = new Script(save, []);
        var hashes = new List<ulong>();
        for (var h = 0; h < Hours; h++)
        {
            game.Update(Hour);
            var log = new List<string>();
            void Do(GameCommand c)
            {
                game.Execute(c);
                log.Add(c.ToJson());
            }
            Bot(game, h, Do);
            script.Commands.Add(log);
            hashes.Add(game.StateHash());
        }
        return (script, hashes);
    }

    /// <summary>Kleiner Bot: baut aus dem Startset einen Server, nimmt Kunden an, kauft und installiert.</summary>
    internal static void Bot(Game game, int hour, Action<GameCommand> act)
    {
        if (hour == 0)
        {
            act(new AddServer("kiste1"));
            var server = game.FindServer("kiste1")!;
            foreach (var part in game.Inventory.ToList()) act(new InstallPart(server.Id, part.Id));
            act(new PowerOn(server.Id));
            act(new BrewCoffee());
            return;
        }
        var kiste = game.FindServer("kiste1")!;
        if (kiste.IsUp && !kiste.OsInstalled && kiste.Job is null) act(new TerminalClick(kiste.Id, "install-os"));
        if (kiste.OsInstalled && kiste.Job is null && !kiste.IsServiceInstalled("nginx")) act(new TerminalClick(kiste.Id, "apt install nginx mariadb"));
        foreach (var inquiry in game.Inquiries.ToList())
            act(inquiry.Product.Dedicated || inquiry.Product.ServerCount > 1 ? new DeclineInquiry(inquiry.Id) : new AcceptInquiry(inquiry.Id));
        foreach (var c in game.Contracts.Where(c => c.Status == Customers.ContractStatus.WaitingForProvisioning).ToList())
            act(new Provision(c.Id, [kiste.Id]));
        if (hour % 6 == 0 && game.Listings.Where(l => l.Kind == ListingKind.FixedPrice && !l.PickupOnly).OrderBy(l => l.PriceEuro).FirstOrDefault() is { } cheap
            && game.Wallet.Balance > cheap.PriceEuro + 100)
            act(new BuyListing(cheap.Id));
        if (hour % 8 == 0) act(new TerminalInput(Game.MainConsole, "ls"));
        if (hour % 12 == 0) act(new SetDoor(hour % 24 == 0));
        foreach (var part in game.Inventory.Where(p => p is Drive && p.IsBroken).ToList()) act(new SellPart(part.Id));
    }
}
