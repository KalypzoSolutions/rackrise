using Godot;
using RackRise.Sim;
using RackRise.Sim.Economy;

namespace RackRise.Client;

/// <summary>Anzeige oben links (Zeit, Kasse, Ruf), Fadenkreuz, Interaktions-Hinweis, Wochenabrechnung.</summary>
public partial class Hud : CanvasLayer
{
    private readonly Sim.Game _game;
    private Label _status = null!;
    private Label _prompt = null!;
    private Label _crosshair = null!;
    private Label _toast = null!;
    private double _toastSeconds;

    public Hud(Sim.Game game)
    {
        _game = game;
        _game.WeekBilled += ShowStatement;
        _game.MailArrived += text => Notify(text, 4);
        _game.AlertRaised += alert => Notify($"Wachhund: {alert.Text}", 5);
    }

    public override void _Ready()
    {
        _status = new Label { Position = new Vector2(16, 12) };
        _status.AddThemeFontSizeOverride("font_size", 18);
        Outlined(_status);
        AddChild(_status);

        _crosshair = new Label { Text = "+", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _crosshair.SetAnchorsPreset(Control.LayoutPreset.Center);
        Outlined(_crosshair);
        AddChild(_crosshair);

        _prompt = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _prompt.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _prompt.OffsetTop = -90; _prompt.OffsetLeft = -300; _prompt.OffsetRight = 300;
        _prompt.AddThemeFontSizeOverride("font_size", 18);
        Outlined(_prompt);
        AddChild(_prompt);

        _toast = new Label { Visible = false, Position = new Vector2(16, 48) };
        _toast.AddThemeFontOverride("font", Ui.Mono);
        Outlined(_toast);
        AddChild(_toast);
    }

    /// <summary>Dunkler Rand um HUD-Text, damit er auf der hellen Comic-Garage lesbar bleibt.</summary>
    private static void Outlined(Label label)
    {
        label.AddThemeColorOverride("font_outline_color", new Color(0.118f, 0.106f, 0.18f));
        label.AddThemeConstantOverride("outline_size", 6);
    }

    public void SetPrompt(string? text, bool walking)
    {
        _prompt.Text = text ?? "";
        _crosshair.Visible = walking;
    }

    public override void _Process(double delta)
    {
        var dayFraction = _game.Clock.TotalDays - (_game.Clock.Day - 1);
        var minutes = (int)(dayFraction * 24 * 60);
        _status.Text = $"Woche {_game.Clock.Week} · Tag {_game.Clock.Day} · {minutes / 60:00}:{minutes % 60:00}" +
                       $"   Kasse: {Ui.Euro(_game.Wallet.Balance)}   Ruf: {_game.Reputation.Value}";
        _status.Modulate = _game.Wallet.Balance < 0 ? Ui.Bad : Colors.White;

        if (_toastSeconds > 0 && (_toastSeconds -= delta) <= 0) _toast.Visible = false;
    }

    /// <summary>Kurze Meldung oben links (z. B. "Gespeichert").</summary>
    public void Notify(string text, double seconds = 3)
    {
        _toast.Text = text;
        _toast.Visible = true;
        _toastSeconds = seconds;
    }

    private void ShowStatement(WeeklyStatement s)
    {
        _toast.Text = $"Abrechnung Woche {s.Week}\n" +
                      $"  Einnahmen   {Ui.Euro(s.Income),12}\n" +
                      $"  Gutschriften{Ui.Euro(-s.SlaCredits),12}\n" +
                      $"  Strom       {Ui.Euro(-s.Electricity),12}\n" +
                      $"  Netto       {Ui.Euro(s.Net),12}\n" +
                      $"  Ruf         {s.ReputationChange,12:+0;-0;0}" +
                      (s.CancelledCustomers.Count > 0 ? $"\n  Gekündigt: {string.Join(", ", s.CancelledCustomers)}" : "");
        _toast.Visible = true;
        _toastSeconds = 10;
    }
}
