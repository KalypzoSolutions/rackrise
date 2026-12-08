# Verschleiß & Wartung: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Die Tests vergleichen mit den Zahlen aus der Design-Notiz. Gegenprobe am 2026-12-09: alle Verschleiß-Konstanten in `Tuning.cs` (Raten, Ausfall-Schwellen und -Chancen, Rebuild-Zeit, RAM-Neustart-Chance, Entstauben, Spray- und Entsorgungspreis) einzeln verstellt, jeweils wurde mindestens ein Test rot.

## Acceptance criteria
- [x] Laufende Teile altern pro Spieltag: HDD 0,8, Netzteil 0,2, CPU/RAM 0,05, Gehäuse 0. *(`sim.Tests/WearTests.cs` › Running_parts_age_at_their_daily_rate)*
- [x] SSD 0,4. *(WearTests › Ssd_ages_at_half_the_hdd_rate)*
- [x] Ausgeschaltet altert nichts. *(WearTests › Switched_off_servers_do_not_age)*
- [x] Ausfallchance ≤ 25 %: 10, ≤ 10 %: 40, 0 %: 100, darüber 0. *(WearTests › Failure_chance_follows_condition_bands, Healthy_parts_never_fail)*
- [x] Einmal pro Spieltag gewürfelt, mit Seed. *(WearTests › Part_at_zero_breaks_on_the_next_day_and_single_disk_loses_the_system, Low_condition_fails_eventually_with_the_seeded_dice)*
- [x] Platte im Einzelbetrieb: System weg, `install-os` erst nach Tausch. *(WearTests › Part_at_zero_breaks_on_the_next_day_and_single_disk_loses_the_system)*
- [x] RAID 1: läuft degraded weiter, `lsblk`, `mdadm`, `journalctl`, `smartctl` zeigen es; nach Tausch Rebuild per `mdadm --add`, fertig nach 60 s. *(WearTests › Raid1_survives_one_disk_and_rebuilds_with_mdadm)*
- [x] Zweite Platte fällt vor dem Rebuild aus, oder die Quellplatte währenddessen: System weg. *(WearTests › Second_disk_failing_before_rebuild_loses_the_system, Source_disk_failing_during_rebuild_loses_the_system)*
- [x] Netzteil kaputt: Server aus, startet nicht. CPU kaputt: startet nicht. *(WearTests › Broken_psu_switches_off_and_blocks_power_on, Broken_cpu_blocks_power_on)*
- [x] RAM kaputt: zufällige Neustarts. *(WearTests › Broken_ram_causes_random_reboots; prüft nur „1 bis 12 pro Tag“, nicht genau 20 % pro Stunde)*
- [x] Entstauben: Spray 5 €, Server aus, CPU und Netzteil +20 bis höchstens 90. *(WearTests › Dusting_needs_spray_and_a_switched_off_server)*
- [x] Kaputtes nicht verkaufbar, Entsorgen 2 €. *(WearTests › Broken_parts_cannot_be_sold_but_disposed_for_two_euro)*
- [x] Zustand, kaputte Teile, ungespiegelte Platten und Spray überstehen Speichern. *(WearTests › Wear_state_survives_save_and_load)*
- [ ] Hitze verdoppelt die Rate. *(not proven: kommt mit Phase 8)*
- [ ] Netzteil stirbt beim Booten: Boot bricht ab. *(not proven: Code schaltet hart aus, kein eigener Test)*
- [ ] Rote LED im Regal blinkt. *(not proven: nur im Godot-Client, Screenshot zeigt sie aus der Entfernung nicht)*

## History
- 2026-12-09: criteria written.
