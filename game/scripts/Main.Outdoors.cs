using Godot;

namespace RackRise.Client;

/// <summary>
/// Draußen (docs/features/graphics/design.md, D-022): Himmel, Sonne mit Tag und Nacht, Vorstadtstraße vor dem Tor,
/// Laternen und Hausfenster nachts, begehbare Einfahrt bis zum Bürgersteig.
/// </summary>
public partial class Main
{
    private const float SunShadowDistance = 40f;
    private const float WalkOutsideToZ = 7.6f; // bis kurz vor den Bordstein
    private Node3D? _street;
    private Node3D? _streetNight;
    private DirectionalLight3D _sun = null!;
    private ProceduralSkyMaterial _sky = null!;
    private SpotLight3D? _windowLight;
    private Node3D? _sunPatch;
    private StaticBody3D? _doorBody;
    private bool _doorBodyOpen;
    private readonly List<OmniLight3D> _streetLamps = [];

    private Godot.Environment BuildSkyEnvironment()
    {
        _sky = new ProceduralSkyMaterial { SunAngleMax = 20, SkyCurve = 0.12f, GroundBottomColor = new Color(0.3f, 0.45f, 0.25f) };
        return new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = _sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.75f, 0.72f, 0.7f),
            AmbientLightEnergy = 0.3f, // niedrig, damit die Schalter etwas ausmachen; Tageslicht hält den Raum lesbar
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            GlowEnabled = true,
        };
    }

    private void BuildOutdoors(Node3D? room)
    {
        // Die Garage soll die Sonne abhalten: Wände und Decke werfen von beiden Seiten Schatten.
        if (room is not null)
            foreach (var mesh in room.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided;

        _sun = new DirectionalLight3D
        {
            Name = "Sonne",
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits,
            DirectionalShadowMaxDistance = SunShadowDistance,
            LightColor = new Color(1f, 0.95f, 0.85f),
            ShadowBlur = 1.5f,
        };
        AddChild(_sun);

        _street = Models.Spawn("garage/street_scene.glb");
        if (_street is not null)
        {
            AddChild(_street);
            _streetNight = Models.Find(_street, "lights_night");
            for (var i = 0; Models.Find(_street, $"anchor_lamp_light_{i}") is { } anchor; i++)
            {
                var lamp = new OmniLight3D { OmniRange = 9, LightEnergy = 1.4f, LightColor = new Color(1f, 0.85f, 0.55f), Visible = false };
                AddChild(lamp);
                lamp.GlobalPosition = anchor.GlobalPosition;
                _streetLamps.Add(lamp);
            }
        }
        _sunPatch = room is not null ? Models.Find(room, "sun_patch") : null;

        // Draußen laufen: Einfahrt und Bürgersteig sind begehbar, dahinter unsichtbare Grenze (Kalle-Spruch beim Anlaufen).
        var w = GarageSize;
        var depth = WalkOutsideToZ - w.Z / 2;
        AddSolid("Einfahrt", new Vector3(w.X, 0.1f, depth), new Vector3(0, -0.05f, w.Z / 2 + depth / 2), Colors.Gray, visible: false);
        AddSolid("Grenze vorn", new Vector3(w.X + 0.2f, 3f, 0.1f), new Vector3(0, 1.5f, WalkOutsideToZ), Colors.Gray, "grenze", visible: false);
        AddSolid("Grenze links", new Vector3(0.1f, 3f, depth), new Vector3(-w.X / 2, 1.5f, w.Z / 2 + depth / 2), Colors.Gray, "grenze", visible: false);
        AddSolid("Grenze rechts", new Vector3(0.1f, 3f, depth), new Vector3(w.X / 2, 1.5f, w.Z / 2 + depth / 2), Colors.Gray, "grenze", visible: false);
        const float opening = 2.4f; // Toröffnung (MODELLE.md 8)
        var side = (w.X - opening) / 2;
        AddSolid("Vorderwand links", new Vector3(side, w.Y, 0.1f), new Vector3(-(opening + side) / 2, w.Y / 2, w.Z / 2), Colors.Gray, visible: false);
        AddSolid("Vorderwand rechts", new Vector3(side, w.Y, 0.1f), new Vector3((opening + side) / 2, w.Y / 2, w.Z / 2), Colors.Gray, visible: false);
    }

    /// <summary>Tor offen: durchgehen geht, nur oben unter der Decke bleibt das aufgeklappte Tor zum Zumachen anklickbar.</summary>
    private void UpdateDoorCollision()
    {
        if (_doorBody is null || _doorBodyOpen == _game.DoorOpen) return;
        _doorBodyOpen = _game.DoorOpen;
        var w = GarageSize;
        var shape = (BoxShape3D)_doorBody.GetChild<CollisionShape3D>(0).Shape;
        shape.Size = _doorBodyOpen ? new Vector3(2.4f, 0.4f, 1.2f) : new Vector3(w.X, w.Y, 0.1f);
        _doorBody.Position = _doorBodyOpen ? new Vector3(0, w.Y - 0.3f, w.Z / 2 - 0.6f) : new Vector3(0, w.Y / 2, w.Z / 2);
    }

    /// <summary>Sonne, Himmel, Fensterlicht und Straßenbeleuchtung nach der Spieluhr; Straße nur zeichnen, wenn man sie sehen kann.</summary>
    private void UpdateOutdoors()
    {
        UpdateDoorCollision();
        var hour = (float)_game.HourOfDay;
        var day = Mathf.SmoothStep(5.5f, 7.5f, hour) * (1 - Mathf.SmoothStep(18.5f, 20.5f, hour));

        // Sonne: geht im Osten (−X) auf, steht mittags im Süden hinter den Häusern gegenüber (+Z), Abend im Westen.
        var arc = Mathf.Clamp((hour - 6f) / 12f, 0f, 1f) * Mathf.Pi;
        var elevation = Mathf.Max(0.08f, Mathf.Sin(arc)) * Mathf.DegToRad(55);
        var toSun = new Vector3(-Mathf.Cos(arc), Mathf.Sin(elevation), 0.6f).Normalized();
        _sun.LookAtFromPosition(toSun * 50, Vector3.Zero, Vector3.Up);
        _sun.LightEnergy = 1.25f * day;
        _sun.Visible = day > 0.02f;

        _sky.SkyTopColor = new Color(0.04f, 0.06f, 0.16f).Lerp(new Color(0.32f, 0.58f, 0.92f), day);
        _sky.SkyHorizonColor = new Color(0.1f, 0.12f, 0.24f).Lerp(new Color(0.75f, 0.86f, 0.96f), day);
        _sky.GroundHorizonColor = _sky.SkyHorizonColor;
        _sky.EnergyMultiplier = Mathf.Lerp(0.35f, 1f, day);

        if (_windowLight is not null) _windowLight.LightEnergy = 1.6f * day;
        if (_sunPatch is not null) _sunPatch.Visible = day > 0.5f;

        var night = day < 0.35f;
        if (_streetNight is not null) _streetNight.Visible = night;
        foreach (var lamp in _streetLamps) lamp.Visible = night && _street?.Visible == true;

        // Kulisse nur, wenn das Tor offen ist (oder aufgeht) oder der Blick zum Fenster rechts geht.
        if (_street is not null)
        {
            var look = -_player.Camera.GlobalBasis.Z;
            var doorAnimating = _roomAnim?.IsPlaying() == true;
            _street.Visible = _game.DoorOpen || doorAnimating || look.X > 0.35f || _player.GlobalPosition.Z > GarageSize.Z / 2 - 0.2f;
        }
    }
}
