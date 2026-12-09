# Verschleiß & Wartung: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Verschleiß ist ein Teil von `Game` (partial `Game.Wear.cs`). `Game.Simulate` ruft pro Schritt und eingeschaltetem Server `SimulateWear`: Jedes heile Teil verliert `WearPerDay × WearFactor × Spieltage`, kaputter RAM würfelt Neustarts. `Game.Update` teilt die Zeit an Tagesgrenzen; nach jedem Tageswechsel würfelt `RollFailures` einmal pro Teil (Zufall über `Game.Random`, Seed im Spielstand). `BreakPart` setzt das Teil auf kaputt und löst die Folge aus Regel 4 aus.

Der Zustand ist jetzt eine Kommazahl (`Part.Condition`), damit langsame Raten nicht wegrunden. `ConditionPercent` rundet für die Anzeige auf: Eine neue Platte zeigt 100 %, bis sie unter 99 fällt.

RAID 1 merkt sich pro Server die noch nicht gespiegelten Platten (`Server._unsynced`). Eine neue Platte in einem RAID-Server ist erst nach dem Rebuild (`JobKind.RaidRebuild`, 60 s) Teil des Spiegels. `IsDegraded` = weniger als zwei heile, gespiegelte Platten.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Parts/Part.cs` | `Condition` (double), `IsBroken`, `Break()`; `Drive.Ssd` |
| `sim/Game.Wear.cs` | Raten, Ausfallchance, `SimulateWear`, `RollFailures`, `BreakPart`, `StartRebuild`, Druckluftspray, Entstauben, Entsorgen |
| `sim/Servers/Server.cs` | ungespiegelte Platten, `IsDegraded`, `HasBrokenPart`, `PowerOn` verweigert mit kaputten Pflichtteilen, `Crash`, `HardOff` |
| `sim/Game.cs` | Tagesgrenze → `RollFailures`; Rebuild-Job fertig → `CompleteRebuild` |
| `sim/Console/Terminal.System.cs` | `mdadm --detail/--add`, `lsblk` mit `[FAILED]`, `[degraded]`, `[rebuilding]`; `smartctl` und `journalctl` für kaputte Teile |
| `sim/Console/Terminal.cs` | `install-os` verweigert mit kaputter Platte |
| `game/scripts/WorkbenchView.cs` | „KAPUTT“ an Teilen, Knopf „Entstauben“ |
| `game/scripts/Desktop/Apps.cs` (ServerListApp), `Desktop/WebPages.cs` | Serverliste: Kaputt-Hinweis, „RAID reparieren“ (Klick-Weg); bitbasar.gx/verkaufen: Schrotti (Wertstoffhof) |
| `game/scripts/Main.cs` | rote Fehler-LED blinkt bei kaputten Teilen oder RAID degraded; `--demo-wachhund` |

## Data and config
- `Tuning.WearHddPerDay`, `WearSsdPerDay`, `WearPsuPerDay`, `WearOtherPerDay`
- `Tuning.FailureBelowPercent`, `FailureChanceBelow25`, `FailureCriticalPercent`, `FailureChanceBelow10`
- `Tuning.RaidRebuildSeconds`, `BrokenRamRebootChancePerHour`, `DustBonus`, `DustMaxPercent`, `DustSprayEuro`, `DisposalEuro`
- **Persistence:** Spielstand Version 4: `Condition` als Kommazahl, `Broken` je Teil, `UnsyncedDrives` je Server, `DustSprays`.

## Deviations from design
- Hitze-Faktor (Regel 2) ist ein Haken (`WearFactor` = 1), bis [Strom & Wärme](../power-heat/design.md) gebaut ist.
- Keine Töne (laute Lüfter, fiepende Netzteile) aus Regel 5; `smartctl` warnt mit „WARNUNG“ statt „PRE-FAIL“.
- Entstauben wirkt auf CPU (deren Lüfter) und Netzteil; andere Lüfter gibt es als Teil noch nicht.
- Achievement „Friedhof der Kuscheltiere“ fehlt.

## History
- 2026-12-09: Phase 7 gebaut.
