using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Gebrauchte Komplettserver zum Ausschlachten (docs/features/used-market/design.md Regel 13, D-027).</summary>
public sealed partial class Game
{
    /// <summary>Ein zufällig zusammengestellter, kompatibler Server für ein Inserat.</summary>
    private sealed record CompleteBuild(List<Part> Parts, string? Missing, int? BonusIndex, bool Unwiped);

    /// <summary>
    /// Gehäuse, passendes Board, CPU, 1–4 RAM, 0–4 Platten, Netzteil, manchmal NIC; Zustand je Teil 20–95 %.
    /// 15 %: ein Teil fehlt (steht im Titel), 10 %: heimlicher Bonus. Null, wenn die Stufe nichts Passendes hergibt.
    /// </summary>
    private CompleteBuild? BuildCompleteServer(PartTier tier)
    {
        var entries = Catalog.All.Where(e => e.Tier == tier).ToList();
        List<CatalogEntry> Of<T>() where T : Part => entries.Where(e => e.Create(100) is T).ToList();
        int Condition() => Random.Range(Tuning.CompleteConditionMin, Tuning.CompleteConditionMax);
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var probe = new Server("probe");
            var parts = new List<Part>();
            bool Add(CatalogEntry e)
            {
                var p = e.Create(Condition());
                if (!probe.TryInstall(p).Ok) return false;
                parts.Add(p);
                return true;
            }
            if (!Add(Random.Pick(Of<Chassis>())) || !Add(Random.Pick(Of<Motherboard>())) || !Add(Random.Pick(Of<Cpu>()))) continue;
            var ram = Random.Pick(Of<Ram>());
            var ramCount = Random.Range(1, Math.Min(4, probe.Board!.RamSlots));
            for (var i = 0; i < ramCount; i++) Add(ram);
            if (probe.RamModules.Count == 0) continue;
            var drives = Random.Range(0, Math.Min(4, probe.Chassis!.DriveBays));
            for (var i = 0; i < drives; i++) Add(Random.Pick(Of<Drive>()));
            if (Random.Chance(Tuning.CompleteNicPercent)) Add(Random.Pick(Of<NetworkCard>()));
            // Netzteil: das günstigste, das reicht (der Vorbesitzer war auch sparsam)
            var psu = Of<PowerSupply>().OrderBy(e => e.BasePriceEuro).FirstOrDefault(e => ((PowerSupply)e.Create(100)).CapacityWatts >= probe.LoadWatts + 30);
            if (psu is null || !Add(psu)) continue;

            string? missing = null;
            if (Random.Chance(Tuning.CompleteMissingPercent))
            {
                var options = new List<(string Text, Func<Part, bool> Gone)> { ("Netzteil fehlt", p => p is PowerSupply), ("ohne RAM", p => p is Ram) };
                if (parts.Any(p => p is Drive)) options.Add(("ohne Platten", p => p is Drive));
                var (text, gone) = Random.Pick(options);
                missing = text;
                parts.RemoveAll(p => gone(p));
            }
            int? bonus = null;
            var unwiped = parts.Any(p => p is Drive) && Random.Chance(Tuning.CompleteUnwipedPercent);
            if (Random.Chance(Tuning.CompleteBonusPercent))
            {
                // Zusätzlicher Riegel oder Netzwerkkarte, sonst ein Gag-Fund auf den Platten.
                var check = new Server("bonus");
                foreach (var p in parts) check.TryInstall(p);
                Part? extra = parts.OfType<Ram>().FirstOrDefault() is { } r && check.RamModules.Count < check.Board!.RamSlots
                    ? Catalog.Find(r.Name)!.Create(Condition())
                    : !parts.Any(p => p is NetworkCard) ? Random.Pick(Of<NetworkCard>()).Create(Condition()) : null;
                if (extra is not null && check.TryInstall(extra).Ok)
                {
                    parts.Add(extra);
                    bonus = parts.Count - 1;
                }
                else unwiped = parts.Any(p => p is Drive);
            }
            return new CompleteBuild(parts, missing, bonus, unwiped);
        }
        return null;
    }

    /// <summary>„4 Kerne, 8 GB, 2 Platten, lief super“: was ein 1–3-Sterne-Verkäufer so schreibt.</summary>
    private static string RoughDescription(IReadOnlyList<Part> listed) =>
        $"{listed.OfType<Cpu>().Sum(c => c.Cores)} Kerne, {listed.OfType<Ram>().Sum(r => r.SizeGb)} GB, " +
        $"{listed.OfType<Drive>().Count()} Platte{(listed.OfType<Drive>().Count() == 1 ? "" : "n")}, lief super";

    /// <summary>Großer Karton ist da: ein ganzer, ausgesteckter Server neben dem Regal, ohne System für Kunden.</summary>
    private void DeliverCompleteServer(Parcel p)
    {
        var server = AddServer(NextServerName(), plug: false);
        server.Location = ServerLocation.Floor;
        server.RackSlot = null;
        server.Position = null; // Standardplatz des Clients
        server.PowerConnected = false;
        server.NetworkConnected = false;
        foreach (var part in p.Parts)
            if (!server.TryInstall(part).Ok) Inventory.Add(part); // sollte nicht passieren, aber nichts geht verloren
        server.PartsRevealed = p.Revealed;
        if (p.Unwiped) server.OldData = Random.Pick(MarketPool.OldDataFinds);
    }

    /// <summary>Beim ersten Einschalten meldet Kalle die alten Daten (Gag-Fund).</summary>
    private void OnPoweredOnWithOldData(Server server)
    {
        if (server.OldData is not { } find || !_sentTips.Add($"olddata:{server.Name}")) return;
        BuddySay($"Ey, auf {server.Name} sind noch Daten vom Vorbesitzer drauf: {find}. Ich hab nix gesehen. Mach `wipe` in der Konsole, bevor das wer anders sieht.");
    }

    /// <summary>Platten löschen (10 Spielminuten) oder einfach drüberinstallieren (schlechtes Gewissen inklusive).</summary>
    private void OnOldDataGone(Server server, bool wiped)
    {
        server.OldData = null;
        BuddySay(wiped
            ? "Sauber gelöscht. Datenschutz-Fleißsternchen für dich."
            : $"Einfach drüberinstalliert auf {server.Name}? Die Daten sind weg, das schlechte Gewissen bleibt. Nächstes Mal: wipe.");
    }

    /// <summary>Aufschrauben (Seitenteil ab oder Werkbank) deckt den Inhalt auf.</summary>
    private static void Reveal(Server server) => server.PartsRevealed = true;
}
