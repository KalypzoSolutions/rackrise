namespace RackRise.Sim.Economy;

/// <summary>Kasse mit Dispo bis <see cref="Tuning.OverdraftLimitEuro"/>.</summary>
public sealed class Wallet(decimal startBalance)
{
    public decimal Balance { get; private set; } = startBalance;

    /// <summary>Kaufen ist gesperrt, sobald die Dispo-Grenze erreicht ist.</summary>
    public bool CanBuy => Balance > Tuning.OverdraftLimitEuro;

    /// <summary>Ein Kauf klappt nur, wenn er nicht unter die Dispo-Grenze führt.</summary>
    public bool TrySpend(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (Balance - amount < Tuning.OverdraftLimitEuro) return false;
        Balance -= amount;
        return true;
    }

    internal void Restore(decimal balance) => Balance = balance;

    public void Earn(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Balance += amount;
    }

    /// <summary>Pflichtzahlung (Strom). Darf auch unter die Dispo-Grenze gehen.</summary>
    public void Charge(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Balance -= amount;
    }
}
