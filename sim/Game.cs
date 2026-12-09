using RackRise.Sim.Console;
using RackRise.Sim.Customers;
using RackRise.Sim.Economy;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using RackRise.Sim.Time;

namespace RackRise.Sim;

/// <summary>Der komplette Spielstand und die Spielregeln, die über mehrere Systeme gehen.</summary>
public sealed partial class Game
{
    private readonly List<Server> _servers = [];
    private readonly List<Contract> _contracts = [];
    private readonly List<Inquiry> _inquiries = [];
    private decimal _electricityThisWeek;

    public Game(decimal startCash = GameInfo.StartingCashEuro, GameRandom? random = null)
    {
        Wallet = new Wallet(startCash) { Today = () => Clock.Day };
        Random = random ?? GameRandom.FromTime();
        Clock.WeekEnded += BillWeek;
        Terminal = new Terminal(this);
        AlertRaised += OnAlertWhileSleeping;
    }

    public GameClock Clock { get; } = new();
    public Wallet Wallet { get; }
    public Reputation Reputation { get; } = new(Tuning.StartReputation);
    public Terminal Terminal { get; }

    /// <summary>Zufall des Spielstands (wird mitgespeichert).</summary>
    public GameRandom Random { get; }
    public List<Part> Inventory { get; } = [];
    public IReadOnlyList<Server> Servers => _servers;
    public IReadOnlyList<Contract> Contracts => _contracts;
    public IReadOnlyList<Inquiry> Inquiries => _inquiries;
    public WeeklyStatement? LastStatement { get; private set; }

    public event Action<WeeklyStatement>? WeekBilled;

    /// <summary>Neues Spiel: Startteile für einen Server und ein fester erster Kunde. Ab Tag 2 kommen zufällige Anfragen.</summary>
    public static Game NewGame(ulong? seed = null)
    {
        var game = new Game(GameInfo.StartingCashEuro, seed is { } s ? new GameRandom(s) : null);
        game.Inventory.AddRange(Catalog.StarterKit());
        game.FillMarket();
        game.OfferSideJobs();
        game._inquiries.Add(new Inquiry(
            "Lena (Informatikstudentin)",
            Product.MiniVps,
            "Hi! Ich brauch nen kleinen Server für mein Uni-Projekt. Muss nicht schnell sein, nur nicht ständig weg. Kaffee geht auf mich!"));
        return game;
    }

    // ---------- Server und Teile ----------

    /// <summary>Neuer Server, der schon im Regal steht und angeschlossen ist (Klick-Weg, Tests, alte Spielstände).</summary>
    public Server AddServer(string name) => AddServer(name, plug: true);

