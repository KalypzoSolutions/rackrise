namespace RackRise.Sim.Servers;

/// <summary>Ergebnis einer Spieler-Aktion. Bei Misserfolg sagt <see cref="Reason"/> auf Deutsch, warum.</summary>
public readonly record struct ActionResult(bool Ok, string? Reason)
{
    public static ActionResult Success { get; } = new(true, null);
    public static ActionResult Fail(string reason) => new(false, reason);
}

/// <summary>Ergebnis einer Spieler-Aktion mit Rückgabewert.</summary>
public readonly record struct ActionResult<T>(bool Ok, T? Value, string? Reason)
{
    public static ActionResult<T> Success(T value) => new(true, value, null);
    public static ActionResult<T> Fail(string reason) => new(false, default, reason);
}
