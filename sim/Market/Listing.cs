using RackRise.Sim.Parts;

namespace RackRise.Sim.Market;

public enum ListingKind { FixedPrice, Auction }

/// <summary>Ein Inserat im Bitbasar (docs/features/used-market/design.md, Regeln 2 und 11). Felder ohne „public get“ sind verdeckt (Gespür).</summary>
public sealed class Listing(int id, IReadOnlyList<Part> parts, decimal priceEuro, string seller, string text)
{
    public Listing(int id, Part part, decimal priceEuro, string seller, string text) : this(id, [part], priceEuro, seller, text) { }

    public int Id { get; } = id;
    public IReadOnlyList<Part> Parts { get; } = parts;
    public Part Part => Parts[0];
    public bool IsBundle => Parts.Count > 1;
    public string Title { get; init; } = parts.Count > 1 ? "Server komplett" : parts[0].Name;
    /// <summary>Festpreis bzw. bei Auktionen der Startpreis.</summary>
    public decimal PriceEuro { get; internal set; } = priceEuro;
    public string Seller { get; } = seller;
    public string Text { get; } = text;

    public ListingKind Kind { get; init; } = ListingKind.FixedPrice;
    public double PostedAt { get; init; }
    public double EndsAt { get; init; }
    public int Stars { get; init; } = 3;
    /// <summary>Zustand laut Verkäufer; der echte steckt im Teil (Sterne-Lüge, Regel 11).</summary>
    public int StatedCondition { get; init; } = parts[0].ConditionPercent;
    public bool Untested { get; init; }
    public bool ExpressOffered { get; init; } = true;
    public bool PickupOnly { get; init; }

    /// <summary>Pro Inserat nur einmal feilschen (Regel 4).</summary>
    public bool Haggled { get; internal set; }

    // verdeckt
    internal bool BrokenOnArrival { get; init; }
    internal double? GoneAt { get; init; }
    internal decimal NpcLimit { get; init; }
    internal decimal ValueEuro { get; init; }
    /// <summary>Höchstgebot des Spielers (Bietagent), 0 = nicht geboten.</summary>
    public decimal PlayerMaxBid { get; internal set; }
    internal bool OutbidNotified { get; set; }
    internal bool EndingNotified { get; set; }
    /// <summary>Höchstgebote des Spielers mit Zeitpunkt (Gebotsverlauf).</summary>
    internal List<PlayerBid> PlayerBids { get; init; } = [];

    // ---------- Komplettserver (Gebrauchtmarkt Regel 13, D-027) ----------

    /// <summary>Gebrauchter, fertig montierter Server: kommt als Server im großen Karton.</summary>
    public bool CompleteServer { get; init; }

    /// <summary>Was laut Titel fehlt („ohne Platten“), sonst null.</summary>
    public string? Missing { get; init; }

    /// <summary>Grobe Angabe für Verkäufer mit 1–3 Sternen („4 Kerne, 8 GB, 2 Platten, lief super“).</summary>
    public string Rough { get; init; } = "";

    /// <summary>Ab 4 Sternen listet der Verkäufer alle Teile mit Zustand, sonst nur <see cref="Rough"/>.</summary>
    public bool ShowsPartList => !CompleteServer || Stars >= Tuning.CompleteFullListStars;

    /// <summary>Teile laut Inserat (ohne heimlichen Bonus).</summary>
    public IReadOnlyList<Part> ListedParts => BonusIndex is { } b ? Parts.Where((_, i) => i != b).ToList() : Parts;

    // verdeckt
    internal int? BonusIndex { get; init; }
    internal List<int> DefectParts { get; init; } = [];
    internal bool Unwiped { get; init; }
}

/// <summary>Ein Höchstgebot des Spielers (Spielstand ab Version 10).</summary>
public sealed record PlayerBid(double At, decimal Euro);

/// <summary>Eine Zeile im Gebotsverlauf: Zeit, Bieter, Betrag; bei „Mine“ das eigene Höchstgebot.</summary>
public sealed record BidEntry(double At, string Bidder, decimal Euro, bool Mine);

/// <summary>Fester Bausatz der Blechbude (Regel 10): kompatible Neuteile zum Summenpreis.</summary>
public sealed record DealerKit(string Name, IReadOnlyList<CatalogEntry> Parts);

/// <summary>Gekauftes Teil auf dem Weg in die Garage.</summary>
public sealed record Delivery(Part Part, int ArrivesOnDay, string From);

public enum HaggleOutcome { Accepted, Countered, Rejected, NotAllowed }

/// <summary>Ergebnis eines Gebots.</summary>
public sealed record HaggleResult(HaggleOutcome Outcome, string Message);

public enum Shop { Bitbasar, Blechbude, Packpferd }

/// <summary>Versandarten (Regel 12). Spar und Express Bitbasar, Kurier nur Blechbude.</summary>
public enum Shipping { Spar, Standard, Express, Courier }

