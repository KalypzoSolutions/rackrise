using RackRise.Sim.Customers;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Netzwerk-Verwaltung (docs/features/network-admin/design.md Regeln 1–5, D-030): Adressen, Zugang, Firewall/Portfreigaben, VLANs.
/// shortcut: Der Admin-PC hängt unsichtbar am Router (wie das Internet-Kabel), ohne eigenen Port; eigenes Kabel, falls es Spielwert bekommt.
/// </summary>
public sealed partial class Game
{
    /// <summary>Der Router an der Internet-Dose (es gibt nur eine).</summary>
    public GarageDevice? Router => _devices.FirstOrDefault(d => d.Kind == DeviceKind.Router && d.Uplink == InternetPort);

    /// <summary>Gemanagte Switches in Kaufreihenfolge (Adressen .3–.9).</summary>
    private IEnumerable<GarageDevice> ManagedSwitches => _devices.Where(d => d.Kind == DeviceKind.Switch && d.Model!.Managed).OrderBy(d => d.Id);

    /// <summary>Regel 1: Router .1, gemanagte Switches .3–.9, sonst keine Adresse.</summary>
    public string? AddressOf(GarageDevice device)
    {
        if (device == Router) return $"{Tuning.LanPrefix}1";
        var i = ManagedSwitches.ToList().IndexOf(device);
        return i is >= 0 and < Tuning.MaxManagedSwitchAddresses ? $"{Tuning.LanPrefix}{3 + i}" : null;
    }

    public GarageDevice? DeviceAt(string address) => _devices.FirstOrDefault(d => AddressOf(d) == address);

    /// <summary>Standard-Zugang vom Aufkleber (Regel 2).</summary>
    public static (string User, string Password) DefaultLogin(GarageDevice device) => device.Model?.Maker switch
    {
        "Weichensteller" => ("admin", "weiche"),
        "Knotenpunkt" => ("root", device.Serial),
        _ => ("admin", "admin"),
    };

    public static bool UsesDefaultPassword(GarageDevice device) => device.Manageable && device.Password is null;

    public static bool CheckLogin(GarageDevice device, string user, string password) =>
        user == DefaultLogin(device).User && password == (device.Password ?? DefaultLogin(device).Password);

    internal ActionResult ChangePassword(GarageDevice device, string password)
    {
        if (password.Length < Tuning.MinPasswordLength) return ActionResult.Fail($"Mindestens {Tuning.MinPasswordLength} Zeichen. „1234“ zählt nicht als Passwort.");
        if (password == DefaultLogin(device).Password) return ActionResult.Fail("Das ist das alte Standard-Passwort. Netter Versuch.");
        device.Password = password;
        return new ActionResult(true, "Passwort geändert. Auf einen Zettel schreiben und unter die Tastatur kleben (nicht).");
    }

    // ---------- Erreichbarkeit vom Admin-PC ----------

    /// <summary>VLAN eines Anschlusses: Port am gemanagten Switch zählt, sonst das VLAN des Geräts davor (Router = 1).</summary>
    private int VlanAt(PortRef? port)
    {
        for (var depth = 0; port is { } p && depth < 16; depth++)
        {
            var device = DeviceById(p.DeviceId);
            if (device is null || device.Kind == DeviceKind.Router) return 1;
            if (device.Model!.Managed) return device.VlanOf(p.Port);
            port = device.Uplink;
        }
        return 1;
    }

    public int VlanOf(Server server) => VlanAt(server.NetworkPort);

    /// <summary>Weboberfläche oder Konsole des Geräts ist vom Admin-PC aus erreichbar (Regel 2, ausgesperrt Regel 5).</summary>
    public ActionResult CanReach(GarageDevice device)
    {
        if (!AdminPcOn) return ActionResult.Fail("Der Admin-PC ist aus.");
        if (!device.Manageable || AddressOf(device) is null) return ActionResult.Fail("Das Gerät hat keine Adresse. Ungemanagt: blinkt nur.");
        if (Router is not { Working: true }) return ActionResult.Fail("Verbindung abgelehnt. Der Router antwortet nicht. Kabel?");
        if (!device.Working || device.Kind != DeviceKind.Router && !device.Live) return ActionResult.Fail("Verbindung abgelehnt. Kabel? Gerät an?");
        if (device.Kind == DeviceKind.Switch && VlanAt(device.Uplink) != 1)
            return ActionResult.Fail("Zeitüberschreitung. Du hast dich ausgesperrt (falsches VLAN). Klassiker. Reset: Knopf hinten am Gerät 10 s halten.");
        return ActionResult.Success;
    }

