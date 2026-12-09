using RackRise.Sim.Parts;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

public class TerminalSystemTests
{
    [Fact]
    public void Help_lists_all_twenty_required_commands()
    {
        var output = Game.NewGame().Terminal.Execute("help");
        foreach (var cmd in new[] { "help", "ssh", "exit", "ls", "cd", "cat", "install-os", "apt install", "systemctl", "top",
                                    "df", "free", "lsblk", "smartctl", "ping", "ip a", "journalctl", "reboot", "shutdown" })
            Assert.Contains(cmd, output);
        var terminal = Game.NewGame().Terminal;
        Assert.Contains("man <befehl>", output);
        Assert.Contains("Mit einem Server verbinden", terminal.Execute("man ssh"));
        Assert.Contains("No manual entry", terminal.Execute("man kaffee"));
    }

    [Fact]
    public void Admin_pc_has_a_home_with_files()
    {
        var terminal = Game.NewGame().Terminal;
        Assert.Equal("Dokumente/  Downloads/  kaffee.txt  todo.txt", terminal.Execute("ls"));
        Assert.Contains("Profit", terminal.Execute("cat todo.txt"));
    }

    [Fact]
    public void Cd_navigates_and_the_prompt_shows_the_folder()
    {
        var game = Game.NewGame();
        ReadyServer(game);
        var terminal = game.Terminal;

        Assert.Equal("", terminal.Execute("cd /var/log"));
        Assert.Equal("root@kiste1:/var/log#", terminal.Prompt);
        Assert.Contains("syslog", terminal.Execute("ls"));
        terminal.Execute("cd ..");
        Assert.Equal("/var", terminal.Cwd);
        terminal.Execute("cd");
        Assert.Equal("root@kiste1:~#", terminal.Prompt);
        Assert.Contains("No such file or directory", terminal.Execute("cd /gibtsnicht"));
        Assert.Contains("Not a directory", terminal.Execute("cd notiz.txt"));
    }

    [Fact]
    public void Cat_reads_files_and_rejects_folders()
    {
        var game = Game.NewGame();
        ReadyServer(game);
        var terminal = game.Terminal;

        Assert.Equal("kiste1", terminal.Execute("cat /etc/hostname"));
        Assert.Contains("Is a directory", terminal.Execute("cat /etc"));
        Assert.Contains("No such file", terminal.Execute("cat nix.txt"));
    }

    [Fact]
    public void Installed_services_get_config_and_log_files()
    {
        var game = Game.NewGame();
        ReadyServer(game);
        game.Terminal.Execute("apt install nginx");
        game.Update(Tuning.AptInstallSeconds);

        Assert.Contains("nginx.conf", game.Terminal.Execute("ls /etc"));
        Assert.Contains("Started nginx.service", game.Terminal.Execute("cat /var/log/nginx.log"));
    }

    [Fact]
    public void Rescue_system_only_has_a_readme()
    {
        var game = Game.NewGame();
        BuildStarterServer(game).PowerOn();
        game.Terminal.Execute("ssh kiste1");
        Assert.Equal("LIESMICH.txt", game.Terminal.Execute("ls"));
        Assert.Equal("df: no file systems processed", game.Terminal.Execute("df -h"));
    }

    [Fact]
    public void Df_and_free_show_what_customers_use()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        game.Provision(game.AcceptInquiry(game.Inquiries.Single()), server);

