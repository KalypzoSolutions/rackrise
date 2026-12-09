using Godot;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Licht und Spiegelungen (docs/features/graphics/design.md Regeln 10–12, D-026): Server, Switches und Router leuchten in den Raum,
/// der Monitor strahlt auf Tastatur und Stuhl, Reflection Probes in Garage und Einfahrt, SSR nur auf „Hoch“.
/// </summary>
public partial class Main
{
    private const float ServerLightRange = 1.2f;   // design.md Numbers „Server-Licht Reichweite“
    private const float ServerLightEnergy = 0.25f; // design.md Numbers „Server-Licht Helligkeit (Betrieb)“
    private static readonly int[] ServerLightBudget = [0, 12, 32]; // Niedrig / Mittel / Hoch
    private const double ProbeRefreshMinutes = 15; // design.md Numbers „Probe neu rendern in der Dämmerung“

    private Godot.Environment _env = null!;
    private readonly Dictionary<Server, OmniLight3D> _serverLights = [];
    private SpotLight3D? _monitorLight;
    private ReflectionProbe? _probeInside, _probeOutside;
    private int _appliedQuality = -1;
    private string _probeState = "";
    private int _probeRefreshFrames;

    private void BuildLighting()
    {
        if (_screen is not null)
        {
            // Bildschirm schaut nach +Z des Monitors; Licht knapp davor, leicht nach unten auf die Tastatur.
            var basis = _screen.GlobalBasis.Orthonormalized();
            var forward = basis.Z;
            _monitorLight = new SpotLight3D
            {
                Transform = new Transform3D(Basis.LookingAt(forward + Vector3.Down * 0.35f, Vector3.Up), _screen.GlobalPosition + forward * 0.05f),
                SpotRange = 1.6f, SpotAngle = 70, SpotAttenuation = 1.2f, LightEnergy = 0.6f, LightSpecular = 0.2f,
                LightColor = new Color(0.62f, 0.78f, 1f),
            };
            AddChild(_monitorLight);
        }
        AddChild(_probeInside = new ReflectionProbe
        {
            Position = new Vector3(0, GarageSize.Y / 2, 0), Size = GarageSize, BoxProjection = true, Interior = true,
            UpdateMode = ReflectionProbe.UpdateModeEnum.Once,
        });
        AddChild(_probeOutside = new ReflectionProbe
        {
            Position = new Vector3(0, 3, 12), Size = new Vector3(40, 12, 26), OriginOffset = new Vector3(0, -1.3f, -6.5f),
            UpdateMode = ReflectionProbe.UpdateModeEnum.Once, MaxDistance = 60,
        });
    }

