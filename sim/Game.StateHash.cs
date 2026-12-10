using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RackRise.Sim;

/// <summary>
/// Prüfsumme der Welt (docs/features/multiplayer/design.md, Technik 3): über das Spielstand-Format, weil genau das
/// beim Abgleich übertragen wird. Kommazahlen gerundet, damit Rundung zwischen Windows, Linux und macOS nicht zählt;
/// Orte der Figuren zählen nicht (kommen direkt, nicht über Befehle).
/// </summary>
public sealed partial class Game
{
    private static readonly JsonSerializerOptions HashOptions = new()
    {
        Converters = { new JsonStringEnumConverter(), new RoundedDouble() },
    };

    public ulong StateHash()
    {
        var data = ToSaveData();
        // Ort und Konsolen-Text sind nur Anzeige (Tab-Vorschläge, Strg+L schreiben direkt ins Log).
        data = data with
        {
            Terminal = data.Terminal with { Log = [] },
            Players = data.Players?.Select(p => p with
            {
                Position = null,
                // Eine frische Konsole verhält sich wie keine; die Anzeige legt sie beim Öffnen an.
                Consoles = p.Consoles?.Where(c => c.Value.Session is not null || c.Value.Cwd != Console.Terminal.AdminHome)
                    .ToDictionary(c => c.Key, c => c.Value with { Log = [] }) is { Count: > 0 } used ? used : null,
            }).ToList(),
        };
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(data, HashOptions)));
        return BitConverter.ToUInt64(bytes, 0);
    }

    /// <summary>Doubles auf 4 Stellen (Spielsekunden, Grad, Zustand): fein genug für jede Regel, grob genug gegen Rundungsrauschen.</summary>
    private sealed class RoundedDouble : JsonConverter<double>
    {
        public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetDouble();

        public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options) =>
            writer.WriteNumberValue(Math.Round(value, 4));
    }
}
