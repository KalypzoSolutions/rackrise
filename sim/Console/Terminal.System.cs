using System.Text;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Console;

/// <summary>System-Befehle: Platten, Speicher, Netz, Logs, Neustart.</summary>
public sealed partial class Terminal
{
    private static string DriveDevice(int index) => $"/dev/sd{(char)('a' + index)}";

    private string Df(Server server)
    {
        if (!server.OsInstalled) return "df: no file systems processed";
        var used = server.StorageGb - game.FreeStorageGb(server);
        var pct = server.StorageGb == 0 ? 0 : used * 100 / server.StorageGb;
        var device = server.StorageMode == StorageMode.Mirror ? "/dev/md0" : "/dev/sda1";
        return $"Filesystem      Size   Used  Avail  Use%  Mounted on\n" +
               $"{device,-14} {server.StorageGb,4}G {used,5}G {server.StorageGb - used,5}G {pct,4}%  /";
    }

    private string Free(Server server)
    {
        var used = server.RamGb - game.FreeRamGb(server);
        return $"        total    used    free\nMem:  {server.RamGb,5}Gi {used,5}Gi {server.RamGb - used,5}Gi";
    }

    private static string Lsblk(Server server)
    {
        var sb = new StringBuilder("NAME   SIZE  TYPE\n");
        for (var i = 0; i < server.Drives.Count; i++)
            if (server.IsDriveConnected(server.Drives[i]))
                sb.AppendLine($"{DriveDevice(i)[5..],-5} {server.Drives[i].SizeGb,4}G  disk{DriveMark(server, i)}");
        if (server.OsInstalled && server.StorageMode == StorageMode.Mirror)
            sb.AppendLine($"md0   {server.StorageGb,4}G  raid1{(server.IsDegraded ? "  [degraded]" : "")}");
        return sb.ToString();
    }

    private static string DriveMark(Server server, int index)
    {
        var drive = server.Drives[index];
        if (drive.IsBroken) return "  [FAILED]";
        if (server.OsInstalled && server.StorageMode == StorageMode.Mirror && !server.IsDriveSynced(drive))
            return IsRebuilding(server, index) ? "  [rebuilding]" : "  [not in raid]";
        return "";
    }

    private static bool IsRebuilding(Server server, int index) =>
        server.Job is { Kind: JobKind.RaidRebuild } job && job.Argument == index.ToString(En);

    private string Mdadm(Server server, List<string> args, double factor)
    {
        const string usage = "usage: mdadm --detail /dev/md0 | mdadm --add /dev/md0 /dev/sdX";
        if (!server.OsInstalled || server.StorageMode != StorageMode.Mirror)
            return "mdadm: /dev/md0 does not appear to be an md device\nTipp: RAID 1 gibt es nur mit install-os --raid1.";

        if (args.Contains("--add"))
        {
            var device = args.Skip(1).LastOrDefault(a => a.StartsWith("/dev/sd", StringComparison.Ordinal));
            if (device is null) return usage;
            var index = Enumerable.Range(0, server.Drives.Count).Cast<int?>().FirstOrDefault(i => DriveDevice(i!.Value) == device);
            if (index is null) return $"mdadm: cannot find {device}: No such file or directory";
            var started = game.StartRebuild(server, server.Drives[index.Value], factor);
            if (!started.Ok) return $"mdadm: Cannot add {device}\n{LockMessage(started)}";
            return $"mdadm: added {device}\nRebuild läuft ... ca. {(Tuning.RaidRebuildSeconds * factor).ToString("0", En)} s";
        }

        if (!args.Contains("--detail")) return usage;
        var sb = new StringBuilder();
        sb.AppendLine("/dev/md0:");
        sb.AppendLine("     Raid Level : raid1");
        sb.AppendLine($"     Array Size : {server.StorageGb} GB");
        var state = server.IsDegraded ? "clean, degraded" : "clean";
        if (server.Job is { Kind: JobKind.RaidRebuild } job)
            state += $", recovering ({(job.Progress * 100).ToString("0", En)} %)";
        sb.AppendLine($"          State : {state}");
        sb.AppendLine($" Active Devices : {server.HealthyDataDrives.Count()}");
        sb.AppendLine();
        sb.AppendLine("    Number   State           Device");
        for (var i = 0; i < server.Drives.Count; i++)
        {
            var drive = server.Drives[i];
            var driveState = drive.IsBroken ? "faulty"
                : server.IsDriveSynced(drive) ? "active sync"
                : IsRebuilding(server, i) ? "spare rebuilding"
                : "removed";
            sb.AppendLine($"    {i,6}   {driveState,-15} {DriveDevice(i)}");
        }
        if (server.IsDegraded && server.Job is not { Kind: JobKind.RaidRebuild })
            sb.AppendLine("Tipp: Kaputte Platte tauschen, dann mdadm --add /dev/md0 /dev/sdX");
        return sb.ToString();
    }

