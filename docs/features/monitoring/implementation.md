# Monitoring: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Monitoring ist ein Teil von `Game` (partial `Game.Monitoring.cs`). Ein Server ist überwacht, sobald `node-exporter` installiert ist (`IsMonitored`); Daten gibt es nur, wenn der Dienst läuft (`HasMonitoringData`). Nach jedem Simulationsschritt prüft `CheckAlerts` alle überwachten Server und deren Kunden. Jeder Alarm hat einen Schlüssel (z. B. `down:kiste1`, `disk:kiste1:0`, `sla:Lena:1`); er löst einmal aus und erst wieder, wenn der Grund verschwunden und neu aufgetreten ist. Die Historie hält die letzten 50 Alarme.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Game.Monitoring.cs` | `Alert`, `IsMonitored`, `MonitoringStatus` (OK/DEGRADED/BOOTET/NO DATA/DOWN), `CheckAlerts`, Quittieren, Event `AlertRaised` |
| `sim/Game.cs` | ruft `CheckAlerts` nach jedem Schritt in `Update` |
| `game/scripts/Desktop/Apps.cs` (WatchdogApp, ServerListApp) | Wachhund: Raum, 24-Std.-Verlauf, Kachel pro Server, Alarmliste mit Quittieren, Wecker; Serverliste: Knopf „Wachhund-Exporter“ (Klick-Weg) |
| `game/scripts/Hud.cs` | HUD-Meldung bei jedem neuen Alarm |

## Data and config
- `Tuning.MonitoringPackage` (`node-exporter`), `SmartWarnPercent` (Platten-Alarm), `SlaAlertBufferPercent`, `MaxAlerts`
- **Persistence:** Spielstand Version 4: Alarme, aktive Alarm-Schlüssel (damit Laden keine doppelten Alarme auslöst), nächste Alarm-Nummer.

## Deviations from design
- Kritische Alarme (Ausfall, RAID, Platte, Sicherung) wecken aus dem [Schlaf](../sleep/design.md) und piepen; Lüfter und Netzteil-Fiepen sind per Code erzeugte Töne (`game/scripts/Sfx.cs`).
- Raum-Alarme (Temperatur > 40 °C, Verbrauch > 90 %) kommen nur, wenn mindestens ein Server überwacht wird.
- Die Kachel erscheint schon, wenn der Exporter installiert ist (zeigt dann „NO DATA“, wie im Edge case), nicht erst, wenn er läuft.

## History
- 2026-12-09: Phase 7 gebaut.
- 2026-12-09: Wachhund als Desktop-App mit Raum, Verlauf und Tönen; Raum-Alarme.
