# Schlafen: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
`LieDown(plan)` setzt eine Weckzeit. Während des Schlafs spult `Tick` die Welt in Viertelstunden-Schritten vor (0,5 s Echtzeit pro Spielstunde) und füllt Energie je nach Bett. Ein kritischer Alarm weckt, wenn `WakeOnCriticalAlert` an ist. Beim Aufwachen gibt es einen `SleepReport` mit Geld, Mails, Alarmen und einem Traum-Text.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.Player.cs` | `CanLieDown`, `LieDown`, `TickSleep`, `WakeUp`, `SleepReport`, `Dreams`, Betten |
| `sim/Game.Garage.cs` | Feldbett (Bitbasar) und Sofa (Blechbude) als Ausrüstung |
| `game/scripts/GaragePanels.cs (SleepPanel, SleepOverlay)` | Schlafplatz-Dialog, dunkler Zeitraffer mit Uhr, Bericht |
| `game/scripts/Main.cs` | Isomatte als Greybox an der linken Wand |

## Data and config
- `Tuning.SleepAllowedBelow`, `NightStartHour`, `NightEndHour`, `NightDrainFactor`, `WakeUpHour`, `NapHours`, `SleepRealSecondsPerGameHour`, `EnergyPerHour*`, `CotEuro`, `SofaEuro`
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Schlafplatz ist eine Greybox-Isomatte; ein Modell gibt es noch nicht.

## History
- 2026-12-09: gebaut.
