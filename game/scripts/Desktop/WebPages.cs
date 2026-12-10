using Godot;
using RackRise.Sim;
using RackRise.Sim.Market;
using RackRise.Sim.Parts;

namespace RackRise.Client.Desktop;

/// <summary>
/// Das kleine, erfundene Internet (docs/features/browser/design.md, Regel 2). Jede Seite wird aus den Sim-Daten gebaut
/// und hat ein eigenes Comic-Design (Regel 7). Knöpfe lösen Spielaktionen aus (Regel 5).
/// </summary>
public sealed class WebPages(Sim.Game game, BrowserApp browser)
{
    /// <summary>Feilsch-Verläufe je Inserat (nur für die Sitzung).</summary>
    private static readonly Dictionary<int, List<(bool Me, string Text)>> HaggleChats = [];

    private static readonly (string Site, string Name, string Builds, string Slogan, Color Color, string[] Prefixes)[] Makers =
    [
        ("taktwerk.gx", "Taktwerk", "CPUs", "Im Takt seit gestern.", new Color("2b6cb0"), ["Rechenknecht", "Rechenmeister", "Rechenkönig"]),
        ("silibaer.gx", "Silibär", "CPUs", "Stark. Warm. Kuschelig.", new Color("b7791f"), ["Brummbär"]),
        ("platinenfreunde.gx", "Platinenfreunde", "Mainboards", "Gut verbunden.", new Color("2f855a"), ["Bastelbrett", "Sparbrett", "Werkelbrett"]),
        ("grundplatte.gx", "Grundplatte AG", "Server-Mainboards", "Steht. Seit 1987.", new Color("4a5568"), ["Grundplatte"]),
        ("merkwuerdig.gx", "Merkwürdig", "RAM", "Wir vergessen nichts. Fast.", new Color("805ad5"), ["Gedächtnisstütze", "Elefantengedächtnis"]),
        ("rotorama.gx", "Rotorama", "Festplatten", "Dreht sich um Ihre Daten.", new Color("c53030"), ["Drehscheibe", "Dauerläufer"]),
        ("blitzbirne.gx", "Blitzbirne", "SSDs", "Schneller als gedacht.", new Color("d69e2e"), ["Flitzplatte", "Flutlicht"]),
        ("saftladen.gx", "Saftladen", "Netzteile", "Strom zum kleinen Preis.", new Color("dd6b20"), ["Volt-O-Mat"]),
        ("gleichrichter.gx", "Gleichrichter & Söhne", "Netzteile", "Ruhige Spannung seit Generationen.", new Color("285e61"), ["Ruhepol", "Zwillingsstrom"]),
        ("paketbote.gx", "Paketbote", "Netzwerkkarten", "Kommt an. Meistens pünktlich.", new Color("3182ce"), ["Netzflitzer"]),
        ("kistenkoenig.gx", "Kistenkönig", "Gehäuse", "Die Kiste ist der König.", new Color("718096"), ["Blechkiste", "Kellerkasten"]),
        ("schrankwand.gx", "Schrankwand Systems", "Rack-Gehäuse", "Ordnung muss sein.", new Color("1a202c"), ["Schnellwechsler", "Leasing"]),
        ("funkloch.gx", "Funkloch", "Consumer-Router", "Wir haben Empfang. Meistens.", new Color("e8742a"), ["Funkloch"]),
        ("weichensteller.gx", "Weichensteller", "Switches", "Wir stellen die Weichen.", new Color("2a4673"), ["Weichensteller"]),
        ("knotenpunkt.gx", "Knotenpunkt AG", "Enterprise-Netzwerk", "Alles läuft über uns.", new Color("43474f"), ["Knotenpunkt"]),
    ];

    private static readonly (string Id, string Title, string Text)[] Articles =
    [
        ("ssh", "ssh", "Secure Shell: so verbindest du dich mit einem Server. `ssh kiste1` und du bist drin; `exit` bringt dich zurück zum Admin-PC. Ohne Netzwerkkabel: No route to host."),
        ("raid", "RAID 1", "Zwei Platten, gleicher Inhalt. Stirbt eine, läuft der Server weiter (degraded). Neue Platte rein, `mdadm --add /dev/md0 /dev/sdb`, Rebuild abwarten. RAID ist kein Backup, sagt jeder, und keiner hört zu."),
        ("smart", "S.M.A.R.T.", "Die Platten führen Tagebuch über ihr Leiden. `smartctl -a /dev/sda` zeigt den Zustand. Unter 60 % rechtzeitig tauschen."),
        ("sockel", "CPU-Sockel", "K1, K2, K3: Die CPU muss zum Sockel auf dem Mainboard passen. Datenblätter der Hersteller verraten es, z. B. taktwerk.gx."),
        ("ram", "RAM-Generationen", "DDR3, DDR4, DDR5 haben verschiedene Kerben. Passt nicht, gibt’s nicht. Mit Gewalt passt es auch nicht, dann ist es nur kaputt."),
        ("netzteil", "Netzteil", "Liefert Strom für alles im Server. Reicht die Leistung nicht, startet nichts. Fiept es, wird es alt."),
        ("sicherung", "Sicherung", "Die Garage hat 3000 W. Mehr Server, Klimagerät und dann noch Kaffee: Klack. Sicherungskasten an der Wand, Hebel hoch, Server einzeln wieder an."),
        ("waerme", "Wärme", "Jeder Watt wird Wärme. Über 35 °C altern Teile doppelt so schnell, über 45 °C drosseln CPUs, über 55 °C ist Schluss. Tor auf, Ventilator, Klimagerät."),
        ("waermeleitpaste", "Wärmeleitpaste", "Erbsengroß auf die CPU, Kühler drauf. Ohne Paste wird es heiß und langsam. Mit zu viel Paste wird es eklig."),
        ("node-exporter", "node-exporter", "Kleines Programm, das dem Wachhund Werte meldet. `apt install node-exporter` auf jedem Server."),
        ("dns", "DNS", "Übersetzt Namen in Adressen. Wenn etwas kaputt ist, ist es DNS. Siehe istesdns.gx."),
        ("uptime", "Uptime", "Wie lange ein Server ohne Neustart läuft. Ab 7 Tagen beginnt die Verehrung."),
    ];

    public static Control Offline() => Body(Colors.White, Ui.Title("Keine Verbindung", 28),
        Ui.Label("Keine Verbindung. Hast du es schon aus- und wieder eingeschaltet?")).GetParent().GetParent<Control>();

    public (string Title, Control Content) Build(string address)
    {
        var parts = address.Split('?')[0].Split('/');
        var site = parts[0];
        var path = parts.Length > 1 ? string.Join('/', parts[1..]) : "";
        var query = Param(address, "q");
        // „Ersatz suchen“ (Serverliste, Wachhund) setzt den „Passt zu“-Filter per Adresse
        if (address.Contains("passt=")) _fitTarget = Param(address, "passt");
        if (site.StartsWith(Sim.Tuning.LanPrefix, StringComparison.Ordinal)) return new DevicePages(game, browser).Build(site, path);
        if (site == game.CompanyAddress) return (game.CompanyName, CompanyPage());
        var maker = Makers.FirstOrDefault(m => m.Site == site);
        if (maker.Site is not null) return (maker.Name, MakerPage(maker));
        return site switch
        {
            "findefix.gx" => ("Findefix", Findefix(query)),
            "bitbasar.gx" => ("Bitbasar", Bitbasar(path, query)),
            "blechbude.gx" => ("Blechbude", Blechbude(path)),
            "packpferd.gx" => ("Packpferd", Packpferd(path)),
            "sparschwein.gx" => ("Sparschwein", Bank(path, address)),
            "nebenher.gx" => ("nebenher", SideJobs(path)),
            "nerdpedia.gx" => ("Nerdpedia", Nerdpedia(path)),
            "wetter.gx" => ("Wetter", Weather()),
            "istesdns.gx" => ("Ist es DNS?", Body(Colors.White, Ui.Title("Ja.", 96)).GetParent().GetParent<Control>()),
            "surfbrett://verlauf" or "surfbrett:" => ("Verlauf", HistoryPage()),
            _ => ("404", NotFound(address)),
        };
    }

    /// <summary>Wert eines Adress-Parameters (…?q=x&amp;passt=y), leer wenn nicht da.</summary>
    private static string Param(string address, string name)
    {
        var q = address.IndexOf('?');
        if (q < 0) return "";
        foreach (var pair in address[(q + 1)..].Split('&'))
            if (pair.StartsWith(name + "=")) return Uri.UnescapeDataString(pair[(name.Length + 1)..]);
        return "";
    }

    // ---------- Bausteine ----------

