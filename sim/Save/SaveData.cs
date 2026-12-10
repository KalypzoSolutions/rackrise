using System.Text.Json.Serialization;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using RackRise.Sim.Customers;

namespace RackRise.Sim.Save;

// Datenformat des Spielstands. Bei Änderungen SaveData.CurrentVersion erhöhen und alte Stände umwandeln oder ablehnen.

public sealed record SaveData(
    int Version,
    int Day,
    double SecondsIntoDay,
    decimal Balance,
    int Reputation,
    decimal ElectricityThisWeek,
    List<PartData> Inventory,
    List<ServerData> Servers,
    List<ContractData> Contracts,
    List<InquiryData> Inquiries,
    TerminalData Terminal,
    StatementData? LastStatement,
    // ab Version 2 (fehlt in Version 1 und wird beim Laden ergänzt)
    ulong RandomState = 0,
    List<MailData>? Mails = null,
    // ab Version 3
    List<ListingData>? Listings = null,
    List<DeliveryData>? Deliveries = null,
    int NextListingId = 1,
    // ab Version 4
    int DustSprays = 0,
    List<AlertData>? Alerts = null,
    List<string>? ActiveAlertKeys = null,
    int NextAlertId = 1,
    // ab Version 5 (M2-Rest: Strom & Wärme, Spieler, Kalle, Nebenjobs, Browser, Garage)
    PowerData? Power = null,
    PlayerData? Player = null,
    BuddyData? Buddy = null,
    WebData? Web = null,
    GarageData? Garage = null,
    SideJobData? SideJobs = null,
    List<TransactionData>? Transactions = null,
    List<HistoryData>? History = null,
    // ab Version 8 (D-025: Marktplatz, Warenkörbe, Pakete; ersetzt Listings/Deliveries)
    MarketData? Market = null,
    // ab Version 9 (D-028: eigene Dokumente auf dem Admin-PC)
    Dictionary<string, string>? Documents = null,
    // ab Version 14 (D-031): Tagesabrechnung und Bank
    BankData? Bank = null,
    // ab Version 15 (D-032): feste Ids für Befehle; Ids stehen an Teilen, Servern, Aufträgen und Anfragen
    int NextId = 1,
    // Alle Spieler mit eigenem Zustand (Mehrspieler Regel 2); fehlt: nur Spieler 1 aus Player
    List<PlayerStateData>? Players = null)
{
    public const int CurrentVersion = 15;

    /// <summary>Ältere Versionen, die beim Laden umgewandelt werden.</summary>
    public const int OldestSupportedVersion = 1;
}

public sealed record AlertData(int Id, int Day, string Server, string Text, bool Acknowledged, bool Critical = false);

public sealed record PowerData(double RoomCelsius, bool DoorOpen, bool OwnsFan, bool FanOn, bool OwnsAirConditioner, bool AirConditionerOn,
    bool AdminPcOn, bool FuseTripped, int FuseTrips, double HistoryTimer, double LastDoorOpenDay,
    // ab Version 14: Sicherungen einzeln, Stromzähler
    List<RackRise.Sim.Breaker>? BreakersOff = null, double MeterKwh = 0);

public sealed record HistoryData(double Day, double RoomCelsius, int Watts);

public sealed record PlayerData(double Energy, bool CoffeeMachineBroken, double RepairLeft, double CoffeeLeft, int CupsToday, int CupDay,
    double JitterUntilDay, RackRise.Sim.Bed Bed, bool WakeOnCriticalAlert, double? SleepUntilDay,
    // ab Version 15: wer den Kaffee bekommt, der gerade durchläuft
    int CoffeeFor = 1);

/// <summary>Ab Version 15: Zustand je Spieler (Mehrspieler Regel 2).</summary>
public sealed record PlayerStateData(int Id, string Name, string Color, Placement? Position, double Energy, int CupsToday, int CupDay,
    double JitterUntilDay, double? SleepUntilDay, bool OwnsLaptop,
    // eigene Konsolen nach Name (Spieler 1 ohne „konsole-1“, die steht in Terminal)
    Dictionary<string, TerminalData>? Consoles = null);

public sealed record ChatData(string From, string Text, int Day, string? Command);

public sealed record BuddyData(List<ChatData> Messages, List<string> SentTips, bool Muted, double NextJokeDay);

public sealed record WebData(List<RackRise.Sim.Purchase> Purchases, List<RackRise.Sim.WatchItem> Watchlist, List<string> Bookmarks, string CompanyName);

public sealed record GarageData(bool CordlessScrewdriver, bool MagneticBit, bool Laptop, int PowerStrips, int Switches, int LeftoverScrews, int DuckIndex,
    // ab Version 6: Geräte mit Ort (fehlt: aus PowerStrips/Switches erzeugt, Standardplätze)
    List<DeviceData>? Devices = null);

