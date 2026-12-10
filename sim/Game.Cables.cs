using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Kabel durch den Raum (Zusammenbau Regel 13, D-019): Jedes Kabel steckt in einem bestimmten Platz einer Leiste, Wandsteckdose,
/// eines Routers oder Switches. Leisten brauchen selbst Strom (Wand oder andere Leiste), Switches eine Verbindung zum Router.
/// Der Verlauf (Stützpunkte) ist nur Optik.
/// </summary>
public sealed partial class Game
{
    /// <summary>Geräte-Id der Wandsteckdosen der Garage.</summary>
    public const int WallId = 0;

    /// <summary>Geräte-Id der Internet-Dose (ein Platz, nur für einen Router).</summary>
    public const int InternetId = -1;

    public static PortRef InternetPort { get; } = new(InternetId, 0);

    public bool IsPowerPort(PortRef port) => port.DeviceId == WallId || DeviceById(port.DeviceId)?.Kind == DeviceKind.PowerStrip;
    public bool IsNetworkPort(PortRef port) => DeviceById(port.DeviceId)?.Kind is DeviceKind.Router or DeviceKind.Switch;

    public GarageDevice? DeviceById(int id) => _devices.FirstOrDefault(d => d.Id == id);

    public int PortCount(int deviceId) => deviceId switch
    {
        WallId => Tuning.WallSockets,
        InternetId => 1,
        _ => DeviceById(deviceId)?.Ports ?? 0,
    };

    /// <summary>Wer in diesem Platz steckt: Server, Gerät oder niemand.</summary>
    public object? PluggedInto(PortRef port) =>
        (object?)_servers.FirstOrDefault(s => s.PowerPort == port || s.NetworkPort == port) ?? _devices.FirstOrDefault(d => d.Uplink == port);

    public bool IsPortFree(PortRef port) => port.Port >= 0 && port.Port < PortCount(port.DeviceId) && PluggedInto(port) is null;

    /// <summary>Alle freien Plätze für ein Strom- oder Netzkabel (für das Aufleuchten im Client).</summary>
    public IEnumerable<PortRef> FreePorts(bool power) =>
        new[] { WallId }.Concat(_devices.Select(d => d.Id))
            .SelectMany(id => Enumerable.Range(0, PortCount(id)).Select(p => new PortRef(id, p)))
            .Where(p => (power ? IsPowerPort(p) : IsNetworkPort(p)) && IsPortFree(p));

    // ---------- Server ----------

    internal ActionResult ConnectPower(Server server, PortRef? port = null, IReadOnlyList<CablePoint>? route = null) => Connect(server, true, port, route);
    internal ActionResult ConnectNetwork(Server server, PortRef? port = null, IReadOnlyList<CablePoint>? route = null) => Connect(server, false, port, route);

    private ActionResult Connect(Server server, bool power, PortRef? port, IReadOnlyList<CablePoint>? route)
    {
        if (!server.IsPlaced) return ActionResult.Fail("Erst abstellen.");
        if (power ? server.PowerPlugged : server.NetworkPlugged) return ActionResult.Fail(power ? "Das Stromkabel steckt schon." : "Das Netzwerkkabel steckt schon.");
        if (port is null)
        {
            // Klick-Weg ohne Kabel in der Hand: erster freier Platz, bevorzugt an einem Gerät, das selbst Strom/Netz hat.
            if (power && UsedPowerSockets >= PowerSockets || !power && UsedNetworkPorts >= NetworkPorts) port = null;
            else port = FreePorts(power).Where(p => p.DeviceId != WallId).OrderByDescending(p => DeviceById(p.DeviceId)!.Live).FirstOrDefault();
            if (port is null)
                return ActionResult.Fail(power
                    ? $"Die Steckdosenleiste ist voll ({PowerSockets} Plätze). Eine weitere gibt's in der Blechbude."
                    : $"Alle {NetworkPorts} Ports sind belegt. Zeit für einen Switch (Blechbude).");
        }
        else
        {
            if (power ? !IsPowerPort(port) : !IsNetworkPort(port))
                return ActionResult.Fail(power ? "Da passt kein Stromstecker rein." : "Ein Netzwerkkabel gehört in den Router oder einen Switch.");
            if (!IsPortFree(port)) return ActionResult.Fail("Der Platz ist schon belegt.");
        }
        if (power) { server.PowerConnected = true; server.PowerPort = port; server.PowerRoute = route ?? []; }
        else { server.NetworkConnected = true; server.NetworkPort = port; server.NetworkRoute = route ?? []; }
        RefreshLinks();
        return ActionResult.Success;
    }

