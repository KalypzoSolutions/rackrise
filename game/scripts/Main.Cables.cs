using Godot;
using System.Runtime.CompilerServices;
using RackRise.Sim;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>
/// Kabel durch den Raum (Zusammenbau Regel 13, D-019): Kabelende in die Hand nehmen, durch die Garage gehen
/// (der Weg wird als Stützpunkte gemerkt), an Leiste, Wandsteckdose, Router oder Switch einstecken. Kabel liegen als Rohr auf dem Boden.
/// Mit dem Kabel in der Hand clipst Benutzen (E/Linksklick) es an Wand oder Decke (nur Optik); teilen sich Kabel einen Clip, kommt ein Kabelbinder drum.
/// Steckende Kabel lassen sich neu verlegen, gezogene bleiben am Server hängen. Stecker, Clip und Kabelbinder: Modell 31.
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
    private const float ClipReach = 2.2f;     // so weit reicht der Arm an die Wand
    private const float ClipLift = 0.0075f;   // Kabelmitte vor der Wand, wie im Modell cable_clip
    private const float ClipSnap = 0.1f;      // näher an einem vorhandenen Clip: denselben nehmen (bündeln)

    /// <summary>Kabelende in der Hand: vom Server oder vom Gerät, Strom oder Netz, mit dem bisher gelaufenen Weg.</summary>
    /// <param name="reroute">Kabel steckt schon und wird nur neu verlegt (oder umgesteckt).</param>
    private sealed class CableHand(Server? server, GarageDevice? device, bool power, bool reroute)
    {
        public Server? Server { get; } = server;
        public GarageDevice? Device { get; } = device;
        public bool Power { get; } = power;
        public bool Reroute { get; } = reroute;
        public List<Vector3> Points { get; } = [];
    }

    private CableHand? _hand;
    private Node3D _cableRoot = null!;
    private MeshInstance3D _handCable = null!;
    private string _cableSignature = "";
    private Node3D? _handJackPlug, _handFreePlug;
    private string _handPlugKey = "";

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
        if (device.Carried) return CarrierHand(device) is { } held ? (held, Vector3.Down) : null;
        if (!_devices.TryGetValue(device, out var shown)) return null;
        var name = device.Kind == DeviceKind.PowerStrip ? $"socket_{port.Port}" : $"port_{port.Port}";
        var pos = Models.Find(shown.Node, name) is Node3D n ? n.GlobalPosition : shown.Node.GlobalPosition + new Vector3(0, 0.03f, 0);
        return (pos, device.Kind == DeviceKind.PowerStrip ? Vector3.Up : shown.Node.GlobalBasis.Z.Normalized());
    }

    /// <summary>Buchse hinten am Server (Netzteil oben rechts, Netzwerk unten links von hinten gesehen).</summary>
    private (Vector3 Pos, Vector3 Out)? ServerJack(Server server, bool power)
    {
        if (!_rackServers.TryGetValue(server, out var visual)) return null;
        // Buchsen als Empties im Modell (port_power, port_network, lokale +Z zeigt nach hinten raus); Greybox: feste Lage.
        if (Models.Find(visual.Node, power ? "port_power" : "port_network") is { } jack) return (jack.GlobalPosition, jack.GlobalBasis.Z.Normalized());
        var local = power ? new Vector3(0.06f, 0.375f, -ServerSize.Z / 2 - 0.004f) : new Vector3(-0.05f, 0.14f, -ServerSize.Z / 2 - 0.004f);
        return (visual.Node.GlobalTransform * local, -visual.Node.GlobalBasis.Z.Normalized());
    }

    private (Vector3 Pos, Vector3 Out)? DeviceJack(GarageDevice device)
    {
        if (device.Carried) return CarrierHand(device) is { } held ? (held, Vector3.Down) : null;
        if (!_devices.TryGetValue(device, out var shown)) return null;
        var size = DeviceSize(device);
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
        var reroute = (power ? server.PowerPort : server.NetworkPort) is not null;
        _hand = new CableHand(server, null, power, reroute);
        _player.PlayArms("grab");
        if (reroute) _hud.Notify($"Kabel bleibt drin, du verlegst es neu. Wand anschauen + {UseWord} clipst, {UseWord} am Stecker-Ziel ist fertig, {DropWord} bricht ab.", 7);
        else _hud.Notify(power
            ? $"Stromkabel in der Hand. Zur Steckdosenleiste oder Wandsteckdose gehen, {UseWord} steckt ein. {DropWord} lässt fallen."
            : $"Netzkabel in der Hand. Zum Router oder Switch gehen, {UseWord} steckt ein. {DropWord} lässt fallen.", 6);
    }

    private void TakeDeviceCable(GarageDevice device)
    {
        ClosePanel();
        if (_game.CarriedServer is not null || _game.CarriedDevice is not null)
        {
            _hud.Notify("Hände voll. Erst abstellen, dann Kabel.");
            return;
        }
        _hand = new CableHand(null, device, device.Kind == DeviceKind.PowerStrip, device.Uplink is not null);
        _player.PlayArms("grab");
        if (_hand.Reroute) _hud.Notify($"Kabel bleibt drin, du verlegst es neu. Wand anschauen + {UseWord} clipst, {UseWord} am Ziel ist fertig, {DropWord} bricht ab.", 7);
        else _hud.Notify(device.Kind == DeviceKind.PowerStrip
            ? $"Leistenkabel in der Hand. Wandsteckdose oder eine andere Leiste, {UseWord} steckt ein."
            : $"Switch-Kabel in der Hand. Zum Router oder einem anderen Switch, {UseWord} steckt ein.", 6);
    }

    private void DropCable()
    {
        _hud.Notify(_hand?.Reroute == true ? "Verlegen abgebrochen. Das Kabel liegt wieder wie vorher." : "Kabel fallen gelassen. Es rollt sich beleidigt wieder auf.");
        _hand = null;
    }

    /// <summary>Wo das Kabel in der Hand gerade steckt (nur beim Neu-Verlegen).</summary>
    private PortRef? HandPort => _hand switch
    {
        { Reroute: false } => null,
        { Server: { } s, Power: true } => s.PowerPort,
        { Server: { } s } => s.NetworkPort,
        { Device: { } d } => d.Uplink,
        _ => null,
    };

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
        var list = ports.ToList();
        var current = HandPort;
        return list.FirstOrDefault(p => p == current) // am eigenen Ziel: fertig verlegt
               ?? list.FirstOrDefault(p => _game.IsPortFree(p) && (_hand.Power ? _game.IsPowerPort(p) : _game.IsNetworkPort(p)));
    }

    private string HandPrompt(string? target)
    {
        var dropKey = GraphicsSettings.MouseHints ? "RMT kurz" : "@abstellen"; // mit Kabel in der Hand bricht Rechtsklick ab (Steuerung Regel 3)
        var drop = _hand!.Reroute ? $"{dropKey}|Verlegen abbrechen" : $"{dropKey}|Kabel fallen lassen";
        if (HandTarget(target) is { } port) return (port == HandPort ? "@benutzen|Fertig verlegt" : _hand.Reroute ? "@benutzen|Hier umstecken" : "@benutzen|Einstecken") + ";" + drop;
        if (ClipSpot() is not null) return "@benutzen|Anclipsen;" + drop;
        if (target is null) return drop;
        var wrong = target.StartsWith("wand:") || target.StartsWith("device:");
        return wrong ? $"{(_hand!.Power ? "Hier ist kein Platz für Strom frei" : "Hier ist kein Netzwerk-Port frei")};{drop}" : drop;
    }

    private void PlugHand(string? target)
    {
        if (_hand is null) return;
        if (HandTarget(target) is not { } port)
        {
            if (ClipSpot() is { } spot)
            {
                Clip(spot.Pos, spot.Normal);
                return;
            }
            _hud.Notify(_hand.Power ? "Da passt der Stecker nicht. Leiste oder Wandsteckdose mit freiem Platz suchen." : "Netzkabel gehören in den Router oder einen Switch mit freiem Port.");
            return;
        }
        var route = _hand.Points.Select(p => new CablePoint(p.X, p.Y, p.Z)).ToList();
        if (_hand.Reroute)
        {
            var before = HandPort;
            var wasOn = _hand.Server?.IsPoweredOn == true;
            var moved = _hand.Server is { } rs ? _game.Execute(new RerouteCable(rs.Id, _hand.Power, route, port)) : _game.Execute(new RerouteDevice(_hand.Device!.Id, route, port));
            if (!moved.Ok)
            {
                _hud.Notify(moved.Reason!);
                return;
            }
            _player.PlayArms("insert");
            if (port != before) Sfx.Play("klack", -10);
            _hud.Notify(port == before ? "Neu verlegt, ohne Ausfall. Kalle: „Umzug, und keiner hat's gemerkt. So mag ich das.“"
                : wasOn && _hand.Server?.IsPoweredOn == false ? "Umgesteckt. Der Server war dabei aus. Kalle: „Wartungsfenster nennt man das. Hinterher.“"
                : "Umgesteckt und neu verlegt.", 5);
            _hand = null;
            return;
        }
        var result = _hand switch
        {
            { Server: { } s, Power: true } => _game.Execute(new ConnectCable(s.Id, Power: true, port, route)),
            { Server: { } s } => _game.Execute(new ConnectCable(s.Id, Power: false, port, route)),
            { Device: { } d } => _game.Execute(new PlugDevice(d.Id, port!, route)),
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
        { } h when h.Points.Count(IsClip) >= 3 => "Steckt. Kalle: „Ordentlich! Fast wie ein echtes Rechenzentrum.“",
        { } h when h.Points.Count >= 25 => "Steckt. Kalle: „Das ist kein Kabel mehr, das ist ein Wanderweg.“",
        { Device.Kind: DeviceKind.PowerStrip } when port.DeviceId != Game.WallId => "Leiste in Leiste. Kalle: „Mutig. Feuerlöscher steht neben dem Tor?“",
        { Device: not null } => "Steckt. Lämpchen an. Alles, was dranhängt, freut sich.",
        { Power: true } => "Stromkabel steckt. Vorne einschalten nicht vergessen.",
        _ => "Netzkabel steckt. Port-Lämpchen blinkt.",
    };

    // ---------- Clips und Kabelbinder (nur Optik) ----------

    /// <summary>Stützpunkte über dem Boden sind Clips an Wand oder Decke (gelaufene Punkte liegen auf 1 cm).</summary>
    private static bool IsClip(Vector3 p) => p.Y > 0.05f;

    // Innenflächen der Garage wie in tools/blender/models/garage_room.py (left_x, right_x, back_z): schief und gewölbt.
    private static float LeftX(float y, float z) => -2.95f + 0.09f * Mathf.Max(y, 0) / 2.6f * (3 - z) / 6;
    private static float RightX(float y, float z) => 2.95f - 0.07f * Mathf.Max(y, 0) / 2.6f * (z + 3) / 6;
    private static float BackZ(float x, float y) => -2.95f - 0.12f * (1 - Mathf.Min(1, x / 3 * (x / 3))) + 0.03f * Mathf.Max(y, 0) / 2.6f * (x / 3);

    /// <summary>Flächen zum Anclipsen, Normale zeigt in den Raum: linke, rechte, hintere Wand, Decke. Am Tor hält nichts.</summary>
    private static readonly Vector3[] ClipSurfaces = [Vector3.Right, Vector3.Left, Vector3.Back, Vector3.Down];

    private static Vector3 OnSurface(Vector3 n, Vector3 p) =>
        n == Vector3.Right ? p with { X = LeftX(p.Y, p.Z) }
        : n == Vector3.Left ? p with { X = RightX(p.Y, p.Z) }
        : n == Vector3.Back ? p with { Z = BackZ(p.X, p.Y) }
        : p with { Y = GarageSize.Y };

    /// <summary>Fläche, an der ein Clip-Punkt sitzt.</summary>
    private static Vector3? SurfaceOf(Vector3 p)
    {
        var n = ClipSurfaces.MinBy(s => OnSurface(s, p).DistanceSquaredTo(p));
        return OnSurface(n, p).DistanceTo(p) < 0.08f ? n : null;
    }

    private static bool SameSurface(Vector3 a, Vector3 b) => IsClip(a) && IsClip(b) && SurfaceOf(a) is { } n && SurfaceOf(b) == n;

    /// <summary>Punkt auf dem Boden unter einem Wand-Clip (an der Decke gibt es keinen).</summary>
    private static Vector3? Foot(Vector3 clip) => SurfaceOf(clip) is { } n && n != Vector3.Down ? clip with { Y = FloorY } : null;

    /// <summary>Wand- oder Deckenstelle, auf die man schaut und an die der Arm reicht.</summary>
    private (Vector3 Pos, Vector3 Normal)? ClipSpot()
    {
        var cam = _player.Camera;
        var from = cam.GlobalPosition;
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from - cam.GlobalBasis.Z * ClipReach));
        if (hit.Count == 0) return null;
        var pos = (Vector3)hit["position"];
        var normal = (Vector3)hit["normal"];
        if (pos.Y is < 0.1f or > 2.61f) return null;
        foreach (var n in ClipSurfaces)
        {
            var on = OnSurface(n, pos);
            if (normal.Dot(n) > 0.9f && on.DistanceTo(pos) < 0.15f) return (on + n * ClipLift, n);
        }
        return null;
    }

    /// <summary>Kabel in der Hand an die Stelle clipsen; neben einem vorhandenen Clip in denselben (Kabelbinder drum).</summary>
    private void Clip(Vector3 pos, Vector3 normal)
    {
        var points = _hand!.Points;
        if (points.Count >= MaxRoutePoints)
        {
            _hud.Notify("Mehr Clips passen an ein Kabel nicht. Kalle: „Irgendwann ist auch mal gut.“");
            return;
        }
        var shared = VisibleCables().SelectMany(c => c.Route).Where(IsClip)
            .Where(c => c.DistanceTo(pos) < ClipSnap).OrderBy(c => c.DistanceTo(pos)).Select(c => (Vector3?)c).FirstOrDefault();
        var spot = shared ?? pos;
        if (points.Count > 0 && IsClip(points[^1]) && points[^1].DistanceTo(spot) < ClipSnap) return; // derselbe Clip zweimal
        // Zwei Clips an derselben Wand: das Kabel läuft an der Wand entlang, nicht über den Boden dazwischen.
        var last = points.FindLastIndex(IsClip);
        if (last >= 0 && SameSurface(points[last], spot)) points.RemoveRange(last + 1, points.Count - last - 1);
        points.Add(spot);
        _player.PlayArms("insert");
        Sfx.Play("klack", -16);
        _hud.Notify(shared is not null ? "Kabelbinder drum. Kalle: „Gebündelt hält besser. Wie meine Steuerunterlagen.“"
            : normal == Vector3.Down ? "An die Decke geclipst. Kalle: „Kabel über Kopf. Die Spinnen freuen sich über die neue Autobahn.“"
            : points.Count(IsClip) == 1 ? "Klick, sitzt. Kalle: „Ordentlich! Fast wie ein echtes Rechenzentrum.“"
            : "Noch ein Clip. Kalle: „Weiter so, dann darfst du auch mal an mein Regal.“", 4);
    }

    // ---------- Zeichnen ----------

    /// <summary>Ein sichtbares Kabel: Buchse, Verlauf, Ziel (null = abgezogen, liegt lose am Boden) und die Stecker an beiden Enden.</summary>
    private sealed record CableDraw(List<Vector3> Route, (Vector3 Pos, Vector3 Out) Jack, (Vector3 Pos, Vector3 Out)? End, bool Power, string? JackPlug, string FreePlug);

    private static List<Vector3> ToPoints(IReadOnlyList<CablePoint> route) => route.Select(p => new Vector3((float)p.X, (float)p.Y, (float)p.Z)).ToList();

    private bool Held(Server? server, GarageDevice? device, bool power) =>
        _hand is { } h && (server is not null && h.Server == server && h.Power == power || device is not null && h.Device == device);

    /// <summary>Alle Kabel außer dem in der Hand: steckende und abgezogene, die am Server oder Gerät hängen bleiben.</summary>
    private IEnumerable<CableDraw> VisibleCables()
    {
        foreach (var s in _game.Servers)
            foreach (var power in new[] { true, false })
            {
                var port = power ? s.PowerPort : s.NetworkPort;
                if (Held(s, null, power) || (power ? s.PowerPlugged : s.NetworkPlugged) && port is null || ServerJack(s, power) is not { } jack) continue;
                var end = port is null ? null : PortEnd(port);
                if (port is not null && end is null) continue;
                yield return new(ToPoints(power ? s.PowerRoute : s.NetworkRoute), jack, end, power, power ? "kaltgeraet" : "lan", power ? "schuko" : "lan");
            }
        foreach (var d in _game.Devices.Where(d => d.Kind != DeviceKind.Router))
        {
            if (Held(null, d, false) || d.Uplink is null && d.Carried || DeviceJack(d) is not { } jack) continue;
            var end = d.Uplink is { } up ? PortEnd(up) : null;
            if (d.Uplink is not null && end is null) continue;
            var power = d.Kind == DeviceKind.PowerStrip;
            yield return new(ToPoints(d.UplinkRoute), jack, end, power, power ? null : "lan", power ? "schuko" : "lan"); // Leistenkabel ist fest dran
        }
    }

    private void UpdateCables()
    {
        if (_hand is { Server: { } hs } && !hs.IsPlaced || _hand is { Device: { } hd } && (hd.Carried || !_game.Devices.Contains(hd)))
            _hand = null; // Server aufgehoben oder Gerät weg: Kabel ist ab

        List<Vector3>? handPath = null;
        if (_hand is not null)
        {
            var feet = _player.GlobalPosition with { Y = 0.012f };
            var last = _hand.Points.Count > 0 ? _hand.Points[^1] : (Vector3?)null;
            if ((last is not { } l || new Vector2(l.X - feet.X, l.Z - feet.Z).Length() > RouteStep) && _hand.Points.Count < MaxRoutePoints) _hand.Points.Add(feet);
            var start = _hand.Server is { } s ? ServerJack(s, _hand.Power) : DeviceJack(_hand.Device!);
            if (start is { } a) handPath = CablePath(a, _hand.Points, (HandPosition, Vector3.Down), 0);
        }
        _handCable.Mesh = handPath is null ? null : Tube(handPath, _hand!.Power ? PowerRadius : LanRadius, _hand.Power ? PowerColor : LanColor);
        SetHandPlugs(handPath);

        var signature = CableSignature();
        if (signature == _cableSignature) return;
        _cableSignature = signature;
        foreach (var child in _cableRoot.GetChildren()) child.QueueFree();

        var lane = 0; // Kabel liegen nebeneinander statt ineinander
        var clips = new List<(Vector3 Pos, Vector3 Dir)>();
        foreach (var cable in VisibleCables())
        {
            var path = CablePath(cable.Jack, cable.Route, cable.End, ((lane++ % 5) - 2) * 0.014f);
            _cableRoot.AddChild(new MeshInstance3D { Mesh = Tube(path, cable.Power ? PowerRadius : LanRadius, cable.Power ? PowerColor : LanColor) });
            AddModel(SpawnPlug(cable.JackPlug), PlugAt(path, start: true));
            AddModel(SpawnPlug(cable.FreePlug), PlugAt(path, start: false, lyingLift: cable.End is null ? (cable.Power ? 0.017f : 0.006f) : 0));
            clips.AddRange(ClipsOf(cable.Route));
        }
        if (_hand is not null) clips.AddRange(ClipsOf(_hand.Points));

        // Clips an der Wand; teilen sich mehrere Kabel einen Clip, kommt ein Kabelbinder daneben.
        foreach (var group in clips.GroupBy(c => c.Pos.Snapped(0.005f)))
        {
            var (pos, dir) = group.First();
            var n = SurfaceOf(pos) ?? Vector3.Back;
            var x = dir - n * dir.Dot(n);
            if (x.LengthSquared() < 1e-4f) x = n == Vector3.Down ? Vector3.Right : n.Cross(Vector3.Up);
            x = x.Normalized();
            var basis = new Basis(x, n.Cross(x), n);
            AddModel(Models.Spawn("props/cable_clip.glb"), new Transform3D(basis, pos - n * ClipLift));
            if (group.Count() > 1) AddModel(Models.Spawn("props/cable_tie.glb"), new Transform3D(basis, pos + x * 0.022f));
        }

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

    /// <summary>Clips eines Verlaufs mit der Richtung, in die das Kabel durch den Clip läuft.</summary>
    private static IEnumerable<(Vector3 Pos, Vector3 Dir)> ClipsOf(List<Vector3> route) =>
        route.Select((p, i) => (p, i)).Where(t => IsClip(t.p))
            .Select(t => (t.p, route[Math.Min(t.i + 1, route.Count - 1)] - route[Math.Max(t.i - 1, 0)]));

    private void AddModel(Node3D? node, Transform3D at)
    {
        if (node is null) return;
        _cableRoot.AddChild(node);
        node.Transform = at; // _cableRoot liegt im Ursprung
    }

    /// <summary>Stecker aus Modell 31: "kaltgeraet" und "schuko" sind Zustände von cable_plug_power, "lan" ist cable_plug_lan.</summary>
    private static Node3D? SpawnPlug(string? kind)
    {
        if (kind is null) return null;
        var node = Models.Spawn(kind == "lan" ? "props/cable_plug_lan.glb" : "props/cable_plug_power.glb");
        if (node is not null && kind != "lan")
            foreach (var state in new[] { "kaltgeraet", "schuko" })
                if (Models.Find(node, "state_" + state) is { } n) n.Visible = state == kind;
        return node;
    }

    /// <summary>Stecker ans Kabelende: Steckfläche am Ende, Modell-−Z zeigt in die Buchse. Lose Enden liegen flach auf dem Boden.</summary>
    private static Transform3D PlugAt(List<Vector3> path, bool start, float lyingLift = 0)
    {
        var tip = start ? path[0] : path[^1];
        var into = (tip - (start ? path[1] : path[^2])).Normalized();
        if (lyingLift > 0)
        {
            into = (into with { Y = 0 }).Normalized();
            tip += Vector3.Up * lyingLift;
        }
        if (into == Vector3.Zero) into = Vector3.Forward;
        var up = Mathf.Abs(into.Dot(Vector3.Up)) > 0.9f ? Vector3.Forward : Vector3.Up;
        return new Transform3D(Basis.LookingAt(into, up), tip);
    }

    /// <summary>Stecker am Kabel in der Hand: bleiben bestehen, solange sich die Art nicht ändert, und folgen jedes Bild.</summary>
    private void SetHandPlugs(List<Vector3>? path)
    {
        var jackKind = _hand switch { { Server: not null } h => h.Power ? "kaltgeraet" : "lan", { Power: false } => "lan", _ => null };
        var key = _hand is null || path is null ? "" : $"{jackKind}/{_hand.Power}";
        if (key != _handPlugKey)
        {
            _handJackPlug?.QueueFree();
            _handFreePlug?.QueueFree();
            _handJackPlug = _handFreePlug = null;
            _handPlugKey = key;
            if (key == "") return;
            if ((_handJackPlug = SpawnPlug(jackKind)) is not null) _handCable.AddChild(_handJackPlug);
            if ((_handFreePlug = SpawnPlug(_hand!.Power ? "schuko" : "lan")) is not null) _handCable.AddChild(_handFreePlug);
        }
        if (path is null) return;
        if (_handJackPlug is not null) _handJackPlug.Transform = PlugAt(path, start: true);
        if (_handFreePlug is not null) _handFreePlug.Transform = PlugAt(path, start: false);
    }

    /// <summary>Was sich an Kabeln ändern kann: Plätze, Verläufe, Orte von Servern und Geräten, Kabel in der Hand.</summary>
    private string CableSignature()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var s in _game.Servers)
            sb.Append(s.Name).Append(s.PowerPort).Append(s.NetworkPort).Append(s.PowerPlugged).Append(s.NetworkPlugged)
              .Append(RuntimeHelpers.GetHashCode(s.PowerRoute)).Append(RuntimeHelpers.GetHashCode(s.NetworkRoute))
              .Append(_rackServers.TryGetValue(s, out var v) ? v.Node.GlobalPosition.Snapped(0.01f) : Vector3.Zero).Append('|');
        foreach (var d in _game.Devices)
            sb.Append(d.Id).Append(d.Uplink).Append(RuntimeHelpers.GetHashCode(d.UplinkRoute)).Append(d.Carried)
              .Append(_devices.TryGetValue(d, out var shown) ? shown.Node.GlobalPosition.Snapped(0.01f) : Vector3.Zero).Append('|');
        sb.Append(_hand is null ? "-" : $"{_hand.Power}{_hand.Device?.Id}{_hand.Server?.Name}{_hand.Points.Count(IsClip)}");
        if (_game.Devices.Any(d => d.Carried)) sb.Append(HandPosition.Snapped(0.05f)); // getragene Leiste zieht ihre Kabel mit
        return sb.ToString();
    }

    /// <summary>
    /// Realistischer Verlauf: Stecker kommt gerade aus der Buchse, das Kabel hängt in einem Bogen bis auf den Boden,
    /// liegt dort geglättet auf dem gelaufenen Weg (seitlich versetzt je Kabel) und steigt am Ziel wieder im Bogen hoch.
    /// Clips sind feste Punkte: unter einem Wand-Clip geht das Kabel senkrecht hoch, zwischen zwei Clips hängt es leicht durch.
    /// Ohne Ziel (abgezogen) endet es lose auf dem Boden.
    /// </summary>
    private static List<Vector3> CablePath((Vector3 Pos, Vector3 Out) from, List<Vector3> route, (Vector3 Pos, Vector3 Out)? to, float lane)
    {
        route = route.Select(p => IsClip(p) ? p : p with { Y = FloorY }).ToList();
        var floorA = Landing(from);
        var floorB = to is { } end ? Landing(end) : LooseEnd(from, route);

        // Stützpunkte: Bodenstücke vereinfacht (Zittern raus), Clips bleiben, wie sie sind.
        var keys = new List<Vector3> { floorA };
        var run = new List<Vector3>();
        foreach (var p in route)
        {
            if (!IsClip(p))
            {
                if (p.DistanceTo(floorA) > 0.3f && p.DistanceTo(floorB) > 0.3f) run.Add(p);
                continue;
            }
            keys.AddRange(Simplify(run, 0.12f));
            run.Clear();
            keys.Add(p);
        }
        keys.AddRange(Simplify(run, 0.12f));
        keys.Add(floorB);

        // Feste Punkte (Enden, Clips, Fußpunkte an der Wand) bleiben beim Glätten, wo sie sind.
        var pts = new List<(Vector3 P, bool Fixed)>();
        for (var i = 0; i < keys.Count; i++)
        {
            var p = keys[i];
            var clip = IsClip(p);
            if (clip && !SameSurface(keys[i - 1], p) && Foot(p) is { } up) pts.Add((up, true));
            pts.Add((p, clip || i == 0 || i == keys.Count - 1));
            if (!clip) continue;
            var next = keys[i + 1];
            if (SameSurface(p, next)) pts.Add(((p + next) / 2 + Vector3.Down * Mathf.Min(0.04f, p.DistanceTo(next) * 0.05f), false));
            else if (Foot(p) is { } down) pts.Add((down, true));
        }
        if (lane != 0) // Kabel seitlich versetzen, damit Bündel nebeneinander liegen; Enden und Clips bleiben
            for (var i = 1; i < pts.Count - 1; i++)
            {
                if (IsClip(pts[i].P)) continue;
                var side = ((pts[i + 1].P - pts[i - 1].P) with { Y = 0 }).Cross(Vector3.Up).Normalized();
                var q = pts[i].P + side * lane;
                pts[i] = (pts[i].Fixed ? q : new Vector3(Mathf.Clamp(q.X, -RoomHalf, RoomHalf), FloorY, Mathf.Clamp(q.Z, -RoomHalf, RoomHalf)), pts[i].Fixed);
            }

        var floor = new List<Vector3> { pts[0].P };
        var piece = new List<Vector3> { pts[0].P };
        foreach (var (p, isFixed) in pts.Skip(1))
        {
            piece.Add(p);
            if (!isFixed) continue;
            floor.AddRange(Chaikin(Chaikin(Chaikin(piece))).Skip(1));
            piece = [p];
        }

        var path = Drop(from, floor[0]);
        if (to is { } t)
        {
            path.AddRange(floor.Skip(1).SkipLast(1));
            var rise = Drop(t, floor[^1]);
            rise.Reverse();
            path.AddRange(rise);
        }
        else path.AddRange(floor.Skip(1));
        return path;
    }

    /// <summary>Wo ein abgezogenes Kabel endet: am Ende des alten Verlaufs, sonst ein Stück hinter der Buchse.</summary>
    private static Vector3 LooseEnd((Vector3 Pos, Vector3 Out) from, List<Vector3> route)
    {
        if (route.Count > 0) return IsClip(route[^1]) ? Foot(route[^1]) ?? route[^1] with { Y = FloorY } : route[^1];
        var p = Landing(from) + (from.Out with { Y = 0 }).Normalized() * 0.4f;
        return new Vector3(Mathf.Clamp(p.X, -RoomHalf, RoomHalf), FloorY, Mathf.Clamp(p.Z, -RoomHalf, RoomHalf));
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