        var df = game.Terminal.Execute("df -h");
        Assert.Contains("/dev/sda1", df);
        Assert.Contains("1000G", df);
        Assert.Contains("20G", df);
        Assert.Contains("   16Gi     2Gi    14Gi", game.Terminal.Execute("free -h"));
    }

    [Fact]
    public void Lsblk_lists_drives_and_the_raid()
    {
        var game = Game.NewGame();
        ReadyServer(game, raid1: true);
        var output = game.Terminal.Execute("lsblk");
        Assert.Contains("sda", output);
        Assert.Contains("sdb", output);
        Assert.Contains("raid1", output);
        Assert.Contains("/dev/md0", game.Terminal.Execute("df -h"));
    }

    [Fact]
    public void Smartctl_shows_health_and_warns_on_worn_drives()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game); // Startplatten haben 70 %
        var terminal = game.Terminal;

        var healthy = terminal.Execute("smartctl -a /dev/sda");
        Assert.Contains("Health:        70 %", healthy);
        Assert.Contains("PASSED", healthy);
        Assert.DoesNotContain("WARNUNG", healthy);

        server.Drives[1].ConditionPercent = Tuning.SmartWarnPercent;
        Assert.Contains("WARNUNG", terminal.Execute("smartctl -a /dev/sdb"));

        server.Drives[1].ConditionPercent = Tuning.SmartFailPercent;
        var failing = terminal.Execute("smartctl -a /dev/sdb");
        Assert.Contains("FAILED!", failing);
        Assert.Contains("Sofort tauschen", failing);

        Assert.Contains("No such device", terminal.Execute("smartctl -a /dev/sdz"));
    }

    [Fact]
    public void Ip_shows_addresses_on_admin_pc_and_servers()
    {
        var game = Game.NewGame();
        Assert.Contains(Game.AdminPcAddress, game.Terminal.Execute("ip a"));
        var server = ReadyServer(game);
        Assert.Contains(game.AddressOf(server), game.Terminal.Execute("ip a"));
        Assert.Equal("usage: ip a", game.Terminal.Execute("ip"));
    }

    [Fact]
    public void Ping_reaches_running_servers_and_the_internet_but_not_dead_ones()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        var terminal = game.Terminal;
        terminal.Execute("exit");

        Assert.Contains("0% packet loss", terminal.Execute("ping kiste1"));
        Assert.Contains("0% packet loss", terminal.Execute($"ping {game.AddressOf(server)}"));
        Assert.Contains("0% packet loss", terminal.Execute("ping example.com"));
        Assert.Contains("Name or service not known", terminal.Execute("ping nirgendwo"));

        server.PowerOff();
        var dead = terminal.Execute("ping kiste1");
        Assert.Contains("Destination Host Unreachable", dead);
        Assert.Contains("100% packet loss", dead);
    }

    [Fact]
    public void Journalctl_shows_service_state()
    {
        var game = Game.NewGame();
        ReadyServer(game);
        var terminal = game.Terminal;
        terminal.Execute("apt install nginx");
        game.Update(Tuning.AptInstallSeconds);

        Assert.Contains("Started nginx.service", terminal.Execute("journalctl -u nginx"));
        terminal.Execute("systemctl stop nginx");
        Assert.Contains("Stopped nginx.service", terminal.Execute("journalctl -u nginx"));
        Assert.Equal("-- No entries --", terminal.Execute("journalctl -u docker"));
        Assert.Contains("Garagix", terminal.Execute("journalctl"));
    }

    [Fact]
    public void Reboot_takes_the_server_down_for_the_tuned_time()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        var terminal = game.Terminal;
        terminal.Execute("apt install nginx");
        game.Update(Tuning.AptInstallSeconds);

        Assert.Contains("closed by remote host", terminal.Execute("reboot"));
        Assert.Null(terminal.Session);
        Assert.False(server.IsUp);
        Assert.False(server.IsServiceRunning("nginx"));
        Assert.Contains("Connection refused", terminal.Execute("ssh kiste1"));
        Assert.Contains("Unreachable", terminal.Execute("ping kiste1"));

        game.Update(Tuning.RebootSeconds);
        Assert.True(server.IsUp);
        Assert.True(server.IsServiceRunning("nginx"));
    }

    [Fact]
    public void Reboot_counts_as_downtime_for_customers()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        var contract = game.AcceptInquiry(game.Inquiries.Single());
        game.Provision(contract, server);

        server.Reboot();
        game.Update(Tuning.RebootSeconds / 2);
        Assert.False(contract.IsServed);
        game.Update(Tuning.RebootSeconds);
        Assert.True(contract.IsServed);
    }

    [Fact]
    public void Shutdown_powers_off_and_closes_the_session()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        var output = game.Terminal.Execute("shutdown now");

        Assert.Contains("Knopf", output);
        Assert.False(server.IsPoweredOn);
        Assert.Null(game.Terminal.Session);
        Assert.Equal("admin@garage:~$", game.Terminal.Prompt);
    }

    [Fact]
    public void Reboot_works_via_click_too()
    {
        var game = Game.NewGame();
        var server = ReadyServer(game);
        game.Terminal.Execute("exit");
        game.Terminal.ExecuteViaClick(server, "reboot");
        Assert.True(server.IsBooting);
    }

    [Fact]
    public void New_parts_report_full_health()
    {
        var game = Game.NewGame();
        game.Inventory.RemoveAll(p => p is Drive);
        game.Inventory.Add(new Drive("Neu", 40m, 1000));
        ReadyServer(game);
        Assert.Contains("Health:        100 %", game.Terminal.Execute("smartctl -a /dev/sda"));
    }
}
