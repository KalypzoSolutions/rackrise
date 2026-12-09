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
    // Bitbasar als großer Marktplatz (docs/features/used-market/design.md, Regel 11, D-025)
    public const int MarketListingsTarget = 150;
    public const double MarketNewPerHourDay = 3;
    public const double MarketNewPerHourNight = 0.5;
    public const double MarketDayStartHour = 8, MarketDayEndHour = 22;
    public const double ListingMinDays = 1, ListingMaxDays = 7;
    public static readonly double[] TierWeights = [45, 30, 12]; // Stufe 1/2/3; E1 10 und E2 3, sobald der Katalog sie hat
    public const double NoveltyPriceFactor = 1.5;
    public const double BargainChance = 10, RipOffChance = 12.5;
    public const double BargainFactorMin = 0.35, BargainFactorMax = 0.6;
    public const double RipOffFactorMin = 1.6, RipOffFactorMax = 2.5;
    public const double BargainGoneHours = 3;
    public const double NormalSoldChance = 25;
    public const double AuctionChance = 30;
    public const double AuctionStartMaxFactor = 0.5;
    public const double NpcBidMin = 0.6, NpcBidMax = 1.1;
    public const double UntestedChance = 12, UntestedPriceFactor = 0.5, UntestedBrokenChance = 30;
    public const int LowStarsLieMax = 25;
    public const double BundleChance = 5;
    public const double ExpressSellerChance = 50, PickupOnlyChance = 4;
    public const double BidBanDays = 1;
    // Versand (Regel 12)
    public const decimal BitbasarSparEuro = 1.99m, BitbasarStandardEuro = 4.99m, BitbasarExpressEuro = 12.99m;
    public const int SparMinDays = 2, SparMaxDays = 4, StandardDays = 2, ExpressDays = 1;
    public const double DentChance = 10;
    public const int DentPoints = 5;
    public const decimal BlechbudeStandardEuro = 5.99m, BlechbudeFreeFromEuro = 150m, BlechbudeExpressEuro = 9.99m, CourierEuro = 24.99m;
    public const double ExpressOrderBeforeHour = 14, ExpressArriveHour = 18, CourierHours = 2;
    public const int MarketConditionMin = 30;
    public const int MarketConditionMax = 95;
    public const double MarketPriceFactorMin = 0.7;
    public const double MarketPriceFactorMax = 1.3;
    public const double HaggleSurePercent = 90;
    public const double HaggleRiskPercent = 70;
    public const double HaggleLuckChance = 50;
    public const decimal SellFactor = 0.5m;
    public const int ReputationDealer = 30;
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
    public const double TemperatureAlertCelsius = 40;
    public const double PowerAlertPercent = 90;
    public const int HistoryHours = 24;

    // docs/features/customers/design.md, Regel 10 (Firmen-Cluster)
    public const int ClusterServers = 3;
    public const decimal ClusterEuroPerWeek = 250m;
    public const double ClusterSlaPercent = 99.5;
    public const int ClusterWeeks = 12;

    // docs/features/power-heat/design.md
    public const int FuseLimitWatts = 3000;
    public const int AdminPcWatts = 150;
    public const int CoffeeBrewWatts = 1000;
    public const int FanWatts = 50;
    public const int AirConditionerWatts = 900;
    public const double OutsideCelsius = 20;
    public const double CelsiusPer100Watts = 0.6;
    public const double DoorCoolingCelsius = 5;
    public const double FanCoolingCelsius = 3;
    public const double AirConditionerCoolingCelsius = 10;
    public const decimal FanEuro = 80m;
    public const decimal AirConditionerEuro = 400m;
    public const double HotWearCelsius = 35;
    public const double HotWearFactor = 2;
    public const double ThrottleCelsius = 45;
    public const double ThrottleLoadFactor = 1.5;
    public const double ShutdownCelsius = 55;

    // docs/features/coffee/design.md
    public const double EnergyStart = 100;
    public const double EnergyDrainSecondsPerPoint = 10;
    public const double CoffeeBrewSeconds = 10;
    public const double CoffeeEnergy = 35;
    public const decimal CoffeeEuro = 0.5m;
    public const int CupsBeforeJitter = 4;
    public const double JitterGameHours = 1;
    public const double TiredBelow = 30;
    public const double TiredFactor = 1.5;
    public const double PassOutDays = 0.25;
    public const double EnergyAfterPassOut = 60;
    public const double CoffeeMachineBreakChance = 3;
    public const decimal CoffeeRepairEuro = 30m;
    public const double CoffeeRepairSeconds = 20;
    public const decimal CoffeeMachineEuro = 60m;
    public const double WithdrawalFactor = 2;

    // docs/features/sleep/design.md
    public const double SleepAllowedBelow = 80;
    public const double NightStartHour = 23;
    public const double NightEndHour = 6;
    public const double NightDrainFactor = 2;
    public const double WakeUpHour = 7;
    public const double NapHours = 2;
    public const double SleepRealSecondsPerGameHour = 0.5;
    public const double EnergyPerHourMat = 12;
    public const double EnergyPerHourCot = 18;
    public const decimal CotEuro = 40m;
    public const double EnergyPerHourSofa = 25;
    public const decimal SofaEuro = 120m;

    // docs/features/side-jobs/design.md
    public const int SideJobsPerDay = 3;
    public const double SideJobDays = 0.25;
    public const int FlyerExtraInquiries = 2;
    public const double FunnyAnswerBonusChance = 50;
    public const decimal FunnyAnswerBonusEuro = 5m;
    public const double PrinterFailChance = 20;
    public const decimal PrinterFailEuro = 10m;
    public const double CakeEnergy = 30;

    // docs/features/buddy/design.md
    public const double BuddyDelaySeconds = 3;
    public const double BuddyJokeEveryDays = 2;
    public const int MaxChatMessages = 60;

    // docs/features/easter-eggs/design.md
    public const double SunBlindAfterDays = 2;
    public const double AltarAfterDays = 7;
    public const double UptimeCommentAfterDays = 7;

    // docs/features/server-assembly/design.md, Regeln 9–13
    public const double ScrewSecondsScrewdriver = 0.6;
    public const double ScrewSecondsCordless = 0.2;
    public const decimal CordlessScrewdriverEuro = 35m;
    public const double ScrewDropChance = 5;
    public const double ScrewSearchSeconds = 2;
    public const decimal MagneticBitEuro = 4m;
    public const double CableSeconds = 0.8;
    public const double CarrySpeedFactor = 0.6;
    public const int PowerStripSockets = 6;
    public const int WallSockets = 3; // Garage: socket_door, socket_bench, socket_shelf (Zusammenbau Regel 13)
    public const decimal PowerStripEuro = 15m;
    public const double InspectionSeconds = 2;
    public const int ShelfSlots = 12;
    public const double CpuFanMissingShutdownSeconds = 300;
    public const double MissingPasteCelsius = 15;
    public const double MissingPastePerformance = 0.8;
    public const double LooseScrewWearFactor = 2;
    public const double OpenCaseDustFactor = 1.5;

    // docs/features/hardware-catalog/design.md Abschnitt 7 Regel 5 (Listenpreis, D-027) und Abschnitt 10 (Netzwerkgeräte, D-029)
    public static decimal ListFactor(string stage) => stage switch { "1" => 5m, "2" => 3m, "3" => 2m, _ => 1.3m };

    /// <summary>Listenpreis = Marktwert × Listenfaktor, auf 5 € gerundet, mindestens <paramref name="minimum"/>.</summary>
    public static decimal ListPrice(decimal marketValue, string stage, decimal minimum) =>
        Math.Max(minimum, decimal.Round(marketValue * ListFactor(stage) / 5m, 0, MidpointRounding.AwayFromZero) * 5m);

    // Mindest-Listenpreis je Kategorie (Abschnitt 7 Regel 5)
    public const decimal MinListCpu = 80m, MinListBoard = 70m, MinListRam = 30m, MinListDrive = 40m, MinListPsu = 45m, MinListChassis = 50m, MinListNic = 25m;
    public const double NetworkWearFactor = 0.5;          // × Netzteil-Rate
    public const double NetworkListingPercent = 10;       // Anteil Netzwerk-Inserate im Bitbasar
    public const double NetworkBundlePercent = 20;        // [ANNAHME] davon „Switch + Router im Paket“ aus Firmenauflösung
    public const double NetworkPortFailurePercent = 50;   // [ANNAHME] Ausfall trifft nur einen Port statt des ganzen Geräts

    // docs/features/network-admin/design.md Regeln 1–5 (D-030)
    public const string LanPrefix = "192.168.178.";
    public const int MaxManagedSwitchAddresses = 7;      // .3–.9
    public const int MinPasswordLength = 6;              // [ANNAHME]
    public const double ReachabilityGraceGameHours = 1;  // Schonfrist fehlende Portfreigabe
    public const int ReputationOwnNetwork = 40;
    public const decimal OwnNetworkPriceFactor = 1.2m;
    public const double OwnNetworkPercent = 30;          // [ANNAHME] Anteil der Firmenanfragen mit „eigenem Netz“

    // docs/features/used-market/design.md Regel 13 (Komplettserver, D-027)
    public const double CompleteServerPercent = 8;
    public const double SalvageFactorMin = 0.5, SalvageFactorMax = 0.8;
    public const double CompleteMissingPercent = 15, CompleteBonusPercent = 10;
    public const int CompleteConditionMin = 20, CompleteConditionMax = 95;
    public const double CompleteDefectPercent = 20;      // ungetestet: je Teil
    public const double CompleteUnwipedPercent = 25;
    public const double CompleteNicPercent = 30;         // [ANNAHME] „manchmal eine Netzwerkkarte“
    public const int CompleteFullListStars = 4;
    public const double WipeGameMinutes = 10;

    // docs/features/server-assembly/design.md Regel 15 (Stapeln, D-029)
    public const double StackMinOverlap = 0.7;
    public const int StackMaxLevels = 4;
    public const double StackMaxTopMeters = 1.9;
    public const double StackHeatWearFactor = 1.2;
    public const double TowerWidth = 0.22, TowerHeight = 0.50, TowerDepth = 0.48; // Blechkiste-Modell
    public const double PowerStripWidth = 0.36, PowerStripHeight = 0.05, PowerStripDepth = 0.07;

    // docs/features/terminal/design.md (Laptop, D-005)
    public const decimal LaptopEuro = 150m;

    // docs/features/server-assembly/design.md Regel 16 (Lagerregal) und docs/features/used-market/design.md Regel 14 (Packpferd)
    public const int StorageServerSlots = 6;

    /// <summary>Zählerstand bei Spielbeginn (power-heat Regel 9): der Vormieter hat schon ordentlich verbraucht.</summary>
    public const double MeterStartKwh = 4711.0;

    // docs/features/bank/design.md (D-031)
    public const decimal LoanInterestPerWeek = 0.03m, LoanStepEuro = 50m, LoanLateFeeEuro = 10m, OverdraftInterestPerDay = 0.005m;
    public const int MaxLoans = 2, LoanBlockAfterMisses = 3, DailyStatementsKept = 7;
    public static readonly int[] LoanWeeks = [1, 2, 4];
    public static decimal CreditLimit(int reputation) => reputation >= 60 ? 6000m : reputation >= 30 ? 2000m : 500m;

    // docs/features/customers/design.md Regeln 16–17 (D-031)
    public const double MigrationBaseMinutes = 30, MigrationMinutesPer10Gb = 1;
    public const int ReputationLossPlayerCancel = 10;
    public const decimal PackpferdStandardEuro = 3.99m, PackpferdFreeFromEuro = 39m, PackpferdGallopEuro = 6.99m;
    public const int PackpferdStandardDays = 2, PackpferdGallopDays = 1;
}