    /// <summary>Stromkabel ziehen: Server geht hart aus (zählt als Ausfall). Das Kabel bleibt am Server hängen (Verlauf bleibt).</summary>
    internal void DisconnectPower(Server server) => Unplug(server, power: true);

    internal void DisconnectNetwork(Server server) => Unplug(server, power: false);

    /// <param name="keepRoute">Abziehen: Kabel bleibt liegen. Aufheben: Kabel kommt mit, Verlauf weg.</param>
    private void Unplug(Server server, bool power, bool keepRoute = true)
    {
        if (power)
        {
            if (server.IsPoweredOn && server.PowerPlugged) server.HardOff();
            server.PowerConnected = false;
            server.PowerPort = null;
            if (!keepRoute) server.PowerRoute = [];
        }
        else
        {
            server.NetworkConnected = false;
            server.NetworkPort = null;
            if (!keepRoute) server.NetworkRoute = [];
        }
        RefreshLinks();
    }

    /// <summary>
    /// Kabel neu verlegen, ohne es erst abzuziehen (Regel 13): gleicher Platz = nur neuer Verlauf, kein Ausfall.
    /// Anderer Platz = umstecken; beim Strom eines laufenden Servers ist das ein Ausfall.
    /// </summary>
    internal ActionResult RerouteCable(Server server, bool power, IReadOnlyList<CablePoint> route, PortRef? port = null)
    {
        var current = power ? server.PowerPort : server.NetworkPort;
        if (current is null) return ActionResult.Fail("Das Kabel steckt nirgends. Erst einstecken.");
        if (port is null || port == current)
        {
            if (power) server.PowerRoute = route;
            else server.NetworkRoute = route;
            return ActionResult.Success;
        }
        if (power ? !IsPowerPort(port) : !IsNetworkPort(port))
            return ActionResult.Fail(power ? "Da passt kein Stromstecker rein." : "Ein Netzwerkkabel gehört in den Router oder einen Switch.");
        if (!IsPortFree(port)) return ActionResult.Fail("Der Platz ist schon belegt.");
        Unplug(server, power);
        return Connect(server, power, port, route);
    }

    // ---------- Geräte ----------

    /// <summary>Kabel einer Leiste, eines Switches oder Routers einstecken (Leiste: Wand oder andere Leiste; Switch: Router oder anderer Switch; Router: Internet-Dose).</summary>
    internal ActionResult PlugDevice(GarageDevice device, PortRef port, IReadOnlyList<CablePoint>? route = null)
    {
        if (device.Uplink is not null) return ActionResult.Fail("Das Kabel steckt schon.");
        if (device.Kind == DeviceKind.Router)
        {
            if (port.DeviceId != InternetId) return ActionResult.Fail("Der Router gehört an die Internet-Dose.");
            if (!IsPortFree(port)) return ActionResult.Fail("An der Internet-Dose hängt schon ein Router. Erst den alten abstecken.");
            device.Uplink = port;
            device.UplinkRoute = route ?? [];
            RefreshLinks();
            return ActionResult.Success;
        }
        var power = device.Kind == DeviceKind.PowerStrip;
        if (power ? !IsPowerPort(port) : !IsNetworkPort(port))
            return ActionResult.Fail(power ? "Die Leiste braucht eine Steckdose." : "Der Switch gehört an den Router oder einen anderen Switch.");
        if (port.DeviceId == device.Id) return ActionResult.Fail("In sich selbst stecken? Das hat schon beim Perpetuum mobile nicht geklappt.");
        if (!IsPortFree(port)) return ActionResult.Fail("Der Platz ist schon belegt.");
        if (Upstream(port.DeviceId).Contains(device.Id)) return ActionResult.Fail("Das wäre ein Kreis. Strom und Daten mögen keine Kreisverkehre.");
        device.Uplink = port;
        device.UplinkRoute = route ?? [];
        RefreshLinks();
        return ActionResult.Success;
    }

    /// <summary>Kabel einer Leiste oder eines Switches ziehen; es bleibt am Gerät hängen (Verlauf bleibt).</summary>
    internal void UnplugDevice(GarageDevice device)
    {
        device.Uplink = null;
        RefreshLinks();
    }

