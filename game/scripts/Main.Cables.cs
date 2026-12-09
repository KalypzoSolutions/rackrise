using Godot;
using RackRise.Sim;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Kabel durch den Raum (Zusammenbau Regel 13, D-019): Kabelende in die Hand nehmen, durch die Garage gehen
/// (der Weg wird als Stützpunkte gemerkt), an Leiste, Wandsteckdose, Router oder Switch einstecken. Kabel liegen als Rohr auf dem Boden.
/// </summary>
public partial class Main
{
    private static readonly string[] WallSocketNodes = ["socket_door", "socket_bench", "socket_shelf"];
    private static readonly Vector3[] WallSocketFallback = [new(1.76f, 1.13f, 2.95f), new(-0.86f, 1.1f, -2.95f), new(2.95f, 0.35f, -1.8f)];
    private static readonly Color PowerColor = new(0.12f, 0.12f, 0.14f);
    private static readonly Color LanColor = new(0.243f, 0.486f, 0.812f); // kabel_blau #3E7CCF
    private const float PowerRadius = 0.0042f; // Kaltgerätekabel ca. 8 mm
    private const float LanRadius = 0.0031f;   // Patchkabel ca. 6 mm
    private const float FloorY = 0.0045f;
    private const float RoomHalf = 2.93f;      // Kabel bleiben in der Garage
    private const float RouteStep = 0.5f;
    private const int MaxRoutePoints = 40;

    /// <summary>Kabelende in der Hand: vom Server oder vom Gerät, Strom oder Netz, mit dem bisher gelaufenen Weg.</summary>
    private sealed class CableHand(Server? server, GarageDevice? device, bool power)
    {
        public Server? Server { get; } = server;
        public GarageDevice? Device { get; } = device;
        public bool Power { get; } = power;
        public List<Vector3> Points { get; } = [];
    }

    private CableHand? _hand;
    private Node3D _cableRoot = null!;
    private MeshInstance3D _handCable = null!;
    private string _cableSignature = "";

    private void BuildCables()
    {
        AddChild(_cableRoot = new Node3D { Name = "Kabel" });
        AddChild(_handCable = new MeshInstance3D { Name = "Kabel in der Hand" });
        for (var i = 0; i < WallSocketNodes.Length; i++)
            AddSolid($"Steckdose {i}", new Vector3(0.2f, 0.2f, 0.2f), WallSocket(i), Colors.White, $"wand:{i}", visible: false);
    }

    private Vector3 WallSocket(int i) => RoomPos(WallSocketNodes[i], WallSocketFallback[i]);

    // ---------- Positionen ----------

    private Vector3? PortPosition(PortRef port) => PortEnd(port)?.Pos;

    /// <summary>Platz mit Richtung, in die der Stecker herausschaut (Leiste nach oben, Router/Switch nach vorn, Wand in den Raum).</summary>
    private (Vector3 Pos, Vector3 Out)? PortEnd(PortRef port)
    {
        if (port.DeviceId == Game.WallId)
        {
            var w = WallSocket(port.Port);
            var outward = Mathf.Abs(w.X) > Mathf.Abs(w.Z) ? new Vector3(-Mathf.Sign(w.X), 0, 0) : new Vector3(0, 0, -Mathf.Sign(w.Z));
            return (w, outward);
        }
        var device = _game.DeviceById(port.DeviceId);
        if (device is null) return null;
        if (device.Carried) return (HandPosition, Vector3.Down);
        if (!_devices.TryGetValue(device, out var shown)) return null;
        var name = device.Kind == DeviceKind.PowerStrip ? $"socket_{port.Port}" : $"port_{port.Port}";
        var pos = Models.Find(shown.Node, name) is Node3D n ? n.GlobalPosition : shown.Node.GlobalPosition + new Vector3(0, 0.03f, 0);
        return (pos, device.Kind == DeviceKind.PowerStrip ? Vector3.Up : shown.Node.GlobalBasis.Z.Normalized());
    }

