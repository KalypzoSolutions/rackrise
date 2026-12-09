using System.Text;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Console;

/// <summary>Geräte-Konsole per <c>ssh admin@&lt;ip&gt;</c> (docs/features/network-admin/design.md Regel 3). Ausgaben englisch.</summary>
public sealed partial class Terminal
{
    /// <summary>Router oder gemanagter Switch, mit dem man per ssh verbunden ist.</summary>
    public GarageDevice? DeviceSession { get; private set; }

    /// <summary>Wartet auf das Passwort für dieses Gerät (nächste Eingabe).</summary>
    private (GarageDevice Device, string User)? _pendingLogin;

    public bool AwaitingPassword => _pendingLogin is not null;

    private string DevicePrompt(GarageDevice d) => $"{Game.DefaultLogin(d).User}@{d.HostName}>";

    /// <summary><c>ssh user@192.168.178.x</c> auf ein Netzwerkgerät: Passwort kommt als nächste Eingabe.</summary>
    private string? SshDevice(string target)
    {
        var at = target.IndexOf('@');
        var host = at >= 0 ? target[(at + 1)..] : target;
        var device = game.DeviceAt(host) ?? game.FindDevice(host);
        if (device is null) return null;
        var reach = game.CanReach(device);
        if (!reach.Ok) return $"ssh: connect to host {host} port 22: Connection refused\nTipp: {reach.Reason}";
        _pendingLogin = (device, at > 0 ? target[..at] : "root");
        return $"{_pendingLogin.Value.User}@{game.AddressOf(device)}'s password:";
    }

    private string Login(string password)
    {
        var (device, user) = _pendingLogin!.Value;
        _pendingLogin = null;
        if (!Game.CheckLogin(device, user, password))
            return "Permission denied, please try again.\nTipp: Der Standard-Zugang steht auf dem Aufkleber am Gerät (Typenschild).";
        DeviceSession = device;
        var banner = Game.UsesDefaultPassword(device) ? "\n*** WARNING: default password in use. Change it with 'passwd <new>'. ***" : "";
        return $"{device.Name} ({device.Serial}) – type 'help' for commands.{banner}";
    }

    private string DeviceCommand(GarageDevice d, List<string> args)
    {
        var reach = game.CanReach(d);
        if (!reach.Ok)
        {
            DeviceSession = null;
            return $"Connection to {d.HostName} closed.\n{reach.Reason}";
        }
        var router = d.Kind == DeviceKind.Router;
        string Done(ActionResult r, string ok) => r.Ok ? ok : $"error: {r.Reason}";
        bool Port(string text, out int port) => int.TryParse(text, out port) && --port >= 0;

        return args switch
        {
            ["help", ..] => DeviceHelp(d),
            ["exit" or "logout" or "quit", ..] => CloseDevice(),
            ["show", "status", ..] => ShowStatus(d),
            ["show", "ports", ..] => ShowPorts(d),
            ["show", "clients", ..] => ShowClients(d),
            ["show", "vlans", ..] or ["vlan", "list", ..] when !router => ShowVlans(d),
            ["port", var n, "up" or "down"] when Port(n, out var p) => Done(game.SetPort(d, p, args[2] == "up"), $"port {p + 1} {args[2]}"),
            ["vlan", "add", var id, .. var name] when int.TryParse(id, out var v) && !router => Done(game.AddVlan(d, v, string.Join(' ', name)), $"vlan {v} added"),
            ["vlan", "del", var id] when int.TryParse(id, out var v) && !router => Done(game.RemoveVlan(d, v), $"vlan {v} removed"),
            ["vlan", "port", var n, var id] when Port(n, out var p) && int.TryParse(id, out var v) && !router =>
                Done(game.AssignVlan(d, p, v), $"port {p + 1} -> vlan {v}") + (game.CanReach(d).Ok ? "" : "\n\nConnection lost. Du hast dich ausgesperrt. Klassiker."),
            ["firewall", "list", ..] when router => FirewallList(d),
            ["firewall", "allow", var server, var port] when router && int.TryParse(port, out var p) => Done(game.Allow(p, server), $"allow {server}:{p}"),
            ["firewall", "deny", var server, var port] when router && int.TryParse(port, out var p) => Done(game.Deny(p, server), $"deny {server}:{p}"),
            ["forward", var port, var server] when router && int.TryParse(port, out var p) => Done(game.Allow(p, server), $"forward {p} -> {server}"),
            ["passwd", var pw] => Done(game.ChangePassword(d, pw), "password changed"),
            ["passwd"] => "usage: passwd <new password>",
            ["reboot", ..] => RebootDevice(d),
            ["firmware", ..] => "Firmware 1.0.3 (2016-04-01). Your firmware is up to date. Since 2016.",
            _ => $"% Unknown command: {string.Join(' ', args)}. Type 'help'.",
        };
    }