    /// <summary>Reset-Knopf hinten (Regel 5): Werkszustand. Der Router vergisst dabei alle Freigaben.</summary>
    internal ActionResult ResetDevice(GarageDevice device)
    {
        if (!device.Manageable) return ActionResult.Fail("Hat keinen Reset-Knopf. Nur Stecker.");
        device.ResetConfig();
        RefreshLinks();
        return new ActionResult(true, "Werkszustand. Standard-Passwort, keine VLANs, keine Freigaben.");
    }

    // ---------- Ports und VLANs (gemanagte Switches) ----------

    internal ActionResult SetPort(GarageDevice device, int port, bool up)
    {
        if (port < 0 || port >= device.Ports) return ActionResult.Fail($"Port {port + 1} gibt es nicht ({device.Ports} Ports).");
        if (up) device.DisabledPorts.Remove(port);
        else device.DisabledPorts.Add(port);
        RefreshLinks();
        return ActionResult.Success;
    }

    internal ActionResult AddVlan(GarageDevice device, int id, string name)
    {
        if (device.Model?.Managed != true) return ActionResult.Fail("VLANs gibt es nur auf gemanagten Switches.");
        if (id is < 2 or > 4094) return ActionResult.Fail("VLAN-Nummer 2–4094 (1 ist das Standard-Netz).");
        if (string.IsNullOrWhiteSpace(name)) return ActionResult.Fail("Das VLAN braucht einen Namen.");
        device.Vlans[id] = name.Trim();
        return ActionResult.Success;
    }

    internal ActionResult RemoveVlan(GarageDevice device, int id)
    {
        if (id == 1) return ActionResult.Fail("VLAN 1 bleibt. Darüber redest du mit dem Gerät.");
        if (!device.Vlans.Remove(id)) return ActionResult.Fail($"VLAN {id} gibt es nicht.");
        foreach (var port in device.PortVlans.Where(p => p.Value == id).Select(p => p.Key).ToList()) device.PortVlans.Remove(port);
        return ActionResult.Success;
    }

    internal ActionResult AssignVlan(GarageDevice device, int port, int id)
    {
        if (device.Model?.Managed != true) return ActionResult.Fail("VLANs gibt es nur auf gemanagten Switches.");
        if (port < 0 || port >= device.Ports) return ActionResult.Fail($"Port {port + 1} gibt es nicht ({device.Ports} Ports).");
        if (!device.Vlans.ContainsKey(id)) return ActionResult.Fail($"VLAN {id} gibt es nicht. Erst anlegen: vlan add {id} <name>.");
        if (id == 1) device.PortVlans.Remove(port);
        else device.PortVlans[port] = id;
        return ActionResult.Success;
    }

    // ---------- Firewall und Portfreigaben (Router, Regel 4) ----------

    internal ActionResult Allow(int port, string serverName)
    {
        if (Router is not { } router) return ActionResult.Fail("Kein Router an der Internet-Dose.");
        if (port is < 1 or > 65535) return ActionResult.Fail("Ports gehen von 1 bis 65535.");
        if (FindServer(serverName) is not { } server) return ActionResult.Fail($"Server {serverName} kenne ich nicht.");
        var rule = new PortForward(port, server.Name);
        router.Denied.Remove(rule);
        if (!router.Forwards.Contains(rule)) router.Forwards.Add(rule);
        return ActionResult.Success;
    }

    internal ActionResult Deny(int port, string serverName)
    {
        if (Router is not { } router) return ActionResult.Fail("Kein Router an der Internet-Dose.");
        var name = FindServer(serverName)?.Name ?? serverName;
        var rule = new PortForward(port, name);
        router.Forwards.Remove(rule);
        router.Denied.Add(rule);
        return ActionResult.Success;
    }

    /// <summary>Freigaben, die einem Kunden noch fehlen (für „Erreichbarkeit prüfen“).</summary>
    public IReadOnlyList<PortForward> MissingForwards(Contract contract) =>
        contract.Server is not { } server || Router is not { } router ? []
        : contract.Product.ServicePorts.Select(p => new PortForward(p, server.Name)).Where(f => !router.Forwards.Contains(f)).ToList();

    /// <summary>Was dem Kunden im Netz fehlt, als Klartext; leer = alles gut.</summary>
    public IReadOnlyList<string> ReachabilityProblems(Contract contract)
    {
        var problems = MissingForwards(contract).Select(f => $"Port {f.Port} → {f.Server} ist am Router nicht freigegeben").ToList();
        if (contract.OwnNetwork && OwnNetworkProblem(contract) is { } vlan) problems.Add(vlan);
        return problems;
    }

