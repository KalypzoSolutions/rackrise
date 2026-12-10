using Godot;
using RackRise.Sim;
using RackRise.Sim.Servers;

namespace RackRise.Client.Desktop;

/// <summary>
/// Weboberflächen von Router und gemanagten Switches unter http://192.168.178.x (docs/features/network-admin/design.md Regel 2).
/// Aussehen je Hersteller: Funkloch bunt mit Werbung, Weichensteller nüchtern blau, Knotenpunkt grau mit vielen Tabs.
/// </summary>
public sealed class DevicePages(Sim.Game game, BrowserApp browser)
{
    /// <summary>Angemeldet mit diesem Passwort (Sitzung); ändert sich das Passwort am Gerät, muss man neu rein.</summary>
    private static readonly Dictionary<int, string> LoggedIn = [];

    /// <summary>Testbild (--demo-netz): am Router angemeldet, ein Kunde mit Freigabe, eine offene Datenbank.</summary>
    public static void DemoLogin(Sim.Game game)
    {
        if (game.Router is not { } router) return;
        game.Execute(new Sim.RestartDevice(router.Id));
        LoggedIn[router.Id] = Sim.Game.DefaultLogin(router).Password;
        if (game.Servers.FirstOrDefault() is { } s)
        {
            game.Execute(new Sim.AllowPort(22, s.Name));
            game.Execute(new Sim.AllowPort(3306, s.Name));
        }
    }

    private sealed record Look(Color Bg, Color Bar, Color Fg, int FontSize, string[] Tabs, string Brand);

    private static Look LookOf(GarageDevice d) => d.Model!.Maker switch
    {
        "Funkloch" => new(new Color("fff3e0"), new Color("e8742a"), new Color("3b1d00"), 16, ["Übersicht", "Freigaben", "System"], "Funkloch HomeBox"),
        "Knotenpunkt" => new(new Color("e4e5e7"), new Color("43474f"), new Color("1a1a1a"), 12,
            ["Dashboard", "Interfaces", "Firewall", "NAT", "Routing", "QoS", "SNMP", "Syslog", "AAA", "Lizenzen", "HA", "Telemetry", "Diagnostics", "System"], "Knotenpunkt NodeOS"),
        _ => new(new Color("eef3fa"), new Color("2a4673"), new Color("10223f"), 14, ["Ports", "VLANs", "System"], "Weichensteller Stellwerk-Manager"),
    };

    public (string Title, Control Content) Build(string site, string path)
    {
        var device = game.DeviceAt(site);
        if (device is null)
            return ("Nicht erreichbar", Error(site, game.Servers.Any(s => game.AddressOf(s) == site)
                ? "Verbindung abgelehnt. Da läuft keine Weboberfläche (Server, Port 80 zu)."
                : "Verbindung abgelehnt. Unter dieser Adresse antwortet nichts. Kabel?"));
        var reach = game.CanReach(device);
        if (!reach.Ok) return ("Nicht erreichbar", Error(site, reach.Reason!));
        var look = LookOf(device);
        if (!LoggedIn.TryGetValue(device.Id, out var pw) || pw != (device.Password ?? Sim.Game.DefaultLogin(device).Password))
            return (look.Brand, Login(device, look));
        return (look.Brand, Page(device, look, path));
    }

