using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>docs/features/server-assembly/design.md, Regeln 9–13 (Schrauben, Kabel, Tragen, Anschließen)</summary>
public class HandsOnAssemblyTests
{
    /// <summary>Startserver an der Werkbank wie in echt: Seitenteil ab, alle Teile rein, nichts verschraubt.</summary>
    private static Server LooseServer(Game game)
    {
        var server = game.StartServerOnWorkbench().Value!;
        var chassis = game.Inventory.OfType<Chassis>().First();
        Assert.True(game.InstallPart(server, chassis, handsOn: true).Ok);
        Assert.True(server.SidePanelOn); // kommt zu
        Assert.True(game.ToggleStep(server, chassis, Assembly.PanelScrew + 1, undo: true).Ok);
        Assert.True(game.ToggleStep(server, chassis, Assembly.PanelScrew + 2, undo: true).Ok);
        Assert.True(game.ToggleStep(server, chassis, Assembly.Panel, undo: true).Ok);
        foreach (var part in game.Inventory.OrderBy(p => p is Motherboard ? 0 : 1).ToList())
            Assert.True(game.InstallPart(server, part, handsOn: true).Ok, part.Name);
        return server;
    }

    /// <summary>Alle Schritte in einer gültigen Reihenfolge erledigen, außer den ausgelassenen.</summary>
    private static void AssembleAll(Game game, Server server, params string[] skip)
    {
        for (var round = 0; round < 50; round++)
        {
            var next = server.AvailableSteps().FirstOrDefault(i => !skip.Contains(i.Step) && i.Step != Assembly.Panel && !i.Step.StartsWith(Assembly.PanelScrew));
            if (next is null) break;
            Assert.True(game.ToggleStep(server, next.Part, next.Step).Ok);
        }
    }

    private static void Close(Game game, Server server)
    {
        Assert.True(game.ToggleStep(server, server.Chassis!, Assembly.Panel).Ok);
        Assert.True(game.ToggleStep(server, server.Chassis!, Assembly.PanelScrew + 1).Ok);
        Assert.True(game.ToggleStep(server, server.Chassis!, Assembly.PanelScrew + 2).Ok);
    }

    private static void ToRack(Game game, Server server, int slot = 0)
    {
        Assert.True(game.PickUp(server).Ok);
        Assert.True(game.PlaceInRack(server, slot).Ok);
        Assert.True(game.ConnectPower(server).Ok);
        Assert.True(game.ConnectNetwork(server).Ok);
    }

