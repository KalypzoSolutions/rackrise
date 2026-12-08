# Konsole: testing

**Updated:** 2026-12-08 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Gegenprobe am 2026-12-08: `ClickPathFactor`, `SlaMissesUntilCancel` und `RebootSeconds` kurz verstellt, die zugehörigen Tests sind rot geworden. Die SMART-Schwellen-Tests setzen den Zustand auf die Konstante selbst und prüfen daher nur das Verhalten an der Schwelle, nicht ihren Wert.

## Acceptance criteria
- [x] Unbekannter Befehl: `command not found` plus Tipp. *(`sim.Tests/TerminalTests.cs` › Unknown_command_gives_a_tip)*
- [x] `help` listet die gebauten Befehle; `sudo` wird ignoriert. *(TerminalTests › Help_lists_the_commands, Sudo_is_silently_accepted)*
- [x] `ssh` meldet unbekannte und ausgeschaltete Server; `ssh`/`exit` wechseln den Prompt. *(TerminalTests › Ssh_reports_unknown_and_powered_off_servers, Ssh_and_exit_change_the_prompt)*
- [x] Server-Befehle brauchen eine Sitzung. *(TerminalTests › Server_commands_need_a_session)*
- [x] `install-os` dauert 20 s; währenddessen meldet `apt` den dpkg-Lock. *(TerminalTests › Install_os_takes_the_tuned_time_and_locks_apt_meanwhile)*
- [x] `apt` braucht ein System und kennt nur die Paketliste. *(TerminalTests › Apt_needs_a_system_and_known_packages)*
- [x] `systemctl status/stop/start` wirkt; Dienste starten nach Neustart wieder. *(TerminalTests › Installed_service_can_be_stopped_and_started, Services_come_back_after_a_reboot)*
- [x] Server geht aus: Sitzung bricht mit `Connection … closed` ab. *(TerminalTests › Session_closes_when_the_server_goes_down)*
- [x] Klick-Weg schreibt den Befehl mit `[Klick]` ins Log und dauert doppelt so lang. *(TerminalTests › Click_path_types_the_command_visibly_and_takes_longer)*
- [x] `top` zeigt Kerne, Auslastung und Kunden. *(TerminalTests › Top_shows_resources_and_customers)*
- [x] Pausiert läuft keine Installation weiter. *(`sim.Tests/CustomerTests.cs` › Nothing_moves_while_paused)*
- [x] `help` listet alle 20 Pflicht-Befehle; `man <befehl>` erklärt einen. *(`sim.Tests/TerminalSystemTests.cs` › Help_lists_all_twenty_required_commands)*
- [x] `ls`, `cd`, `cat` auf Admin-PC und Server; Prompt zeigt den Ordner; Fehler für fehlende Pfade, Ordner und Dateien. *(TerminalSystemTests › Admin_pc_has_a_home_with_files, Cd_navigates_and_the_prompt_shows_the_folder, Cat_reads_files_and_rejects_folders)*
- [x] Installierte Dienste bekommen Konfig- und Log-Datei; Rettungssystem hat nur `LIESMICH.txt`. *(TerminalSystemTests › Installed_services_get_config_and_log_files, Rescue_system_only_has_a_readme)*
- [x] `df -h` und `free -h` zeigen den Verbrauch der Kunden; `lsblk` zeigt Platten und RAID. *(TerminalSystemTests › Df_and_free_show_what_customers_use, Lsblk_lists_drives_and_the_raid)*
- [x] `smartctl` zeigt Zustand, warnt an der Warn-Schwelle und meldet FAILED! an der Fail-Schwelle. *(TerminalSystemTests › Smartctl_shows_health_and_warns_on_worn_drives, New_parts_report_full_health)*
- [x] `ip a` und `ping` (Server an/aus, Internet, unbekannt). *(TerminalSystemTests › Ip_shows_addresses_on_admin_pc_and_servers, Ping_reaches_running_servers_and_the_internet_but_not_dead_ones)*
- [x] `journalctl` mit und ohne `-u`. *(TerminalSystemTests › Journalctl_shows_service_state)*
- [x] `reboot`: Server 15 s weg, Dienste kommen zurück, zählt als Ausfall, geht auch per Klick. *(TerminalSystemTests › Reboot_takes_the_server_down_for_the_tuned_time, Reboot_counts_as_downtime_for_customers, Reboot_works_via_click_too)*
- [x] `shutdown` schaltet aus und beendet die Sitzung. *(TerminalSystemTests › Shutdown_powers_off_and_closes_the_session)*

## History
- 2026-12-08: criteria written.
