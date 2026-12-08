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
public sealed class Server(string name)
{
    private readonly List<Cpu> _cpus = [];
    private readonly List<Ram> _ram = [];
    private readonly List<Drive> _drives = [];
    private readonly HashSet<string> _installedServices = [];
    private readonly HashSet<string> _runningServices = [];

    /// <summary>Platten im RAID 1, die noch nicht gespiegelt sind (neu eingebaut, warten auf Rebuild).</summary>
    private readonly HashSet<Drive> _unsynced = new(ReferenceEqualityComparer.Instance);

    public string Name { get; } = name;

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
    public int RawStorageGb => _drives.Sum(d => d.SizeGb);
    public int StorageGb => StorageMode == StorageMode.Mirror ? RawStorageGb / 2 : RawStorageGb;
    public int NetworkGbit => Math.Max(Board?.OnboardNicGbit ?? 0, Nic?.Gbit ?? 0);
    public int LoadWatts => Parts.Sum(p => p.Watts);
    public bool PsuSufficient => Psu is not null && Psu.CapacityWatts >= LoadWatts;

    /// <summary>Restzeit eines Neustarts; solange ist der Server nicht erreichbar.</summary>
    public double BootRemainingSeconds { get; private set; }

    public bool IsBooting => BootRemainingSeconds > 0;

    /// <summary>Server ist erreichbar und hat ein System.</summary>
    public bool IsUp => IsPoweredOn && OsInstalled && !IsBooting;

    /// <summary>Platten, die heil sind und die Daten tragen (bei RAID 1: gespiegelt).</summary>
    public IEnumerable<Drive> HealthyDataDrives => _drives.Where(d => !d.IsBroken && !_unsynced.Contains(d));

    /// <summary>Neue Platte im RAID 1, die noch gespiegelt werden muss.</summary>
    public bool IsDriveSynced(Drive drive) => _drives.Contains(drive) && !_unsynced.Contains(drive);

    /// <summary>RAID 1 läuft nur noch auf einer Platte (docs/features/wear/design.md, Regel 4).</summary>
    public bool IsDegraded => OsInstalled && StorageMode == StorageMode.Mirror && HealthyDataDrives.Count() < 2;

    /// <summary>Irgendein Teil ist kaputt.</summary>
    public bool HasBrokenPart => Parts.Any(p => p.IsBroken);

    /// <summary>Kaputte Teile, ohne die der Server nicht startet.</summary>
    private IEnumerable<Part> BrokenVitalParts =>
        new Part?[] { Board, Psu, Nic }.OfType<Part>().Concat(_cpus).Where(p => p.IsBroken);

    public ActionResult TryInstall(Part part)
    {
        if (IsPoweredOn && !(part is Drive && Chassis?.HotSwap == true))
            return ActionResult.Fail("Erst ausschalten. Im laufenden Betrieb gehen nur Platten in Hot-Swap-Schächten.");

        switch (part)
        {
            case Chassis chassis:
                if (Chassis is not null) return ActionResult.Fail("Es steht schon ein Gehäuse auf der Werkbank.");
                Chassis = chassis;
                return ActionResult.Success;

            case Motherboard board:
                if (Chassis is null) return ActionResult.Fail("Erst ein Gehäuse einbauen.");
                if (Board is not null) return ActionResult.Fail("Es ist schon ein Mainboard drin.");
                if (board.FormFactor > Chassis.MaxBoard)
                    return ActionResult.Fail($"Das Board ({board.FormFactor}) ist zu groß für dieses Gehäuse (max. {Chassis.MaxBoard}).");
                Board = board;
                return ActionResult.Success;

            case Cpu cpu:
                if (Board is null) return ActionResult.Fail("Erst ein Mainboard einbauen.");
                if (cpu.Socket != Board.Socket)
                    return ActionResult.Fail($"Falscher Sockel: CPU braucht {cpu.Socket}, das Board hat {Board.Socket}.");
                if (_cpus.Count >= Board.CpuSockets) return ActionResult.Fail("Alle CPU-Sockel sind belegt.");
                _cpus.Add(cpu);
                return ActionResult.Success;

            case Ram ram:
                if (Board is null) return ActionResult.Fail("Erst ein Mainboard einbauen.");
                if (ram.Generation != Board.Memory)
                    return ActionResult.Fail($"Falscher RAM: {ram.Generation} passt nicht in ein {Board.Memory}-Board.");
                if (_ram.Count >= Board.RamSlots) return ActionResult.Fail("Alle RAM-Slots sind belegt.");
                _ram.Add(ram);
                return ActionResult.Success;

            case Drive drive:
                if (Chassis is null) return ActionResult.Fail("Erst ein Gehäuse einbauen.");
                if (_drives.Count >= Chassis.DriveBays) return ActionResult.Fail("Alle Plattenschächte sind belegt.");
                _drives.Add(drive);
                if (OsInstalled && StorageMode == StorageMode.Mirror) _unsynced.Add(drive); // muss erst gespiegelt werden
                return ActionResult.Success;

            case PowerSupply psu:
                if (Chassis is null) return ActionResult.Fail("Erst ein Gehäuse einbauen.");
                if (Psu is not null) return ActionResult.Fail("Es ist schon ein Netzteil drin.");
                Psu = psu;
                return ActionResult.Success;

            case NetworkCard nic:
                if (Board is null) return ActionResult.Fail("Erst ein Mainboard einbauen.");
                if (Nic is not null) return ActionResult.Fail("Es ist schon eine Netzwerkkarte drin.");
                Nic = nic;
                return ActionResult.Success;

            default:
                return ActionResult.Fail("Unbekanntes Teil.");
        }
    }

    public ActionResult TryRemove(Part part)
    {
        if (IsPoweredOn && !(part is Drive && Chassis?.HotSwap == true))
            return ActionResult.Fail("Erst ausschalten. Im laufenden Betrieb gehen nur Platten in Hot-Swap-Schächten.");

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

    public ActionResult PowerOn()
    {
        if (IsPoweredOn) return ActionResult.Fail("Der Server läuft schon.");
        if (!IsComplete)
            return ActionResult.Fail("Es fehlt noch etwas: Gehäuse, Board, CPU, RAM, Platte und Netzteil sind Pflicht.");
        if (BrokenVitalParts.FirstOrDefault() is { } broken)
            return ActionResult.Fail($"Der Server bleibt dunkel. Kaputt: {broken.Name}. Austauschen!");
        IsPoweredOn = true;
        _runningServices.UnionWith(_installedServices); // Dienste starten beim Booten
        return ActionResult.Success;
    }

    /// <summary>Neustart: Dienste aus, nach <see cref="Tuning.RebootSeconds"/> wieder da.</summary>
    public ActionResult Reboot()
    {
        if (!IsPoweredOn) return ActionResult.Fail("Der Server ist aus.");
        _runningServices.Clear();
        Job = null;
        BootRemainingSeconds = Tuning.RebootSeconds;
        return ActionResult.Success;
    }

    internal void TickBoot(double seconds)
    {
        if (!IsBooting) return;
        BootRemainingSeconds = Math.Max(0, BootRemainingSeconds - seconds);
        if (!IsBooting) _runningServices.UnionWith(_installedServices);
    }

    public void PowerOff()
    {
        IsPoweredOn = false;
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

    /// <summary>Hartes Aus (Netzteil, CPU, Board, NIC kaputt).</summary>
    internal void HardOff() => PowerOff();

    private void WipeSystem()
    {
        _unsynced.Clear();
        OsInstalled = false;
        StorageMode = StorageMode.Single;
        _installedServices.Clear();
        _runningServices.Clear();
    }
}