    /// <summary>Buchse hinten am Server (Netzteil oben rechts, Netzwerk unten links von hinten gesehen).</summary>
    private (Vector3 Pos, Vector3 Out)? ServerJack(Server server, bool power)
    {
        if (!_rackServers.TryGetValue(server, out var visual)) return null;
        // shortcut: feste Lage der Buchsen für alle Gehäuse; erst mit eigenen Empties im Servermodell genauer.
        var local = power ? new Vector3(0.06f, 0.375f, -ServerSize.Z / 2 - 0.004f) : new Vector3(-0.05f, 0.14f, -ServerSize.Z / 2 - 0.004f);
        return (visual.Node.GlobalTransform * local, -visual.Node.GlobalBasis.Z.Normalized());
    }

    private (Vector3 Pos, Vector3 Out)? DeviceJack(GarageDevice device)
    {
        if (device.Carried) return (HandPosition, Vector3.Down);
        if (!_devices.TryGetValue(device, out var shown)) return null;
        var size = DeviceSize(device.Kind);
        var b = shown.Node.GlobalBasis;
        return device.Kind == DeviceKind.PowerStrip
            ? (shown.Node.GlobalTransform * new Vector3(-size.X / 2 - 0.004f, 0.022f, 0), -b.X.Normalized()) // Kabel kommt seitlich raus
            : (shown.Node.GlobalTransform * new Vector3(size.X * 0.3f, 0.025f, -size.Z / 2 - 0.004f), -b.Z.Normalized());
    }

    private Vector3 HandPosition => _player.Camera.GlobalPosition - _player.Camera.GlobalBasis.Z * 0.45f - _player.Camera.GlobalBasis.Y * 0.28f;

    // ---------- Kabel nehmen und einstecken ----------

    private void TakeCable(Server server, bool power)
    {
        ClosePanel();
        if (_game.CarriedServer is not null || _game.CarriedDevice is not null)
        {
            _hud.Notify("Hände voll. Erst abstellen, dann Kabel.");
            return;
        }
        _hand = new CableHand(server, null, power);
        _player.PlayArms("grab");
        _hud.Notify(power
            ? "Stromkabel in der Hand. Zur Steckdosenleiste oder Wandsteckdose gehen, E steckt ein. G lässt fallen."
            : "Netzkabel in der Hand. Zum Router oder Switch gehen, E steckt ein. G lässt fallen.", 6);
    }

    private void TakeDeviceCable(GarageDevice device)
    {
        ClosePanel();
        if (_game.CarriedServer is not null || _game.CarriedDevice is not null)
        {
            _hud.Notify("Hände voll. Erst abstellen, dann Kabel.");
            return;
        }
        _hand = new CableHand(null, device, device.Kind == DeviceKind.PowerStrip);
        _player.PlayArms("grab");
        _hud.Notify(device.Kind == DeviceKind.PowerStrip
            ? "Leistenkabel in der Hand. Wandsteckdose oder eine andere Leiste, E steckt ein."
            : "Switch-Kabel in der Hand. Zum Router oder einem anderen Switch, E steckt ein.", 6);
    }

    private void DropCable()
    {
        _hand = null;
        _hud.Notify("Kabel fallen gelassen. Es rollt sich beleidigt wieder auf.");
    }

    /// <summary>Freier, passender Platz am Ziel, auf das man schaut (Wandsteckdose oder Gerät).</summary>
    private PortRef? HandTarget(string? target)
    {
        if (_hand is null || target is null) return null;
        IEnumerable<PortRef> ports = target switch
        {
            { } t when t.StartsWith("wand:") && int.TryParse(t[5..], out var i) => [new PortRef(Game.WallId, i)],
            { } t when t.StartsWith("device:") && FindDevice(t) is { } d && d != _hand.Device =>
                Enumerable.Range(0, _game.PortCount(d.Id)).Select(p => new PortRef(d.Id, p)),
            _ => [],
        };
        return ports.FirstOrDefault(p => _game.IsPortFree(p) && (_hand.Power ? _game.IsPowerPort(p) : _game.IsNetworkPort(p)));
    }

