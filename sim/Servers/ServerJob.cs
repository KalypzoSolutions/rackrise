namespace RackRise.Sim.Servers;

/// <summary>Arbeit, die auf einem Server Zeit braucht (OS-Installation, Paket-Installation).</summary>
public sealed class ServerJob(string description, double seconds, Action onComplete)
{
    public string Description { get; } = description;
    public double TotalSeconds { get; } = seconds;
    public double RemainingSeconds { get; private set; } = seconds;
    public double Progress => 1 - RemainingSeconds / TotalSeconds;

    /// <summary>Gibt true zurück, wenn der Job in diesem Schritt fertig wurde.</summary>
    internal bool Advance(double seconds)
    {
        RemainingSeconds -= seconds;
        if (RemainingSeconds > 0) return false;
        onComplete();
        return true;
    }
}