    private string CloseDevice()
    {
        var name = DeviceSession!.HostName;
        DeviceSession = null;
        return $"Connection to {name} closed.";
    }

    private string RebootDevice(GarageDevice d)
    {
        DeviceSession = null;
        game.RestartDevice(d);
        return $"Rebooting {d.HostName} ...\nConnection to {d.HostName} closed.";
    }

    private static string DeviceHelp(GarageDevice d)
    {
        var sb = new StringBuilder("Commands:\n");
        sb.AppendLine("  show status | show ports | show clients");
        sb.AppendLine("  port <n> up|down");
        if (d.Kind == DeviceKind.Router)
        {
            sb.AppendLine("  firewall list | firewall allow|deny <server> <port>");
            sb.AppendLine("  forward <port> <server>");
        }
        else sb.AppendLine("  show vlans | vlan add <id> <name> | vlan del <id> | vlan port <n> <id>");
        sb.Append("  passwd <new> | reboot | firmware | exit");
        return sb.ToString();
    }

    private string ShowStatus(GarageDevice d)
    {
        var ports = game.PortStatuses(d);
        return $"{d.Name} ({d.Model!.Maker})\nhostname  {d.HostName}\naddress   {game.AddressOf(d)}\nserial    {d.Serial}\n" +
               $"ports     {ports.Count(p => p.Link)}/{ports.Count} up\nuplink    {(d.Live ? "up" : "down")}\npassword  {(Game.UsesDefaultPassword(d) ? "DEFAULT (change it!)" : "custom")}";
    }

    private string ShowPorts(GarageDevice d) =>
        "PORT  STATE     VLAN  CONNECTED\n" + string.Join("\n", game.PortStatuses(d).Select(p =>
            $"{p.Port + 1,4}  {(p.Dead ? "FAIL" : d.DisabledPorts.Contains(p.Port) ? "disabled" : p.Link ? "up" : "down"),-8}  {d.VlanOf(p.Port),4}  {p.Connected ?? ""}"));

    private string ShowClients(GarageDevice d)
    {
        var sb = new StringBuilder("NAME        ADDRESS          PORT\n");
        foreach (var p in game.PortStatuses(d).Where(p => p.Connected is not null))
        {
            var address = game.FindServer(p.Connected!) is { } s ? game.AddressOf(s) : game.FindDevice(p.Connected!) is { } x ? game.AddressOf(x) ?? "-" : "-";
            sb.AppendLine($"{p.Connected,-11} {address,-16} {p.Port + 1}");
        }
        if (d.Kind == DeviceKind.Router) sb.AppendLine($"{"admin-pc",-11} {Game.AdminPcAddress,-16} (lan)");
        return sb.ToString().TrimEnd();
    }

    private static string ShowVlans(GarageDevice d) =>
        "VLAN  NAME              PORTS\n" + string.Join("\n", d.Vlans.Select(v =>
            $"{v.Key,4}  {v.Value,-16}  {string.Join(",", Enumerable.Range(0, d.Ports).Where(p => d.VlanOf(p) == v.Key).Select(p => p + 1))}"));

    private string FirewallList(GarageDevice d)
    {
        var open = game.OpenPortsWithoutService();
        var lines = d.Forwards.Select(f => $"ALLOW  {f.Port,5} -> {f.Server}{(open.Contains(f) ? "   (no service!)" : "")}")
            .Concat(d.Denied.Select(f => $"DENY   {f.Port,5} -> {f.Server}")).ToList();
        var policy = d.Model!.Maker == "Funkloch" ? "default: UPnP (opens ports for customers automatically)" : "default: deny all";
        return lines.Count == 0 ? $"{policy}\n(no rules)" : $"{policy}\n" + string.Join("\n", lines);
    }
}
