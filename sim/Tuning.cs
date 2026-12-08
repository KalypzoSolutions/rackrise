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

    // docs/features/customers/design.md, M2-Regeln 9–14
    public const double InquiryHour = 8;
    public const int InquiriesBase = 2;
    public const int ReputationPerExtraInquiry = 20;
    public const int MaxOpenInquiries = 6;
    public const double InquiryExpiryDays = 1;
    public const int FirstGeneratedInquiryDay = 2;
    public const int ReputationSmallBusiness = 30;
    public const int ReputationBigCustomers = 60;
    public const decimal DedicatedBaseEuro = 50m;
    public const decimal DedicatedEuroPerCore = 8m;
    public const int MinContractWeeks = 4;
    public const int MaxContractWeeks = 12;
    public const int DefaultContractWeeks = 8;
    public const double RenewalChanceClean = 70;
    public const double RenewalChanceAfterSlaMiss = 30;
    public const double AverageCoreUsage = 0.6;
    public const double OverloadThresholdPercent = 90;
    public const double OverloadZeroAtPercent = 120;
    public const double ComplaintAfterGameHours = 2;
    public const double ThankYouChance = 30;
    public const int MaxMails = 50;

    // docs/features/used-market/design.md
    public const int MarketListingsPerDay = 8;
    public const int MarketConditionMin = 30;
    public const int MarketConditionMax = 95;
    public const double MarketPriceFactorMin = 0.7;
    public const double MarketPriceFactorMax = 1.3;
    public const double HaggleSurePercent = 90;
    public const double HaggleRiskPercent = 70;
    public const double HaggleLuckChance = 50;
    public const int DeliveryDays = 1;
    public const decimal SellFactor = 0.5m;
    public const int ReputationDealer = 30;
    public const decimal DealerMarkup = 1.4m;
    public const int ReputationTierMittel = 20;
    public const int ReputationTierNeu = 45;

    // docs/features/wear/design.md (Raten in Zustandspunkten pro Spieltag Laufzeit)
    public const double WearHddPerDay = 0.8;
    public const double WearSsdPerDay = 0.4;
    public const double WearPsuPerDay = 0.2;
    public const double WearOtherPerDay = 0.05;
    public const int FailureBelowPercent = 25;
    public const double FailureChanceBelow25 = 10;
    public const int FailureCriticalPercent = 10;
    public const double FailureChanceBelow10 = 40;
    public const double RaidRebuildSeconds = 60;
    public const double BrokenRamRebootChancePerHour = 20;
    public const int DustBonus = 20;
    public const int DustMaxPercent = 90;
    public const decimal DustSprayEuro = 5m;
    public const decimal DisposalEuro = 2m;

    // docs/features/monitoring/design.md
    public const string MonitoringPackage = "node-exporter";
    public const double SlaAlertBufferPercent = 1;
    public const int MaxAlerts = 50;
}
