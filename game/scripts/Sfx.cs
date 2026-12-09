using Godot;

namespace RackRise.Client;

/// <summary>
/// Töne, per Code erzeugt (keine Audiodateien): Klack der Sicherung, Piepen, Chat, Ente, Lüfter-Rauschen,
/// Netzteil-Fiepen (docs/features/wear/design.md Regel 5, monitoring Regel 3).
/// </summary>
public partial class Sfx : Node
{
    private const int Rate = 22050;
    private static readonly Dictionary<string, AudioStreamWav> Cache = [];
    private readonly List<AudioStreamPlayer> _players = [];
    private AudioStreamPlayer _fan = null!;
    private AudioStreamPlayer _whine = null!;

    public static Sfx? Instance { get; private set; }

    public override void _Ready()
    {
        Instance = this;
        for (var i = 0; i < 6; i++)
        {
            var p = new AudioStreamPlayer();
            AddChild(p);
            _players.Add(p);
        }
        _fan = new AudioStreamPlayer { Stream = Get("fan"), VolumeDb = -80 };
        _whine = new AudioStreamPlayer { Stream = Get("whine"), VolumeDb = -80 };
        AddChild(_fan);
        AddChild(_whine);
        _fan.Play();
        _whine.Play();
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public static void Play(string name, float volumeDb = -6) => Instance?.PlayInternal(name, volumeDb);

    private void PlayInternal(string name, float volumeDb)
    {
        var player = _players.FirstOrDefault(p => !p.Playing) ?? _players[0];
        player.Stream = Get(name);
        player.VolumeDb = volumeDb;
        player.Play();
    }

    /// <summary>Dauertöne: Lüfter werden lauter, wenn Teile verschleißen; Netzteile fiepen.</summary>
    public void SetAmbience(float fanLevel, float whineLevel)
    {
        _fan.VolumeDb = fanLevel <= 0 ? -80 : Mathf.LinearToDb(Mathf.Clamp(fanLevel, 0, 1) * 0.35f);
        _whine.VolumeDb = whineLevel <= 0 ? -80 : Mathf.LinearToDb(Mathf.Clamp(whineLevel, 0, 1) * 0.05f);
    }

    private static AudioStreamWav Get(string name)
    {
        if (Cache.TryGetValue(name, out var cached)) return cached;
        var rnd = new Random(name.Length * 31 + name[0]);
        float[] samples = name switch
        {
            "klack" => Gen(0.25, t => Noise(rnd) * Math.Exp(-t * 40) + Math.Sin(t * 2 * Math.PI * 90) * Math.Exp(-t * 20)),
            "beep" => Gen(0.18, t => Square(t, 1000) * 0.4),
            "beep3" => Gen(1.2, t => (t % 0.4) < 0.18 ? Square(t, 880) * 0.4 : 0),
            "boot" => Gen(0.9, t => t < 0.3 ? Square(t, 660) * 0.3 : t < 0.6 ? Square(t, 880) * 0.3 : Square(t, 1320) * 0.3 * Math.Exp(-(t - 0.6) * 6)),
            "ping" => Gen(0.35, t => Math.Sin(t * 2 * Math.PI * (1200 + 600 * (t < 0.12 ? 0 : 1))) * Math.Exp(-t * 9) * 0.6),
            "squeak" => Gen(0.3, t => Math.Sin(t * 2 * Math.PI * (900 + 700 * Math.Sin(t * 30))) * Math.Exp(-t * 6) * 0.6),
            "click" => Gen(0.05, t => Noise(rnd) * Math.Exp(-t * 120)),
            "screw" => Gen(0.35, t => (Noise(rnd) * 0.3 + Math.Sin(t * 2 * Math.PI * 180) * 0.3) * (1 - t / 0.35)),
            "drop" => Gen(0.8, t => Math.Sin(t * 2 * Math.PI * (2600 - 1800 * t)) * Math.Exp(-((t * 7) % 1) * 9) * 0.4),
            "brew" => Gen(2.0, t => Noise(rnd) * 0.25 * (0.6 + 0.4 * Math.Sin(t * 2 * Math.PI * 3))),
            "ding" => Gen(0.8, t => Math.Sin(t * 2 * Math.PI * 1568) * Math.Exp(-t * 4) * 0.5),
            "whoosh" => Gen(0.6, t => Noise(rnd) * Math.Sin(Math.PI * t / 0.6) * 0.5),
            "fan" => Gen(2.0, t => Noise(rnd) * 0.5 + Math.Sin(t * 2 * Math.PI * 120) * 0.15),
            "whine" => Gen(1.0, t => Math.Sin(t * 2 * Math.PI * 7400)),
            _ => Gen(0.1, _ => 0),
        };
        if (name == "fan") samples = LowPass(samples, 0.08f);
        var stream = ToWav(samples, loop: name is "fan" or "whine");
        Cache[name] = stream;
        return stream;
    }

    private static double Noise(Random rnd) => rnd.NextDouble() * 2 - 1;
    private static double Square(double t, double hz) => Math.Sin(t * 2 * Math.PI * hz) >= 0 ? 1 : -1;

    private static float[] Gen(double seconds, Func<double, double> f)
    {
        var n = (int)(seconds * Rate);
        var data = new float[n];
        for (var i = 0; i < n; i++) data[i] = (float)Math.Clamp(f((double)i / Rate), -1, 1);
        return data;
    }

    private static float[] LowPass(float[] data, float alpha)
    {
        var y = 0f;
        for (var i = 0; i < data.Length; i++) data[i] = y += alpha * (data[i] - y);
        var max = data.Max(MathF.Abs);
        if (max > 0) for (var i = 0; i < data.Length; i++) data[i] /= max;
        return data;
    }

    private static AudioStreamWav ToWav(float[] samples, bool loop)
    {
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var v = (short)(samples[i] * short.MaxValue * 0.8f);
            bytes[i * 2] = (byte)(v & 0xff);
            bytes[i * 2 + 1] = (byte)((v >> 8) & 0xff);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = Rate,
            Stereo = false,
            Data = bytes,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
            LoopBegin = 0,
            LoopEnd = loop ? samples.Length : 0,
        };
    }
}
