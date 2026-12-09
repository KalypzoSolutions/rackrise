using RackRise.Sim.Market;
using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using Xunit.Abstractions;

namespace RackRise.Sim.Tests;

/// <summary>
/// Automatischer Durchlauf als Zahlen-Check (AUFGABEN Phase 0 „Startzahlen prüfen“, M2-Ziel im GDD):
/// Ein einfacher Bot spielt von 800 € los. Er ersetzt keinen echten Playtest, zeigt aber, ob die Startzahlen
/// das M2-Ziel „5 laufende Server und mindestens ein Plattenausfall“ überhaupt erreichbar machen.
/// </summary>
public class PlaythroughTests(ITestOutputHelper output)
{
    private const int MaxDays = 140;

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Bot_reaches_five_running_servers_and_sees_a_disk_failure(ulong seed)
    {
        var game = Game.NewGame(seed);
        var diskFailures = 0;
        var minBalance = game.Wallet.Balance;
        int? dayFiveServers = null;
        game.PartFailed += (_, part) => { if (part is Drive) diskFailures++; };

        for (var hour = 0; hour < MaxDays * 24; hour++)
        {
            game.Update(Tuning.RealSecondsPerDay / 24);
            minBalance = Math.Min(minBalance, game.Wallet.Balance);
            if (hour % 4 == 0) Act(game);
            if (dayFiveServers is null && Running(game) >= 5) dayFiveServers = game.Clock.Day;
            if (dayFiveServers is not null && diskFailures > 0) break;
        }

        output.WriteLine($"Seed {seed}: 5 Server an Tag {dayFiveServers?.ToString() ?? "–"}, Plattenausfälle {diskFailures}, " +
                         $"Kasse {game.Wallet.Balance:0} €, Tiefststand {minBalance:0} €, Ruf {game.Reputation.Value}, " +
                         $"Kunden aktiv {game.Contracts.Count(c => c.Status == ContractStatus.Active)}, Raum {game.RoomCelsius:0.0} °C, {game.TotalWatts} W");
        Assert.NotNull(dayFiveServers);
        Assert.True(diskFailures > 0, "Kein Plattenausfall im Durchlauf.");
        Assert.True(minBalance > Tuning.OverdraftLimitEuro, "Bot ist an der Dispo-Grenze hängen geblieben.");
    }

    private static int Running(Game game) => game.Servers.Count(s => s.IsUp);

    internal static void Act(Game game)
    {
        Repair(game);
        BuildIfPossible(game);
        BuyParts(game);
        SetUpServers(game);
        Customers(game);
    }

    /// <summary>Aufgehängten Router neu starten, kaputte Platten tauschen, RAID neu aufbauen, kaputte Teile entsorgen.</summary>
    private static void Repair(Game game)
    {
        // Funkloch hängt sich auf (D-029): aus- und einschalten, sobald der Bot vorbeikommt.
        foreach (var device in game.NetworkDevices.Where(d => d.Hung).ToList()) Assert.True(game.RestartDevice(device).Ok);
        foreach (var server in game.Servers.Where(s => s.HasBrokenPart).ToList())
        {
            var spare = game.Inventory.OfType<Drive>().FirstOrDefault(d => !d.IsBroken);
            foreach (var broken in server.Parts.Where(p => p.IsBroken).ToList())
            {
                if (broken is not Drive || spare is null) continue;
                server.PowerOff();
                game.RemovePart(server, broken);
                game.InstallPart(server, spare);
                game.PowerOn(server);
                game.Dispose(broken);
                spare = null;
            }
        }
        foreach (var server in game.Servers.Where(s => s.IsUp && s.IsDegraded && s.Job is null))
        {
            var unsynced = server.Drives.FirstOrDefault(d => !d.IsBroken && !server.IsDriveSynced(d));
            if (unsynced is not null) game.StartRebuild(server, unsynced);
        }
        foreach (var server in game.Servers.Where(s => s.IsPoweredOn && !s.OsInstalled && s.Job is null && s.Drives.All(d => !d.IsBroken)))
            game.Terminal.ExecuteViaClick(server, server.Drives.Count >= 2 ? "install-os --raid1" : "install-os");
    }

    private static readonly Type[] Needed = [typeof(Chassis), typeof(Motherboard), typeof(Cpu), typeof(Ram), typeof(Drive), typeof(Drive), typeof(PowerSupply)];

