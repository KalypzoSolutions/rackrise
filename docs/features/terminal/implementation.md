# Konsole: implementation

**Updated:** 2026-12-08 · [Design](design.md) · [Testing](testing.md)

## Approach
`Terminal` ist ein kleiner Interpreter: Eingabe in Wörter zerlegen, `sudo` streichen, per `switch` auf den Befehl verteilen. Befehle, die Zeit brauchen, starten einen `ServerJob`, den `Game.Update` weiterzählt. Der Klick-Weg nutzt denselben Code mit längerer Dauer und schreibt `[Klick]` ins Log. Alles liegt in `sim/` ohne Godot (D-001); Zahlen stehen in `sim/Tuning.cs`.

## Code map
| File / module | Role in this feature |
|---|---|
| `sim/Console/Terminal.cs` | Sitzung, Prompt, Log, Verteilung, help/man, ssh, install-os, apt, systemctl, top |
| `sim/Console/Terminal.Files.cs` | simuliertes Dateisystem (wird pro Befehl aus dem Spielstand erzeugt), ls, cd, cat |
| `sim/Console/Terminal.System.cs` | df, free, lsblk, smartctl, ip, ping, journalctl, reboot, shutdown |
| `sim/Servers/Server.cs` | `Reboot`, `IsBooting` |
| `sim/Servers/ServerJob.cs` | Hintergrundarbeit mit Restzeit |
| `sim/Game.cs` | `StartJob`, Job-Fortschritt in `Update` |

## Data and config
- `Tuning.InstallOsSeconds` = Dauer `install-os`
- `Tuning.AptInstallSeconds` = Dauer `apt install`
- `Tuning.ClickPathFactor` = Klick-Weg-Dauer
- `Tuning.RebootSeconds` = Neustart-Dauer
- `Tuning.SmartWarnPercent`, `Tuning.SmartFailPercent` = SMART-Schwellen
- IP-Adressen: Admin-PC `192.168.178.2`, Server ab `.10` in Bau-Reihenfolge (`Game.AddressOf`)

## Deviations from design
- Tab-Vervollständigung und Verlauf (Regel 3) gehören in die UI in `game/`.
- Freischalten über den Tutorial-Kumpel (Regel 8) fehlt noch.

## History
- 2026-12-08: Simulation implementiert (Phase 2).
- 2026-12-08: Restliche 12 Befehle und `man` ergänzt.
