namespace RackRise.Sim.Time;

/// <summary>Spielzeit: 1 Spieltag = <see cref="Tuning.RealSecondsPerDay"/> Sekunden Echtzeit, 7 Tage = 1 Woche.</summary>
public sealed class GameClock
{
    private double _secondsIntoDay;

    /// <summary>Aktueller Tag, beginnt bei 1.</summary>
    public int Day { get; private set; } = 1;

    /// <summary>Aktuelle Woche, beginnt bei 1.</summary>
    public int Week => (Day - 1) / Tuning.DaysPerWeek + 1;

    public bool IsPaused { get; set; }

    /// <summary>Vergangene Spieltage seit Spielstart als Kommazahl (für Fristen).</summary>
    public double TotalDays => Day - 1 + _secondsIntoDay / Tuning.RealSecondsPerDay;

    internal double SecondsIntoDay => _secondsIntoDay;

    internal void Restore(int day, double secondsIntoDay)
    {
        Day = Math.Max(1, day);
        _secondsIntoDay = Math.Clamp(secondsIntoDay, 0, Tuning.RealSecondsPerDay);
    }

    public double SecondsUntilNextDay => Tuning.RealSecondsPerDay - _secondsIntoDay;

    public event Action<int>? DayStarted;
    /// <summary>Mitternacht: der Tag <c>day</c> ist vorbei (vor <see cref="WeekEnded"/>, für die Tagesabrechnung).</summary>
    public event Action<int>? DayEnded;
    public event Action<int>? WeekEnded;

    public void Advance(double realSeconds)
    {
        if (IsPaused || realSeconds <= 0) return;
        _secondsIntoDay += realSeconds;
        while (_secondsIntoDay >= Tuning.RealSecondsPerDay)
        {
            _secondsIntoDay -= Tuning.RealSecondsPerDay;
            var endingWeek = Week;
            DayEnded?.Invoke(Day);
            Day++;
            if ((Day - 1) % Tuning.DaysPerWeek == 0) WeekEnded?.Invoke(endingWeek);
            DayStarted?.Invoke(Day);
        }
    }

    /// <summary>Umrechnung Echtzeit → Spielstunden (für Stromverbrauch).</summary>
    public static double ToGameHours(double realSeconds) => realSeconds / Tuning.RealSecondsPerDay * 24;
}
