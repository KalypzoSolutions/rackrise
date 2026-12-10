using RackRise.Sim.Customers;
using RackRise.Sim.Economy;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Tagesabrechnung um Mitternacht (Kunden Regel 5, D-031) und Bank „Sparschwein“ (docs/features/bank/design.md):
/// Kredite mit Tagesraten, geplatzte Raten, Dispozinsen.
/// </summary>
public sealed partial class Game
{
    private decimal _electricityToday;
    private decimal _incomeThisWeek;
    private readonly List<Loan> _loans = [];
    private readonly List<DailyStatement> _dailyStatements = [];
    private int _nextLoanId = 1;

    public IReadOnlyList<Loan> Loans => _loans;
    public IReadOnlyList<DailyStatement> DailyStatements => _dailyStatements;
    public DailyStatement? LastDailyStatement => _dailyStatements.LastOrDefault();

    /// <summary>Geplatzte Raten seit dem letzten schuldenfreien Tag (Bank Regel 6).</summary>
    public int MissedLoanRates { get; private set; }

    public event Action<DailyStatement>? DayBilled;

    /// <summary>Bisher heute verdient (läuft bis Mitternacht mit).</summary>
    public decimal EarnedToday => decimal.Round(_contracts.Sum(c => c.WeeklyPriceEuro * (decimal)(c.ActiveSecondsToday / (Tuning.DaysPerWeek * Tuning.RealSecondsPerDay))), 2);

    public decimal ElectricityToday => decimal.Round(_electricityToday, 2);

    /// <summary>Verfügbarkeit diese Woche in Prozent (SLA-Ampel); null = noch nichts gemessen.</summary>
    public double? WeekAvailabilityPercent(Contract contract) =>
        contract.ActiveSecondsThisWeek > 0 ? contract.UpSecondsThisWeek / contract.ActiveSecondsThisWeek * 100 : null;

    private void BillDay(int day)
    {
        const double weekSeconds = Tuning.DaysPerWeek * Tuning.RealSecondsPerDay;
        var customers = _contracts.Where(c => c.ActiveSecondsToday > 0)
            .Select(c => (c.CustomerName, decimal.Round(c.WeeklyPriceEuro * (decimal)(c.ActiveSecondsToday / weekSeconds), 2))).ToList();
        foreach (var c in _contracts) c.ActiveSecondsToday = 0;
        var income = customers.Sum(c => c.Item2);
        if (income > 0) Wallet.Earn(income, $"Kunden Tag {day}");
        _incomeThisWeek += income;

        var electricity = decimal.Round(_electricityToday, 2);
        _electricityToday = 0;
        Wallet.Charge(electricity, $"Stadtwerke: Strom Tag {day}");

        decimal rates = 0, fees = 0;
        foreach (var loan in _loans.ToList())
        {
            var due = (loan.DaysLeft > 0 ? loan.RateFor(loan.DaysPaid) : 0) + loan.Overdue;
            if (due == 0) continue;
            if (Wallet.TrySpend(due, $"Sparschwein: Rate Kredit {loan.Id}"))
            {
                rates += due;
                loan.Overdue = 0;
            }
            else
            {
                // Rate platzt (Regel 6): verschieben, Mahngebühr, Mahnung
                loan.Overdue = due;
                fees += Tuning.LoanLateFeeEuro;
                Wallet.Charge(Tuning.LoanLateFeeEuro, $"Sparschwein: Mahngebühr Kredit {loan.Id}");
                MissedLoanRates++;
                AddMail("Sparschwein Bank", "Mahnung", $"Sehr geehrte Kundschaft, die Rate für Kredit {loan.Id} ({due:0.00} €) konnte nicht abgebucht werden. " +
                    $"Wir versuchen es morgen erneut und berechnen {Tuning.LoanLateFeeEuro:0} € Mahngebühr. Hochachtungsvoll, Ihr Sparschwein.");
            }
            if (loan.DaysLeft > 0) loan.DaysPaid++;
            if (loan.Done) _loans.Remove(loan);
        }
        if (_loans.Count == 0) MissedLoanRates = 0;

        var interest = Wallet.Balance < 0 ? decimal.Round(-Wallet.Balance * Tuning.OverdraftInterestPerDay, 2) : 0;
        if (interest > 0) Wallet.Charge(interest, $"Sparschwein: Dispozinsen Tag {day}");

        var statement = new DailyStatement(day, customers, electricity, rates, fees, interest);
        _dailyStatements.Add(statement);
        if (_dailyStatements.Count > Tuning.DailyStatementsKept) _dailyStatements.RemoveAt(0);
        if (customers.Count > 0 || rates > 0 || fees > 0)
            AddMail("Sparschwein Bank", $"Tagesabrechnung Tag {day}",
                $"Kunden +{statement.Income:0.00} €, Strom −{electricity:0.00} €" + (rates > 0 ? $", Raten −{rates:0.00} €" : "") +
                (fees > 0 ? $", Mahngebühr −{fees:0.00} €" : "") + (interest > 0 ? $", Dispozinsen −{interest:0.00} €" : "") + $". Saldo des Tages: {statement.Net:+0.00;−0.00} €.");
        DayBilled?.Invoke(statement);
    }

