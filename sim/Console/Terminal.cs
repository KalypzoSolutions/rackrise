using System.Globalization;
using System.Text;
using RackRise.Sim.Servers;
using RackRise.Sim.Customers;

namespace RackRise.Sim.Console;

/// <summary>
/// Simulierte Shell am Admin-PC (docs/features/terminal/design.md). Kein echtes Linux:
/// jeder Befehl ist einzeln programmiert. Ausgaben auf Englisch, Hilfe-Texte auf Deutsch.
/// </summary>
public sealed partial class Terminal(Game game)
{
    /// <summary>Pakete, die <c>apt install</c> kennt.</summary>
    public static readonly IReadOnlyList<string> KnownPackages = ["nginx", "mariadb", "docker", "minecraft-server", "node-exporter"];

    private static readonly (string Usage, string Help)[] Commands =
    [
        ("help", "Zeigt diese Liste."),
        ("man <befehl>", "Kurzerklärung zu einem Befehl."),
        ("ssh <server>", "Mit einem Server verbinden."),
        ("ssh admin@<ip>", "Auf die Konsole von Router oder gemanagtem Switch (Zugang steht auf dem Typenschild)."),
        ("exit", "Verbindung zum Server trennen."),
        ("install-os [--raid1]", "System auf dem Server installieren. --raid1 spiegelt die Platten (halber Platz, eine darf ausfallen)."),
        ("wipe", "Alte Daten vom Vorbesitzer löschen (gebrauchter Server, dauert ein paar Minuten)."),
        ("apt install <paket> [...]", "Dienste installieren und starten (auch mehrere auf einmal): " + string.Join(", ", KnownPackages) + "."),
        ("hostnamectl set-hostname <name>", "Server umbenennen."),
        ("contracts", "Alle Aufträge: Einnahmen, SLA, Restlaufzeit."),
        ("migrate <kunde> <server>", "Kunden auf einen anderen Server umziehen (Dienst ist so lange weg)."),
        ("cancel <kunde>", "Auftrag sofort kündigen (Ruf −" + Tuning.ReputationLossPlayerCancel + "). Zum Laufzeitende: in der App „Aufträge“."),
        ("systemctl <status|start|stop|restart> <dienst>", "Dienste steuern."),
        ("top", "Auslastung und Kunden auf diesem Server."),
        ("ls [pfad]", "Dateien und Ordner anzeigen."),
        ("cd [pfad]", "Ordner wechseln. Ohne Pfad: zurück nach Hause."),
        ("cat <datei>", "Datei anzeigen, z. B. Logs in /var/log."),
        ("df -h", "Belegter und freier Plattenplatz."),
        ("free -h", "Belegter und freier Arbeitsspeicher."),
        ("lsblk", "Eingebaute Platten."),
        ("mdadm --detail /dev/md0", "Zustand des RAID 1. Mit --add /dev/sdX kommt eine neue Platte dazu (Rebuild " + Tuning.RaidRebuildSeconds + " s)."),
        ("smartctl -a /dev/sdX", "Zustand einer Platte. Unter " + Tuning.SmartWarnPercent + " % bald tauschen!"),
        ("ip a", "Netzwerk-Adressen."),
        ("ping <ziel>", "Ist ein Server oder das Internet erreichbar?"),
        ("journalctl [-u <dienst>]", "Systemprotokoll oder Meldungen eines Dienstes."),
        ("reboot", "Server neu starten (" + Tuning.RebootSeconds + " s nicht erreichbar)."),
        ("shutdown", "Server ausschalten. Anschalten geht dann nur noch in der Garage."),
        ("uptime", "Wie lange der Server schon ohne Neustart läuft."),
        ("switch status <name>", "Ports eines gemanagten Switches: was steckt, Link, Verkehr. Ohne Name: alle Router und Switches."),
    ];

    private static readonly CultureInfo En = CultureInfo.InvariantCulture;

    /// <summary>Server, mit dem man gerade per ssh verbunden ist; null = Admin-PC.</summary>
    public Server? Session { get; private set; }

    public string Prompt => _pendingLogin is not null ? "Password:" : DeviceSession is { } d ? DevicePrompt(d)
        : Session is null ? $"admin@garage:{ShortCwd}$" : $"root@{Session.Name}:{ShortCwd}#";

    /// <summary>Alle Ein- und Ausgaben, für die Anzeige im Spiel.</summary>
    public List<string> Log { get; } = [];

    /// <summary>Befehl eintippen. Gibt die Ausgabe zurück (kann leer sein).</summary>
    internal string Execute(string input) => Run(Session, input, durationFactor: 1, logPrompt: Prompt);