    private static VBoxContainer Body(Color bg, params Control[] children)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        panel.AddThemeStyleboxOverride("panel", Ui.Box(bg, border: 0, radius: 0, shadow: 0, pad: 18));
        var inner = new VBoxContainer();
        inner.AddThemeConstantOverride("separation", 10);
        foreach (var c in children) inner.AddChild(c);
        panel.AddChild(inner);
        box.AddChild(panel);
        return inner;
    }

    private static Control Header(string title, string slogan, Color bg, Color fg)
    {
        var box = new VBoxContainer();
        var t = Ui.Title(title, 32);
        t.AddThemeColorOverride("font_color", fg);
        box.AddChild(t);
        box.AddChild(Ui.Label(slogan, fg, wrap: false));
        var card = Ui.Card(bg, box, border: 4);
        return card;
    }

    private LinkButton Link(string text, string address)
    {
        var link = new LinkButton { Text = text, Underline = LinkButton.UnderlineMode.OnHover };
        link.Pressed += () => browser.Navigate(address);
        return link;
    }

    private Label Feedback() => Ui.Label("", Ui.Muted);

    private void Show(Label feedback, Sim.Servers.ActionResult result, string success)
    {
        feedback.Text = result.Ok ? success : result.Reason!;
        feedback.Modulate = result.Ok ? Ui.Good : Ui.Bad;
        Sfx.Play(result.Ok ? "ding" : "beep", -12);
    }

    private Control MoneyHint() => game.Wallet.CanBuy
        ? new Control()
        : Ui.Card(new Color("ffe1dc"), Ui.Label("Dein Konto ist am Dispo-Limit. Kaufknöpfe sind gesperrt. Siehe sparschwein.gx (oder nebenher.gx).", Ui.Red));

    // ---------- Findefix ----------

    private Control Findefix(string query)
    {
        var body = Body(new Color("fffdf5"));
        var logo = Ui.Title("findefix", 44);
        logo.AddThemeColorOverride("font_color", Ui.Orange);
        logo.HorizontalAlignment = HorizontalAlignment.Center;
        body.AddChild(logo);
        var row = new HBoxContainer();
        var input = new LineEdit { Text = query, PlaceholderText = "Was suchst du? (z. B. Platte, RAID, Kaffee)", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        input.TextSubmitted += t => browser.Navigate("findefix.gx/suche?q=" + t);
        row.AddChild(input);
        row.AddChild(Ui.Button("Finden", () => browser.Navigate("findefix.gx/suche?q=" + input.Text)));
        body.AddChild(row);

        if (query.Length == 0)
        {
            body.AddChild(Ui.Label("Beliebte Seiten", Ui.Muted));
            var flow = new HFlowContainer();
            foreach (var (address, name) in Sites(game)) flow.AddChild(Link(name, address));
            body.AddChild(flow);
            body.AddChild(Ui.Label("Findefix findet alles. Außer deine Motivation.", Ui.Muted));
            return body.GetParent().GetParent<Control>();
        }

        var q = query.ToLowerInvariant();
        var hits = 0;
        foreach (var (address, name) in Sites(game).Where(s => s.Name.ToLowerInvariant().Contains(q) || s.Address.Contains(q)))
        {
            body.AddChild(Link($"{name} · {address}", address));
            hits++;
        }
        foreach (var a in Articles.Where(a => a.Title.ToLowerInvariant().Contains(q) || a.Text.ToLowerInvariant().Contains(q)))
        {
            body.AddChild(Link($"Nerdpedia: {a.Title}", $"nerdpedia.gx/{a.Id}"));
            hits++;
        }
        var market = game.Listings.Count(l => MatchesQuery(l, q));
        if (market > 0)
        {
            body.AddChild(Link($"Bitbasar: {market} Inserate zu „{query}“", ListAddress("alle", "neu", "alle", 1, query)));
            hits++;
        }
        if (hits == 0) body.AddChild(Ui.Label($"Nichts gefunden zu „{query}“. Vielleicht ist es DNS?", Ui.Muted));
        return body.GetParent().GetParent<Control>();
    }

    /// <summary>Alle Webseiten (auch für die Suche im Startmenü).</summary>
    public static IEnumerable<(string Address, string Name)> Sites(Sim.Game game)
    {
        yield return ("bitbasar.gx", "Bitbasar – Kleinanzeigen");
        yield return ("blechbude.gx", "Blechbude – Neuware & Werkzeug");
        yield return ("packpferd.gx", "Packpferd – alles, übermorgen da");
        yield return ("sparschwein.gx", "Sparschwein Bank");
        yield return ("nebenher.gx", "nebenher – Jobbörse");
        yield return ("nerdpedia.gx", "Nerdpedia – Lexikon");
        yield return ("wetter.gx", "Wetter");
        yield return (game.CompanyAddress, game.CompanyName);
        foreach (var m in Makers) yield return (m.Site, $"{m.Name} – {m.Builds}");
    }

    // ---------- Bitbasar (docs/features/used-market/design.md, Regeln 11–12) ----------

    private const int PageSize = 20;
    private static readonly string[] Kinds = ["Gehäuse", "Mainboard", "CPU", "RAM", "Platte", "Netzteil", "Netzwerkkarte"];

    /// <summary>Ziel-Server für „Passt zu“ im Warenkorb und die gewählten Versandarten (nur für die Sitzung).</summary>
    private static string? _fitTarget;
    private static Shipping _bitbasarShipping = Shipping.Standard;
    private static Shipping _blechbudeShipping = Shipping.Standard;

    private Control Bitbasar(string path, string query)
    {
        var bg = new Color("fff3c4");
        var body = Body(bg, Header("Bitbasar", "Kleinanzeigen & Auktionen für Schrauber · rund um die Uhr neue Inserate", Ui.Orange, Ui.Paper));
        body.AddChild(ShopBar(Shop.Bitbasar));
        var nav = new HFlowContainer();
        nav.AddChild(Link($"Merkliste ({game.Watchlist.Count})", "bitbasar.gx/merkliste"));
        nav.AddChild(Link($"Gespeicherte Suchen ({game.SavedSearches.Count})", "bitbasar.gx/suchen"));
        nav.AddChild(Link("Verkaufen / Schrotti", "bitbasar.gx/verkaufen"));
        nav.AddChild(Link("Ausrüstung von Privat", "bitbasar.gx/ausruestung"));
        body.AddChild(nav);
        body.AddChild(MoneyHint());
        if (game.BidBanUntil > game.Clock.TotalDays)
            body.AddChild(Ui.Card(new Color("ffe1dc"), Ui.Label("Bieten gesperrt bis morgen: Eine gewonnene Auktion konntest du nicht bezahlen.", Ui.Red)));

        if (path.StartsWith("inserat/") && int.TryParse(path["inserat/".Length..], out var id)) ListingPage(body, id);
        else if (path == "warenkorb") BitbasarCartPage(body);
        else if (path == "merkliste") Watchlist(body);
        else if (path == "kaeufe") MyPurchases(body);
        else if (path == "suchen") SavedSearches(body);
        else if (path == "verkaufen") SellPage(body);
        else if (path == "ausruestung") EquipmentList(body, "bitbasar");
        else Listings(body, path, query);
        return body.GetParent().GetParent<Control>();
    }

    /// <summary>Liste: bitbasar.gx/liste/{Art}/{Sortierung}/{Typ}/{Seite}?q=…</summary>
    public static string ListAddress(string kind, string sort, string type, int page, string query, string? fit = null)
    {
        var args = new List<string>();
        if (query.Length > 0) args.Add("q=" + Uri.EscapeDataString(query));
        if (fit is not null) args.Add("passt=" + Uri.EscapeDataString(fit));
        return $"bitbasar.gx/liste/{kind}/{sort}/{type}/{page}" + (args.Count > 0 ? "?" + string.Join("&", args) : "");
    }

    private static bool MatchesQuery(Listing l, string q) => q.Length == 0 || Game.Matches(l, q);

    private void Listings(VBoxContainer body, string path, string query)
    {
        var seg = path.StartsWith("liste/") ? path["liste/".Length..].Split('/') : [];
        var kind = seg.Length > 0 ? seg[0] : "alle";
        var sort = seg.Length > 1 ? seg[1] : "neu";
        var type = seg.Length > 2 ? seg[2] : "alle";
        var page = seg.Length > 3 && int.TryParse(seg[3], out var pg) ? Math.Max(1, pg) : 1;
        var now = game.Clock.TotalDays;

        var searchRow = new HBoxContainer();
        var search = new LineEdit { Text = query, PlaceholderText = "Suche, z. B. „DDR4“, „Denkmaschine“, „Platte“", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        void Go() => browser.Navigate(ListAddress(kind, sort, type, 1, search.Text.Trim()));
        search.TextSubmitted += _ => Go();
        searchRow.AddChild(search);
        searchRow.AddChild(Ui.Button("Suchen", Go, icon: "web/filter"));
        if (query.Length > 0)
        {
            var saved = game.SavedSearches.Contains(query);
            searchRow.AddChild(Ui.Button(saved ? "Suche gespeichert" : "Suche speichern", () => { game.Execute(new Sim.SaveSearch(query)); browser.Rerender(); }, !saved, "web/bookmark"));
        }
        body.AddChild(searchRow);
        body.AddChild(FitPicker("Passt zu:", "(alles zeigen)", fit => ListAddress(kind, sort, type, 1, query, fit)));
        var fitTarget = FitTarget;

        var filter = new HFlowContainer();
        filter.AddChild(Ui.Label("Art:", Ui.Muted, wrap: false));
        foreach (var k in Kinds.Prepend("alle")) filter.AddChild(Link(k == kind ? $"[{Cap(k)}]" : Cap(k), ListAddress(k, sort, type, 1, query)));
        body.AddChild(filter);
        var filter2 = new HFlowContainer();
        filter2.AddChild(Ui.Label("Angebot:", Ui.Muted, wrap: false));
        foreach (var (t, label) in new[] { ("alle", "Alle"), ("sofort", "Sofort-Kaufen"), ("auktion", "Auktionen") })
            filter2.AddChild(Link(t == type ? $"[{label}]" : label, ListAddress(kind, sort, t, 1, query)));
        filter2.AddChild(Ui.Label("   Sortieren:", Ui.Muted, wrap: false));
        foreach (var (o, label) in new[] { ("neu", "Neueste"), ("preis", "Preis ↑"), ("ende", "Endet bald") })
            filter2.AddChild(Link(o == sort ? $"[{label}]" : label, ListAddress(kind, o, type, 1, query)));
        body.AddChild(filter2);

        var q = query.ToLowerInvariant();
        IEnumerable<Listing> hits = game.Listings.Where(l =>
            (kind == "alle" || l.Parts.Any(p => Catalog.KindOf(p) == kind))
            && (type == "alle" || (type == "auktion") == (l.Kind == ListingKind.Auction))
            && MatchesQuery(l, q)
            && (fitTarget is null || Game.Fits(l, fitTarget)));
        hits = sort switch
        {
            "preis" => hits.OrderBy(l => game.ShownPrice(l, now)),
            "ende" => hits.OrderBy(l => l.EndsAt),
            _ => hits.OrderByDescending(l => l.PostedAt),
        };
        var list = hits.ToList();
        var pages = Math.Max(1, (list.Count + PageSize - 1) / PageSize);
        page = Math.Min(page, pages);
        body.AddChild(Ui.Label($"{list.Count} Treffer · Seite {page} von {pages}", Ui.Muted));

        var grid = new HFlowContainer();
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var l in list.Skip((page - 1) * PageSize).Take(PageSize)) grid.AddChild(ListingCard(l, now));
        body.AddChild(grid);
        if (list.Count == 0) body.AddChild(Ui.Label("Nichts gefunden. Speicher die Suche, dann sagt dir Bitbasar Bescheid.", Ui.Muted));

        var pager = new HBoxContainer();
        if (page > 1) pager.AddChild(Link("‹ zurück", ListAddress(kind, sort, type, page - 1, query)));
        for (var i = Math.Max(1, page - 3); i <= Math.Min(pages, page + 3); i++)
            pager.AddChild(i == page ? Ui.Label($"[{i}]", wrap: false) : Link($"{i}", ListAddress(kind, sort, type, i, query)));
        if (page < pages) pager.AddChild(Link("weiter ›", ListAddress(kind, sort, type, page + 1, query)));
        body.AddChild(pager);
    }

    private static string Cap(string s) => s == "alle" ? "Alle" : s;

    private static string Stars(int n) => new string('★', n) + new string('☆', 5 - n);

    private static string TimeLeft(double days)
    {
        var h = days * 24;
        return h < 1 ? $"{Math.Max(1, (int)(h * 60))} Min" : h < 48 ? $"{(int)h} Std" : $"{(int)(h / 24)} Tage";
    }

    private Button WatchButton(Listing l, bool withText) =>
        Ui.Button(withText ? (game.IsWatched(l.Id) ? "gemerkt" : "merken") : "", () => { game.Execute(new Sim.ToggleWatch(l.Id)); browser.Rerender(); },
            icon: game.IsWatched(l.Id) ? "web/watch_set" : "web/watch");

    private Button CartButton(Listing l) => game.BitbasarCart.Contains(l.Id)
        ? Ui.Button("Im Warenkorb ›", () => browser.Navigate("bitbasar.gx/warenkorb"), icon: "state/ok")
        : Ui.Button("In den Warenkorb", () => { game.Execute(new Sim.AddListingToCart(l.Id)); Sfx.Play("ding", -14); browser.Rerender(); }, icon: "web/cart_add");

    /// <summary>
    /// Leiste oben in jedem Shop: Startseite, großer Warenkorb-Knopf mit Anzahl und Summe, „Meine Käufe“ mit Paketen unterwegs.
    /// Jeder Shop hat seinen eigenen Warenkorb (Regel 12); „Meine Käufe“ zeigt beide.
    /// </summary>
    private Control ShopBar(Shop shop)
    {
        var site = shop == Shop.Bitbasar ? "bitbasar.gx" : "blechbude.gx";
        var count = shop == Shop.Bitbasar ? game.BitbasarCartListings.Count : game.BlechbudeCart.Count;
        var sum = shop == Shop.Bitbasar ? game.BitbasarCartItemsEuro : game.BlechbudeCartItemsEuro;
        var underway = game.Parcels.Count(p => !p.Delivered && !p.Cancelled);
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 10);
        bar.AddChild(Ui.Button(shop == Shop.Bitbasar ? "Alle Angebote" : "Sortiment", () => browser.Navigate(site), icon: "web/home"));
        bar.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        bar.AddChild(Ui.Button(underway > 0 ? $"Meine Käufe · {underway} unterwegs" : "Meine Käufe", () => browser.Navigate($"{site}/kaeufe"), icon: "os/delivery"));
        var cart = Ui.Button(count == 0 ? "Warenkorb (leer)" : $"Warenkorb · {count} {(count == 1 ? "Artikel" : "Artikel")} · {Ui.Euro(sum)}",
            () => browser.Navigate($"{site}/warenkorb"), icon: "web/cart");
        if (count > 0)
        {
            cart.AddThemeColorOverride("font_color", Ui.Paper);
            cart.AddThemeStyleboxOverride("normal", Ui.Box(Ui.Orange));
            cart.AddThemeStyleboxOverride("hover", Ui.Box(Ui.Orange.Lightened(0.15f)));
        }
        bar.AddChild(cart);
        return bar;
    }

    private static Label Step(int n, string text)
    {
        var label = Ui.Title($"{n}. {text}", 20);
        label.AddThemeColorOverride("font_color", Ui.Blue);
        return label;
    }

    /// <summary>Versandart wählen: eine Zeile je Option mit Preis und Ankunft; die gewählte ist markiert.</summary>
    private Control ShippingChoice(IEnumerable<(Shipping Option, string Price, string Arrives)> options, Shipping selected, Action<Shipping> choose)
    {
        var box = new VBoxContainer();
        foreach (var (option, price, arrives) in options)
        {
            var o = option;
            var b = Ui.Button($"{(o == selected ? "◉" : "○")}  {ShippingName(o)} · {price} · {arrives}", () => { choose(o); browser.Rerender(); });
            b.Alignment = HorizontalAlignment.Left;
            if (o == selected) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("dff3e4"), borderColor: Ui.Green));
            box.AddChild(b);
        }
        return box;
    }

    private Control Total(decimal items, decimal shipping)
    {
        var box = new VBoxContainer();
        box.AddChild(Ui.Label($"Artikel: {Ui.Euro(items)}"));
        box.AddChild(Ui.Label($"Versand: {(shipping == 0 ? "gratis" : Ui.Euro(shipping))}"));
        var total = Ui.Title($"Gesamt: {Ui.Euro(items + shipping)}", 24);
        total.AddThemeColorOverride("font_color", Ui.Orange);
        box.AddChild(total);
        box.AddChild(Ui.Label($"Kontostand danach: {Ui.Euro(game.Wallet.Balance - items - shipping)}", game.Wallet.Balance - items - shipping < 0 ? Ui.Bad : Ui.Muted));
        return box;
    }

    private Control ListingCard(Listing l, double now)
    {
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
        box.AddChild(ListingPhoto(l, 230));
        box.AddChild(Ui.Label($"{(l.CompleteServer ? "Komplettserver" : l.IsBundle ? "Bausatz" : Catalog.KindOf(l.Part))} · {Stars(l.Stars)}", Ui.Muted, wrap: false));
        box.AddChild(Link(l.Title, $"bitbasar.gx/inserat/{l.Id}"));
        box.AddChild(Ui.Label(l.CompleteServer && !l.ShowsPartList ? l.Rough : l.IsBundle ? $"{l.ListedParts.Count} Teile" : Catalog.Describe(l.Part), wrap: false));
        box.AddChild(Ui.Bar(l.StatedCondition / 100.0, l.StatedCondition < 60 ? Ui.Red : Ui.Green, 200));
        var tags = new List<string>();
        if (l.Untested) tags.Add("ungetestet");
        if (l.PickupOnly) tags.Add("nur Abholung");
        else if (l.ExpressOffered) tags.Add("Express");
        if (tags.Count > 0) box.AddChild(Ui.Label(string.Join(" · ", tags), Ui.Warn, wrap: false));
        var price = Ui.Title(Ui.Euro(game.ShownPrice(l, now)), 20);
        price.AddThemeColorOverride("font_color", Ui.Orange);
        box.AddChild(price);
        box.AddChild(Ui.Label(l.Kind == ListingKind.Auction
            ? $"Auktion · noch {TimeLeft(l.EndsAt - now)}{(game.PlayerLeads(l) ? " · du führst" : l.PlayerMaxBid > 0 ? " · überboten" : "")}"
            : $"Sofort-Kaufen · noch {TimeLeft(l.EndsAt - now)}", l.Kind == ListingKind.Auction ? Ui.Blue : Ui.Muted, wrap: false));
        var row = new HBoxContainer();
        row.AddChild(WatchButton(l, false));
        if (l.Kind == ListingKind.FixedPrice && !l.PickupOnly) row.AddChild(CartButton(l));
        box.AddChild(row);
        if (l.Kind == ListingKind.Auction)
        {
            var feedback = Feedback();
            feedback.CustomMinimumSize = new Vector2(200, 0);
            box.AddChild(BidRow(l, feedback, $"mind. {Ui.Euro(game.ShownPrice(l, now) + 1)}"));
            box.AddChild(feedback);
        }
        return Ui.Card(Colors.White, box);
    }

    /// <summary>Kleinanzeigen-Foto: je Inserat fest Keller, Dachboden oder Teppich, schlecht ausgeleuchtet und schief.</summary>
    private static Control ListingPhoto(Listing l, float width) =>
        Ui.PhotoRect(l.IsBundle ? Models.Photo(l.Parts, l.CompleteServer) : Models.Photo(l.Part), width, UsedScenes[l.Id % UsedScenes.Length]);

    private static readonly string[] UsedScenes = ["keller", "dachboden", "teppich"];

    private void ListingPage(VBoxContainer body, int id)
    {
        var l = game.FindListing(id);
        if (l is null)
        {
            body.AddChild(Ui.Title("Dieses Inserat gibt es nicht mehr.", 22));
            body.AddChild(Ui.Label("Verkauft oder abgelaufen. Der Verkäufer hat „schon weg, sorry“ geschrieben.", Ui.Muted));
            return;
        }
        var now = game.Clock.TotalDays;
        var box = new VBoxContainer();
        box.AddChild(ListingPhoto(l, 384));
        box.AddChild(Ui.Title(l.Title, 26));
        // Komplettserver (Regel 13): ab 4 Sternen alle Teile mit Zustand, sonst nur die grobe Angabe.
        if (l.CompleteServer && !l.ShowsPartList)
            box.AddChild(Ui.Label($"„{l.Rough}“. Was genau drinsteckt, siehst du erst beim Aufschrauben."));
        else foreach (var part in l.ListedParts)
            box.AddChild(Ui.Label($"{Catalog.KindOf(part)} · {part.Name} · {Catalog.Describe(part)}{(l.CompleteServer ? $" · {part.ConditionPercent} %" : "")}"));
        if (l.CompleteServer) box.AddChild(Ui.Label("Kommt fertig montiert im großen Karton, ohne System. Läuft nach install-os, oder an der Werkbank ausschlachten.", Ui.Muted));
        box.AddChild(Ui.Label($"Zustand laut Verkäufer: {l.StatedCondition} %{(l.Untested ? " · UNGETESTET, für Bastler" : "")}"));
        box.AddChild(Ui.Label($"Verkäufer: {l.Seller} {Stars(l.Stars)} · {(l.PickupOnly ? "nur Abholung" : l.ExpressOffered ? "Versand: Spar, Standard, Express" : "Versand: Spar, Standard")}", Ui.Muted));
        if (!l.CompleteServer && Makers.FirstOrDefault(m => m.Prefixes.Any(p => l.Part.Name.StartsWith(p))) is { Site: not null } maker)
            box.AddChild(Link($"Datenblatt bei {maker.Name}", maker.Site));
        box.AddChild(Ui.Label($"{l.Seller}: „{l.Text}“", Ui.Muted));
        var price = Ui.Title(Ui.Euro(game.ShownPrice(l, now)), 28);
        price.AddThemeColorOverride("font_color", Ui.Orange);
        box.AddChild(price);
        box.AddChild(Ui.Label($"{(l.Kind == ListingKind.Auction ? "Auktion endet" : "Inserat läuft noch")} in {TimeLeft(l.EndsAt - now)}", Ui.Muted));
        var feedback = Feedback();

        if (l.Kind == ListingKind.Auction) AuctionBox(box, l, feedback);
        else
        {
            var buttons = new HFlowContainer();
            if (!l.PickupOnly)
            {
                buttons.AddChild(Ui.Button($"Sofort kaufen ({Ui.Euro(l.PriceEuro + Tuning.BitbasarStandardEuro)} mit Standardversand)", () =>
                {
                    var r = game.Execute(new Sim.BuyListing(l.Id));
                    Show(feedback, r, $"Gekauft! {l.Title} kommt in {Tuning.StandardDays} Tagen um 08:00. Status unter „Meine Käufe“.");
                    if (r.Ok) browser.Rerender();
                }, game.Wallet.CanBuy, "web/cart"));
                buttons.AddChild(CartButton(l));
            }
            else buttons.AddChild(Ui.Label("Nur Abholung in Wanne-Kleinschrott. Zu weit. Schade eigentlich.", Ui.Warn));
            buttons.AddChild(WatchButton(l, true));
            box.AddChild(buttons);
        }
        box.AddChild(feedback);
        body.AddChild(Ui.Card(Colors.White, box));

        if (l.Kind == ListingKind.FixedPrice && !l.PickupOnly) HaggleChat(body, l);
        SimilarListings(body, l, now);
    }

    private void AuctionBox(VBoxContainer box, Listing l, Label feedback)
    {
        var lead = game.PlayerLeads(l);
        box.AddChild(Ui.Label(l.PlayerMaxBid > 0
            ? $"Dein Höchstgebot: {Ui.Euro(l.PlayerMaxBid)} · {(lead ? "du führst" : "überboten!")}"
            : "Du hast noch nicht geboten. Der Bietagent bietet für dich bis zu deinem Höchstgebot.", lead ? Ui.Good : l.PlayerMaxBid > 0 ? Ui.Bad : Ui.Muted));
        var row = BidRow(l, feedback, $"Höchstgebot, mind. {Ui.Euro(game.ShownPrice(l) + 1)}");
        row.AddChild(WatchButton(l, true));
        box.AddChild(row);
        box.AddChild(Ui.Label($"Gewonnen wird zum zweithöchsten Gebot + 1 €, plus {Ui.Euro(Tuning.BitbasarStandardEuro)} Standardversand. Nur mit Guthaben, Bitbasar nimmt keinen Dispo.", Ui.Muted));
        BidHistory(box, l);
    }

    /// <summary>Eingabe für das Höchstgebot und „Bieten“ (Inseratseite und Ergebnisliste).</summary>
    private HBoxContainer BidRow(Listing l, Label feedback, string placeholder)
    {
        var row = new HBoxContainer();
        var input = new LineEdit { PlaceholderText = placeholder, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        void Bid()
        {
            if (!decimal.TryParse(input.Text.Replace("€", "").Trim(), System.Globalization.NumberStyles.Number, Ui.German, out var euro))
            {
                input.Clear();
                input.PlaceholderText = "Betrag in Euro, z. B. 40";
                return;
            }
            var r = game.Execute(new Sim.Bid(l.Id, euro));
            Show(feedback, r, $"Gebot steht. Du führst mit {Ui.Euro(game.ShownPrice(l))}.");
            // Erfolg zeigt die Karte selbst („du führst“); bei Fehlern bleibt der Hinweis stehen
            if (r.Ok) browser.Rerender();
        }
        input.TextSubmitted += _ => Bid();
        row.AddChild(input);
        row.AddChild(Ui.Button("Bieten", Bid, game.BidBanUntil <= game.Clock.TotalDays, "web/haggle"));
        return row;
    }

    /// <summary>Gebotsverlauf: eigene Höchstgebote und die Schritte der anderen Bieter, neueste zuerst.</summary>
    private void BidHistory(VBoxContainer box, Listing l)
    {
        var history = game.BidHistory(l);
        box.AddChild(Ui.Title($"Gebotsverlauf ({history.Count} {(history.Count == 1 ? "Gebot" : "Gebote")})", 18));
        if (history.Count == 0) box.AddChild(Ui.Label("Noch keine Gebote. Sei der Erste (oder warte auf Kevin).", Ui.Muted));
        foreach (var e in history.Take(12))
            box.AddChild(Ui.Label($"{When(e.At)} · {e.Bidder} · {(e.Mine ? $"Höchstgebot {Ui.Euro(e.Euro)}" : Ui.Euro(e.Euro))}", e.Mine ? Ui.Blue : Ui.Ink, wrap: false));
        if (history.Count > 12) box.AddChild(Ui.Label($"… und {history.Count - 12} ältere", Ui.Muted));
    }

    private void HaggleChat(VBoxContainer body, Listing l)
    {
        var chat = new VBoxContainer();
        chat.AddChild(Ui.Title($"Nachricht an {l.Seller} (optional)", 20));
        var history = HaggleChats.TryGetValue(l.Id, out var h) ? h : [];
        foreach (var (me, text) in history)
        {
            var c = Ui.Card(me ? new Color("d7f0ff") : Ui.Cream, Ui.Label(text));
            c.SizeFlagsHorizontal = me ? Control.SizeFlags.ShrinkEnd : Control.SizeFlags.ShrinkBegin;
            chat.AddChild(c);
        }
        if (!l.Haggled)
        {
            var row = new HBoxContainer();
            var offer = new LineEdit { PlaceholderText = $"Preisvorschlag, z. B. {decimal.Round(l.PriceEuro * 0.85m, 0)}", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            void Send()
            {
                if (!decimal.TryParse(offer.Text.Replace("€", "").Trim(), System.Globalization.NumberStyles.Number, Ui.German, out var euro))
                {
                    offer.PlaceholderText = "Bitte einen Betrag in Euro, z. B. 25";
                    offer.Clear();
                    return;
                }
                var result = game.Execute(new Sim.Haggle(l.Id, euro));
                if (!HaggleChats.TryGetValue(l.Id, out var list)) HaggleChats[l.Id] = list = [];
                list.Add((true, $"Hallo, würdest du es für {Ui.Euro(euro)} machen?"));
                list.Add((false, result.Value?.Message ?? result.Reason!));
                Sfx.Play("ping", -12);
                browser.Rerender();
            }
            offer.TextSubmitted += _ => Send();
            row.AddChild(offer);
            row.AddChild(Ui.Button("Preisvorschlag senden", Send, icon: "web/haggle"));
            chat.AddChild(row);
            chat.AddChild(Ui.Label("Nur ein Preisvorschlag pro Inserat. Unverschämte Gebote ärgern Verkäufer.", Ui.Muted));
        }
        else chat.AddChild(Ui.Label("Schon gefeilscht. Mehr ist nicht drin.", Ui.Muted));
        body.AddChild(Ui.Card(Colors.White, chat));
    }

    /// <summary>„Ähnliche Artikel“: gleiche Art, damit man Preise vergleichen kann (Gespür, Regel 11).</summary>
    private void SimilarListings(VBoxContainer body, Listing l, double now)
    {
        if (l.IsBundle) return;
        var kind = Catalog.KindOf(l.Part);
        var similar = game.Listings.Where(o => o != l && !o.IsBundle && Catalog.KindOf(o.Part) == kind)
            .OrderBy(o => o.Part.Name == l.Part.Name ? 0 : 1).ThenBy(o => o.EndsAt).Take(6).ToList();
        if (similar.Count == 0) return;
        body.AddChild(Ui.Title("Ähnliche Artikel", 20));
        var grid = new HFlowContainer();
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var o in similar) grid.AddChild(ListingCard(o, now));
        body.AddChild(grid);
    }

    private Sim.Servers.Server? FitTarget => game.Servers.FirstOrDefault(srv => srv.Name == _fitTarget);

    /// <summary>Auswahl „Passt zu“: eigene Server und die Werkbank (Regel 10). Gilt für Liste und Warenkorb gemeinsam.</summary>
    private Control FitPicker(string label, string none, Func<string, string>? addressFor = null)
    {
        var fitRow = new HBoxContainer();
        fitRow.AddChild(Ui.IconLabel("web/fits", label));
        var pick = new OptionButton();
        pick.AddItem(none);
        foreach (var srv in game.Servers) pick.AddItem(srv.Location == Sim.Servers.ServerLocation.Workbench ? $"Werkbank ({srv.Name})" : srv.Name);
        pick.Selected = game.Servers.ToList().FindIndex(srv => srv.Name == _fitTarget) + 1;
        pick.ItemSelected += i =>
        {
            _fitTarget = i == 0 ? null : game.Servers[(int)i - 1].Name;
            // Auf der Liste steht der Filter in der Adresse, sonst setzt ein Neuzeichnen ihn zurück
            if (addressFor is null) browser.Rerender();
            else browser.Navigate(addressFor(_fitTarget ?? ""));
        };
        fitRow.AddChild(pick);
        return fitRow;
    }

    private void BitbasarCartPage(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Dein Warenkorb bei Bitbasar", 24));
        var items = game.BitbasarCartListings;
        if (items.Count == 0)
        {
            body.AddChild(Ui.Label("Noch leer. Klick bei einem Angebot auf „In den Warenkorb“. Auktionen kommen nicht in den Warenkorb, da bietest du direkt.", Ui.Muted));
            body.AddChild(Ui.Button("Angebote ansehen", () => browser.Navigate("bitbasar.gx"), icon: "web/home"));
            return;
        }

        body.AddChild(Step(1, "Artikel prüfen"));
        body.AddChild(FitPicker("Passt das zu meinem Server?", "(nicht prüfen)"));
        var target = FitTarget;
        var conflicts = game.CartConflicts(items.SelectMany(l => l.Parts), target);

        foreach (var group in items.GroupBy(l => l.Seller))
        {
            var box = new VBoxContainer();
            box.AddChild(Ui.Label($"Paket von {group.Key}", Ui.Muted));
            foreach (var l in group)
            {
                var listing = l;
                var row = new HBoxContainer();
                var bad = conflicts.Where(c => l.Parts.Contains(c.Part)).Select(c => c.Reason).ToList();
                var info = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                info.AddChild(Link(l.Title, $"bitbasar.gx/inserat/{l.Id}"));
                if (bad.Count > 0) info.AddChild(Ui.IconLabel("web/not_fits", $"Passt nicht: {string.Join(", ", bad)}", Ui.Red));
                else if (target is not null) info.AddChild(Ui.IconLabel("web/fits", $"Passt zu {target.Name}", Ui.Good));
                row.AddChild(info);
                row.AddChild(Ui.Label(Ui.Euro(l.PriceEuro), wrap: false));
                row.AddChild(Ui.Button("Entfernen", () => { game.Execute(new Sim.RemoveListingFromCart(listing.Id)); browser.Rerender(); }));
                box.AddChild(row);
            }
            body.AddChild(Ui.Card(Colors.White, box));
        }
        if (items.Count < game.BitbasarCart.Count) body.AddChild(Ui.Label("Ein Artikel ist schon weg (Kevin war schneller). Er wird nicht berechnet.", Ui.Warn));

        body.AddChild(Step(2, "Versand wählen"));
        var sellers = items.Select(l => l.Seller).Distinct().Count();
        body.AddChild(Ui.Label(sellers == 1 ? "Ein Verkäufer, also ein Paket." : $"{sellers} Verkäufer, also {sellers} Pakete. Versand zahlst du je Paket.", Ui.Muted));
        body.AddChild(ShippingChoice(new[] { Shipping.Spar, Shipping.Standard, Shipping.Express }.Select(o =>
            (o, Ui.Euro(Sim.Game.BitbasarShippingEuro(o) * sellers), ShippingTime(o))), _bitbasarShipping, o => _bitbasarShipping = o));
        if (_bitbasarShipping == Shipping.Express && items.GroupBy(l => l.Seller).Any(g => Sim.Game.SellerShipping(g, Shipping.Express) != Shipping.Express))
            body.AddChild(Ui.Label("Nicht jeder Verkäufer bietet Express. Die schicken Standard (und berechnen auch nur Standard).", Ui.Warn));

        body.AddChild(Step(3, "Bezahlen"));
        var feedback = Feedback();
        var pay = new VBoxContainer();
        pay.AddChild(Total(game.BitbasarCartItemsEuro, game.BitbasarCartShippingEuro(_bitbasarShipping)));
        pay.AddChild(Ui.Button("Jetzt kaufen", () =>
        {
            var r = game.Execute(new Sim.CheckoutBitbasar(_bitbasarShipping));
            Show(feedback, r, r.Reason ?? "Bezahlt!");
            if (r.Ok) browser.Navigate("bitbasar.gx/kaeufe");
        }, game.Wallet.CanBuy, "web/cart"));
        pay.AddChild(feedback);
        body.AddChild(Ui.Card(Colors.White, pay));
    }

    private static string ShippingName(Shipping s) => s switch
    {
        Shipping.Spar => "Sparversand",
        Shipping.Express => "Express",
        Shipping.Courier => "Kurier „Blitzbote“",
        _ => "Standard",
    };

    private static string ShippingTime(Shipping s) => s switch
    {
        Shipping.Spar => $"{Tuning.SparMinDays}–{Tuning.SparMaxDays} Tage, Karton manchmal eingedellt",
        Shipping.Express => "morgen 08:00",
        _ => $"in {Tuning.StandardDays} Tagen 08:00",
    };

    private void Watchlist(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Merkliste", 22));
        foreach (var w in game.Watchlist.ToList())
        {
            var item = w;
            var row = new HBoxContainer();
            var live = game.FindListing(w.ListingId);
            row.AddChild(live is null
                ? Ui.Label($"{w.Title} · {Ui.Euro(w.Price)} · nicht mehr verfügbar", Ui.Muted, wrap: false)
                : Link($"{w.Title} · {Ui.Euro(game.ShownPrice(live))} · noch {TimeLeft(live.EndsAt - game.Clock.TotalDays)}", $"bitbasar.gx/inserat/{w.ListingId}"));
            row.AddChild(Ui.Button("entfernen", () => { game.Execute(new Sim.RemoveWatch(item.ListingId)); browser.Rerender(); }));
            body.AddChild(row);
        }
        if (game.Watchlist.Count == 0) body.AddChild(Ui.Label("Noch nichts gemerkt. Endet eine gemerkte Auktion bald, sagt Bitbasar Bescheid.", Ui.Muted));
    }

    private void SavedSearches(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Gespeicherte Suchen", 22));
        body.AddChild(Ui.Label("Kommt ein neues Inserat, das passt, gibt's eine Benachrichtigung.", Ui.Muted));
        foreach (var q in game.SavedSearches.ToList())
        {
            var query = q;
            var row = new HBoxContainer();
            row.AddChild(Link($"„{q}“ · {game.Listings.Count(l => MatchesQuery(l, q.ToLowerInvariant()))} Treffer", ListAddress("alle", "neu", "alle", 1, q)));
            row.AddChild(Ui.Button("entfernen", () => { game.Execute(new Sim.RemoveSearch(query)); browser.Rerender(); }));
            body.AddChild(row);
        }
        if (game.SavedSearches.Count == 0) body.AddChild(Ui.Label("Noch keine. Such etwas und klick auf „Suche speichern“.", Ui.Muted));
    }

    /// <summary>„Meine Käufe“: Pakete beider Shops als Karten mit Fortschritt, Ankunft und Storno (Regel 12).</summary>
    private void MyPurchases(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Meine Käufe", 24));
        body.AddChild(Ui.Label("Bitbasar, Blechbude und Packpferd zusammen. Zugestellte Pakete stehen als Karton vor dem Tor, die Teile liegen schon im Lager.", Ui.Muted));
        var now = game.Clock.TotalDays;
        var feedback = Feedback();
        body.AddChild(feedback);
        var open = game.Parcels.Where(p => !p.Delivered && !p.Cancelled).OrderBy(p => p.ArriveAt).ToList();
        var done = game.Parcels.Where(p => p.Delivered || p.Cancelled).Reverse().Take(15).ToList();

        body.AddChild(Ui.Title($"Unterwegs ({open.Count})", 20));
        if (open.Count == 0) body.AddChild(Ui.Label("Gerade nichts unterwegs.", Ui.Muted));
        foreach (var p in open) body.AddChild(ParcelCard(p, now, feedback));
        if (done.Count == 0) return;
        body.AddChild(Ui.Title("Erledigt", 20));
        foreach (var p in done) body.AddChild(ParcelCard(p, now, feedback));
    }

    private static readonly string[] ParcelSteps = ["bestellt", "verschickt", "unterwegs", "zugestellt"];

    private Control ParcelCard(Parcel p, double now, Label feedback)
    {
        var box = new VBoxContainer();
        var head = new HBoxContainer();
        var title = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        title.AddChild(Ui.Title(p.Title, 20));
        title.AddChild(Ui.Label($"{(p.Shop switch { Shop.Blechbude => "Blechbude", Shop.Packpferd => "Packpferd", _ => $"Bitbasar · {p.From}" })}{(p.FromAuction ? " · Auktion" : "")} · {ShippingName(p.Shipping)}", Ui.Muted));
        head.AddChild(title);
        head.AddChild(Ui.Title(Ui.Euro(p.ItemsEuro + p.ShippingEuro), 20));
        box.AddChild(head);
        if (p.CompleteServer) box.AddChild(Ui.Label("Großer Karton: ein ganzer Server", Ui.Muted));
        else if (p.Parts.Count > 1) box.AddChild(Ui.Label(string.Join(", ", p.Parts.Select(x => x.Name)), Ui.Muted));

        if (p.Cancelled)
        {
            box.AddChild(Ui.Label("Storniert. Das Geld ist zurück.", Ui.Muted));
            return Ui.Card(new Color("eeeeee"), box);
        }

        // Fortschritt: ● erledigte Schritte grün, aktueller fett, offene grau
        var step = (int)p.StatusAt(now);
        var track = new HBoxContainer();
        track.AddThemeConstantOverride("separation", 6);
        for (var i = 0; i < ParcelSteps.Length; i++)
        {
            if (i > 0) track.AddChild(Ui.Label("───", i <= step ? Ui.Good : Ui.Muted, wrap: false));
            track.AddChild(Ui.Label($"{(i <= step ? "●" : "○")} {ParcelSteps[i]}", i <= step ? Ui.Good : Ui.Muted, wrap: false));
        }
        box.AddChild(track);

        var broken = p.Parts.Any(x => x.IsBroken);
        var line = p.Delivered
            ? broken ? "Zugestellt. Leider ist ein Teil tot („ungetestet“ halt)." : $"Zugestellt. Liegt im Lager{(p.Dented ? " (Karton eingedellt, Teil −5 %)" : "")}."
            : $"Kommt {When(p.ArriveAt)}";
        var big = Ui.Title(line, p.Delivered ? 18 : 22);
        big.AddThemeColorOverride("font_color", p.Delivered ? (broken ? Ui.Red : Ui.Green) : Ui.Orange);
        box.AddChild(big);

        if (!p.Delivered && !p.FromAuction && now < p.ShipAt)
        {
            var parcel = p;
            box.AddChild(Ui.Button($"Stornieren (noch {TimeLeft(p.ShipAt - now)} möglich)", () => { Show(feedback, game.Execute(new Sim.CancelParcel(parcel.Id)), "Storniert. Das Geld ist zurück."); browser.Rerender(); }));
        }
        return Ui.Card(p.Delivered ? new Color("f2fbf4") : Colors.White, box);
    }

    private string When(double at)
    {
        var minutes = (long)Math.Round(at * 24 * 60); // runden, sonst wird aus 08:00 schnell 07:59
        var day = (int)(minutes / (24 * 60)) + 1;
        var dayText = day == game.Clock.Day ? "heute" : day == game.Clock.Day + 1 ? "morgen" : $"Tag {day}";
        return $"{dayText} {minutes / 60 % 24:00}:{minutes % 60:00}";
    }

    private void SellPage(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Aus dem Lager verkaufen", 22));
        body.AddChild(Ui.Label("50 % vom Grundpreis × Zustand. Kaputtes nimmt nur Schrotti (Wertstoffhof, kostet was).", Ui.Muted));
        var feedback = Feedback();
        body.AddChild(feedback);
        foreach (var part in game.Inventory.ToList())
        {
            var p = part;
            body.AddChild(p.IsBroken
                ? Ui.Button($"{p.Name} · KAPUTT · Schrotti nimmt es für {Ui.Euro(Tuning.DisposalEuro)}",
                    () => { Show(feedback, game.Execute(new Sim.DisposePart(p.Id)), $"{p.Name} ist entsorgt. Schrotti: „Ruhe in Frieden.“"); browser.Rerender(); })
                : Ui.Button($"{p.Name} · Zustand {p.ConditionPercent} % · verkaufen für {Ui.Euro(Sim.Game.SellPrice(p))}",
                    () => { Show(feedback, game.Execute(new Sim.SellPart(p.Id)), $"{p.Name} verkauft."); browser.Rerender(); }));
        }
        if (game.Inventory.Count == 0) body.AddChild(Ui.Label("Das Lager ist leer.", Ui.Muted));
    }

    private void EquipmentList(VBoxContainer body, string shop)
    {
        var feedback = Feedback();
        body.AddChild(feedback);
        foreach (var offer in Sim.Game.EquipmentOffers.Where(o => o.Shop == shop))
        {
            var o = offer;
            var box = new VBoxContainer();
            if (Models.Photo(o.Item) is { } photo) box.AddChild(Ui.PhotoRect(photo, 160, UsedScenes[(int)o.Item % UsedScenes.Length]));
            box.AddChild(Ui.Title(o.Name, 18));
            box.AddChild(Ui.Label(o.Description));
            var owned = game.Owns(o.Item);
            box.AddChild(Ui.Button(owned ? "hast du" : $"Kaufen · {Ui.Euro(o.PriceEuro)}",
                () => { Show(feedback, game.Execute(new Sim.BuyEquipment(o.Item)), $"{o.Name} gehört jetzt dir."); browser.Rerender(); }, !owned && game.Wallet.CanBuy, owned ? "state/ok" : "web/cart"));
            body.AddChild(Ui.Card(Colors.White, box));
        }
    }

    // ---------- Packpferd (Gebrauchtmarkt Regel 14): alles zum Listenpreis, 1-Klick ----------

    private Control Packpferd(string path)
    {
        var body = Body(new Color("fdf3e3"), Header("Packpferd", "Alles. Neu. Zum Listenpreis. Übermorgen da. Wiehern inklusive.", new Color("3b2a1e"), new Color("ffb347")));
        var kinds = Sim.Game.PackpferdOffers.Select(e => e.Kind).Distinct().ToList();
        var tabs = new HFlowContainer();
        tabs.AddChild(Ui.Button("Meine Käufe", () => browser.Navigate("packpferd.gx/kaeufe"), icon: "web/cart"));
        foreach (var kind in kinds)
        {
            var k = kind;
            tabs.AddChild(Ui.Button(k, () => browser.Navigate("packpferd.gx/" + Uri.EscapeDataString(k)), path != Uri.EscapeDataString(k) && path != k));
        }
        body.AddChild(tabs);
        body.AddChild(MoneyHint());
        if (path == "kaeufe")
        {
            MyPurchases(body);
            return body.GetParent().GetParent<Control>();
        }
        var shown = Uri.UnescapeDataString(path) is { Length: > 0 } wanted && kinds.Contains(wanted) ? wanted : kinds[0];
        var feedback = Feedback();
        body.AddChild(feedback);
        body.AddChild(Ui.Label($"Versand: übermorgen 08:00, ab {Ui.Euro(Tuning.PackpferdFreeFromEuro)} gratis, sonst {Ui.Euro(Tuning.PackpferdStandardEuro)}. „Galopp“ morgen 08:00 für {Ui.Euro(Tuning.PackpferdGallopEuro)}. Billiger geht's auf bitbasar.gx, schneller bei der Blechbude.", Ui.Muted));
        body.AddChild(Ui.Title(shown, 22));
        foreach (var entry in Sim.Game.PackpferdOffers.Where(e => e.Kind == shown).OrderBy(Catalog.ListPrice))
        {
            var e = entry;
            var row = new HBoxContainer();
            row.AddChild(Ui.PhotoRect(Models.Photo(e.Create(100)), 96));
            var info = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            info.AddChild(Ui.Label(e.Name, wrap: false));
            info.AddChild(Ui.Label($"{Catalog.Describe(e.Create(100))} · ★★★★☆ ({(e.Name.Length * 137) % 900 + 12} Bewertungen)", Ui.Muted, wrap: false));
            row.AddChild(info);
            row.AddChild(Ui.Title(Ui.Euro(Catalog.ListPrice(e)), 18));
            var buttons = new VBoxContainer();
            buttons.AddChild(Ui.Button("Jetzt kaufen mit 1-Klick", () => { Show(feedback, game.Execute(new Sim.BuyPackpferd(e.Name)), $"Bestellt: {e.Name}. Kommt übermorgen."); Sfx.Play("ding", -14); }, game.Wallet.CanBuy, "web/cart"));
            buttons.AddChild(Ui.Button("Galopp: morgen da", () => { Show(feedback, game.Execute(new Sim.BuyPackpferd(e.Name, Gallop: true)), $"Galopp! {e.Name} kommt morgen."); Sfx.Play("ding", -14); }, game.Wallet.CanBuy, "web/cart_add"));
            row.AddChild(buttons);
            body.AddChild(Ui.Card(Colors.White, row));
        }
        return body.GetParent().GetParent<Control>();
    }

    // ---------- Blechbude ----------

    private Control Blechbude(string path)
    {
        var body = Body(new Color("e8edf2"), Header("Blechbude", "Neuware, Werkzeug, Kram. Alles 100 %. Versand oder Blitzbote.", new Color("4a5568"), Ui.Paper));
        body.AddChild(ShopBar(Shop.Blechbude));
        body.AddChild(MoneyHint());
        if (path == "warenkorb") BlechbudeCartPage(body);
        else if (path == "kaeufe") MyPurchases(body);
        else BlechbudeShop(body);
        return body.GetParent().GetParent<Control>();
    }

    private void BlechbudeShop(VBoxContainer body)
    {
        var feedback = Feedback();
        body.AddChild(feedback);
        body.AddChild(Ui.Title("Neuware (Teile, kommen per Versand)", 22));
        if (!game.DealerOpen)
            body.AddChild(Ui.Label($"Teile verkauft die Blechbude erst ab Ruf {Tuning.ReputationDealer} an dich. Dein Ruf: {game.Reputation.Value}. Werkzeug gibt's für jeden.", Ui.Muted));
        var kits = game.DealerKits;
        if (kits.Count > 0)
        {
            body.AddChild(Ui.Label("Bausätze: ein kompletter Server, alles passt zusammen. Für alle, die keine Lust auf Sockel-Kunde haben.", Ui.Muted));
            foreach (var kit in kits)
            {
                var k = kit;
                var row = new HBoxContainer();
                row.AddChild(Ui.PhotoRect(Models.Photo(k.Parts.Select(e => e.Create(100)).ToList(), assembled: true), 96));
                var info = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                info.AddChild(Ui.Label(k.Name, wrap: false));
                info.AddChild(Ui.Label(string.Join(" · ", k.Parts.Select(e => e.Name)), Ui.Muted));
                row.AddChild(info);
                row.AddChild(Ui.Title(Ui.Euro(Sim.Game.DealerKitPrice(k)), 18));
                row.AddChild(Ui.Button("Bausatz in den Warenkorb", () => { game.Execute(new Sim.AddDealerKitToCart(k.Name)); Sfx.Play("ding", -14); browser.Rerender(); }, icon: "web/cart_add"));
                body.AddChild(Ui.Card(new Color("fff8e1"), row));
            }
        }
        foreach (var entry in game.DealerOffers)
        {
            var e = entry;
            var row = new HBoxContainer();
            row.AddChild(Ui.PhotoRect(Models.Photo(e.Create(100)), 96));
            var info = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            info.AddChild(Ui.Label($"{e.Name}", wrap: false));
            info.AddChild(Ui.Label($"{e.Kind} · {Catalog.Describe(e.Create(100))}", Ui.Muted, wrap: false));
            row.AddChild(info);
            row.AddChild(Ui.Title(Ui.Euro(Sim.Game.DealerPrice(e)), 18));
            var inCart = game.BlechbudeCart.Count(n => n == e.Name);
            row.AddChild(Ui.Button(inCart > 0 ? $"Noch eins ({inCart} im Korb)" : "In den Warenkorb",
                () => { game.Execute(new Sim.AddDealerItemToCart(e.Name)); Sfx.Play("ding", -14); browser.Rerender(); }, icon: inCart > 0 ? "state/ok" : "web/cart_add"));
            body.AddChild(Ui.Card(Colors.White, row));
        }

        body.AddChild(Ui.Title("Werkzeug & Garage (gleich zum Mitnehmen, kein Versand)", 22));
        foreach (var offer in Sim.Game.EquipmentOffers.Where(o => o.Shop == "blechbude"))
        {
            var o = offer;
            var box = new HBoxContainer();
            if (Models.Photo(o.Item) is { } photo) box.AddChild(Ui.PhotoRect(photo, 72));
            var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            text.AddChild(Ui.Label($"{o.Name} · {Ui.Euro(o.PriceEuro)}"));
            text.AddChild(Ui.Label(o.Description, Ui.Muted));
            box.AddChild(text);
            var owned = game.Owns(o.Item);
            box.AddChild(Ui.Button(owned ? "hast du" : "Sofort kaufen", () => { Show(feedback, game.Execute(new Sim.BuyEquipment(o.Item)), $"{o.Name} gehört jetzt dir."); browser.Rerender(); },
                !owned && game.Wallet.CanBuy, owned ? "state/ok" : "web/cart"));
            body.AddChild(Ui.Card(Colors.White, box));
        }
    }

    private void BlechbudeCartPage(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Dein Warenkorb bei der Blechbude", 24));
        if (game.BlechbudeCart.Count == 0)
        {
            body.AddChild(Ui.Label("Noch leer. Neuware legst du im Sortiment mit „In den Warenkorb“ hier rein.", Ui.Muted));
            body.AddChild(Ui.Button("Zum Sortiment", () => browser.Navigate("blechbude.gx"), icon: "web/home"));
            return;
        }
        body.AddChild(Step(1, "Artikel prüfen"));
        var list = new VBoxContainer();
        foreach (var group in game.BlechbudeCart.GroupBy(n => n))
        {
            var row = new HBoxContainer();
            row.AddChild(Ui.Label($"{group.Count()} × {group.Key}", wrap: false));
            row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            row.AddChild(Ui.Label(Ui.Euro(PriceOf(group.Key) * group.Count()), wrap: false));
            var n = group.Key;
            row.AddChild(Ui.Button("Eins weniger", () => { game.Execute(new Sim.RemoveDealerItemFromCart(n)); browser.Rerender(); }));
            list.AddChild(row);
        }
        body.AddChild(Ui.Card(Colors.White, list));

        body.AddChild(Step(2, "Versand wählen"));
        var items = game.BlechbudeCartItemsEuro;
        body.AddChild(ShippingChoice(new[] { Shipping.Standard, Shipping.Express, Shipping.Courier }.Select(o =>
        {
            var fee = game.BlechbudeShippingEuro(o, items);
            return (o, fee == 0 ? "gratis" : Ui.Euro(fee), $"kommt {When(game.BlechbudeArrival(o, game.Clock.TotalDays))}");
        }), _blechbudeShipping, o => _blechbudeShipping = o));
        body.AddChild(Ui.Label($"Standard ist ab {Ui.Euro(Tuning.BlechbudeFreeFromEuro)} gratis. Express bis {Tuning.ExpressOrderBeforeHour:0} Uhr bestellt kommt heute {Tuning.ExpressArriveHour:0}:00. Der Blitzbote klingelt in 2 Stunden.", Ui.Muted));

        body.AddChild(Step(3, "Bezahlen"));
        var feedback = Feedback();
        var pay = new VBoxContainer();
        pay.AddChild(Total(items, game.BlechbudeShippingEuro(_blechbudeShipping, items)));
        pay.AddChild(Ui.Button("Jetzt kaufen", () =>
        {
            var r = game.Execute(new Sim.CheckoutBlechbude(_blechbudeShipping));
            Show(feedback, r, "Bezahlt!");
            if (r.Ok) browser.Navigate("blechbude.gx/kaeufe");
        }, game.Wallet.CanBuy, "web/cart"));
        pay.AddChild(feedback);
        body.AddChild(Ui.Card(Colors.White, pay));
    }

    private static decimal PriceOf(string name) => Catalog.Find(name) is { } e ? Sim.Game.DealerPrice(e) : 0;

    // ---------- Sparschwein ----------

    private static readonly Color BankBlue = new("1f3a68");

    /// <summary>Bank „Sparschwein“ (docs/features/bank/design.md): Konto mit Tagesabrechnungen und Umsätzen, Kredit mit Rechner.</summary>
    private Control Bank(string path, string address)
    {
        var body = Body(new Color("eaf1fb"), Header("Sparschwein Bank", "Seriös seit dem letzten Quartal.", BankBlue, Ui.Paper));
        var tabs = new HFlowContainer();
        tabs.AddChild(Ui.Button("Konto", () => browser.Navigate("sparschwein.gx"), path != ""));
        tabs.AddChild(Ui.Button("Kredit", () => browser.Navigate("sparschwein.gx/kredit"), path != "kredit"));
        body.AddChild(tabs);
        var balance = Ui.Title($"Kontostand: {Ui.Euro(game.Wallet.Balance)}", 26);
        balance.AddThemeColorOverride("font_color", game.Wallet.Balance < 0 ? Ui.Red : BankBlue);
        body.AddChild(balance);
        body.AddChild(Ui.Label($"Dispo bis {Ui.Euro(Tuning.OverdraftLimitEuro)}, darunter keine Käufe. Im Minus kosten jede Nacht {Tuning.OverdraftInterestPerDay * 100:0.0} % Dispozinsen.", Ui.Muted));
        if (path == "kredit") BankLoan(body, address);
        else BankAccount(body);
        return body.GetParent().GetParent<Control>();
    }

    private void BankAccount(VBoxContainer body)
    {
        if (game.Loans.Count > 0)
        {
            body.AddChild(Ui.Title("Laufende Kredite", 20));
            foreach (var loan in game.Loans)
            {
                var l = loan;
                var box = new VBoxContainer();
                box.AddChild(Ui.Label($"Kredit {l.Id}: {Ui.Euro(l.Amount)} auf {l.Weeks} Woche(n), Zinsen {Ui.Euro(l.Interest)} · Tagesrate {Ui.Euro(l.DailyRate)} · noch {l.DaysLeft} Raten"
                    + (l.Overdue > 0 ? $" · ÜBERFÄLLIG {Ui.Euro(l.Overdue)}" : ""), l.Overdue > 0 ? Ui.Red : null));
                box.AddChild(Ui.Button($"Zurückzahlen: {Ui.Euro(l.PayoffEuro)} (Restzinsen entfallen)", () =>
                {
                    var r = game.Execute(new Sim.RepayLoan(l.Id));
                    browser.Navigate("sparschwein.gx");
                    if (!r.Ok) Sfx.Play("beep", -14);
                }, game.Wallet.Balance - l.PayoffEuro >= Tuning.OverdraftLimitEuro));
                body.AddChild(Ui.Card(Colors.White, box));
            }
        }

        body.AddChild(Ui.Title("Tagesabrechnungen", 20));
        if (game.DailyStatements.Count == 0) body.AddChild(Ui.Label("Die erste kommt heute um Mitternacht.", Ui.Muted));
        foreach (var d in game.DailyStatements.Reverse())
        {
            var box = new VBoxContainer();
            box.AddChild(Ui.Label($"Tag {d.Day}: {Ui.Euro(d.Net)}", d.Net < 0 ? Ui.Red : Ui.Green, wrap: false));
            var lines = d.Customers.Select(c => $"{c.Customer} {Ui.Euro(c.Amount)}").ToList();
            lines.Add($"Strom {Ui.Euro(-d.Electricity)}");
            if (d.LoanRates > 0) lines.Add($"Raten {Ui.Euro(-d.LoanRates)}");
            if (d.LateFees > 0) lines.Add($"Mahngebühr {Ui.Euro(-d.LateFees)}");
            if (d.OverdraftInterest > 0) lines.Add($"Dispozinsen {Ui.Euro(-d.OverdraftInterest)}");
            box.AddChild(Ui.Label(string.Join(" · ", lines), Ui.Muted));
            body.AddChild(Ui.Card(Colors.White, box));
        }
        if (game.LastStatement is { } s)
            body.AddChild(Ui.Card(Colors.White, Ui.Label(
                $"Wochenbericht {s.Week}\nEinnahmen {Ui.Euro(s.Income)} · Gutschriften {Ui.Euro(-s.SlaCredits)} · Strom {Ui.Euro(-s.Electricity)}\nNetto {Ui.Euro(s.Net)} · Ruf {s.ReputationChange:+0;-0;0}")));

        body.AddChild(Ui.Title("Umsätze der letzten 7 Tage", 20));
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 24);
        foreach (var t in game.Wallet.Transactions.Reverse().Where(t => t.Day > game.Clock.Day - 7))
        {
            grid.AddChild(Ui.Label($"Tag {t.Day}", Ui.Muted, wrap: false));
            grid.AddChild(Ui.Label(t.Text, wrap: false));
            grid.AddChild(Ui.Label(Ui.Euro(t.Amount), t.Amount < 0 ? Ui.Red : Ui.Green, wrap: false));
        }
        body.AddChild(grid);
        if (game.Wallet.Transactions.Count == 0) body.AddChild(Ui.Label("Noch keine Umsätze.", Ui.Muted));
    }

    private void BankLoan(VBoxContainer body, string address)
    {
        var free = Math.Max(0, game.CreditLimit - game.OpenLoanAmount);
        var amount = decimal.TryParse(Param(address, "betrag"), out var a) ? Math.Clamp(a, Tuning.LoanStepEuro, Math.Max(Tuning.LoanStepEuro, free)) : Math.Min(500, Math.Max(Tuning.LoanStepEuro, free));
        amount = Math.Floor(amount / Tuning.LoanStepEuro) * Tuning.LoanStepEuro;
        var weeks = int.TryParse(Param(address, "wochen"), out var w) && Tuning.LoanWeeks.Contains(w) ? w : 2;
        string Url(decimal am, int wk) => $"sparschwein.gx/kredit?betrag={am:0}&wochen={wk}";

        var score = string.Concat(Enumerable.Repeat("🐷", game.PiggyScore)) + new string('·', 5 - game.PiggyScore);
        body.AddChild(Ui.Card(Colors.White, Ui.Label($"Ihr Schweinchen-Score: {score} ({game.PiggyScore} von 5 Ferkeln)\n" +
            $"Kreditrahmen bei Ruf {game.Reputation.Value}: {Ui.Euro(game.CreditLimit)}, davon offen {Ui.Euro(game.OpenLoanAmount)}. Höchstens {Tuning.MaxLoans} Kredite gleichzeitig." +
            (game.LoansBlocked ? $"\nGESPERRT: {game.MissedLoanRates} geplatzte Raten. Erst alles zurückzahlen." : ""), game.LoansBlocked ? Ui.Red : null)));

        var row = new HFlowContainer();
        row.AddChild(Ui.Label("Betrag:", wrap: false));
        row.AddChild(Ui.Button("−50", () => browser.Navigate(Url(amount - Tuning.LoanStepEuro, weeks)), amount > Tuning.LoanStepEuro));
        row.AddChild(Ui.Label(Ui.Euro(amount), BankBlue, wrap: false));
        row.AddChild(Ui.Button("+50", () => browser.Navigate(Url(amount + Tuning.LoanStepEuro, weeks)), amount + Tuning.LoanStepEuro <= free));
        row.AddChild(Ui.Label("   Laufzeit:", wrap: false));
        foreach (var wk in Tuning.LoanWeeks)
        {
            var x = wk;
            row.AddChild(Ui.Button($"{x} Woche{(x > 1 ? "n" : "")}", () => browser.Navigate(Url(amount, x)), x != weeks));
        }
        body.AddChild(row);

        var interest = Sim.Game.LoanInterest(amount, weeks);
        var days = weeks * Tuning.DaysPerWeek;
        body.AddChild(Ui.Card(Colors.White, Ui.Label(
            $"Tagesrate {Ui.Euro(decimal.Round((amount + interest) / days, 2))} ({days} Raten, jede Nacht um 00:00)\n" +
            $"Zinsen gesamt {Ui.Euro(interest)} ({Tuning.LoanInterestPerWeek * 100:0} % pro Woche) · Rückzahlung gesamt {Ui.Euro(amount + interest)}\n" +
            "Früher zurückzahlen geht jederzeit, die restlichen Zinsen entfallen. Platzt eine Rate, kostet das " + Ui.Euro(Tuning.LoanLateFeeEuro) + " Mahngebühr.")));

        var check = game.CanTakeLoan(amount, weeks);
        var status = Ui.Label(check.Ok ? "" : check.Reason!, check.Ok ? Ui.Muted : Ui.Red);
        var take = Ui.Button($"Kredit aufnehmen: {Ui.Euro(amount)}", () => { }, check.Ok);
        var confirming = false;
        take.Pressed += () =>
        {
            if (!confirming)
            {
                confirming = true;
                take.Text = $"Sicher? {Ui.Euro(amount + interest)} zurückzahlen. Klick zum Bestätigen";
                return;
            }
            take.Disabled = true;
            // Bonitätsprüfung (Bank Regel 8): nur Show, das Ergebnis steht schon fest
            var steps = new[] { "Prüfe Bonität …", "Prüfe Kaffeekonsum …", "Frage das Schwein …", "Genehmigt!" };
            for (var i = 0; i < steps.Length; i++)
            {
                var text = steps[i];
                var last = i == steps.Length - 1;
                body.GetTree().CreateTimer(0.6 * i).Timeout += () =>
                {
                    if (!GodotObject.IsInstanceValid(status)) return;
                    status.Text = text;
                    if (!last) return;
                    var r = game.Execute(new Sim.TakeLoan(amount, weeks));
                    status.Text = r.Ok ? r.Reason ?? text : r.Reason!;
                    browser.Navigate("sparschwein.gx");
                };
            }
        };
        body.AddChild(take);
        body.AddChild(status);
    }

    // ---------- nebenher ----------

    private Control SideJobs(string path)
    {
        var body = Body(new Color("eafbe7"), Header("nebenher", "Kleine Jobs für zwischendurch. Einer pro Tag, dauert ein paar Stunden.", Ui.Green, Ui.Paper));
        if (path.StartsWith("job/"))
        {
            var id = path["job/".Length..];
            var job = game.SideJobOffers.FirstOrDefault(j => j.Id == id);
            if (job is null)
            {
                body.AddChild(Ui.Label("Den Job gibt's heute nicht (mehr).", Ui.Muted));
                return body.GetParent().GetParent<Control>();
            }
            body.AddChild(Ui.Title(job.Title, 24));
            body.AddChild(Ui.Label($"{Ui.Euro(job.Pay)}{(job.Extra.Length > 0 ? " · " + job.Extra : "")}", Ui.Muted));
            body.AddChild(Ui.Card(Colors.White, Ui.Label(job.Scene)));
            var result = Ui.Label("");
            body.AddChild(result);
            for (var i = 0; i < job.Answers.Count; i++)
            {
                var index = i;
                body.AddChild(Ui.Button(job.Answers[i].Text, () =>
                {
                    var r = game.Execute(new Sim.DoSideJob(job.Id, index));
                    result.Text = r.Ok ? $"{r.Value!.Text}\n+{Ui.Euro(r.Value.Pay)} · Es ist jetzt {(int)game.HourOfDay:00}:{(int)(game.HourOfDay % 1 * 60):00}." : r.Reason!;
                    result.Modulate = r.Ok ? Ui.Good : Ui.Bad;
                    Sfx.Play(r.Ok ? "ding" : "beep", -12);
                }, !game.SideJobDoneToday));
            }
            return body.GetParent().GetParent<Control>();
        }
        if (game.SideJobDoneToday) body.AddChild(Ui.Card(Ui.Yellow, Ui.Label("Für heute hast du schon gejobbt. Morgen gibt's neue.")));
        foreach (var job in game.SideJobOffers)
        {
            var box = new VBoxContainer();
            box.AddChild(Link(job.Title, $"nebenher.gx/job/{job.Id}"));
            box.AddChild(Ui.Label($"{Ui.Euro(job.Pay)}{(job.Extra.Length > 0 ? " · " + job.Extra : "")} · dauert {Tuning.SideJobDays * 24:0} Std.", Ui.Muted));
            body.AddChild(Ui.Card(Colors.White, box));
        }
        return body.GetParent().GetParent<Control>();
    }

    // ---------- Nerdpedia ----------

    private Control Nerdpedia(string path)
    {
        var body = Body(Colors.White);
        var logo = Ui.Title("Nerdpedia", 30);
        logo.AddThemeFontOverride("font", Ui.Mono);
        body.AddChild(logo);
        body.AddChild(Ui.Label("Das freie Lexikon, das jeder bearbeiten darf, der root ist.", Ui.Muted));
        var article = Articles.FirstOrDefault(a => a.Id == path);
        if (article.Id is not null)
        {
            body.AddChild(Ui.Title(article.Title, 24));
            body.AddChild(Ui.Label(article.Text));
            body.AddChild(Link("← alle Artikel", "nerdpedia.gx"));
        }
        else
            foreach (var a in Articles) body.AddChild(Link(a.Title, $"nerdpedia.gx/{a.Id}"));
        return body.GetParent().GetParent<Control>();
    }

    // ---------- Hersteller ----------

    private Control MakerPage((string Site, string Name, string Builds, string Slogan, Color Color, string[] Prefixes) maker)
    {
        var body = Body(Colors.White, Header(maker.Name, $"„{maker.Slogan}“ · {maker.Builds}", maker.Color, Colors.White));
        body.AddChild(Ui.Title("Datenblätter", 20));
        var entries = Catalog.All.Concat(NetworkCatalog.Entries).Where(e => maker.Prefixes.Any(p => e.Name.StartsWith(p))).ToList();
        foreach (var e in entries)
            body.AddChild(Ui.Card(Colors.White, Ui.Label($"{e.Name} · {e.Kind} · {Catalog.Describe(e.Create(100))} · " +
                $"Stufe {(e.Create(100) is NetworkDevice n ? n.Model.Stage : Catalog.StageOf(e.Tier))} · UVP {Ui.Euro(Catalog.ListPrice(e))}")));
        if (entries.Count == 0) body.AddChild(Ui.Label("Unsere Produkte gibt es erst in größeren Hallen. Komm wieder, wenn du groß bist.", Ui.Muted));
        return body.GetParent().GetParent<Control>();
    }

    // ---------- Wetter ----------

    private Control Weather()
    {
        var body = Body(new Color("dff3ff"), Header("Wetter", "Vorhersage für die Garage und Umgebung", Ui.Blue, Ui.Paper));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        foreach (var f in game.Forecast3Days())
        {
            var box = new VBoxContainer { CustomMinimumSize = new Vector2(200, 0) };
            box.AddChild(Ui.Title($"Tag {f.Day}", 20));
            box.AddChild(Ui.Title(f.Sky, 36));
            box.AddChild(Ui.Label($"{f.Celsius:0} °C draußen"));
            box.AddChild(Ui.Label(f.Comment, Ui.Muted));
            row.AddChild(Ui.Card(Colors.White, box));
        }
        body.AddChild(row);
        body.AddChild(Ui.Label($"In der Garage gerade: {game.RoomCelsius:0.0} °C. Die Server sind das eigentliche Wetter.", Ui.Muted));
        return body.GetParent().GetParent<Control>();
    }

    // ---------- Firmenseite ----------

    private Control CompanyPage()
    {
        var body = Body(new Color("fff8ee"), Header(game.CompanyName, "Hosting aus Leidenschaft und einer Garage", Ui.Yellow, Ui.Ink));
        body.AddChild(Ui.Label($"Ruf: {game.Reputation.Value} / 100 · {game.Servers.Count(s => s.IsUp)} Server online · {game.Contracts.Count(c => c.Status == Sim.Customers.ContractStatus.Active)} zufriedene Kunden (meistens)"));
        body.AddChild(Ui.Title("Unser Angebot", 20));
        foreach (var p in Sim.Customers.Product.AvailableAt(game.Reputation.Value))
            body.AddChild(Ui.Label($"• {p.Name}: {p.NeedsText} · {p.PriceText} · SLA {p.SlaPercent} %"));
        body.AddChild(Ui.Label("Den Firmennamen änderst du in den Einstellungen.", Ui.Muted));
        return body.GetParent().GetParent<Control>();
    }

    // ---------- Verlauf und 404 ----------

    private Control HistoryPage()
    {
        var body = Body(Colors.White, Ui.Title("Verlauf", 26));
        foreach (var a in BrowserApp.History.AsEnumerable().Reverse()) body.AddChild(Link(a, a));
        if (BrowserApp.History.Count == 0) body.AddChild(Ui.Label("Leer. So unschuldig.", Ui.Muted));
        return body.GetParent().GetParent<Control>();
    }

    private Control NotFound(string address)
    {
        var body = Body(new Color("fde8e8"));
        body.AddChild(Ui.Title("404", 80));
        body.AddChild(Ui.Title("Dieses Internet gibt es nicht. Noch nicht.", 24));
        body.AddChild(Ui.Label($"„{address}“ wurde nicht gefunden. Vielleicht ist es DNS.", Ui.Muted));
        body.AddChild(Link("Zurück zu Findefix", "findefix.gx"));
        return body.GetParent().GetParent<Control>();
    }
}
