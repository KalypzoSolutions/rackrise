# Server-Zusammenbau: implementation

**Updated:** 2026-12-08 · [Design](design.md) · [Testing](testing.md)

## Approach
Teile sind Klassen mit Werten und Zustand; ein `Server` hält sie und prüft jede Einbau- und Ausbau-Regel selbst. Fehler kommen als `ActionResult` mit deutschem Grund zurück, damit die UI sie direkt zeigen kann. `Game.InstallPart`/`RemovePart` verschieben Teile zwischen Inventar und Server. Alles liegt in `sim/` ohne Godot (D-001); Zahlen stehen in `sim/Tuning.cs`.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Parts/Part.cs` | Teil-Typen (Chassis, Motherboard, Cpu, Ram, Drive, PowerSupply, NetworkCard), fiktive Sockel |
| `sim/Parts/Catalog.cs` | fiktive Startteile, `StarterKit()`; dazu der volle Katalog für den [Gebrauchtmarkt](../used-market/implementation.md) |
| `sim/Servers/Server.cs` | Einbauregeln, Ausbauregeln, Werte (Kerne, RAM, Speicher, Watt), Ein/Aus, RAID-Modus |
| `sim/Servers/ActionResult.cs` | Erfolg oder deutscher Fehlergrund |
| `sim/Game.cs` | `InstallPart`, `RemovePart` mit Inventar |

## Data and config
- `Tuning.PartInstallSeconds`, `Tuning.PartRemoveSeconds` = Einbau-/Ausbauzeit (wird erst in `game/` genutzt)
- `GameInfo.StartingCashEuro` = Startbudget
- Startserver-Werte stecken in `Catalog`

## Deviations from design
- Einbau-/Ausbauzeiten sind noch nicht im Spiel, nur als Konstanten.
- Netzteil zu schwach: `Server.PsuSufficient` erkennt es, der Absturz unter Last (Regel 4) fehlt noch.
- Zustand und Ausfall (Regel 7) und Bauvorlagen (Regel 8) fehlen noch.

## History
- 2026-12-08: Simulation implementiert (Phase 2).
