# Monitoring: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Monitoring ist ein Teil von `Game` (partial `Game.Monitoring.cs`). Ein Server ist überwacht, sobald `node-exporter` installiert ist (`IsMonitored`); Daten gibt es nur, wenn der Dienst läuft (`HasMonitoringData`). Nach jedem Simulationsschritt prüft `CheckAlerts` alle überwachten Server und deren Kunden. Jeder Alarm hat einen Schlüssel (z. B. `down:kiste1`, `disk:kiste1:0`, `sla:Lena:1`); er löst einmal aus und erst wieder, wenn der Grund verschwunden und neu aufgetreten ist. Die Historie hält die letzten 50 Alarme.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.Monitoring.cs` | `Alert`, `IsMonitored`, `MonitoringStatus` (OK/DEGRADED/BOOTET/NO DATA/DOWN), `CheckAlerts`, Quittieren, Event `AlertRaised` |
| `sim/Game.cs` | ruft `CheckAlerts` nach jedem Schritt in `Update` |
| `game/scripts/AdminPcPanel.cs` | Tab „Wachhund“: Kachel pro Server, Alarmliste mit Quittieren; Server-Tab: Knopf „Wachhund-Exporter“ (Klick-Weg) |
| `game/scripts/Hud.cs` | HUD-Meldung bei jedem neuen Alarm |

## Data and config
- `Tuning.MonitoringPackage` (`node-exporter`), `SmartWarnPercent` (Platten-Alarm), `SlaAlertBufferPercent`, `MaxAlerts`
- **Persistence:** Spielstand Version 4: Alarme, aktive Alarm-Schlüssel (damit Laden keine doppelten Alarme auslöst), nächste Alarm-Nummer.

## Deviations from design
- Wachhund ist ein Tab am Admin-PC, bis der [Desktop](../admin-desktop/design.md) kommt.
- Temperatur- und Strom-Alarm, Raumtemperatur und Gesamtverbrauch mit 24-Stunden-Verlauf fehlen bis [Strom & Wärme](../power-heat/design.md); die Kachel zeigt den Gesamtverbrauch nur als Zahl.
- Kein Ton bei Alarmen.
- Die Kachel erscheint schon, wenn der Exporter installiert ist (zeigt dann „NO DATA“, wie im Edge case), nicht erst, wenn er läuft.

## History
- 2026-12-09: Phase 7 gebaut.
