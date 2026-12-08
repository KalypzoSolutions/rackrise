namespace RackRise.Sim.Economy;

/// <summary>Wochenabrechnung.</summary>
public sealed record WeeklyStatement(
    int Week,
    decimal Income,
    decimal SlaCredits,
    decimal Electricity,
    int ReputationChange,
    IReadOnlyList<string> CancelledCustomers)
{
    public decimal Net => Income - SlaCredits - Electricity;
}
