using RackRise.Sim.Customers;

namespace RackRise.Sim;

/// <summary>Eine Nachricht im Messenger „Quassel“. <see cref="Command"/> lässt sich per Klick in die Konsole kopieren.</summary>
public sealed record ChatMessage(string From, string Text, int Day, string? Command = null);

/// <summary>Tutorial-Kumpel Kalle (docs/features/buddy/design.md).</summary>
public sealed partial class Game
{
    public const string BuddyName = "Kalle";

    private readonly List<ChatMessage> _chat = [];
    private readonly HashSet<string> _sentTips = [];
    private readonly Queue<ChatMessage> _pendingChat = new();
    private double _chatDelay;
    private double _nextJokeDay = Tuning.BuddyJokeEveryDays;

    /// <summary>Chatverlauf mit Kalle, neueste zuletzt.</summary>
    public IReadOnlyList<ChatMessage> Chat => _chat;

    /// <summary>„Kalle stummschalten“ (Regel 3).</summary>
    public bool BuddyMuted { get; internal set; }

    /// <summary>Kalle tippt gerade (Nachricht in der Warteschlange).</summary>
    public bool BuddyTyping => _pendingChat.Count > 0;

    /// <summary>Tipps, die schon verschickt wurden (je einmal pro Spielstand, Regel 1).</summary>
    public IReadOnlyCollection<string> SentTips => _sentTips;

    /// <summary>Neue Nachricht von Kalle ist da (nach der „schreibt…“-Pause).</summary>
    public event Action<ChatMessage>? BuddyMessage;

    /// <summary>Tipp-Texte je Auslöser (Regel 1).</summary>
    private static readonly Dictionary<string, (string Text, string? Command)[]> Tips = new()
    {
        ["start"] = [("Ey! Glückwunsch zur eigenen Firma. In einer Garage. Wie die ganz Großen. 😎", null),
                     ("Bau erst mal den Server an der Werkbank zusammen. Teile liegen im Regal. Und vergiss die Schrauben nicht, ich kenn dich.", null)],
        ["first_part"] = [("Erstes Teil drin! Tipp: Mit F siehst du an der Werkbank alles, was noch lose ist. Rettet Leben. Also, Server.", null)],
        ["server_complete"] = [("Alles drin? Dann Seitenteil drauf, zuschrauben und mit E hochheben. Ab ins Regal, hinten Strom und Netz anstecken, vorne einschalten.", null)],
        ["first_power_on"] = [("Er lebt! 🎉 Jetzt an den Admin-PC und einloggen:", "ssh {server}")],
        ["first_ssh"] = [("Du bist drin. Erst mal ein System drauf. Mit RAID 1 überlebt er eine tote Platte:", "install-os --raid1"),
                         ("Danach Dienste mit apt install, z. B. nginx, und mit systemctl status schauen, ob sie laufen.", "systemctl status nginx")],
        ["first_inquiry"] = [("Im Briefkasten wartet Kundschaft! Annehmen, dann innerhalb eines Spieltags bereitstellen, sonst sind sie sauer.", null)],
        ["first_customer"] = [("Erster Kunde läuft. Ab jetzt gibt's jeden Tag um Mitternacht Geld. Und jeden Tag eine Stromrechnung. So ist das Leben.", null)],
        ["first_daily"] = [("Tagesabrechnung im Briefkasten! Kunden zahlen jeden Tag ihren Anteil, der Strom geht gleich wieder ab. Alles im Blick: App „Aufträge“ oder sparschwein.gx.", null)],
        ["first_loan"] = [("Schulden machen ist wie Server übertakten: geht gut, bis es nicht mehr geht. Die Rate geht jede Nacht ab, also Geld drauf lassen!", null)],
        ["first_statement"] = [("Wochenbericht! Da steht, ob die Kunden zufrieden waren (SLA). Läuft alles stabil, steigt dein Ruf; war wer zu oft offline, gibt's eine Gutschrift.", null)],
        ["disk_60"] = [("Eine Platte schwächelt (60 % oder weniger). Schau mal rein:", "smartctl -a /dev/sda"),
                       ("Mit RAID 1 tauschst du sie in Ruhe und machst danach mdadm --add. Ohne RAID … na ja. Backups hast du ja. Oder?", "mdadm --detail /dev/md0")],
        ["first_outage"] = [("Autsch, da ist was ausgefallen. Mit node-exporter und dem Wachhund hättest du's vor dem Kunden gewusst. Nur so ein Gedanke.", "apt install node-exporter")],
        ["fuse"] = [("KLACK. Sicherung raus? Willkommen im Club. Sicherungskasten neben dem Tor, dann jeden Server einzeln wieder einschalten. Und vielleicht nicht gleichzeitig Kaffee kochen.", null)],
        ["tired"] = [("Du klingst müde. Kaffee hilft. Schlafen auch, aber Kaffee ist schneller.", null)],
        ["minus"] = [("Konto im Minus? Kein Drama. Auf nebenher.gx gibt's Nebenjobs. Omas WLAN zahlt sich in Kuchen aus.", null)],
        ["frontpanel"] = [("Hast du den Knopf überhaupt angeschlossen? Frontpanel-Kabel, die zwei winzigen Pins. Ich hab da auch mal 'ne Stunde gesucht.", null)],
        ["stack_jenga"] = [("Server-Jenga. Mutig.", null)],
        ["rack19_no_rack"] = [("Das gehört in einen Schrank. Aber gut, ich hab meins auch auf dem Klo stehen.", null)],
        ["router_hung"] = [("Router hängt? Aus, bis drei zählen, an. Funkloch halt. Ich hab meinen an eine Zeitschaltuhr gehängt.", null)],
        ["hot"] = [("Es ist warm bei dir, oder? Über 35 °C altert alles doppelt so schnell. Tor auf oder Ventilator!", null)],
    };

