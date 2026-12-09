# Mehrspieler (Koop): implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Gebaut ist bisher nur der erste Teil von Phase 29: die Prüfsumme der Welt. `Game.StateHash()` serialisiert denselben Datensatz wie der Spielstand (`ToSaveData`), rundet dabei alle Kommazahlen auf 6 Nachkommastellen und bildet daraus SHA-256 (die ersten 8 Bytes als Hex). Weil der Spielstand alles enthält, was den Verlauf beeinflusst, taugt er später auch als Abgleich-Paket (Technik 3).

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.Hash.cs` | `StateHash()`, Rundung über eigenen JSON-Konverter für `double` |

## Data and config
- `Game.StateHashDecimals` = 6 (Rundung der Kommazahlen in der Prüfsumme)
- **Persistence:** keine neuen Felder.

## Deviations from design
- Noch keine Befehls-Schicht, kein Zustand je Spieler, kein Netz (Phase 29 Rest bis Phase 34).

## History
- 2026-12-09: Prüfsumme gebaut.