    private static Control Error(string site, string text)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        box.AddChild(Ui.Title("Diese Seite ist nicht erreichbar", 26));
        box.AddChild(Ui.Label($"{site} hat die Verbindung abgelehnt."));
        box.AddChild(Ui.Label(text, Ui.Muted));
        return Ui.Card(Colors.White, box);
    }

    /// <summary>Text in einer Zeile neben Knöpfen: ohne Umbruch, sonst wird er in der HBox einen Buchstaben breit.</summary>
    private static Label Inline(string text, Look look, Color? color = null) => Text(text, look, color, wrap: false);

    private static Label Text(string text, Look look, Color? color = null, bool wrap = true)
    {
        var l = Ui.Label(text, color ?? look.Fg, wrap);
        l.AddThemeFontSizeOverride("font_size", look.FontSize);
        return l;
    }

    private VBoxContainer Frame(GarageDevice d, Look look, string active, out VBoxContainer content)
    {
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 8);
        var bar = new HBoxContainer();
        var title = Ui.Title(look.Brand, look.FontSize + 8);
        title.AddThemeColorOverride("font_color", Colors.White);
        bar.AddChild(title);
        bar.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        bar.AddChild(Ui.Label($"{d.Name} · {game.AddressOf(d)}", Colors.White, wrap: false));
        page.AddChild(Ui.Card(look.Bar, bar, border: 0));

        if (d.Model!.Maker == "Funkloch")
            page.AddChild(Ui.Card(new Color("ffd54f"), Ui.Label("★ JETZT NEU: Funkloch Plus! Doppelt so viele Lämpchen. Nur 4,99 €/Monat. ★ Funki, dein Router-Assistent, sagt: „Alles super! Glaube ich.“", new Color("5a3b00"))));
        if (Sim.Game.UsesDefaultPassword(d))
            page.AddChild(Ui.Card(new Color("fff3b0"), Ui.Label("⚠ Bitte Passwort ändern. Das Standard-Passwort steht auf jedem Gerät dieser Serie (und im Internet).", new Color("6b5000"))));

        var tabs = new HFlowContainer();
        foreach (var tab in look.Tabs)
        {
            var target = TabPath(d, tab);
            var b = new Button { Text = tab, ToggleMode = true, ButtonPressed = tab == active, Flat = target is null };
            b.AddThemeFontSizeOverride("font_size", look.FontSize);
            var address = $"{game.AddressOf(d)}/{target}";
            b.Pressed += () => browser.Navigate(target is null ? $"{game.AddressOf(d)}/lizenz" : address);
            tabs.AddChild(b);
        }
        page.AddChild(tabs);
        content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        page.AddChild(Ui.Card(look.Bg, content, border: 1));
        return page;
    }

    /// <summary>Pfad eines Tabs; null = Knotenpunkt-Tab ohne Inhalt („Lizenz erforderlich“).</summary>
    private static string? TabPath(GarageDevice d, string tab) => tab switch
    {
        "Übersicht" or "Dashboard" => "",
        "Ports" => "",
        "Interfaces" => "clients",
        "Freigaben" or "Firewall" or "NAT" => "firewall",
        "VLANs" => "vlans",
        "System" => "system",
        _ => null,
    };

    private Control Login(GarageDevice d, Look look)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        box.AddChild(Ui.Title($"{look.Brand}: Anmeldung", look.FontSize + 6));
        box.AddChild(Text("Der Zugang steht auf dem Aufkleber am Gerät (Typenschild, E in der Garage).", look, Ui.Muted));
        var user = new LineEdit { PlaceholderText = "Benutzer", CustomMinimumSize = new Vector2(240, 0) };
        var pass = new LineEdit { PlaceholderText = "Passwort", Secret = true, CustomMinimumSize = new Vector2(240, 0) };
        var feedback = Ui.Label("", Ui.Red);
        void Submit()
        {
            if (Sim.Game.CheckLogin(d, user.Text.Trim(), pass.Text))
            {
                LoggedIn[d.Id] = pass.Text;
                browser.Rerender();
            }
            else feedback.Text = "Falscher Benutzer oder falsches Passwort. Steht auf dem Aufkleber.";
        }
        pass.TextSubmitted += _ => Submit();
        box.AddChild(user);
        box.AddChild(pass);
        box.AddChild(Ui.Button("Anmelden", Submit));
        box.AddChild(feedback);
        return Ui.Card(look.Bg, box);
    }

    private Control Page(GarageDevice d, Look look, string path)
    {
        var router = d.Kind == DeviceKind.Router;
        var active = path switch
        {
            "firewall" => router && d.Model!.Maker == "Knotenpunkt" ? "Firewall" : "Freigaben",
            "vlans" => "VLANs",
            "system" => "System",
            "clients" => "Interfaces",
            _ => router ? (d.Model!.Maker == "Knotenpunkt" ? "Dashboard" : "Übersicht") : "Ports",
        };
        var page = Frame(d, look, active, out var content);
        switch (path)
        {
            case "firewall" when router: Firewall(d, look, content); break;
            case "vlans" when !router: Vlans(d, look, content); break;
            case "system": SystemTab(d, look, content); break;
            case "lizenz": content.AddChild(Text("Diese Funktion erfordert die Lizenz „NodeOS Enterprise Plus“. Bitte wenden Sie sich an Ihren Knotenpunkt-Vertriebspartner.", look)); break;
            default:
                if (router) Overview(d, look, content);
                else Ports(d, look, content);
                break;
        }
        return page;
    }

    private void Overview(GarageDevice d, Look look, VBoxContainer c)
    {
        c.AddChild(Text(d.Live ? "Internet: verbunden ✔" : "Internet: getrennt ✘", look, d.Live ? Ui.Green : Ui.Red));
        c.AddChild(Text("Verbundene Geräte", look));
        c.AddChild(Text($"admin-pc · {Sim.Game.AdminPcAddress} · LAN", look, Ui.Muted));
        foreach (var p in game.PortStatuses(d).Where(p => p.Connected is not null))
        {
            var ip = game.FindServer(p.Connected!) is { } s ? game.AddressOf(s) : game.FindDevice(p.Connected!) is { } x ? game.AddressOf(x) ?? "–" : "–";
            c.AddChild(Text($"{p.Connected} · {ip} · Port {p.Port + 1} · {(p.Link ? "verbunden" : "kein Link")}", look, Ui.Muted));
        }
    }

    private void Firewall(GarageDevice d, Look look, VBoxContainer c)
    {
        c.AddChild(Text(d.Model!.Maker == "Funkloch"
            ? "Automatische Freigaben (UPnP): AN. Funki öffnet Ports für deine Kunden von selbst. Was soll schon passieren?"
            : "Standard-Richtlinie: alles blockiert. Freigaben musst du selbst anlegen.", look, Ui.Muted));
        var open = game.OpenPortsWithoutService();
        foreach (var f in d.Forwards.ToList())
        {
            var row = new HBoxContainer();
            row.AddChild(Inline($"Port {f.Port} → {f.Server}{(open.Contains(f) ? "  (kein Dienst dahinter!)" : "")}", look, open.Contains(f) ? Ui.Red : null));
            row.AddChild(Ui.Button("Sperren", () => { game.Execute(new Sim.DenyPort(f.Port, f.Server)); browser.Rerender(); }));
            c.AddChild(row);
        }
        foreach (var f in d.Denied.ToList())
        {
            var row = new HBoxContainer();
            row.AddChild(Inline($"GESPERRT: Port {f.Port} → {f.Server}", look, Ui.Muted));
            row.AddChild(Ui.Button("Freigeben", () => { game.Execute(new Sim.AllowPort(f.Port, f.Server)); browser.Rerender(); }));
            c.AddChild(row);
        }
        if (d.Forwards.Count + d.Denied.Count == 0) c.AddChild(Text("Keine Regeln.", look, Ui.Muted));

        var add = new HBoxContainer();
        var port = new SpinBox { MinValue = 1, MaxValue = 65535, Value = 443 };
        var server = new OptionButton();
        foreach (var s in game.Servers) server.AddItem(s.Name);
        var feedback = Ui.Label("", Ui.Muted);
        add.AddChild(Inline("Neue Freigabe: Port", look));
        add.AddChild(port);
        add.AddChild(Inline("an", look));
        add.AddChild(server);
        add.AddChild(Ui.Button("Freigeben", () =>
        {
            if (server.Selected < 0) return;
            var r = game.Execute(new Sim.AllowPort((int)port.Value, server.GetItemText(server.Selected)));
            if (r.Ok) browser.Rerender();
            else feedback.Text = r.Reason;
        }, game.Servers.Count > 0));
        c.AddChild(add);
        c.AddChild(feedback);
    }

    private void Ports(GarageDevice d, Look look, VBoxContainer c)
    {
        foreach (var p in game.PortStatuses(d))
        {
            var row = new HBoxContainer();
            var off = d.DisabledPorts.Contains(p.Port);
            row.AddChild(Inline($"Port {p.Port + 1,2} · {(p.Dead ? "DEFEKT" : off ? "aus" : p.Link ? "Link" : "–"),-6} · {p.Connected ?? "frei"}", look,
                p.Dead ? Ui.Red : p.Link ? Ui.Green : Ui.Muted));
            row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            var vlan = new OptionButton();
            foreach (var (id, name) in d.Vlans) vlan.AddItem($"VLAN {id} {name}", id);
            vlan.Select(vlan.GetItemIndex(d.VlanOf(p.Port)));
            var port = p.Port;
            vlan.ItemSelected += i => { game.Execute(new Sim.AssignVlan(d.Id, port, vlan.GetItemId((int)i))); browser.Rerender(); };
            row.AddChild(vlan);
            row.AddChild(Ui.Button(off ? "Einschalten" : "Ausschalten", () => { game.Execute(new Sim.SetPort(d.Id, port, off)); browser.Rerender(); }));
            c.AddChild(row);
        }
    }

    private void Vlans(GarageDevice d, Look look, VBoxContainer c)
    {
        foreach (var (id, name) in d.Vlans.ToList())
        {
            var row = new HBoxContainer();
            var ports = string.Join(", ", Enumerable.Range(0, d.Ports).Where(p => d.VlanOf(p) == id).Select(p => p + 1));
            row.AddChild(Inline($"VLAN {id} „{name}“ · Ports: {(ports.Length == 0 ? "keine" : ports)}", look));
            if (id != 1) row.AddChild(Ui.Button("Löschen", () => { game.Execute(new Sim.RemoveVlan(d.Id, id)); browser.Rerender(); }));
            c.AddChild(row);
        }
        var add = new HBoxContainer();
        var number = new SpinBox { MinValue = 2, MaxValue = 4094, Value = 10 };
        var name2 = new LineEdit { PlaceholderText = "Name, z. B. Kunden", CustomMinimumSize = new Vector2(180, 0) };
        var feedback = Ui.Label("", Ui.Muted);
        add.AddChild(Inline("Neues VLAN", look));
        add.AddChild(number);
        add.AddChild(name2);
        add.AddChild(Ui.Button("Anlegen", () =>
        {
            var r = game.Execute(new Sim.AddVlan(d.Id, (int)number.Value, name2.Text));
            if (r.Ok) browser.Rerender();
            else feedback.Text = r.Reason;
        }));
        c.AddChild(add);
        c.AddChild(feedback);
        c.AddChild(Text("Ports ordnest du unter „Ports“ zu. Vorsicht beim Port zum Router: falsches VLAN = ausgesperrt.", look, Ui.Muted));
    }

    private void SystemTab(GarageDevice d, Look look, VBoxContainer c)
    {
        c.AddChild(Text($"Modell: {d.Name} · Seriennummer: {d.Serial} · Hostname: {d.HostName}", look));
        c.AddChild(Text("Firmware 1.0.3 vom 01.04.2016. Ihre Firmware ist aktuell. Seit 2016.", look, Ui.Muted));
        var feedback = Ui.Label("", Ui.Muted);
        var pw = new LineEdit { PlaceholderText = "Neues Passwort", Secret = true, CustomMinimumSize = new Vector2(200, 0) };
        var row = new HBoxContainer();
        row.AddChild(pw);
        row.AddChild(Ui.Button("Passwort ändern", () =>
        {
            var r = game.Execute(new Sim.ChangePassword(d.Id, pw.Text));
            if (r.Ok) LoggedIn[d.Id] = pw.Text;
            feedback.Text = r.Reason ?? "";
            if (r.Ok) browser.Rerender();
        }));
        c.AddChild(row);
        c.AddChild(Ui.Button("Neu starten", () =>
        {
            game.Execute(new Sim.RestartDevice(d.Id));
            browser.Rerender();
        }));
        c.AddChild(feedback);
    }
}
