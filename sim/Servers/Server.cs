using RackRise.Sim.Parts;

namespace RackRise.Sim.Servers;

public enum StorageMode
{
    /// <summary>Platten werden zusammengezählt. Fällt eine aus, sind alle Daten weg.</summary>
    Single,

    /// <summary>RAID 1: halber Platz, eine Platte darf ausfallen.</summary>
    Mirror,
}

/// <summary>Ein Server aus Einzelteilen (docs/features/server-assembly/design.md).</summary>
public sealed class Server(string name) : IStackable
{
    private readonly List<Cpu> _cpus = [];
    private readonly List<Ram> _ram = [];
    private readonly List<Drive> _drives = [];
    private readonly HashSet<string> _installedServices = [];
    private readonly HashSet<string> _runningServices = [];

    /// <summary>Platten im RAID 1, die noch nicht gespiegelt sind (neu eingebaut, warten auf Rebuild).</summary>
    private readonly HashSet<Drive> _unsynced = new(ReferenceEqualityComparer.Instance);

    /// <summary>Erledigte Schritte (Schrauben, Kabel …) je Teil (docs/features/server-assembly/design.md, Regeln 9–10).</summary>
    private readonly Dictionary<Part, HashSet<string>> _assembly = new(ReferenceEqualityComparer.Instance);

    /// <summary>Nummer der Platte, deren Rebuild durch Ausschalten oder Neustart unterbrochen wurde.</summary>
    private string? _pendingRebuild;

    /// <summary>Feste Kennung für Befehle; der Name kann sich ändern.</summary>
    public int Id { get; internal set; }

    public string Name { get; internal set; } = name;

    public Chassis? Chassis { get; private set; }
    public Motherboard? Board { get; private set; }
    public PowerSupply? Psu { get; private set; }
    public NetworkCard? Nic { get; private set; }
    public IReadOnlyList<Cpu> Cpus => _cpus;
    public IReadOnlyList<Ram> RamModules => _ram;
    public IReadOnlyList<Drive> Drives => _drives;

    public bool IsPoweredOn { get; private set; }
    public bool OsInstalled { get; private set; }
    public StorageMode StorageMode { get; private set; } = StorageMode.Single;
    public IReadOnlyCollection<string> InstalledServices => _installedServices;
    public IReadOnlyCollection<string> RunningServices => _runningServices;

    /// <summary>Laufende Hintergrundarbeit (Installation), höchstens eine.</summary>
    public ServerJob? Job { get; internal set; }

    public IEnumerable<Part> Parts =>
        new Part?[] { Chassis, Board, Psu, Nic }.OfType<Part>().Concat(_cpus).Concat(_ram).Concat(_drives);

    public bool IsComplete =>
        Chassis is not null && Board is not null && Psu is not null && _cpus.Count > 0 && _ram.Count > 0 && _drives.Count > 0;

    public int Cores => _cpus.Sum(c => c.Cores);
    public int RamGb => _ram.Sum(r => r.SizeGb);
    public int RawStorageGb => _drives.Where(IsDriveConnected).Sum(d => d.SizeGb);
    public int StorageGb => StorageMode == StorageMode.Mirror ? RawStorageGb / 2 : RawStorageGb;
    public int NetworkGbit => Math.Max(Board?.OnboardNicGbit ?? 0, Nic?.Gbit ?? 0);
    public int LoadWatts => Parts.Sum(p => p.Watts);
    public bool PsuSufficient => Psu is not null && Psu.CapacityWatts >= LoadWatts;

    /// <summary>Restzeit eines Neustarts; solange ist der Server nicht erreichbar.</summary>
    public double BootRemainingSeconds { get; private set; }

    public bool IsBooting => BootRemainingSeconds > 0;

    /// <summary>Server ist erreichbar und hat ein System.</summary>
    public bool IsUp => IsPoweredOn && OsInstalled && !IsBooting && NetworkConnected;

    // ---------- Ort und Kabel (Regeln 12–13) ----------

    /// <summary>Wo der Server steht. Alte Spielstände und Tests: im Regal und angeschlossen.</summary>
    public ServerLocation Location { get; internal set; } = ServerLocation.Rack;

    /// <summary>Spieler, der ihn trägt (nur bei <see cref="ServerLocation.Carried"/>).</summary>
    public int CarriedBy { get; internal set; }

