# Konsole

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Am Admin-PC in der Garage öffnest du ein Terminal und verbindest dich per `ssh` mit deinen Servern. Dort installierst du das System, richtest Dienste für Kunden ein, prüfst Platten und findest heraus, warum etwas hakt. Die Befehle heißen wie unter Linux und tun ungefähr das Gleiche, sind aber vereinfacht und verzeihend. Dient Pillar 3 (Konsole lohnt sich, ist aber kein Zwang).

## Rules
1. Die Konsole ist eine simulierte Shell, kein echtes Linux. Jeder Befehl ist im Spiel einzeln programmiert; unbekannte Befehle antworten mit `command not found` und einem Tipp.
2. Befehlsumfang M1/M2 (Pflicht-Set):

   | Befehl | Wirkung im Spiel |
   |---|---|
   | `help`, `man <befehl>` | Liste und Kurzerklärung auf Deutsch |
   | `ssh <server>` / `exit` | mit einem Server verbinden / trennen |
   | `ls`, `cd`, `cat` | Dateien ansehen (Logs, Konfigs) |
   | `install-os` | Server einrichten (Wizard in der Konsole, wählt RAID-Modus) |
   | `apt install <paket>` | Dienst installieren: `nginx`, `mariadb`, `docker`, `minecraft-server`, `node-exporter` … |
   | `systemctl status/start/stop/restart <dienst>` | Dienste steuern |
   | `top` | Live-Last: CPU, RAM, Prozesse pro Kunde |
   | `df -h`, `free -h`, `lsblk` | Speicher, RAM, Platten |
   | `smartctl -a /dev/sdX` | Plattenzustand in % und Warnungen |
   | `mdadm --detail /dev/md0`, `mdadm --add /dev/md0 /dev/sdX` | RAID-1-Zustand, neue Platte einbinden (Rebuild, [Verschleiß](../wear/design.md)) |
   | `ping <ziel>`, `ip a` | Erreichbarkeit, Adressen |
   | `journalctl -u <dienst>` | Fehlermeldungen eines Dienstes |
   | `reboot`, `shutdown` | neu starten (Server kurz nicht erreichbar, zählt als Ausfall), ausschalten (wieder an nur in der Garage) |
2b. Dateisystem ist klein und lustig: Admin-PC mit `todo.txt` und `kaffee.txt`; Server mit `/etc/hostname`, `/etc/os-release` („Garagix Linux“), `/root/notiz.txt`, `/var/log/syslog`, je Dienst `/etc/<dienst>.conf` und `/var/log/<dienst>.log`.
2a. `ssh` auf einen Server ohne System landet im „Rettungssystem“: dort geht nur `install-os`. Während einer Installation antworten `install-os` und `apt` mit `E: Could not get lock …`. `sudo` vor einem Befehl wird ignoriert (man ist eh root).
3. Tab-Vervollständigung für Befehle, Servernamen und Dienste; Pfeil hoch holt alte Befehle.
4. Klick-Weg (D-002): Für jede fortschrittsnötige Aktion (OS einrichten, Dienst für Kunden installieren, Neustart) gibt es im Server-Menü einen Knopf. Der Knopf tippt den Befehl sichtbar in die Konsole und braucht die Klick-Dauer (siehe Numbers). Wer klickt, sieht also immer, welcher Befehl dahintersteckt.
5. Nur per Konsole (Belohnung, nicht Pflicht): genaue Diagnose (`journalctl`, `smartctl`-Details), mehrere Server nacheinander schnell verwalten, später Skripte und Cronjobs (Feature „Automatisierung“).
6. Fehler sind gutmütig: `rm` auf Kundendaten fragt nach, kein Befehl kann das Spiel unumkehrbar zerstören ohne doppelte Bestätigung.
7. Zugang (D-005): Anfangs nur am Admin-PC in der Garage. Mit dem Upgrade „Laptop“ öffnet sich die Konsole überall per Taste.
8. Neue Befehle schaltet der Tutorial-Kumpel per Chat frei und erklärt sie kurz, wenn sie zum ersten Mal gebraucht werden.
9. `uptime` zeigt, wie lange ein Server ohne Neustart läuft (ab 7 Tagen mit Altar-Kommentar). Witz-Befehle aus den [Eastereggs](../easter-eggs/design.md) (`sudo make me a sandwich`, `rm -rf /`, `coffee`, `vim`, `fortune`, `ping sonne`, `sl`, `whoami`) laufen vor allem anderen, auch mit `sudo`.
10. Ohne Netzwerkkabel antwortet `ssh` mit `No route to host`; Platten ohne SATA-Kabel fehlen in `lsblk`, `smartctl` und `install-os`; `top` zeigt Raum- und CPU-Temperatur und Drosseln ([Zusammenbau](../server-assembly/design.md), [Strom & Wärme](../power-heat/design.md)).
11. **Netzwerk-Verwaltung** (D-030, [Notiz](../network-admin/design.md)): `ssh admin@<ip>` öffnet die Konsole eines Routers oder gemanagten Switches mit eigener Befehlsliste (`show`, `port`, `vlan`, `firewall`, `forward`, `dns`, `passwd`, `reboot`). Auf Servern neu: `resolvectl dns <ip>` (DNS-Server eintragen), `cat /etc/resolv.conf`, `apt install bind9` mit `dns add/del/list`, `apt install schaltzentrale` und `zentrale-agent`.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Dauer `install-os` | 20 [ASSUMPTION] | Sekunden Echtzeit | |
| Dauer `apt install` | 5 [ASSUMPTION] | s | |
| Klick-Weg-Dauer (statt Tippen) | × 2 der Befehlsdauer [ASSUMPTION] | Faktor | Ist der Anreiz zum Tippen spürbar, aber nicht strafend? |
| Befehle im Pflicht-Set | 20 | Stück | |
| Neustart-Dauer `reboot` | 15 [ASSUMPTION] | s | |
| `smartctl`-Warnung ab Zustand | ≤ 60 [ASSUMPTION] | % | |
| `smartctl` „FAILED!“ ab Zustand | ≤ 25 [ASSUMPTION] | % | |

## Edge cases
- `ssh` auf ausgeschalteten Server: `Connection timed out`, Tipp „Ist der Server an?“.
- Server stürzt ab, während man eingeloggt ist: Verbindung bricht mit `Connection closed` ab.
- Spieler tippt echten Befehl, den das Spiel nicht kennt (`vim`, `sudo`): `sudo` wird stillschweigend akzeptiert und ignoriert; andere bekommen einen freundlichen Hinweis.
- Spiel pausiert: laufende Installationen pausieren mit.

## Open questions
- [ASSUMPTION] Englische Befehle und Ausgaben, deutsche Hilfe-Texte.

## History
- 2026-12-08: designed.
- 2026-12-08: Zugang über Admin-PC, später Laptop (D-005).
- 2026-12-08: Interpreter mit help, ssh, exit, install-os, apt install, systemctl, top und Klick-Weg gebaut.
- 2026-12-08: Alle 20 Pflicht-Befehle gebaut, dazu Dateisystem, Neustart-Dauer und SMART-Schwellen.
- 2026-12-09: `mdadm` für RAID 1 (Phase 7).
- 2026-12-09: `uptime`, Witz-Befehle, Kabel- und Temperatur-Ausgaben; Konsole auch im Laptop und in bis zu 4 Desktop-Fenstern.
- 2026-12-09: Geräte-Konsole, DNS- und Schaltzentrale-Befehle ergänzt (Regel 11, D-030).
