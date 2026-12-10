using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Eastereggs in der Garage (docs/features/easter-eggs/design.md, Regeln 3–5).</summary>
public sealed partial class Game
{
    private int _duckIndex;

    /// <summary>Zuletzt war das Tor offen (Spieltage). Start: draußen gewesen.</summary>
    public double LastDoorOpenDay { get; private set; }

    /// <summary>Spieler hat zu lange kein Tageslicht gesehen und öffnet das Tor (Regel 4).</summary>
    public event Action? SunBlinded;

    private void OnDoorOpened()
    {
        if (Clock.TotalDays - LastDoorOpenDay >= Tuning.SunBlindAfterDays)
        {
            SunBlinded?.Invoke();
            BuddySay("Das gelbe Ding am Himmel heißt Sonne. Nur falls du fragst.");
        }
        LastDoorOpenDay = Clock.TotalDays;
    }

    /// <summary>Uptime-Altar: Server läuft 7 Spieltage ohne Neustart (Regel 5).</summary>
    public static bool HasAltar(Server server) => server.IsPoweredOn && server.UptimeDays >= Tuning.AltarAfterDays;

    /// <summary>Gummiente: Debug-Tipp der Reihe nach (Regel 3).</summary>
    internal string DuckTip() => DuckTips[_duckIndex++ % DuckTips.Length];

    public static readonly string[] DuckTips =
    [
        "Quak. (Hast du schon in die Logs geschaut? journalctl.)",
        "Quak! (Läuft der Dienst überhaupt? systemctl status.)",
        "Quak. (Erzähl mir das Problem Schritt für Schritt. … Siehst du? Du weißt es schon.)",
        "Quak quak. (Ist der Server an? Ernsthaft. Guck nach.)",
        "Quak. (Kabel. Es ist immer ein Kabel. Oder DNS.)",
        "Quak! (smartctl sagt dir, wie es deinen Platten geht. Frag sie mal.)",
        "Quak. (Wenn der Knopf nichts tut: Frontpanel-Kabel.)",
        "Quak quak quak. (Zu warm? Tor auf. Ich schwitze schon.)",
        "Quak. (Drei Pieptöne? Der 8-Pin-CPU-Stecker.)",
        "Quak. (Hast du schon mal eine Pause gemacht? Mit Kaffee?)",
    ];
}
