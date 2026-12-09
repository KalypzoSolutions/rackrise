namespace RackRise.Sim.Economy;

/// <summary>Ein Kredit beim Sparschwein (Bank Regeln 2–6): feste Tagesrate um Mitternacht.</summary>
public sealed class Loan(int id, decimal amount, int weeks, decimal interest, int takenDay)
{
    public int Id { get; } = id;
    public decimal Amount { get; } = amount;
    public int Weeks { get; } = weeks;
    public decimal Interest { get; } = interest;
    public int TakenDay { get; } = takenDay;
    public int Days => Weeks * Tuning.DaysPerWeek;
    public int DaysPaid { get; internal set; }
    /// <summary>Geplatzte, verschobene Raten (werden mit der nächsten Rate fällig).</summary>
    public decimal Overdue { get; internal set; }

    public decimal Total => Amount + Interest;
    /// <summary>Tagesrate; die letzte nimmt den Rundungsrest mit.</summary>
    public decimal RateFor(int dayIndex) =>
        dayIndex == Days - 1 ? Total - decimal.Round(Total / Days, 2) * (Days - 1) : decimal.Round(Total / Days, 2);
    public decimal DailyRate => RateFor(0);
    public int DaysLeft => Days - DaysPaid;
    /// <summary>Früh zurückzahlen: Rest-Tilgung ohne Zinsen der übrigen Tage, plus Verschobenes (Regel 5).</summary>
    public decimal PayoffEuro => decimal.Round(Amount * DaysLeft / Days, 2) + Overdue;
    public bool Done => DaysLeft == 0 && Overdue == 0;
}

/// <summary>Tagesabrechnung um Mitternacht (Kunden Regel 5).</summary>
public sealed record DailyStatement(int Day, IReadOnlyList<(string Customer, decimal Amount)> Customers, decimal Electricity,
    decimal LoanRates, decimal LateFees, decimal OverdraftInterest)
{
    public decimal Income => Customers.Sum(c => c.Amount);
    public decimal Net => Income - Electricity - LoanRates - LateFees - OverdraftInterest;
}
