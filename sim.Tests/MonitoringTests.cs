using RackRise.Sim.Customers;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>docs/features/monitoring/design.md</summary>
public class MonitoringTests
{
    private static Server MonitoredServer(Game game, bool raid1 = false)
    {
        var server = ReadyServer(game, raid1: raid1);
        foreach (var d in server.Drives) d.Condition = 100;
        game.Terminal.Execute("apt install node-exporter");
        game.Update(Tuning.AptInstallSeconds + 1);
        Assert.True(Game.IsMonitored(server));
        return server;
    }

    [Fact]
    public void Without_node_exporter_there_are_no_alerts()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        server.PowerOff();
        DriveOf(server).Condition = 50;
        game.Update(10);
        Assert.Empty(game.Alerts);
        Assert.False(Game.IsMonitored(server));
    }

    [Fact]
    public void Down_server_raises_one_alert_until_it_is_back()
    {
        var game = Game.NewGame(seed: 1);
        var server = MonitoredServer(game);
        var raised = new List<Alert>();
        game.AlertRaised += raised.Add;

        server.PowerOff();
        game.Update(1);
        game.Update(1);
        Assert.Single(raised);
        Assert.Contains("nicht erreichbar", raised[0].Text);
        Assert.Equal("kiste1", raised[0].Server);

        server.PowerOn();
        game.Update(Tuning.RebootSeconds + 1);
        server.PowerOff();
        game.Update(1);
        Assert.Equal(2, raised.Count);
    }

    [Fact]
    public void Disk_alert_fires_once_at_sixty_percent()
    {
        var game = Game.NewGame(seed: 1);
        var server = MonitoredServer(game);
        DriveOf(server).Condition = 61;
        game.Update(1);
        Assert.Empty(game.Alerts);

        DriveOf(server).Condition = 60;
        game.Update(1);
        game.Update(1);
        Assert.Single(game.Alerts);
        Assert.Contains("/dev/sda", game.Alerts[0].Text);
    }

    [Fact]
    public void Degraded_raid_raises_an_alert()
    {
        var game = Game.NewGame(seed: 1);
        var server = MonitoredServer(game, raid1: true);
        game.BreakPart(server, server.Drives[1]);
        game.Update(1);
        Assert.Contains(game.Alerts, a => a.Text.Contains("degraded"));
        Assert.Contains(game.Alerts, a => a.Text.Contains("/dev/sdb ist ausgefallen"));
        Assert.Equal("DEGRADED", Game.MonitoringStatus(server));
    }

    [Fact]
    public void Tile_status_follows_the_server()
    {
        var game = Game.NewGame(seed: 1);
        var server = MonitoredServer(game);
        Assert.Equal("OK", Game.MonitoringStatus(server));
        Assert.True(Game.HasMonitoringData(server));

        game.Terminal.Execute("systemctl stop node-exporter");
        Assert.Equal("NO DATA", Game.MonitoringStatus(server));
        Assert.False(Game.HasMonitoringData(server));

        server.Reboot();
        Assert.Equal("BOOTET", Game.MonitoringStatus(server));
        server.PowerOff();
        Assert.Equal("DOWN", Game.MonitoringStatus(server));
    }

    [Fact]
    public void Sla_alert_when_availability_drops_below_sla_plus_one_point()
    {
        var game = Game.NewGame(seed: 1);
        var server = MonitoredServer(game);
        game.AddInquiry(new Inquiry("Frau Müller", Product.MiniVps, "hi", 4));
        var contract = game.AcceptInquiry(game.Inquiries.Last());
        Assert.True(game.Provision(contract, server).Ok);

        // Mini-VPS: SLA 95 %. 96 % ist noch okay, darunter Alarm.
        contract.ActiveSecondsThisWeek = 100;
        contract.UpSecondsThisWeek = 96;
        game.CheckAlerts();
        Assert.DoesNotContain(game.Alerts, a => a.Text.Contains("SLA"));

        contract.UpSecondsThisWeek = 95.9;
        game.CheckAlerts();
        Assert.Contains(game.Alerts, a => a.Text.Contains("SLA von Frau Müller"));
    }

    [Fact]
    public void Alerts_can_be_acknowledged_and_survive_save()
    {
        var game = Game.NewGame(seed: 1);
        var server = MonitoredServer(game);
        server.PowerOff();
        game.Update(1);
        DriveOf(server).Condition = 50;
        game.Update(1);
        Assert.Equal(2, game.Alerts.Count);

        game.Acknowledge(game.Alerts[0]);
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(2, loaded.Alerts.Count);
        Assert.True(loaded.Alerts[0].Acknowledged);
        Assert.False(loaded.Alerts[1].Acknowledged);

        // Aktive Gründe bleiben aktiv: Laden löst keinen doppelten Alarm aus.
        loaded.Update(1);
        Assert.Equal(2, loaded.Alerts.Count);

        loaded.AcknowledgeAll();
        Assert.All(loaded.Alerts, a => Assert.True(a.Acknowledged));
    }

    [Fact]
    public void Alert_history_keeps_the_last_fifty()
    {
        var game = Game.NewGame(seed: 1);
        var server = MonitoredServer(game);
        for (var i = 0; i < 60; i++)
        {
            server.PowerOff();
            game.Update(1);
            server.PowerOn();
            game.Update(Tuning.RebootSeconds + 1);
        }
        Assert.Equal(50, game.Alerts.Count);
        Assert.Equal(60, game.Alerts[^1].Id);
    }

    private static Parts.Drive DriveOf(Server s) => s.Drives[0];
}