    private static string Smartctl(Server server, List<string> args)
    {
        var device = args.FirstOrDefault(a => a.StartsWith("/dev/", StringComparison.Ordinal));
        if (device is null) return "usage: smartctl -a /dev/sdX\nTipp: lsblk zeigt die Platten.";
        var index = Enumerable.Range(0, server.Drives.Count).Cast<int?>().FirstOrDefault(i => DriveDevice(i!.Value) == device);
        if (index is null || !server.IsDriveConnected(server.Drives[index.Value])) return $"Smartctl open device: {device} failed: No such device";

        var drive = server.Drives[index.Value];
        if (drive.IsBroken)
            return $"Device Model:  {drive.Name}\nHealth:        0 %\nSMART overall-health self-assessment test result: FAILED!\n" +
                   "Die Platte ist tot. Sie klickt nur noch traurig vor sich hin. Tauschen!";
        var result = drive.ConditionPercent <= Tuning.SmartFailPercent ? "FAILED!" : "PASSED";
        var sb = new StringBuilder();
        sb.AppendLine($"Device Model:  {drive.Name}");
        sb.AppendLine($"User Capacity: {drive.SizeGb} GB");
        sb.AppendLine($"Health:        {drive.ConditionPercent} %");
        sb.AppendLine($"SMART overall-health self-assessment test result: {result}");
        if (drive.ConditionPercent <= Tuning.SmartFailPercent)
            sb.AppendLine("ACHTUNG: Diese Platte stirbt gleich. Sofort tauschen!");
        else if (drive.ConditionPercent <= Tuning.SmartWarnPercent)
            sb.AppendLine("WARNUNG: Die Platte zeigt Verschleiß. Ersatz bereitlegen!");
        return sb.ToString();
    }

    private string Ip(Server? target, List<string> args)
    {
        if (args.Count < 2 || args[1] is not ("a" or "addr")) return "usage: ip a";
        var (address, gbit) = target is null ? (Game.AdminPcAddress, 1) : (game.AddressOf(target), target.NetworkGbit);
        return "1: lo: <LOOPBACK,UP>\n    inet 127.0.0.1/8\n" +
               $"2: eth0: <BROADCAST,UP> speed {gbit} Gbit/s\n    inet {address}/24";
    }

    private string Ping(List<string> args)
    {
        if (args.Count < 2) return "usage: ping <ziel>";
        var host = args[1];

        if (host is "localhost" or "127.0.0.1") return PingReply(host, "127.0.0.1", "0.05");
        if (host is "garage" or "admin" || host == Game.AdminPcAddress) return PingReply(host, Game.AdminPcAddress, "0.3");

        var server = game.FindServer(host) ?? game.Servers.FirstOrDefault(s => game.AddressOf(s) == host);
        if (server is not null)
        {
            var address = game.AddressOf(server);
            return server.IsPoweredOn && !server.IsBooting
                ? PingReply(host, address, "0.4")
                : $"PING {host} ({address})\n" +
                  string.Concat(Enumerable.Range(0, 4).Select(i => $"From {Game.AdminPcAddress} icmp_seq={i} Destination Host Unreachable\n")) +
                  "4 packets transmitted, 0 received, 100% packet loss";
        }

        // Alles mit Punkt, das nicht im Garagen-Netz liegt, ist "das Internet".
        if (host.Contains('.') && !host.StartsWith("192.168.", StringComparison.Ordinal))
            return PingReply(host, host.Any(char.IsLetter) ? "203.0.113.7" : host, "14");

        return $"ping: {host}: Name or service not known";
    }

