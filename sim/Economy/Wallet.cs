namespace RackRise.Sim.Economy;

/// <summary>Eine Buchung auf dem Konto (für die Bank-Seite sparschwein.gx).</summary>
public sealed record Transaction(int Day, string Text, decimal Amount);

/// <summary>Kasse mit Dispo bis <see cref="Tuning.OverdraftLimitEuro"/> und Kontoauszug.</summary>
public sealed class Wallet(decimal startBalance)
{
    /// <summary>So viele Buchungen merkt sich das Konto.</summary>
    public const int MaxTransactions = 100;

    private readonly List<Transaction> _transactions = [];

    public decimal Balance { get; private set; } = startBalance;

    /// <summary>Kontoauszug, neueste zuletzt.</summary>
    public IReadOnlyList<Transaction> Transactions => _transactions;

    /// <summary>Liefert den aktuellen Spieltag für Buchungen (setzt das Spiel).</summary>
    internal Func<int> Today { get; set; } = () => 1;

    /// <summary>Kaufen ist gesperrt, sobald die Dispo-Grenze erreicht ist.</summary>
    public bool CanBuy => Balance > Tuning.OverdraftLimitEuro;

    /// <summary>Ein Kauf klappt nur, wenn er nicht unter die Dispo-Grenze führt.</summary>
    internal bool TrySpend(decimal amount, string? text = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (Balance - amount < Tuning.OverdraftLimitEuro) return false;
        Balance -= amount;
        Book(text ?? "Einkauf", -amount);
        return true;
    }

    internal void Restore(decimal balance) => Balance = balance;

    internal void RestoreTransactions(IEnumerable<Transaction> transactions)
    {
        _transactions.Clear();
        _transactions.AddRange(transactions);
    }

    internal void Earn(decimal amount, string? text = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Balance += amount;
        Book(text ?? "Gutschrift", amount);
    }

    /// <summary>Pflichtzahlung (Strom). Darf auch unter die Dispo-Grenze gehen.</summary>
    internal void Charge(decimal amount, string? text = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Balance -= amount;
        Book(text ?? "Lastschrift", -amount);
    }

    private void Book(string text, decimal amount)
    {
        if (amount == 0) return;
        _transactions.Add(new Transaction(Today(), text, amount));
        if (_transactions.Count > MaxTransactions) _transactions.RemoveAt(0);
    }
}
