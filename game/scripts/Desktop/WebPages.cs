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

    /// <summary>Warenkorb der Blechbude (nur für die Sitzung).</summary>
    private static readonly List<string> Cart = [];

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
        var query = address.Contains("?q=") ? Uri.UnescapeDataString(address[(address.IndexOf("?q=") + 3)..]) : "";
        if (site == game.CompanyAddress) return (game.CompanyName, CompanyPage());
        var maker = Makers.FirstOrDefault(m => m.Site == site);
        if (maker.Site is not null) return (maker.Name, MakerPage(maker));
        return site switch
        {
            "findefix.gx" => ("Findefix", Findefix(query)),
            "bitbasar.gx" => ("Bitbasar", Bitbasar(path)),
            "blechbude.gx" => ("Blechbude", Blechbude()),
            "sparschwein.gx" => ("Sparschwein", Bank()),
            "nebenher.gx" => ("nebenher", SideJobs(path)),
            "nerdpedia.gx" => ("Nerdpedia", Nerdpedia(path)),
            "wetter.gx" => ("Wetter", Weather()),
            "istesdns.gx" => ("Ist es DNS?", Body(Colors.White, Ui.Title("Ja.", 96)).GetParent().GetParent<Control>()),
            "surfbrett://verlauf" or "surfbrett:" => ("Verlauf", HistoryPage()),
            _ => ("404", NotFound(address)),
        };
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
            foreach (var (address, name) in Sites()) flow.AddChild(Link(name, address));
            body.AddChild(flow);
            body.AddChild(Ui.Label("Findefix findet alles. Außer deine Motivation.", Ui.Muted));
            return body.GetParent().GetParent<Control>();
        }

        var q = query.ToLowerInvariant();
        var hits = 0;
        foreach (var (address, name) in Sites().Where(s => s.Name.ToLowerInvariant().Contains(q) || s.Address.Contains(q)))
        {
            body.AddChild(Link($"{name} · {address}", address));
            hits++;
        }
        foreach (var a in Articles.Where(a => a.Title.ToLowerInvariant().Contains(q) || a.Text.ToLowerInvariant().Contains(q)))
        {
            body.AddChild(Link($"Nerdpedia: {a.Title}", $"nerdpedia.gx/{a.Id}"));
            hits++;
        }
        foreach (var l in game.Listings.Where(l => l.Part.Name.ToLowerInvariant().Contains(q) || Catalog.KindOf(l.Part).ToLowerInvariant().Contains(q)))
        {
            body.AddChild(Link($"Bitbasar: {l.Part.Name} · {Ui.Euro(l.PriceEuro)}", $"bitbasar.gx/inserat/{l.Id}"));
            hits++;
        }
        if (hits == 0) body.AddChild(Ui.Label($"Nichts gefunden zu „{query}“. Vielleicht ist es DNS?", Ui.Muted));
        return body.GetParent().GetParent<Control>();
    }

    private IEnumerable<(string Address, string Name)> Sites()
    {
        yield return ("bitbasar.gx", "Bitbasar – Kleinanzeigen");
        yield return ("blechbude.gx", "Blechbude – Neuware & Werkzeug");
        yield return ("sparschwein.gx", "Sparschwein Bank");
        yield return ("nebenher.gx", "nebenher – Jobbörse");
        yield return ("nerdpedia.gx", "Nerdpedia – Lexikon");
        yield return ("wetter.gx", "Wetter");
        yield return (game.CompanyAddress, game.CompanyName);
        foreach (var m in Makers) yield return (m.Site, $"{m.Name} – {m.Builds}");
    }

    // ---------- Bitbasar ----------

    private Control Bitbasar(string path)
    {
        var bg = new Color("fff3c4");
        var body = Body(bg, Header("Bitbasar", "Kleinanzeigen für Schrauber · neue Inserate jeden Morgen um 08:00", Ui.Orange, Ui.Paper));
        var nav = new HFlowContainer();
        nav.AddChild(Link("Startseite", "bitbasar.gx"));
        nav.AddChild(Link($"Merkliste ({game.Watchlist.Count})", "bitbasar.gx/merkliste"));
        nav.AddChild(Link($"Meine Käufe ({game.Purchases.Count})", "bitbasar.gx/kaeufe"));
        nav.AddChild(Link("Verkaufen / Schrotti", "bitbasar.gx/verkaufen"));
        nav.AddChild(Link("Ausrüstung von Privat", "bitbasar.gx/ausruestung"));
        body.AddChild(nav);
        body.AddChild(MoneyHint());

        if (path.StartsWith("inserat/") && int.TryParse(path["inserat/".Length..], out var id)) ListingPage(body, id);
        else if (path == "merkliste") Watchlist(body);
        else if (path == "kaeufe") MyPurchases(body);
        else if (path == "verkaufen") SellPage(body);
        else if (path == "ausruestung") EquipmentList(body, "bitbasar");
        else if (path.StartsWith("kategorie/")) Listings(body, path["kategorie/".Length..]);
        else Listings(body, "");
        return body.GetParent().GetParent<Control>();
    }

    private static readonly string[] Kinds = ["Gehäuse", "Mainboard", "CPU", "RAM", "Platte", "Netzteil", "Netzwerkkarte"];

    private void Listings(VBoxContainer body, string kind)
    {
        var filter = new HFlowContainer();
        filter.AddChild(Ui.Label("Filter:", Ui.Muted, wrap: false));
        filter.AddChild(Link(kind.Length == 0 ? "[Alle]" : "Alle", "bitbasar.gx"));
        foreach (var k in Kinds) filter.AddChild(Link(k == kind ? $"[{k}]" : k, $"bitbasar.gx/kategorie/{k}"));
        body.AddChild(filter);

        var listings = game.Listings.Where(l => kind.Length == 0 || Catalog.KindOf(l.Part) == kind).OrderBy(l => l.PriceEuro).ToList();
        var grid = new HFlowContainer();
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var l in listings)
        {
            var listing = l;
            var box = new VBoxContainer { CustomMinimumSize = new Vector2(220, 0) };
            box.AddChild(Ui.Label(Catalog.KindOf(l.Part), Ui.Muted, wrap: false));
            box.AddChild(Link(l.Part.Name, $"bitbasar.gx/inserat/{l.Id}"));
            box.AddChild(Ui.Label(Catalog.Describe(l.Part), wrap: false));
            box.AddChild(Ui.Bar(l.Part.ConditionPercent / 100.0, l.Part.ConditionPercent < 60 ? Ui.Red : Ui.Green, 200));
            var price = Ui.Title(Ui.Euro(l.PriceEuro), 20);
            price.AddThemeColorOverride("font_color", Ui.Orange);
            box.AddChild(price);
            var watch = Ui.Button(game.IsWatched(l.Id) ? "gemerkt" : "merken", () => { game.ToggleWatch(listing); browser.Rerender(); }, icon: game.IsWatched(l.Id) ? "web/watch_set" : "web/watch");
            box.AddChild(watch);
            grid.AddChild(Ui.Card(Colors.White, box));
        }
        body.AddChild(grid);
        if (listings.Count == 0) body.AddChild(Ui.Label("Heute nichts mehr da. Morgen um 08:00 gibt's neue Inserate.", Ui.Muted));
    }

    private void ListingPage(VBoxContainer body, int id)
    {
        var l = game.FindListing(id);
        if (l is null)
        {
            body.AddChild(Ui.Title("Dieses Inserat gibt es nicht mehr.", 22));
            body.AddChild(Ui.Label("Verkauft oder abgelaufen. Der Verkäufer hat „schon weg, sorry“ geschrieben.", Ui.Muted));
            return;
        }
        var box = new VBoxContainer();
        box.AddChild(Ui.Title(l.Part.Name, 26));
        box.AddChild(Ui.Label($"{Catalog.KindOf(l.Part)} · {Catalog.Describe(l.Part)} · Zustand {l.Part.ConditionPercent} %"));
        if (Makers.FirstOrDefault(m => m.Prefixes.Any(p => l.Part.Name.StartsWith(p))) is { Site: not null } maker)
            box.AddChild(Link($"Datenblatt bei {maker.Name}", maker.Site));
        box.AddChild(Ui.Label($"{l.Seller}: „{l.Text}“", Ui.Muted));
        var price = Ui.Title(Ui.Euro(l.PriceEuro), 28);
        price.AddThemeColorOverride("font_color", Ui.Orange);
        box.AddChild(price);
        var feedback = Feedback();
        var buttons = new HBoxContainer();
        buttons.AddChild(Ui.Button($"Kaufen für {Ui.Euro(l.PriceEuro)}", () =>
        {
            var r = game.Buy(l);
            Show(feedback, r, $"Gekauft! {l.Part.Name} kommt morgen früh um 08:00.");
            if (r.Ok) browser.Rerender();
        }, game.Wallet.CanBuy));
        buttons.AddChild(Ui.Button(game.IsWatched(l.Id) ? "gemerkt" : "merken", () => { game.ToggleWatch(l); browser.Rerender(); }, icon: game.IsWatched(l.Id) ? "web/watch_set" : "web/watch"));
        box.AddChild(buttons);
        box.AddChild(feedback);
        body.AddChild(Ui.Card(Colors.White, box));

        // Feilschen als Chat
        var chat = new VBoxContainer();
        chat.AddChild(Ui.Title($"Nachricht an {l.Seller}", 20));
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
                var result = game.Haggle(l, euro);
                if (!HaggleChats.TryGetValue(l.Id, out var list)) HaggleChats[l.Id] = list = [];
                list.Add((true, $"Hallo, würdest du es für {Ui.Euro(euro)} machen?"));
                list.Add((false, result.Message));
                Sfx.Play("ping", -12);
                browser.Rerender();
            }
            offer.TextSubmitted += _ => Send();
            row.AddChild(offer);
            row.AddChild(Ui.Button("Preisvorschlag senden", Send));
            chat.AddChild(row);
            chat.AddChild(Ui.Label("Nur ein Preisvorschlag pro Inserat. Unverschämte Gebote ärgern Verkäufer.", Ui.Muted));
        }
        else chat.AddChild(Ui.Label("Schon gefeilscht. Mehr ist nicht drin.", Ui.Muted));
        body.AddChild(Ui.Card(Colors.White, chat));
    }

    private void Watchlist(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Merkliste", 22));
        foreach (var w in game.Watchlist.ToList())
        {
            var item = w;
            var row = new HBoxContainer();
            var live = game.FindListing(w.ListingId);
            row.AddChild(live is null ? Ui.Label($"{w.Title} · {Ui.Euro(w.Price)} · nicht mehr verfügbar", Ui.Muted, wrap: false) : Link($"{w.Title} · {Ui.Euro(live.PriceEuro)}", $"bitbasar.gx/inserat/{w.ListingId}"));
            row.AddChild(Ui.Button("entfernen", () => { game.RemoveWatch(item.ListingId); browser.Rerender(); }));
            body.AddChild(row);
        }
        if (game.Watchlist.Count == 0) body.AddChild(Ui.Label("Noch nichts gemerkt. Das Herz an einem Inserat merkt es dir.", Ui.Muted));
    }

    private void MyPurchases(VBoxContainer body)
    {
        body.AddChild(Ui.Title("Meine Käufe", 22));
        foreach (var p in game.Purchases.Reverse())
        {
            var status = game.StatusOf(p) switch
            {
                Sim.PurchaseStatus.Ordered => "bestellt",
                Sim.PurchaseStatus.OnTheWay => "unterwegs, kommt heute um 08:00",
                _ => "geliefert, liegt im Lager",
            };
            body.AddChild(Ui.Label($"Tag {p.OrderedDay} · {p.Name} von {p.Seller} · {Ui.Euro(p.Price)} · {status}"));
        }
        if (game.Purchases.Count == 0) body.AddChild(Ui.Label("Noch nichts gekauft.", Ui.Muted));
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
                    () => { Show(feedback, game.Dispose(p), $"{p.Name} ist entsorgt. Schrotti: „Ruhe in Frieden.“"); browser.Rerender(); })
                : Ui.Button($"{p.Name} · Zustand {p.ConditionPercent} % · verkaufen für {Ui.Euro(Sim.Game.SellPrice(p))}",
                    () => { Show(feedback, game.Sell(p), $"{p.Name} verkauft."); browser.Rerender(); }));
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
            box.AddChild(Ui.Title(o.Name, 18));
            box.AddChild(Ui.Label(o.Description));
            var owned = game.Owns(o.Item);
            box.AddChild(Ui.Button(owned ? "hast du" : $"Kaufen · {Ui.Euro(o.PriceEuro)}",
                () => { Show(feedback, game.BuyEquipment(o.Item), $"{o.Name} gehört jetzt dir."); browser.Rerender(); }, !owned && game.Wallet.CanBuy, owned ? "state/ok" : "web/cart"));
            body.AddChild(Ui.Card(Colors.White, box));
        }
    }

    // ---------- Blechbude ----------

    private Control Blechbude()
    {
        var body = Body(new Color("e8edf2"), Header("Blechbude", "Neuware, Werkzeug, Kram. Alles 100 %, sofort im Lager.", new Color("4a5568"), Ui.Paper));
        body.AddChild(MoneyHint());
        var feedback = Feedback();

        // Warenkorb
        var cartBox = new VBoxContainer();
        cartBox.AddChild(Ui.Title($"Warenkorb ({Cart.Count})", 20));
        decimal total = 0;
        foreach (var name in Cart.ToList())
        {
            var price = PriceOf(name);
            total += price;
            var row = new HBoxContainer();
            row.AddChild(Ui.Label($"{name} · {Ui.Euro(price)}", wrap: false));
            var n = name;
            row.AddChild(Ui.Button("×", () => { Cart.Remove(n); browser.Rerender(); }));
            cartBox.AddChild(row);
        }
        cartBox.AddChild(Ui.Label($"Summe: {Ui.Euro(total)}"));
        cartBox.AddChild(Ui.Button("Zur Kasse", () => Checkout(feedback), Cart.Count > 0 && game.Wallet.CanBuy));
        cartBox.AddChild(feedback);
        body.AddChild(Ui.Card(Colors.White, cartBox));

        body.AddChild(Ui.Title("Werkzeug & Garage", 22));
        foreach (var offer in Sim.Game.EquipmentOffers.Where(o => o.Shop == "blechbude"))
        {
            var o = offer;
            var box = new HBoxContainer();
            var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            text.AddChild(Ui.Label($"{o.Name} · {Ui.Euro(o.PriceEuro)}"));
            text.AddChild(Ui.Label(o.Description, Ui.Muted));
            box.AddChild(text);
            var owned = game.Owns(o.Item);
            box.AddChild(Ui.Button(owned ? "hast du" : "In den Warenkorb", () => { Cart.Add(o.Name); browser.Rerender(); }, !owned && !Cart.Contains(o.Name), owned ? "state/ok" : "web/cart_add"));
            body.AddChild(Ui.Card(Colors.White, box));
        }

        body.AddChild(Ui.Title("Neuware (Teile)", 22));
        if (!game.DealerOpen)
            body.AddChild(Ui.Label($"Teile verkauft die Blechbude erst ab Ruf {Tuning.ReputationDealer} an dich. Dein Ruf: {game.Reputation.Value}. Werkzeug gibt's für jeden.", Ui.Muted));
        foreach (var entry in game.DealerOffers)
        {
            var e = entry;
            var box = new HBoxContainer();
            box.AddChild(Ui.Label($"{e.Kind} · {e.Name} ({Catalog.Describe(e.Create(100))}) · {Ui.Euro(Sim.Game.DealerPrice(e))}", wrap: false));
            box.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            box.AddChild(Ui.Button("In den Warenkorb", () => { Cart.Add(e.Name); browser.Rerender(); }));
            body.AddChild(box);
        }
        return body.GetParent().GetParent<Control>();
    }

    private decimal PriceOf(string name) =>
        Sim.Game.EquipmentOffers.FirstOrDefault(o => o.Name == name)?.PriceEuro
        ?? (Catalog.Find(name) is { } e ? Sim.Game.DealerPrice(e) : 0);

    private void Checkout(Label feedback)
    {
        var bought = new List<string>();
        foreach (var name in Cart.ToList())
        {
            var result = Sim.Game.EquipmentOffers.FirstOrDefault(o => o.Name == name) is { } o
                ? game.BuyEquipment(o.Item)
                : game.DealerOffers.FirstOrDefault(e => e.Name == name) is { } entry ? game.BuyNew(entry) : Sim.Servers.ActionResult.Fail("Ausverkauft.");
            if (!result.Ok)
            {
                Show(feedback, result, "");
                break;
            }
            bought.Add(name);
            Cart.Remove(name);
        }
        if (bought.Count > 0) Show(feedback, Sim.Servers.ActionResult.Success, $"Gekauft: {string.Join(", ", bought)}. Danke für Ihren Einkauf!");
        browser.Rerender();
    }

    // ---------- Sparschwein ----------

    private Control Bank()
    {
        var body = Body(new Color("eaf1fb"), Header("Sparschwein Bank", "Seriös seit dem letzten Quartal.", new Color("1f3a68"), Ui.Paper));
        var balance = Ui.Title($"Kontostand: {Ui.Euro(game.Wallet.Balance)}", 26);
        balance.AddThemeColorOverride("font_color", game.Wallet.Balance < 0 ? Ui.Red : new Color("1f3a68"));
        body.AddChild(balance);
        body.AddChild(Ui.Label($"Dispo bis {Ui.Euro(Tuning.OverdraftLimitEuro)}. Darunter keine Käufe mehr. Zinsen sparen wir uns (noch).", Ui.Muted));
        if (game.LastStatement is { } s)
            body.AddChild(Ui.Card(Colors.White, Ui.Label(
                $"Wochenabrechnung {s.Week}\nEinnahmen {Ui.Euro(s.Income)} · Gutschriften {Ui.Euro(-s.SlaCredits)} · Strom {Ui.Euro(-s.Electricity)}\nNetto {Ui.Euro(s.Net)} · Ruf {s.ReputationChange:+0;-0;0}")));
        body.AddChild(Ui.Title("Umsätze", 20));
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 24);
        foreach (var t in game.Wallet.Transactions.Reverse().Take(60))
        {
            grid.AddChild(Ui.Label($"Tag {t.Day}", Ui.Muted, wrap: false));
            grid.AddChild(Ui.Label(t.Text, wrap: false));
            grid.AddChild(Ui.Label(Ui.Euro(t.Amount), t.Amount < 0 ? Ui.Red : Ui.Green, wrap: false));
        }
        body.AddChild(grid);
        if (game.Wallet.Transactions.Count == 0) body.AddChild(Ui.Label("Noch keine Umsätze.", Ui.Muted));
        return body.GetParent().GetParent<Control>();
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
                    var r = game.DoSideJob(job, index);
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
        var entries = Catalog.All.Where(e => maker.Prefixes.Any(p => e.Name.StartsWith(p))).ToList();
        foreach (var e in entries)
            body.AddChild(Ui.Card(Colors.White, Ui.Label($"{e.Name} · {e.Kind} · {Catalog.Describe(e.Create(100))} · Generation {e.Tier} · UVP {Ui.Euro(e.BasePriceEuro)}")));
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