    private string HandPrompt(string? target)
    {
        var drop = "G|Kabel fallen lassen";
        if (target is null) return drop;
        if (HandTarget(target) is not null) return "E|Einstecken;" + drop;
        var wrong = target.StartsWith("wand:") || target.StartsWith("device:");
        return wrong ? $"{(_hand!.Power ? "Hier ist kein Platz für Strom frei" : "Hier ist kein Netzwerk-Port frei")};{drop}" : drop;
    }

    private void PlugHand(string? target)
    {
        if (_hand is null) return;
        if (HandTarget(target) is not { } port)
        {
            _hud.Notify(_hand.Power ? "Da passt der Stecker nicht. Leiste oder Wandsteckdose mit freiem Platz suchen." : "Netzkabel gehören in den Router oder einen Switch mit freiem Port.");
            return;
        }
        var route = _hand.Points.Select(p => new CablePoint(p.X, p.Y, p.Z)).ToList();
        var result = _hand switch
        {
            { Server: { } s, Power: true } => _game.ConnectPower(s, port, route),
            { Server: { } s } => _game.ConnectNetwork(s, port, route),
            { Device: { } d } => _game.PlugDevice(d, port, route),
            _ => ActionResult.Fail("?"),
        };
        if (!result.Ok)
        {
            _hud.Notify(result.Reason!);
            return;
        }
        _player.PlayArms("insert");
        Sfx.Play("klack", -10);
        _hud.Notify(CableComment(port), 4);
        _hand = null;
    }

    private string CableComment(PortRef port) => _hand switch
    {
        { Device.Kind: DeviceKind.PowerStrip } when port.DeviceId != Game.WallId => "Leiste in Leiste. Kalle: „Mutig. Feuerlöscher steht neben dem Tor?“",
        { Device: not null } => "Steckt. Lämpchen an. Alles, was dranhängt, freut sich.",
        { Power: true } => "Stromkabel steckt. Vorne einschalten nicht vergessen.",
        _ => "Netzkabel steckt. Port-Lämpchen blinkt.",
    };

    // ---------- Zeichnen ----------

    private void UpdateCables()
    {
        if (_hand is { Server: { } hs } && !hs.IsPlaced || _hand is { Device: { } hd } && (hd.Carried || !_game.Devices.Contains(hd)))
            _hand = null; // Server aufgehoben oder Gerät weg: Kabel ist ab

        if (_hand is not null)
        {
            var feet = _player.GlobalPosition with { Y = 0.012f };
            if ((_hand.Points.Count == 0 || _hand.Points[^1].DistanceTo(feet) > RouteStep) && _hand.Points.Count < MaxRoutePoints) _hand.Points.Add(feet);
            var start = _hand.Server is { } s ? ServerJack(s, _hand.Power) : DeviceJack(_hand.Device!);
            _handCable.Mesh = start is { } a
                ? CableMesh(CablePath(a, _hand.Points, (HandPosition, Vector3.Down), 0), _hand.Power, endPlug: true, startPlug: true)
                : null;
        }
        else _handCable.Mesh = null;

        var signature = CableSignature();
        if (signature == _cableSignature) return;
        _cableSignature = signature;
        foreach (var child in _cableRoot.GetChildren()) child.QueueFree();

        var lane = 0; // Kabel liegen nebeneinander statt ineinander
        foreach (var server in _game.Servers)
        {
            AddCable(server.PowerPort, ServerJack(server, true), server.PowerRoute, true, lane++);
            AddCable(server.NetworkPort, ServerJack(server, false), server.NetworkRoute, false, lane++);
        }
        foreach (var device in _game.Devices)
            AddCable(device.Uplink, DeviceJack(device), device.UplinkRoute, device.Kind == DeviceKind.PowerStrip, lane++);

        // Freie, passende Plätze leuchten, solange ein Kabel in der Hand ist.
        if (_hand is not null)
            foreach (var port in _game.FreePorts(_hand.Power).Where(p => p.DeviceId != _hand.Device?.Id))
                if (PortPosition(port) is { } pos)
                    _cableRoot.AddChild(new MeshInstance3D
                    {
                        Mesh = new SphereMesh { Radius = 0.018f, Height = 0.036f, RadialSegments = 10, Rings = 6 },
                        Position = pos,
                        MaterialOverride = new StandardMaterial3D { AlbedoColor = Ui.Green, EmissionEnabled = true, Emission = Ui.Green, EmissionEnergyMultiplier = 1.5f },
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    });
    }

