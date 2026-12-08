using RackRise.Sim.Parts;

namespace RackRise.Sim.Market;

/// <summary>Ein Inserat im Bitbasar (docs/features/used-market/design.md, Regel 2).</summary>
public sealed class Listing(int id, Part part, decimal priceEuro, string seller, string text)
{
    public int Id { get; } = id;
    public Part Part { get; } = part;
    public decimal PriceEuro { get; internal set; } = priceEuro;
    public string Seller { get; } = seller;
    public string Text { get; } = text;

    /// <summary>Pro Inserat nur einmal feilschen (Regel 4).</summary>
    public bool Haggled { get; internal set; }
}

/// <summary>Gekauftes Teil auf dem Weg in die Garage.</summary>
public sealed record Delivery(Part Part, int ArrivesOnDay, string From);

public enum HaggleOutcome { Accepted, Countered, Rejected, NotAllowed }

/// <summary>Ergebnis eines Gebots.</summary>
public sealed record HaggleResult(HaggleOutcome Outcome, string Message);

/// <summary>Verkäufernamen und Inseratstexte, alles fiktiv (D-003) und mit Humor (Pillar 5).</summary>
public static class MarketPool
{
    public static readonly string[] Sellers =
    [
        "ServerSchorsch", "Bastel-Bernd", "OmaHildeVerkauft", "Kabelkalle", "xX_Lüfter_Xx", "Nachlass Onkel Herbert",
        "FirmaAuflösungMüller", "RetroRita", "SchraubSchrauber", "Dachbodenfund_Detlef", "DerMitDemKeller", "Lötkolben-Lothar",
    ];

    public static readonly string[] Texts =
    [
        "Lief nur sonntags bei Oma.",
        "Funktioniert. Glaube ich. Hab's nie ausprobiert.",
        "Raucherhaushalt, aber nur ganz wenig.",
        "Riecht leicht nach Pizza, technisch einwandfrei.",
        "Aus Firmenauflösung. Die Firma hat's nicht überlebt, das Teil schon.",
        "Kein Umtausch, keine Garantie, keine Fragen.",
        "Hat mal ein Gewitter überlebt. Seitdem etwas schüchtern.",
        "Mein Sohn sagt, das ist was wert. Mein Sohn sagt viel.",
        "Abholung bevorzugt, Versand nur in Zeitungspapier.",
        "Wurde nie übertaktet. Also, fast nie.",
        "Lag 5 Jahre im Keller, ist aber trocken. Meistens.",
        "Festpreis! (Oder auch nicht, frag einfach.)",
        "Original verpackt. Also, in irgendeiner Verpackung.",
        "Der Lüfter macht ein Geräusch wie eine Katze. Ist aber keine drin.",
    ];
}
