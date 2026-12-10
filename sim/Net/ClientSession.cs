using System.Net.Sockets;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Net;

/// <summary>
/// Mitspieler in einer gehosteten Sitzung (docs/features/multiplayer/design.md, Technik 2). Rechnet die Welt nach:
/// Befehle und Zeitschritte des Hosts in dessen Reihenfolge. Eigene Befehle gehen an den Host; <see cref="Game.Execute(GameCommand)"/>
/// wartet kurz, bis der Befehl bestätigt zurückkommt, und gibt dann dasselbe Ergebnis wie beim Host.
/// </summary>
public sealed class ClientSession : IDisposable
{
    private const int JoinTimeoutMs = 8000;
    private const int CommandTimeoutMs = 5000;
    private const long PositionEveryMs = 100;

    private readonly Link _link;
    private readonly Dictionary<int, Placement> _positions = [];
    private long _n, _cseq, _waitingFor, _lastPosition;
    private GameCommand? _pending;
    private object? _result;
    private bool _resyncing, _inSend;

    /// <summary>Die gemeinsame Welt. Nach einem Neuabgleich ein neues Objekt (die Anzeige baut sich dann neu auf).</summary>
    public Game Game { get; private set; } = null!;

    /// <summary>Warum die Verbindung weg ist; null = läuft.</summary>
    public string? Lost { get; private set; }

    /// <summary>Wie oft die Prüfsumme nicht gepasst hat (dann kam die Welt neu vom Host).</summary>
    public int Resyncs { get; private set; }

    public IReadOnlyDictionary<int, Placement> Positions => _positions;

    private ClientSession(Link link) => _link = link;

    /// <summary>Beitreten. Wirft <see cref="IOException"/> mit einer deutschen Meldung, wenn es nicht klappt.</summary>
    public static ClientSession Join(string host, int port, string name, string password = "")
    {
        var tcp = new TcpClient { NoDelay = true };
        try
        {
            if (!tcp.ConnectAsync(host, port).Wait(JoinTimeoutMs)) throw new IOException($"{host} antwortet nicht. Läuft dort eine Sitzung, und ist Port {port} offen?");
        }
        catch (AggregateException e)
        {
            tcp.Dispose();
            throw new IOException($"Keine Verbindung zu {host}: {e.InnerException?.Message}");
        }
        var session = new ClientSession(new Link(tcp));
        session._link.Send(new Msg("hello", Name: name, Version: HostSession.Protocol, Password: password));
        var deadline = Environment.TickCount64 + JoinTimeoutMs;
        while (Environment.TickCount64 < deadline && !session._link.Closed)
        {
            var messages = session._link.Receive();
            for (var i = 0; i < messages.Count; i++)
            {
                if (messages[i].T == "refuse")
                {
                    session.Dispose();
                    throw new IOException(messages[i].Reason ?? "Der Host will nicht.");
                }
                if (messages[i].T == "welcome")
                {
                    // Was im selben Paket hinter der Welt kam, gehört schon dazu.
                    foreach (var msg in messages.Skip(i)) session.Apply(msg);
                    return session;
                }
            }
            session._link.Wait(50);
        }
        session.Dispose();
        throw new IOException("Der Host hat nicht geantwortet.");
    }

    /// <summary>Alles anwenden, was vom Host da ist. Einmal pro Frame (statt <see cref="Game.Tick"/>).</summary>
    public void Poll()
    {
        foreach (var msg in _link.Receive()) Apply(msg);
        if (_link.Closed) Lost ??= "Verbindung zum Host verloren.";
    }

    /// <summary>Eigenen Ort an den Host (höchstens 10-mal pro Sekunde).</summary>
    public void SendPosition(Placement at)
    {
        if (Environment.TickCount64 - _lastPosition < PositionEveryMs) return;
        _lastPosition = Environment.TickCount64;
        _link.Send(new Msg("pos", X: at.X, Y: at.Y, Z: at.Z, Yaw: at.YawDegrees));
    }

    private void Apply(Msg msg)
    {
        switch (msg.T)
        {
            case "welcome":
                Load(msg);
                return;
            case "cmd" when msg.N > _n:
                _n = msg.N;
                var command = GameCommand.FromJson(msg.Cmd ?? "");
                var result = command.BoxedSafely(Game);
                if (command.Player == Game.LocalPlayer && msg.CSeq == _waitingFor && _waitingFor != 0) Answered(result);
                return;
            case "tick" when msg.N > _n:
                _n = msg.N;
                Game.Tick(msg.Dt);
                return;
            case "hash" when msg.N == _n && !_resyncing && Game.StateHash() != msg.Hash:
                _resyncing = true;
                Resyncs++;
                _link.Send(new Msg("resync"));
                return;
            case "reject" when msg.CSeq == _waitingFor && _pending is not null:
                Answered(_pending.Failed(msg.Reason ?? "Abgelehnt."));
                return;
            case "pos":
                _positions[msg.From] = new Placement(msg.X, msg.Y, msg.Z, msg.Yaw);
                return;
        }
    }

    private void Load(Msg welcome)
    {
        if (Game is not null) Game.Forward = null;
        var game = Game.FromSaveJson(welcome.Save ?? throw new InvalidDataException("Welt fehlt."), session: true);
        foreach (var p in game.Players) p.Online = welcome.Online?.Contains(p.Id) == true;
        game.LocalPlayer = welcome.You;
        game.Forward = Send;
        Game = game;
        _n = welcome.N;
        _resyncing = false;
        if (_waitingFor != 0 && _pending is not null) Answered(_pending.Failed("Kurz neu abgeglichen. Bitte nochmal."));
    }

    private object Send(GameCommand command)
    {
        if (Lost is not null || _link.Closed) return command.Failed("Keine Verbindung zum Host.");
        if (_waitingFor != 0) return command.Failed("Moment, der Host ist noch mit deinem letzten Befehl dran.");
        (_waitingFor, _pending, _result, _inSend) = (++_cseq, command, null, true);
        _link.Send(new Msg("cmd", Cmd: command.ToJson(), CSeq: _waitingFor));
        var deadline = Environment.TickCount64 + CommandTimeoutMs;
        while (_result is null && !_link.Closed && Environment.TickCount64 < deadline)
        {
            _link.Wait(20);
            Poll();
        }
        _inSend = false;
        if (_result is not { } result)
            // Bleibt offen: Kommt der Befehl doch noch an, gilt er; bis dahin geht kein neuer raus (sonst doppelt gekauft).
            return command.Failed("Der Host antwortet gerade nicht. Kommt der Befehl noch an, passiert er trotzdem.");
        (_waitingFor, _pending, _result) = (0, null, null);
        return result;
    }

    /// <summary>Antwort auf den offenen Befehl; kommt sie nach dem Warten, ist er damit erledigt.</summary>
    private void Answered(object result)
    {
        if (_inSend) _result = result;
        else (_waitingFor, _pending, _result) = (0, null, null);
    }

    public void Dispose()
    {
        _link.Dispose();
        if (Game is not null) Game.Forward = null;
    }
}
