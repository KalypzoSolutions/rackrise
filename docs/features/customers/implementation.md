# Kunden & Aufträge: implementation

**Updated:** 2026-12-08 · [Design](design.md) · [Testing](testing.md)

## Approach
`Game` hält Anfragen und Aufträge. `Update` läuft in Schritten bis zur nächsten Tagesgrenze, misst pro Auftrag aktive und erreichbare Sekunden, sammelt Stromkosten und prüft Fristen. Am Wochenende rechnet `BillWeek` ab und erzeugt ein `WeeklyStatement`. Alles liegt in `sim/` ohne Godot (D-001); Zahlen stehen in `sim/Tuning.cs`.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Customers/Product.cs` | Produkte Mini-VPS, Webhosting, Game-Server (Preise nach D-009) |
| `sim/Customers/Contract.cs` | Auftrag, Status, SLA-Messung; `Inquiry` |
| `sim/Game.cs` | Annehmen, Bereitstellen, Fristen, Strom, Wochenabrechnung |
| `sim/Economy/Wallet.cs`, `Reputation.cs`, `WeeklyStatement.cs` | Kasse mit Dispo, Ruf, Abrechnung |
| `sim/Time/GameClock.cs` | Spieltag, Woche, Pause |

## Data and config
- `Tuning.RealSecondsPerDay` = Spieltag, `Tuning.DaysPerWeek`
- `Tuning.OverdraftLimitEuro` = Dispo-Grenze
- `Tuning.ProvisionDeadlineDays` = Bereitstellungsfrist
- `Tuning.StartReputation`, `ReputationPerGoodWeek`, `MaxReputationGainPerWeek`, `ReputationLossSlaMiss`, `ReputationLossMissedProvision`
- `Tuning.SlaMissCreditFactor`, `SlaMissesUntilCancel`
- `Tuning.ElectricityEuroPerKwh` = Strompreis
- **Persistence:** noch keine (Speichern kommt in Phase 3)

## Deviations from design
- Der feste erste Kunde aus `Game.NewGame()` ist „Lena (Informatikstudentin)“ mit Mini-VPS; Anfragen erscheinen noch nicht zufällig und haben noch keine Annahmefrist.
- Ruf schaltet noch keine Kundengruppen frei (Regel 7, zweiter Teil).
- Überlast ab 90 % CPU (Regel 8) senkt die Verfügbarkeit noch nicht.
- Laufzeit-Ende und Verlängerung fehlen noch.
- Kündigung durch Plattenausbau (Edge case) fehlt noch: der Kunde bleibt aktiv, zählt aber als offline.

## History
- 2026-12-08: Simulation implementiert (Phase 2).
