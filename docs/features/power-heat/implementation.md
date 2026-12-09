# Strom & Wärme: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Strom und Wärme sind ein Teil von `Game` (partial `Game.Power.cs`). `TotalWatts` zählt laufende Server, Admin-PC, Kaffeemaschine beim Brühen, Ventilator und Klimagerät. Nach jeder Änderung prüft `CheckFuse` die Grenze; fliegt die Sicherung, gehen alle Server und der Admin-PC hart aus, und es gibt einen kritischen Alarm. `SimulatePower` rechnet pro Simulationsschritt Strom (Kilowattstunden für die Wochenabrechnung) und nähert die Raumtemperatur dem Zielwert an. Server werden nur noch über `Game.PowerOn(server)` eingeschaltet, damit Sicherung, Hitze und Ort geprüft werden.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.Power.cs` | Watt, Sicherung, Raumtemperatur, Kühlung, Folgen über 35/45/55 °C, Verlauf, CPU-Temperatur |
| `sim/Game.Wear.cs` | `WearFactorOf`: Hitze ×2 (dazu lose Schrauben und offenes Gehäuse) |
| `sim/Game.Customers.cs` | `CpuLoadPercent`: Drosseln ×1,5 |
| `sim/Game.Monitoring.cs` | Raum-Alarme (Temperatur, Verbrauch), kritischer Alarm „Sicherung“ |
| `game/scripts/GaragePanels.cs (FusePanel)` | Sicherungskasten neben dem Tor: Verbrauch, Hebel hoch, Tor/Ventilator/Klima |
| `game/scripts/Main.cs` | Klack-Ton, Licht aus bei Sicherung, Tor-Animation, Interaktion „sicherung“ und „tor“ |
| `game/scripts/Desktop/Apps.cs (WatchdogApp)` | Raum und 24-Std.-Verlauf als Linien |

## Data and config
- `Tuning.FuseLimitWatts`, `AdminPcWatts`, `CoffeeBrewWatts`, `FanWatts`, `AirConditionerWatts`, `OutsideCelsius`, `CelsiusPer100Watts`, `*CoolingCelsius`, `HotWearCelsius`, `ThrottleCelsius`, `ShutdownCelsius`, `HistoryHours`
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Außentemperatur ist fest 20 °C; Hitzewellen aus `wetter.gx` wirken noch nicht.
- Der Sicherungskasten ist ein Dialog statt eines beweglichen Hebels im 3D-Modell.

## History
- 2026-12-09: gebaut.
