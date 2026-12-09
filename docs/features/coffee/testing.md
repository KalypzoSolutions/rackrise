# Kaffee & Energie: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [x] Energie sinkt 1 Punkt pro 10 s, nachts doppelt. *(`sim.Tests/PlayerTests.cs` › Energy_drains_one_point_every_ten_seconds, Energy_drains_twice_as_fast_at_night_and_without_coffee_machine)*
- [x] Kaffee: 10 s, 0,50 €, +35 Energie. *(PlayerTests › Coffee_takes_ten_seconds_costs_50_cent_and_gives_35_energy)*
- [x] Mehr als 4 Tassen am Tag: zittrig. *(PlayerTests › More_than_four_cups_a_day_makes_you_jittery)*
- [x] Müde: alles 1,5× langsamer. *(PlayerTests › Tired_players_work_one_and_a_half_times_slower)*
- [x] Bei 0 Energie umkippen: Vierteltag weg, danach 60 Energie, Server laufen weiter. *(PlayerTests › Passing_out_skips_a_quarter_day_and_leaves_60_energy)*
- [x] Maschine geht kaputt, Reparatur oder neue. *(PlayerTests › Broken_coffee_machine_can_be_repaired_or_replaced)*
- [ ] Kaffee macht Spaß und nervt nicht. *(not proven: Playtest offen)*

## History
- 2026-12-09: criteria written.
