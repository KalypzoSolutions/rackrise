using Godot;
using RackRise.Sim.Net;
using RackRise.Sim.Servers;

namespace RackRise.Client;

/// <summary>Sitzung über einen Szenenwechsel hinweg (Beitreten lädt die Garage mit der Welt des Hosts neu).</summary>
public static class Coop
{
    public static HostSession? Host;
    public static ClientSession? Client;
    public static string Name = System.Environment.UserName is { Length: > 0 and <= 16 } user ? user : "Kollege";
    public static string LastHost = "";
    public static string Password = "";
}

/// <summary>Zusammen spielen (docs/features/multiplayer/design.md): Sitzung hosten oder beitreten, Mitspieler als Figur.</summary>
public partial class Main
{
    private readonly Dictionary<int, Node3D> _avatars = [];
    private bool _reloading;

    /// <summary>Szene neu laden (nach dem Frame; bis dahin rechnet und zeigt sie nichts mehr).</summary>
    private void Reload()
    {
        _reloading = true;
        GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
    }

    private CoopActions CoopMenu() => new(CoopStatus, StartHosting, JoinHost, () => LeaveSession(null));

    private string? CoopStatus()
    {
        var others = string.Join(", ", _game.Players.Where(p => p.Online && p.Id != _game.LocalPlayer).Select(p => p.Name));
        if (Coop.Host is { } host) return $"Du hostest auf Port {host.Port}. {(others.Length > 0 ? $"Dabei: {others}." : "Noch ist niemand da.")}";
        if (Coop.Client is not null) return $"Du spielst in der Garage von {_game.Players[0].Name}. Dabei: {others}. Gespeichert wird beim Host.";
        return null;
    }

    private string? StartHosting(string name, string password)
    {
        try
        {
            (Coop.Name, Coop.Password) = (name.Trim(), password);
            Coop.Host = new HostSession(_game, Coop.Name, password);
            GD.Print($"Coop: hosting on port {Coop.Host.Port}.");
            _hud.Notify($"Sitzung offen auf Port {Coop.Host.Port}. Deine Mitspieler brauchen deine IP-Adresse.", 6);
            return null;
        }
        catch (System.Net.Sockets.SocketException e)
        {
            return $"Hosten geht nicht: {e.Message}";
        }
    }

    private string? JoinHost(string address, string name, string password)
    {
        if (address.Length == 0) return "Bitte die IP-Adresse des Hosts eintragen.";
        var (host, port) = (address, Sim.Net.HostSession.DefaultPort);
        if (address.LastIndexOf(':') is var colon and > 0 && int.TryParse(address[(colon + 1)..], out var p)) (host, port) = (address[..colon], p);
        try
        {
            Save(notify: false); // der eigene Stand bleibt, wie er war
            Coop.Client = ClientSession.Join(host, port, name.Trim(), password);
            (Coop.Name, Coop.LastHost, Coop.Password) = (name.Trim(), address, password);
            Reload();
            return null;
        }
        catch (IOException e)
        {
            return e.Message;
        }
    }

    /// <summary>Sitzung beenden (Host) oder verlassen (Mitspieler: zurück in die eigene Garage).</summary>
    private void LeaveSession(string? why)
    {
        if (Coop.Host is { } host)
        {
            host.Dispose();
            Coop.Host = null;
            ClearAvatars();
            _hud.Notify(why ?? "Sitzung beendet. Du spielst allein weiter.", 5);
            return;
        }
        if (Coop.Client is not { } client) return;
        client.Dispose();
        Coop.Client = null;
        PendingNotice = why ?? "Zurück in deiner eigenen Garage.";
        Reload();
    }

    /// <summary>Meldung für die neu geladene Szene.</summary>
    private static string? PendingNotice;

