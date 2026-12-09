namespace RackRise.Sim.Servers;

public enum JobKind { InstallOs, InstallPackage, RaidRebuild, Wipe }

/// <summary>
/// Arbeit, die auf einem Server Zeit braucht. Bewusst ohne Callback, damit sie sich speichern lässt;
/// was am Ende passiert, entscheidet <see cref="Game"/> anhand von <see cref="Kind"/>.
/// </summary>
public sealed class ServerJob(JobKind kind, string? argument, double totalSeconds, double? remainingSeconds = null)
{
    public JobKind Kind { get; } = kind;

    /// <summary>InstallOs: "raid1" oder "single"; InstallPackage: Paketname; RaidRebuild: Nummer der neuen Platte.</summary>
    public string? Argument { get; } = argument;

    public double TotalSeconds { get; } = totalSeconds;
    public double RemainingSeconds { get; private set; } = remainingSeconds ?? totalSeconds;
    public double Progress => 1 - RemainingSeconds / TotalSeconds;

    public string Description => Kind switch
    {
        JobKind.InstallOs => "System wird installiert",
        JobKind.RaidRebuild => "RAID 1 wird wiederhergestellt",
        JobKind.Wipe => "Platten werden gelöscht",
        _ => $"{Argument} wird installiert",
    };

    /// <summary>Gibt true zurück, wenn der Job in diesem Schritt fertig wurde.</summary>
    internal bool Advance(double seconds) => (RemainingSeconds -= seconds) <= 0;
}
