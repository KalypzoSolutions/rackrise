namespace RackRise.Sim.Servers;

/// <summary>Ergebnis einer Spieler-Aktion. Bei Misserfolg sagt <see cref="Reason"/> auf Deutsch, warum.</summary>
public readonly record struct ActionResult(bool Ok, string? Reason)
{
    public static ActionResult Success { get; } = new(true, null);
    public static ActionResult Fail(string reason) => new(false, reason);
}