    /// <summary>Witze, Tipps und Angeberei nach dem Tutorial (Regel 4).</summary>
    public static readonly string[] BuddyJokes =
    [
        "Mein Homelab hat jetzt 14 Server. Meine Freundin sagt, es sind 13 zu viel. Ich sag, es ist einer zu wenig.",
        "Warum mögen Admins keine Natur? Zu viele Bugs.",
        "Tipp: smartctl lügt nie. Im Gegensatz zu Verkäufern im Bitbasar.",
        "Hab gestern meinen Router neu gestartet. Er hat sich bedankt. Glaub ich.",
        "Es gibt 10 Arten von Menschen: die, die Binär verstehen, und die anderen.",
        "Wenn's nicht DNS ist, ist es DNS. Merk dir das.",
        "Meine Kaffeemaschine hat mehr Uptime als mein Mailserver. Schlimm eigentlich.",
        "Ich hab mir einen Switch gegönnt. 48 Ports. Belegt sind 3. Aber man weiß ja nie.",
        "Tipp: Die Blechbude hat ab Ruf 30 Neuware. Teurer, aber riecht nach Fabrik statt nach Oma.",
        "Wusstest du, dass auf istesdns.gx die Antwort auf alle Fragen steht?",
    ];

    /// <summary>Auslöser prüfen und fällige Nachrichten mit „schreibt…“-Pause zustellen.</summary>
    private void TickBuddy(double realSeconds)
    {
        CheckBuddyTriggers();
        if (_pendingChat.Count == 0) return;
        if ((_chatDelay -= realSeconds) > 0) return;
        var message = _pendingChat.Dequeue();
        _chat.Add(message);
        if (_chat.Count > Tuning.MaxChatMessages) _chat.RemoveAt(0);
        BuddyMessage?.Invoke(message);
        _chatDelay = Tuning.BuddyDelaySeconds;
    }

