# Eastereggs: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Konsolen-Witze stehen in `Terminal.Fun.cs` und werden vor allem anderen geprüft (auch mit `sudo`). Garagen-Witze hängen an `Game.Fun.cs`: Sonne blendet nach 2 Tagen ohne Tor, Uptime-Altar nach 7 Tagen ohne Neustart, Quietscheente mit Debug-Tipps. Das Systemlog streut einen DNS-Witz ein.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Console/Terminal.Fun.cs` | sandwich, `rm -rf /`, coffee (418), vim-Falle, emacs, fortune, ping sonne, sl, whoami, uptime |
| `sim/Game.Fun.cs` | Sonne, Altar, Ente |
| `game/scripts/Main.cs` | Blend-Effekt und `shield_eyes`, Altar-Modell an `anchor_altar`, Ente mit `squeak` |
| `game/scripts/Desktop/WebPages.cs` | `istesdns.gx`, 404-Seite, Papierkorb-Gag |

## Data and config
- `Tuning.SunBlindAfterDays`, `AltarAfterDays`
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Keine.

## History
- 2026-12-09: gebaut.
