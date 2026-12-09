# Netzwerk-Verwaltung: Weboberflächen, Schaltzentrale, DNS

**Status:** Regeln 1–5 und 8 gebaut (Phase 25) · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · Geräte: [Hardware-Katalog](../hardware-catalog/design.md) Abschnitt 10 · [Konsole](../terminal/design.md) · [Browser](../browser/design.md)

Router und gemanagte Switches haben eine eigene Weboberfläche, die man im Browser über ihre IP aufruft, so wie daheim beim echten Router. Wer viele Geräte hat, installiert auf einem Server die **Schaltzentrale**: ein Verwaltungsdienst, in dem alle Server und Netzwerkgeräte hinterlegt sind und der Kunden, Neustarts, RAID, VLANs, Firewall und DNS an einer Stelle bündelt. DNS lässt sich auf einem Server oder auf dem Router betreiben; jeder Server bekommt einen DNS-Server eingetragen. Alles geht per Weboberfläche oder per Konsole (D-002: Klick-Weg und Befehl gleichwertig). Dient Pillar 2 (echte Admin-Arbeit) und Pillar 3 (Konsole lohnt sich).

## Rules
1. **Adressen:** Alles hängt im Netz `192.168.178.0/24`. Router `.1`, Admin-PC `.2`, gemanagte Switches `.3`–`.9` (in Kaufreihenfolge), Server ab `.10` (wie heute im Code). Ungemanagte Switches haben keine Adresse. Die Adresse steht auf dem Typenschild (E am Gerät), in `ip a` und in der Geräteliste des Routers. Feste Adressen ohne Konfiguration: Der Router verteilt sie automatisch (DHCP mit fester Zuordnung); ändern kann man sie nicht (Pillar 4, kein Netzplan-Frust).
2. **Geräte-Weboberfläche:** Jeder Router und jeder gemanagte Switch hat eine Weboberfläche im Browser „Surfbrett“ unter `http://<ip>` (z. B. `http://192.168.178.1`). Sie geht nur vom Admin-PC aus und nur, wenn der Admin-PC per Kabel am Netz hängt und das Gerät läuft (sonst Browser-Fehlerseite „Verbindung abgelehnt. Kabel?“).
   - **Anmelden:** Standard-Zugang steht auf einem Aufkleber am Gerät (Funkloch `admin` / `admin`, Weichensteller `admin` / `weiche`, Knotenpunkt `root` / Seriennummer). Solange er nicht geändert ist, zeigt die Oberfläche ein gelbes Banner „Bitte Passwort ändern“ und der Wachhund eine Warnung. Folge erst mit dem Feature „Ereignisse“: Chance auf „Nachbars Neffe hat sich eingeloggt“ (Gag, VLAN-Namen umbenannt in „lol“).
   - **Aussehen je Hersteller** (D-008, Pillar 5): Funkloch bunt mit Werbebanner für „Funkloch Plus“ und einem Assistenten-Maskottchen; Weichensteller nüchtern blau mit Tabellen; Knotenpunkt grau, winzige Schrift, 14 Tabs.
   - **Router-Seiten:** Übersicht (Internet, verbundene Geräte mit Name/IP/Port), Firewall und Portfreigaben (Regel 4), DNS (Regel 6, je nach Modell), Neustart (behebt das Aufhängen bei Funkloch), Firmware („Ihre Firmware ist aktuell. Seit 2016.“).
   - **Switch-Seiten:** Port-Übersicht (Link, Verkehr, Fehlerzähler, welches Gerät dranhängt), Port an/aus, VLANs (Regel 5), Neustart.
3. **Geräte-Konsole:** Dieselben Einstellungen gehen per `ssh admin@<ip>` vom Admin-PC aus. Die Geräte haben eine eigene, kleine Befehlsliste (Ausgaben englisch, wie Regel 1 der Konsole):

   | Befehl | Wirkung |
   |---|---|
   | `show status`, `show ports`, `show clients` | Überblick, Ports, verbundene Geräte |
   | `port <n> up/down` | Port an/aus |
   | `vlan add <id> <name>`, `vlan port <n> <id>` | VLAN anlegen, Port zuordnen |
   | `firewall allow/deny <server> <port>`, `firewall list` | Regeln (nur Router) |
   | `forward <port> <server>` | Portfreigabe (nur Router) |
   | `dns add/del <name> <ip>`, `dns list` | DNS-Einträge (nur Router mit DNS, Regel 6) |
   | `passwd`, `reboot` | Passwort ändern, Neustart |