    /// <summary>Regalplatz 0–11, wenn <see cref="Location"/> = Rack und von Hand eingeräumt.</summary>
    public int? RackSlot { get; internal set; }

    /// <summary>Freier Aufstellort, wenn <see cref="Location"/> = Floor. Null = Standardplatz (alte Spielstände).</summary>
    public Placement? Position { get; internal set; }

    /// <summary>Steht abgestellt (Regal oder frei im Raum) und kann angeschlossen werden. Der Ort ändert nichts an der Funktion (D-018).</summary>
    public bool IsPlaced => Location is ServerLocation.Rack or ServerLocation.Floor;

    /// <summary>Gebrauchter Komplettserver von 1–3-Sterne-Verkäufer: Inhalt erst nach dem Aufschrauben bekannt (Gebrauchtmarkt Regel 13).</summary>
    public bool PartsRevealed { get; internal set; } = true;

    /// <summary>Alte Daten auf nicht gelöschten Platten (Gag-Fund), null = sauber. `wipe` oder install-os löscht sie.</summary>
    public string? OldData { get; internal set; }

    // Stapeln (Regel 15): alle Gehäuse im Spiel sind bisher Tower (Klasse mittel), Maße wie das Blechkiste-Modell.
    public string StackKey => $"server:{Name}";
    public double Width => Tuning.TowerWidth;
    public double Height => Tuning.TowerHeight;
    public double Depth => Tuning.TowerDepth;
    public WeightClass Weight => WeightClass.Medium;
    public IStackable? StackedOn { get; internal set; }

    /// <summary>Stromkabel steckt (am Server) und die Leiste dahinter hat Strom. Setzen ändert nur, ob es steckt.</summary>
    public bool PowerConnected { get => PowerPlugged && PowerFed; internal set => PowerPlugged = value; }

    /// <summary>Netzwerkkabel steckt und der Switch dahinter hängt am Router. Setzen ändert nur, ob es steckt.</summary>
    public bool NetworkConnected { get => NetworkPlugged && NetworkLinked; internal set => NetworkPlugged = value; }

    public bool PowerPlugged { get; private set; } = true;
    public bool NetworkPlugged { get; private set; } = true;
    internal bool PowerFed { get; set; } = true;
    internal bool NetworkLinked { get; set; } = true;

    /// <summary>Platz, in dem das Kabel steckt (null bei steckendem Kabel = alter Spielstand ohne Platz). Regel 13, D-019.</summary>
    public PortRef? PowerPort { get; internal set; }
    public PortRef? NetworkPort { get; internal set; }
    public IReadOnlyList<CablePoint> PowerRoute { get; internal set; } = [];
    public IReadOnlyList<CablePoint> NetworkRoute { get; internal set; } = [];

    /// <summary>Wurde mit losem Board getragen: Beim nächsten Einschalten startet er einmal neu (Regel 10).</summary>
    public bool WobblyAfterCarry { get; internal set; }

    // ---------- Laufzeit ----------

    /// <summary>Echtzeit-Sekunden seit dem letzten Start (für uptime und den Uptime-Altar).</summary>
    public double UpSeconds { get; internal set; }

    public double UptimeDays => UpSeconds / Tuning.RealSecondsPerDay;

    /// <summary>Wie lange die CPU schon ohne Kühlung läuft (Lüfterkabel oder Kühler fehlt).</summary>
    public double OverheatSeconds { get; internal set; }

    /// <summary>Platten, die heil sind und die Daten tragen (bei RAID 1: gespiegelt).</summary>
    public IEnumerable<Drive> HealthyDataDrives => _drives.Where(d => !d.IsBroken && !_unsynced.Contains(d) && IsDriveConnected(d));

    /// <summary>Neue Platte im RAID 1, die noch gespiegelt werden muss.</summary>
    public bool IsDriveSynced(Drive drive) => _drives.Contains(drive) && !_unsynced.Contains(drive);

    /// <summary>RAID 1 läuft nur noch auf einer Platte (docs/features/wear/design.md, Regel 4).</summary>
    public bool IsDegraded => OsInstalled && StorageMode == StorageMode.Mirror && HealthyDataDrives.Count() < 2;

    /// <summary>Irgendein Teil ist kaputt.</summary>
    public bool HasBrokenPart => Parts.Any(p => p.IsBroken);

