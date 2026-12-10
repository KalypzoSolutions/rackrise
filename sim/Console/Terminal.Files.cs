using RackRise.Sim.Servers;

namespace RackRise.Sim.Console;

/// <summary>Kleines simuliertes Dateisystem: wird bei jedem Befehl aus dem Spielstand erzeugt.</summary>
public sealed partial class Terminal
{
    internal const string AdminHome = "/home/admin";

    /// <summary>Aktueller Ordner der Sitzung (oder des Admin-PCs).</summary>
    public string Cwd { get; private set; } = AdminHome;

    private string ShortCwd => Cwd == HomeOf(Session) ? "~" : Cwd;

    private static string HomeOf(Server? target) => target is null ? AdminHome : "/root";

    private string CwdFor(Server? target) => ReferenceEquals(target, Session) ? Cwd : HomeOf(target);

    internal Save.TerminalData ToData(int logLines) => new(Session?.Name, Cwd, Log.TakeLast(logLines).ToList(),
        DeviceSession?.Id ?? 0, _pendingLogin?.Device.Id ?? 0, _pendingLogin?.User);

    /// <summary>Nach dem Laden (Server und Geräte sind schon da).</summary>
    internal void Restore(Save.TerminalData data)
    {
        Log.AddRange(data.Log);
        Session = data.Session is null ? null : game.FindServer(data.Session);
        Cwd = data.Cwd;
        DeviceSession = game.DeviceById(data.Device);
        _pendingLogin = game.DeviceById(data.PendingDevice) is { } d ? (d, data.PendingUser ?? "root") : null;
    }

    /// <summary>Unbenutzt: verhält sich wie eine gerade geöffnete Konsole.</summary>
    internal static bool IsFresh(Save.TerminalData d) => d.Session is null && d.Cwd == AdminHome && d.Device == 0 && d.PendingDevice == 0;

    private void CloseSession()
    {
        Session = null;
        Cwd = AdminHome;
    }

    /// <summary>Alle Pfade; Wert null = Ordner, sonst Dateiinhalt.</summary>
    private Dictionary<string, string?> BuildFileSystem(Server? target)
    {
        var files = new Dictionary<string, string?>();

        if (target is null)
        {
            files = game.AdminFiles(); // dieselben Dateien wie in der App „Dateien“
        }
        else if (!target.OsInstalled)
        {
            files["/root/LIESMICH.txt"] = "Das ist das Rettungssystem. Hier ist nichts zu holen.\nTipp: install-os";
            if (target.OldData is { } old) files["/mnt/altplatte/FUND.txt"] = $"Noch vom Vorbesitzer: {old}\nTipp: wipe";
        }
        else
        {
            files["/etc/hostname"] = target.Name;
            files["/etc/os-release"] = "NAME=\"Garagix Linux\"\nVERSION=\"1.0 (Schraubenzieher)\"";
            files["/root/notiz.txt"] = "TODO: Backups einrichten. Irgendwann. Bestimmt.";
            files["/var/log/syslog"] = SystemLog(target);
            foreach (var service in target.InstalledServices.Order())
            {
                files[$"/etc/{service}.conf"] = $"# Konfiguration für {service}\n# Bitte nicht anfassen, es läuft gerade.";
                files[$"/var/log/{service}.log"] = ServiceLog(target, service);
            }
        }

        foreach (var path in files.Keys.ToList())
            for (var dir = Parent(path); dir is not null; dir = Parent(dir))
                files.TryAdd(dir, null);
        files.TryAdd("/", null);
        files.TryAdd(HomeOf(target), null);
        return files;
    }

    private static string? Parent(string path)
    {
        if (path == "/") return null;
        var i = path.LastIndexOf('/');
        return i <= 0 ? "/" : path[..i];
    }

    private string Resolve(Server? target, string path)
    {
        if (path == "~" || path.StartsWith("~/", StringComparison.Ordinal)) path = HomeOf(target) + path[1..];
        if (!path.StartsWith('/')) path = CwdFor(target).TrimEnd('/') + "/" + path;

        var parts = new List<string>();
        foreach (var part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".") continue;
            if (part == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); continue; }
            parts.Add(part);
        }
        return "/" + string.Join('/', parts);
    }

    private string Ls(Server? target, List<string> args)
    {
        var path = Resolve(target, args.Skip(1).FirstOrDefault(a => !a.StartsWith('-')) ?? ".");
        var fs = BuildFileSystem(target);
        if (!fs.TryGetValue(path, out var content))
            return $"ls: cannot access '{path}': No such file or directory";
        if (content is not null) return path[(path.LastIndexOf('/') + 1)..];

        var prefix = path == "/" ? "/" : path + "/";
        var entries = fs.Keys
            .Where(p => p != path && p.StartsWith(prefix, StringComparison.Ordinal) && !p[prefix.Length..].Contains('/'))
            .Order(StringComparer.Ordinal)
            .Select(p => p[prefix.Length..] + (fs[p] is null ? "/" : ""));
        return string.Join("  ", entries);
    }

    private string Cd(Server? target, List<string> args)
    {
        var path = Resolve(target, args.Count > 1 ? args[1] : "~");
        if (!BuildFileSystem(target).TryGetValue(path, out var content))
            return $"cd: {args[1]}: No such file or directory";
        if (content is not null) return $"cd: {args[1]}: Not a directory";
        if (ReferenceEquals(target, Session)) Cwd = path;
        return "";
    }

    private string Cat(Server? target, List<string> args)
    {
        if (args.Count < 2) return "usage: cat <datei>";
        var path = Resolve(target, args[1]);
        if (!BuildFileSystem(target).TryGetValue(path, out var content))
            return $"cat: {args[1]}: No such file or directory";
        return content ?? $"cat: {args[1]}: Is a directory";
    }
}
