# Gebrauchtmarkt: implementation

**Updated:** 2026-12-08 · [Design](design.md) · [Testing](testing.md)

## Approach
Der Markt ist ein Teil von `Game` (partial `Game.Market.cs`). Jeden Morgen um 08:00 ruft `Game.OnMorning` erst `DeliverParts` (Pakete von gestern ins Lager), dann `RefreshMarket` (8 neue Inserate), dann den Anfragen-Generator der Kunden. Ein neues Spiel startet schon mit Inseraten. Zufall über `Game.Random` (Seed im Spielstand). `MarketVersion` zählt bei jeder Änderung hoch; die Oberfläche zeichnet den Bitbasar nur dann neu, damit Gebotsfelder beim Tippen nicht geleert werden.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Parts/Catalog.cs` | 42 Teile in drei Generationen (`PartTier` Alt/Mittel/Neu), `AvailableAt(ruf)`, `Find(name)`, `KindOf`, `Describe` |
| `sim/Market/Listing.cs` | `Listing`, `Delivery`, `HaggleResult`, Verkäufernamen und Inseratstexte (`MarketPool`) |
| `sim/Game.Market.cs` | Inserate, Kaufen, Feilschen, Lieferung, Verkaufen, Händler Blechbude |
| `sim/Save/SaveData.cs`, `sim/Game.Save.cs` | Spielstand Version 3: Inserate, Lieferungen, nächste Inserat-Nummer |
| `game/scripts/Desktop/WebPages.cs` | bitbasar.gx im Browser Surfbrett: Filter, Inseratseite, Feilschen als Chat, Merkliste, Meine Käufe, Verkaufen |
| `game/scripts/Models.cs` | Teile ohne eigenes Modell zeigen auf der Werkbank das Modell ihrer Art |

## Data and config
- `Tuning.MarketListingsPerDay`, `MarketConditionMin/Max`, `MarketPriceFactorMin/Max`
- `Tuning.HaggleSurePercent`, `HaggleRiskPercent`, `HaggleLuckChance`
- `Tuning.DeliveryDays`, `SellFactor`, `ReputationDealer`, `DealerMarkup`, `ReputationTierMittel`, `ReputationTierNeu`
- Grundpreise und Werte der Teile stehen in `Catalog.All`.
- **Persistence:** Spielstand Version 3; ältere Stände bekommen beim Laden frische Inserate.

## Deviations from design
- Express-Versand und Betrugs-Inserate (Open questions) gibt es nicht.
- Kein eigenes Lager-Regal mit Platzgrenze: gekaufte Teile landen im Inventar der Werkbank; der Edge case „Lager voll“ entfällt vorerst.
- ~~Platten unterscheiden noch nicht HDD und SSD~~: seit Phase 7 haben Platten das Flag `Ssd` (Flitzplatte, Blitzplatte).

## History
- 2026-12-08: Phase 6 gebaut.
