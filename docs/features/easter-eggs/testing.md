# Eastereggs: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [x] Konsolen-Witze antworten. *(`sim.Tests/BuddyFunWebTests.cs` › Console_jokes, Rm_rf_deletes_nothing, Vim_traps_until_q, Fortune_and_uptime)*
- [x] Sonne blendet nach 2 Tagen. *(BuddyFunWebTests › Sun_blinds_after_two_days_inside)*
- [x] Altar nach 7 Tagen, weg nach Neustart. *(BuddyFunWebTests › Fortune_and_uptime)*
- [x] Ente gibt Tipps der Reihe nach. *(BuddyFunWebTests › Duck_gives_debug_tips_in_turn)*
- [ ] Die Witze zünden. *(not proven: Playtest offen)*

## History
- 2026-12-09: criteria written.
