using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Schlafplatz: besseres Bett, mehr Energie pro Stunde (docs/features/sleep/design.md, Regel 1).</summary>
public enum Bed { Mat, Cot, Sofa }

/// <summary>Was „Hinlegen“ bedeutet.</summary>
public enum SleepPlan { UntilMorning, Nap }

/// <summary>Zusammenfassung nach dem Aufwachen (Regel 8).</summary>
public sealed record SleepReport(double Hours, decimal MoneyChange, int NewAlerts, int NewMails, bool WokenByAlarm, string? Alarm, string Dream);

/// <summary>Spieler: Energie, Kaffee, Schlafen (docs/features/coffee/design.md, docs/features/sleep/design.md).</summary>
public sealed partial class Game
{
    private double _coffeeLeft;
    private double _repairLeft;
    private int _cupDay;
    private double _sleepUntilDay;
    private double _sleepStartDay;
    private decimal _sleepStartMoney;
    private int _sleepStartAlerts;
    private int _sleepStartMails;
    private string? _wakeAlarm;

    /// <summary>Energie 0–100 (Kaffee Regel 1).</summary>
    public double Energy { get; internal set; } = Tuning.EnergyStart;

    /// <summary>Kaffee läuft gerade durch (1000 W).</summary>
    public bool CoffeeBrewing => _coffeeLeft > 0;

    /// <summary>Fortschritt des Brühens 0–1.</summary>
    public double CoffeeProgress => CoffeeBrewing ? 1 - _coffeeLeft / (Tuning.CoffeeBrewSeconds * WorkFactor) : 0;

    public bool CoffeeMachineBroken { get; private set; }

    /// <summary>Reparatur läuft (20 s Fummelei).</summary>
    public bool RepairingCoffeeMachine => _repairLeft > 0;

    /// <summary>Tassen heute (ab der fünften zittert man).</summary>
    public int CupsToday { get; private set; }

    /// <summary>Zittern bis zu diesem Zeitpunkt (Spieltage).</summary>
    public double JitterUntilDay { get; private set; }

    public bool Jittery => Clock.TotalDays < JitterUntilDay;

    /// <summary>Müde (Energie unter 30): alles dauert 1,5 × so lang (Kaffee Regel 3).</summary>
    public bool Tired => Energy < Tuning.TiredBelow;

    /// <summary>Faktor für Arbeitszeiten: Einbauen, Brühen, Konsolen-Jobs.</summary>
    public double WorkFactor => Tired ? Tuning.TiredFactor : 1;

    public Bed Bed { get; private set; } = Bed.Mat;

    public static double EnergyPerHour(Bed bed) => bed switch
    {
        Bed.Cot => Tuning.EnergyPerHourCot,
        Bed.Sofa => Tuning.EnergyPerHourSofa,
        _ => Tuning.EnergyPerHourMat,
    };

    public static string BedName(Bed bed) => bed switch
    {
        Bed.Cot => "Feldbett",
        Bed.Sofa => "Klappsofa",
        _ => "Isomatte mit Schlafsack",
    };

    /// <summary>Bei kritischem Alarm wecken (Schalter im Wachhund, Standard an).</summary>
    public bool WakeOnCriticalAlert { get; set; } = true;

    public bool IsSleeping { get; private set; }

    /// <summary>Spielzeit, zu der der Schlaf endet.</summary>
    public double SleepUntilDay => _sleepUntilDay;

    /// <summary>Uhrzeit als Stunde 0–24.</summary>
    public double HourOfDay => Clock.SecondsIntoDay / Tuning.RealSecondsPerDay * 24;

    public bool IsNight => HourOfDay >= Tuning.NightStartHour || HourOfDay < Tuning.NightEndHour;

    /// <summary>Kaffee fertig, mit Energie-Gewinn.</summary>
    public event Action? CoffeeReady;

    /// <summary>Die Kaffeemaschine ist kaputtgegangen (Rauchwölkchen).</summary>
    public event Action? CoffeeMachineBroke;

    /// <summary>Auf der Tastatur eingeschlafen (Energie 0).</summary>
    public event Action? PassedOut;

    public event Action<SleepReport>? WokeUp;

    /// <summary>
    /// Ein Frame Echtzeit für das ganze Spiel: Welt, Energie, Kaffee, Kalle. Beim Schlafen läuft die Welt im Zeitraffer.
    /// Tests der reinen Simulation rufen <see cref="Update"/> direkt.
    /// </summary>
    public void Tick(double realSeconds)
    {
        if (Clock.IsPaused || realSeconds <= 0) return;
        if (IsSleeping)
        {
            TickSleep(realSeconds);
            TickBuddy(realSeconds);
            return;
        }

        Update(realSeconds);
        TickCoffee(realSeconds);
        DrainEnergy(realSeconds);
        TickBuddy(realSeconds);
    }