    /// <summary>Kaputte Teile, ohne die der Server nicht startet.</summary>
    private IEnumerable<Part> BrokenVitalParts =>
        new Part?[] { Board, Psu, Nic }.OfType<Part>().Concat(_cpus).Where(p => p.IsBroken);

    /// <summary>
    /// Teil einsetzen. Ohne <paramref name="handsOn"/> ist es sofort fertig verschraubt und verkabelt (Klick-Weg, alte Spielstände);
    /// mit <paramref name="handsOn"/> liegt es nur im Slot und Schrauben und Kabel fehlen noch (Werkbank-Nahansicht).
    /// </summary>
    internal ActionResult TryInstall(Part part, bool handsOn = false)
    {
        if (CanInstall(part, handsOn) is { Ok: false } refused) return refused;
        var result = Insert(part, dryRun: false);
        if (result.Ok)
        {
            var steps = Assembly.StepsFor(part, Chassis);
            _assembly[part] = part is global::RackRise.Sim.Parts.Chassis || !handsOn ? [.. steps] : [];
        }
        return result;
    }

    /// <summary>Würde das Teil passen? Gleiche Prüfung wie <see cref="TryInstall"/>, ohne etwas zu ändern (Ziehen mit Rückmeldung, D-024).</summary>
    public ActionResult CanInstall(Part part, bool handsOn = false)
    {
        if (IsPoweredOn && !(part is Drive && Chassis?.HotSwap == true))
            return ActionResult.Fail("Erst ausschalten. Im laufenden Betrieb gehen nur Platten in Hot-Swap-Schächten.");
        if (handsOn && part is not global::RackRise.Sim.Parts.Chassis && !(part is Drive && Chassis?.HotSwap == true) && SidePanelOn)
            return ActionResult.Fail("Erst das Seitenteil abnehmen (zwei Rändelschrauben hinten).");
        return Insert(part, dryRun: true);
    }

    private ActionResult Insert(Part part, bool dryRun)
    {
        switch (part)
        {
            case Chassis chassis:
                if (Chassis is not null) return ActionResult.Fail("Es steht schon ein Gehäuse auf der Werkbank.");
                if (!dryRun) Chassis = chassis;
                return ActionResult.Success;

            case Motherboard board:
                if (Chassis is null) return ActionResult.Fail("Erst ein Gehäuse einbauen.");
                if (Board is not null) return ActionResult.Fail("Es ist schon ein Mainboard drin.");
                if (board.FormFactor > Chassis.MaxBoard)
                    return ActionResult.Fail($"Das Board ({board.FormFactor}) ist zu groß für dieses Gehäuse (max. {Chassis.MaxBoard}).");
                if (!dryRun) Board = board;
                return ActionResult.Success;

            case Cpu cpu:
                if (Board is null) return ActionResult.Fail("Erst ein Mainboard einbauen.");
                if (cpu.Socket != Board.Socket)
                    return ActionResult.Fail($"Falscher Sockel: CPU braucht {cpu.Socket}, das Board hat {Board.Socket}.");
                if (_cpus.Count >= Board.CpuSockets) return ActionResult.Fail("Alle CPU-Sockel sind belegt.");
                if (!dryRun) _cpus.Add(cpu);
                return ActionResult.Success;

            case Ram ram:
                if (Board is null) return ActionResult.Fail("Erst ein Mainboard einbauen.");
                if (ram.Generation != Board.Memory)
                    return ActionResult.Fail($"Falscher RAM: {ram.Generation} passt nicht in ein {Board.Memory}-Board.");
                if (_ram.Count >= Board.RamSlots) return ActionResult.Fail("Alle RAM-Slots sind belegt.");
                if (!dryRun) _ram.Add(ram);
                return ActionResult.Success;

            case Drive drive:
                if (Chassis is null) return ActionResult.Fail("Erst ein Gehäuse einbauen.");
                if (_drives.Count >= Chassis.DriveBays) return ActionResult.Fail("Alle Plattenschächte sind belegt.");
                if (dryRun) return ActionResult.Success;
                _drives.Add(drive);
                if (OsInstalled && StorageMode == StorageMode.Mirror) _unsynced.Add(drive); // muss erst gespiegelt werden
                return ActionResult.Success;

            case PowerSupply psu:
                if (Chassis is null) return ActionResult.Fail("Erst ein Gehäuse einbauen.");
                if (Psu is not null) return ActionResult.Fail("Es ist schon ein Netzteil drin.");
                if (!dryRun) Psu = psu;
                return ActionResult.Success;

            case NetworkCard nic:
                if (Board is null) return ActionResult.Fail("Erst ein Mainboard einbauen.");
                if (Nic is not null) return ActionResult.Fail("Es ist schon eine Netzwerkkarte drin.");
                if (!dryRun) Nic = nic;
                return ActionResult.Success;

            default:
                return ActionResult.Fail("Unbekanntes Teil.");
        }
    }

