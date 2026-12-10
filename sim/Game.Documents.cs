using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Dateien auf dem Admin-PC (docs/features/admin-desktop/design.md Regel 8): eigene Dokumente aus dem Editor (im Spielstand),
/// dazu Dateien, die das Spiel aus dem Spielstand erzeugt (Abrechnungen, Lieferscheine). Konsole und App „Dateien“ zeigen dasselbe.
/// </summary>
public sealed partial class Game
{
    public const string AdminHome = "/home/admin";
    public const string DocumentsFolder = AdminHome + "/Dokumente";
    public const int MaxDocuments = 50;
    public const int MaxDocumentLength = 20_000;

    private readonly SortedDictionary<string, string> _documents = new(StringComparer.Ordinal);

    /// <summary>Eigene Dokumente: Dateiname (mit .txt) → Text.</summary>
    public IReadOnlyDictionary<string, string> Documents => _documents;

    /// <summary>
    /// Speichert ein Dokument unter „Dokumente“. Der Name bekommt „.txt“, wenn keine Endung da ist.
    /// Ein anderes vorhandenes Dokument wird nicht überschrieben; nur <paramref name="replacing"/> (die gerade offene Datei) darf es.
    /// </summary>
    internal ActionResult<string> SaveDocument(string name, string text, string? replacing = null)
    {
        name = name.Trim();
        if (name.Length == 0) return ActionResult<string>.Fail("Ohne Namen geht es nicht. Wie wäre es mit „Notiz“?");
        if (name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0 || name.StartsWith('.'))
            return ActionResult<string>.Fail("Dateinamen dürfen kein / \\ : * ? \" < > | enthalten.");
        if (!name.Contains('.')) name += ".txt";
        if (name.Length > 40) return ActionResult<string>.Fail("Der Name ist zu lang (höchstens 40 Zeichen).");
        if (_documents.ContainsKey(name) && name != replacing)
            return ActionResult<string>.Fail($"„{name}“ gibt es schon. Anderer Name, sonst ist die alte Notiz weg.");
        if (text.Length > MaxDocumentLength) return ActionResult<string>.Fail($"Zu viel Text (höchstens {MaxDocumentLength} Zeichen).");
        if (!_documents.ContainsKey(name) && _documents.Count >= MaxDocuments)
            return ActionResult<string>.Fail($"Die Platte ist voll. Mit {MaxDocuments} Notizen. Respekt.");
        _documents[name] = text;
        return ActionResult<string>.Success(name);
    }

    internal bool DeleteDocument(string name) => _documents.Remove(name);

    /// <summary>Alle Dateien des Admin-PCs; Wert null = Ordner, sonst Inhalt.</summary>
    public Dictionary<string, string?> AdminFiles()
    {
        var files = new Dictionary<string, string?>
        {
            [$"{AdminHome}/todo.txt"] = "1. Server bauen\n2. ???\n3. Profit",
            [$"{AdminHome}/kaffee.txt"] = "Kaffeestand: kritisch.\nNicht vergessen: Bohnen kaufen.",
            [DocumentsFolder] = null,
            [$"{AdminHome}/Downloads"] = null,
            [$"{AdminHome}/Downloads/treiber_v2_final_FINAL.exe"] = "Das ist keine Datei, das ist eine Warnung.",
        };
        foreach (var (name, text) in _documents) files[$"{DocumentsFolder}/{name}"] = text;
        if (LastStatement is { } st)
            files[$"{DocumentsFolder}/Abrechnungen/Woche_{st.Week}.txt"] =
                $"Abrechnung Woche {st.Week}\n\nEinnahmen:   {st.Income,10:0.00} €\nSLA-Gutschriften: {-st.SlaCredits,5:0.00} €\n" +
                $"Strom:       {-st.Electricity,10:0.00} €\n-----------------------\nErgebnis:    {st.Net,10:0.00} €\nRuf:         {st.ReputationChange:+0;-0;0}";
        foreach (var p in _parcels.Where(p => p.Delivered))
            files[$"{AdminHome}/Downloads/Lieferschein_{p.Id}.txt"] =
                $"Lieferschein Nr. {p.Id}\nVon: {p.From}\n\n" + string.Join("\n", p.Parts.Select(x => "- " + x.Name)) +
                $"\n\nWare {p.ItemsEuro:0.00} € + Versand {p.ShippingEuro:0.00} €";
        foreach (var path in files.Keys.ToList())
            for (var i = path.LastIndexOf('/'); i > 0; i = path.LastIndexOf('/', i - 1))
                files.TryAdd(path[..i], null);
        files.TryAdd("/", null);
        return files;
    }

    private void RestoreDocuments(Dictionary<string, string>? documents)
    {
        _documents.Clear();
        foreach (var (name, text) in documents ?? []) _documents[name] = text;
    }
}
