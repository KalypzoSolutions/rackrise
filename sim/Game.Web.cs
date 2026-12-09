using RackRise.Sim.Market;

namespace RackRise.Sim;

/// <summary>Ein Kauf im Bitbasar für „Meine Käufe“ (docs/features/used-market/design.md, Regel 9).</summary>
public sealed record Purchase(int ListingId, string Name, decimal Price, string Seller, int OrderedDay, int ArrivesOnDay);

public enum PurchaseStatus { Ordered, OnTheWay, Delivered }

/// <summary>Gemerktes Inserat; verschwundene bleiben durchgestrichen stehen.</summary>
public sealed record WatchItem(int ListingId, string Title, decimal Price);

/// <summary>Wetter-Vorhersage für wetter.gx.</summary>
public sealed record Forecast(int Day, string Sky, double Celsius, string Comment);

/// <summary>Daten für die Webseiten im Browser „Surfbrett“ (docs/features/browser/design.md).</summary>
public sealed partial class Game
{
    private readonly List<Purchase> _purchases = [];
    private readonly List<WatchItem> _watchlist = [];
    private readonly List<string> _bookmarks = [.. DefaultBookmarks];

    /// <summary>Lesezeichen zum Start (Browser Regel 6).</summary>
    public static readonly string[] DefaultBookmarks = ["findefix.gx", "bitbasar.gx", "sparschwein.gx", "nerdpedia.gx"];

    public const int MaxPurchases = 50;

    public IReadOnlyList<Purchase> Purchases => _purchases;
    public IReadOnlyList<WatchItem> Watchlist => _watchlist;
    public IReadOnlyList<string> Bookmarks => _bookmarks;

    /// <summary>Name der eigenen Firma (Firmen-Homepage).</summary>
    public string CompanyName { get; set; } = "Garagen-Hosting";

    /// <summary>Webadresse der eigenen Firma.</summary>
    public string CompanyAddress => new string(CompanyName.ToLowerInvariant()
        .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss")
        .Where(c => char.IsAsciiLetterOrDigit(c) || c == '-').ToArray()).Trim('-') + ".gx";

    public PurchaseStatus StatusOf(Purchase p) =>
        Clock.Day > p.ArrivesOnDay || (Clock.Day == p.ArrivesOnDay && HourOfDay >= Tuning.InquiryHour) ? PurchaseStatus.Delivered
        : Clock.Day == p.OrderedDay ? PurchaseStatus.Ordered
        : PurchaseStatus.OnTheWay;

    public bool IsWatched(int listingId) => _watchlist.Any(w => w.ListingId == listingId);

    /// <summary>Stern-Knopf: merken oder vergessen.</summary>
    public void ToggleWatch(Listing listing)
    {
        if (_watchlist.RemoveAll(w => w.ListingId == listing.Id) == 0)
            _watchlist.Add(new WatchItem(listing.Id, listing.Part.Name, listing.PriceEuro));
        MarketVersion++;
    }

    public void RemoveWatch(int listingId)
    {
        _watchlist.RemoveAll(w => w.ListingId == listingId);
        MarketVersion++;
    }

    public Listing? FindListing(int id) => _listings.FirstOrDefault(l => l.Id == id);

    public void ToggleBookmark(string address)
    {
        if (!_bookmarks.Remove(address)) _bookmarks.Add(address);
    }

    /// <summary>3-Tage-Vorhersage. Außen bleibt es bei 20 °C (Strom &amp; Wärme Regel 3); Hitzewellen kommen mit „Ereignisse“.</summary>
    public IReadOnlyList<Forecast> Forecast3Days() =>
        Enumerable.Range(Clock.Day, 3).Select(day =>
        {
            var h = (uint)(day * 2654435761u);
            var (sky, comment) = Skies[(int)(h % (uint)Skies.Length)];
            return new Forecast(day, sky, Tuning.OutsideCelsius, comment);
        }).ToList();

    private static readonly (string Sky, string Comment)[] Skies =
    [
        ("sonnig", "Ideales Wetter, um drinnen Server zu schrauben."),
        ("bewölkt", "Die Cloud ist heute auch am Himmel."),
        ("Regen", "Tor zu lassen, sonst wird das Regal nass."),
        ("windig", "Gut für die Kühlung, schlecht für Flyer."),
        ("Nebel", "Sicht unter 100 m. Ping unverändert."),
    ];

    private void RestoreWeb(Save.WebData? data)
    {
        if (data is null) return;
        _purchases.AddRange(data.Purchases);
        _watchlist.AddRange(data.Watchlist);
        _bookmarks.Clear();
        _bookmarks.AddRange(data.Bookmarks);
        CompanyName = data.CompanyName;
    }

    private Save.WebData WebToData() => new(_purchases.TakeLast(MaxPurchases).ToList(), _watchlist.ToList(), _bookmarks.ToList(), CompanyName);
}
