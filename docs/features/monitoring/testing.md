# Monitoring: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Gegenprobe am 2026-12-09: `SlaAlertBufferPercent` und `MaxAlerts` verstellt, jeweils wurde ein Test rot.

## Acceptance criteria
- [x] Ohne node-exporter keine Alarme. *(`sim.Tests/MonitoringTests.cs` › Without_node_exporter_there_are_no_alerts)*
- [x] Server nicht erreichbar: ein Alarm, erneut erst nach Wiederkehr. *(MonitoringTests › Down_server_raises_one_alert_until_it_is_back)*
- [x] Platte ≤ 60 %: einmal pro Platte. *(MonitoringTests › Disk_alert_fires_once_at_sixty_percent)*
- [x] RAID degraded und ausgefallene Platte melden sich. *(MonitoringTests › Degraded_raid_raises_an_alert)*
- [x] SLA in Gefahr unter SLA + 1 Prozentpunkt. *(MonitoringTests › Sla_alert_when_availability_drops_below_sla_plus_one_point)*
- [x] Kachel-Status OK / NO DATA / BOOTET / DOWN / DEGRADED. *(MonitoringTests › Tile_status_follows_the_server, Degraded_raid_raises_an_alert)*
- [x] Quittieren, Historie übersteht Speichern ohne doppelte Alarme. *(MonitoringTests › Alerts_can_be_acknowledged_and_survive_save)*
- [x] Historie hält 50 Alarme. *(MonitoringTests › Alert_history_keeps_the_last_fifty)*
- [ ] Temperatur > 40 °C und Verbrauch > 90 % der Sicherung. *(not proven: kommt mit Phase 8)*
- [ ] HUD-Meldung und Wachhund-Tab. *(not proven: nur Godot-Client; per Screenshot `--demo-wachhund --open=wachhund` angesehen)*

## History
- 2026-12-09: criteria written.