    /// <summary>Ein kleines Licht vor der Front jedes Servers (Farbe wie seine LEDs), ab dem Budget nur noch die nächsten.</summary>
    private void UpdateServerLights()
    {
        var quality = GraphicsSettings.Quality;
        foreach (var gone in _serverLights.Keys.Where(s => !_rackServers.ContainsKey(s)).ToList())
        {
            if (IsInstanceValid(_serverLights[gone])) _serverLights[gone].QueueFree();
            _serverLights.Remove(gone);
        }
        // Laufende Router/Switches zuerst (wenige), der Rest des Budgets geht an die nächsten Server.
        var budget = quality > 0 && !_game.FuseTripped ? ServerLightBudget[quality] : 0;
        var devicesLit = _devices.Keys.Where(d => (d.Live || d.Hung) && d.Kind != DeviceKind.PowerStrip).Take(budget).ToHashSet();
        foreach (var (device, (node, _)) in _devices)
        {
            if (device.Kind == DeviceKind.PowerStrip) continue;
            var deviceLight = node.GetNodeOrNull<OmniLight3D>("Geraetelicht");
            if (deviceLight is null && devicesLit.Contains(device))
                node.AddChild(deviceLight = new OmniLight3D
                {
                    Name = "Geraetelicht", Position = new Vector3(0, 0.08f, 0.25f), OmniRange = 0.9f, OmniAttenuation = 1.6f,
                    LightEnergy = ServerLightEnergy * 0.7f, LightColor = new Color(0.23f, 0.89f, 0.42f), LightSpecular = 0.3f,
                });
            if (deviceLight is null) continue;
            deviceLight.Visible = devicesLit.Contains(device);
            // Aufgehängt (D-029): rot statt grün.
            deviceLight.LightColor = device.Hung ? new Color(1f, 0.23f, 0.23f) : new Color(0.23f, 0.89f, 0.42f);
        }
        var camera = _player.Camera.GlobalPosition;
        // shortcut: nur die nächsten N Server haben ein Licht (statt gemeinsamem Licht je Regal); reicht bis ~30 Server.
        var lit = _rackServers.Where(kv => kv.Value.State is not (null or RackState.Off) && kv.Value.Node.Visible)
            .OrderBy(kv => kv.Value.Node.GlobalPosition.DistanceSquaredTo(camera))
            .Take(budget - devicesLit.Count).Select(kv => kv.Key).ToHashSet();
        foreach (var (server, visual) in _rackServers)
        {
            if (!_serverLights.TryGetValue(server, out var light))
            {
                if (!lit.Contains(server)) continue;
                light = new OmniLight3D
                {
                    Position = new Vector3(0, ServerSize.Y * 0.6f, ServerSize.Z / 2 + 0.2f),
                    OmniRange = ServerLightRange, OmniAttenuation = 1.6f, LightSpecular = 0.3f,
                };
                visual.Node.AddChild(light);
                _serverLights[server] = light;
            }
            if (!IsInstanceValid(light) || light.GetParent() != visual.Node) // Server wurde neu gespawnt (umgestellt)
            {
                if (IsInstanceValid(light)) light.QueueFree();
                _serverLights.Remove(server);
                continue; // nächstes Bild bekommt er ein neues Licht
            }
            light.Visible = lit.Contains(server);
            if (!light.Visible) continue;
            var ms = Time.GetTicksMsec();
            var error = server.HasBrokenPart || server.IsDegraded;
            var disk = visual.State == RackState.Busy || server.Job is not null;
            var (color, energy) = error ? (new Color(1f, 0.23f, 0.23f), ServerLightEnergy * (1.4f + Mathf.Sin(ms / 130f)))
                : disk ? (new Color(1f, 0.65f, 0.17f), ServerLightEnergy * (ms / 250 % 2 == 0 ? 1.2f : 0.7f))
                : (new Color(0.23f, 0.89f, 0.42f), ServerLightEnergy);
            light.LightColor = color;
            light.LightEnergy = energy;
        }

        if (_monitorLight is not null) _monitorLight.Visible = quality > 0 && _game.AdminPcOn && !_game.FuseTripped;
    }

    /// <summary>Grafik-Stufe anwenden (Regel 12) und Probes neu rendern, wenn sich Licht oder Tageszeit spürbar ändern.</summary>
    private void UpdateReflections(float day)
    {
        var quality = GraphicsSettings.Quality;
        if (quality != _appliedQuality)
        {
            _appliedQuality = quality;
            _env.SsrEnabled = quality == 2;
            if (_probeInside is not null) _probeInside.Visible = quality > 0;
            if (_probeOutside is not null) _probeOutside.Visible = quality > 0;
            foreach (var details in _detailGroups)
                foreach (var geo in details.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
                    geo.VisibilityRangeEnd = quality == 0 ? DetailRange : 0; // nur „Niedrig“ blendet Haus-Details aus (Regel 12)
            _probeState = "";
        }
        if (quality == 0) return;

        // Neu rendern bei Tag/Nacht-Stufe, Lampen, Tor – in der Dämmerung zusätzlich alle 15 Spielminuten.
        var dusk = day is > 0.02f and < 0.98f;
        var slot = dusk ? (int)(_game.HourOfDay * 60 / ProbeRefreshMinutes) : (day > 0.5f ? -1 : -2);
        var state = $"{slot}:{_lamp.Visible}:{_workLamp.Visible}:{_game.DoorOpen}";
        if (state != _probeState)
        {
            _probeState = state;
            _probeRefreshFrames = 2; // „Always“ für zwei Bilder, dann wieder „Once“: zwingt ein Neu-Rendern
        }
        if (_probeRefreshFrames > 0 && --_probeRefreshFrames >= 0)
        {
            var mode = _probeRefreshFrames > 0 ? ReflectionProbe.UpdateModeEnum.Always : ReflectionProbe.UpdateModeEnum.Once;
            if (_probeInside is not null) _probeInside.UpdateMode = mode;
            if (_probeOutside is not null) _probeOutside.UpdateMode = mode;
        }
    }
}
