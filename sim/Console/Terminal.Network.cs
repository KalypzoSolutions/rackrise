using RackRise.Sim.Servers;

namespace RackRise.Sim.Console;

/// <summary><c>switch status</c> (Hardware-Katalog Abschnitt 10 Regel 4): nur gemanagte Switches geben Auskunft.</summary>
public sealed partial class Terminal
{
    private string SwitchStatus(List<string> args)
    {
        if (args.Count < 2 || args[1] != "status") return "usage: switch status [name]";
        if (args.Count < 3)
            return "NAME       MODEL                          PORTS  STATE\n" + string.Join("\n", game.NetworkDevices.Select(d =>
                $"{d.HostName,-10} {d.Name,-30} {d.Ports,5}  {(d.IsBroken ? "dead" : d.Hung ? "not responding" : d.Live ? "up" : "no uplink")}{(d.Model!.Managed ? " (managed)" : "")}"));
        var device = game.FindDevice(args[2]);
        if (device?.Hardware is null) return $"switch: {args[2]}: no such device. Try 'switch status' for a list.";
        if (!device.Model!.Managed)
            return $"switch: {device.HostName} ({device.Name}) is unmanaged. It blinks, but it doesn't talk.";
        if (device.IsBroken || device.Hung || !device.Live) return $"switch: {device.HostName}: no response (timeout).";
        var ports = game.PortStatuses(device);
        return $"{device.HostName} ({device.Name}), {ports.Count(p => p.Link)}/{ports.Count} ports up\n" +
               "PORT  LINK   TRAFFIC  CONNECTED\n" +
               string.Join("\n", ports.Select(p =>
                   $"{p.Port + 1,4}  {(p.Dead ? "FAIL" : p.Link ? "up" : "down"),-5}  {(p.Traffic ? "yes" : "-"),-7}  {p.Connected ?? ""}"));
    }
}
