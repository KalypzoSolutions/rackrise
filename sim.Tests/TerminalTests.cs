using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

public class TerminalTests
{
    [Fact]
    public void Unknown_command_gives_a_tip()
    {
        var output = Game.NewGame().Terminal.Execute("frobnicate");
        Assert.StartsWith("frobnicate: command not found", output);
        Assert.Contains("help", output);
    }

    [Fact]
    public void Help_lists_the_commands()
    {
        var output = Game.NewGame().Terminal.Execute("help");
        foreach (var cmd in new[] { "ssh", "exit", "install-os", "apt install", "systemctl", "top" })
            Assert.Contains(cmd, output);
    }

    [Fact]
    public void Sudo_is_silently_accepted()
    {
        var terminal = Game.NewGame().Terminal;
        Assert.Equal(terminal.Execute("help"), terminal.Execute("sudo help"));
    }

    [Fact]
    public void Ssh_reports_unknown_and_powered_off_servers()
    {
        var game = Game.NewGame();
        BuildStarterServer(game);
        Assert.Contains("Could not resolve hostname", game.Terminal.Execute("ssh nix"));
        Assert.Contains("Ist der Server an?", game.Terminal.Execute("ssh kiste1"));
        Assert.Null(game.Terminal.Session);
    }

    [Fact]
    public void Ssh_and_exit_change_the_prompt()
    {
        var game = Game.NewGame();
        BuildStarterServer(game).PowerOn();
        var terminal = game.Terminal;

        terminal.Execute("ssh kiste1");
        Assert.Equal("root@kiste1:~#", terminal.Prompt);
        terminal.Execute("exit");
        Assert.Equal("admin@garage:~$", terminal.Prompt);
    }

    [Fact]
    public void Server_commands_need_a_session()
    {
        Assert.Contains("ssh <server>", Game.NewGame().Terminal.Execute("top"));
    }

    [Fact]
    public void Install_os_takes_the_tuned_time_and_locks_apt_meanwhile()
    {
        var game = Game.NewGame();
        var server = BuildStarterServer(game);
        server.PowerOn();
        var terminal = game.Terminal;
        terminal.Execute("ssh kiste1");

        terminal.Execute("install-os");
        game.Update(Tuning.InstallOsSeconds - 1);
        Assert.False(server.OsInstalled);
        Assert.Contains("Could not get lock", terminal.Execute("install-os --raid1") + terminal.Execute("apt install nginx"));

        game.Update(1);
        Assert.True(server.OsInstalled);
    }

    [Fact]
    public void Apt_needs_a_system_and_known_packages()
    {
        var game = Game.NewGame();
        BuildStarterServer(game).PowerOn();
        var terminal = game.Terminal;
        terminal.Execute("ssh kiste1");

        Assert.Contains("install-os", terminal.Execute("apt install nginx"));
        terminal.Execute("install-os");
        game.Update(Tuning.InstallOsSeconds);
        Assert.Contains("Unable to locate package", terminal.Execute("apt install kaffee"));
    }

    [Fact]
    public void Installed_service_can_be_stopped_and_started()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        var terminal = game.Terminal;

        terminal.Execute("apt install nginx");
        game.Update(Tuning.AptInstallSeconds);
        Assert.Contains("active (running)", terminal.Execute("systemctl status nginx"));

        terminal.Execute("systemctl stop nginx");
        Assert.Contains("inactive (dead)", terminal.Execute("systemctl status nginx.service"));
        terminal.Execute("systemctl start nginx");
        Assert.True(server.IsServiceRunning("nginx"));
        Assert.Contains("already the newest version", terminal.Execute("apt install nginx"));
        Assert.Contains("could not be found", terminal.Execute("systemctl status docker"));
    }

    [Fact]
    public void Services_come_back_after_a_reboot()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        game.Terminal.Execute("apt install nginx");
        game.Update(Tuning.AptInstallSeconds);

        server.PowerOff();
        Assert.False(server.IsServiceRunning("nginx"));
        server.PowerOn();
        Assert.True(server.IsServiceRunning("nginx"));
    }

    [Fact]
    public void Session_closes_when_the_server_goes_down()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        server.PowerOff();

        var output = game.Terminal.Execute("top");
        Assert.Contains("Connection to kiste1 closed.", output);
        Assert.Null(game.Terminal.Session);
    }

    [Fact]
    public void Click_path_types_the_command_visibly_and_takes_longer()
    {
        var game = Game.NewGame();
        var server = BuildStarterServer(game);
        server.PowerOn();

        game.Terminal.ExecuteViaClick(server, "install-os");
        Assert.Contains(game.Terminal.Log, l => l.Contains("[Klick]") && l.EndsWith("install-os"));
        Assert.Null(game.Terminal.Session);

        game.Update(Tuning.InstallOsSeconds);
        Assert.False(server.OsInstalled);
        game.Update(Tuning.InstallOsSeconds * (Tuning.ClickPathFactor - 1));
        Assert.True(server.OsInstalled);
    }

    [Fact]
    public void Top_shows_resources_and_customers()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        game.Provision(game.AcceptInquiry(game.Inquiries.Single()), server);

        var output = game.Terminal.Execute("top");
        Assert.Contains("CPU load: 15 %", output); // 1 Kern × 60 % ÷ 4 Kerne
        Assert.Contains("1/4 cores allocated", output);
        Assert.Contains("Lena", output);
    }
}