    private Server AddServer(string name, bool plug)
    {
        if (_servers.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Es gibt schon einen Server namens {name}.");
        // Neue Server stehen auf dem ersten freien Regalplatz (oder ohne Platz, wenn das Regal voll ist).
        var server = new Server(name) { RackSlot = FirstFreeShelfSlot() };
        _servers.Add(server);
        if (plug) AutoPlugServers();
        return server;
    }

    /// <summary>Server, der gerade auf der Werkbank gebaut wird (höchstens einer, Werkbank-Plätze Garage = 1).</summary>
    public Server? WorkbenchServer => _servers.FirstOrDefault(s => s.Location == ServerLocation.Workbench);

    /// <summary>Neuen Server auf der Werkbank anfangen: noch nicht im Regal, keine Kabel (Zusammenbau Regeln 6, 12, 13).</summary>
    public ActionResult<Server> StartServerOnWorkbench(string? name = null)
    {
        if (WorkbenchServer is { } busy) return ActionResult<Server>.Fail($"Auf der Werkbank liegt schon {busy.Name}.");
        name ??= NextServerName();
        if (FindServer(name) is not null) return ActionResult<Server>.Fail($"Es gibt schon einen Server namens {name}.");
        var server = AddServer(name, plug: false);
        server.Location = ServerLocation.Workbench;
        server.RackSlot = null;
        server.PowerConnected = false;
        server.NetworkConnected = false;
        return ActionResult<Server>.Success(server);
    }

    /// <summary>Freier Name kisteN.</summary>
    public string NextServerName()
    {
        for (var i = 1; ; i++)
            if (FindServer($"kiste{i}") is null) return $"kiste{i}";
    }

    /// <summary>IP-Adresse im Garagen-Netz. Der Admin-PC hat <see cref="AdminPcAddress"/>.</summary>
    public string AddressOf(Server server) => $"192.168.178.{10 + _servers.IndexOf(server)}";

    public const string AdminPcAddress = "192.168.178.2";

    public Server? FindServer(string name) =>
        _servers.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Teil aus dem Inventar in den Server einbauen. <paramref name="handsOn"/>: wie an der Werkbank, Schrauben und Kabel
    /// fehlen danach noch (Zusammenbau Regel 9); sonst fertig verschraubt.
    /// </summary>
    public ActionResult InstallPart(Server server, Part part, bool handsOn = false)
    {
        if (!Inventory.Contains(part)) return ActionResult.Fail("Das Teil liegt nicht im Inventar.");
        if (handsOn && CanWorkOn(server, part) is { Ok: false } where) return where;
        var result = server.TryInstall(part, handsOn);
        if (result.Ok) Inventory.Remove(part);
        return result;
    }

    /// <summary>Würde das Teil aus dem Inventar passen? Ohne etwas zu ändern (Ziehen mit Rückmeldung grün/rot, D-024).</summary>
    public ActionResult CanInstallPart(Server server, Part part, bool handsOn = false)
    {
        if (!Inventory.Contains(part)) return ActionResult.Fail("Das Teil liegt nicht im Inventar.");
        if (handsOn && CanWorkOn(server, part) is { Ok: false } where) return where;
        return server.CanInstall(part, handsOn);
    }

    /// <summary>Teil aus dem Server ausbauen und ins Inventar legen.</summary>
    public ActionResult RemovePart(Server server, Part part, bool handsOn = false)
    {
        if (handsOn && CanWorkOn(server, part) is { Ok: false } where) return where;
        var result = server.TryRemove(part, handsOn);
        if (result.Ok)
        {
            Inventory.Add(part);
            if (server.Location == ServerLocation.Workbench && !server.Parts.Any()) _servers.Remove(server); // leere Werkbank
        }
        return result;
    }

    internal ActionResult StartJob(Server server, JobKind kind, string? argument, double seconds)
    {
        if (!server.IsPoweredOn) return ActionResult.Fail("Der Server ist aus.");
        if (server.Job is not null) return ActionResult.Fail($"Der Server ist beschäftigt: {server.Job.Description}.");
        server.Job = new ServerJob(kind, argument, seconds * WorkFactor);
        return ActionResult.Success;
    }

    private void CompleteJob(Server server, ServerJob job)
    {
        switch (job.Kind)
        {
            case JobKind.InstallOs:
                server.CompleteOsInstall(job.Argument == "raid1" ? StorageMode.Mirror : StorageMode.Single);
                if (server.OldData is not null) OnOldDataGone(server, wiped: false);
                break;
            case JobKind.Wipe:
                OnOldDataGone(server, wiped: true);
                break;
            case JobKind.InstallPackage:
                server.CompletePackageInstall(job.Argument!);
                break;
            case JobKind.RaidRebuild when int.TryParse(job.Argument, out var index) && index < server.Drives.Count:
                server.CompleteRebuild(server.Drives[index]);
                break;
        }
    }

    // ---------- Kunden ----------

    /// <summary>Lässt sich die Anfrage annehmen? Cluster brauchen genug freie Server (Kunden, Edge cases).</summary>
    public ActionResult CanAccept(Inquiry inquiry)
    {
        if (!_inquiries.Contains(inquiry)) return ActionResult.Fail("Diese Anfrage gibt es nicht (mehr).");
        if (inquiry.OwnNetwork && !ManagedSwitches.Any())
            return ActionResult.Fail("Der Kunde will ein eigenes Netz (VLAN). Dafür brauchst du einen gemanagten Switch.");
        if (inquiry.Product.ServerCount > 1)
        {
            var free = _servers.Count(s => s.IsComplete && !ContractsOn(s).Any());
            if (free < inquiry.Product.ServerCount)
                return ActionResult.Fail($"Braucht {inquiry.Product.ServerCount} freie Server. Du hast {free}.");
        }
        return ActionResult.Success;
    }

    public Contract AcceptInquiry(Inquiry inquiry)
    {
        var check = CanAccept(inquiry);
        if (!check.Ok) throw new InvalidOperationException(check.Reason);
        _inquiries.Remove(inquiry);
        var contract = new Contract(inquiry.CustomerName, inquiry.Product, Clock.TotalDays, inquiry.DurationWeeks) { OwnNetwork = inquiry.OwnNetwork };
        if (contract.OwnNetwork) contract.WeeklyPriceEuro *= Tuning.OwnNetworkPriceFactor;
        _contracts.Add(contract);
        return contract;
    }

    public IEnumerable<Contract> ContractsOn(Server server) =>
        _contracts.Where(c => c.Status == ContractStatus.Active && c.Servers.Contains(server));

    public int FreeRamGb(Server server) => server.RamGb - ContractsOn(server).Sum(c => c.Product.Dedicated ? server.RamGb : c.Product.RamGb);

    public int FreeStorageGb(Server server) => server.StorageGb - ContractsOn(server).Sum(c => c.Product.Dedicated ? server.StorageGb : c.Product.StorageGb);
    public double AllocatedCores(Server server) => ContractsOn(server).Sum(c => CoresOn(c, server));

    /// <summary>Firmen-Cluster auf mehreren Servern bereitstellen: jeder dediziert, alle verschieden (Kunden Regel 10).</summary>
    public ActionResult Provision(Contract contract, IReadOnlyList<Server> servers)
    {
        if (contract.Product.ServerCount <= 1) return servers.Count == 1 ? Provision(contract, servers[0]) : ActionResult.Fail("Dieser Kunde braucht genau einen Server.");
        if (contract.Status != ContractStatus.WaitingForProvisioning)
            return ActionResult.Fail("Dieser Auftrag wartet nicht auf Bereitstellung.");
        if (servers.Distinct().Count() != contract.Product.ServerCount)
            return ActionResult.Fail($"Der Cluster braucht {contract.Product.ServerCount} verschiedene Server.");
        foreach (var server in servers)
        {
            var check = CheckDedicated(server);
            if (!check.Ok) return check;
        }

        contract.Servers.Clear();
        contract.Servers.AddRange(servers);
        contract.Status = ContractStatus.Active;
        contract.TermStartDay = Clock.TotalDays;
        return ActionResult.Success;
    }

    private ActionResult CheckDedicated(Server server)
    {
        if (!server.IsPoweredOn) return ActionResult.Fail($"{server.Name} ist aus.");
        if (!server.OsInstalled) return ActionResult.Fail($"Auf {server.Name} ist noch kein System installiert (install-os).");
        if (ContractsOn(server).Any()) return ActionResult.Fail($"Auf {server.Name} laufen schon Kunden. Der Cluster will jeden Server für sich.");
        return ActionResult.Success;
    }

    /// <summary>Kunden auf einem Server bereitstellen. Kerne dürfen überbucht werden, RAM und Speicher nicht.</summary>
    public ActionResult Provision(Contract contract, Server server)
    {
        if (contract.Product.ServerCount > 1)
            return ActionResult.Fail($"Ein Cluster braucht {contract.Product.ServerCount} Server auf einmal.");
        if (contract.Status != ContractStatus.WaitingForProvisioning)
            return ActionResult.Fail("Dieser Auftrag wartet nicht auf Bereitstellung.");
        if (!server.IsPoweredOn) return ActionResult.Fail($"{server.Name} ist aus.");
        if (!server.OsInstalled) return ActionResult.Fail($"Auf {server.Name} ist noch kein System installiert (install-os).");
        if (contract.Product.Dedicated && ContractsOn(server).Any())
            return ActionResult.Fail($"Ein dedizierter Kunde braucht {server.Name} für sich allein. Dort laufen schon andere Kunden.");
        if (ContractsOn(server).Any(c => c.Product.Dedicated))
            return ActionResult.Fail($"{server.Name} ist an einen dedizierten Kunden vermietet.");
        var missing = contract.Product.RequiredServices.Where(s => !server.IsServiceRunning(s)).ToList();
        if (missing.Count > 0) return ActionResult.Fail($"Es fehlen laufende Dienste: {string.Join(", ", missing)}.");
        if (FreeRamGb(server) < contract.Product.RamGb)
            return ActionResult.Fail($"Zu wenig freier RAM auf {server.Name} ({FreeRamGb(server)} GB frei, {contract.Product.RamGb} GB nötig).");
        if (FreeStorageGb(server) < contract.Product.StorageGb)
            return ActionResult.Fail($"Zu wenig freier Speicher auf {server.Name} ({FreeStorageGb(server)} GB frei, {contract.Product.StorageGb} GB nötig).");

        contract.Servers.Clear();
        contract.Servers.Add(server);
        contract.Status = ContractStatus.Active;
        contract.TermStartDay = Clock.TotalDays;
        if (contract.Product.Dedicated) contract.WeeklyPriceEuro = Product.DedicatedPrice(server.Cores) * (contract.OwnNetwork ? Tuning.OwnNetworkPriceFactor : 1);
        return ActionResult.Success;
    }

    // ---------- Zeit ----------

    /// <summary>Jeden Morgen um 08:00: Pakete kommen, neue Inserate, neue Anfragen.</summary>
    private void OnMorning()
    {
        OnInquiryHour();
        OfferSideJobs();
    }

    /// <summary>Spiel um <paramref name="realSeconds"/> Echtzeit weiterlaufen lassen. Pausiert läuft nichts weiter.</summary>
    public void Update(double realSeconds)
    {
        if (Clock.IsPaused) return;
        var remaining = realSeconds;
        while (remaining > 0)
        {
            // In Schritten bis zur nächsten Tagesgrenze bzw. 08:00, damit jede Sekunde in der richtigen Woche zählt
            // und die Anfragen pünktlich kommen.
            var before = Clock.SecondsIntoDay;
            var dayBefore = Clock.Day;
            var step = Math.Min(remaining, Clock.SecondsUntilNextDay);
            if (before < InquirySecondsIntoDay) step = Math.Min(step, InquirySecondsIntoDay - before);
            Simulate(step);
            Clock.Advance(step);
            remaining -= step;
            if (Clock.Day != dayBefore)
            {
                RollFailures();
                RollNetworkFailures();
            }
            if (before < InquirySecondsIntoDay && Clock.SecondsIntoDay >= InquirySecondsIntoDay) OnMorning();
            CheckAlerts();
        }
    }

    private void Simulate(double seconds)
    {
        foreach (var server in _servers)
        {
            server.TickBoot(seconds);
            SimulateWear(server, seconds);
            if (server.Job is { } job && job.Advance(seconds))
            {
                server.Job = null;
                CompleteJob(server, job);
            }
        }
        SimulatePower(seconds);
        SimulateNetwork(seconds);
        AutoForward();

        var now = Clock.TotalDays;
        SimulateMarket(now + seconds / Tuning.RealSecondsPerDay);
        ExpireInquiries(now + seconds / Tuning.RealSecondsPerDay);
        foreach (var contract in _contracts)
        {
            switch (contract.Status)
            {
                case ContractStatus.Active:
                    SimulateActiveContract(contract, seconds, now);
                    break;
                case ContractStatus.WaitingForProvisioning
                    when Clock.TotalDays + seconds / Tuning.RealSecondsPerDay - contract.AcceptedAtDay >= Tuning.ProvisionDeadlineDays:
                    Cancel(contract, "Nicht rechtzeitig bereitgestellt.");
                    Reputation.Change(-Tuning.ReputationLossMissedProvision);
                    break;
            }
        }
    }

    private void BillWeek(int week)
    {
        const double weekSeconds = Tuning.DaysPerWeek * Tuning.RealSecondsPerDay;
        decimal income = 0, credits = 0;
        int repGain = 0, repLoss = 0;
        var cancelled = new List<string>();

        // Auch Aufträge, die diese Woche geendet haben, zahlen ihren Anteil.
        foreach (var contract in _contracts.Where(c => c.ActiveSecondsThisWeek > 0))
        {
            var price = contract.WeeklyPriceEuro * (decimal)(contract.ActiveSecondsThisWeek / weekSeconds);
            var availability = contract.UpSecondsThisWeek / contract.ActiveSecondsThisWeek * 100;
            income += price;

            if (availability >= contract.Product.SlaPercent)
            {
                contract.SlaMissesInARow = 0;
                repGain += Tuning.ReputationPerGoodWeek;
            }
            else
            {
                credits += price * Tuning.SlaMissCreditFactor;
                repLoss += Tuning.ReputationLossSlaMiss;
                contract.SlaMissedThisTerm = true;
                if (++contract.SlaMissesInARow >= Tuning.SlaMissesUntilCancel && contract.Status == ContractStatus.Active)
                {
                    Cancel(contract, "Zweimal hintereinander zu oft offline.");
                    cancelled.Add(contract.CustomerName);
                }
            }

            contract.ActiveSecondsThisWeek = 0;
            contract.UpSecondsThisWeek = 0;
        }

        var repChange = Math.Min(repGain, Tuning.MaxReputationGainPerWeek) - repLoss;
        var electricity = decimal.Round(_electricityThisWeek, 2);
        income = decimal.Round(income, 2);
        credits = decimal.Round(credits, 2);
        _electricityThisWeek = 0;

        if (income - credits > 0) Wallet.Earn(income - credits, $"Kunden Woche {week}" + (credits > 0 ? $" (abzgl. {credits:0.00} € Gutschrift)" : ""));
        Wallet.Charge(electricity, $"Stadtwerke: Strom Woche {week}");
        Reputation.Change(repChange);

        LastStatement = new WeeklyStatement(week, income, credits, electricity, repChange, cancelled);
        WeekBilled?.Invoke(LastStatement);
    }

    private static void Cancel(Contract contract, string reason)
    {
        contract.Status = ContractStatus.Cancelled;
        contract.CancelReason = reason;
    }
}
