# Kunden & Aufträge

**Status:** in progress · **Updated:** 2026-12-08 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

In deinem Postfach am Admin-PC landen Anfragen: ein Student will einen kleinen VPS, ein Verein Webhosting, ein Discord-Server einen Minecraft-Server. Du nimmst an, was deine Hardware schafft, stellst den Dienst bereit und kassierst jede Spielwoche. Läuft alles stabil, steigt dein Ruf und größere Kunden fragen an. Fällt etwas aus, sinkt er. Treibt den Core Loop und Pillar 1 (Aufstieg verdienen).

## Rules
1. Jede Anfrage kommt als kurze, witzige Mail einer Person mit Persönlichkeit (Pillar 5). Sie enthält: Produkt, Ressourcenbedarf (Kerne, RAM, Speicher, Bandbreite), Preis pro Woche, SLA (versprochene Verfügbarkeit), Laufzeit, Annahmefrist.
2. Produkte zu Beginn (später erweitert durch Feature „Spezialisierung“):

   | Produkt | Bedarf | Preis/Woche | SLA |
   |---|---|---|---|
   | Mini-VPS | 1 Kern, 2 GB, 20 GB | 12 € | 95 % |
   | Webhosting (Verein/Blog) | 0,5 Kern, 1 GB, 10 GB, braucht `nginx` + `mariadb` | 8 € | 95 % |
   | Game-Server | 2 Kerne, 6 GB, 20 GB, braucht `minecraft-server` | 30 € | 97 % |
   | Ganzer Server (dediziert) | ganzer Server | 50 € + 8 € je Kern | 98 % |

   Alle Werte [ASSUMPTION].
3. Annehmen → Kunde wird einem Server zugewiesen (Spieler wählt oder „automatisch“) → Bereitstellung per [Konsole](../terminal/design.md) oder Klick-Weg → erst dann läuft die Abrechnung.
4. Bereitstellungsfrist: 1 Spieltag. Danach kündigt der Kunde und der Ruf sinkt (siehe Numbers).
5. Abrechnung jede Spielwoche: Einnahmen anteilig zur aktiven Zeit in der Woche, minus Strom (Verbrauch jedes eingeschalteten Servers × Strompreis; Details später im Feature „Strom & Wärme“). Unter 0 € darfst du bis −300 € ins Minus (Dispo), danach ist der Kauf gesperrt. Ausweg ohne Game Over: Nebenjobs (Feature „Nebenjobs“, D-007).
6. Verfügbarkeit wird pro Kunde gemessen. Unterschreitet sie das SLA in einer Woche, gibt es 50 % Gutschrift und Ruf −5. Zwei Verstöße hintereinander: Kündigung.
7. Ruf 0–100, Start 10. Ruf bestimmt, welche Anfragen kommen (Ruf ≥ 30: Firmenkunden, ≥ 60: Großaufträge) und wie viele.
8. Überbuchung erlaubt: Man kann mehr VPS auf einen Server legen, als Kerne da sind. Dann steigt die Last, und ab 90 % CPU-Last sinkt die Verfügbarkeit aller Kunden darauf.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Spieltag | 4 [ASSUMPTION] | Minuten Echtzeit | |
| Neue Anfragen | 2 + Ruf/20 [ASSUMPTION] | pro Spieltag | zu viele/zu wenige zum Ablehnen? |
| Annahmefrist | 1 | Spieltag | |
| Startruf | 10 | Punkte (0–100) | |
| Ruf bei voller SLA-Woche | +1 | pro Kunde, max. +5/Woche | |
| Dispo-Grenze | −300 | € | |
| Überlast-Schwelle | 90 | % CPU | |
| Ruf-Verlust bei verpasster Bereitstellung | −3 [ASSUMPTION] | Punkte | |
| Strompreis | 0,35 [ASSUMPTION] | €/kWh | Startserver (~170 W) kostet ~10 €/Woche; ein Mini-VPS (12 €) trägt ihn knapp (D-009) |

## Edge cases
- Server fällt aus, Kunde wird manuell auf anderen Server umgezogen: Ausfallzeit zählt bis zum Abschluss des Umzugs.
- Spieler verkauft Server mit Kunden darauf: Nur nach Umzug oder mit Kündigung aller (Ruf −10 je Kunde).
- Laufzeit endet: Kunde verlängert mit 70 % Wahrscheinlichkeit, wenn sein SLA nie verletzt wurde [ASSUMPTION].

## Open questions
- Wie stark sollen Großkunden die Garage sprengen und so den Umzug motivieren?

## History
- 2026-12-08: designed.
- 2026-12-08: Preise verdoppelt, damit der erste Kunde den Strom des Startservers trägt (D-009).
- 2026-12-08: Simulation gebaut (Regeln 1–7); Regel 8 nur als Kern-Überbuchung, Überlast-Folgen fehlen noch.
- 2026-12-08: Kunden schreiben persönliche, witzige Mails (Pillar 5).
- 2026-12-08: Nebenjobs als Ausweg aus dem Dispo (D-007).
