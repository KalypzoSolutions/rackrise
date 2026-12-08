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

    public Game(decimal startCash = GameInfo.StartingCashEuro)
    {
        Wallet = new Wallet(startCash);
        Clock.WeekEnded += BillWeek;
        Terminal = new Terminal(this);
    }

    public GameClock Clock { get; } = new();
    public Wallet Wallet { get; }
    public Reputation Reputation { get; } = new(Tuning.StartReputation);
    public Terminal Terminal { get; }
    public List<Part> Inventory { get; } = [];
    public IReadOnlyList<Server> Servers => _servers;
    public IReadOnlyList<Contract> Contracts => _contracts;
    public IReadOnlyList<Inquiry> Inquiries => _inquiries;
    public WeeklyStatement? LastStatement { get; private set; }

    public event Action<WeeklyStatement>? WeekBilled;

    /// <summary>Neues Spiel für M1: Startteile für einen Server und ein fester erster Kunde.</summary>
    public static Game NewGame()
    {
        var game = new Game();
        game.Inventory.AddRange(Catalog.StarterKit());
        game._inquiries.Add(new Inquiry(
            "Lena (Informatikstudentin)",
            Product.MiniVps,
            "Hi! Ich brauch nen kleinen Server für mein Uni-Projekt. Muss nicht schnell sein, nur nicht ständig weg. Kaffee geht auf mich!"));
        return game;
    }

    // ---------- Server und Teile ----------

    public Server AddServer(string name)
    {
        if (_servers.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Es gibt schon einen Server namens {name}.");
        var server = new Server(name);
        _servers.Add(server);
        return server;
    }

    /// <summary>IP-Adresse im Garagen-Netz. Der Admin-PC hat <see cref="AdminPcAddress"/>.</summary>
    public string AddressOf(Server server) => $"192.168.178.{10 + _servers.IndexOf(server)}";

    public const string AdminPcAddress = "192.168.178.2";

    public Server? FindServer(string name) =>
        _servers.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Teil aus dem Inventar in den Server einbauen.</summary>
    public ActionResult InstallPart(Server server, Part part)
    {
        if (!Inventory.Contains(part)) return ActionResult.Fail("Das Teil liegt nicht im Inventar.");
        var result = server.TryInstall(part);
        if (result.Ok) Inventory.Remove(part);
        return result;
    }

    /// <summary>Teil aus dem Server ausbauen und ins Inventar legen.</summary>
    public ActionResult RemovePart(Server server, Part part)
    {
        var result = server.TryRemove(part);
        if (result.Ok) Inventory.Add(part);
        return result;
    }

    internal ActionResult StartJob(Server server, JobKind kind, string? argument, double seconds)
    {
        if (!server.IsPoweredOn) return ActionResult.Fail("Der Server ist aus.");
        if (server.Job is not null) return ActionResult.Fail($"Der Server ist beschäftigt: {server.Job.Description}.");
        server.Job = new ServerJob(kind, argument, seconds);
        return ActionResult.Success;
    }

    private static void CompleteJob(Server server, ServerJob job)
    {
        switch (job.Kind)
        {
            case JobKind.InstallOs:
                server.CompleteOsInstall(job.Argument == "raid1" ? StorageMode.Mirror : StorageMode.Single);
                break;
            case JobKind.InstallPackage:
                server.CompletePackageInstall(job.Argument!);
                break;
        }
    }

    // ---------- Kunden ----------

    public void AddInquiry(Inquiry inquiry) => _inquiries.Add(inquiry);

    public Contract AcceptInquiry(Inquiry inquiry)
    {
        if (!_inquiries.Remove(inquiry)) throw new InvalidOperationException("Diese Anfrage gibt es nicht (mehr).");
        var contract = new Contract(inquiry.CustomerName, inquiry.Product, Clock.TotalDays);
        _contracts.Add(contract);
        return contract;
    }

    public IEnumerable<Contract> ContractsOn(Server server) =>
        _contracts.Where(c => c.Status == ContractStatus.Active && ReferenceEquals(c.Server, server));

    public int FreeRamGb(Server server) => server.RamGb - ContractsOn(server).Sum(c => c.Product.RamGb);
    public int FreeStorageGb(Server server) => server.StorageGb - ContractsOn(server).Sum(c => c.Product.StorageGb);
    public double AllocatedCores(Server server) => ContractsOn(server).Sum(c => c.Product.Cores);

    /// <summary>Kunden auf einem Server bereitstellen. Kerne dürfen überbucht werden, RAM und Speicher nicht.</summary>
    public ActionResult Provision(Contract contract, Server server)
    {
        if (contract.Status != ContractStatus.WaitingForProvisioning)
            return ActionResult.Fail("Dieser Auftrag wartet nicht auf Bereitstellung.");
        if (!server.IsPoweredOn) return ActionResult.Fail($"{server.Name} ist aus.");
        if (!server.OsInstalled) return ActionResult.Fail($"Auf {server.Name} ist noch kein System installiert (install-os).");
        var missing = contract.Product.RequiredServices.Where(s => !server.IsServiceRunning(s)).ToList();
        if (missing.Count > 0) return ActionResult.Fail($"Es fehlen laufende Dienste: {string.Join(", ", missing)}.");
        if (FreeRamGb(server) < contract.Product.RamGb)
            return ActionResult.Fail($"Zu wenig freier RAM auf {server.Name} ({FreeRamGb(server)} GB frei, {contract.Product.RamGb} GB nötig).");
        if (FreeStorageGb(server) < contract.Product.StorageGb)
            return ActionResult.Fail($"Zu wenig freier Speicher auf {server.Name} ({FreeStorageGb(server)} GB frei, {contract.Product.StorageGb} GB nötig).");

        contract.Server = server;
        contract.Status = ContractStatus.Active;
        return ActionResult.Success;
    }

    // ---------- Zeit ----------

    /// <summary>Spiel um <paramref name="realSeconds"/> Echtzeit weiterlaufen lassen. Pausiert läuft nichts weiter.</summary>
    public void Update(double realSeconds)
    {
        if (Clock.IsPaused) return;
        var remaining = realSeconds;
        while (remaining > 0)
        {
            // In Schritten bis zur nächsten Tagesgrenze, damit jede Sekunde in der richtigen Woche zählt.
            var step = Math.Min(remaining, Clock.SecondsUntilNextDay);
            Simulate(step);
            Clock.Advance(step);
            remaining -= step;
        }
    }

    private void Simulate(double seconds)
    {
        foreach (var server in _servers)
        {
            server.TickBoot(seconds);
            if (server.Job is { } job && job.Advance(seconds))
            {
                server.Job = null;
                CompleteJob(server, job);
            }
            if (server.IsPoweredOn)
            {
                var kwh = server.LoadWatts * GameClock.ToGameHours(seconds) / 1000;
                _electricityThisWeek += (decimal)kwh * Tuning.ElectricityEuroPerKwh;
            }
        }

        foreach (var contract in _contracts)
        {
            switch (contract.Status)
            {
                case ContractStatus.Active:
                    contract.ActiveSecondsThisWeek += seconds;
                    if (contract.IsServed) contract.UpSecondsThisWeek += seconds;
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

        foreach (var contract in _contracts.Where(c => c.Status == ContractStatus.Active && c.ActiveSecondsThisWeek > 0))
        {
            var price = contract.Product.WeeklyPriceEuro * (decimal)(contract.ActiveSecondsThisWeek / weekSeconds);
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
                if (++contract.SlaMissesInARow >= Tuning.SlaMissesUntilCancel)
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

        Wallet.Earn(income - credits);
        Wallet.Charge(electricity);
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