    /// <summary>Teil ausbauen. Mit <paramref name="handsOn"/> müssen vorher alle Schrauben raus und Kabel ab sein.</summary>
    internal ActionResult TryRemove(Part part, bool handsOn = false)
    {
        if (IsPoweredOn && !(part is Drive && Chassis?.HotSwap == true))
            return ActionResult.Fail("Erst ausschalten. Im laufenden Betrieb gehen nur Platten in Hot-Swap-Schächten.");
        if (handsOn && Parts.Contains(part))
        {
            if (part is global::RackRise.Sim.Parts.Chassis && SidePanelOn) return ActionResult.Fail("Das Gehäuse ist zu. Erst das Seitenteil abnehmen.");
            if (part is not global::RackRise.Sim.Parts.Chassis && !(part is Drive && Chassis?.HotSwap == true) && SidePanelOn)
                return ActionResult.Fail("Erst das Seitenteil abnehmen.");
            if (part is not global::RackRise.Sim.Parts.Chassis && DoneSteps(part).Count > 0)
                return ActionResult.Fail($"Erst lösen: {string.Join(", ", DoneSteps(part).Select(Assembly.Describe))}.");
        }
        var result = Extract(part);
        if (result.Ok) _assembly.Remove(part);
        return result;
    }

    private ActionResult Extract(Part part)
    {
        switch (part)
        {
            case Chassis c when ReferenceEquals(c, Chassis):
                if (Board is not null || Psu is not null || _drives.Count > 0)
                    return ActionResult.Fail("Erst alle Teile aus dem Gehäuse ausbauen.");
                Chassis = null;
                return ActionResult.Success;

            case Motherboard b when ReferenceEquals(b, Board):
                if (_cpus.Count > 0 || _ram.Count > 0 || Nic is not null)
                    return ActionResult.Fail("Erst CPU, RAM und Netzwerkkarte vom Board nehmen.");
                Board = null;
                return ActionResult.Success;

            case Cpu cpu when _cpus.Remove(cpu):
                return ActionResult.Success;

            case Ram ram when _ram.Remove(ram):
                return ActionResult.Success;

            case Drive drive when _drives.Remove(drive):
                _unsynced.Remove(drive);
                if (Job is { Kind: JobKind.RaidRebuild }) Job = null;
                // Ohne Spiegelung (oder ohne heile Platte mit Daten) sind die Daten weg.
                if (StorageMode == StorageMode.Single || !HealthyDataDrives.Any()) WipeSystem();
                return ActionResult.Success;

            case PowerSupply p when ReferenceEquals(p, Psu):
                Psu = null;
                return ActionResult.Success;

            case NetworkCard n when ReferenceEquals(n, Nic):
                Nic = null;
                return ActionResult.Success;

            default:
                return ActionResult.Fail("Dieses Teil ist nicht in diesem Server.");
        }
    }

    internal ActionResult PowerOn()
    {
        if (IsPoweredOn) return ActionResult.Fail("Der Server läuft schon.");
        if (!IsComplete)
            return ActionResult.Fail("Es fehlt noch etwas: Gehäuse, Board, CPU, RAM, Platte und Netzteil sind Pflicht.");
        if (!PowerPlugged)
            return ActionResult.Fail("Kein Strom am Server. Erst das Stromkabel in die Steckdosenleiste stecken.");
        if (!PowerConnected)
            return ActionResult.Fail("Das Kabel steckt, aber die Leiste hat selbst keinen Strom. Ihr Kabel muss in die Wand oder in eine Leiste mit Strom.");
        // Fehlerbilder beim Einschalten (Regel 10): erst der Knopf, dann der Strom.
        if (!IsDone(Board!, Assembly.Frontpanel))
            return ActionResult.Fail("Du drückst den Einschaltknopf. Nichts. Gar nichts. Nicht mal ein Klicken.");
        if (!IsDone(Psu!, Assembly.Atx24))
            return ActionResult.Fail("Der Server bleibt komplett tot. Kein Lüfter dreht sich.");
        if (!IsDone(Psu!, Assembly.Cpu8))
            return ActionResult.Fail("Die Lüfter drehen, aber der Server startet nicht. Piep. Piep. Piep.");
        if (BrokenVitalParts.FirstOrDefault() is { } broken)
            return ActionResult.Fail($"Der Server bleibt dunkel. Kaputt: {broken.Name}. Austauschen!");
        IsPoweredOn = true;
        UpSeconds = 0;
        OverheatSeconds = 0;
        _runningServices.UnionWith(_installedServices); // Dienste starten beim Booten
        if (WobblyAfterCarry)
        {
            WobblyAfterCarry = false;
            Reboot(); // „Irgendwas klappert.“ Einmal neu starten, dann sitzt alles.
        }
        else ResumeRebuild();
        return ActionResult.Success;
    }