    /// <summary>Gerätekabel neu verlegen (Regel 13): gleicher Platz = nur Verlauf; anderer Platz = umstecken, bei Fehler bleibt es, wo es war.</summary>
    internal ActionResult RerouteDevice(GarageDevice device, IReadOnlyList<CablePoint> route, PortRef? port = null)
    {
        if (device.Uplink is not { } current) return ActionResult.Fail("Das Kabel steckt nirgends. Erst einstecken.");
        if (port is null || port == current)
        {
            device.UplinkRoute = route;
            return ActionResult.Success;
        }
        var oldRoute = device.UplinkRoute;
        UnplugDevice(device);
        var result = PlugDevice(device, port, route);
        if (!result.Ok) PlugDevice(device, current, oldRoute);
        return result;
    }

    /// <summary>Geräte-Ids oberhalb (Kette der Uplinks), um Kreise zu verhindern.</summary>
    private IEnumerable<int> Upstream(int deviceId)
    {
        var seen = new HashSet<int>();
        for (var d = DeviceById(deviceId); d is not null && seen.Add(d.Id); d = d.Uplink is { } up ? DeviceById(up.DeviceId) : null)
            yield return d.Id;
    }

    /// <summary>Leisten mit Strom und Switches mit Router-Verbindung neu bestimmen; Server ohne Strom gehen hart aus.</summary>
    internal void RefreshLinks()
    {
        ApplyDeskCircuit();
        foreach (var d in _devices) d.Live = false;
        for (var changed = true; changed;)
        {
            changed = false;
            // Defektes oder aufgehängtes Gerät nimmt alles dahinter vom Netz (Hardware-Katalog Abschnitt 10 Regeln 3 und 5), ein toter Port nur sein Kabel.
            foreach (var d in _devices.Where(d => !d.Live && d.Working && d.Uplink is { } up &&
                                                  (up.DeviceId == InternetId || up.DeviceId == WallId && WallSocketLive(up.Port) || DeviceById(up.DeviceId) is { Live: true } u && !u.PortOff(up.Port))))
                changed = d.Live = true;
        }
        foreach (var s in _servers)
        {
            s.PowerFed = s.PowerPort is not { } p || p.DeviceId == WallId && WallSocketLive(p.Port) || p.DeviceId != WallId && DeviceById(p.DeviceId)?.Live == true;
            s.NetworkLinked = s.NetworkPort is not { } n || DeviceById(n.DeviceId) is { Live: true } nd && !nd.PortOff(n.Port);
            if (s.IsPoweredOn && !s.PowerConnected) s.HardOff();
        }
    }

    /// <summary>Alles ohne Platz automatisch einstecken: neue Spiele, Klick-Weg-Server und alte Spielstände (vor Version 7).</summary>
    private void AutoPlug()
    {
        foreach (var router in _devices.Where(d => d.Kind == DeviceKind.Router && d.Uplink is null))
            if (IsPortFree(InternetPort)) router.Uplink = InternetPort;
        var wall = 1; // zuerst die Steckdose an der Werkbank (socket_bench), dann Tor und Regal
        foreach (var strip in _devices.Where(d => d.Kind == DeviceKind.PowerStrip && d.Uplink is null).ToList())
        {
            var port = new[] { wall, 0, 2 }.Select(i => new PortRef(WallId, i)).FirstOrDefault(IsPortFree)
                       ?? FreePorts(true).FirstOrDefault(p => p.DeviceId != strip.Id && !Upstream(p.DeviceId).Contains(strip.Id));
            if (port is not null) strip.Uplink = port;
            RefreshLinks();
        }
        foreach (var sw in _devices.Where(d => d.Kind == DeviceKind.Switch && d.Uplink is null).ToList())
        {
            var port = FreePorts(false).OrderByDescending(p => DeviceById(p.DeviceId)!.Kind == DeviceKind.Router)
                .FirstOrDefault(p => p.DeviceId != sw.Id && !Upstream(p.DeviceId).Contains(sw.Id));
            if (port is not null) sw.Uplink = port;
            RefreshLinks();
        }
        AutoPlugServers();
    }

    private void AutoPlugServers()
    {
        foreach (var s in _servers)
        {
            if (s.PowerPlugged && s.PowerPort is null) s.PowerPort = FreePorts(true).Where(p => p.DeviceId != WallId).OrderByDescending(p => DeviceById(p.DeviceId)!.Live).FirstOrDefault();
            if (s.NetworkPlugged && s.NetworkPort is null) s.NetworkPort = FreePorts(false).OrderByDescending(p => DeviceById(p.DeviceId)!.Live).FirstOrDefault();
        }
        RefreshLinks();
    }
}