    /// <summary>
    /// Klick-Weg (D-002): führt den Befehl auf <paramref name="server"/> aus, ohne die Sitzung zu wechseln,
    /// tippt ihn sichtbar ins Log und braucht länger (<see cref="Tuning.ClickPathFactor"/>).
    /// </summary>
    internal string ExecuteViaClick(Server server, string command) =>
        Run(server, command, Tuning.ClickPathFactor, logPrompt: $"root@{server.Name}:~# [Klick]");

    private string Run(Server? target, string input, double durationFactor, string logPrompt)
    {
        var output = new StringBuilder();

        // Server ist inzwischen aus? Dann ist die Verbindung weg.
        if (Session is { IsPoweredOn: false } or { IsBooting: true })
        {
            output.AppendLine($"Connection to {Session.Name} closed.");
            if (ReferenceEquals(target, Session)) target = null;
            CloseSession();
        }

        var line = input.Trim();
        if (_pendingLogin is not null && ReferenceEquals(target, Session))
        {
            Log.Add($"{logPrompt} {new string('*', line.Length)}"); // Passwort nicht ins Log
            var login = Login(line);
            Log.Add(login);
            return login;
        }
        Log.Add($"{logPrompt} {line}");
        var args = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        if (DeviceSession is { } device && ReferenceEquals(target, Session))
        {
            if (args.Count > 0) output.Append(DeviceCommand(device, args));
        }
        else if (VimTrapped) output.Append(Vim(line));
        else if (Fun(target, line, args) is { } fun) output.Append(fun);
        else
        {
            if (args.Count > 0 && args[0] == "sudo") args.RemoveAt(0); // Wir sind eh root.
            if (args.Count > 0)
                output.Append(Dispatch(target, args, durationFactor));
        }

        var result = output.ToString().TrimEnd();
        if (result.Length > 0) Log.Add(result);
        return result;
    }

    private string Dispatch(Server? target, List<string> args, double factor) => args[0] switch
    {
        "help" => Help(),
        "man" => Man(args),
        "ssh" => Ssh(args),
        "exit" or "logout" => Exit(),
        "install-os" => RequireSession(target, s => InstallOs(s, args, factor)),
        "wipe" => RequireSession(target, s => Wipe(s, factor)),
        "apt" or "apt-get" => RequireSession(target, s => Apt(s, args, factor)),
        "systemctl" => RequireSession(target, s => Systemctl(s, args)),
        "top" or "htop" => RequireSession(target, Top),
        "ls" => Ls(target, args),
        "cd" => Cd(target, args),
        "cat" => Cat(target, args),
        "df" => RequireSession(target, Df),
        "free" => RequireSession(target, Free),
        "lsblk" => RequireSession(target, Lsblk),
        "smartctl" => RequireSession(target, s => Smartctl(s, args)),
        "mdadm" => RequireSession(target, s => Mdadm(s, args, factor)),
        "ip" => Ip(target, args),
        "ping" => Ping(args),
        "journalctl" => RequireSession(target, s => Journalctl(s, args)),
        "reboot" => RequireSession(target, Reboot),
        "shutdown" or "poweroff" => RequireSession(target, Shutdown),
        "uptime" => Uptime(target),
        "hostnamectl" => RequireSession(target, s => Hostnamectl(s, args)),
        "switch" => SwitchStatus(args),
        "contracts" => Contracts(),
        "migrate" => Migrate(args),
        "cancel" => CancelContract(args),
        _ => $"{args[0]}: command not found\nTipp: 'help' zeigt alle Befehle.",
    };

    private static string Help()
    {
        var sb = new StringBuilder("Befehle:\n");
        foreach (var (usage, help) in Commands) sb.AppendLine($"  {usage,-48} {help}");
        return sb.ToString();
    }

    private static string Man(List<string> args)
    {
        if (args.Count < 2) return "What manual page do you want?\nTipp: man <befehl>, z. B. man ssh";
        var entry = Commands.FirstOrDefault(c => c.Usage.Split(' ')[0] == args[1]);
        return entry.Usage is null ? $"No manual entry for {args[1]}" : $"{entry.Usage}\n  {entry.Help}";
    }

    private string Ssh(List<string> args)
    {
        if (args.Count < 2)
        {
            var names = game.Servers.Count == 0 ? "(noch keine)" : string.Join(", ", game.Servers.Select(s => s.Name));
            return $"usage: ssh <server>\nDeine Server: {names}";
        }

        var server = game.FindServer(args[1].Split('@')[^1]) ?? game.Servers.FirstOrDefault(s => game.AddressOf(s) == args[1].Split('@')[^1]);
        if (server is null) return SshDevice(args[1]) ?? $"ssh: Could not resolve hostname {args[1]}: Name or service not known";
        if (!server.IsPoweredOn) return $"ssh: connect to host {server.Name} port 22: Connection timed out\nTipp: Ist der Server an?";
        if (!server.NetworkConnected) return $"ssh: connect to host {server.Name} port 22: No route to host\nTipp: Steckt hinten das Netzwerkkabel?";

        if (server.IsBooting) return $"ssh: connect to host {server.Name} port 22: Connection refused\nTipp: Der Server startet gerade neu.";

        Session = server;
        Cwd = HomeOf(server);
        return server.OsInstalled
            ? $"Welcome to {server.Name}!"
            : $"Welcome to {server.Name} (Rettungssystem).\nHier läuft noch kein richtiges System. Tipp: install-os";
    }