    /// <summary>Statt <c>_game.Tick</c>: Host ist die Uhr, Mitspieler rechnen nach. false = Szene wird neu geladen.</summary>
    private bool TickCoop(double delta)
    {
        if (_reloading) return false;
        var at = new Placement(_player.GlobalPosition.X, _player.GlobalPosition.Y, _player.GlobalPosition.Z, _player.RotationDegrees.Y);
        if (Coop.Client is { } client)
        {
            client.Poll();
            client.SendPosition(at);
            if (client.Lost is { } lost)
            {
                GD.Print("Coop: connection to host lost.");
                LeaveSession($"{lost} Du bist zurück in deiner eigenen Garage.");
                return false;
            }
            if (client.Game != _game)
            {
                // Prüfsumme passte nicht: die Welt kam frisch vom Host.
                PendingNotice = "Kurz neu abgeglichen. Weiter geht's.";
                GD.Print($"Coop: state hash mismatch, resynced ({client.Resyncs}).");
                Reload();
                return false;
            }
            UpdateAvatars(client.Positions);
            return true;
        }
        if (Coop.Host is { } host)
        {
            host.SetLocalPosition(at);
            host.Poll(delta);
            host.Tick(delta);
            while (host.Notices.TryDequeue(out var notice))
            {
                _hud.Notify(notice, 5);
                GD.Print($"Coop: {notice} Players online: {_game.Players.Count(p => p.Online)}, hash {_game.StateHash():x16}.");
            }
            UpdateAvatars(host.Positions);
            return true;
        }
        _game.Tick(delta);
        return true;
    }

    private void UpdateAvatars(IReadOnlyDictionary<int, Placement> positions)
    {
        foreach (var player in _game.Players)
        {
            var show = player.Online && player.Id != _game.LocalPlayer && positions.ContainsKey(player.Id);
            if (!show)
            {
                if (_avatars.Remove(player.Id, out var gone)) gone.QueueFree();
                continue;
            }
            if (!_avatars.TryGetValue(player.Id, out var avatar)) _avatars[player.Id] = avatar = BuildAvatar(player);
            var at = positions[player.Id];
            var target = new Vector3((float)at.X, (float)at.Y, (float)at.Z);
            // Weich hinterher, Orte kommen nur 10-mal pro Sekunde.
            avatar.GlobalPosition = avatar.GlobalPosition.DistanceTo(target) > 3 ? target : avatar.GlobalPosition.Lerp(target, 0.25f);
            avatar.RotationDegrees = new Vector3(0, (float)at.YawDegrees, 0);
        }
    }

    /// <summary>Einfache Figur in der Spielerfarbe mit Namen. shortcut: Kapsel statt Modell, bis Phase 31 die Figur liefert.</summary>
    private Node3D BuildAvatar(Sim.PlayerState player)
    {
        var color = new Color(player.Color);
        var root = new Node3D { Name = $"Mitspieler{player.Id}" };
        var body = new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.25f, Height = 1.7f },
            Position = new Vector3(0, 0.85f, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color },
        };
        var cap = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.2f, 0.06f, 0.22f) },
            Position = new Vector3(0, 1.62f, -0.22f), // Schirm zeigt nach vorn (−Z, wie die Kamera)
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color.Darkened(0.4f) },
        };
        var label = new Label3D
        {
            Text = player.Name,
            Position = new Vector3(0, 2.0f, 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 48,
            PixelSize = 0.004f,
            OutlineSize = 12,
            Modulate = color.Lightened(0.3f),
        };
        root.AddChild(body);
        root.AddChild(cap);
        root.AddChild(label);
        AddChild(root);
        return root;
    }

    /// <summary>Wo die Kabel eines getragenen Geräts hängen: eigene Hand, Hand der Mitspieler-Figur oder (unsichtbar) nirgends.</summary>
    private Vector3? CarrierHand(Sim.Servers.GarageDevice device)
    {
        if (_game.IsCarriedByMe(device)) return HandPosition;
        return _avatars.TryGetValue(device.CarriedBy, out var avatar) ? avatar.GlobalPosition + new Vector3(0, 1.1f, 0) - avatar.GlobalBasis.Z * 0.35f : null;
    }

    private void ClearAvatars()
    {
        foreach (var avatar in _avatars.Values) avatar.QueueFree();
        _avatars.Clear();
    }
}
