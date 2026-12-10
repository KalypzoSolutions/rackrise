using System.Net;
using System.Net.Sockets;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Net;

/// <summary>
/// Ein Spieler hostet die Sitzung in seinem Spiel, ohne eigenen Server (docs/features/multiplayer/design.md, Technik 2).
/// Der Host rechnet die Welt und ist die Uhr: Jeder Befehl (auch von Mitspielern) und jeder Zeitschritt bekommt eine
/// laufende Nummer und geht in dieser Reihenfolge an alle. Alle paar Sekunden kommt die Prüfsumme mit.
/// </summary>
public sealed class HostSession : IDisposable
{
    public const int DefaultPort = 24680;

    /// <summary>Gleiche Zahl auf beiden Seiten, sonst passt die Welt nicht.</summary>
    internal const int Protocol = 1;

    /// <summary>Mehr passen nicht an Werkbank und Kaffeemaschine (Regel 1).</summary>
    public const int MaxPlayers = 4;

    private const int MaxConnections = 8;
    private const long HelloTimeoutMs = 5000;
    private const double HashEverySeconds = 2;
    private const double PositionEverySeconds = 0.1;

    private sealed class Peer(Link link)
    {
        public Link Link { get; } = link;
        public long ConnectedAt = Environment.TickCount64;
        public int Player;
        public string Name = "";
    }

    private readonly Game _game;
    private readonly TcpListener _listener;
    private readonly List<Peer> _peers = [];
    private readonly Dictionary<int, Placement> _positions = [];
    private readonly string _password;
    private long _n;
    private double _sinceHash, _sincePositions;

    /// <summary>Meldungen für den Host („Lisa ist da.“).</summary>
    public Queue<string> Notices { get; } = new();

    /// <summary>Zuletzt bekannte Orte der Spieler (nur Anzeige).</summary>
    public IReadOnlyDictionary<int, Placement> Positions => _positions;

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <param name="password">Leer = jeder, der die Adresse kennt, darf rein.</param>
    public HostSession(Game game, string hostName, string password = "", int port = DefaultPort)
    {
        _game = game;
        _password = password;
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        // Noch ist niemand da: Name und „wer ist online“ direkt setzen ist hier für alle gleich.
        foreach (var p in game.Players) p.Online = p.Id == 1;
        game.Clock.IsPaused = false; // zusammen läuft die Zeit immer
        if (CleanName(hostName) is { } name) game.Players[0].Name = name;
        game.LocalPlayer = 1;
        game.Forward = command => Log(command with { Player = 1 }, cseq: 0);
    }

    /// <summary>Ein Frame: Zeit weiter, an alle schicken.</summary>
    public void Tick(double realSeconds)
    {
        _game.Tick(realSeconds);
        Broadcast(new Msg("tick", ++_n, Dt: realSeconds));
        if ((_sinceHash += realSeconds) >= HashEverySeconds)
        {
            _sinceHash = 0;
            Broadcast(new Msg("hash", _n, Hash: _game.StateHash()));
        }
    }

    /// <summary>Wo der Host gerade steht (für die Figur bei den anderen).</summary>
    public void SetLocalPosition(Placement at) => _positions[1] = at;

    /// <summary>Neue Mitspieler annehmen, Befehle und Orte lesen. Einmal pro Frame vor <see cref="Tick"/>.</summary>
    public void Poll(double realSeconds = 0)
    {
        while (_listener.Pending())
        {
            var tcp = _listener.AcceptTcpClient();
            if (_peers.Count >= MaxConnections)
            {
                tcp.Dispose();
                continue;
            }
            tcp.NoDelay = true;
            _peers.Add(new Peer(new Link(tcp) { MaxBytes = 16 << 10 }));
        }
        foreach (var peer in _peers.ToList())
        {
            if (peer.Player == 0 && Environment.TickCount64 - peer.ConnectedAt > HelloTimeoutMs)
            {
                Drop(peer); // sagt nicht Hallo: kein Mitspieler
                continue;
            }
            foreach (var msg in peer.Link.Receive()) Handle(peer, msg);
            if (peer.Link.Closed) Drop(peer);
        }
        if ((_sincePositions += realSeconds) >= PositionEverySeconds)
        {
            _sincePositions = 0;
            foreach (var (id, at) in _positions)
                if (_game.PlayerById(id)?.Online == true) Broadcast(new Msg("pos", From: id, X: at.X, Y: at.Y, Z: at.Z, Yaw: at.YawDegrees));
        }
    }

