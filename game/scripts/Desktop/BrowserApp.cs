using Godot;

namespace RackRise.Client.Desktop;

/// <summary>
/// Browser „Surfbrett“ (docs/features/browser/design.md): Tabs, Adresszeile, Zurück/Vor/Neu laden, Lesezeichen, Verlauf,
/// Ladebalken, 404-Seite. Strg+T, Strg+W, Strg+L, Strg+Tab, Alt+Pfeil.
/// </summary>
public partial class BrowserApp(Sim.Game game) : VBoxContainer, IFocusable
{
    public const int MaxTabs = 8;
    public const int MaxHistory = 50;
    private const double LoadSeconds = 0.3;

    /// <summary>Gesamter Verlauf aller Tabs (neueste zuletzt).</summary>
    public static readonly List<string> History = [];

    private readonly List<Tab> _tabs = [];
    private int _current;
    private HBoxContainer _tabBar = null!;
    private LineEdit _address = null!;
    private Button _star = null!;
    private HBoxContainer _bookmarkBar = null!;
    private ProgressBar _loading = null!;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _page = null!;
    private PanelContainer _staleBanner = null!;
    private double _loadLeft;
    private string _renderedSignature = "";
    private string _shownBookmarks = "";

    private sealed class Tab
    {
        public List<string> Back { get; } = [];
        public List<string> Forward { get; } = [];
        public string Address { get; set; } = "findefix.gx";
        public string Title { get; set; } = "Findefix";
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);
        _tabBar = new HBoxContainer();
        AddChild(_tabBar);

        var toolbar = new HBoxContainer();
        toolbar.AddChild(Small("web/back", "Zurück (Alt+←)", GoBack));
        toolbar.AddChild(Small("web/forward", "Vor (Alt+→)", GoForward));
        toolbar.AddChild(Small("web/reload", "Neu laden (F5)", Reload));
        toolbar.AddChild(Small("web/home", "Startseite", () => Navigate("findefix.gx")));
        _address = new LineEdit { SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = "Adresse oder Suche …", SelectAllOnFocus = true };
        _address.TextSubmitted += t => Navigate(t);
        toolbar.AddChild(_address);
        _star = Small("web/bookmark", "Lesezeichen", ToggleBookmark);
        toolbar.AddChild(_star);
        toolbar.AddChild(Small("web/menu", "Verlauf", () => Navigate("surfbrett://verlauf")));
        AddChild(toolbar);

        _bookmarkBar = new HBoxContainer();
        AddChild(_bookmarkBar);

        _loading = Ui.Bar(0, Ui.Blue, 0);
        _loading.CustomMinimumSize = new Vector2(0, 6);
        _loading.Modulate = new Color(1, 1, 1, 0);
        AddChild(_loading);