public sealed record DeviceData(int Id, DeviceKind Kind, Placement? Position,
    // ab Version 7: Kabel des Geräts (D-019)
    PortRef? Uplink = null, List<CablePoint>? UplinkRoute = null,
    // ab Version 11 (D-029): Modell (null = Funkloch Kistchen 4 bzw. Weichensteller Weiche 8), Zustand, Aufhängen, tote Ports, Stapel
    string? Model = null, double Condition = 100, bool Broken = false, bool Hung = false, List<int>? DeadPorts = null, string? StackedOn = null,
    // ab Version 13 (D-030): Zugang, Freigaben, VLANs, abgeschaltete Ports
    string? Password = null, List<RackRise.Sim.Servers.PortForward>? Forwards = null, List<RackRise.Sim.Servers.PortForward>? Denied = null,
    Dictionary<int, string>? Vlans = null, Dictionary<int, int>? PortVlans = null, List<int>? DisabledPorts = null,
    // ab Version 15: Id des Geräts als Teil
    int HardwareId = 0,
    // ab Version 15: wer es trägt (0 = niemand); nur beim Beitritt wiederhergestellt, sonst Standardplatz
    int CarriedBy = 0);

public sealed record SideJobData(List<string> Offers, int LastDay, int FlyerJobsDone, int ExtraInquiriesTomorrow);

public sealed record TransactionData(int Day, string Text, decimal Amount);

public sealed record MailData(string From, string Subject, string Body, int Day);

public sealed record ListingData(int Id, PartData Part, decimal Price, string Seller, string Text, bool Haggled);

public sealed record DeliveryData(PartData Part, int ArrivesOnDay, string From);

public sealed record MarketData(List<MarketListingData> Listings, List<ParcelData> Parcels, List<int> BitbasarCart, List<string> BlechbudeCart,
    List<string> SavedSearches, int NextParcelId, double BidBanUntil, double SpawnCarry, double MarketClock);

public sealed record MarketListingData(int Id, List<PartData> Parts, string Title, decimal Price, string Seller, string Text, bool Haggled,
    RackRise.Sim.Market.ListingKind Kind, double PostedAt, double EndsAt, int Stars, int StatedCondition, bool Untested, bool ExpressOffered,
    bool PickupOnly, bool BrokenOnArrival, double? GoneAt, decimal NpcLimit, decimal ValueEuro, decimal PlayerMaxBid, bool OutbidNotified, bool EndingNotified,
    // ab Version 10: Gebotsverlauf des Spielers
    List<RackRise.Sim.Market.PlayerBid>? PlayerBids = null,
    // ab Version 12: Komplettserver (D-027)
    bool CompleteServer = false, string? Missing = null, string Rough = "", int? BonusIndex = null, List<int>? DefectParts = null, bool Unwiped = false);

public sealed record ParcelData(int Id, RackRise.Sim.Market.Shop Shop, string From, List<PartData> Parts, RackRise.Sim.Market.Shipping Shipping,
    decimal ItemsEuro, decimal ShippingEuro, double OrderedAt, double ShipAt, double ArriveAt, bool FromAuction, bool Dented, bool Delivered, bool Cancelled,
    // ab Version 12: Komplettserver im großen Karton
    bool CompleteServer = false, bool Unwiped = false, bool Revealed = true);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ChassisData), "chassis")]
[JsonDerivedType(typeof(BoardData), "board")]
[JsonDerivedType(typeof(CpuData), "cpu")]
[JsonDerivedType(typeof(RamData), "ram")]
[JsonDerivedType(typeof(DriveData), "drive")]
[JsonDerivedType(typeof(PsuData), "psu")]
[JsonDerivedType(typeof(NicData), "nic")]
[JsonDerivedType(typeof(NetDeviceData), "netdevice")]
public abstract record PartData(string Name, decimal Price, double Condition)
{
    /// <summary>Ab Version 4: Teil ist kaputt.</summary>
    public bool Broken { get; init; }

    /// <summary>Ab Version 15: feste Id (0 = wird beim Laden vergeben).</summary>
    public int Id { get; init; }
}

