# Gebrauchtmarkt: testing

**Updated:** 2026-12-08 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Die Tests vergleichen mit den Zahlen aus der Design-Notiz. Gegenprobe am 2026-12-08: `HaggleLuckChance`, `SellFactor`, `DealerMarkup`, `ReputationTierMittel`, `MarketConditionMax`, `DeliveryDays`, `HaggleRiskPercent` und `MarketListingsPerDay` kurz verstellt, jeweils wurde mindestens ein Test rot.

## Acceptance criteria
- [x] Neues Spiel: 8 Inserate der Stufe Alt, Preis = Grundpreis × Zustand × 0,7–1,3. *(`sim.Tests/MarketTests.cs` › New_game_offers_eight_old_listings_with_condition_and_fair_prices)*
- [x] Zustand 30–95 %. *(MarketTests › Condition_covers_thirty_to_ninety_five_percent)*
- [x] Jeden Morgen um 08:00 komplett neue Inserate. *(MarketTests › Listings_are_replaced_every_morning_at_eight)*
- [x] Mittel ab Ruf 20, Neu ab Ruf 45. *(MarketTests › Newer_generations_unlock_with_reputation)*
- [x] Kauf kostet sofort, Lieferung am nächsten Morgen um 08:00 ins Lager; verkauftes Inserat ist weg. *(MarketTests › Bought_parts_cost_money_and_arrive_next_morning)*
- [x] Kauf nicht über die Dispo-Grenze. *(MarketTests › Buying_stops_at_the_overdraft_limit)*
- [x] Feilschen: ≥ 90 % angenommen; < 70 % beleidigt, Inserat weg; 70–90 % in ca. 50 % angenommen, sonst Gegenangebot in der Mitte; nur einmal pro Inserat. *(MarketTests › Offers_of_ninety_percent_are_always_accepted_at_the_offer, Offers_below_seventy_percent_insult_the_seller_and_the_listing_is_gone, Offers_between_seventy_and_ninety_win_half_the_time_else_meet_in_the_middle_once)*
- [x] Verkaufen bringt 50 % × Grundpreis × Zustand. *(MarketTests › Selling_pays_half_the_base_price_times_condition)*
- [x] Blechbude ab Ruf 30, Neuware 100 %, Preis × 1,4, sofort im Lager. *(MarketTests › Dealer_opens_at_reputation_thirty_and_sells_new_parts_at_plus_forty_percent)*
- [x] Jede Stufe hat mindestens 2 Gehäuse, 2 Boards, 2 CPUs, 2 RAM, 3 Platten, 2 Netzteile, 1 NIC, und daraus lässt sich ein lauffähiger Server bauen. *(MarketTests › Each_generation_has_the_full_set_and_builds_a_working_server)*
- [x] Inserate und Lieferungen überstehen Speichern und Laden, danach geht es gleich weiter. *(MarketTests › Market_and_deliveries_survive_saving)*
- [ ] Verkäufer beleidigt, Inserat ist am nächsten Tag weg während des Feilschens („Kevin“). *(not proven: nur der Text ist da, kein eigener Test)*

## History
- 2026-12-08: criteria written.
