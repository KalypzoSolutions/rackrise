# Server-Zusammenbau: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Teile sind Klassen mit Werten und Zustand; ein `Server` hält sie und prüft jede Einbau- und Ausbau-Regel selbst. Fehler kommen als `ActionResult` mit deutschem Grund zurück, damit die UI sie direkt zeigen kann. `Game.InstallPart`/`RemovePart` verschieben Teile zwischen Inventar und Server. Alles liegt in `sim/` ohne Godot (D-001); Zahlen stehen in `sim/Tuning.cs`.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Parts/Part.cs` | Teil-Typen (Chassis, Motherboard, Cpu, Ram, Drive, PowerSupply, NetworkCard), fiktive Sockel |
| `sim/Parts/Catalog.cs` | fiktive Startteile, `StarterKit()`; dazu der volle Katalog für den [Gebrauchtmarkt](../used-market/implementation.md) |
| `sim/Servers/Server.cs` | Einbauregeln, Ausbauregeln, Werte (Kerne, RAM, Speicher, Watt), Ein/Aus, RAID-Modus |
| `sim/Servers/ActionResult.cs` | Erfolg oder deutscher Fehlergrund |
| `sim/Game.cs` | `InstallPart`, `RemovePart` mit Inventar (`handsOn`), `StartServerOnWorkbench`, `WorkbenchServer`, Regalplätze |
| `sim/Servers/Assembly.cs` | Schritte je Teil (Seitenteil, Schrauben, I/O-Blende, Hebel, Paste, Kühler, Kabel), Board-Schrauben nach Formfaktor |
| `sim/Servers/Server.cs` | Schritt-Zustand je Teil, Reihenfolge-Regeln (`CanToggle`), Fehlerbilder beim Einschalten (Regel 10), Ort, Kabel, Uptime |
| `sim/Game.Garage.cs` | Werkzeug, Schraube fällt, Sichtprüfung, Tragen, Regal, Stromkabel, Netzwerkkabel, Steckdosenleiste, Router/Switch |
| `game/scripts/WorkbenchView.cs` | Nahansicht: Kamera auf `cam_closeup`, Teile auf leuchtende Slots ziehen, Schritt-Punkte am Teil, F = Sichtprüfung, R = lösen |
| `game/scripts/GaragePanels.cs` (RackPanel) | Regal von hinten: Einschieben, Strom/Netz stecken, Einschalten, Herausnehmen |
| `game/scripts/Player.cs`, `Main.cs` | Ego-Arme (`grab`, `insert`, `pull`, `hold_loop`), Tragen mit 60 % Tempo, Abstellen (G) |

## Data and config
- `Tuning.PartInstallSeconds`, `Tuning.PartRemoveSeconds` = Einbau-/Ausbauzeit (wird erst in `game/` genutzt)
- `GameInfo.StartingCashEuro` = Startbudget
- Startserver-Werte stecken in `Catalog`

## Deviations from design
- Alte Spielstände und `TryInstall` ohne `handsOn` bauen Teile fertig verschraubt ein; nur die Werkbank im Spiel nutzt den echten Zusammenbau.
- Kabel sind Schritte mit Leuchtpunkt, keine gezogenen 3D-Kabel.
- Netzteil zu schwach: `Server.PsuSufficient` erkennt es, der Absturz unter Last (Regel 4) fehlt noch.
- Zustand und Ausfall (Regel 7) und Bauvorlagen (Regel 8) fehlen noch.

## History
- 2026-12-08: Simulation implementiert (Phase 2).
- 2026-12-09: Phase 11 (Hände an der Hardware) und 3D-Nahansicht gebaut.
