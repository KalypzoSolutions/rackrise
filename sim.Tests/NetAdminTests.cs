using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>Regeln 1–5 aus docs/features/network-admin/design.md (Phase 25, D-030).</summary>
public class NetAdminTests
{
    private static GarageDevice Router(Game game) => game.Router!;

    /// <summary>Stabiler Router, aber noch mit Standard-Passwort.</summary>
    private static Game Fresh()
    {
        var game = StableRouter(Game.NewGame());
        Router(game).Password = null;
        return game;
    }

    private static GarageDevice ManagedSwitch(Game game, int routerPort = 1)
    {
        var sw = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Find("Weichensteller Stellwerk 24")!));
        Assert.True(game.PlugDevice(sw, new PortRef(Router(game).Id, routerPort)).Ok);
        return sw;
    }

    private static Contract Customer(Game game, Server server, Product product, bool ownNetwork = false)
    {
        var inquiry = new Inquiry("Test GmbH", product, "Hallo", OwnNetwork: ownNetwork);
        game.AddInquiry(inquiry);
        var contract = game.AcceptInquiry(inquiry);
        Assert.True(game.Provision(contract, server).Ok);
        return contract;
    }

    private static void Knotenpunkt(Game game) =>
        Router(game).Hardware = new NetworkDevice(NetworkCatalog.Find("Knotenpunkt Kantenrouter K1")!);

    private static readonly double GraceSeconds = Tuning.ReachabilityGraceGameHours / 24 * Tuning.RealSecondsPerDay;

    [Fact]
    public void Addresses_router_admin_managed_switches_and_servers()
    {
        var game = StableRouter(Game.NewGame());
        var server = BuildStarterServer(game);
        var managed = ManagedSwitch(game);
        var unmanaged = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Weiche8));
        Assert.Equal("192.168.178.1", game.AddressOf(Router(game)));
        Assert.Equal("192.168.178.3", game.AddressOf(managed));
        Assert.Null(game.AddressOf(unmanaged));
        Assert.Equal("192.168.178.10", game.AddressOf(server));
        Assert.Same(managed, game.DeviceAt("192.168.178.3"));
    }

    [Fact]
    public void Default_logins_per_maker_and_passwd()
    {
        var game = Fresh();
        var router = Router(game);
        Assert.Equal(("admin", "admin"), Game.DefaultLogin(router));
        Assert.True(Game.UsesDefaultPassword(router));
        Assert.Equal(("admin", "weiche"), Game.DefaultLogin(ManagedSwitch(game)));
        Knotenpunkt(game);
        Assert.Equal(("root", router.Serial), Game.DefaultLogin(router));

        Assert.False(game.ChangePassword(router, "123").Ok);
        Assert.True(game.ChangePassword(router, "geheim123").Ok);
        Assert.False(Game.UsesDefaultPassword(router));
        Assert.False(Game.CheckLogin(router, "root", router.Serial));
        Assert.True(Game.CheckLogin(router, "root", "geheim123"));
    }

    [Fact]
    public void Device_console_login_show_passwd_and_exit()
    {
        var game = Fresh();
        var t = game.Terminal;
        Assert.Contains("password", t.Execute("ssh admin@192.168.178.1"));
        Assert.Equal("Password:", t.Prompt);
        Assert.Contains("Permission denied", t.Execute("falsch"));
        Assert.Null(t.DeviceSession);

        t.Execute("ssh admin@192.168.178.1");
        Assert.Contains("default password", t.Execute("admin"));
        Assert.DoesNotContain(t.Log, l => l.EndsWith(" admin", StringComparison.Ordinal) && l.StartsWith("Password:", StringComparison.Ordinal));
        Assert.Same(Router(game), t.DeviceSession);
        Assert.Contains("192.168.178.1", t.Execute("show status"));
        Assert.Contains("admin-pc", t.Execute("show clients"));
        Assert.Contains("password changed", t.Execute("passwd neuesPasswort"));
        Assert.Contains("closed", t.Execute("exit"));
        Assert.Null(t.DeviceSession);
        Assert.StartsWith("admin@garage", t.Prompt);
    }

    [Fact]
    public void Device_console_refuses_when_router_hangs()
    {
        var game = Game.NewGame();
        Router(game).Hung = true;
        Assert.Contains("Connection refused", game.Terminal.Execute("ssh admin@192.168.178.1"));
        Assert.False(game.Terminal.AwaitingPassword);
    }

    [Fact]
    public void Port_down_takes_the_server_offline()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        Assert.True(server.NetworkConnected);
        var sw = game.Devices.Single(d => d.Id == server.NetworkPort!.DeviceId);
        Assert.True(game.SetPort(sw, server.NetworkPort!.Port, up: false).Ok);
        Assert.False(server.NetworkConnected);
        Assert.True(game.SetPort(sw, server.NetworkPort!.Port, up: true).Ok);
        Assert.True(server.NetworkConnected);
    }

    [Fact]
    public void Funkloch_opens_customer_ports_automatically()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        var contract = Customer(game, server, Product.MiniVps);
        game.Update(1);
        Assert.Contains(new PortForward(22, server.Name), Router(game).Forwards);
        Assert.True(game.IsReachable(contract));
    }

    [Fact]
    public void Knotenpunkt_blocks_until_forwarded_and_grace_period_counts_as_outage()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        Knotenpunkt(game);
        var contract = Customer(game, server, Product.MiniVps);
        Assert.True(contract.IsServed);
        Assert.False(game.IsReachable(contract));
        Assert.True(game.IsOnline(contract)); // Schonfrist
        game.Update(GraceSeconds + 2);
        Assert.False(game.IsOnline(contract));
        Assert.Contains(game.ReachabilityProblems(contract), p => p.Contains("Port 22"));

        Assert.True(game.FixReachability(contract).Ok);
        Assert.Contains(new PortForward(22, server.Name), Router(game).Forwards);
        game.Update(1);
        Assert.True(game.IsOnline(contract));
    }

    [Fact]
    public void Firewall_deny_beats_funkloch_upnp_and_open_ports_without_service_warn()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        Router(game).Password = null;
        game.Terminal.Execute("apt install node-exporter");
        game.Update(Tuning.AptInstallSeconds + 1);
        var contract = Customer(game, server, Product.MiniVps);
        Assert.True(game.Deny(22, server.Name).Ok);
        game.Update(1);
        Assert.DoesNotContain(new PortForward(22, server.Name), Router(game).Forwards);
        Assert.False(game.IsReachable(contract));

        Assert.True(game.Allow(22, server.Name).Ok);
        Assert.True(game.Allow(3306, server.Name).Ok); // Datenbank offen für die Welt
        game.Update(1);
        Assert.Contains(new PortForward(3306, server.Name), game.OpenPortsWithoutService());
        Assert.Contains(game.Alerts, a => a.Text.Contains("Port 3306"));
        Assert.Contains(game.Alerts, a => a.Text.Contains("Standard-Passwort"));
    }

    [Fact]
    public void Own_network_customer_needs_a_managed_switch_and_an_own_vlan()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        var inquiry = new Inquiry("Firma", Product.MiniVps, "VLAN!", OwnNetwork: true);
        game.AddInquiry(inquiry);
        Assert.False(game.CanAccept(inquiry).Ok);

        var sw = ManagedSwitch(game);
        Assert.True(game.RerouteCable(server, power: false, [], new PortRef(sw.Id, 4)).Ok);
        var contract = Customer(game, server, Product.MiniVps, ownNetwork: true);
        Assert.Equal(Product.MiniVps.WeeklyPriceEuro * 1.2m, contract.WeeklyPriceEuro);
        game.Update(1);
        Assert.Contains(game.ReachabilityProblems(contract), p => p.Contains("VLAN"));

        Assert.True(game.AddVlan(sw, 20, "Kunden").Ok);
        Assert.True(game.AssignVlan(sw, 4, 20).Ok);
        Assert.Equal(20, game.VlanOf(server));
        Assert.True(game.IsReachable(contract));
    }

    [Fact]
    public void Wrong_vlan_on_the_uplink_locks_you_out_until_reset()
    {
        var game = StableRouter(Game.NewGame());
        var core = ManagedSwitch(game, 1);
        var edge = game.ReceiveDevice(new NetworkDevice(NetworkCatalog.Find("Weichensteller Stellwerk 24")!));
        Assert.True(game.PlugDevice(edge, new PortRef(core.Id, 0)).Ok);
        Assert.True(game.CanReach(edge).Ok);

        Assert.True(game.AddVlan(core, 5, "Kalles Ecke").Ok);
        Assert.True(game.AssignVlan(core, 0, 5).Ok);
        Assert.Contains("ausgesperrt", game.CanReach(edge).Reason);
        Assert.True(game.ResetDevice(core).Ok);
        Assert.True(game.CanReach(edge).Ok);
        Assert.Single(core.Vlans);
    }

    [Fact]
    public void Switch_console_vlans()
    {
        var game = StableRouter(Game.NewGame());
        var sw = ManagedSwitch(game);
        var t = game.Terminal;
        t.Execute("ssh admin@192.168.178.3");
        t.Execute("weiche");
        Assert.Contains("vlan 30 added", t.Execute("vlan add 30 Verwaltung 2"));
        Assert.Contains("port 2 -> vlan 30", t.Execute("vlan port 2 30"));
        Assert.Contains("Verwaltung 2", t.Execute("show vlans"));
        Assert.Equal(30, sw.VlanOf(1));
        Assert.Contains("error", t.Execute("vlan port 3 99"));
    }

    [Fact]
    public void Network_config_survives_save_and_old_saves_keep_customers_reachable()
    {
        var game = StableRouter(Game.NewGame());
        var server = ReadyServer(game);
        var sw = ManagedSwitch(game);
        Knotenpunkt(game);
        game.AddVlan(sw, 7, "Gäste");
        game.AssignVlan(sw, 2, 7);
        game.SetPort(sw, 3, up: false);
        game.ChangePassword(sw, "streng-geheim");
        game.Allow(8080, server.Name);
        game.Deny(22, server.Name);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var lsw = loaded.DeviceAt("192.168.178.3")!;
        Assert.Equal("Gäste", lsw.Vlans[7]);
        Assert.Equal(7, lsw.VlanOf(2));
        Assert.Contains(3, lsw.DisabledPorts);
        Assert.Equal("streng-geheim", lsw.Password);
        Assert.Contains(new PortForward(8080, server.Name), loaded.Router!.Forwards);
        Assert.Contains(new PortForward(22, server.Name), loaded.Router!.Denied);

        // Alter Spielstand (Version 12) mit Knotenpunkt und Kunde: Freigabe wird gesetzt.
        var old = StableRouter(Game.NewGame());
        var s2 = ReadyServer(old);
        Knotenpunkt(old);
        var c = Customer(old, s2, Product.MiniVps);
        var json = System.Text.RegularExpressions.Regex.Replace(old.ToSaveJson(), "\"Version\":\\s*\\d+", "\"Version\": 12");
        var migrated = Game.FromSaveJson(json);
        Assert.True(migrated.IsReachable(migrated.Contracts.Single()));
    }
}
