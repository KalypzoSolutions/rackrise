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
    private DirectionalLight3D _sun = null!;
    private ProceduralSkyMaterial _sky = null!;
    private SpotLight3D? _windowLight;
    private Node3D? _sunPatch;
    private StaticBody3D? _doorBody;
    private bool _doorBodyOpen;
    private readonly List<OmniLight3D> _streetLamps = [];
    private const float DetailRange = 25f; // design.md Numbers „Sichtweite Detail-Stufe draußen“
    private const int OutdoorLightBudget = 10; // design.md Numbers „Lichter draußen gleichzeitig“
    private Node3D? _house;
    private readonly List<Node3D> _nightGroups = [];
    private readonly List<Node3D> _detailGroups = [];
    private OmniLight3D? _tvLight, _outdoorLamp;
    private Node3D? _outdoorLampGlow;
    private SpotLight3D? _doorLight;
    private double _outdoorLampTimer;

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
        // Dünne Wände (10 cm) lassen flache Morgensonne in die hintere linke Ecke lecken: dicke, unsichtbare Schattenwerfer außen
        // an linker und hinterer Wand und auf dem Dach (rechte Wand mit Fenster und Torseite bleiben offen).
        foreach (var (size, center) in new[]
                 {
                     (new Vector3(0.6f, 3.2f, 6.8f), new Vector3(-3.35f, 1.5f, -0.1f)),
                     (new Vector3(7.2f, 3.2f, 0.6f), new Vector3(0, 1.5f, -3.4f)),
                     (new Vector3(7.2f, 0.4f, 6.8f), new Vector3(0, 2.95f, -0.1f)),
                 })
            AddChild(new MeshInstance3D
            {
                Name = "Schattenwand", Mesh = new BoxMesh { Size = size }, Position = center,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
            });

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
        _house = Models.Spawn("garage/player_house.glb"); // eigenes Haus links an der Garage (D-026), Pivot wie die Garage
        foreach (var scene in new[] { _street, _house })
        {
            if (scene is null) continue;
            AddChild(scene);
            if (Models.Find(scene, "lights_night") is { } night) _nightGroups.Add(night);
            _detailGroups.AddRange(scene.FindChildren("house_*_details", "Node3D", true, false).OfType<Node3D>());
        }
        if (_street is not null)
            for (var i = 0; Models.Find(_street, $"anchor_lamp_light_{i}") is { } anchor; i++)
                AddOutdoorLight(anchor, 9, 1.4f);
        // Haustür- und Außenlampen, solange das Budget reicht (Laternen zuerst).
        foreach (var scene in new[] { _house, _street })
            if (scene is not null)
                foreach (var anchor in scene.FindChildren("anchor_*light*", "Node3D", true, false).OfType<Node3D>())
                    if (!anchor.Name.ToString().StartsWith("anchor_lamp_light_") && anchor.Name != "anchor_tv_light" && _streetLamps.Count < OutdoorLightBudget)
                        AddOutdoorLight(anchor, 4, 0.8f);
        if (_house is not null && Models.Find(_house, "anchor_tv_light") is { } tv)
        {
            AddChild(_tvLight = new OmniLight3D { OmniRange = 3.5f, LightEnergy = 0.8f, LightColor = new Color(0.56f, 0.7f, 1f), Visible = false });
            _tvLight.GlobalPosition = tv.GlobalPosition;
        }
        _sunPatch = room is not null ? Models.Find(room, "sun_patch") : null;
        if (room is not null)
        {
            if (Models.Find(room, "lights_night") is { } roomNight) _nightGroups.Add(roomNight);
            _outdoorLampGlow = Models.Find(room, "outdoor_lamp_glow");
            if (Models.Find(room, "anchor_outdoor_lamp_light") is { } outdoor)
            {
                AddChild(_outdoorLamp = new OmniLight3D { OmniRange = 6, LightEnergy = 1.2f, LightColor = new Color(1f, 0.88f, 0.65f), Visible = false });
                _outdoorLamp.GlobalPosition = outdoor.GlobalPosition;
            }
            // Garagenlicht fällt nachts durchs offene Tor auf die Einfahrt.
            var doorLight = RoomPos("anchor_door_light", new Vector3(0, 2.0f, 2.8f));
            AddChild(_doorLight = new SpotLight3D
            {
                Transform = new Transform3D(Basis.LookingAt(new Vector3(0, -0.8f, 1), Vector3.Up), doorLight),
                SpotRange = 6, SpotAngle = 40, SpotAttenuation = 0.8f, LightEnergy = 0.9f, LightColor = new Color(0.9f, 0.96f, 1f), Visible = false,
            });
        }
        // Verbindungstür zum Haus: zu, Klick gibt nur einen Spruch (Regel 7).
        var houseDoor = RoomPos("anchor_house_door", new Vector3(-2.95f, 1.0f, 0.1f));
        AddSolid("Verbindungstür", new Vector3(0.1f, 2.0f, 0.9f), new Vector3(-GarageSize.X / 2 + 0.1f, 1.0f, houseDoor.Z), Colors.Gray, "haustuer", visible: false);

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
        foreach (var group in _nightGroups) group.Visible = night;
        foreach (var lamp in _streetLamps) lamp.Visible = night && _street?.Visible == true;
        if (_tvLight is not null)
        {
            // Pingels Fernseher: flackert unregelmäßig blau (spätabends an).
            _tvLight.Visible = night && (hour is > 19f or < 1f) && _street?.Visible == true;
            if (_tvLight.Visible && Engine.GetProcessFrames() % 6 == 0) _tvLight.LightEnergy = (float)GD.RandRange(0.3, 1.1);
        }
        // Außenlampe über dem Tor mit Bewegungsmelder: an, solange man nachts draußen steht, dann noch 20 s.
        var outside = _player.GlobalPosition.Z > GarageSize.Z / 2 - 0.1f;
        _outdoorLampTimer = outside && night ? 20 : Math.Max(0, _outdoorLampTimer - GetProcessDeltaTime());
        var outdoorOn = _outdoorLampTimer > 0 && !_game.FuseTripped;
        if (_outdoorLamp is not null) _outdoorLamp.Visible = outdoorOn;
        if (_outdoorLampGlow is not null) _outdoorLampGlow.Visible = outdoorOn;
        if (_doorLight is not null)
            _doorLight.Visible = night && _game.DoorOpen && (_lamp.Visible || _serverLights.Values.Any(l => IsInstanceValid(l) && l.Visible));
        UpdateReflections(day);

        // Kulisse nur, wenn das Tor offen ist (oder aufgeht) oder der Blick zum Fenster rechts geht.
        if (_street is not null)
        {
            var look = -_player.Camera.GlobalBasis.Z;
            var doorAnimating = _roomAnim?.IsPlaying() == true;
            _street.Visible = _game.DoorOpen || doorAnimating || look.X > 0.35f || _player.GlobalPosition.Z > GarageSize.Z / 2 - 0.2f;
            if (_house is not null) _house.Visible = _street.Visible;
        }
    }

    private void AddOutdoorLight(Node3D anchor, float range, float energy)
    {
        var lamp = new OmniLight3D { OmniRange = range, LightEnergy = energy, LightColor = new Color(1f, 0.85f, 0.55f), Visible = false };
        AddChild(lamp);
        lamp.GlobalPosition = anchor.GlobalPosition;
        _streetLamps.Add(lamp);
    }
}
