# Mehrspieler (Koop): testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Gegenprobe am 2026-12-09: Zufallszustand testweise nicht gespeichert, der Lade-Test wurde rot.

## Acceptance criteria
- [x] Gleicher Startwert und gleiche Aktionen ergeben nach jeder Spielstunde dieselbe Prüfsumme (3 Spieltage Bot-Durchlauf). *(`sim.Tests/DeterminismTests.cs` › Same_seed_and_actions_give_the_same_hash_every_hour)*
- [x] Ein geladener Stand hat dieselbe Prüfsumme und läuft 2 Spieltage lang exakt wie das Original weiter (Grundlage für den Abgleich, Technik 3). *(DeterminismTests › A_loaded_save_continues_exactly_like_the_original)*
- [x] Prüfsumme ignoriert Abweichungen in der letzten Stelle, sieht aber echte Änderungen. *(DeterminismTests › Hash_ignores_noise_in_the_last_digits_but_sees_real_changes, Different_seeds_give_different_worlds)*
- [ ] Gleiche Prüfsumme auf Windows, Linux und macOS. *(not proven: braucht Phase 35)*
- [ ] Alle übrigen Regeln. *(not proven: noch nicht gebaut)*

## History
- 2026-12-09: criteria written.
