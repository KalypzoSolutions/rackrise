using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Schlafplatz: besseres Bett, mehr Energie pro Stunde (docs/features/sleep/design.md, Regel 1).</summary>
public enum Bed { Mat, Cot, Sofa }

/// <summary>Was „Hinlegen“ bedeutet.</summary>
public enum SleepPlan { UntilMorning, Nap }

/// <summary>Zusammenfassung nach dem Aufwachen (Regel 8).</summary>
public sealed record SleepReport(double Hours, decimal MoneyChange, int NewAlerts, int NewMails, bool WokenByAlarm, string? Alarm, string Dream, int Player = 1);

/// <summary>Spieler: Energie, Kaffee, Schlafen (docs/features/coffee/design.md, docs/features/sleep/design.md).</summary>
public sealed partial class Game
{
    private double _coffeeLeft;
    private int _coffeeFor = 1; // Spieler, der den Kaffee bekommt
    private double _repairLeft;
    private readonly List<PlayerState> _players = [new(1, "Du") { Online = true }];
    private PlayerState? _acting;

    /// <summary>Alle Spieler; im Einzelspieler nur Spieler 1 (Mehrspieler Regel 2).</summary>
    public IReadOnlyList<PlayerState> Players => _players;

    public PlayerState? PlayerById(int id) => _players.FirstOrDefault(p => p.Id == id);

    /// <summary>
    /// Für wen die Regeln gerade rechnen: während eines Befehls sein Spieler, in der Simulation (Tick, Update, Speichern)
    /// Spieler 1, damit alle Rechner dieselbe Welt rechnen (Technik 1). Sonst, also beim Anzeigen, der lokale Spieler.
    /// </summary>
    public PlayerState ActingPlayer => _acting ?? PlayerById(LocalPlayer) ?? _players[0];

    /// <summary>Wer an diesem Rechner sitzt (nur für Anzeigen; der Mitspieler ist 2, 3 …).</summary>
    public int LocalPlayer { get; set; } = 1;

    /// <summary>Simulation ohne Befehl rechnet für Spieler 1, nie für den lokalen Spieler.</summary>
    private PlayerState? Unattended()
    {
        var outer = _acting;
        _acting ??= _players[0];
        return outer;
    }

    private static readonly string[] PlayerColors = ["#e8a33d", "#3da5e8", "#5bc85b", "#d0508a"];

    /// <summary>Neuer Mitspieler (Beitritt, Regel 3); gleicher Name bekommt „(2)“.</summary>
    internal PlayerState AddPlayer(string name)
    {
        var unique = name;
        for (var n = 2; _players.Any(p => p.Name == unique); n++) unique = $"{name} ({n})";
        var id = _players.Max(p => p.Id) + 1;
        var player = new PlayerState(id, unique) { Color = PlayerColors[(id - 1) % PlayerColors.Length] };
        _players.Add(player);
        return player;
    }

    /// <summary>Beitritt (Regel 3): wer mit demselben Namen schon mal da war, macht als derselbe Spieler weiter.</summary>
    internal PlayerState Join(string name)
    {
        var player = _players.FirstOrDefault(p => p.Name == name && !p.Online) ?? AddPlayer(name);
        player.Online = true;
        return player;
    }

    /// <summary>Verbindung weg: Getragenes abstellen, aus dem Bett, offline. Server, Geld usw. bleiben.</summary>
    internal ActionResult Leave(int id)
    {
        if (PlayerById(id) is not { } player || id == 1) return ActionResult.Fail("Diesen Mitspieler gibt es nicht.");
        SetDownCarried(player);
        player.IsSleeping = false;
        player.Online = false;
        return ActionResult.Success;
    }

    /// <summary>Energie 0–100 (Kaffee Regel 1) des handelnden Spielers.</summary>
    public double Energy { get => ActingPlayer.Energy; internal set => ActingPlayer.Energy = value; }

    /// <summary>Kaffee läuft gerade durch (1000 W).</summary>
    public bool CoffeeBrewing => _coffeeLeft > 0;