    private void CheckBuddyTriggers()
    {
        BuddyTrigger("start");
        if (_servers.Any(s => s.Parts.Skip(1).Any())) BuddyTrigger("first_part");
        if (_servers.Any(s => s.IsComplete)) BuddyTrigger("server_complete");
        if (_servers.FirstOrDefault(s => s.IsPoweredOn) is { } on) BuddyTrigger("first_power_on", on.Name);
        if (Terminal.Session is not null) BuddyTrigger("first_ssh");
        if (_devices.Any(d => d.Model?.Form == Parts.DeviceForm.Rack19)) BuddyTrigger("rack19_no_rack");
        if (_devices.Any(d => d.Hung)) BuddyTrigger("router_hung");
        if (_servers.Any(s => s.OsInstalled) && _inquiries.Count > 0) BuddyTrigger("first_inquiry");
        if (_contracts.Any(c => c.Status == ContractStatus.Active)) BuddyTrigger("first_customer");
        if (LastStatement is not null) BuddyTrigger("first_statement");
        if (LastDailyStatement is { Customers.Count: > 0 }) BuddyTrigger("first_daily");
        if (_servers.Any(s => s.IsPoweredOn && s.Drives.Any(d => d.ConditionPercent <= Tuning.SmartWarnPercent))) BuddyTrigger("disk_60");
        if (_contracts.Any(c => c.Status == ContractStatus.Active && !IsOnline(c)) || _servers.Any(s => s.HasBrokenPart)) BuddyTrigger("first_outage");
        if (FuseTrips > 0) BuddyTrigger("fuse");
        if (Tired) BuddyTrigger("tired");
        if (Wallet.Balance < 0) BuddyTrigger("minus");
        if (RoomCelsius > Tuning.HotWearCelsius) BuddyTrigger("hot");

        // Nach dem Tutorial ab und zu ein Witz (Regel 4).
        if (_sentTips.Contains("first_customer") && Clock.TotalDays >= _nextJokeDay)
        {
            _nextJokeDay = Clock.TotalDays + Tuning.BuddyJokeEveryDays;
            BuddySay(Random.Pick(BuddyJokes));
        }
    }

    /// <summary>Tipp einmal pro Spielstand schicken (Regel 1).</summary>
    internal void BuddyTrigger(string trigger, string? server = null)
    {
        if (!_sentTips.Add(trigger) || !Tips.TryGetValue(trigger, out var messages)) return;
        foreach (var (text, command) in messages) BuddySay(text, command?.Replace("{server}", server ?? "kiste1"));
    }

    /// <summary>Kalle schreibt etwas (mit „schreibt…“-Pause). Stumm: nur Pflichtnachrichten (<paramref name="force"/>).</summary>
    internal void BuddySay(string text, string? command = null, bool force = false)
    {
        if (BuddyMuted && !force) return;
        if (_pendingChat.Count == 0 && _chatDelay <= 0) _chatDelay = Tuning.BuddyDelaySeconds;
        _pendingChat.Enqueue(new ChatMessage(BuddyName, text, Clock.Day, command));
    }

    /// <summary>Spieler schreibt Kalle zurück. Kalle antwortet immer gleich hilfreich.</summary>
    internal void ChatToBuddy(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _chat.Add(new ChatMessage("Du", text.Trim(), Clock.Day));
        BuddySay(Random.Pick(BuddyReplies), force: true);
    }

    private static readonly string[] BuddyReplies =
    [
        "Hab grad keine Zeit, mein RAID baut sich neu auf. 😅",
        "Klingt nach DNS.",
        "Hast du's schon mit Aus- und Einschalten probiert?",
        "Guck mal auf nerdpedia.gx, da steht alles. Hab ich geschrieben. Also, teilweise.",
        "👍",
        "Lol. Moment, war das eine ernste Frage?",
    ];

    private void RestoreBuddy(Save.BuddyData? data)
    {
        if (data is null)
        {
            // Alte Spielstände: Tutorial-Anfang gilt als erledigt, wenn schon gespielt wurde.
            if (_servers.Count > 0) _sentTips.UnionWith(["start", "first_part", "server_complete", "first_power_on"]);
            return;
        }
        _chat.AddRange(data.Messages.Select(m => new ChatMessage(m.From, m.Text, m.Day, m.Command)));
        _sentTips.UnionWith(data.SentTips);
        BuddyMuted = data.Muted;
        _nextJokeDay = data.NextJokeDay;
    }

    private Save.BuddyData BuddyToData() => new(
        _chat.Concat(_pendingChat).TakeLast(Tuning.MaxChatMessages).Select(m => new Save.ChatData(m.From, m.Text, m.Day, m.Command)).ToList(),
        _sentTips.Order().ToList(), BuddyMuted, _nextJokeDay);
}
