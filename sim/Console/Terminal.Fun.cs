using System.Text;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Console;

/// <summary>Eastereggs in der Konsole (docs/features/easter-eggs/design.md, Regeln 1–2). Nie Fortschritt blockieren, nie etwas löschen.</summary>
public sealed partial class Terminal
{
    private int _fortuneIndex;

    /// <summary>In vim gefangen, bis man :q! tippt.</summary>
    public bool VimTrapped { get; private set; }

    public static readonly string[] Fortunes =
    [
        "There's no place like 127.0.0.1.",
        "It works on my machine.",
        "To err is human. To really foul things up requires a root shell.",
        "A SQL query walks into a bar, sees two tables and asks: 'May I join you?'",
        "The cloud is just someone else's garage.",
        "Have you tried turning it off and on again?",
        "Backups are like parachutes: you only need them once.",
        "99 little bugs in the code. Take one down, patch it around. 127 little bugs in the code.",
        "Real admins don't use backups. They cry.",
        "Weekend deploys build character.",
    ];

    /// <summary>Spaß-Befehle. Null = kein Easteregg, normal weiter.</summary>
    private string? Fun(Server? target, string line, List<string> args)
    {
        var normalized = string.Join(' ', args);
        switch (normalized)
        {
            case "sudo make me a sandwich": return "Okay.";
            case "make me a sandwich": return "What? Make it yourself.";
            case "rm -rf /" or "sudo rm -rf /" or "rm -rf /*" or "sudo rm -rf /*" or "rm -rf --no-preserve-root /" or "sudo rm -rf --no-preserve-root /":
                return "Deleting everything in 3 ...\n2 ...\n1 ...\n\nNice try. This is a garage, not a crime scene.\n(Es wurde nichts gelöscht.)";
            case "coffee": return "418 I'm a teapot";
            case "vim" or "vi" or "nvim":
                VimTrapped = true;
                return "You are now trapped. Type :q! to escape.";
            case "emacs": return "emacs: Bitte erst ein Betriebssystem installieren. Ach, das ist es ja.";
            case "fortune": return Fortunes[_fortuneIndex++ % Fortunes.Length];
            case "ping sonne" or "ping sun": return "PING sonne\nDestination unreachable. Go outside.";
            case ":q!" or ":q" or ":wq": return "Du bist gar nicht in vim. Aber gut, dass du's kannst.";
            case "sl": return "      ====        ________\n  _D _|  |_______/        \\__I_I_____\n   |(_)---  |   H\\________/ |   |   \n  Choo choo! (Du meintest ls.)";
            case "hello" or "hallo" or "hi": return "Hallo! Ich bin eine Konsole, keine Person. Aber danke.";
            case "whoami": return target is null ? "admin (und Chef, Putzkraft, Hausmeister)" : "root (mit großer Macht kommt große Verantwortung)";
            case "kalle": return "Kalle schreibt im Messenger Quassel. Hier hört er dich nicht. Glaub ich.";
        }
        return null;
    }

    private string Vim(string line)
    {
        if (line.Trim() is ":q!" or ":q" or ":wq" or ":x" or "ZZ")
        {
            VimTrapped = false;
            return "Du bist frei. Erzähl niemandem, wie lange es gedauert hat.";
        }
        return "-- INSERT --\nYou are still in vim. Type :q! to escape.";
    }

    /// <summary>uptime: echte Uptime, ab 7 Tagen mit Kommentar.</summary>
    private string Uptime(Server? target)
    {
        if (target is null) return "up since you bought it. Load average: 0.42 (der Admin-PC langweilt sich)";
        if (!target.IsUp) return "uptime: Verbindung weg. Der Server ist gerade nicht da.";
        var minutes = (int)(target.UpSeconds / Tuning.RealSecondsPerDay * 24 * 60);
        var days = minutes / (24 * 60);
        var hm = $"{minutes / 60 % 24}:{minutes % 60:00}";
        var text = days > 0 ? $"up {days} day{(days == 1 ? "" : "s")}, {hm}" : $"up {hm}";
        var sb = new StringBuilder($" {text},  load average: {game.CpuLoadPercent(target) / 100:0.00}");
        if (target.UptimeDays >= Tuning.UptimeCommentAfterDays)
            sb.Append("\nRespekt. Dieser Server hat einen Altar verdient. Bloß nicht neu starten!");
        return sb.ToString();
    }

    /// <summary>Selten steht im Log „It was DNS.“ (Regel 2). Fest je Server und Tag, damit Lesen nichts verändert.</summary>
    private string? DnsJoke(Server server)
    {
        var hash = (uint)(server.Name.Aggregate(17, (h, c) => h * 31 + c) ^ game.Clock.Day * 7919);
        return (hash % 10) switch
        {
            0 => "It was DNS.",
            1 => "It's not DNS. There's no way it's DNS.",
            _ => null,
        };
    }
}