public sealed record ChassisData(string Name, decimal Price, double Condition, FormFactor MaxBoard, int DriveBays, bool HotSwap, int Watts) : PartData(Name, Price, Condition);
public sealed record BoardData(string Name, decimal Price, double Condition, FormFactor FormFactor, CpuSocket Socket, MemoryGeneration Memory, int CpuSockets, int RamSlots, int OnboardNicGbit, int Watts) : PartData(Name, Price, Condition);
public sealed record CpuData(string Name, decimal Price, double Condition, CpuSocket Socket, int Cores, int Watts) : PartData(Name, Price, Condition);
public sealed record RamData(string Name, decimal Price, double Condition, MemoryGeneration Generation, int SizeGb, int Watts) : PartData(Name, Price, Condition);
public sealed record DriveData(string Name, decimal Price, double Condition, int SizeGb, int Watts, bool Ssd = false) : PartData(Name, Price, Condition);
public sealed record PsuData(string Name, decimal Price, double Condition, int CapacityWatts) : PartData(Name, Price, Condition);
public sealed record NicData(string Name, decimal Price, double Condition, int Gbit, int Watts) : PartData(Name, Price, Condition);

/// <summary>Router/Switch im Markt oder Paket (ab Version 11, D-029). Werte kommen aus dem Katalog.</summary>
public sealed record NetDeviceData(string Name, decimal Price, double Condition) : PartData(Name, Price, Condition);

public sealed record ServerData(
    string Name,
    List<PartData> Parts,
    bool PoweredOn,
    bool OsInstalled,
    StorageMode StorageMode,
    List<string> InstalledServices,
    List<string> RunningServices,
    double BootRemainingSeconds,
    JobData? Job,
    // ab Version 4: Platten im RAID 1, die noch nicht gespiegelt sind
    List<int>? UnsyncedDrives = null,
    // ab Version 5: Schrauben/Kabel je Teil (null = alles fest), Ort, Kabel, Laufzeit
    List<List<string>>? Assembly = null,
    ServerLocation Location = ServerLocation.Rack,
    int? RackSlot = null,
    bool PowerConnected = true,
    bool NetworkConnected = true,
    bool WobblyAfterCarry = false,
    double UpSeconds = 0,
    double OverheatSeconds = 0,
    string? PendingRebuild = null,
    // ab Version 6: freier Aufstellort (D-018)
    Placement? Position = null,
    // ab Version 7: Plätze und Verlauf der Kabel (D-019)
    PortRef? PowerPort = null, PortRef? NetworkPort = null, List<CablePoint>? PowerRoute = null, List<CablePoint>? NetworkRoute = null,
    // ab Version 11: worauf er steht (Stapeln, D-029)
    string? StackedOn = null,
    // ab Version 12: gebrauchter Komplettserver (D-027)
    bool PartsRevealed = true, string? OldData = null,
    // ab Version 15: feste Id; wer ihn trägt (bei Location Carried)
    int Id = 0, int CarriedBy = 1);

public sealed record JobData(JobKind Kind, string? Argument, double TotalSeconds, double RemainingSeconds);

public sealed record ContractData(
    string CustomerName,
    string Product,
    double AcceptedAtDay,
    ContractStatus Status,
    string? Server,
    string? CancelReason,
    int SlaMissesInARow,
    double ActiveSecondsThisWeek,
    double UpSecondsThisWeek,
    // ab Version 2
    int DurationWeeks = 0,
    decimal? WeeklyPrice = null,
    double? TermStartDay = null,
    int Renewals = 0,
    bool SlaMissedThisTerm = false,
    double OfflineSeconds = 0,
    bool ComplaintSent = false,
    // ab Version 5: weitere Server des Firmen-Clusters
    List<string>? ExtraServers = null,
    // ab Version 13: eigenes Netz (VLAN), nicht erreichbar seit
    bool OwnNetwork = false, double UnreachableSeconds = 0,
    // ab Version 14: Tagesabrechnung, nicht verlängern, Umzug
    double ActiveSecondsToday = 0, bool NoRenewal = false, double? MigrationEndsAt = null,
    // ab Version 15
    int Id = 0);

public sealed record LoanData(int Id, decimal Amount, int Weeks, decimal Interest, int TakenDay, int DaysPaid, decimal Overdue);

public sealed record CustomerLineData(string Customer, decimal Amount);

public sealed record DailyStatementData(int Day, List<CustomerLineData> Customers, decimal Electricity, decimal LoanRates, decimal LateFees, decimal OverdraftInterest);

public sealed record BankData(decimal ElectricityToday, decimal IncomeThisWeek, List<LoanData> Loans, int MissedLoanRates, int NextLoanId, List<DailyStatementData> Statements);

public sealed record InquiryData(string CustomerName, string Product, string Message, int DurationWeeks = 0, double? ExpiresAtDay = null, bool OwnNetwork = false, int Id = 0);

public sealed record TerminalData(string? Session, string Cwd, List<string> Log,
    // ab Version 15: per ssh angemeldetes Gerät bzw. Gerät, das gerade nach dem Passwort fragt (0 = keins)
    int Device = 0, int PendingDevice = 0, string? PendingUser = null);

public sealed record StatementData(int Week, decimal Income, decimal SlaCredits, decimal Electricity, int ReputationChange, List<string> CancelledCustomers);