        _staleBanner = Ui.Card(Ui.Yellow, Ui.Label("Diese Seite ist veraltet. Klick hier zum Neuladen.", wrap: false));
        _staleBanner.Visible = false;
        _staleBanner.MouseFilter = MouseFilterEnum.Stop;
        _staleBanner.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) Reload(); };
        AddChild(_staleBanner);

        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        frame.AddThemeStyleboxOverride("panel", Ui.Box(Colors.White, border: 3, radius: 8, shadow: 0, pad: 0));
        AddChild(frame);
        _page = new VBoxContainer();
        _scroll = Ui.Scroll(_page);
        frame.AddChild(_scroll);

        NewTab("findefix.gx");
    }

    private static Button Small(string icon, string tip, Action action)
    {
        var b = Ui.Button("", action, icon: icon);
        if (b.Icon is null) b.Text = tip.Split(' ')[0]; // Icon fehlt (z. B. Export ohne Include-Filter): lieber Wort als leerer Knopf
        b.IconAlignment = HorizontalAlignment.Center;
        b.TooltipText = tip;
        b.FocusMode = FocusModeEnum.None;
        b.CustomMinimumSize = new Vector2(36, 0);
        return b;
    }

    public void FocusInput() { }

    // ---------- Tabs ----------

    public void NewTab(string address)
    {
        if (_tabs.Count >= MaxTabs)
        {
            Sfx.Play("beep", -14);
            return;
        }
        _tabs.Add(new Tab());
        _current = _tabs.Count - 1;
        Navigate(address, addHistory: false);
    }

    private void CloseTab(int index)
    {
        if (_tabs.Count == 1)
        {
            _tabs[0] = new Tab();
            _current = 0;
            Navigate("findefix.gx", addHistory: false);
            return;
        }
        _tabs.RemoveAt(index);
        _current = Math.Clamp(_current >= index ? _current - 1 : _current, 0, _tabs.Count - 1);
        Show();
    }

    private void SwitchTab(int index)
    {
        _current = (index + _tabs.Count) % _tabs.Count;
        Show();
    }

    private void RefreshTabBar()
    {
        Ui.Clear(_tabBar);
        for (var i = 0; i < _tabs.Count; i++)
        {
            var index = i;
            var b = new Button { Text = _tabs[i].Title, Icon = SiteIcon(_tabs[i].Address), ClipText = true, CustomMinimumSize = new Vector2(150, 0), FocusMode = FocusModeEnum.None, ToggleMode = true, ButtonPressed = i == _current };
            b.Pressed += () => SwitchTab(index);
            b.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Middle, Pressed: true }) CloseTab(index); };
            _tabBar.AddChild(b);
            _tabBar.AddChild(Small("web/tab_close", "Tab schließen (Strg+W)", () => CloseTab(index)));
        }
        if (_tabs.Count < MaxTabs) _tabBar.AddChild(Small("web/tab_new", "Neuer Tab (Strg+T)", () => NewTab("findefix.gx")));
    }

    // ---------- Navigation ----------

    private Tab Current => _tabs[_current];

    public void Navigate(string input, bool addHistory = true)
    {
        var address = Normalize(input);
        if (addHistory && Current.Address != address)
        {
            Current.Back.Add(Current.Address);
            Current.Forward.Clear();
        }
        Current.Address = address;
        if (!address.StartsWith("surfbrett://"))
        {
            History.Remove(address);
            History.Add(address);
            if (History.Count > MaxHistory) History.RemoveAt(0);
        }
        _loadLeft = LoadSeconds;
        Show();
    }

    /// <summary>Adresse aufräumen; Text ohne Punkt wird zur Suche bei Findefix.</summary>
    private static string Normalize(string input)
    {
        var t = input.Trim();
        foreach (var prefix in new[] { "https://", "http://", "www." })
            if (t.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) t = t[prefix.Length..];
        if (t.Length == 0) return "findefix.gx";
        if (t.StartsWith("surfbrett://")) return t;
        if (!t.Contains('.') || t.Contains(' ')) return "findefix.gx/suche?q=" + t;
        t = t.TrimEnd('/');
        var slash = t.IndexOf('/');
        return slash < 0 ? t.ToLowerInvariant() : t[..slash].ToLowerInvariant() + t[slash..];
    }

    /// <summary>Daumentasten (D-024): Seite zurück/vor; false, wenn es nichts gibt.</summary>
    public bool Navigate(bool back)
    {
        if ((back ? Current.Back : Current.Forward).Count == 0) return false;
        if (back) GoBack();
        else GoForward();
        return true;
    }

    private void GoBack()
    {
        if (Current.Back.Count == 0) return;
        Current.Forward.Add(Current.Address);
        Current.Address = Current.Back[^1];
        Current.Back.RemoveAt(Current.Back.Count - 1);
        _loadLeft = LoadSeconds;
        Show();
    }

    private void GoForward()
    {
        if (Current.Forward.Count == 0) return;
        Current.Back.Add(Current.Address);
        Current.Address = Current.Forward[^1];
        Current.Forward.RemoveAt(Current.Forward.Count - 1);
        _loadLeft = LoadSeconds;
        Show();
    }

    public void Reload()
    {
        _loadLeft = LoadSeconds;
        Show();
    }

    private void ToggleBookmark()
    {
        game.Execute(new Sim.ToggleBookmark(SiteOf(Current.Address)));
        RefreshBookmarks(force: true);
    }

    private static string SiteOf(string address) => address.Split('/')[0];

    /// <summary>Seiten-Logo (site/&lt;name&gt;) für „bitbasar.gx/…“; null für Seiten ohne Logo (Verlauf, 404 …).</summary>
    private static Texture2D? SiteIcon(string address)
    {
        var name = "site/" + SiteOf(address).Replace(".gx", "");
        return Godot.FileAccess.FileExists($"res://assets/ui/icons/{name}.svg") ? Ui.Icon(name, 18) : null;
    }

    private void RefreshBookmarks(bool force = false)
    {
        var signature = string.Join(",", game.Bookmarks);
        if (!force && signature == _shownBookmarks) return;
        _shownBookmarks = signature;
        Ui.Clear(_bookmarkBar);
        _bookmarkBar.AddChild(Ui.IconRect("web/bookmark_set", 20));
        foreach (var b in game.Bookmarks)
        {
            var address = b;
            if (SiteIcon(address) is { } favicon) _bookmarkBar.AddChild(new TextureRect { Texture = favicon, CustomMinimumSize = new Vector2(18, 18), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            var link = new LinkButton { Text = address, Underline = LinkButton.UnderlineMode.OnHover };
            link.Pressed += () => Navigate(address);
            _bookmarkBar.AddChild(link);
        }
        _star.Icon = Ui.Icon(game.Bookmarks.Contains(SiteOf(Current.Address)) ? "web/bookmark_set" : "web/bookmark");
    }

    // ---------- Darstellung ----------

    private new void Show()
    {
        _address.Text = Current.Address;
        RefreshTabBar();
        RefreshBookmarks(force: true);
        Ui.Clear(_page);
        _staleBanner.Visible = false;
        if (_loadLeft > 0)
        {
            _page.AddChild(Ui.Label("Lädt …", Ui.Muted));
            return;
        }
        Render();
    }

    private void Render(bool keepScroll = false)
    {
        var scroll = _scroll.ScrollVertical;
        Ui.Clear(_page);
        var web = new WebPages(game, this);
        var (title, content) = game.FuseTripped
            ? ("Keine Verbindung", WebPages.Offline())
            : web.Build(Current.Address);
        Current.Title = title;
        _page.AddChild(content);
        _renderedSignature = Signature();
        _staleBanner.Visible = false;
        _scroll.ScrollVertical = 0;
        // Nach Klicks und stillem Auffrischen an derselben Stelle bleiben (neuer Inhalt ist erst nach einem Frame gelayoutet).
        if (keepScroll) GetTree().ProcessFrame += RestoreScroll;
        void RestoreScroll()
        {
            GetTree().ProcessFrame -= RestoreScroll;
            _scroll.ScrollVertical = scroll;
        }
        RefreshTabBar();
    }

    /// <summary>Inhalt, der sich unter der Seite ändern kann (neuer Tag, Inserat weg, Geld).</summary>
    private string Signature() => $"{game.MarketVersion}/{game.Clock.Day}/{game.SideJobDoneToday}";

    /// <summary>Seite neu aufbauen, z. B. nach einem Kauf (ohne Ladebalken).</summary>
    public void Rerender() => Render(keepScroll: true);

    private double _sinceRefresh;

    public override void _Process(double delta)
    {
        if (_loadLeft > 0)
        {
            _loadLeft -= delta;
            _loading.Modulate = Colors.White;
            _loading.Value = 1 - Math.Max(0, _loadLeft) / LoadSeconds;
            if (_loadLeft <= 0)
            {
                _loading.Modulate = new Color(1, 1, 1, 0);
                Render();
            }
        }
        else if (_renderedSignature.Length > 0 && Signature() != _renderedSignature)
        {
            // Selten (eigene Pakete, Gebote, neuer Tag): still auffrischen; beim Tippen stattdessen das Banner zeigen.
            _sinceRefresh += delta;
            var typing = GetViewport().GuiGetFocusOwner() is LineEdit edit && edit != _address && _page.IsAncestorOf(edit);
            if (typing || Input.IsMouseButtonPressed(MouseButton.Left)) _staleBanner.Visible = typing;
            else if (_sinceRefresh > 1.5)
            {
                _sinceRefresh = 0;
                Render(keepScroll: true);
            }
        }
        RefreshBookmarks();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true } key || !IsVisibleInTree()) return;
        if (!GetGlobalRect().HasPoint(GetGlobalMousePosition()) && !_address.HasFocus()) return;
        var handled = true;
        if (key.CtrlPressed && key.Keycode == Key.T) NewTab("findefix.gx");
        else if (key.CtrlPressed && key.Keycode == Key.W) CloseTab(_current);
        else if (key.CtrlPressed && key.Keycode == Key.L) { _address.GrabFocus(); _address.SelectAll(); }
        else if (key.CtrlPressed && key.Keycode == Key.Tab) SwitchTab(_current + (key.ShiftPressed ? -1 : 1));
        else if (key.AltPressed && key.Keycode == Key.Left) GoBack();
        else if (key.AltPressed && key.Keycode == Key.Right) GoForward();
        else if (key.Keycode == Key.F5) Reload();
        else handled = false;
        if (handled) GetViewport().SetInputAsHandled();
    }
}
