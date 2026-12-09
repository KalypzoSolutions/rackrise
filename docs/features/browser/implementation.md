# Browser „Surfbrett“: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Der Browser (`BrowserApp`) hat Tabs mit eigenem Zurück/Vor, Adresszeile (Text ohne Punkt wird Suche bei Findefix), Lesezeichen aus dem Spielstand, globalen Verlauf (50) und Ladebalken. Seiten baut `WebPages` jedes Mal neu aus den Sim-Daten. Ändert sich darunter etwas (neuer Tag, Markt, Kauf), zeigt ein gelber Balken „Diese Seite ist veraltet“.

## Code map
| File / module | Role in this feature |
|---|---|
| `game/scripts/Desktop/BrowserApp.cs` | Tabs, Navigation, Lesezeichen, Verlauf, Tastenkürzel |
| `game/scripts/Desktop/WebPages.cs` | findefix, bitbasar (Filter, Inserat, Feilsch-Chat, Merkliste, Käufe, Verkaufen, Ausrüstung), blechbude (Warenkorb), sparschwein, nebenher, nerdpedia, Hersteller, wetter, Firmenseite, istesdns, 404 |
| `sim/Game.Web.cs` | Käufe mit Status, Merkliste, Lesezeichen, Firmenname, Wetter |
| `sim/Economy/Wallet.cs` | Kontoauszug (100 Umsätze) |

## Data and config
- Client: max. 8 Tabs, Verlauf 50, Ladezeit 0,3 s
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Ohne Netz zeigt der Browser nichts, weil der PC dann aus ist; ein eigener Router-Ausfall fehlt noch.

## History
- 2026-12-09: gebaut.
