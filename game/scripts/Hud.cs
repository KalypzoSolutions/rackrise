using Godot;
using RackRise.Sim.Economy;

namespace RackRise.Client;

/// <summary>
/// Schlankes HUD im Comic-Stil (D-017): oben links ein Kärtchen mit Tag, Uhrzeit, Kasse, Ruf, Energie und Raumtemperatur;
/// Fadenkreuz; Tastensymbol mit Hinweis unten; Meldungen oben rechts; Wochenabrechnung als Karte.
/// </summary>
public partial class Hud : CanvasLayer
{
    private readonly Sim.Game _game;
    private Control _root = null!;
    private Label _time = null!;
    private Label _money = null!;
    private Label _rep = null!;
    private Label _room = null!;
    private ProgressBar _energy = null!;
    private Label _energyText = null!;
    private TextureRect _crosshair = null!;
    private TextureRect _night = null!;
    private const int CrosshairSize = 28;
    private HBoxContainer _prompt = null!;
    private VBoxContainer _toasts = null!;
    private string? _shownPrompt;

    public Hud(Sim.Game game)
    {
        _game = game;
        _game.WeekBilled += ShowStatement;
        _game.DayBilled += d => Notify($"Tagesabrechnung Tag {d.Day}: {Ui.Euro(d.Net)} (Kunden {Ui.Euro(d.Income)}, Strom {Ui.Euro(-d.Electricity)})", seconds: 6);
        _game.MailArrived += text => Notify(text, 4);
        _game.AlertRaised += alert => Notify($"Wachhund: {alert.Text}", 5, alert.Critical);
        _game.BuddyMessage += m => Notify($"{m.From}: {m.Text}", 5);
    }