public enum ParcelStatus { Ordered, Shipped, OnTheWay, Delivered }

/// <summary>Ein Paket: ein Verkäufer bzw. eine Blechbude-Bestellung, mit Versandart und Lieferzeit (Regel 12).</summary>
public sealed class Parcel(int id, Shop shop, string from, IReadOnlyList<Part> parts, Shipping shipping)
{
    /// <summary>Großer Karton mit einem ganzen Server (Gebrauchtmarkt Regel 13).</summary>
    public bool CompleteServer { get; init; }
    internal bool Unwiped { get; init; }
    internal bool Revealed { get; init; } = true;

    public int Id { get; } = id;
    public Shop Shop { get; } = shop;
    public string From { get; } = from;
    public IReadOnlyList<Part> Parts { get; } = parts;
    public Shipping Shipping { get; } = shipping;
    public decimal ItemsEuro { get; init; }
    public decimal ShippingEuro { get; init; }
    public double OrderedAt { get; init; }
    public double ShipAt { get; init; }
    public double ArriveAt { get; init; }
    public bool FromAuction { get; init; }
    public bool Dented { get; init; }
    public bool Delivered { get; internal set; }
    public bool Cancelled { get; internal set; }
    public string Title => CompleteServer ? "ein ganzer Server" : Parts.Count == 1 ? Parts[0].Name : $"{Parts.Count} Teile";

    public ParcelStatus StatusAt(double now) =>
        Delivered ? ParcelStatus.Delivered
        : now < ShipAt ? ParcelStatus.Ordered
        : now < ShipAt + (ArriveAt - ShipAt) * 0.25 ? ParcelStatus.Shipped
        : ParcelStatus.OnTheWay;
}

/// <summary>Verkäufernamen und Inseratstexte, alles fiktiv (D-003) und mit Humor (Pillar 5).</summary>
public static class MarketPool
{
    public static readonly string[] Sellers =
    [
        "ServerSchorsch", "Bastel-Bernd", "OmaHildeVerkauft", "Kabelkalle", "xX_Lüfter_Xx", "Nachlass Onkel Herbert",
        "FirmaAuflösungMüller", "RetroRita", "SchraubSchrauber", "Dachbodenfund_Detlef", "DerMitDemKeller", "Lötkolben-Lothar",
        "Hardware_Harald", "KellerKönigin", "Pixel-Paule", "RZ-Resterampe", "BitSchnäppchenBert", "Tante_Trude_IT",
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

    public static readonly string[] UntestedTexts =
    [
        "Ungetestet, für Bastler. Hab keinen Rechner zum Ausprobieren.",
        "Defekt? Keine Ahnung. Lag in einer Kiste mit Kabeln.",
        "Für Bastler. Wer bastelt, gewinnt (vielleicht).",
    ];

    public static readonly string[] BundleTexts =
    [
        "Server komplett, lief bis gestern. Heute auch, ich hab nur keine Lust mehr.",
        "Alles drin, alles dran. Seitenteil klemmt ein bisschen.",
        "Aus Büroauflösung. Der Aufkleber „Nicht ausschalten!“ ist gratis.",
    ];

    /// <summary>Herkunft gebrauchter Komplettserver (Regel 13).</summary>
    public static readonly string[] CompleteStories =
    [
        "Firmenauflösung Steuerbüro", "Dachbodenfund, lief zuletzt 2014", "Schul-PC ausgemustert", "Opas Rechner, Opa sagt Internet ist kaputt",
        "Praxisauflösung Zahnarzt", "Aus dem Vereinsheim, roch nach Bier", "Lief jahrelang im Keller, keiner weiß wofür",
    ];

    public static readonly string[] CompleteTexts =
    [
        "Läuft. Laut. Steht im Weg.",
        "Hat jahrelang zuverlässig gelaufen. Dann hat jemand den Stecker gezogen.",
        "Seitenteil fehlt nicht, ist nur verbogen.",
        "Lief super. Bis auf das eine Mal.",
        "Mit Aufkleber „Bitte nicht ausschalten!“, der Aufkleber ist das Wertvollste.",
    ];

    /// <summary>Was auf nicht gelöschten Platten liegt (Gag-Funde, Pillar 5).</summary>
    public static readonly string[] OldDataFinds =
    [
        "/home/opa/urlaub_mallorca_2009/ — 3 400 Fotos",
        "buchhaltung_FINAL_final2.xls",
        "/home/schule/zeugnisse_2013/ und ein Ordner namens NICHT_OEFFNEN",
        "passwoerter.txt (überall „passwort123“)",
        "/srv/minecraft/welt_von_kevin/ — neun Jahre Bauzeit",
        "rezepte_tante_erika.doc, 212 Seiten, davon 190 Kuchen",
    ];

    public static readonly string[] Bidders = ["Kevin", "Hardware_Harald", "Schnäppchen-Sabine", "Bieter4711", "Kalle (nicht der Kalle)"];
}
