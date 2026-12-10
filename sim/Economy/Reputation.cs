namespace RackRise.Sim.Economy;

/// <summary>Ruf 0–100.</summary>
public sealed class Reputation(int start)
{
    public int Value { get; private set; } = Math.Clamp(start, 0, 100);

    internal void Restore(int value) => Value = Math.Clamp(value, 0, 100);

    internal void Change(int delta) => Value = Math.Clamp(Value + delta, 0, 100);
}
