# Kunden & Aufträge

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

In deinem Postfach am Admin-PC landen Anfragen: ein Student will einen kleinen VPS, ein Verein Webhosting, ein Discord-Server einen Minecraft-Server. Du nimmst an, was deine Hardware schafft, stellst den Dienst bereit und kassierst jeden Spieltag. Läuft alles stabil, steigt dein Ruf und größere Kunden fragen an. Fällt etwas aus, sinkt er. Treibt den Core Loop und Pillar 1 (Aufstieg verdienen).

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
5. **Abrechnung jeden Spieltag um Mitternacht** (D-031, ersetzt die Wochenabrechnung): Jeder Kunde zahlt seinen Tagespreis (Wochenpreis ÷ 7) anteilig zur aktiven Zeit des Tages; davon ab geht der Strom des Tages (Verbrauch jedes eingeschalteten Servers × Strompreis), dazu Kreditraten und Dispozinsen ([Bank](../bank/design.md)). Die Tagesabrechnung landet als kurze Mail im Briefkasten und auf `sparschwein.gx`; das Geld kommt sofort. SLA, Ruf und Gutschriften bleiben wöchentlich (Regel 6): am Wochenende kommt dazu ein Wochenbericht mit Summe, SLA je Kunde und Gutschriften. Unter 0 € darfst du bis −300 € ins Minus (Dispo), danach ist der Kauf gesperrt. Ausweg ohne Game Over: [Nebenjobs](../side-jobs/design.md) und Kredite.
6. Verfügbarkeit wird pro Kunde gemessen. Unterschreitet sie das SLA in einer Woche, gibt es 50 % Gutschrift und Ruf −5. Zwei Verstöße hintereinander: Kündigung.
7. Ruf 0–100, Start 10. Ruf bestimmt, welche Anfragen kommen (Ruf ≥ 30: Firmenkunden, ≥ 60: Großaufträge) und wie viele.
8. Überbuchung erlaubt: Man kann mehr VPS auf einen Server legen, als Kerne da sind. Dann steigt die Last, und ab 90 % CPU-Last sinkt die Verfügbarkeit aller Kunden darauf (Regel 12).

### M2: mehr Kunden (Playtest 2026-12-08: „nur eine Kundin, schnell durchgespielt“, D-011)
9. **Anfragen-Generator:** Jeden Spieltag um 08:00 kommen neue Anfragen ins Postfach (Anzahl siehe Numbers), zufällig aus den Produkten, die der Ruf freischaltet (Regel 10). Unbeantwortete Anfragen verfallen nach der Annahmefrist ohne Ruf-Verlust. Höchstens 6 offene Anfragen; Überzählige fallen weg. Der erste Kunde (Lena) bleibt fest, damit der Einstieg gleich ist.
10. **Ruf-Stufen:**

    | Ruf | Kundengruppe | Neue Produkte |
    |---|---|---|
    | 0–29 | Privat (Studis, Vereine, Gamer) | Mini-VPS, Webhosting, Game-Server |
    | 30–59 | Kleine Firmen | Firmen-VPS (2 Kerne, 8 GB, 100 GB, 40 €/Woche, SLA 99 %), Dedizierter Server (Regel 2) |
    | 60–100 | Großkunden | Firmen-Cluster: 3 dedizierte Server auf einmal, 250 €/Woche, SLA 99,5 %, Laufzeit 12 Wochen |

    Großkunden sprengen die Garage absichtlich (Strom, Platz, Wärme) und motivieren den Umzug in M3.
11. **Laufzeit:** Jeder Auftrag läuft 4–12 Spielwochen (zufällig, steht in der Mail). Am Ende verlängert der Kunde mit 70 %, wenn sein SLA nie verletzt wurde, sonst mit 30 %. Kündigung zum Laufzeitende kostet keinen Ruf.
12. **Überlast:** Kunden nutzen im Schnitt 60 % ihrer Kerne. Ist-Last = zugewiesene Kerne × 0,6 ÷ Kerne des Servers. Über 90 % zählt die Zeit nur anteilig als verfügbar: Faktor = max(0; 1 − (Ist-Last − 90 %) ÷ 30 %). `top` zeigt die Ist-Last.
13. **Mails mit Persönlichkeit:** Je Produkt mindestens 5 Mail-Vorlagen und eine Namensliste (fiktiv, D-003). Ist ein Kunde länger als 2 Spielstunden offline, schreibt er eine Beschwerde („Das Internet ist kaputt!“); nach der Reparatur manchmal ein Dankeschön.
14. **Zufall** läuft über einen Seed im Spielstand, damit Laden denselben Verlauf ergibt und Tests reproduzierbar sind.

