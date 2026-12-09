using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RackRise.Sim;

/// <summary>
/// Prüfsumme der Welt für den Mehrspieler-Abgleich (docs/features/multiplayer/design.md, Technik 3).
/// Zwei Spiele mit gleichem Stand haben dieselbe Prüfsumme; weicht sie ab, holt sich der Client den Stand vom Host.
/// </summary>
public sealed partial class Game
{
    /// <summary>Kommazahlen werden für die Prüfsumme auf so viele Nachkommastellen gerundet.</summary>
    public const int StateHashDecimals = 6;

    private static readonly JsonSerializerOptions HashOptions = new()
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter(), new RoundedDoubleConverter() },
    };

    /// <summary>
    /// Prüfsumme über alles, was im Spielstand steht. Kommazahlen sind gerundet, damit Abweichungen in der letzten
    /// Stelle (Mathe-Funktionen auf Windows, Linux, macOS) nicht sofort einen Abgleich auslösen.
    /// </summary>
    public string StateHash()
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(ToSaveData(), HashOptions);
        return Convert.ToHexString(SHA256.HashData(bytes), 0, 8);
    }

    private sealed class RoundedDoubleConverter : JsonConverter<double>
    {
        public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetDouble();

        public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
        {
            var rounded = Math.Round(value, StateHashDecimals, MidpointRounding.ToEven);
            writer.WriteNumberValue(rounded == 0 ? 0 : rounded); // −0 und 0 gleich behandeln
        }
    }
}
