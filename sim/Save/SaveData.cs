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
    StatementData? LastStatement)
{
    public const int CurrentVersion = 1;
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ChassisData), "chassis")]
[JsonDerivedType(typeof(BoardData), "board")]
[JsonDerivedType(typeof(CpuData), "cpu")]
[JsonDerivedType(typeof(RamData), "ram")]
[JsonDerivedType(typeof(DriveData), "drive")]
[JsonDerivedType(typeof(PsuData), "psu")]
[JsonDerivedType(typeof(NicData), "nic")]
public abstract record PartData(string Name, decimal Price, int Condition);

public sealed record ChassisData(string Name, decimal Price, int Condition, FormFactor MaxBoard, int DriveBays, bool HotSwap, int Watts) : PartData(Name, Price, Condition);
public sealed record BoardData(string Name, decimal Price, int Condition, FormFactor FormFactor, CpuSocket Socket, MemoryGeneration Memory, int CpuSockets, int RamSlots, int OnboardNicGbit, int Watts) : PartData(Name, Price, Condition);
public sealed record CpuData(string Name, decimal Price, int Condition, CpuSocket Socket, int Cores, int Watts) : PartData(Name, Price, Condition);
public sealed record RamData(string Name, decimal Price, int Condition, MemoryGeneration Generation, int SizeGb, int Watts) : PartData(Name, Price, Condition);
public sealed record DriveData(string Name, decimal Price, int Condition, int SizeGb, int Watts) : PartData(Name, Price, Condition);
public sealed record PsuData(string Name, decimal Price, int Condition, int CapacityWatts) : PartData(Name, Price, Condition);
public sealed record NicData(string Name, decimal Price, int Condition, int Gbit, int Watts) : PartData(Name, Price, Condition);

public sealed record ServerData(
    string Name,
    List<PartData> Parts,
    bool PoweredOn,
    bool OsInstalled,
    StorageMode StorageMode,
    List<string> InstalledServices,
    List<string> RunningServices,
    double BootRemainingSeconds,
    JobData? Job);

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
    double UpSecondsThisWeek);

public sealed record InquiryData(string CustomerName, string Product, string Message);

public sealed record TerminalData(string? Session, string Cwd, List<string> Log);

public sealed record StatementData(int Week, decimal Income, decimal SlaCredits, decimal Electricity, int ReputationChange, List<string> CancelledCustomers);
