# Schlafen: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [x] Hinlegen erst unter 80 Energie. *(`sim.Tests/PlayerTests.cs` › Lying_down_needs_energy_below_80)*
- [x] Bis morgen: Welt läuft im Zeitraffer, Aufwachen 07:00, Energie nach Bett. *(PlayerTests › Sleeping_until_morning_runs_the_world_in_time_lapse_and_restores_energy)*
- [x] Nickerchen 2 Std. *(PlayerTests › Nap_lasts_two_game_hours)*
- [x] Kritischer Alarm weckt. *(PlayerTests › Critical_alarm_wakes_the_player)*
- [x] Bessere Betten, mehr Energie. *(PlayerTests › Better_beds_give_more_energy)*
- [x] Schlaf übersteht Speichern. *(`sim.Tests/BuddyFunWebTests.cs` › Sleep_state_survives_save)*
- [ ] Zeitraffer ist spannend, nicht langweilig. *(not proven: Playtest offen)*

## History
- 2026-12-09: criteria written.