    private string Exit()
    {
        if (Session is null) return "Du bist am Admin-PC. Hier gibt es nichts zu verlassen. Außer vielleicht die Garage.";
        var name = Session.Name;
        CloseSession();
        return $"Connection to {name} closed.";
    }

    private static string RequireSession(Server? target, Func<Server, string> action) =>
        target is null ? "Du bist nicht mit einem Server verbunden. Erst: ssh <server>" : action(target);

    private string Contracts()
    {
        var rows = game.Contracts.Where(c => c.Status is ContractStatus.Active or ContractStatus.WaitingForProvisioning).ToList();
        if (rows.Count == 0) return "No contracts. Check your mailbox.";
        var sb = new StringBuilder($"{"CUSTOMER",-28} {"PRODUCT",-14} {"SERVER",-10} {"EUR/DAY",8} {"SLA",12} {"LEFT",8}\n");
        foreach (var c in rows)
        {
            var sla = game.WeekAvailabilityPercent(c) is { } a ? $"{a:0.0}/{c.Product.SlaPercent}%" : "-";
            var left = c.TermEndDay is { } end ? $"{Math.Max(0, end - game.Clock.TotalDays):0.0}d" : "waiting";
            var server = c.MigrationEndsAt > game.Clock.TotalDays ? "migrating" : c.Server?.Name ?? "-";
            sb.Append($"{Cut(c.CustomerName, 28),-28} {Cut(c.Product.Name, 14),-14} {server,-10} {(c.WeeklyPriceEuro / Tuning.DaysPerWeek).ToString("0.00", En),8} {sla,12} {left,8}");
            if (c.NoRenewal) sb.Append("  (ends)");
            sb.Append('\n');
        }
        sb.Append($"Today so far: {game.EarnedToday.ToString("0.00", En)} EUR, power {game.ElectricityToday.ToString("0.00", En)} EUR.");
        return sb.ToString();
    }

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";

    private string Migrate(List<string> args)
    {
        if (args.Count < 3) return "usage: migrate <customer> <server>";
        if (game.FindContract(string.Join(' ', args[1..^1])) is not { } contract) return $"migrate: no such customer: {string.Join(' ', args[1..^1])}";
        if (game.FindServer(args[^1]) is not { } target) return $"migrate: no such server: {args[^1]}";
        var r = game.Migrate(contract, target);
        return r.Ok ? $"Migrating {contract.CustomerName} to {target.Name} ... ETA {Sim.Game.MigrationMinutes(contract).ToString("0", En)} min" : $"migrate: {r.Reason}";
    }

    private string CancelContract(List<string> args)
    {
        if (args.Count < 2) return "usage: cancel <customer>";
        if (game.FindContract(string.Join(' ', args[1..])) is not { } contract) return $"cancel: no such customer: {string.Join(' ', args[1..])}";
        var r = game.CancelContract(contract);
        return r.Ok ? $"Contract with {contract.CustomerName} cancelled. Reputation -{Tuning.ReputationLossPlayerCancel}." : $"cancel: {r.Reason}";
    }

    private string Hostnamectl(Server server, List<string> args)
    {
        if (args.Count < 2) return $"   Static hostname: {server.Name}\n  Operating System: Garagix Linux 1.0 (Schraubenzieher)";
        if (args.Count < 3 || args[1] != "set-hostname") return "usage: hostnamectl [set-hostname <name>]";
        var result = game.RenameServer(server, args[2]);
        return result.Ok ? "" : $"Could not set hostname: {result.Reason}";
    }

    private string Wipe(Server server, double factor)
    {
        if (server.OldData is null) return "wipe: nothing to wipe. Die Platten sind schon sauber.";
        var seconds = Tuning.WipeGameMinutes / (24 * 60) * Tuning.RealSecondsPerDay * factor;
        var started = game.StartJob(server, JobKind.Wipe, null, seconds);
        if (!started.Ok) return LockMessage(started);
        return $"Wiping old data on {server.Name} ... ca. {seconds.ToString("0", En)} s";
    }

