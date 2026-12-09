# Tutorial-Kumpel Kalle: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [x] Nachricht kommt nach Tipp-Verzögerung. *(`sim.Tests/BuddyFunWebTests.cs` › Kalle_greets_after_typing_delay)*
- [x] Tipps einmal pro Spielstand, mit Befehl. *(BuddyFunWebTests › Tips_come_once_per_save_and_carry_commands)*
- [x] Stumm heißt stumm. *(BuddyFunWebTests › Muted_kalle_stays_quiet)*
- [x] Im Minus zeigt Kalle auf `nebenher.gx`. *(BuddyFunWebTests › Kalle_points_to_side_jobs_when_broke)*
- [ ] Neue Spieler kommen mit Kalles Hilfe ohne Anleitung durch. *(not proven: Playtest mit Freunden offen)*

## History
- 2026-12-09: criteria written.