    public override void _Ready()
    {
        _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = Ui.Theme };
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        var card = new PanelContainer { Position = new Vector2(14, 12), MouseFilter = Control.MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", Ui.Box(new Color(Ui.Paper, 0.92f), border: 3, radius: 12, shadow: 4, pad: 10));
        _root.AddChild(card);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 2);
        card.AddChild(column);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 14);
        _time = Ui.Label("", wrap: false);
        _money = Ui.Label("", wrap: false);
        _rep = Ui.Label("", Ui.Muted, wrap: false);
        _night = Ui.IconRect("hud/night", 20);
        top.AddChild(Row(Ui.IconRect("hud/clock", 22), _time, _night));
        top.AddChild(Row(Ui.IconRect("hud/money", 22), _money));
        top.AddChild(Row(Ui.IconRect("hud/reputation", 22), _rep));
        column.AddChild(top);
        var energyRow = new HBoxContainer();
        energyRow.AddThemeConstantOverride("separation", 8);
        energyRow.AddChild(Ui.IconRect("hud/energy", 22));
        _energy = Ui.Bar(1, Ui.Green, 160);
        _energy.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        energyRow.AddChild(_energy);
        _energyText = Ui.Label("", Ui.Muted, wrap: false);
        energyRow.AddChild(_energyText);
        _room = Ui.Label("", Ui.Muted, wrap: false);
        energyRow.AddChild(_room);
        column.AddChild(energyRow);

        _crosshair = Ui.IconRect("hud/crosshair", CrosshairSize);
        _crosshair.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _crosshair.GrowHorizontal = Control.GrowDirection.Both;
        _crosshair.GrowVertical = Control.GrowDirection.Both;
        _root.AddChild(_crosshair);

        _prompt = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        _prompt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _prompt.OffsetTop = -110; _prompt.OffsetBottom = -70; _prompt.OffsetLeft = -400; _prompt.OffsetRight = 400;
        _root.AddChild(_prompt);

        _toasts = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _toasts.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _toasts.OffsetLeft = -420; _toasts.OffsetRight = -14; _toasts.OffsetTop = 12;
        _toasts.GrowHorizontal = Control.GrowDirection.Begin;
        _toasts.AddThemeConstantOverride("separation", 6);
        _root.AddChild(_toasts);
    }

    private static HBoxContainer Row(params Control[] items)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 4);
        foreach (var item in items) row.AddChild(item);
        return row;
    }

    /// <summary>Ganzes HUD ein-/ausblenden (am PC, D-013).</summary>
    public void ShowHud(bool visible) => _root.Visible = visible;

    /// <summary>Hinweis unten: „[E] Werkbank“ usw. Format „Taste|Text“, mehrere mit „;“ getrennt.</summary>
    public void SetPrompt(string? text, bool walking)
    {
        _crosshair.Visible = walking;
        var key = text is null ? null : text + GraphicsSettings.MouseHints; // nach dem Umschalten neu zeichnen
        if (key == _shownPrompt) return;
        _crosshair.Texture = Ui.Icon(text is null ? "hud/crosshair" : "hud/crosshair_use", CrosshairSize); // Rahmen = hier geht was
        _shownPrompt = key;
        Ui.Clear(_prompt);
        if (text is null) return;
        foreach (var hint in text.Split(';'))
        {
            var parts = hint.Split('|', 2);
            var card = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            card.AddThemeStyleboxOverride("panel", Ui.Box(new Color(Ui.Paper, 0.92f), border: 3, radius: 10, shadow: 3, pad: 8));
            card.AddChild(parts.Length == 2 ? Ui.KeyHint(parts[0], parts[1]) : Ui.Label(parts[0], wrap: false));
            _prompt.AddChild(card);
        }
    }

    public override void _Process(double delta)
    {
        var minutes = (int)(_game.HourOfDay * 60);
        _time.Text = $"W{_game.Clock.Week} · Tag {_game.Clock.Day} · {minutes / 60:00}:{minutes % 60:00}";
        _night.Visible = _game.IsNight;
        _money.Text = Ui.Euro(_game.Wallet.Balance);
        _money.AddThemeColorOverride("font_color", _game.Wallet.Balance < 0 ? Ui.Red : Ui.Ink);
        _rep.Text = $"Ruf {_game.Reputation.Value}";
        _energy.Value = _game.Energy / 100;
        _energy.AddThemeStyleboxOverride("fill", Ui.Box(_game.Tired ? Ui.Red : _game.Energy < 50 ? Ui.Warn : Ui.Green, border: 0, radius: 6, shadow: 0, pad: 0));
        _energyText.Text = $"{_game.Energy:0}{(_game.Tired ? " müde" : "")}{(_game.Jittery ? " zittrig" : "")}";
        _room.Text = $"· {_game.RoomCelsius:0} °C · {_game.TotalWatts} W{(_game.FuseTripped ? " · SICHERUNG!" : "")}";
        _room.AddThemeColorOverride("font_color", _game.FuseTripped || _game.RoomCelsius > Sim.Tuning.TemperatureAlertCelsius ? Ui.Red : Ui.Muted);
    }

    /// <summary>Kurze Meldung oben rechts.</summary>
    public void Notify(string text, double seconds = 3, bool critical = false)
    {
        if (_toasts is null) return;
        var label = Ui.Label(text.Length > 200 ? text[..200] + " …" : text);
        var card = Ui.Card(critical ? new Color("ffe1dc") : new Color(Ui.Paper, 0.95f), label);
        card.MouseFilter = Control.MouseFilterEnum.Ignore;
        _toasts.AddChild(card);
        while (_toasts.GetChildCount() > 5)
        {
            var oldest = _toasts.GetChild(0);
            _toasts.RemoveChild(oldest); // QueueFree allein entfernt erst später: sonst Endlosschleife
            oldest.QueueFree();
        }
        GetTree().CreateTimer(seconds).Timeout += () => { if (IsInstanceValid(card)) card.QueueFree(); };
    }

    private void ShowStatement(WeeklyStatement s)
    {
        var box = new VBoxContainer();
        box.AddChild(Ui.Title($"Wochenbericht Woche {s.Week}", 20));
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 24);
        void Row(string name, decimal value)
        {
            grid.AddChild(Ui.Label(name, wrap: false));
            var v = Ui.Label(Ui.Euro(value), value < 0 ? Ui.Red : Ui.Ink, wrap: false);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            grid.AddChild(v);
        }
        Row("Einnahmen", s.Income);
        Row("Gutschriften", -s.SlaCredits);
        Row("Strom", -s.Electricity);
        Row("Netto", s.Net);
        box.AddChild(grid);
        box.AddChild(Ui.Label($"Ruf {s.ReputationChange:+0;-0;0}" + (s.CancelledCustomers.Count > 0 ? $" · Gekündigt: {string.Join(", ", s.CancelledCustomers)}" : ""), Ui.Muted));
        var card = Ui.Card(Ui.Yellow, box);
        card.MouseFilter = Control.MouseFilterEnum.Ignore;
        _toasts.AddChild(card);
        Sfx.Play("ding", -8);
        GetTree().CreateTimer(10).Timeout += () => { if (IsInstanceValid(card)) card.QueueFree(); };
    }
}