    private void AddCable(PortRef? port, (Vector3, Vector3)? jack, IReadOnlyList<CablePoint> route, bool power, int lane)
    {
        if (port is null || jack is not { } a || PortEnd(port) is not { } b) return;
        var points = route.Select(p => new Vector3((float)p.X, FloorY, (float)p.Z)).ToList();
        var offset = ((lane % 5) - 2) * 0.014f;
        _cableRoot.AddChild(new MeshInstance3D { Mesh = CableMesh(CablePath(a, points, b, offset), power, startPlug: true, endPlug: true) });
    }

    /// <summary>Was sich an Kabeln ändern kann: Plätze, Verläufe, Orte von Servern und Geräten, Kabel in der Hand.</summary>
    private string CableSignature()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var s in _game.Servers)
            sb.Append(s.Name).Append(s.PowerPort).Append(s.NetworkPort).Append(s.PowerRoute.Count).Append(s.NetworkRoute.Count)
              .Append(_rackServers.TryGetValue(s, out var v) ? v.Node.GlobalPosition.Snapped(0.01f) : Vector3.Zero).Append('|');
        foreach (var d in _game.Devices)
            sb.Append(d.Id).Append(d.Uplink).Append(d.UplinkRoute.Count).Append(d.Carried)
              .Append(_devices.TryGetValue(d, out var shown) ? shown.Node.GlobalPosition.Snapped(0.01f) : Vector3.Zero).Append('|');
        sb.Append(_hand is null ? "-" : $"{_hand.Power}{_hand.Device?.Id}");
        if (_game.Devices.Any(d => d.Carried)) sb.Append(HandPosition.Snapped(0.05f)); // getragene Leiste zieht ihre Kabel mit
        return sb.ToString();
    }

    /// <summary>
    /// Realistischer Verlauf: Stecker kommt gerade aus der Buchse, das Kabel hängt in einem Bogen bis auf den Boden,
    /// liegt dort geglättet auf dem gelaufenen Weg (seitlich versetzt je Kabel) und steigt am Ziel wieder im Bogen hoch.
    /// </summary>
    private static List<Vector3> CablePath((Vector3 Pos, Vector3 Out) from, List<Vector3> route, (Vector3 Pos, Vector3 Out) to, float lane)
    {
        var floorA = Landing(from);
        var floorB = Landing(to);
        var floor = new List<Vector3> { floorA };
        floor.AddRange(Simplify(route.Where(p => p.DistanceTo(floorA) > 0.3f && p.DistanceTo(floorB) > 0.3f).ToList(), 0.12f));
        floor.Add(floorB);
        floor = Chaikin(Chaikin(Chaikin(floor)));
        if (lane != 0) floor = Offset(floor, lane);

        var path = new List<Vector3>();
        path.AddRange(Drop(from, floor[0]));
        path.AddRange(floor.Skip(1).SkipLast(1));
        var rise = Drop(to, floor[^1]);
        rise.Reverse();
        path.AddRange(rise);
        return path;
    }

    /// <summary>Wo ein Kabel aus dieser Höhe auf dem Boden ankommt: ein Stück vor der Buchse, höher = weiter weg, nie in der Wand.</summary>
    private static Vector3 Landing((Vector3 Pos, Vector3 Out) end)
    {
        var flat = new Vector3(end.Out.X, 0, end.Out.Z);
        if (flat.LengthSquared() < 0.01f) flat = Vector3.Zero;
        var reach = 0.08f + Mathf.Min(end.Pos.Y, 1.2f) * 0.18f;
        var p = end.Pos + flat.Normalized() * reach;
        return new Vector3(Mathf.Clamp(p.X, -RoomHalf, RoomHalf), FloorY, Mathf.Clamp(p.Z, -RoomHalf, RoomHalf));
    }

    /// <summary>Hängender Bogen von der Buchse zum Boden (kubische Bézierkurve: gerade raus, dann Schwerkraft).</summary>
    private static List<Vector3> Drop((Vector3 Pos, Vector3 Out) end, Vector3 floor)
    {
        var h = Mathf.Max(0, end.Pos.Y - FloorY);
        var p0 = end.Pos;
        var p1 = end.Pos + end.Out * Mathf.Clamp(h * 0.25f, 0.03f, 0.12f);
        var p2 = new Vector3(floor.X, FloorY + Mathf.Min(h * 0.35f, 0.25f), floor.Z);
        var p3 = floor;
        var steps = Mathf.Clamp((int)(h * 14) + 4, 4, 16);
        return Enumerable.Range(0, steps + 1).Select(i => p0.BezierInterpolate(p1, p2, p3, i / (float)steps)).ToList();
    }

    /// <summary>Douglas-Peucker: Zittern beim Gehen raus, Ecken bleiben.</summary>
    private static List<Vector3> Simplify(List<Vector3> pts, float tolerance)
    {
        if (pts.Count < 3) return pts;
        var (index, dist) = (0, 0f);
        for (var i = 1; i < pts.Count - 1; i++)
        {
            var d = Geometry3D.GetClosestPointToSegment(pts[i], pts[0], pts[^1]).DistanceTo(pts[i]);
            if (d > dist) (index, dist) = (i, d);
        }
        if (dist <= tolerance) return [pts[0], pts[^1]];
        var left = Simplify(pts[..(index + 1)], tolerance);
        var right = Simplify(pts[index..], tolerance);
        return [.. left.SkipLast(1), .. right];
    }

    /// <summary>Chaikin-Glättung: weiche Bögen statt Knicke, Enden bleiben fest.</summary>
    private static List<Vector3> Chaikin(List<Vector3> p)
    {
        if (p.Count < 3) return p;
        var r = new List<Vector3> { p[0] };
        for (var i = 0; i < p.Count - 1; i++)
        {
            r.Add(p[i].Lerp(p[i + 1], 0.25f));
            r.Add(p[i].Lerp(p[i + 1], 0.75f));
        }
        r.Add(p[^1]);
        return r;
    }

    /// <summary>Kabel seitlich versetzen (in der Mitte voll, an den Enden auslaufend), damit Bündel nebeneinander liegen.</summary>
    private static List<Vector3> Offset(List<Vector3> p, float amount)
    {
        var r = new List<Vector3>(p.Count);
        for (var i = 0; i < p.Count; i++)
        {
            var dir = p[Math.Min(i + 1, p.Count - 1)] - p[Math.Max(i - 1, 0)];
            var side = dir.Cross(Vector3.Up).Normalized();
            var fade = Mathf.Min(1f, Mathf.Min(i, p.Count - 1 - i) / 3f);
            var q = p[i] + side * amount * fade;
            r.Add(new Vector3(Mathf.Clamp(q.X, -RoomHalf, RoomHalf), FloorY, Mathf.Clamp(q.Z, -RoomHalf, RoomHalf)));
        }
        return r;
    }

    /// <summary>Kabel als Rohr plus Steckerkörper an den Enden (Kaltgeräte- bzw. RJ45-Stecker).</summary>
    private static ArrayMesh CableMesh(List<Vector3> path, bool power, bool startPlug, bool endPlug)
    {
        var mesh = Tube(path, power ? PowerRadius : LanRadius, power ? PowerColor : LanColor);
        var plugSize = power ? new Vector3(0.026f, 0.02f, 0.04f) : new Vector3(0.013f, 0.011f, 0.024f);
        var plugColor = power ? new Color(0.08f, 0.08f, 0.09f) : new Color(0.55f, 0.75f, 0.95f);
        if (startPlug && path.Count > 1) AddPlug(mesh, path[0], path[0] - path[1], plugSize, plugColor);
        if (endPlug && path.Count > 1) AddPlug(mesh, path[^1], path[^1] - path[^2], plugSize, plugColor);
        return mesh;
    }

    private static void AddPlug(ArrayMesh mesh, Vector3 tip, Vector3 dir, Vector3 size, Color color)
    {
        dir = dir.Normalized();
        if (dir == Vector3.Zero) return;
        var up = Mathf.Abs(dir.Dot(Vector3.Up)) > 0.9f ? Vector3.Forward : Vector3.Up;
        var basis = Basis.LookingAt(-dir, up); // -Z zeigt in die Buchse
        var center = tip - dir * size.Z / 2;
        var box = new BoxMesh { Size = size };
        var arrays = box.GetMeshArrays();
        var verts = (Vector3[])arrays[(int)Mesh.ArrayType.Vertex];
        var normals = (Vector3[])arrays[(int)Mesh.ArrayType.Normal];
        for (var i = 0; i < verts.Length; i++)
        {
            verts[i] = center + basis * verts[i];
            normals[i] = basis * normals[i];
        }
        arrays[(int)Mesh.ArrayType.Vertex] = verts;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Tangent] = default;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, Material(color));
    }

    private static readonly Dictionary<Color, StandardMaterial3D> CableMaterials = [];

    private static StandardMaterial3D Material(Color color)
    {
        if (!CableMaterials.TryGetValue(color, out var mat))
            CableMaterials[color] = mat = new StandardMaterial3D { AlbedoColor = color, DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon, Roughness = 0.6f };
        return mat;
    }

    private static ArrayMesh Tube(List<Vector3> path, float radius, Color color)
    {
        const int sides = 8;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var rings = new List<Vector3[]>();
        for (var i = 0; i < path.Count; i++)
        {
            var dir = (path[Math.Min(i + 1, path.Count - 1)] - path[Math.Max(i - 1, 0)]).Normalized();
            if (dir == Vector3.Zero) dir = Vector3.Forward;
            var a = Mathf.Abs(dir.Dot(Vector3.Up)) > 0.9f ? Vector3.Right : Vector3.Up;
            var u = dir.Cross(a).Normalized();
            var v = dir.Cross(u).Normalized();
            rings.Add(Enumerable.Range(0, sides).Select(k =>
            {
                var ang = Mathf.Tau * k / sides;
                return (u * Mathf.Cos(ang) + v * Mathf.Sin(ang));
            }).ToArray());
        }
        for (var i = 0; i < path.Count - 1; i++)
            for (var k = 0; k < sides; k++)
            {
                var k2 = (k + 1) % sides;
                Vector3 N(int ring, int s) => rings[ring][s];
                Vector3 P(int ring, int s) => path[ring] + rings[ring][s] * radius;
                foreach (var (ring, s) in new[] { (i, k), (i + 1, k), (i + 1, k2), (i, k), (i + 1, k2), (i, k2) })
                {
                    st.SetNormal(N(ring, s));
                    st.AddVertex(P(ring, s));
                }
            }
        st.SetMaterial(Material(color));
        return st.Commit();
    }
}