    /// <summary>„Erreichbarkeit prüfen“ (Regel 8): fehlende Freigaben mit einem Klick setzen.</summary>
    internal ActionResult FixReachability(Contract contract)
    {
        if (Router is null) return ActionResult.Fail("Kein Router an der Internet-Dose.");
        var missing = MissingForwards(contract);
        foreach (var f in missing) Allow(f.Port, f.Server);
        var rest = ReachabilityProblems(contract);
        return rest.Count == 0
            ? new ActionResult(true, missing.Count == 0 ? "Alles erreichbar." : $"{missing.Count} Freigabe(n) gesetzt. Jetzt erreichbar.")
            : ActionResult.Fail(string.Join("\n", rest) + "\nDas VLAN stellst du am Switch ein.");
    }

    /// <summary>Regel 5: Kunde mit „eigenem Netz“ braucht seine Server in einem VLAN ≠ 1, in dem niemand anderes hängt.</summary>
    private string? OwnNetworkProblem(Contract contract)
    {
        var vlans = contract.Servers.Select(VlanOf).Distinct().ToList();
        if (vlans.Contains(1)) return "Eigenes Netz: Server hängt im Standard-VLAN 1. Port am gemanagten Switch in ein eigenes VLAN legen.";
        var others = _contracts.Where(c => c != contract && c.Status == ContractStatus.Active).SelectMany(c => c.Servers).Except(contract.Servers);
        if (others.Any(s => vlans.Contains(VlanOf(s)))) return "Eigenes Netz: Im VLAN hängen auch Server anderer Kunden.";
        return null;
    }

    /// <summary>Kunde ist von außen erreichbar: Ports frei und (falls verlangt) eigenes VLAN.</summary>
    public bool IsReachable(Contract contract) => Router is { Working: true } && ReachabilityProblems(contract).Count == 0;

    /// <summary>Dienst läuft und ist erreichbar (nach der Schonfrist zählt fehlende Erreichbarkeit als Ausfall, Regel 4).</summary>
    public bool IsOnline(Contract contract) =>
        contract.IsServed && !(contract.MigrationEndsAt > Clock.TotalDays) && contract.UnreachableSeconds < Tuning.ReachabilityGraceGameHours / 24 * Tuning.RealSecondsPerDay;

    private void SimulateReachability(Contract contract, double seconds) =>
        contract.UnreachableSeconds = contract.IsServed && !IsReachable(contract) ? contract.UnreachableSeconds + seconds : 0;

    /// <summary>Funkloch gibt Kundendienste automatisch frei („UPnP, was soll schon passieren“), Knotenpunkt blockiert.</summary>
    private void AutoForward()
    {
        if (Router is not { Model.Maker: "Funkloch", Working: true } router) return;
        foreach (var contract in _contracts.Where(c => c.Status == ContractStatus.Active))
            foreach (var f in MissingForwards(contract))
                if (!router.Denied.Contains(f)) router.Forwards.Add(f);
    }

    /// <summary>Offene Ports ohne Kundendienst dahinter (Wachhund-Warnung „Port 22 ist offen für die ganze Welt“).</summary>
    public IReadOnlyList<PortForward> OpenPortsWithoutService() =>
        Router is not { } router ? []
        : router.Forwards.Where(f => !_contracts.Any(c => c.Status == ContractStatus.Active && c.Server?.Name == f.Server && c.Product.ServicePorts.Contains(f.Port))).ToList();

    /// <summary>Wachhund: Standard-Passwort und offene Ports ohne Dienst (Phase 25).</summary>
    private void CheckAdminAlerts()
    {
        var monitored = _servers.Any(IsMonitored);
        foreach (var d in _devices.Where(d => d.Manageable))
            Raise($"pw:{d.Id}", monitored && UsesDefaultPassword(d) && AddressOf(d) is not null, d.HostName,
                $"{d.HostName} ({d.Name}) hat noch das Standard-Passwort. Bitte ändern (passwd).");
        var open = OpenPortsWithoutService();
        var keys = open.Select(f => $"open:{f.Port}:{f.Server}").ToHashSet();
        _activeAlertKeys.RemoveWhere(k => k.StartsWith("open:", StringComparison.Ordinal) && !keys.Contains(k)); // Freigabe weg: später wieder melden
        foreach (var f in open)
            Raise($"open:{f.Port}:{f.Server}", monitored, Router!.HostName,
                $"Port {f.Port} ist offen für die ganze Welt ({f.Server}), aber da läuft kein Kundendienst.");
    }
}