    /// <summary>Unterbrochenen Rebuild neu starten (docs/features/power-heat/design.md, Edge cases).</summary>
    private void ResumeRebuild()
    {
        if (_pendingRebuild is not { } arg) return;
        _pendingRebuild = null;
        if (!int.TryParse(arg, out var index) || index >= _drives.Count) return;
        var drive = _drives[index];
        if (OsInstalled && StorageMode == StorageMode.Mirror && !drive.IsBroken && _unsynced.Contains(drive) && IsDriveConnected(drive) && HealthyDataDrives.Any())
            Job = new ServerJob(JobKind.RaidRebuild, arg, Tuning.RaidRebuildSeconds);
    }

    private void RememberRebuild()
    {
        if (Job is { Kind: JobKind.RaidRebuild } job) _pendingRebuild = job.Argument;
    }

    /// <summary>Neustart: Dienste aus, nach <see cref="Tuning.RebootSeconds"/> wieder da.</summary>
    internal ActionResult Reboot()
    {
        if (!IsPoweredOn) return ActionResult.Fail("Der Server ist aus.");
        _runningServices.Clear();
        RememberRebuild();
        Job = null;
        UpSeconds = 0;
        BootRemainingSeconds = Tuning.RebootSeconds;
        return ActionResult.Success;
    }

    internal void TickBoot(double seconds)
    {
        if (!IsPoweredOn) return;
        if (!IsBooting)
        {
            UpSeconds += seconds;
            return;
        }
        BootRemainingSeconds = Math.Max(0, BootRemainingSeconds - seconds);
        if (!IsBooting)
        {
            _runningServices.UnionWith(_installedServices);
            ResumeRebuild();
        }
    }

    internal void PowerOff()
    {
        if (IsPoweredOn) RememberRebuild();
        IsPoweredOn = false;
        UpSeconds = 0;
        OverheatSeconds = 0;
        BootRemainingSeconds = 0;
        _runningServices.Clear();
        Job = null; // Abgebrochene Installation fängt beim nächsten Mal von vorn an
    }

    /// <summary>Zustand aus einem Spielstand übernehmen. Teile müssen vorher (ausgeschaltet) eingebaut sein.</summary>
    internal void RestoreState(bool poweredOn, bool osInstalled, StorageMode mode,
        IEnumerable<string> installed, IEnumerable<string> running, double bootRemainingSeconds, ServerJob? job,
        IEnumerable<int>? unsyncedDrives = null)
    {
        _unsynced.Clear();
        foreach (var i in unsyncedDrives ?? []) _unsynced.Add(_drives[i]);
        IsPoweredOn = poweredOn;
        OsInstalled = osInstalled;
        StorageMode = mode;
        _installedServices.Clear();
        _installedServices.UnionWith(installed);
        _runningServices.Clear();
        _runningServices.UnionWith(running);
        BootRemainingSeconds = bootRemainingSeconds;
        Job = job;
    }

    internal void CompleteOsInstall(StorageMode mode)
    {
        StorageMode = mode;
        OsInstalled = true;
        _unsynced.Clear();
        _installedServices.Clear();
        _runningServices.Clear();
    }

    internal void CompletePackageInstall(string service)
    {
        _installedServices.Add(service);
        _runningServices.Add(service);
    }

    public bool IsServiceInstalled(string service) => _installedServices.Contains(service);
    public bool IsServiceRunning(string service) => _runningServices.Contains(service);

