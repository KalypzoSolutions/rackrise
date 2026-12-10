using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Was zu einem Spieler gehört (docs/features/multiplayer/design.md, Regeln 2 und 4): Name, Farbe, Ort, Energie,
/// Kaffee-Zittern, Schlaf, Laptop und Konsolen. Alles andere (Kasse, Server, Lager …) ist gemeinsam.
/// Im Einzelspieler gibt es nur Spieler 1.
/// </summary>
public sealed class PlayerState(int id, string name)
{
    public int Id { get; } = id;
    public string Name { get; internal set; } = name;

    /// <summary>Farbe von Latzhose und Kappe als #rrggbb.</summary>
    public string Color { get; internal set; } = "#e8a33d";

    /// <summary>Zuletzt bekannter Ort (vom Client, nicht Teil der Simulation und nicht in der Prüfsumme).</summary>
    public Placement? Position { get; internal set; }

    /// <summary>Energie 0–100 (Kaffee Regel 1).</summary>
    public double Energy { get; internal set; } = Tuning.EnergyStart;

    public int CupsToday { get; internal set; }
    internal int CupDay;
    public double JitterUntilDay { get; internal set; }

    public bool IsSleeping { get; internal set; }
    internal double SleepUntilDay;
    internal double SleepStartDay;
    internal decimal SleepStartMoney;
    internal int SleepStartAlerts;
    internal int SleepStartMails;
    internal string? WakeAlarm;

    public bool OwnsLaptop { get; internal set; }

    /// <summary>Gerade verbunden (Spieler 1 immer). Nicht im Spielstand: Wer lädt, spielt erst mal allein.</summary>
    public bool Online { get; internal set; }

    /// <summary>Eigene Konsolen-Sitzungen (Regel 6). Spieler 1 „konsole-1“ ist <see cref="Game.Terminal"/>.</summary>
    internal Dictionary<string, Console.Terminal> Consoles { get; } = [];
}
