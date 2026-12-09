# Kunden & Aufträge: testing

**Updated:** 2026-12-08 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Gegenprobe am 2026-12-08: `ClickPathFactor` und `SlaMissesUntilCancel` kurz verstellt, die zugehörigen Tests sind rot geworden. Für Phase 5 ebenso `RenewalChanceClean`, `RenewalChanceAfterSlaMiss`, `InquiryExpiryDays`, `AverageCoreUsage`, `OverloadZeroAtPercent`, `ComplaintAfterGameHours`: jeweils rot. Die Tests vergleichen mit den Zahlen aus der Design-Notiz, nicht mit den Konstanten.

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
- [x] Überlast: Ist-Last = Kerne × 60 % ÷ Kerne; ab 90 % sinkt die Verfügbarkeit, bei 120 % ist sie 0. *(`sim.Tests/CustomerFlowTests.cs` › Overload_above_ninety_percent_cuts_availability)*
- [x] Tag 1 nur Lena; ab Tag 2 um 08:00 kommen 2 + Ruf/20 Anfragen, die nach 1 Spieltag ohne Ruf-Verlust verfallen; Lena verfällt nie. *(CustomerFlowTests › First_day_only_has_lena_then_inquiries_arrive_at_eight_every_morning, Unanswered_inquiries_expire_without_reputation_loss_and_lena_never_expires, More_reputation_brings_more_inquiries)*
- [x] Höchstens 6 offene Anfragen, die älteste fällt weg. *(CustomerFlowTests › Inbox_keeps_at_most_six_and_drops_the_oldest)*
- [x] Firmen-VPS und Dediziert erst ab Ruf 30. *(CustomerFlowTests › Products_unlock_with_reputation)*
- [x] Laufzeit 4–12 Wochen; Verlängerung ca. 70 % ohne, ca. 30 % mit SLA-Verstoß (200 Läufe, ±10 %); beendeter Auftrag gibt den Server frei. *(CustomerFlowTests › Generated_inquiries_have_a_duration_between_four_and_twelve_weeks, About_seventy_percent_renew_after_a_clean_term, After_an_sla_miss_only_about_thirty_percent_renew, Ended_contract_frees_the_server_and_pays_its_last_partial_week)*
- [x] Beschwerde genau einmal nach 2 Spielstunden Ausfall. *(CustomerFlowTests › Customers_complain_once_after_two_game_hours_offline)*
- [x] Dedizierter Server: nur auf leerem Server, 50 € + 8 € je Kern, blockiert weitere Kunden. *(CustomerFlowTests › Dedicated_server_needs_an_empty_server_and_costs_by_cores)*
- [x] Gleicher Seed, gleiche Anfragen; Speichern behält Zufall, Mails und Laufzeiten; Version-1-Stände laden. *(CustomerFlowTests › Same_seed_gives_the_same_inquiries, Save_keeps_random_state_mails_and_contract_terms, Version_one_saves_still_load)*
- [ ] Letzte Teilwoche eines beendeten Auftrags wird anteilig bezahlt. *(not proven: Ended_contract_… prüft nur, dass danach nichts mehr kommt)*
- [x] Großkunden-Cluster ab Ruf 60: 3 freie Server, Bereitstellen auf alle, ein Ausfall = Cluster aus, übersteht Speichern. *(`sim.Tests/PlayerTests.cs` › Clusters_are_offered_from_reputation_60, Cluster_needs_three_free_servers_to_accept, Cluster_is_down_when_one_server_is_down, Cluster_survives_save_and_load)*

## History
- 2026-12-08: criteria written.
- 2026-12-08: Kriterien für die M2-Regeln 9–14 ergänzt.
- 2026-12-09: Cluster-Kriterien belegt.
