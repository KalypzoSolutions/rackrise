using System.Text.RegularExpressions;
using RackRise.Sim.Customers;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>UX-Update: Server umbenennen, Bereitstellen vorab prüfen, besten Server finden, fehlende Dienste.</summary>
public sealed partial class Game
{
    private static readonly Regex HostNamePattern = new("^[a-z0-9][a-z0-9-]{1,14}$");

    /// <summary>Server umbenennen (hostnamectl set-hostname). Freigaben, Alarme und Tipps ziehen mit.</summary>
    internal ActionResult RenameServer(Server server, string name)
    {
        name = name.Trim().ToLowerInvariant();
        if (!HostNamePattern.IsMatch(name)) return ActionResult.Fail("Name: 2–15 Zeichen, nur a–z, 0–9 und Bindestrich, nicht mit Bindestrich anfangen.");
        if (name == server.Name) return ActionResult.Success;
        if (FindServer(name) is not null || FindDevice(name) is not null) return ActionResult.Fail($"{name} gibt es schon.");
        var old = server.Name;
        server.Name = name;
        foreach (var d in _devices)
        {
            for (var i = 0; i < d.Forwards.Count; i++)
                if (d.Forwards[i].Server == old) d.Forwards[i] = d.Forwards[i] with { Server = name };
            foreach (var f in d.Denied.Where(f => f.Server == old).ToList())
            {
                d.Denied.Remove(f);
                d.Denied.Add(f with { Server = name });
            }
        }
        Rekey(_activeAlertKeys, old, name);
        Rekey(_sentTips, old, name);
        return new ActionResult(true, $"{old} heißt jetzt {name}.");
    }

    /// <summary>Schlüssel wie „down:kiste1“ oder „disk:kiste1:0“ auf den neuen Namen umschreiben.</summary>
    private static void Rekey(HashSet<string> keys, string old, string name)
    {
        foreach (var key in keys.ToList())
        {
            var parts = key.Split(':');
            if (!parts.Contains(old)) continue;
            keys.Remove(key);
            keys.Add(string.Join(':', parts.Select(p => p == old ? name : p)));
        }
    }

    /// <summary>„Anschließen“ (Kreismenü): fehlendes Strom- und Netzkabel an den ersten freien Platz, ohne verlegte Route.</summary>
    internal ActionResult PlugIn(Server server)
    {
        if (server.PowerPlugged && server.NetworkPlugged) return ActionResult.Fail("Strom und Netz stecken schon.");
        if (!server.PowerPlugged && ConnectPower(server) is { Ok: false } power) return power;
        if (!server.NetworkPlugged && ConnectNetwork(server) is { Ok: false } net) return net;
        return ActionResult.Success;
    }

    /// <summary>Würde <see cref="Provision(Contract, Server)"/> klappen? Gleiche Gründe, ändert nichts.</summary>
    public ActionResult CanProvision(Contract contract, Server server)
    {
        if (contract.Product.ServerCount > 1)
            return ActionResult.Fail($"Ein Cluster braucht {contract.Product.ServerCount} Server auf einmal.");
        if (contract.Status != ContractStatus.WaitingForProvisioning)
            return ActionResult.Fail("Dieser Auftrag wartet nicht auf Bereitstellung.");
        return CheckServerFor(contract, server);
    }

    /// <summary>Kann der Server diesen Kunden aufnehmen (Bereitstellen und Umziehen)? Der Kunde selbst zählt dabei nicht mit.</summary>
    private ActionResult CheckServerFor(Contract contract, Server server)
    {
        if (!server.IsPoweredOn) return ActionResult.Fail($"{server.Name} ist aus.");
        if (!server.OsInstalled) return ActionResult.Fail($"Auf {server.Name} ist noch kein System installiert (install-os).");
        if (contract.Product.Dedicated && ContractsOn(server).Any())
            return ActionResult.Fail($"Ein dedizierter Kunde braucht {server.Name} für sich allein. Dort laufen schon andere Kunden.");
        if (ContractsOn(server).Any(c => c.Product.Dedicated))
            return ActionResult.Fail($"{server.Name} ist an einen dedizierten Kunden vermietet.");
        var missing = MissingServices(contract.Product, server);
        if (missing.Count > 0) return ActionResult.Fail($"Es fehlen laufende Dienste: {string.Join(", ", missing)}.");
        if (FreeRamGb(server) < contract.Product.RamGb)
            return ActionResult.Fail($"Zu wenig freier RAM auf {server.Name} ({FreeRamGb(server)} GB frei, {contract.Product.RamGb} GB nötig).");
        if (FreeStorageGb(server) < contract.Product.StorageGb)
            return ActionResult.Fail($"Zu wenig freier Speicher auf {server.Name} ({FreeStorageGb(server)} GB frei, {contract.Product.StorageGb} GB nötig).");
        return ActionResult.Success;
    }

    /// <summary>„Einrichten“ in der Serverliste: Wachhund-Exporter und alle Dienste der Kunden darauf, die noch nicht installiert sind.</summary>
    public IReadOnlyList<string> SetupPackages(Server server) =>
        new[] { Tuning.MonitoringPackage }.Concat(ContractsOn(server).SelectMany(c => c.Product.RequiredServices))
            .Distinct().Where(p => !server.IsServiceInstalled(p)).ToList();

    /// <summary>Dienste, die für das Produkt auf dem Server noch nicht laufen.</summary>
    public IReadOnlyList<string> MissingServices(Product product, Server server) =>
        product.RequiredServices.Where(s => !server.IsServiceRunning(s)).ToList();

    /// <summary>
    /// Passt alles außer den Diensten? Dann reicht „Dienste installieren“, um den Kunden unterzubringen.
    /// </summary>
    public bool FitsExceptServices(Contract contract, Server server) =>
        server.IsUp && contract.Product.ServerCount <= 1 &&
        !(contract.Product.Dedicated && ContractsOn(server).Any()) && !ContractsOn(server).Any(c => c.Product.Dedicated) &&
        FreeRamGb(server) >= contract.Product.RamGb && FreeStorageGb(server) >= contract.Product.StorageGb;

    /// <summary>Bester Server für einen Einzel-Auftrag: passt sofort, dann am meisten freier RAM, dann freie Kerne. Null = keiner passt.</summary>
    public Server? BestServerFor(Contract contract) =>
        _servers.Where(s => CanProvision(contract, s).Ok)
            .OrderByDescending(s => FreeRamGb(s))
            .ThenByDescending(s => s.Cores - AllocatedCores(s))
            .ThenBy(s => s.Name, StringComparer.Ordinal)
            .FirstOrDefault();

    /// <summary>Für eine Anfrage: Welche Server könnten sie aufnehmen (Platz und Art), Dienste ggf. nachinstalliert?</summary>
    public IReadOnlyList<Server> ServersWithRoomFor(Product product) =>
        _servers.Where(s => s.IsComplete && (product.Dedicated
                ? !ContractsOn(s).Any()
                : !ContractsOn(s).Any(c => c.Product.Dedicated) && FreeRamGb(s) >= product.RamGb && FreeStorageGb(s) >= product.StorageGb))
            .ToList();
}
