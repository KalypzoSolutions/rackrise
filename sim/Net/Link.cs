using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RackRise.Sim.Net;

/// <summary>
/// Eine Nachricht zwischen Host und Mitspieler (docs/features/multiplayer/design.md, Technik 2). Eine Zeile JSON.
/// T: hello, welcome, refuse, cmd, reject, tick, hash, resync, pos.
/// </summary>
internal sealed record Msg(
    string T,
    long N = 0,
    string? Cmd = null,
    long CSeq = 0,
    double Dt = 0,
    ulong Hash = 0,
    string? Name = null,
    int Version = 0,
    int You = 0,
    string? Save = null,
    int[]? Online = null,
    string? Reason = null,
    int From = 0,
    double X = 0,
    double Y = 0,
    double Z = 0,
    double Yaw = 0,
    string? Password = null);

/// <summary>TCP-Verbindung mit JSON-Zeilen. Liest nie blockierend; Fehler oder Unsinn schließen die Verbindung.</summary>
internal sealed class Link : IDisposable
{
    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };
    private readonly TcpClient tcp;
    private readonly NetworkStream _stream;
    private readonly byte[] _chunk = new byte[64 << 10];
    private readonly List<byte> _buffer = [];
    private int _scanned; // bis hier gibt es im Puffer keinen Zeilenumbruch

    public Link(TcpClient tcp)
    {
        this.tcp = tcp;
        // Großer Sendepuffer: Hängt ein Mitspieler ein paar Sekunden (Fenster verschoben), puffert das System statt den Host anzuhalten.
        tcp.SendBufferSize = 8 << 20;
        _stream = tcp.GetStream();
        _stream.WriteTimeout = 3000; // hängt er länger, fliegt er raus
    }

    public bool Closed { get; private set; }

    /// <summary>Höchstens so viele Bytes ohne Zeilenende. Vor dem Hallo klein (Fremde), danach passt ein Spielstand rein.</summary>
    public int MaxBytes { get; set; } = 64 << 20;

    public void Send(Msg msg)
    {
        if (Closed) return;
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(msg, Json);
            _stream.Write(bytes);
            _stream.WriteByte((byte)'\n');
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException) { Closed = true; }
    }

    public List<Msg> Receive()
    {
        var messages = new List<Msg>();
        try
        {
            while (!Closed && tcp.Client.Poll(0, SelectMode.SelectRead))
            {
                var n = _stream.Read(_chunk);
                if (n == 0) Closed = true;
                else _buffer.AddRange(_chunk.AsSpan(0, n));
                if (_buffer.Count > MaxBytes) Closed = true;
            }
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException) { Closed = true; }

        int start = 0, end;
        while ((end = _buffer.IndexOf((byte)'\n', Math.Max(start, _scanned))) >= 0)
        {
            try
            {
                if (JsonSerializer.Deserialize<Msg>(_buffer.GetRange(start, end - start).ToArray(), Json) is { } msg) messages.Add(msg);
            }
            catch (JsonException) { Closed = true; }
            start = end + 1;
        }
        _buffer.RemoveRange(0, start);
        _scanned = _buffer.Count;
        return messages;
    }

    /// <summary>Bis zu <paramref name="ms"/> warten, bis etwas ankommt.</summary>
    public void Wait(int ms)
    {
        try { tcp.Client.Poll(ms * 1000, SelectMode.SelectRead); }
        catch (Exception e) when (e is SocketException or ObjectDisposedException) { Closed = true; }
    }

    public void Dispose()
    {
        Closed = true;
        tcp.Dispose();
    }
}
