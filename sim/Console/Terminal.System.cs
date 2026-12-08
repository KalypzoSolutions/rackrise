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
            sb.AppendLine($"{DriveDevice(i)[5..],-5} {server.Drives[i].SizeGb,4}G  disk");
        if (server.OsInstalled && server.StorageMode == StorageMode.Mirror)
            sb.AppendLine($"md0   {server.StorageGb,4}G  raid1");
        return sb.ToString();
    }

    private static string Smartctl(Server server, List<string> args)
    {
        var device = args.FirstOrDefault(a => a.StartsWith("/dev/", StringComparison.Ordinal));
        if (device is null) return "usage: smartctl -a /dev/sdX\nTipp: lsblk zeigt die Platten.";
        var index = Enumerable.Range(0, server.Drives.Count).Cast<int?>().FirstOrDefault(i => DriveDevice(i!.Value) == device);
        if (index is null) return $"Smartctl open device: {device} failed: No such device";

        var drive = server.Drives[index.Value];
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

    private static string SystemLog(Server server)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{server.Name} kernel: Garagix Linux bootet. Lüfter auf Turbo.");
        sb.AppendLine($"{server.Name} kernel: {server.Cores} CPU-Kerne, {server.RamGb} GB RAM gefunden.");
        if (server.StorageMode == StorageMode.Mirror) sb.AppendLine($"{server.Name} mdadm: RAID 1 aktiv.");
        foreach (var service in server.InstalledServices.Order())
            sb.AppendLine(server.IsServiceRunning(service)
                ? $"{server.Name} systemd: Started {service}.service."
                : $"{server.Name} systemd: Stopped {service}.service.");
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
