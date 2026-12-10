using RackRise.Sim.Parts;
using RackRise.Sim.Servers;
using RackRise.Sim.Time;

namespace RackRise.Sim;

/// <summary>Verschleiß & Wartung (docs/features/wear/design.md).</summary>
public sealed partial class Game
{
    /// <summary>Druckluftspray-Dosen im Lager (zum Entstauben).</summary>
    public int DustSprays { get; private set; }

    /// <summary>Wird ausgelöst, wenn ein Teil kaputtgeht (für Ton und Effekte im Client).</summary>
    public event Action<Server, Part>? PartFailed;

    /// <summary>Verschleiß pro Spieltag Laufzeit für ein Teil (Regel 1).</summary>
    public static double WearPerDay(Part part) => part switch
    {
        Drive { Ssd: true } => Tuning.WearSsdPerDay,
        Drive => Tuning.WearHddPerDay,
        PowerSupply => Tuning.WearPsuPerDay,
        Chassis => 0,
        _ => Tuning.WearOtherPerDay,
    };

    /// <summary>
    /// Verschleiß-Faktor eines Teils (zusätzlich Stapel-Wärme × 1,2, Zusammenbau Regel 15): Hitze über 35 °C × 2 (Regel 2), lose Schrauben × 2 und offenes Gehäuse × 1,5 für
    /// Lüfter von CPU und Netzteil (Zusammenbau Regeln 9–10).
    /// </summary>
    public double WearFactorOf(Server server, Part part)
    {
        var factor = HeatWearFactor;
        if (server.IsLoose(part)) factor *= Tuning.LooseScrewWearFactor;
        if (part is Cpu or PowerSupply && server.Chassis is not null && !server.SidePanelOn) factor *= Tuning.OpenCaseDustFactor;
        if (part is Cpu or PowerSupply && HasStackHeat(server)) factor *= Tuning.StackHeatWearFactor;
        return factor;
    }

    /// <summary>Ausfallchance pro Spieltag nach Zustand (Regel 3).</summary>
    public static double FailureChance(Part part) => part.ConditionPercent switch
    {
        <= 0 => 100,
        <= Tuning.FailureCriticalPercent => Tuning.FailureChanceBelow10,
        <= Tuning.FailureBelowPercent => Tuning.FailureChanceBelow25,
        _ => 0,
    };

    /// <summary>Teile eingeschalteter Server altern; kaputter RAM löst zufällige Neustarts aus.</summary>
    private void SimulateWear(Server server, double seconds)
    {
        if (!server.IsPoweredOn) return;
        var days = seconds / Tuning.RealSecondsPerDay;
        foreach (var part in server.Parts.Where(p => !p.IsBroken))
            part.Condition -= WearPerDay(part) * WearFactorOf(server, part) * days;

        if (server.RamModules.Any(r => r.IsBroken) && !server.IsBooting)
        {
            var hours = GameClock.ToGameHours(seconds);
            var chance = (1 - Math.Pow(1 - Tuning.BrokenRamRebootChancePerHour / 100, hours)) * 100;
            if (Random.Chance(chance)) server.Reboot();
        }
    }

    /// <summary>Einmal pro Spieltag würfelt jedes Teil eines laufenden Servers (Regel 3).</summary>
    private void RollFailures()
    {
        foreach (var server in _servers.Where(s => s.IsPoweredOn))
            foreach (var part in server.Parts.Where(p => !p.IsBroken).ToList())
            {
                var chance = FailureChance(part);
                if (chance > 0 && Random.Chance(chance)) BreakPart(server, part);
            }
    }

    /// <summary>Teil geht kaputt, mit den Folgen aus Regel 4.</summary>
    internal void BreakPart(Server server, Part part)
    {
        part.Break();
        switch (part)
        {
            case Drive:
                if (server.Job is { Kind: JobKind.RaidRebuild } rebuild && IndexOfDrive(server, (Drive)part) == int.Parse(rebuild.Argument!))
                    server.Job = null; // die neue Platte selbst ist hin
                if (server.OsInstalled && (server.StorageMode == StorageMode.Single || !server.HealthyDataDrives.Any()))
                    server.Crash();
                break;
            case PowerSupply or Cpu or Motherboard or NetworkCard:
                server.HardOff();
                break;
            // RAM: Neustarts in SimulateWear. Gehäuse altert nicht.
        }
        PartFailed?.Invoke(server, part);
    }

    /// <summary>RAID 1 wieder vollständig machen: neue Platte spiegeln (Regel 4, mdadm --add).</summary>
    internal ActionResult StartRebuild(Server server, Drive drive, double factor = 1)
    {
        if (!server.Drives.Contains(drive)) return ActionResult.Fail("Diese Platte steckt nicht in dem Server.");
        if (!server.OsInstalled || server.StorageMode != StorageMode.Mirror) return ActionResult.Fail("Auf diesem Server läuft kein RAID 1.");
        if (drive.IsBroken) return ActionResult.Fail("Die Platte ist kaputt. Erst tauschen.");
        if (server.IsDriveSynced(drive)) return ActionResult.Fail("Die Platte ist schon Teil des RAID.");
        if (!server.HealthyDataDrives.Any()) return ActionResult.Fail("Es gibt keine heile Platte mehr, von der gespiegelt werden kann.");
        return StartJob(server, JobKind.RaidRebuild, IndexOfDrive(server, drive).ToString(), Tuning.RaidRebuildSeconds * factor);
    }

    private static int IndexOfDrive(Server server, Drive drive)
    {
        for (var i = 0; i < server.Drives.Count; i++)
            if (ReferenceEquals(server.Drives[i], drive)) return i;
        return -1;
    }

    /// <summary>Druckluftspray kaufen (5 €, sofort da).</summary>
    internal ActionResult BuyDustSpray()
    {
        if (!Wallet.TrySpend(Tuning.DustSprayEuro, "Bitbasar: Druckluftspray"))
            return ActionResult.Fail($"Zu wenig Geld: Das würde über die Dispo-Grenze von {Tuning.OverdraftLimitEuro} € gehen.");
        DustSprays++;
        return ActionResult.Success;
    }

    /// <summary>Entstauben: Lüfter von CPU und Netzteil +20 Zustand, höchstens 90 % (Regel 6). Server muss aus sein.</summary>
    internal ActionResult Dust(Server server)
    {
        if (server.IsPoweredOn) return ActionResult.Fail("Erst ausschalten. Druckluft in laufende Lüfter ist eine schlechte Idee.");
        if (DustSprays == 0) return ActionResult.Fail("Kein Druckluftspray da. Gibt's im Bitbasar für 5 €.");
        DustSprays--;
        foreach (var part in server.Parts.Where(p => p is Cpu or PowerSupply && !p.IsBroken))
            part.Condition = Math.Max(part.Condition, Math.Min(part.Condition + Tuning.DustBonus, Tuning.DustMaxPercent));
        return ActionResult.Success;
    }

    /// <summary>Kaputtes Teil beim Wertstoffhof abgeben (2 €, Regel 7).</summary>
    internal ActionResult Dispose(Part part)
    {
        if (!part.IsBroken) return ActionResult.Fail("Das Teil ist noch heil. Lieber verkaufen.");
        if (!Inventory.Contains(part)) return ActionResult.Fail("Das Teil liegt nicht im Lager.");
        if (!Wallet.TrySpend(Tuning.DisposalEuro, "Wertstoffhof")) return ActionResult.Fail("Nicht mal für den Wertstoffhof reicht das Geld.");
        Inventory.Remove(part);
        MarketVersion++;
        return ActionResult.Success;
    }
}
