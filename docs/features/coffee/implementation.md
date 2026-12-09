# Kaffee & Energie: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Energie, Kaffee und Müdigkeit stehen in `Game.Player.cs`. Der Client ruft jedes Frame `Game.Tick(realSeconds)`: das rechnet Welt (`Update`), Energie, Kaffee, Schlaf und Kalle. Tests der Welt nutzen weiter `Update`, dort zählt Energie nicht. Brühen ist ein Timer; erst danach gibt es Energie. Müde (unter 30) macht alle Handgriffe und Konsolen-Jobs 1,5× langsamer (`WorkFactor`).

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.Player.cs` | Energie, Kaffee, Kaputt und Reparieren, Zittern, Umkippen, `WorkFactor` |
| `game/scripts/GaragePanels.cs (CoffeePanel)` | Kaffeemaschine auf der Werkbank |
| `game/scripts/Hud.cs` | Energie-Balken, „müde“, „zittrig“ |
| `game/scripts/Main.cs` | Zustände `state_ok`/`state_kaputt`, Animation `brew`, Ego-Arme `drink`, Umkippen als Abblende |

## Data and config
- `Tuning.EnergyStart`, `EnergyDrainSecondsPerPoint`, `CoffeeBrewSeconds`, `CoffeeEnergy`, `CoffeeEuro`, `CupsBeforeJitter`, `TiredBelow`, `TiredFactor`, `PassOutDays`, `EnergyAfterPassOut`, `CoffeeMachineBreakChance`, `CoffeeRepair*`, `CoffeeMachineEuro`
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Zittern zeigt nur „zittrig“ im HUD; ein wackelndes Bild gibt es noch nicht.

## History
- 2026-12-09: gebaut.
