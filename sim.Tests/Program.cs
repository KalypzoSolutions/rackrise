using System.Text.Json;

namespace RackRise.Sim.Tests;

/// <summary>Einstieg für den zweiten Prozess im <see cref="LockstepTests"/>: „replay &lt;datei&gt;“ gibt eine Prüfsumme pro Spielstunde aus.</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args is not ["replay", var file]) return 2;
        var script = JsonSerializer.Deserialize<LockstepTests.Script>(File.ReadAllText(file))!;
        foreach (var hash in LockstepTests.Replay(script)) System.Console.WriteLine(hash);
        return 0;
    }
}
