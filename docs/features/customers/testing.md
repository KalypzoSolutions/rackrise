# Kunden & Aufträge: testing

**Updated:** 2026-12-08 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Gegenprobe am 2026-12-08: `ClickPathFactor` und `SlaMissesUntilCancel` kurz verstellt, die zugehörigen Tests sind rot geworden.

## Acceptance criteria
- [x] Neues Spiel: 800 €, Ruf 10, genau eine Anfrage (Mini-VPS). *(`sim.Tests/CustomerTests.cs` › New_game_has_one_fixed_inquiry_and_the_starting_cash)*
- [x] Bereitstellen braucht laufenden Server mit System und die Dienste des Produkts. *(CustomerTests › Provisioning_needs_a_running_server_with_a_system, Provisioning_requires_the_products_services)*
- [x] RAM ist nicht überbuchbar, Kerne schon. *(CustomerTests › Ram_cannot_be_overbooked_but_cores_can)*
- [x] Frist verpasst nach 1 Spieltag: Kündigung, Ruf −3. *(CustomerTests › Missing_the_provisioning_deadline_cancels_and_costs_reputation)*
- [x] Wochenabrechnung: Einnahme anteilig, Strom nach Watt × Stunden × Preis, Ruf +1, Kasse = Start + Netto. *(CustomerTests › Weekly_billing_pays_pro_rata_charges_electricity_and_raises_reputation)*
- [x] SLA verfehlt: 50 % Gutschrift, Ruf −5; zweimal in Folge: Kündigung. *(CustomerTests › Sla_miss_gives_credit_and_two_in_a_row_cancel)*
- [x] Dispo: Kauf bis −300 €, nicht darüber; Strom darf darunter. *(`sim.Tests/ClockAndMoneyTests.cs` › Purchases_may_use_the_overdraft_but_not_go_past_it, Forced_charges_can_go_past_the_overdraft)*
- [x] Spieltag 240 s, Woche 7 Tage, Pause hält die Zeit an. *(ClockAndMoneyTests › A_day_lasts_the_tuned_real_seconds, Week_ends_after_seven_days, Paused_clock_does_not_move)*
- [ ] Ruf-Obergrenze +5 pro Woche bei vielen Kunden. *(not proven: kein Test mit mehr als einem Kunden in der Abrechnung)*
- [ ] Überlast ab 90 % CPU senkt Verfügbarkeit. *(not proven: noch nicht gebaut)*

## History
- 2026-12-08: criteria written.
