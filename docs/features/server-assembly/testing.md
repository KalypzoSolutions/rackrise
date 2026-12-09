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
- [ ] Einbau dauert 1,5 s, Ausbau 1,0 s. *(not proven: Timer in `game/scripts/WorkbenchView.cs`)*
- [x] Teile von Hand starten lose; Sichtprüfung listet alles. *(`sim.Tests/HandsOnAssemblyTests.cs` › Hands_on_parts_start_loose_and_the_inspection_lists_everything)*
- [x] Schritte in echter Reihenfolge (Hebel, Paste, Kühler, I/O-Blende). *(HandsOnAssemblyTests › Steps_follow_the_real_order)*
- [x] Einsetzen nur ohne Seitenteil, Ausbauen erst nach dem Lösen. *(HandsOnAssemblyTests › Inserting_needs_the_side_panel_off_and_removing_needs_screws_out)*
- [x] Fehlerbilder beim Einschalten: Frontpanel, 24-Pin, 8-Pin. *(HandsOnAssemblyTests › Missing_24_pin_frontpanel_and_8_pin_show_at_power_on)*
- [x] CPU-Lüfterkabel fehlt: Notaus; Paste fehlt: heißer und langsamer; Platte ohne SATA fehlt im System. *(HandsOnAssemblyTests › Missing_cpu_fan_cable_causes_emergency_shutdown_after_five_minutes, Missing_thermal_paste_runs_hotter_and_slower, Disk_without_sata_cable_is_missing_from_the_system)*
- [x] Lose Schraube und offenes Gehäuse verschleißen schneller. *(HandsOnAssemblyTests › Loose_screws_double_wear_and_an_open_case_collects_dust)*
- [x] Tragen nur zu und aus; Regal, Strom, Netz; Steckdosenleiste und Router begrenzt. *(HandsOnAssemblyTests › Server_must_be_closed_to_carry_and_connected_to_start, Running_servers_cannot_be_picked_up_and_pulling_power_is_an_outage, Power_strip_and_router_have_limited_places)*
- [x] Board ohne Schrauben startet nach dem Tragen einmal neu. *(HandsOnAssemblyTests › Unscrewed_board_reboots_once_after_carrying)*
- [x] Werkzeug ändert Schraubzeit und Runterfallen. *(HandsOnAssemblyTests › Tools_change_screw_time_and_drops)*
- [x] Eine Werkbank, Zustand übersteht Speichern. *(HandsOnAssemblyTests › Only_one_server_fits_on_the_workbench, Hands_on_state_survives_save_and_load)*
- [ ] Ziehen auf Slots fühlt sich gut an; erster Server dauert 2–3 min. *(not proven: Playtest offen)*

## History
- 2026-12-08: criteria written.
- 2026-12-09: Kriterien für Regeln 9–13 ergänzt.