4. **Firewall und Portfreigaben (Router):** Ein Kundendienst ist von außen nur erreichbar, wenn sein Port freigegeben ist (Webhosting 80/443, Game-Server 25565 usw., steht in der Kundenanfrage). Standard: Funkloch gibt beim Einrichten eines Kundendienstes den Port automatisch frei („UPnP, was soll schon passieren“), Knotenpunkt blockiert alles, bis man es freigibt. Offene Ports ohne Dienst dahinter zeigt der Wachhund als Warnung („Port 22 ist offen für die ganze Welt“). Geschlossener Port bei laufendem Kunden = Kunde nicht erreichbar, zählt wie ein Ausfall ([Kunden](../customers/design.md) Regel 13).
5. **VLANs (gemanagte Switches):** Ports lassen sich Netzen zuordnen, z. B. „Kunden“, „Verwaltung“, „Kalles Ecke“. Spielwirkung: Firmenkunden ab Ruf 40 verlangen manchmal „eigenes Netz“ (Kundenanfrage mit VLAN-Bedingung, höherer Preis). Ein Server im falschen VLAN ist für den Kunden nicht erreichbar. Ohne gemanagten Switch kann man solche Anfragen nicht annehmen. Admin-PC und Schaltzentrale müssen im Verwaltungs-VLAN (Standard: VLAN 1) oder einem Netz mit Zugriff hängen, sonst sind die Oberflächen weg („Du hast dich ausgesperrt. Klassiker.“ – Reset: Gerät 10 s am Knopf hinten, E halten).
6. **DNS:** Namen statt Zahlen.
   - **Wo:** (a) auf einem Server mit `apt install bind9`, Einträge per `dns add <name> <ip>` auf dem Server oder in der Schaltzentrale; (b) auf dem Router: Funkloch kann nur lokale Namen (`*.lan`), Knotenpunkt auch Kunden-Domains. Mehrere DNS-Server dürfen nebeneinander laufen.
   - **Je Server eingetragen:** Jeder Server hat einen DNS-Server eingetragen. Standard ist der Router (`.1`, vom DHCP). Ändern per `resolvectl dns <ip>` auf dem Server, im Server-Fenster (Klick-Weg) oder in der Schaltzentrale für mehrere Server auf einmal. `cat /etc/resolv.conf` zeigt den Eintrag.
   - **Wirkung:** Server lösen Namen über ihren DNS-Server auf. Ist der aus oder falsch eingetragen, scheitern `apt install` (`Temporary failure resolving 'repo.garagix.gx'`), Namen bei `ssh`/`ping` und Kundendienste mit Domain. `journalctl` sagt dann „It was DNS.“ ([Eastereggs](../easter-eggs/design.md) Regel 2 wird ernst). Lokale Kurz-Namen (`ssh server2`) gehen weiter ohne DNS über `/etc/hosts` des Admin-PCs (Pillar 4).
   - **Kunden-Domains:** Webhosting-Kunden ab Ruf 30 bringen eine Domain mit (`lenas-blumen.gx`). Nach dem Einrichten braucht sie einen DNS-Eintrag auf die Server-Adresse (Router oder eigener DNS). Ohne Eintrag ist der Kunde nach einer Schonfrist nicht erreichbar. Zieht ein Kunde auf einen anderen Server um, muss der Eintrag mit. Im Browser ist die Kunden-Domain dann wirklich aufrufbar und zeigt die Seite des Kunden (Gag-Seiten).
7. **Schaltzentrale (zentraler Verwaltungsdienst):** `apt install schaltzentrale` auf einem beliebigen Server; danach im Browser unter `http://<server-ip>:8080` oder, mit DNS-Eintrag, `http://zentrale.lan`.
   - **Hinterlegen:** Server werden mit `zentrale-agent` verbunden (Knopf „Server hinzufügen“ installiert ihn per SSH, oder `apt install zentrale-agent` auf dem Server). Netzwerkgeräte werden mit IP und Zugang hinterlegt (Regel 2). Ein falsches Passwort zeigt das Gerät rot.
   - **Server-Seiten:** Status aller Server (wie Wachhund-Kacheln, falls `node-exporter` läuft), Kunden zuweisen und umziehen, Dienste starten/stoppen, **Auto-Neustart** (hängt ein Dienst oder antwortet ein Server nicht, startet die Zentrale ihn nach 2 Spielminuten neu; spart nächtliches Aufstehen, aber zählt als kurzer Ausfall), **RAID** (Zustand, Rebuild anstoßen, sobald eine neue Platte steckt), Neustart planen (z. B. 04:00), DNS-Server für viele Server auf einmal eintragen.
   - **Netzwerk-Seiten:** VLANs, Firewall, Portfreigaben und DNS-Einträge aller hinterlegten Geräte in einer Oberfläche; Änderungen gehen an die Geräte wie bei Regel 2.
   - **Kosten:** Die Zentrale belegt auf ihrem Server 2 GB RAM und 0,5 Kern (zählt gegen Kundenplatz). Fällt ihr Server aus, laufen alle Geräte weiter, nur die Oberfläche und die Auto-Neustarts sind weg (Wachhund-Alarm „Schaltzentrale nicht erreichbar“).
   - **Verhältnis zu Wachhund und Automatisierung:** Wachhund bleibt das Monitoring mit Alarmen ([Monitoring](../monitoring/design.md)). Die Zentrale ist das Werkzeug zum Handeln. Skripte und Cronjobs kommen später mit „Automatisierung“ (M3+) und bauen auf der Zentrale auf.
   - Kalle schlägt die Zentrale vor, sobald 5 Server laufen: „Du rennst ja nur noch hin und her. Installier dir mal 'ne Schaltzentrale.“
