# Nebenjobs: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [x] 3 Angebote, einer pro Tag, Zeit springt. *(`sim.Tests/PlayerTests.cs` › Three_jobs_a_day_one_can_be_done_and_time_jumps)*
- [x] Geht auch im Dispo. *(PlayerTests › Side_jobs_work_in_overdraft)*
- [x] Flyer +2 Anfragen. *(PlayerTests › Flyers_bring_two_extra_inquiries_tomorrow)*
- [x] Oma, Nachbar, Neffe wirken. *(PlayerTests › Oma_gives_cake_and_neighbour_gives_reputation, Nephew_adds_a_market_listing)*
- [ ] Texte sind witzig. *(not proven: Playtest offen)*

## History
- 2026-12-09: criteria written.