    private static string PingReply(string host, string address, string ms) =>
        $"PING {host} ({address})\n" +
        string.Concat(Enumerable.Range(0, 4).Select(i => $"64 bytes from {address}: icmp_seq={i} time={ms} ms\n")) +
        "4 packets transmitted, 4 received, 0% packet loss";

    private string Journalctl(Server server, List<string> args)
    {
        if (!server.OsInstalled) return "-- No entries --";
        var unitIndex = args.IndexOf("-u");
        if (unitIndex < 0) return SystemLog(server);
        if (unitIndex + 1 >= args.Count) return "usage: journalctl -u <dienst>";

        var service = args[unitIndex + 1].Replace(".service", "", StringComparison.Ordinal);
        return server.IsServiceInstalled(service) ? ServiceLog(server, service) : "-- No entries --";
    }

    private string SystemLog(Server server)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{server.Name} kernel: Garagix Linux bootet. Lüfter auf Turbo.");
        sb.AppendLine($"{server.Name} kernel: {server.Cores} CPU-Kerne, {server.RamGb} GB RAM gefunden.");
        if (server.StorageMode == StorageMode.Mirror) sb.AppendLine($"{server.Name} mdadm: RAID 1 aktiv.");
        for (var i = 0; i < server.Drives.Count; i++)
            if (server.Drives[i].IsBroken) sb.AppendLine($"{server.Name} kernel: I/O error, dev {DriveDevice(i)[5..]}, sector 0x0BADC0DE");
        if (server.RamModules.Any(r => r.IsBroken)) sb.AppendLine($"{server.Name} kernel: Machine check: memory error. Unerwarteter Neustart.");
        if (server.IsDegraded) sb.AppendLine($"{server.Name} mdadm: RAID 1 degraded! Nur noch eine Platte trägt die Daten.");
        if (!server.CpusCooled) sb.AppendLine($"{server.Name} kernel: CPU temperature above threshold, cpu clock throttled. Lüfter? Welcher Lüfter?");
        for (var i = 0; i < server.Drives.Count; i++)
            if (!server.IsDriveConnected(server.Drives[i])) sb.AppendLine($"{server.Name} kernel: ata{i + 1}: link down. (Kabel?)");
        foreach (var service in server.InstalledServices.Order())
            sb.AppendLine(server.IsServiceRunning(service)
                ? $"{server.Name} systemd: Started {service}.service."
                : $"{server.Name} systemd: Stopped {service}.service.");
        if (DnsJoke(server) is { } joke) sb.AppendLine($"{server.Name} resolved: {joke}");
        return sb.ToString();
    }

    private static string ServiceLog(Server server, string service) =>
        server.IsServiceRunning(service)
            ? $"{server.Name} systemd: Starting {service}.service...\n{server.Name} systemd: Started {service}.service."
            : $"{server.Name} systemd: Started {service}.service.\n{server.Name} systemd: Stopped {service}.service.";

    private string Reboot(Server server)
    {
        server.Reboot();
        if (ReferenceEquals(server, Session)) CloseSession();
        return $"Broadcast message from root@{server.Name}: The system will reboot now!\n" +
               $"Connection to {server.Name} closed by remote host.";
    }

    private string Shutdown(Server server)
    {
        server.PowerOff();
        if (ReferenceEquals(server, Session)) CloseSession();
        return $"Broadcast message from root@{server.Name}: The system will power off now!\n" +
               $"Connection to {server.Name} closed by remote host.\n" +
               "Tipp: Anschalten geht jetzt nur noch in der Garage. Hoffentlich findest du den Knopf.";
    }
}
