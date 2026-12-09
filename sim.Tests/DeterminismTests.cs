using RackRise.Sim.Parts;

namespace RackRise.Sim.Tests;

/// <summary>
/// Grundlage für den Mehrspieler (docs/features/multiplayer/design.md, Technik 3; AUFGABEN Phase 29):
/// gleiche Startwerte und gleiche Aktionen ergeben dieselbe Welt, und ein geladener Stand läuft genauso weiter.
/// </summary>
public class DeterminismTests
{
    private const double Hour = Tuning.RealSecondsPerDay / 24;

    /// <summary>Spielt einen Bot-Durchlauf und gibt die Prüfsumme nach jeder Spielstunde zurück.</summary>
    private static List<string> Run(Game game, int hours, int startHour = 0)
    {
        var hashes = new List<string>();
        for (var hour = startHour; hour < startHour + hours; hour++)
        {
            game.Update(Hour);
            if (hour % 4 == 0) PlaythroughTests.Act(game);
            hashes.Add(game.StateHash());
        }
        return hashes;
    }

    [Fact]
    public void Same_seed_and_actions_give_the_same_hash_every_hour()
    {
        var a = Run(Game.NewGame(seed: 7), hours: 72);
        var b = Run(Game.NewGame(seed: 7), hours: 72);
        Assert.Equal(a, b);
        Assert.True(a.Distinct().Count() > 60, "Die Welt ändert sich kaum: Prüfsumme sieht zu wenig.");
    }

    [Fact]
    public void Different_seeds_give_different_worlds()
    {
        Assert.NotEqual(Game.NewGame(seed: 1).StateHash(), Game.NewGame(seed: 2).StateHash());
    }

    [Fact]
    public void A_loaded_save_continues_exactly_like_the_original()
    {
        var original = Game.NewGame(seed: 11);
        Run(original, hours: 30);

        var copy = Game.FromSaveJson(original.ToSaveJson());
        Assert.Equal(original.StateHash(), copy.StateHash());

        var expected = Run(original, hours: 48, startHour: 30);
        var actual = Run(copy, hours: 48, startHour: 30);
        for (var i = 0; i < expected.Count; i++)
            Assert.True(expected[i] == actual[i], $"Geladener Stand weicht nach {i + 1} Spielstunden ab.");
    }

    [Fact]
    public void Hash_ignores_noise_in_the_last_digits_but_sees_real_changes()
    {
        var game = Game.NewGame(seed: 3);
        var drive = game.Inventory.OfType<Drive>().First();
        var before = game.StateHash();

        drive.Condition += 1e-9;
        Assert.Equal(before, game.StateHash());

        drive.Condition += 0.01;
        Assert.NotEqual(before, game.StateHash());
    }
}