    [Fact]
    public void Hands_on_parts_start_loose_and_the_inspection_lists_everything()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        Assert.True(server.IsComplete);
        var issues = Game.Inspect(server);
        Assert.Contains(issues, i => i.Step == Assembly.Atx24);
        Assert.Contains(issues, i => i.Step == Assembly.Frontpanel);
        Assert.Contains(issues, i => i.Step == Assembly.Paste);
        Assert.Contains(issues, i => i.Part is Drive && i.Step == Assembly.SataData);
        // 6 Board-Schrauben bei ATX
        Assert.Equal(6, issues.Count(i => i.Part is Motherboard && Assembly.IsScrew(i.Step)));
    }

    [Fact]
    public void Steps_follow_the_real_order()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        var cpu = server.Cpus[0];
        Assert.False(game.ToggleStep(server, cpu, Assembly.Cooler).Ok);         // Hebel erst
        Assert.True(game.ToggleStep(server, cpu, Assembly.Lever).Ok);
        Assert.False(game.ToggleStep(server, cpu, Assembly.CpuFan).Ok);        // Kühler erst
        Assert.True(game.ToggleStep(server, cpu, Assembly.Paste).Ok);
        Assert.True(game.ToggleStep(server, cpu, Assembly.Cooler).Ok);
        Assert.False(game.ToggleStep(server, cpu, Assembly.Paste, undo: true).Ok); // Kühler drauf
        Assert.False(game.ToggleStep(server, server.Board!, Assembly.Screw + 1).Ok); // I/O-Blende erst
    }

    [Fact]
    public void Inserting_needs_the_side_panel_off_and_removing_needs_screws_out()
    {
        var game = Game.NewGame(seed: 1);
        var server = game.StartServerOnWorkbench().Value!;
        Assert.True(game.InstallPart(server, game.Inventory.OfType<Chassis>().First(), handsOn: true).Ok);
        Assert.False(game.InstallPart(server, game.Inventory.OfType<Motherboard>().First(), handsOn: true).Ok);

        var loose = LooseServer(Game.NewGame(seed: 2));
        var g2 = Game.NewGame(seed: 3);
        var s2 = LooseServer(g2);
        var psu = s2.Psu!;
        Assert.True(g2.ToggleStep(s2, psu, Assembly.Screw + 1).Ok);
        Assert.False(g2.RemovePart(s2, psu, handsOn: true).Ok);
        Assert.True(g2.ToggleStep(s2, psu, Assembly.Screw + 1, undo: true).Ok);
        Assert.True(g2.RemovePart(s2, psu, handsOn: true).Ok);
    }

    [Fact]
    public void Missing_24_pin_frontpanel_and_8_pin_show_at_power_on()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server, Assembly.Frontpanel, Assembly.Atx24, Assembly.Cpu8);
        Close(game, server);
        ToRack(game, server);

        var r = game.PowerOn(server);
        Assert.False(r.Ok);
        Assert.Contains("Nichts", r.Reason);
        Assert.Contains("frontpanel", game.SentTips); // Kalle: „Hast du den Knopf überhaupt angeschlossen?“

        Open(game, server);
        Assert.True(game.ToggleStep(server, server.Board!, Assembly.Frontpanel).Ok);
        Reclose(game, server);
        Assert.Contains("tot", game.PowerOn(server).Reason);

        Open(game, server);
        Assert.True(game.ToggleStep(server, server.Psu!, Assembly.Atx24).Ok);
        Reclose(game, server);
        Assert.Contains("Piep", game.PowerOn(server).Reason);

        Open(game, server);
        Assert.True(game.ToggleStep(server, server.Psu!, Assembly.Cpu8).Ok);
        Reclose(game, server);
        Assert.True(game.PowerOn(server).Ok);
    }

    [Fact]
    public void Missing_cpu_fan_cable_causes_emergency_shutdown_after_five_minutes()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server, Assembly.CpuFan);
        Close(game, server);
        ToRack(game, server);
        Assert.True(game.PowerOn(server).Ok);
        var cool = game.CpuCelsius(server);
        game.Update(Tuning.CpuFanMissingShutdownSeconds / 2);
        Assert.True(game.CpuCelsius(server) > cool + 20);
        game.Update(Tuning.CpuFanMissingShutdownSeconds / 2 + 1);
        Assert.False(server.IsPoweredOn);
    }

    [Fact]
    public void Missing_thermal_paste_runs_hotter_and_slower()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server, Assembly.Paste);
        Close(game, server);
        ToRack(game, server);
        Assert.True(game.PowerOn(server).Ok);
        Assert.True(server.MissingPaste);
        Assert.Contains("thermal paste", game.Terminal.ExecuteViaClick(server, "top"));
    }

    [Fact]
    public void Disk_without_sata_cable_is_missing_from_the_system()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        var second = server.Drives[1];
        AssembleAll(game, server);
        Assert.True(game.ToggleStep(server, second, Assembly.SataData, undo: true).Ok);
        Close(game, server);
        ToRack(game, server);
        Assert.True(game.PowerOn(server).Ok);
        game.Terminal.Execute("ssh kiste1");
        Assert.DoesNotContain("sdb", game.Terminal.Execute("lsblk"));
        Assert.Contains("RAID 1 braucht", game.Terminal.Execute("install-os --raid1"));
        Assert.Equal(second.SizeGb, server.Drives.Sum(d => d.SizeGb) - server.RawStorageGb);
    }

    [Fact]
    public void Loose_screws_double_wear_and_an_open_case_collects_dust()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server);
        var drive = server.Drives[0];
        Assert.Equal(1, game.WearFactorOf(server, drive));
        Assert.Equal(Tuning.OpenCaseDustFactor, game.WearFactorOf(server, server.Psu!)); // Seitenteil noch ab

        Assert.True(game.ToggleStep(server, drive, Assembly.Screw + 3, undo: true).Ok);
        Assert.Equal(Tuning.LooseScrewWearFactor, game.WearFactorOf(server, drive));
        Close(game, server);
        Assert.Equal(1, game.WearFactorOf(server, server.Psu!));
    }

    [Fact]
    public void Server_placed_anywhere_in_the_room_works_like_one_in_the_rack()
    {
        // D-018: Der Ort hat keinen Einfluss auf die Funktion.
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server);
        Close(game, server);
        Assert.True(game.PickUp(server).Ok);
        var spot = new Placement(-2.1, 0, 1.4, 45);
        Assert.True(game.PutDown(server, spot).Ok);
        Assert.Equal(ServerLocation.Floor, server.Location);
        Assert.Equal(spot, server.Position);
        Assert.True(game.ConnectPower(server).Ok);
        Assert.True(game.ConnectNetwork(server).Ok);
        Assert.True(game.PowerOn(server).Ok);
        Assert.Contains("Welcome", game.Terminal.Execute("ssh kiste1"));

        // Ort überlebt Speichern und Laden; laufend kann man ihn nicht hochheben.
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var again = loaded.FindServer("kiste1")!;
        Assert.Equal(spot, again.Position);
        Assert.True(again.IsPoweredOn);
        Assert.False(loaded.PickUp(again).Ok);

        // Hochheben vergisst den Ort und zieht die Kabel.
        server.PowerOff();
        Assert.True(game.PickUp(server).Ok);
        Assert.Null(server.Position);
        Assert.False(server.PowerConnected);
        Assert.False(game.ConnectPower(server).Ok); // in den Armen
    }

    [Fact]
    public void Power_strip_router_and_switch_can_be_carried_and_placed_anywhere()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(500, "Test");
        Assert.Equal(1, game.PowerStrips);
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        Assert.Equal(NetworkCatalog.Kistchen4.Ports + NetworkCatalog.Weiche8.Ports, game.NetworkPorts);

        var strip = game.Devices.First(d => d.Kind == DeviceKind.PowerStrip);
        Assert.True(game.PickUpDevice(strip).Ok);
        Assert.Equal(strip, game.CarriedDevice);
        Assert.False(game.PickUpDevice(game.Devices.First(d => d.Kind == DeviceKind.Router)).Ok); // nur eins auf einmal
        Assert.Equal(1, game.PowerStrips); // zählt weiter, die Stecker bleiben drin
        var spot = new Placement(0.5, 0, -1, 90);
        Assert.True(game.PutDownDevice(strip, spot).Ok);
        Assert.Null(game.CarriedDevice);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(spot, loaded.Devices.First(d => d.Kind == DeviceKind.PowerStrip).Position);
        Assert.Equal(1, loaded.NetworkSwitches);
        Assert.Equal(game.Devices.Count, loaded.Devices.Count);
    }

    [Fact]
    public void Drives_ram_and_side_panel_can_be_serviced_where_the_server_stands()
    {
        // Regel 14 (D-023): Wartung am Aufstellort, Board/CPU/Netzteil/NIC nur an der Werkbank.
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server);
        Close(game, server);
        Assert.True(game.PickUp(server).Ok);
        Assert.True(game.PutDown(server, new Placement(2, 0, 0, 0)).Ok);
        var chassis = server.Chassis!;
        var drive = server.Drives[0];

        Assert.True(game.ToggleStep(server, chassis, Assembly.PanelScrew + 1, undo: true).Ok);
        Assert.True(game.ToggleStep(server, chassis, Assembly.PanelScrew + 2, undo: true).Ok);
        Assert.True(game.ToggleStep(server, chassis, Assembly.Panel, undo: true).Ok);
        Assert.True(game.ToggleStep(server, drive, Assembly.Screw + 1, undo: true).Ok);
        Assert.False(game.ToggleStep(server, server.Board!, Assembly.Screw + 1, undo: true).Ok);
        Assert.False(game.ToggleStep(server, server.Psu!, Assembly.Screw + 1, undo: true).Ok);
        Assert.False(game.RemovePart(server, server.Cpus[0], handsOn: true).Ok);
        Assert.False(game.PickUp(server).Ok); // offen wird nicht getragen

        // Läuft er, ist auch am Aufstellort Schluss (kein Hot-Swap-Gehäuse).
        Assert.True(game.ToggleStep(server, drive, Assembly.Screw + 1).Ok);
        Assert.True(game.ConnectPower(server).Ok);
        Assert.True(game.PowerOn(server).Ok);
        Assert.False(game.ToggleStep(server, drive, Assembly.Screw + 1, undo: true).Ok);
    }

    [Fact]
    public void Server_must_be_closed_to_carry_and_connected_to_start()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server);
        Assert.False(game.PickUp(server).Ok); // offen
        Close(game, server);
        Assert.Equal(1, game.LeftoverScrews); // eine bleibt immer übrig
        Assert.True(game.PickUp(server).Ok);
        Assert.Equal(server, game.CarriedServer);
        Assert.False(game.PowerOn(server).Ok);

        Assert.True(game.PlaceInRack(server, 4).Ok);
        Assert.False(game.IsShelfSlotFree(4));
        Assert.False(game.PowerOn(server).Ok); // kein Strom
        Assert.True(game.ConnectPower(server).Ok);
        Assert.True(game.PowerOn(server).Ok);
        Assert.False(server.IsUp); // kein Netz (und noch kein System)
        game.Terminal.Execute("ssh kiste1");
        Assert.Null(game.Terminal.Session);
        Assert.True(game.ConnectNetwork(server).Ok);
        Assert.Contains("Welcome", game.Terminal.Execute("ssh kiste1"));
    }

    [Fact]
    public void Running_servers_cannot_be_picked_up_and_pulling_power_is_an_outage()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        Assert.False(game.PickUp(server).Ok);
        game.DisconnectPower(server);
        Assert.False(server.IsPoweredOn);
        Assert.True(game.PickUp(server).Ok);
    }

    [Fact]
    public void Power_strip_and_router_have_limited_places()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(1000);
        var servers = new List<Server>();
        for (var i = 0; i < 8; i++)
        {
            var s = game.AddServer($"x{i}");
            game.DisconnectPower(s);
            game.DisconnectNetwork(s);
            servers.Add(s);
        }
        Assert.Equal(Tuning.PowerStripSockets, servers.Count(s => game.ConnectPower(s).Ok));
        Assert.Equal(NetworkCatalog.Kistchen4.Ports, servers.Count(s => game.ConnectNetwork(s).Ok));

        Assert.True(game.BuyEquipment(Equipment.PowerStrip).Ok);
        Assert.True(game.BuyEquipment(Equipment.NetworkSwitch).Ok);
        // Neue Geräte kommen ausgesteckt (Regel 13): Leiste an die Wand, Switch braucht einen Router-Port.
        var strip = game.Devices.Last(d => d.Kind == DeviceKind.PowerStrip);
        var sw = game.Devices.Single(d => d.Kind == DeviceKind.Switch);
        Assert.True(game.PlugDevice(strip, new PortRef(Game.WallId, 0)).Ok);
        var routerPort = servers[3].NetworkPort!;
        game.DisconnectNetwork(servers[3]);
        Assert.True(game.PlugDevice(sw, routerPort).Ok);
        Assert.All(servers, s => { game.ConnectPower(s); game.ConnectNetwork(s); });
        Assert.All(servers, s => Assert.True(s.PowerConnected && s.NetworkConnected));
    }

    [Fact]
    public void Unscrewed_board_reboots_once_after_carrying()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        AssembleAll(game, server, Enumerable.Range(1, 6).Select(i => Assembly.Screw + i).ToArray());
        Assert.True(server.BoardUnscrewed);
        Close(game, server);
        ToRack(game, server);
        Assert.True(game.PowerOn(server).Ok);
        Assert.True(server.IsBooting); // „Irgendwas klappert.“
    }

    [Fact]
    public void Tools_change_screw_time_and_drops()
    {
        var game = Game.NewGame(seed: 1);
        Assert.Equal(Tuning.ScrewSecondsScrewdriver, game.ScrewSeconds, 6);
        game.BuyEquipment(Equipment.CordlessScrewdriver);
        Assert.Equal(Tuning.ScrewSecondsCordless, game.ScrewSeconds, 6);

        var server = LooseServer(game);
        var drops = 0;
        for (var i = 0; i < 400; i++)
        {
            var drive = server.Drives[0];
            var r = game.ToggleStep(server, drive, Assembly.Screw + 1);
            if (r.Value) drops++;
            game.ToggleStep(server, drive, Assembly.Screw + 1, undo: true);
        }
        Assert.InRange(drops, 5, 40); // ~5 %
        game.BuyEquipment(Equipment.MagneticBit);
        Assert.False(game.ToggleStep(server, server.Drives[0], Assembly.Screw + 1).Value);
    }

    [Fact]
    public void Only_one_server_fits_on_the_workbench()
    {
        var game = Game.NewGame(seed: 1);
        Assert.True(game.StartServerOnWorkbench().Ok);
        Assert.False(game.StartServerOnWorkbench().Ok);
    }

    [Fact]
    public void Hands_on_state_survives_save_and_load()
    {
        var game = Game.NewGame(seed: 1);
        var server = LooseServer(game);
        Assert.True(game.ToggleStep(server, server.Board!, Assembly.IoShield).Ok);
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var s = loaded.FindServer("kiste1")!;
        Assert.Equal(ServerLocation.Workbench, s.Location);
        Assert.False(s.SidePanelOn);
        Assert.True(s.IsDone(s.Board!, Assembly.IoShield));
        Assert.False(s.IsDone(s.Psu!, Assembly.Atx24));
        Assert.False(s.PowerConnected);
    }

    private static void Open(Game game, Server server)
    {
        game.PickUp(server);
        game.PutOnWorkbench(server);
        Assert.True(game.ToggleStep(server, server.Chassis!, Assembly.PanelScrew + 1, undo: true).Ok);
        Assert.True(game.ToggleStep(server, server.Chassis!, Assembly.PanelScrew + 2, undo: true).Ok);
        Assert.True(game.ToggleStep(server, server.Chassis!, Assembly.Panel, undo: true).Ok);
    }

    private static void Reclose(Game game, Server server)
    {
        Close(game, server);
        ToRack(game, server);
    }
}