### Aufträge im Griff (D-031)
15. **Auftragsübersicht:** App „Aufträge“ auf dem Desktop (auch im Startmenü und als Kachel in der „Übersicht“) und Konsole `contracts`. Eine Zeile je Auftrag: Kunde, Produkt, Server, Status (wartet auf Bereitstellung / läuft / gestört / endet), Preis pro Woche und pro Tag, Verfügbarkeit diese Woche gegen SLA (grün/gelb/rot), Restlaufzeit, Chance auf Verlängerung (70/30 %). Oben die Summen: heute schon verdient, erwartete Einnahmen pro Tag und pro Woche, geschätzter Strom pro Woche, Gewinn pro Woche. Sortieren nach Einnahmen, Restlaufzeit, Server. Klick auf eine Zeile öffnet die Kundenmail und die Aktionen „Umziehen“, „Kündigen“, „Konsole auf dem Server“.
16. **Umziehen:** Konsole `migrate <kunde> <server>` oder Knopf in der Auftragsübersicht und der Serverliste. Der Zielserver muss dieselben Bedingungen erfüllen wie bei der Bereitstellung (Regel 3: an, System, Dienste, freier RAM und Speicher; dediziert/Cluster: frei). Der Umzug dauert (siehe Numbers); in der Zeit ist der Dienst weg und die Ausfallzeit zählt (Edge case). Danach läuft der Kunde auf dem neuen Server, Laufzeit und Preis bleiben. Ein dedizierter Kunde bekommt den Preis des neuen Servers erst bei der nächsten Verlängerung.
17. **Kündigen:** Konsole `cancel <kunde>` oder Knopf mit Rückfrage. Der Auftrag endet sofort, die Abrechnung des Tages zählt bis dahin; Ruf −10 (auch beim Verkauf eines Servers mit Kunden, Edge case). Zum Laufzeitende kündigen („nicht verlängern“) kostet keinen Ruf: Knopf „Nicht verlängern“ in der Übersicht. Der Kunde schickt eine beleidigte Abschiedsmail.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Spieltag | 4 [ASSUMPTION] | Minuten Echtzeit | |
| Neue Anfragen | 2 + Ruf/20 [ASSUMPTION] | pro Spieltag | zu viele/zu wenige zum Ablehnen? |
| Annahmefrist | 1 | Spieltag | |
| Startruf | 10 | Punkte (0–100) | |
| Ruf bei voller SLA-Woche | +1 | pro Kunde, max. +5/Woche | |
| Dispo-Grenze | −300 | € | |
| Abrechnung | täglich 00:00 | Spielzeit | Kommt das Geld jetzt oft genug? (D-031) |
| Umzug: Dauer | 30 + 1 je 10 GB Speicher [ASSUMPTION] | Spielminuten | Game-Server (20 GB) = 32 min |
| Kündigen durch dich | −10 | Ruf je Kunde | |
| Überlast-Schwelle | 90 | % CPU | |
| Ruf-Verlust bei verpasster Bereitstellung | −3 [ASSUMPTION] | Punkte | |
| Strompreis | 0,35 [ASSUMPTION] | €/kWh | Startserver (~170 W) kostet ~10 €/Woche; ein Mini-VPS (12 €) trägt ihn knapp (D-009) |
| Uhrzeit neuer Anfragen | 08:00 | Spielzeit | |
| Max. offene Anfragen | 6 [ASSUMPTION] | Stück | |
| Laufzeit | 4–12 [ASSUMPTION] | Spielwochen | |
| Verlängerung ohne / mit SLA-Verstoß | 70 / 30 [ASSUMPTION] | % | |
| Durchschnittliche Kern-Nutzung | 60 [ASSUMPTION] | % | Lohnt Überbuchen bis ca. 150 %? |
| Überlast: Verfügbarkeit 0 bei | 120 | % Ist-Last | |
| Beschwerde nach Ausfall | 2 [ASSUMPTION] | Spielstunden | |

## Edge cases
- Server fällt aus, Kunde wird manuell auf anderen Server umgezogen: Ausfallzeit zählt bis zum Abschluss des Umzugs.
- Spieler verkauft Server mit Kunden darauf: Nur nach Umzug oder mit Kündigung aller (Ruf −10 je Kunde).
- Laufzeit endet, während der Server gerade ausgefallen ist: zählt als SLA-Verstoß der letzten Woche, danach gilt Regel 11.
- Postfach voll (6 Anfragen): die älteste unbeantwortete fällt weg, keine Strafe.
- Großauftrag, aber nur 2 passende Server: Annehmen geht nicht, Hinweis „Braucht 3 freie Server“.

## Open questions
- [ASSUMPTION] Großkunden-Cluster mit 3 Servern ist genug, um die 16-A-Sicherung der Garage zu sprengen (3 × ~300 W plus Rest). Im M2-Playtest prüfen.

## History
- 2026-12-08: designed.
- 2026-12-08: Preise verdoppelt, damit der erste Kunde den Strom des Startservers trägt (D-009).
- 2026-12-08: Simulation gebaut (Regeln 1–7); Regel 8 nur als Kern-Überbuchung, Überlast-Folgen fehlen noch.
- 2026-12-08: Kunden schreiben persönliche, witzige Mails (Pillar 5).
- 2026-12-08: Nebenjobs als Ausweg aus dem Dispo (D-007).
- 2026-12-08: M2-Regeln 9–14 gebaut außer Firmen-Cluster (Phase 5).
- 2026-12-08: M2-Regeln 9–14 entworfen (Anfragen-Generator, Ruf-Stufen, Laufzeit, Überlast, Mails, Seed) nach Playtest-Feedback (D-011).
- 2026-12-09: Tägliche Abrechnung statt wöchentlich, Auftragsübersicht, Umziehen und Kündigen (Regeln 5, 15–17, D-031).
- 2026-12-09: Regeln 5, 15–17 gebaut (Phase 28, `sim/Game.Bank.cs`): Tagespreis wird je Kunde auf Cent gerundet. Ein Cluster zieht nicht um. Die Umzugszeit hängt am Speicherbedarf des Produkts. Ganze Server kann man nicht verkaufen, deshalb greift der Edge case „Server mit Kunden verkaufen“ noch nicht.
- 2026-12-09: Firmen-Cluster gebaut: Annehmen nur mit 3 freien, laufenden Servern; Bereitstellen auf alle drei; Ausfall eines Servers = Ausfall des Clusters (`sim.Tests/PlayerTests.cs` › Cluster_*).
