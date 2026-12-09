using Godot;
using RackRise.Sim;

namespace RackRise.Client;

/// <summary>Stromzähler neben dem Sicherungskasten (power-heat Regel 9): Zählwerk zeigt den echten Stand, die Drehscheibe läuft mit dem Verbrauch.</summary>
public partial class Main
{
    private readonly Label3D[] _meterDigits = new Label3D[6];
    private MeshInstance3D? _meterMark;
    private double _meterPhase;

    private void BuildMeter()
    {
        if (_room is null || Models.Find(_room, "power_meter") is not { } meter) return;
        for (var i = 0; i < _meterDigits.Length; i++)
        {
            // Ziffern sitzen auf den schwarzen (letzte: rote) Rollen des Modells
            _meterDigits[i] = new Label3D
            {
                FontSize = 32, PixelSize = 0.0007f, Modulate = Colors.White, OutlineSize = 0,
                Position = new Vector3(-0.05f + i * 0.02f, 0.08f, 0.1065f), Shaded = false,
            };
            meter.AddChild(_meterDigits[i]);
        }
        _meterMark = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.014f, 0.009f, 0.002f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("d6372b"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            Position = new Vector3(0, 0.03f, 0.1065f),
        };
        meter.AddChild(_meterMark);
    }

    private void UpdateMeter(double delta)
    {
        if (_meterMark is null) return;
        var text = ((long)Math.Floor(_game.MeterKwh * 10) % 1_000_000).ToString("000000");
        for (var i = 0; i < _meterDigits.Length; i++) _meterDigits[i].Text = text[i].ToString();
        // Drehscheibe: eine Umdrehung pro Sekunde bei 400 W; die Marke ist nur auf der vorderen Hälfte zu sehen
        _meterPhase = (_meterPhase + delta * _game.TotalWatts / 400.0 * (_game.Clock.IsPaused ? 0 : 1)) % 1;
        _meterMark.Visible = _meterPhase < 0.5;
        _meterMark.Position = _meterMark.Position with { X = (float)(-0.055 + 0.11 * _meterPhase * 2) };
    }
}