    /// <summary>Fortschritt des Brühens 0–1.</summary>
    public double CoffeeProgress => CoffeeBrewing ? 1 - _coffeeLeft / (Tuning.CoffeeBrewSeconds * WorkFactor) : 0;

    public bool CoffeeMachineBroken { get; private set; }

    /// <summary>Reparatur läuft (20 s Fummelei).</summary>
    public bool RepairingCoffeeMachine => _repairLeft > 0;

    /// <summary>Tassen heute (ab der fünften zittert man).</summary>
    public int CupsToday => ActingPlayer.CupsToday;

    /// <summary>Zittern bis zu diesem Zeitpunkt (Spieltage).</summary>
    public double JitterUntilDay => ActingPlayer.JitterUntilDay;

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
        Bed.Cot => "Einzelbett mit besserer Matratze",
        Bed.Sofa => "Einzelbett mit Topper",
        _ => "Altes Einzelbett (quietscht)",
    };

    /// <summary>Bei kritischem Alarm wecken (Schalter im Wachhund, Standard an).</summary>
    public bool WakeOnCriticalAlert { get; internal set; } = true;

    public bool IsSleeping => ActingPlayer.IsSleeping;

    /// <summary>Spielzeit, zu der der Schlaf endet.</summary>
    public double SleepUntilDay => ActingPlayer.SleepUntilDay;

    /// <summary>Uhrzeit als Stunde 0–24.</summary>
    public double HourOfDay => Clock.SecondsIntoDay / Tuning.RealSecondsPerDay * 24;

    public bool IsNight => HourOfDay >= Tuning.NightStartHour || HourOfDay < Tuning.NightEndHour;

    /// <summary>Kaffee fertig, mit Energie-Gewinn; Wert: wer ihn trinkt.</summary>
    public event Action<int>? CoffeeReady;

    /// <summary>Die Kaffeemaschine ist kaputtgegangen (Rauchwölkchen).</summary>
    public event Action? CoffeeMachineBroke;

    /// <summary>Auf der Tastatur eingeschlafen (Energie 0); Wert: der Spieler.</summary>
    public event Action<int>? PassedOut;

    public event Action<SleepReport>? WokeUp;

    /// <summary>
    /// Ein Frame Echtzeit für das ganze Spiel: Welt, Energie, Kaffee, Kalle. Beim Schlafen läuft die Welt im Zeitraffer.
    /// Tests der reinen Simulation rufen <see cref="Update"/> direkt.
    /// </summary>
    public void Tick(double realSeconds)
    {
        if (Clock.IsPaused || realSeconds <= 0) return;
        var outer = Unattended();
        try
        {
            var online = _players.Where(p => p.Online).ToList();
            if (online.All(p => p.IsSleeping))
            {
                // Zeitraffer nur, wenn alle schlafen (Mehrspieler); sonst schläft man in Echtzeit.
                TickSleep(realSeconds, online);
                TickBuddy(realSeconds);
                return;
            }

            Update(realSeconds);
            TickCoffee(realSeconds);
            foreach (var player in online)
            {
                if (!player.IsSleeping) DrainEnergy(player, realSeconds);
                else
                {
                    player.Energy = Math.Min(100, player.Energy + EnergyPerHour(Bed) * realSeconds / (Tuning.RealSecondsPerDay / 24));
                    if (Clock.TotalDays >= player.SleepUntilDay - 1e-9) WakeUp(player);
                }
            }
            TickBuddy(realSeconds);
        }
        finally { _acting = outer; }
    }

    private void DrainEnergy(PlayerState player, double realSeconds)
    {
        var factor = (IsNight ? Tuning.NightDrainFactor : 1) * (CoffeeMachineBroken ? Tuning.WithdrawalFactor : 1);
        player.Energy = Math.Max(0, player.Energy - realSeconds / Tuning.EnergyDrainSecondsPerPoint * factor);
        if (player.Energy <= 0) PassOut(player);
    }

    /// <summary>Eingeschlafen (Kaffee Regel 4): 0,25 Spieltag vorspulen, Server laufen weiter, Energie 60.</summary>
    private void PassOut(PlayerState player)
    {
        SetDownCarried(player); // vorher abgestellt (Zusammenbau, Edge cases)
        // Im Mehrspieler läuft die Zeit für die anderen weiter: kein Vorspulen.
        if (_players.Count(p => p.Online) == 1) Update(Tuning.PassOutDays * Tuning.RealSecondsPerDay);
        player.Energy = Tuning.EnergyAfterPassOut;
        BuddySay($"Alter, {(player.Id == 1 ? "du hast" : player.Name + " hat")} auf der Tastatur geschlafen. Da steht jetzt 400-mal j.", force: true);
        PassedOut?.Invoke(player.Id);
    }

    // ---------- Kaffee ----------

    /// <summary>Kaffee kochen: 10 s Brühen, 0,50 €, danach +35 Energie (Regel 2).</summary>
    internal ActionResult BrewCoffee()
    {
        if (CoffeeMachineBroken) return ActionResult.Fail("Die Maschine ist kaputt. Sie raucht nur noch beleidigt. Reparieren (30 €) oder neu kaufen (60 €, Bitbasar).");
        if (CoffeeBrewing) return ActionResult.Fail("Läuft schon durch. Geduld, junger Padawan.");
        if (!CircuitLive(Breaker.Kitchen)) return ActionResult.Fail("Kein Strom. Kein Kaffee. Die dunkelste Stunde.");
        if (!Wallet.TrySpend(Tuning.CoffeeEuro, "Kaffeebohnen")) return NoMoney();
        _coffeeLeft = Tuning.CoffeeBrewSeconds * WorkFactor;
        _coffeeFor = ActingPlayer.Id;
        CheckFuse(); // 1000 W können genau der Tropfen sein
        return ActionResult.Success;
    }

    /// <summary>Reparieren: 30 €, 20 s Fummelei (Regel 5).</summary>
    internal ActionResult RepairCoffeeMachine()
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
        var drinker = PlayerById(_coffeeFor) ?? _players[0];
        drinker.Energy = Math.Min(100, drinker.Energy + Tuning.CoffeeEnergy);
        if (drinker.CupDay != Clock.Day) (drinker.CupDay, drinker.CupsToday) = (Clock.Day, 0);
        if (++drinker.CupsToday > Tuning.CupsBeforeJitter) drinker.JitterUntilDay = Clock.TotalDays + Tuning.JitterGameHours / 24;
        CoffeeReady?.Invoke(drinker.Id);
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
    internal ActionResult LieDown(SleepPlan plan)
    {
        var check = CanLieDown();
        if (!check.Ok) return check;
        if (IsSleeping) return ActionResult.Fail("Du schläfst doch schon.");
        SetDownCarried(ActingPlayer);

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
        var p = ActingPlayer;
        p.IsSleeping = true;
        p.SleepUntilDay = untilDay;
        p.SleepStartDay = Clock.TotalDays;
        p.SleepStartMoney = Wallet.Balance;
        p.SleepStartAlerts = _alerts.Count > 0 ? _alerts[^1].Id : 0;
        p.SleepStartMails = _mails.Count + _inquiries.Count;
        p.WakeAlarm = null;
    }

    private void TickSleep(double realSeconds, List<PlayerState> sleepers)
    {
        // 1 Spielstunde pro 0,5 s Echtzeit (Regel 3, Numbers).
        var hourSeconds = Tuning.RealSecondsPerDay / 24;
        var gameSeconds = realSeconds / Tuning.SleepRealSecondsPerGameHour * hourSeconds;
        var remaining = (sleepers.Min(p => p.SleepUntilDay) - Clock.TotalDays) * Tuning.RealSecondsPerDay;
        gameSeconds = Math.Min(gameSeconds, Math.Max(0, remaining));

        // In Stunden-Schritten, damit ein Alarm rechtzeitig weckt.
        while (gameSeconds > 1e-9 && sleepers.All(p => p.IsSleeping))
        {
            var step = Math.Min(gameSeconds, hourSeconds / 4);
            Update(step);
            foreach (var p in sleepers) p.Energy = Math.Min(100, p.Energy + EnergyPerHour(Bed) * step / hourSeconds);
            gameSeconds -= step;
        }
        foreach (var p in sleepers)
            if (p.IsSleeping && Clock.TotalDays >= p.SleepUntilDay - 1e-9) WakeUp(p);
    }

    private void OnAlertWhileSleeping(Alert alert)
    {
        if (!alert.Critical || !WakeOnCriticalAlert) return;
        foreach (var p in _players.Where(p => p.IsSleeping).ToList())
        {
            p.WakeAlarm = alert.Text;
            WakeUp(p);
        }
    }

    /// <summary>Schlaf beenden (Wecker, Alarm oder Spieler bricht ab).</summary>
    internal void WakeUp() => WakeUp(ActingPlayer);

    private void WakeUp(PlayerState p)
    {
        if (!p.IsSleeping) return;
        p.IsSleeping = false;
        var newAlerts = _alerts.Count(a => a.Id > p.SleepStartAlerts);
        var newMails = Math.Max(0, _mails.Count + _inquiries.Count - p.SleepStartMails);
        var report = new SleepReport(
            Math.Round((Clock.TotalDays - p.SleepStartDay) * 24, 1),
            Wallet.Balance - p.SleepStartMoney,
            newAlerts,
            newMails,
            p.WakeAlarm is not null,
            p.WakeAlarm,
            Random.Pick(Dreams),
            p.Id);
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
        _coffeeFor = p.CoffeeFor;
        ActingPlayer.CupsToday = p.CupsToday;
        ActingPlayer.CupDay = p.CupDay;
        ActingPlayer.JitterUntilDay = p.JitterUntilDay;
        Bed = p.Bed;
        WakeOnCriticalAlert = p.WakeOnCriticalAlert;
        if (p.SleepUntilDay is { } until) StartSleep(until);
    }

    /// <summary>Spieler 1 steht hier wie vor Version 15 (auch Gemeinsames wie die Kaffeemaschine); Mitspieler in <see cref="PlayersToData"/>.</summary>
    private Save.PlayerData PlayerToData() => new(
        _players[0].Energy, CoffeeMachineBroken, _repairLeft, _coffeeLeft, _players[0].CupsToday, _players[0].CupDay, _players[0].JitterUntilDay, Bed, WakeOnCriticalAlert,
        _players[0].IsSleeping ? _players[0].SleepUntilDay : null, _coffeeFor);

    private List<Save.PlayerStateData> PlayersToData() => _players.Select(p => new Save.PlayerStateData(
        p.Id, p.Name, p.Color, p.Position, p.Energy, p.CupsToday, p.CupDay, p.JitterUntilDay, p.IsSleeping ? p.SleepUntilDay : null, p.OwnsLaptop,
        p.Consoles.Count == 0 ? null : p.Consoles.OrderBy(c => c.Key, StringComparer.Ordinal).ToDictionary(c => c.Key,
            c => new Save.TerminalData(c.Value.Session?.Name, c.Value.Cwd, c.Value.Log.TakeLast(SavedLogLines).ToList())))).ToList();

    /// <summary>Ab Version 15: alle Spieler. Spieler 1 kam schon über <see cref="RestorePlayer"/>; hier Name, Farbe, Laptop und die Mitspieler.</summary>
    private void RestorePlayers(List<Save.PlayerStateData>? players)
    {
        foreach (var d in players ?? [])
        {
            var p = PlayerById(d.Id) ?? new PlayerState(d.Id, d.Name);
            if (!_players.Contains(p)) _players.Add(p);
            p.Name = d.Name;
            p.Color = d.Color;
            p.Position = d.Position;
            p.Energy = Math.Clamp(d.Energy, 0, 100);
            p.CupsToday = d.CupsToday;
            p.CupDay = d.CupDay;
            p.JitterUntilDay = d.JitterUntilDay;
            p.OwnsLaptop = d.OwnsLaptop;
            foreach (var (name, t) in d.Consoles ?? [])
            {
                var terminal = ConsoleOf(p, name);
                terminal.Log.AddRange(t.Log);
                terminal.Restore(t.Session is null ? null : FindServer(t.Session), t.Cwd);
            }
            if (d.SleepUntilDay is { } until && !p.IsSleeping)
            {
                _acting = p;
                StartSleep(until);
                _acting = null;
            }
        }
    }
}