8. **Klick-Weg und Befehl (D-002):** Jede Aktion aus den Weboberflächen hat einen Konsolen-Befehl und umgekehrt. Fortschrittsnötiges (Portfreigabe für Kunden, DNS-Eintrag für Kunden-Domains) geht zusätzlich per Knopf im Kunden-Fenster „Erreichbarkeit prüfen“, der fehlende Freigaben und Einträge anzeigt und mit einem Klick setzt.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Netz | 192.168.178.0/24; Router .1, Admin-PC .2, Switches .3–.9, Server ab .10 | – | |
| Seiten-Ladezeit lokale Weboberfläche | 0,3 [ASSUMPTION] | s | |
| Schaltzentrale Ressourcen | 2 GB RAM, 0,5 Kern [ASSUMPTION] | – | Zu teuer für die Garage? |
| Auto-Neustart nach | 2 [ASSUMPTION] | Spielminuten ohne Antwort | |
| Kunden-Domain ab | Ruf 30 [ASSUMPTION] | – | |
| Schonfrist fehlender DNS-Eintrag / Portfreigabe | 1 [ASSUMPTION] | Spielstunde | |
| VLAN-Kunden („eigenes Netz“) ab / Preisaufschlag | Ruf 40 / +20 % [ASSUMPTION] | – | |
| Kalles Tipp zur Schaltzentrale | ab 5 laufenden Servern | – | |
| Kunden-Ports | Webhosting 80 + 443, Game-Server 25565, Firmen-Cluster 443, sonst 22 [ASSUMPTION] | – | |
| Anteil Firmenanfragen mit „eigenem Netz“ | 30 [ASSUMPTION] | % | |
| Passwort Mindestlänge | 6 [ASSUMPTION] | Zeichen | |

## Edge cases
- Router aus oder hängt (Funkloch): keine Weboberflächen, kein DHCP für neue Geräte, DNS auf dem Router weg. Server mit eigenem DNS-Server lösen lokale Namen weiter auf.
- DNS-Server auf dem einzigen Server, der ihn selbst als DNS eingetragen hat, wird ausgeschaltet: Alle anderen Server scheitern bei Namen. Wachhund: „DNS antwortet nicht“; Kalle: „It's always DNS.“
- Schaltzentrale auf einem Server, der umgezogen oder zerlegt wird: Beim Ausbauen der Platten fragt die Werkbank „Auf diesem Server läuft die Schaltzentrale. Wirklich?“; die Hinterlegungen sind dann weg.
- Port des Admin-PCs in ein falsches VLAN gelegt: ausgesperrt (Regel 5), Reset am Gerät.
- Altes Spielstand ohne Adressen/DNS: Geräte bekommen Adressen nach Regel 1, alle Server haben den Router als DNS, Funkloch-Router mit automatischen Portfreigaben für bestehende Kunden.

## Open questions
- Firewall-Folgen (Angriffe, Bot-Last) erst mit dem Feature „Ereignisse“ – oder schon vorher eine kleine Strafe für offene Ports?
- Ändern Kunden-Domains die [Kunden](../customers/design.md)-Regeln (neue Bedingung „Domain“)? Vor dem Bau von Phase 26 mit Ludo klären.
- Sollen Adressen später änderbar sein (eigene Netzpläne, mehrere Subnetze) mit „Netzwerk & Racks“?

## History
- 2026-12-09: designed (D-030).
- 2026-12-09: Regeln 1–5 und 8 gebaut (Phase 25, Spielstand Version 13). Abweichungen und Vereinfachungen:
  - Der Admin-PC hängt unsichtbar am Router (wie das Kabel zur Internet-Dose) und belegt keinen Port. Aussperren passiert daher über den Weg zum Gerät: Liegt der Port, an dem ein gemanagter Switch hängt, in einem VLAN ≠ 1, ist der Switch weg.
  - „Firewall allow“ und „forward“ setzen dieselbe Freigabe (Port → Server); mehrere Server dürfen denselben Port freigegeben haben (kein NAT-Frust, Pillar 4). „Firewall deny“ sperrt auch gegen Funkloch-UPnP.
  - „Eigenes Netz“: Alle Server des Kunden hängen in einem VLAN ≠ 1, in dem kein Server eines anderen Kunden hängt. Normale Kunden laufen in jedem VLAN.
  - Reset per Knopf im Geräte-Fenster („Reset (Knopf hinten)“) statt E 10 s halten.
  - Alte Spielstände: Bestehende Kunden bekommen ihre Freigaben gesetzt, egal welcher Router.
