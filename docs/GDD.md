# RackRise — Game Design Document

**Version:** 0.1 · **Updated:** 2026-12-08 · [Features](#feature-index) · [Decisions](#decisions) · [Change log](#change-log)

## Summary
Du startest mit 800 € und einer leeren Garage. Auf dem Gebrauchtmarkt kaufst du billige Altteile, schraubst daraus deine ersten Server zusammen, richtest sie über eine vereinfachte Linux-Konsole ein und vermietest sie an die ersten Kunden. Mit dem Geld kommen bessere Hardware, mehr Kunden, eine eigene Spezialisierung (Root-Server, Webhosting, Game-Server, Backup …) und irgendwann der Umzug aus der Garage ins echte Rechenzentrum. Defekte Platten, Hitze und Stromlimits halten dich auf Trab, Monitoring hilft dir, Probleme vor den Kunden zu sehen. Es gibt kein festes Ende: Ziel ist das eigene Rechenzentrum mit Ruf und Gewinn.

| | |
|---|---|
| Genre and camera | 3D-Aufbau- und Management-Simulation; Ego-Perspektive in der Halle (schrauben, tragen, Kabel), dazu Bildschirm-Ansichten am PC im Spiel (Markt, Konsole, Monitoring, Kunden) |
| Audience | Technik-Interessierte ab ca. 14, Gelegenheits- bis Mittelspieler; Vorwissen nicht nötig [ASSUMPTION] |
| Platforms and input | PC (Windows, Linux), Maus + Tastatur [ASSUMPTION] |
| Session | 30–90 min pro Sitzung; Garage → Rechenzentrum in ca. 15–25 h [ASSUMPTION] |
| Engine | Godot 4 + C#, Simulation als eigenes C#-Projekt ohne Engine [ASSUMPTION], siehe D-001 |
| Scope | Hobbyprojekt mit KI-Unterstützung, erst spielbarer Prototyp (M1–M2), kein Termin |
| References | Homelab-Szene (der Garagen-Start), Aufbau-Tycoons (Wachstum, Spezialisierung), PC-Bau-Simulatoren (Teile einbauen) — nur Genre-Ideen, nichts übernommen |

## Pillars
1. **Vom Schrott zum Rechenzentrum.** Der Aufstieg muss sich verdient anfühlen: Anfangs ist alles gebraucht, laut und wackelig. Jede neue Stufe (Halle, Hardware, Kundensegment) ändert spürbar, wie du spielst. Kein Startkapital-Shortcut.
2. **Hände an der Hardware.** Server sind keine Icons, sondern Kisten aus Teilen, die du einbaust, tauschst und reparierst. Später wird das automatisierbar, aber nie unsichtbar.
3. **Konsole lohnt sich, ist aber kein Zwang.** Alles Wichtige geht auch per Klick, aber die Konsole ist schneller, zeigt mehr und schaltet Automatisierung frei. Befehle ähneln echtem Linux, sind aber vereinfacht. Wer spielt, lernt nebenbei echte Grundlagen.
4. **Spaß vor Realismus.** Wenn Realismus nervt (Kabelsalat in jedem Detail, echte Netzwerkkonfiguration), wird vereinfacht. Ein Problem muss lösbar sein, ohne ein Handbuch zu lesen.

## Core loop
```
Teile kaufen → Server bauen → per Konsole einrichten → an Kunden vermieten
   ↑                                                        ↓
mehr Platz/Strom/bessere Teile ← Geld + Ruf ← Betrieb halten (Monitoring, Wartung)
```
- **Seconds:** Teile einbauen ([Server-Zusammenbau](features/server-assembly/design.md)), Befehle tippen ([Konsole](features/terminal/design.md)), Alarme sehen.
- **Minutes:** Kundenanfragen annehmen und bereitstellen ([Kunden & Aufträge](features/customers/design.md)), defekte Teile tauschen, Markt nach Schnäppchen durchsuchen.
- **Session and between sessions:** Ausbaustufe erreichen (neuer Standort), Spezialisierung wählen, Ruf aufbauen. Spielstand wird automatisch gespeichert.

## Feature index

| Feature | Status | Scope | Summary | Docs |
|---|---|---|---|---|
| Server-Zusammenbau | designed | MVP | Server aus Gehäuse, Board, CPU, RAM, Platten, Netzteil, NIC zusammenbauen; Teile aus- und einbauen | [design](features/server-assembly/design.md) |
| Konsole | designed | MVP | Vereinfachte Linux-Konsole mit ssh, top, df, systemctl, smartctl …; Klick-Alternative für das Wichtigste | [design](features/terminal/design.md) |
| Kunden & Aufträge | designed | MVP | Anfragen mit Ressourcenbedarf, Preis und SLA; wöchentliche Abrechnung; Ruf steigt oder fällt | [design](features/customers/design.md) |
| Gebrauchtmarkt | idea | MVP | Kleinanzeigen-Markt mit wechselnden Angeboten, Zustand und Feilschen; später Händler mit Neuware | — |
| Strom & Wärme | idea | MVP | Jeder Server zieht Watt und erzeugt Wärme; Garage hat eine 16-A-Sicherung und keine Klimaanlage | — |
| Verschleiß & Wartung | idea | MVP | Teile altern, Platten fallen aus, Lüfter werden laut; Ersatzteile lagern und tauschen | — |
| Monitoring | idea | MVP | Dashboard und Alarme für Last, Temperatur, Plattenzustand, Erreichbarkeit; erst per Hand, dann als installierbarer Dienst | — |
| Tutorial-Kumpel | idea | MVP | Chat-Nachrichten eines erfahrenen Freundes führen durch die ersten Schritte und erklären Befehle | — |
| Spezialisierung | idea | later | Geschäftsfelder freischalten: Root-Server, VPS, Webhosting, Game-Server, Backup-Speicher, Colocation | — |
| Standorte & Ausbau | idea | later | Garage → Keller/Lagerraum → Gewerbehalle → Rechenzentrum; je mehr Strom, Kühlung, Platz, Netz | — |
| Netzwerk & Racks | idea | later | Racks, Switches, Uplink-Bandbreite, Kabel stecken (vereinfacht) | — |
| Automatisierung | idea | later | Kleine Skripte/Cronjobs in der Konsole übernehmen Routinearbeit | — |
| Personal | idea | later | Techniker einstellen, die Wartung und Bereitstellung übernehmen | — |
| Ereignisse | idea | later | Hitzewelle, Stromausfall, DDoS, Großkunde, Nachbar beschwert sich über Lärm | — |

## Milestones
1. **M1, Greybox Garage:** Server-Zusammenbau, Konsole (Grundbefehle), ein fester Kunde · done when: man kann aus Teilen einen Server bauen, ihn per Konsole einrichten und sieht in der Woche darauf Geld eingehen.
2. **M2, Spielbare Garage:** Gebrauchtmarkt, Kunden & Aufträge komplett, Strom & Wärme, Verschleiß & Wartung, Monitoring, Tutorial-Kumpel · done when: ein neuer Spieler kommt ohne Hilfe von 800 € auf 5 laufende Server und erlebt mindestens einen Plattenausfall.
3. **M3, Erster Umzug:** Standorte & Ausbau (Keller/Lagerraum), Spezialisierung (2 Felder) · done when: der Umzug ist ein klar spürbarer Fortschritt.

## Decisions

| ID | Date | Decision | Alternatives considered | Why | Affects |
|---|---|---|---|---|---|
| D-001 | 2026-12-08 | Godot 4 + C#, Simulation als reines C#-Projekt mit Tests [ASSUMPTION, noch nicht final] | TypeScript + Three.js; Rust + Bevy; Unity | Moderne, schnelle Sprache, kostenloser Editor; mit KI gut baubar, wenn die Simulation per `dotnet test` prüfbar ist; Bevy-API ändert sich zu oft für KI-generierten Code | alle |
| D-002 | 2026-12-08 | Jede Konsolen-Aktion, die für den Fortschritt nötig ist, hat auch einen Klick-Weg | Konsole als Pflicht | Pillar 3: lernen ja, Hürde nein | [Konsole](features/terminal/design.md) |
| D-003 | 2026-12-08 | Fiktive Markt-, Hersteller- und Produktnamen | echte Marken | Rechtlich sicher; Spiel bleibt eigenständig | Gebrauchtmarkt, Server-Zusammenbau |

## Open questions
- **Assumptions to confirm:** Arbeitstitel „RackRise“; Ego-Perspektive statt Draufsicht; Zielgruppe ab 14; PC only; Engine (D-001); Spieldauer 15–25 h.
- **Risks:**
  - *Ist Schrauben auf Dauer spaßig?* Ab ca. 10 Servern nervt Handarbeit. Gegenmittel: Bausätze, Vorlagen, Personal. Klären im M2-Playtest.
  - *Konsole zu schwer oder zu flach?* Mit 2–3 Leuten ohne Linux-Kenntnis testen.
  - *Scope:* Viele Systeme. M1 strikt klein halten.

## Change log
**0.1 (2026-12-08):** erster Entwurf; Server-Zusammenbau, Konsole und Kunden & Aufträge entworfen; D-001 bis D-003.