    internal bool StartService(string service) => IsPoweredOn && !IsBooting && _installedServices.Contains(service) && _runningServices.Add(service);
    internal bool StopService(string service) => _runningServices.Remove(service);

    /// <summary>Nummern der Platten, die auf den Rebuild warten (für den Spielstand).</summary>
    internal IEnumerable<int> UnsyncedDriveIndexes => _drives.Select((d, i) => (d, i)).Where(x => _unsynced.Contains(x.d)).Select(x => x.i);

    /// <summary>Rebuild fertig: Die Platte trägt jetzt die Spiegelung.</summary>
    internal void CompleteRebuild(Drive drive) => _unsynced.Remove(drive);

    /// <summary>Datenverlust nach Plattenausfall: System weg, Server läuft ohne System weiter.</summary>
    internal void Crash()
    {
        Job = null;
        WipeSystem();
    }

    /// <summary>Hartes Aus (Netzteil, CPU, Board, NIC kaputt, Sicherung, Hitze).</summary>
    internal void HardOff() => PowerOff();

    // ---------- Schrauben und Kabel (Regeln 9–11) ----------

    public IReadOnlyCollection<string> DoneSteps(Part part) => _assembly.TryGetValue(part, out var done) ? done : [];

    public bool IsDone(Part part, string step) => _assembly.TryGetValue(part, out var done) && done.Contains(step);

    /// <summary>Alle Schritte, die das Teil in diesem Server braucht.</summary>
    public IReadOnlyList<string> StepsOf(Part part) => Assembly.StepsFor(part, Chassis);

    /// <summary>Teil ist komplett verschraubt und verkabelt.</summary>
    public bool IsFullyAssembled(Part part) => StepsOf(part).All(s => IsDone(part, s));

    /// <summary>Seitenteil ist drauf (Gehäuse zu).</summary>
    public bool SidePanelOn => Chassis is not null && IsDone(Chassis, Assembly.Panel);

    /// <summary>Zugeschraubt: Seitenteil drauf und beide Rändelschrauben fest. Nur so lässt sich der Server tragen.</summary>
    public bool IsClosed => Chassis is not null && IsFullyAssembled(Chassis);

    /// <summary>Platte hat Daten- und Stromkabel (oder sitzt in einem Hot-Swap-Schacht).</summary>
    public bool IsDriveConnected(Drive drive) =>
        StepsOf(drive).Where(Assembly.IsCable).All(s => IsDone(drive, s));

    /// <summary>Alle CPUs haben Kühler und Lüfterkabel.</summary>
    public bool CpusCooled => _cpus.All(c => IsDone(c, Assembly.Cooler) && IsDone(c, Assembly.CpuFan));

    /// <summary>Irgendeine CPU ohne Wärmeleitpaste.</summary>
    public bool MissingPaste => _cpus.Any(c => !IsDone(c, Assembly.Paste));

    /// <summary>Teil wackelt, weil Schrauben fehlen (Board, Platte, Netzteil, Karte): Verschleiß doppelt.</summary>
    public bool IsLoose(Part part) =>
        part is Motherboard or Drive or PowerSupply or NetworkCard &&
        StepsOf(part).Where(Assembly.IsScrew).Any(s => !IsDone(part, s));

    /// <summary>Keine einzige Board-Schraube drin.</summary>
    public bool BoardUnscrewed => Board is not null && StepsOf(Board).Where(Assembly.IsScrew).All(s => !IsDone(Board, s));

    /// <summary>Alles, was noch offen ist (Sichtprüfung, Taste F). Das offene Seitenteil zählt mit.</summary>
    public IEnumerable<AssemblyIssue> Issues =>
        Parts.SelectMany(p => StepsOf(p).Where(s => !IsDone(p, s)).Select(s => new AssemblyIssue(p, s)));

    /// <summary>Schritte, die gerade möglich sind (leuchten in der Nahansicht). <paramref name="undo"/> = Lösen statt Festmachen.</summary>
    public IEnumerable<AssemblyIssue> AvailableSteps(bool undo = false) =>
        Parts.SelectMany(p => StepsOf(p).Where(s => IsDone(p, s) == undo && CanToggle(p, s, undo).Ok).Select(s => new AssemblyIssue(p, s)));