    private void DrainEnergy(double realSeconds)
    {
        var factor = (IsNight ? Tuning.NightDrainFactor : 1) * (CoffeeMachineBroken ? Tuning.WithdrawalFactor : 1);
        Energy = Math.Max(0, Energy - realSeconds / Tuning.EnergyDrainSecondsPerPoint * factor);
        if (Energy <= 0) PassOut();
    }

    /// <summary>Eingeschlafen (Kaffee Regel 4): 0,25 Spieltag vorspulen, Server laufen weiter, Energie 60.</summary>
    private void PassOut()
    {
        if (CarriedServer is { } carried) PutDown(carried); // vorher abgestellt (Zusammenbau, Edge cases)
        Update(Tuning.PassOutDays * Tuning.RealSecondsPerDay);
        Energy = Tuning.EnergyAfterPassOut;
        BuddySay("Alter, du hast auf der Tastatur geschlafen. Da steht jetzt 400-mal j.", force: true);
        PassedOut?.Invoke();
    }

    // ---------- Kaffee ----------

    /// <summary>Kaffee kochen: 10 s Brühen, 0,50 €, danach +35 Energie (Regel 2).</summary>
    public ActionResult BrewCoffee()
    {
        if (CoffeeMachineBroken) return ActionResult.Fail("Die Maschine ist kaputt. Sie raucht nur noch beleidigt. Reparieren (30 €) oder neu kaufen (60 €, Bitbasar).");
        if (CoffeeBrewing) return ActionResult.Fail("Läuft schon durch. Geduld, junger Padawan.");
        if (FuseTripped) return ActionResult.Fail("Kein Strom. Kein Kaffee. Die dunkelste Stunde.");
        if (!Wallet.TrySpend(Tuning.CoffeeEuro, "Kaffeebohnen")) return NoMoney();
        _coffeeLeft = Tuning.CoffeeBrewSeconds * WorkFactor;
        CheckFuse(); // 1000 W können genau der Tropfen sein
        return ActionResult.Success;
    }

    /// <summary>Reparieren: 30 €, 20 s Fummelei (Regel 5).</summary>
    public ActionResult RepairCoffeeMachine()
    {
        if (!CoffeeMachineBroken) return ActionResult.Fail("Die Maschine läuft. Nicht anfassen, sonst geht sie kaputt.");
        if (RepairingCoffeeMachine) return ActionResult.Fail("Du fummelst schon.");
        if (!Wallet.TrySpend(Tuning.CoffeeRepairEuro, "Ersatzteile Kaffeemaschine")) return NoMoney();
        _repairLeft = Tuning.CoffeeRepairSeconds * WorkFactor;
        return ActionResult.Success;
    }

    private ActionResult BuyCoffeeMachine()
    {
        if (!CoffeeMachineBroken) return ActionResult.Fail("Deine Maschine läuft noch. Zwei Maschinen sind Wahnsinn. Schöner Wahnsinn, aber Wahnsinn.");
        if (!Wallet.TrySpend(Tuning.CoffeeMachineEuro, "Bitbasar: Kaffeemaschine")) return NoMoney();
        CoffeeMachineBroken = false;
        _repairLeft = 0;
        MarketVersion++;
        return ActionResult.Success;
    }

    private void TickCoffee(double realSeconds)
    {
        if (_repairLeft > 0 && (_repairLeft -= realSeconds) <= 0)
        {
            _repairLeft = 0;
            CoffeeMachineBroken = false;
        }
        if (_coffeeLeft <= 0 || (_coffeeLeft -= realSeconds) > 0) return;

        // Fertig, auch wenn die Sicherung geflogen ist („Prioritäten.“).
        _coffeeLeft = 0;
        Energy = Math.Min(100, Energy + Tuning.CoffeeEnergy);
        if (_cupDay != Clock.Day) (_cupDay, CupsToday) = (Clock.Day, 0);
        if (++CupsToday > Tuning.CupsBeforeJitter) JitterUntilDay = Clock.TotalDays + Tuning.JitterGameHours / 24;
        CoffeeReady?.Invoke();
        if (Random.Chance(Tuning.CoffeeMachineBreakChance))
        {
            CoffeeMachineBroken = true;
            CoffeeMachineBroke?.Invoke();
        }
    }

    // ---------- Schlafen ----------

    /// <summary>Hinlegen geht nur, wenn man müde genug ist (Regel 2).</summary>
    public ActionResult CanLieDown() =>
        Energy >= Tuning.SleepAllowedBelow
            ? ActionResult.Fail("Du bist nicht müde. Du willst nur nicht arbeiten.")
            : ActionResult.Success;

