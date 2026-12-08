# Server-Zusammenbau: testing

**Updated:** 2026-12-08 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Gegenprobe am 2026-12-08: `ClickPathFactor` und `SlaMissesUntilCancel` kurz verstellt, die zugehörigen Tests sind rot geworden.

## Acceptance criteria
- [x] Startteile ergeben 4 Kerne, 16 GB, 1000 GB, 160–200 W, Netzteil reicht. *(`sim.Tests/ServerAssemblyTests.cs` › Starter_kit_builds_the_documented_start_server)*
- [x] Einbauen nimmt das Teil aus dem Inventar, Ausbauen legt es zurück. *(ServerAssemblyTests › Installing_moves_part_out_of_inventory_and_removing_puts_it_back)*
- [x] Board braucht Gehäuse; zu großes Board, falscher Sockel, falsche RAM-Generation werden mit Grund abgelehnt. *(ServerAssemblyTests › Board_needs_a_chassis_first, Board_too_big_for_chassis_is_rejected, Cpu_with_wrong_socket_is_rejected_with_reason, Ram_generation_must_match_and_slots_are_limited)*
- [x] CPU-Sockel, RAM-Slots und Plattenschächte sind begrenzt. *(ServerAssemblyTests › Cpu_sockets_are_limited, Ram_generation_must_match_and_slots_are_limited, Drive_bays_are_limited)*
- [x] Unvollständiger Server startet nicht. *(ServerAssemblyTests › Incomplete_server_does_not_power_on)*
- [x] Zu schwaches Netzteil wird erkannt. *(ServerAssemblyTests › Too_weak_psu_is_detected)*
- [x] Im Betrieb kein Teiletausch, außer Platten in Hot-Swap-Gehäusen. *(ServerAssemblyTests › Parts_cannot_be_swapped_while_running_except_hot_swap_drives)*
- [x] Board erst ausbaubar, wenn leer. *(ServerAssemblyTests › Board_can_only_be_removed_when_empty)*
- [x] Plattenausbau ohne RAID löscht das System, mit RAID 1 nicht; RAID 1 halbiert den Platz. *(ServerAssemblyTests › Removing_a_drive_without_raid_wipes_the_system, Removing_one_drive_with_raid1_keeps_the_system)*
- [ ] Absturz unter Last bei zu schwachem Netzteil. *(not proven: noch nicht gebaut)*
- [ ] Einbau dauert 1,5 s, Ausbau 1,0 s. *(not proven: erst in game/)*

## History
- 2026-12-08: criteria written.