    /// <summary>Günstigste passende K1-Teile im Bitbasar kaufen, solange Geld da ist (immer ein Polster behalten).</summary>
    private static void BuyParts(Game game)
    {
        if (game.Servers.Count + 1 > 6) return;
        var missing = Missing(game);
        foreach (var type in missing)
        {
            var listing = game.Listings
                .Where(l => Plain(l) && l.Part.GetType() == type && Fits(l.Part) && l.StatedCondition >= 50)
                .OrderBy(l => l.PriceEuro).FirstOrDefault();
            if (listing is null || game.Wallet.Balance - listing.PriceEuro < 60) continue;
            game.Buy(listing);
        }
        // Eine Ersatzplatte auf Lager halten.
        if (game.Servers.Count >= 2 && !game.Inventory.OfType<Drive>().Any() && !game.Deliveries.Any(d => d.Part is Drive))
        {
            var drive = game.Listings.Where(l => Plain(l) && l.Part is Drive d && d.SizeGb >= 500).OrderBy(l => l.PriceEuro).FirstOrDefault();
            if (drive is not null && game.Wallet.Balance - drive.PriceEuro > 60) game.Buy(drive);
        }
    }

    /// <summary>Was der Bot kauft: Festpreis, einzeln, getestet, mit Versand.</summary>
    private static bool Plain(Listing l) => l.Kind == ListingKind.FixedPrice && !l.IsBundle && !l.Untested && !l.PickupOnly;

    private static bool Fits(Part part) => part switch
    {
        Motherboard b => b.Socket == CpuSocket.K1 && b.Memory == MemoryGeneration.Ddr3,
        Cpu c => c.Socket == CpuSocket.K1,
        Ram r => r.Generation == MemoryGeneration.Ddr3,
        Chassis c => c.MaxBoard == FormFactor.Atx && c.DriveBays >= 2,
        PowerSupply p => p.CapacityWatts >= 300,
        Drive d => d.SizeGb >= 120,
        _ => false,
    };

    private static List<Type> Missing(Game game)
    {
        var have = game.Inventory.Concat(game.Deliveries.Select(d => d.Part)).Where(p => !p.IsBroken).Select(p => p.GetType()).ToList();
        var missing = new List<Type>();
        foreach (var type in Needed)
        {
            if (have.Remove(type)) continue;
            missing.Add(type);
        }
        // Spare-Platte nicht als Bauteil verplanen
        return missing;
    }

    private static void BuildIfPossible(Game game)
    {
        if (Missing(game).Count > 0 || game.Inventory.OfType<Drive>().Count(d => !d.IsBroken) < 2) return;
        var server = game.AddServer(game.NextServerName());
        foreach (var type in new[] { typeof(Chassis), typeof(Motherboard), typeof(Cpu), typeof(PowerSupply), typeof(Ram), typeof(Drive), typeof(Drive) })
        {
            var part = game.Inventory.Where(p => p.GetType() == type && !p.IsBroken && Fits(p)).OrderByDescending(p => p.ConditionPercent).FirstOrDefault();
            if (part is not null) game.InstallPart(server, part);
        }
        foreach (var ram in game.Inventory.OfType<Ram>().Where(Fits).ToList())
            if (game.InstallPart(server, ram).Ok is false) break;
        if (!server.IsComplete || !server.PsuSufficient)
        {
            foreach (var part in server.Parts.Reverse().ToList()) game.RemovePart(server, part);
            ((List<Server>)typeof(Game).GetField("_servers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(game)!).Remove(server);
            return;
        }
        game.PowerOn(server);
    }

    private static void SetUpServers(Game game)
    {
        foreach (var server in game.Servers.Where(s => s.IsUp && s.Job is null))
        {
            var missing = new[] { Tuning.MonitoringPackage, "nginx", "mariadb", "minecraft-server" }.FirstOrDefault(p => !server.IsServiceInstalled(p));
            if (missing is not null) game.Terminal.ExecuteViaClick(server, "apt install " + missing);
        }
    }

    private static void Customers(Game game)
    {
        foreach (var inquiry in game.Inquiries.Where(i => !i.Product.Dedicated).ToList())
        {
            var fits = game.Servers.Any(s => s.IsUp && game.FreeRamGb(s) >= inquiry.Product.RamGb && game.FreeStorageGb(s) >= inquiry.Product.StorageGb &&
                                              game.CpuLoadPercent(s) < 75);
            if (fits) game.AcceptInquiry(inquiry);
        }
        foreach (var contract in game.Contracts.Where(c => c.Status == ContractStatus.WaitingForProvisioning).ToList())
            foreach (var server in game.Servers.Where(s => s.IsUp).OrderBy(game.CpuLoadPercent))
                if (game.Provision(contract, server).Ok) break;
    }
}
