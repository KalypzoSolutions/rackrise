# Kunden & Aufträge: implementation

**Updated:** 2026-12-08 · [Design](design.md) · [Testing](testing.md)

## Approach
`Game` hält Anfragen, Aufträge und Mails. `Update` läuft in Schritten bis zur nächsten Tagesgrenze bzw. bis 08:00 (dann `OnInquiryHour`: neue Anfragen), misst pro Auftrag aktive und erreichbare Sekunden, sammelt Stromkosten und prüft Fristen. Am Wochenende rechnet `BillWeek` ab und erzeugt ein `WeeklyStatement`. Alles liegt in `sim/` ohne Godot (D-001); Zahlen stehen in `sim/Tuning.cs`. Zufall läuft über `GameRandom` (SplitMix64), dessen Zustand im Spielstand liegt (Regel 14).

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Customers/Product.cs` | Produkte inkl. Firmen-VPS und Dediziert, `MinReputation`, `AvailableAt(ruf)` |
| `sim/Customers/Contract.cs` | Auftrag mit Laufzeit, Preis, SLA-Messung; `Inquiry` mit Laufzeit und Verfall; `Mail` |
| `sim/Customers/CustomerPool.cs` | Namen und Mail-Vorlagen je Produkt, Beschwerden, Dankesmails |
| `sim/Game.cs` | Annehmen, Bereitstellen (dediziert: Server allein), Fristen, Strom, Wochenabrechnung |
| `sim/Game.Customers.cs` | Anfragen-Generator, Postfach-Grenze, Verfall, Überlast, Laufzeit-Ende und Verlängerung, Beschwerden |
| `sim/GameRandom.cs` | Zufall mit speicherbarem Zustand |
| `game/scripts/Desktop/Apps.cs` (MailApp) | Briefkasten: Annehmen, Ablehnen, Aufträge (auch Cluster), Mails |
| `sim/Economy/Wallet.cs`, `Reputation.cs`, `WeeklyStatement.cs` | Kasse mit Dispo, Ruf, Abrechnung |
| `sim/Time/GameClock.cs` | Spieltag, Woche, Pause |

## Data and config
- `Tuning.RealSecondsPerDay` = Spieltag, `Tuning.DaysPerWeek`
- `Tuning.OverdraftLimitEuro` = Dispo-Grenze
- `Tuning.ProvisionDeadlineDays` = Bereitstellungsfrist
- `Tuning.StartReputation`, `ReputationPerGoodWeek`, `MaxReputationGainPerWeek`, `ReputationLossSlaMiss`, `ReputationLossMissedProvision`
- `Tuning.SlaMissCreditFactor`, `SlaMissesUntilCancel`
- `Tuning.ElectricityEuroPerKwh` = Strompreis
- `Tuning.InquiryHour`, `InquiriesBase`, `ReputationPerExtraInquiry`, `MaxOpenInquiries`, `InquiryExpiryDays`, `FirstGeneratedInquiryDay`
- `Tuning.ReputationSmallBusiness`, `ReputationBigCustomers`, `DedicatedBaseEuro`, `DedicatedEuroPerCore`
- `Tuning.MinContractWeeks`, `MaxContractWeeks`, `DefaultContractWeeks`, `RenewalChanceClean`, `RenewalChanceAfterSlaMiss`
- `Tuning.AverageCoreUsage`, `OverloadThresholdPercent`, `OverloadZeroAtPercent`, `ComplaintAfterGameHours`, `ThankYouChance`, `MaxMails`
- **Persistence:** Spielstand Version 2 (siehe [ARCHITECTURE](../../ARCHITECTURE.md)); Version-1-Stände werden umgewandelt: Laufzeit 8 Wochen ab Laden, neuer Zufall.

## Deviations from design
- Großkunden-Cluster (Ruf ≥ 60, Regel 10) fehlt noch: ein Auftrag kennt nur einen Server.
- Zufällige Anfragen kommen erst ab Tag 2; Tag 1 gehört Lena allein (sie verfällt nie).
- Dankesmail nach einer Störung kommt mit 30 % Wahrscheinlichkeit („manchmal“, Regel 13).
- Kündigung durch Plattenausbau (Edge case) fehlt noch: der Kunde bleibt aktiv, zählt aber als offline.

## History
- 2026-12-08: Simulation implementiert (Phase 2).
- 2026-12-08: M2-Regeln 9–14 gebaut (Phase 5) außer Firmen-Cluster; Spielstand Version 2.
