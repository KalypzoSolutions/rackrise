# Konsole: implementation

**Updated:** 2026-12-08 · [Design](design.md) · [Testing](testing.md)

## Approach
`Terminal` ist ein kleiner Interpreter: Eingabe in Wörter zerlegen, `sudo` streichen, per `switch` auf den Befehl verteilen. Befehle, die Zeit brauchen, starten einen `ServerJob`, den `Game.Update` weiterzählt. Der Klick-Weg nutzt denselben Code mit längerer Dauer und schreibt `[Klick]` ins Log. Alles liegt in `sim/` ohne Godot (D-001); Zahlen stehen in `sim/Tuning.cs`.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Console/Terminal.cs` | Sitzung, Prompt, Log, alle Befehle |
| `sim/Servers/ServerJob.cs` | Hintergrundarbeit mit Restzeit |
| `sim/Game.cs` | `StartJob`, Job-Fortschritt in `Update` |

## Data and config
- `Tuning.InstallOsSeconds` = Dauer `install-os`
- `Tuning.AptInstallSeconds` = Dauer `apt install`
- `Tuning.ClickPathFactor` = Klick-Weg-Dauer

## Deviations from design
- Gebaut sind 7 der 20 Pflicht-Befehle (help/man, ssh, exit, install-os, apt install, systemctl, top). Es fehlen ls, cd, cat, df, free, lsblk, smartctl, ping, ip, journalctl, reboot, shutdown.
- Tab-Vervollständigung und Verlauf (Regel 3) gehören in die UI in `game/`.
- Freischalten über den Tutorial-Kumpel (Regel 8) fehlt noch.

## History
- 2026-12-08: Simulation implementiert (Phase 2).