    /// <summary>Schlafen bis morgen 07:00 oder 2 Stunden Nickerchen. Die Simulation läuft im Zeitraffer weiter.</summary>
    public ActionResult LieDown(SleepPlan plan)
    {
        var check = CanLieDown();
        if (!check.Ok) return check;
        if (IsSleeping) return ActionResult.Fail("Du schläfst doch schon.");
        if (CarriedServer is { } carried) PutDown(carried);

        var now = Clock.TotalDays;
        double until;
        if (plan == SleepPlan.Nap) until = now + Tuning.NapHours / 24;
        else
        {
            var today7 = Clock.Day - 1 + Tuning.WakeUpHour / 24;
            until = now < today7 ? today7 : today7 + 1;
        }
        StartSleep(until);
        return ActionResult.Success;
    }

    private void StartSleep(double untilDay)
    {
        IsSleeping = true;
        _sleepUntilDay = untilDay;
        _sleepStartDay = Clock.TotalDays;
        _sleepStartMoney = Wallet.Balance;
        _sleepStartAlerts = _alerts.Count > 0 ? _alerts[^1].Id : 0;
        _sleepStartMails = _mails.Count + _inquiries.Count;
        _wakeAlarm = null;
    }

    private void TickSleep(double realSeconds)
    {
        // 1 Spielstunde pro 0,5 s Echtzeit (Regel 3, Numbers).
        var hourSeconds = Tuning.RealSecondsPerDay / 24;
        var gameSeconds = realSeconds / Tuning.SleepRealSecondsPerGameHour * hourSeconds;
        var remaining = (_sleepUntilDay - Clock.TotalDays) * Tuning.RealSecondsPerDay;
        gameSeconds = Math.Min(gameSeconds, Math.Max(0, remaining));

        // In Stunden-Schritten, damit ein Alarm rechtzeitig weckt.
        while (gameSeconds > 1e-9 && IsSleeping)
        {
            var step = Math.Min(gameSeconds, hourSeconds / 4);
            Update(step);
            Energy = Math.Min(100, Energy + EnergyPerHour(Bed) * step / hourSeconds);
            gameSeconds -= step;
        }
        if (IsSleeping && Clock.TotalDays >= _sleepUntilDay - 1e-9) WakeUp();
    }

    private void OnAlertWhileSleeping(Alert alert)
    {
        if (!IsSleeping || !alert.Critical || !WakeOnCriticalAlert) return;
        _wakeAlarm = alert.Text;
        WakeUp();
    }

    /// <summary>Schlaf beenden (Wecker, Alarm oder Spieler bricht ab).</summary>
    public void WakeUp()
    {
        if (!IsSleeping) return;
        IsSleeping = false;
        var newAlerts = _alerts.Count(a => a.Id > _sleepStartAlerts);
        var newMails = Math.Max(0, _mails.Count + _inquiries.Count - _sleepStartMails);
        var report = new SleepReport(
            Math.Round((Clock.TotalDays - _sleepStartDay) * 24, 1),
            Wallet.Balance - _sleepStartMoney,
            newAlerts,
            newMails,
            _wakeAlarm is not null,
            _wakeAlarm,
            Random.Pick(Dreams));
        WokeUp?.Invoke(report);
    }

    /// <summary>Träume beim Aufwachen (Regel 8).</summary>
    public static readonly string[] Dreams =
    [
        "Du hast von einem Rechenzentrum mit Klimaanlage geträumt.",
        "Du hast geträumt, DNS war es diesmal nicht. Albtraum.",
        "Du hast von einer Festplatte geträumt, die nie kaputtgeht. Dann bist du aufgewacht.",
        "Im Traum hat dich Lena gefragt, ob ihr Server auch auf dem Mond läuft. Du hast „Ja“ gesagt.",
        "Du hast geträumt, die Sicherung hält 10 000 Watt. Du hast im Schlaf gelächelt.",
        "Ein Server mit Sonnenbrille hat dir zugezwinkert. Frag nicht.",
        "Du hast von Kabeln geträumt, die sich von selbst ordnen. Ein Fiebertraum.",
        "Du hast geträumt, du hättest Backups. Wie schön das war.",
    ];

    /// <summary>Spielstand: Spieler-Zustand wiederherstellen.</summary>
    private void RestorePlayer(Save.PlayerData? p)
    {
        if (p is null) return;
        Energy = Math.Clamp(p.Energy, 0, 100);
        CoffeeMachineBroken = p.CoffeeMachineBroken;
        _repairLeft = p.RepairLeft;
        _coffeeLeft = p.CoffeeLeft;
        CupsToday = p.CupsToday;
        _cupDay = p.CupDay;
        JitterUntilDay = p.JitterUntilDay;
        Bed = p.Bed;
        WakeOnCriticalAlert = p.WakeOnCriticalAlert;
        if (p.SleepUntilDay is { } until) StartSleep(until);
    }

    private Save.PlayerData PlayerToData() => new(
        Energy, CoffeeMachineBroken, _repairLeft, _coffeeLeft, CupsToday, _cupDay, JitterUntilDay, Bed, WakeOnCriticalAlert,
        IsSleeping ? _sleepUntilDay : null);
}
