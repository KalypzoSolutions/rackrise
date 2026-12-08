namespace RackRise.Sim;

/// <summary>
/// Alle Tuning-Zahlen an einem Ort. Die Quelle jeder Zahl ist die Feature-Notiz in docs/features/.
/// Ändert sich eine Zahl hier, die Notiz mit anpassen.
/// </summary>
public static class Tuning
{
    // docs/features/server-assembly/design.md
    public const double PartInstallSeconds = 1.5;
    public const double PartRemoveSeconds = 1.0;

    // docs/features/terminal/design.md
    public const double InstallOsSeconds = 20;
    public const double AptInstallSeconds = 5;
    public const double ClickPathFactor = 2;
    public const double RebootSeconds = 15;
    public const int SmartWarnPercent = 60;
    public const int SmartFailPercent = 25;

    // docs/features/customers/design.md
    public const double RealSecondsPerDay = 240;
    public const int DaysPerWeek = 7;
    public const decimal OverdraftLimitEuro = -300m;
    public const double ProvisionDeadlineDays = 1;
    public const int StartReputation = 10;
    public const int ReputationPerGoodWeek = 1;
    public const int MaxReputationGainPerWeek = 5;
    public const int ReputationLossSlaMiss = 5;
    public const int ReputationLossMissedProvision = 3;
    public const decimal SlaMissCreditFactor = 0.5m;
    public const int SlaMissesUntilCancel = 2;
    public const decimal ElectricityEuroPerKwh = 0.35m;
}