    /// <summary>Einen Schritt erledigen oder rückgängig machen.</summary>
    internal ActionResult ToggleStep(Part part, string step, bool undo = false)
    {
        var check = CanToggle(part, step, undo);
        if (!check.Ok) return check;
        if (undo) _assembly[part].Remove(step);
        else _assembly[part].Add(step);
        return ActionResult.Success;
    }

    private ActionResult CanToggle(Part part, string step, bool undo)
    {
        if (!_assembly.TryGetValue(part, out var done)) return ActionResult.Fail("Das Teil steckt nicht in diesem Server.");
        if (!StepsOf(part).Contains(step)) return ActionResult.Fail("Das gibt es an diesem Teil nicht.");
        if (done.Contains(step) != undo) return ActionResult.Fail(undo ? "Ist schon gelöst." : "Ist schon erledigt.");
        if (IsPoweredOn) return ActionResult.Fail("Nicht im laufenden Betrieb. Erst ausschalten.");
        bool Has(string s) => done.Contains(s);

        if (part is global::RackRise.Sim.Parts.Chassis)
        {
            if (step == Assembly.Panel)
            {
                if (undo && StepsOf(part).Any(s => s != Assembly.Panel && Has(s))) return ActionResult.Fail("Erst die Rändelschrauben lösen.");
                return ActionResult.Success;
            }
            return Has(Assembly.Panel) ? ActionResult.Success : ActionResult.Fail("Erst das Seitenteil aufsetzen.");
        }

        if (SidePanelOn && !(part is Drive && Chassis?.HotSwap == true)) return ActionResult.Fail("Das Seitenteil ist drauf. Erst abnehmen.");

        switch (part)
        {
            case Motherboard when step.StartsWith(Assembly.Screw, StringComparison.Ordinal) && !undo && !Has(Assembly.IoShield):
                return ActionResult.Fail("Erst die I/O-Blende einsetzen.");
            case Motherboard when step == Assembly.IoShield && undo && StepsOf(part).Any(s => s.StartsWith(Assembly.Screw, StringComparison.Ordinal) && Has(s)):
                return ActionResult.Fail("Erst die Board-Schrauben lösen.");
            case Cpu when step is Assembly.Paste or Assembly.Cooler && !undo && !Has(Assembly.Lever):
                return ActionResult.Fail("Erst den Sockelhebel schließen.");
            case Cpu when step == Assembly.Paste && !undo && Has(Assembly.Cooler):
                return ActionResult.Fail("Der Kühler sitzt schon drauf. Paste geht nur vorher.");
            case Cpu when (step.StartsWith(Assembly.CoolerScrew, StringComparison.Ordinal) || step == Assembly.CpuFan) && !undo && !Has(Assembly.Cooler):
                return ActionResult.Fail("Erst den Kühler aufsetzen.");
            case Cpu when step == Assembly.Cooler && undo && (Has(Assembly.CpuFan) || StepsOf(part).Any(s => s.StartsWith(Assembly.CoolerScrew, StringComparison.Ordinal) && Has(s))):
                return ActionResult.Fail("Erst Kühlerschrauben lösen und Lüfterkabel abziehen.");
            case Cpu when step is Assembly.Lever or Assembly.Paste && undo && Has(Assembly.Cooler):
                return ActionResult.Fail("Erst den Kühler abnehmen.");
            case PowerSupply when step is Assembly.Atx24 or Assembly.Cpu8 && !undo && Board is null:
                return ActionResult.Fail("Ohne Mainboard gibt es nichts zum Einstecken.");
        }
        return ActionResult.Success;
    }

    /// <summary>Spielstand: erledigte Schritte je Teil (Reihenfolge wie <see cref="Parts"/>).</summary>
    internal List<List<string>> AssemblyState => Parts.Select(p => DoneSteps(p).Order().ToList()).ToList();

    internal void RestoreAssembly(List<List<string>>? state)
    {
        if (state is null) return; // alte Stände: alles fertig verschraubt
        var parts = Parts.ToList();
        for (var i = 0; i < parts.Count && i < state.Count; i++) _assembly[parts[i]] = [.. state[i]];
    }

    internal string? PendingRebuild
    {
        get => _pendingRebuild;
        set => _pendingRebuild = value;
    }

    private void WipeSystem()
    {
        _unsynced.Clear();
        OsInstalled = false;
        StorageMode = StorageMode.Single;
        _installedServices.Clear();
        _runningServices.Clear();
    }
}