    // ---------- Kredite ----------

    public decimal CreditLimit => Tuning.CreditLimit(Reputation.Value);
    public decimal OpenLoanAmount => _loans.Sum(l => l.Amount);
    public bool LoansBlocked => MissedLoanRates >= Tuning.LoanBlockAfterMisses;

    /// <summary>Schweinchen-Score 1–5 Ferkel: Ruf, minus geplatzte Raten (Regel 8).</summary>
    public int PiggyScore => Math.Clamp(1 + Reputation.Value / 25 - MissedLoanRates, 1, 5);

    public static decimal LoanInterest(decimal amount, int weeks) => decimal.Round(amount * Tuning.LoanInterestPerWeek * weeks, 2);

    public ActionResult CanTakeLoan(decimal amount, int weeks)
    {
        if (LoansBlocked) return ActionResult.Fail($"Gesperrt: {MissedLoanRates} geplatzte Raten. Erst alles zurückzahlen.");
        if (_loans.Count >= Tuning.MaxLoans) return ActionResult.Fail($"Höchstens {Tuning.MaxLoans} Kredite gleichzeitig.");
        if (amount <= 0 || amount % Tuning.LoanStepEuro != 0) return ActionResult.Fail($"Betrag in {Tuning.LoanStepEuro:0}-€-Schritten.");
        if (!Tuning.LoanWeeks.Contains(weeks)) return ActionResult.Fail("Laufzeit: 1, 2 oder 4 Wochen.");
        if (OpenLoanAmount + amount > CreditLimit)
            return ActionResult.Fail($"Ihr Kreditrahmen ist {CreditLimit:0} € (Ruf {Reputation.Value}), offen sind schon {OpenLoanAmount:0} €.");
        return ActionResult.Success;
    }

    internal ActionResult TakeLoan(decimal amount, int weeks)
    {
        if (CanTakeLoan(amount, weeks) is { Ok: false } no) return no;
        var loan = new Loan(_nextLoanId++, amount, weeks, LoanInterest(amount, weeks), Clock.Day);
        _loans.Add(loan);
        Wallet.Earn(amount, $"Sparschwein: Kredit {loan.Id}");
        BuddyTrigger("first_loan");
        return new ActionResult(true, $"Kredit {loan.Id}: {amount:0} € sind auf dem Konto. Tagesrate {loan.DailyRate:0.00} € ab Mitternacht.");
    }

    /// <summary>Früher zurückzahlen ohne Strafe (Regel 5).</summary>
    internal ActionResult RepayLoan(Loan loan)
    {
        if (!_loans.Contains(loan)) return ActionResult.Fail("Den Kredit gibt es nicht (mehr).");
        if (!Wallet.TrySpend(loan.PayoffEuro, $"Sparschwein: Kredit {loan.Id} zurückgezahlt"))
            return ActionResult.Fail($"Dafür reicht das Geld nicht ({loan.PayoffEuro:0.00} €).");
        _loans.Remove(loan);
        if (_loans.Count == 0) MissedLoanRates = 0;
        return new ActionResult(true, $"Kredit {loan.Id} ist abbezahlt. Das Schwein grunzt zufrieden.");
    }