    private void Handle(Peer peer, Msg msg)
    {
        switch (msg.T)
        {
            case "hello" when peer.Player == 0:
                var name = CleanName(msg.Name);
                var refuse = msg.Version != Protocol ? "Andere Spielversion. Beide bitte auf denselben Stand bringen."
                    : (msg.Password ?? "") != _password ? "Falsches Passwort."
                    : _game.Players.Count(p => p.Online) >= MaxPlayers ? $"Die Garage ist voll ({MaxPlayers} Leute). Mehr passen nicht an die Kaffeemaschine."
                    : name is null ? "Bitte einen Namen mit 1–16 Zeichen."
                    : _game.Players.Any(p => p.Online && p.Name == name) ? $"„{name}“ ist schon da. Anderer Name?"
                    : null;
                if (refuse is not null)
                {
                    peer.Link.Send(new Msg("refuse", Reason: refuse));
                    Drop(peer);
                    return;
                }
                // Erst alle anderen bekommen den Beitritt, dann der Neue die Welt danach.
                var joined = (ActionResult<int>)Log(new Join(name!), cseq: 0);
                (peer.Player, peer.Name) = (joined.Value, name!);
                peer.Link.MaxBytes = 1 << 20; // Befehle (auch Dokumente) und Orte
                SendWelcome(peer);
                Notices.Enqueue($"{name} ist dabei.");
                return;
            case "resync" when peer.Player != 0:
                SendWelcome(peer);
                return;
            case "cmd" when peer.Player != 0:
                GameCommand? command = null;
                try { command = GameCommand.FromJson(msg.Cmd ?? ""); }
                catch (Exception e) when (e is InvalidDataException or System.Text.Json.JsonException or NotSupportedException) { }
                if (command is null or Join or Leave or Cheat)
                {
                    peer.Link.Send(new Msg("reject", CSeq: msg.CSeq, Reason: "Das darf nur der Host."));
                    return;
                }
                Log(command with { Player = peer.Player }, msg.CSeq);
                return;
            case "pos" when peer.Player != 0:
                _positions[peer.Player] = new Placement(msg.X, msg.Y, msg.Z, msg.Yaw);
                return;
        }
    }

    private void SendWelcome(Peer peer) => peer.Link.Send(new Msg("welcome", _n, You: peer.Player, Save: _game.ToSaveJson(),
        Online: _game.Players.Where(p => p.Online).Select(p => p.Id).ToArray()));

    /// <summary>Befehl jetzt ausführen und an alle Mitspieler schicken (die rechnen ihn an derselben Stelle nach).</summary>
    private object Log(GameCommand command, long cseq)
    {
        var result = command.BoxedSafely(_game);
        Broadcast(new Msg("cmd", ++_n, command.ToJson(), cseq));
        return result;
    }

    private void Broadcast(Msg msg)
    {
        foreach (var peer in _peers)
            if (peer.Player != 0) peer.Link.Send(msg);
    }

    private void Drop(Peer peer)
    {
        _peers.Remove(peer);
        peer.Link.Dispose();
        if (peer.Player == 0) return;
        Log(new Leave(peer.Player), cseq: 0);
        _positions.Remove(peer.Player);
        Notices.Enqueue($"{peer.Name} ist weg. Was {peer.Name} getragen hat, steht jetzt auf dem Boden.");
    }

    internal static string? CleanName(string? name)
    {
        var clean = new string((name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        return clean.Length is >= 1 and <= 16 ? clean : null;
    }

    /// <summary>Sitzung beenden: Mitspieler fliegen raus, das Spiel läuft allein weiter.</summary>
    public void Dispose()
    {
        foreach (var peer in _peers.ToList()) Drop(peer);
        _listener.Stop();
        _game.Forward = null;
    }
}
