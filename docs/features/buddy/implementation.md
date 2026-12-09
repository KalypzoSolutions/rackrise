# Tutorial-Kumpel Kalle: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Kalle schreibt über eine Warteschlange mit 3 s Tipp-Verzögerung (`Game.Buddy.cs`). Tipps hängen an Auslösern (erster Start, erstes Teil, Server fertig, erstes ssh, erste Anfrage, Ausfall, Sicherung, müde, im Minus, Frontpanel vergessen, heiß …) und kommen pro Spielstand nur einmal. Befehle stehen getrennt in der Nachricht und lassen sich in Quassel anklicken (Zwischenablage). Stummschalten in den Einstellungen.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.Buddy.cs` | Chat, Tipps, Witze, `BuddyTrigger`, `ChatToBuddy`, Stummschalten |
| `game/scripts/Desktop/Apps.cs (ChatApp, SettingsApp)` | Messenger Quassel, Schalter „Kalle stumm“ |
| `game/scripts/Hud.cs` | Kalle-Nachrichten als Meldung in der Garage |

## Data and config
- `Tuning.BuddyDelaySeconds`, `BuddyJokeEveryDays`, `MaxChatMessages`
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Befehle aus dem Chat landen in der Zwischenablage, nicht direkt in der Konsole.

## History
- 2026-12-09: gebaut.