    // ---------- Aufträge: Umziehen, Kündigen, nicht verlängern (Kunden Regeln 16–17) ----------

    public Contract? FindContract(string customer) =>
        _contracts.Where(c => c.Status is ContractStatus.Active or ContractStatus.WaitingForProvisioning)
            .FirstOrDefault(c => c.CustomerName.Equals(customer, StringComparison.OrdinalIgnoreCase))
        ?? _contracts.Where(c => c.Status is ContractStatus.Active or ContractStatus.WaitingForProvisioning)
            .FirstOrDefault(c => c.CustomerName.StartsWith(customer, StringComparison.OrdinalIgnoreCase));

    public static double MigrationMinutes(Contract contract) =>
        Tuning.MigrationBaseMinutes + contract.Product.StorageGb / 10.0 * Tuning.MigrationMinutesPer10Gb;

    public ActionResult CanMigrate(Contract contract, Server target)
    {
        if (contract.Status != ContractStatus.Active) return ActionResult.Fail("Nur laufende Aufträge ziehen um.");
        if (contract.Product.ServerCount > 1) return ActionResult.Fail("Ein Cluster zieht nicht um. Der bleibt, wo er ist.");
        if (contract.Server == target) return ActionResult.Fail($"{contract.CustomerName} läuft schon auf {target.Name}.");
        if (contract.MigrationEndsAt > Clock.TotalDays) return ActionResult.Fail("Der Umzug läuft noch.");
        return CheckServerFor(contract, target);
    }

    /// <summary>Kunden auf einen anderen Server umziehen; in der Umzugszeit ist der Dienst weg.</summary>
    internal ActionResult Migrate(Contract contract, Server target)
    {
        if (CanMigrate(contract, target) is { Ok: false } no) return no;
        var minutes = MigrationMinutes(contract);
        var hadForwards = Router is not null && MissingForwards(contract).Count == 0;
        contract.Servers.Clear();
        contract.Servers.Add(target);
        if (hadForwards) foreach (var f in MissingForwards(contract)) Allow(f.Port, f.Server); // Freigaben ziehen mit um
        contract.MigrationEndsAt = Clock.TotalDays + minutes / (24 * 60);
        return new ActionResult(true, $"{contract.CustomerName} zieht auf {target.Name} um. Dauert ca. {minutes:0} Spielminuten, so lange ist der Dienst weg.");
    }

    /// <summary>Sofort kündigen: Ruf −10, beleidigte Abschiedsmail.</summary>
    internal ActionResult CancelContract(Contract contract)
    {
        if (contract.Status is not (ContractStatus.Active or ContractStatus.WaitingForProvisioning))
            return ActionResult.Fail("Der Auftrag läuft nicht mehr.");
        Cancel(contract, "Von dir gekündigt.");
        Reputation.Change(-Tuning.ReputationLossPlayerCancel);
        AddMail(contract.CustomerName, "Kündigung?!", "Einfach so gekündigt. Ich erzähle das ALLEN. Auch meiner Tante, die hat einen Blog.");
        return new ActionResult(true, $"{contract.CustomerName} ist gekündigt. Ruf −{Tuning.ReputationLossPlayerCancel}.");
    }

    internal ActionResult SetNoRenewal(Contract contract, bool noRenewal = true)
    {
        if (contract.Status != ContractStatus.Active) return ActionResult.Fail("Nur laufende Aufträge.");
        contract.NoRenewal = noRenewal;
        return new ActionResult(true, noRenewal ? $"{contract.CustomerName} endet zum Laufzeitende. Kostet keinen Ruf." : $"{contract.CustomerName} darf wieder verlängern.");
    }
}
