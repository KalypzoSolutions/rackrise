# Strom & Wärme: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [x] Gesamtverbrauch zählt Server, Admin-PC und Extras. *(`sim.Tests/PowerHeatTests.cs` › Total_watts_count_servers_admin_pc_and_extras)*
- [x] Über 3000 W fliegt die Sicherung, alles ist aus, einzeln wieder einschalten. *(PowerHeatTests › Fuse_trips_over_3000_watts_and_switches_everything_off)*
- [x] Die Kaffeemaschine kann der letzte Tropfen sein, der Kaffee wird trotzdem fertig. *(PowerHeatTests › Coffee_can_be_the_last_drop)*
- [x] Raumtemperatur nähert sich dem Ziel, Tor/Ventilator/Klima kühlen. *(PowerHeatTests › Room_temperature_approaches_target_by_half_per_game_hour, Door_fan_and_air_conditioner_cool)*
- [x] 35 °C Verschleiß ×2, 45 °C Drosseln, 55 °C Notaus. *(PowerHeatTests › Heat_doubles_wear_above_35_degrees, Cpus_throttle_above_45_degrees, Servers_switch_off_above_55_degrees_and_refuse_to_start)*
- [x] Strom in der Abrechnung enthält den Admin-PC. *(PowerHeatTests › Electricity_includes_coffee_and_admin_pc)*
- [x] Temperatur-Alarm im Wachhund, Verlauf 24 Std. *(PowerHeatTests › Monitoring_alerts_on_heat_and_power, History_keeps_one_point_per_game_hour_for_24_hours)*
- [ ] Sicherungskasten, Klack und Licht aus fühlen sich gut an. *(not proven: nur Godot-Client, Playtest offen)*

## History
- 2026-12-09: criteria written.
