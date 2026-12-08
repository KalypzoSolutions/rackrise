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
    int NextAlertId = 1)
{
    public const int CurrentVersion = 4;

    /// <summary>Ältere Versionen, die beim Laden umgewandelt werden.</summary>
    public const int OldestSupportedVersion = 1;
}

public sealed record AlertData(int Id, int Day, string Server, string Text, bool Acknowledged);

public sealed record MailData(string From, string Subject, string Body, int Day);

public sealed record ListingData(int Id, PartData Part, decimal Price, string Seller, string Text, bool Haggled);

public sealed record DeliveryData(PartData Part, int ArrivesOnDay, string From);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ChassisData), "chassis")]
[JsonDerivedType(typeof(BoardData), "board")]
[JsonDerivedType(typeof(CpuData), "cpu")]
[JsonDerivedType(typeof(RamData), "ram")]
[JsonDerivedType(typeof(DriveData), "drive")]
[JsonDerivedType(typeof(PsuData), "psu")]
[JsonDerivedType(typeof(NicData), "nic")]
public abstract record PartData(string Name, decimal Price, double Condition)
{
    /// <summary>Ab Version 4: Teil ist kaputt.</summary>
    public bool Broken { get; init; }
}

public sealed record ChassisData(string Name, decimal Price, double Condition, FormFactor MaxBoard, int DriveBays, bool HotSwap, int Watts) : PartData(Name, Price, Condition);
public sealed record BoardData(string Name, decimal Price, double Condition, FormFactor FormFactor, CpuSocket Socket, MemoryGeneration Memory, int CpuSockets, int RamSlots, int OnboardNicGbit, int Watts) : PartData(Name, Price, Condition);
public sealed record CpuData(string Name, decimal Price, double Condition, CpuSocket Socket, int Cores, int Watts) : PartData(Name, Price, Condition);
public sealed record RamData(string Name, decimal Price, double Condition, MemoryGeneration Generation, int SizeGb, int Watts) : PartData(Name, Price, Condition);
public sealed record DriveData(string Name, decimal Price, double Condition, int SizeGb, int Watts, bool Ssd = false) : PartData(Name, Price, Condition);
public sealed record PsuData(string Name, decimal Price, double Condition, int CapacityWatts) : PartData(Name, Price, Condition);
public sealed record NicData(string Name, decimal Price, double Condition, int Gbit, int Watts) : PartData(Name, Price, Condition);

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
    List<int>? UnsyncedDrives = null);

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
    bool ComplaintSent = false);

public sealed record InquiryData(string CustomerName, string Product, string Message, int DurationWeeks = 0, double? ExpiresAtDay = null);

public sealed record TerminalData(string? Session, string Cwd, List<string> Log);

public sealed record StatementData(int Week, decimal Income, decimal SlaCredits, decimal Electricity, int ReputationChange, List<string> CancelledCustomers);