    private string InstallOs(Server server, List<string> args, double factor)
    {
        if (server.OsInstalled) return "Das System ist schon installiert.";
        var mirror = args.Contains("--raid1");
        var connected = server.Drives.Count(server.IsDriveConnected);
        if (connected == 0) return "Installer: no disks found.\nTipp: Stecken SATA-Daten- und -Stromkabel an der Platte?";
        if (mirror && connected < 2) return "RAID 1 braucht mindestens 2 Platten." + (connected < server.Drives.Count ? " Eine ist nicht angeschlossen (lsblk)." : "");
        if (server.Drives.Any(d => d.IsBroken)) return "Installer: I/O error on disk. Eine Platte ist kaputt. Erst tauschen.";

        var seconds = Tuning.InstallOsSeconds * factor;
        var started = game.StartJob(server, JobKind.InstallOs, mirror ? "raid1" : "single", seconds);
        if (!started.Ok) return LockMessage(started);

        return $"Installing system on {server.Name} ({(mirror ? "RAID 1" : "single disks")}) ... ca. {seconds.ToString("0", En)} s";
    }

    private string Apt(Server server, List<string> args, double factor)
    {
        if (args.Count < 3 || args[1] != "install") return "usage: apt install <paket> [<paket> ...]";
        if (!server.OsInstalled) return "apt: command not found\nTipp: Erst das System installieren (install-os).";

        // Mehrere Pakete in einem Rutsch (UX-Update): ein Job, Dauer = Summe.
        var packages = args.Skip(2).Where(a => !a.StartsWith('-')).Distinct().ToList();
        if (packages.FirstOrDefault(p => !KnownPackages.Contains(p)) is { } unknown) return $"E: Unable to locate package {unknown}";
        var todo = packages.Where(p => !server.IsServiceInstalled(p)).ToList();
        if (todo.Count == 0) return string.Join("\n", packages.Select(p => $"{p} is already the newest version."));

        var seconds = Tuning.AptInstallSeconds * todo.Count * factor;
        var started = game.StartJob(server, JobKind.InstallPackage, string.Join(' ', todo), seconds);
        if (!started.Ok) return LockMessage(started);
        return $"Setting up {string.Join(", ", todo)} ... ca. {seconds.ToString("0", En)} s";
    }

    private static string LockMessage(ActionResult result) =>
        result.Reason!.StartsWith("Der Server ist beschäftigt", StringComparison.Ordinal)
            ? $"E: Could not get lock /var/lib/dpkg/lock-frontend\n{result.Reason}"
            : result.Reason!;

    private static string Systemctl(Server server, List<string> args)
    {
        if (args.Count < 3) return "usage: systemctl <status|start|stop|restart> <dienst>";
        var (verb, service) = (args[1], args[2].Replace(".service", "", StringComparison.Ordinal));
        if (!server.IsServiceInstalled(service)) return $"Unit {service}.service could not be found.";

        switch (verb)
        {
            case "status":
                return server.IsServiceRunning(service)
                    ? $"● {service}.service\n     Active: active (running)"
                    : $"○ {service}.service\n     Active: inactive (dead)";
            case "start":
                server.StartService(service);
                return "";
            case "stop":
                server.StopService(service);
                return "";
            case "restart":
                server.StopService(service);
                server.StartService(service);
                return "";
            default:
                return $"Unknown command verb '{verb}'.";
        }
    }

    private string Top(Server server)
    {
        var allocated = game.AllocatedCores(server);
        var load = game.CpuLoadPercent(server);
        var sb = new StringBuilder();
        sb.AppendLine($"{server.Name}: {server.Cores} cores, {server.RamGb} GB RAM, {server.StorageGb} GB disk, {server.LoadWatts} W");
        sb.AppendLine($"Room: {game.RoomCelsius.ToString("0.0", En)} °C   CPU: {game.CpuCelsius(server).ToString("0", En)} °C" +
                      (game.Throttling ? "   THROTTLED (hot garage)" : "") + (server.MissingPaste ? "   (no thermal paste?)" : ""));
        sb.AppendLine($"CPU load: {load.ToString("0", En)} %   ({allocated.ToString("0.#", En)}/{server.Cores} cores allocated)");
        if (load > Tuning.OverloadThresholdPercent)
            sb.AppendLine($"WARNING: overloaded! Customers only get {(game.AvailabilityFactor(server) * 100).ToString("0", En)} % of their uptime.");
        sb.AppendLine($"RAM: {server.RamGb - game.FreeRamGb(server)}/{server.RamGb} GB   Disk: {server.StorageGb - game.FreeStorageGb(server)}/{server.StorageGb} GB");
        if (server.Job is { } job) sb.AppendLine($"Job: {job.Description} ({(job.Progress * 100).ToString("0", En)} %)");
        var contracts = game.ContractsOn(server).ToList();
        sb.AppendLine(contracts.Count == 0 ? "Keine Kunden auf diesem Server." : "Kunden:");
        foreach (var c in contracts) sb.AppendLine($"  {c.CustomerName,-30} {c.Product.Name}");
        return sb.ToString();
    }
}
