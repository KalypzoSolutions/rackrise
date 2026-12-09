using Godot;

namespace RackRise.Client;

/// <summary>
/// Eingabe-Schicht (D-024, docs/features/controls/design.md): Aktionen statt fester Tasten. Jede Aktion steht in der Godot Input Map,
/// ist frei belegbar (Einstellungen › Steuerung) und hat einen Maus-Weg, der in Hinweisen statt der Taste gezeigt werden kann.
/// </summary>
public static class Controls
{
    /// <summary>Eine Aktion: Kennung, Name, Bereich, Standardtaste, Maus-Weg (Kürzel wie in <see cref="Ui.Key"/>, sonst Beschreibung).</summary>
    public sealed record Action(string Id, string Name, string Area, Key Default, string Mouse);

    public static readonly Action[] All =
    [
        new("vor", "Vorwärts", "Gehen", Key.W, "Doppelklick auf den Boden"),
        new("zurueck", "Rückwärts", "Gehen", Key.S, "Doppelklick auf den Boden"),
        new("links", "Links", "Gehen", Key.A, "Doppelklick auf den Boden"),
        new("rechts", "Rechts", "Gehen", Key.D, "Doppelklick auf den Boden"),
        new("benutzen", "Benutzen, aufheben, einbauen", "Gehen", Key.E, "LMT"),
        new("abstellen", "Abstellen, Kabel fallen lassen", "Gehen", Key.G, "LMT"),
        new("laptop", "Laptop", "Gehen", Key.L, "RMT kurz"),
        new("zum_pc", "Zum Admin-PC laufen und hinsetzen", "Gehen", Key.T, "Doppelklick auf den PC"),
        new("sprinten", "Sprinten (halten)", "Gehen", Key.Shift, "–"),
        new("springen", "Springen", "Gehen", Key.Space, "–"),
        new("schleichen", "Schleichen (halten)", "Gehen", Key.Ctrl, "–"),
        new("pc_serverliste", "Serverliste", "Admin-PC", Key.F1, "Symbol"),
        new("pc_konsole", "Konsole", "Admin-PC", Key.F2, "Symbol"),
        new("pc_briefkasten", "Briefkasten", "Admin-PC", Key.F3, "Symbol"),
        new("pc_wachhund", "Wachhund", "Admin-PC", Key.F4, "Symbol"),
        new("nah_drehen_links", "Server nach links drehen", "Nahansicht", Key.A, "Knopf"),
        new("nah_drehen_rechts", "Server nach rechts drehen", "Nahansicht", Key.D, "Knopf"),
        new("nah_kippen", "Server kippen", "Nahansicht", Key.W, "Knopf"),
        new("nah_aufrichten", "Server aufrichten", "Nahansicht", Key.S, "Knopf"),
        new("nah_frei_links", "Frei drehen links (halten)", "Nahansicht", Key.Q, "RMT"),
        new("nah_frei_rechts", "Frei drehen rechts (halten)", "Nahansicht", Key.E, "RMT"),
        new("nah_schieben", "Verschieben (halten)", "Nahansicht", Key.Space, "MMT"),
        new("nah_ansicht", "Ansicht zurücksetzen", "Nahansicht", Key.R, "Doppelklick"),
        new("nah_weiter", "Nächster Schritt", "Nahansicht", Key.Tab, "Knopf"),
        new("nah_loesen", "Lösen statt festmachen", "Nahansicht", Key.L, "Knopf"),
        new("nah_pruefen", "Sichtprüfung", "Nahansicht", Key.F, "Knopf"),
        new("nah_leiste", "Tastenleiste ein/aus", "Nahansicht", Key.H, "Knopf"),
    ];

    /// <summary>Aktionen in die Input Map eintragen, mit gespeicherter oder Standardtaste.</summary>
    public static void Apply()
    {
        foreach (var a in All)
        {
            if (InputMap.HasAction(a.Id)) InputMap.EraseAction(a.Id);
            InputMap.AddAction(a.Id);
            InputMap.ActionAddEvent(a.Id, new InputEventKey { Keycode = KeyOf(a) });
        }
    }

    public static Key KeyOf(Action a) => GraphicsSettings.KeyBindings.TryGetValue(a.Id, out var k) ? (Key)k : a.Default;

    public static void Bind(string id, Key key)
    {
        GraphicsSettings.KeyBindings[id] = (long)key;
        Apply();
        GraphicsSettings.Save();
    }

    public static void ResetAll()
    {
        GraphicsSettings.KeyBindings.Clear();
        Apply();
        GraphicsSettings.Save();
    }

    public static Action Get(string id) => All.First(a => a.Id == id);

    /// <summary>Beschriftung der belegten Taste („E“, „Tab“, „Leertaste“).</summary>
    public static string KeyText(string id) => KeyName(KeyOf(Get(id)));

    public static string KeyName(Key key) => key switch
    {
        Key.Escape => "Esc",
        Key.Space => "Leertaste",
        Key.Tab => "Tab",
        Key.Enter => "Enter",
        Key.Shift => "Umschalt",
        Key.Ctrl => "Strg",
        _ => OS.GetKeycodeString(key),
    };

    /// <summary>Symbol für eine Aktion in Hinweisen: Maus-Kürzel, wenn „Maussymbole“ an ist und es eins gibt, sonst die Taste.</summary>
    public static string Token(string id)
    {
        var a = Get(id);
        return GraphicsSettings.MouseHints && Ui.IsMouseToken(a.Mouse) ? a.Mouse : KeyName(KeyOf(a));
    }

    /// <summary>Für Fließtext: „Linksklick“/„Rechtsklick“ bei Maussymbolen, sonst die Taste („E“).</summary>
    public static string Word(string id) => Token(id) switch
    {
        "LMT" => "Linksklick",
        "RMT kurz" => "Rechtsklick",
        var t => t,
    };

    /// <summary>Ist die gedrückte Taste <paramref name="e"/> die Aktion <paramref name="id"/>? (Ohne Echo.)</summary>
    public static bool Pressed(InputEvent e, string id) => e is InputEventKey { Pressed: true, Echo: false } && e.IsAction(id, exactMatch: false);
}
