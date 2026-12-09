# Nebenjobs: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Sechs Jobs mit kleiner Szene und Antworten (`Game.SideJobs.cs`). Jeden Morgen werden drei angeboten; einer pro Tag lässt sich machen, dann springt die Zeit um einen Vierteltag. Die Wirkung hängt am Job (Flyer: +2 Anfragen morgen, Oma: Kuchen +30 Energie, Nachbar: +1 Ruf, Neffe: zusätzliches Inserat im Bitbasar, lustige Antwort: Chance auf Trinkgeld).

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.SideJobs.cs` | Jobs, Angebot, `DoSideJob`, Wirkungen |
| `game/scripts/Desktop/WebPages.cs` | Jobbörse `nebenher.gx` mit Job-Seite und Antwort-Knöpfen |
| `game/scripts/Main.cs` | Flyer-Stapel neben dem Tor (`state_voll`/`state_wenig`) |

## Data and config
- `Tuning.SideJobsPerDay`, `SideJobDays`, `FlyerExtraInquiries`, `FunnyAnswerBonusChance`, `FunnyAnswerBonusEuro`, `PrinterFailChance`, `PrinterFailEuro`, `CakeEnergy`
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Die Szene ist Text auf der Webseite, keine eigene Zwischensequenz.

## History
- 2026-12-09: gebaut.
