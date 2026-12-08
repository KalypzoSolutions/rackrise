# Konsole: testing

**Updated:** 2026-12-08 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Gegenprobe am 2026-12-08: `ClickPathFactor` und `SlaMissesUntilCancel` kurz verstellt, die zugehörigen Tests sind rot geworden.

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
- [ ] Die übrigen 13 Pflicht-Befehle. *(not proven: noch nicht gebaut)*

## History
- 2026-12-08: criteria written.
