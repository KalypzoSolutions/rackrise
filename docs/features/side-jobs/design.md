# Nebenjobs

**Status:** changed — code pending · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Wenn das Geld knapp wird, gibt es kein Game Over, sondern Nebenjobs: Flyer verteilen, Nachbars PC reparieren, Omas WLAN einrichten. Klein, witzig und mit kleinem Nutzen für die Firma (D-007).

## Rules
1. Die App „Jobbörse“ zeigt jeden Spieltag 3 Jobs aus der Liste unten. Annehmen → kurze Szene (Text + Entscheidung, Minispiele später), Spielzeit springt 0,25 Tag vor, Belohnung kommt sofort.
2. Ein Job pro Spieltag. Jobs gehen auch im Dispo (das ist der Sinn).
3. Jobs (Start-Liste, alle Werte [ASSUMPTION]):

   | Job | Lohn | Extra |
   |---|---|---|
   | Flyer für die eigene Firma verteilen | 25 € | +2 Anfragen am nächsten Tag |
   | Nachbars PC reparieren | 40 € | Ruf +1 |
   | Omas WLAN einrichten | 30 € | Kuchen: +30 Energie |
   | Kabel im Vereinsheim verlegen | 40 € | – |
   | Drucker beim Steuerberater „reparieren“ | 35 € | 20 % Chance: Drucker bleibt kaputt, nur 10 € |
   | Bewerbungsfotos für Neffen ausdrucken | 15 € | +1 Bitbasar-Inserat (Neffe verkauft alte Teile) |
4. Jede Szene hat eine Entscheidung mit 2–3 Antworten; die witzigste Antwort bringt manchmal einen kleinen Bonus (+5 €).

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Jobs pro Tag | 3 angeboten, 1 annehmbar | Stück | |
| Dauer | 0,25 | Spieltag | |
| Lohn | 15–40 [ASSUMPTION] | € | Kommt man aus −300 € in einer Woche raus? |

## Edge cases
- Server fällt aus, während man Flyer verteilt: Zeit läuft weiter, Monitoring-Alarm kommt danach.

## Minijobs zum Selbermachen (D-033)
Die Text-Szenen (Regeln 1–4) sind zu dünn: man klickt eine Antwort und bekommt Geld. Neu: Jeder Job ist eine kurze Tätigkeit, die man **selbst spielt**, in 1–3 Minuten echter Zeit, mit denselben Händen, demselben Tragen und derselben Werkbank wie im Hauptspiel. Die Witz-Antworten bleiben als Sprechblase am Anfang und Ende. Ersetzt die Regeln 1, 3 und 4; Regel 2 (ein Job pro Tag, auch im Dispo) bleibt.

5. **Ablauf:** Jobbörse `nebenher.gx` zeigt wie bisher 3 Angebote am Tag, jetzt mit Ort (Straße oder Garage), Dauer und Lohnspanne. „Annehmen“ startet den Job sofort, wenn die Hände leer sind (sonst: „Erst ablegen, was du trägst.“). Oben im Bild ein Job-Streifen: Aufgabe, Fortschritt (z. B. „Zeitungen 5/9“), Uhr. „Aufgeben“ geht jederzeit: kein Lohn, kein Ärger.
6. **Zeit:** Während eines Jobs läuft die Spielzeit langsamer (Job-Tempo), damit 2 Minuten nicht einen halben Spieltag kosten. Server laufen weiter, Alarme kommen als Hinweis oben rechts; man kann aufgeben und hinlaufen.
7. **Wertung:** Am Ende 1–3 Sterne aus Fehlern und Zeit. Lohn = Grundlohn × Sterne-Faktor. Jeder Job kostet Energie (siehe [Kaffee & Energie](../coffee/design.md)); müde dauert alles länger wie überall.
8. **Straße wird begehbar, nur im Job:** Bei Draußen-Jobs fällt die Grenze am Bürgersteig ([Grafik](../graphics/design.md) Regel 5). Neue Grenze: Kurve links und Kreuzung rechts (Kalle-Spruch bleibt, Text passend: „Weiter weg wohnt keiner, der Zeitung liest.“). Nach dem Job läuft man zurück; die alte Grenze gilt wieder, sobald man die Einfahrt betritt.
9. **Draußen-Jobs:**
   - **Zeitung austragen:** Ein Stapel „Platinenweg-Kurier“ unterm Arm, dazu ein Abo-Zettel mit Hausnummern (nicht jedes Haus hat ein Abo). Zeitung in den Briefkasten stecken (Klick in Reichweite) oder auf die Fußmatte werfen (Taste halten = Wurfweite). Falsches Haus = Fehler. Gags: „Bitte keine Werbung“-Schild, auf dem jemand „und keine Zeitung“ ergänzt hat; Kalle will seine Zeitung persönlich überreicht haben; Pingel zählt nach.
   - **Pakete austragen:** Paketbote Bodo hat Rücken, sein Lieferwagen steht an der Straße. 6 Pakete in drei Gewichtsklassen wie beim Tragen von Geräten (schwer = beide Hände, langsam). Auf dem Aufkleber steht mal eine Nummer, mal nur ein Name: dann Klingelschilder lesen. Klingeln: Wer da ist, unterschreibt (Sprechblase mit Gag); wer nicht da ist, bekommt es beim Nachbarn oder eine Karte in den Briefkasten. Ein Paket ist immer für dich (ein Witz-Teil oder ein kleines echtes Teil ins Inventar).
   - **Flyer verteilen:** Die eigenen Flyer vom Stapel am Tor in die Briefkästen. Wer „Keine Werbung“ hat, bekommt keinen (sonst Ruf −1). Jeder richtig eingeworfene Flyer erhöht die Chance auf eine Anfrage am nächsten Tag (ersetzt das feste +2).
10. **Garagen-Jobs** (nutzen, was es schon gibt):
    - **Nachbars PC reparieren:** Herr Krause bringt seinen Rechner, er kommt auf die Werkbank. Ein zufälliger Fehler aus: Staub (Druckluft), RAM locker (raus und wieder rein), Netzteilkabel ab, kaputtes Teil (tauschen, Krause zahlt das Teil). Hinweise über Piepton-Code und Kalle. Fertig, wenn er bootet.
    - **Omas WLAN einrichten:** Oma Hilde bringt ihren Router. Strom und Kabel an der Werkbank, dann am Admin-PC die Router-Weboberfläche ([Netzwerk-Verwaltung](../network-admin/design.md)): WLAN-Name und Passwort setzen. Oma diktiert ihr Wunschpasswort („Hilde1942“); ein eigenes, besseres Passwort bringt einen Extra-Stern und einen Kuchen.
11. **Gestrichen oder später:** Drucker beim Steuerberater, Bewerbungsfotos, Kabel im Vereinsheim (brauchen einen eigenen Ort). Sie kommen wieder, wenn es mehr Orte gibt.
12. **Koop** ([Mehrspieler](../multiplayer/design.md)): Ein Job gehört dem Spieler, der ihn annimmt; andere dürfen helfen (Pakete tragen). Das Job-Tempo gilt im Koop nicht, die Zeit läuft normal. Lohn geht in die gemeinsame Kasse.

### Zahlen (Minijobs)
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Dauer pro Job | 60–150 [ASSUMPTION] | s echte Zeit | Wird es langweilig vor dem Ende? |
| Job-Tempo der Spielzeit | 25 [ASSUMPTION] | % | 2 min Job ≈ 3 Spielstunden; passt zum alten Vierteltag |
| Adressen auf der Straße | 10 [ASSUMPTION] | Briefkästen | Braucht Häuser auf beiden Seiten und an der Kreuzung |
| Zeitungen pro Tour | 9 von 10 Adressen [ASSUMPTION] | Stück | |
| Pakete pro Tour | 6 [ASSUMPTION] | Stück | |
| Grundlohn | Zeitung 20, Pakete 35, Flyer 15, PC 40, WLAN 30 [ASSUMPTION] | € | Kommt man aus −300 € in einer Woche raus? |
| Sterne-Faktor | 1 Stern 0,6 · 2 Sterne 1,0 · 3 Sterne 1,3 [ASSUMPTION] | × Grundlohn | |
| Sterne | 3: 0 Fehler und unter Zielzeit; 2: höchstens 2 Fehler; sonst 1 [ASSUMPTION] | | |
| Energie pro Job | 15 [ASSUMPTION] | Energie | |
| Anfrage-Chance je Flyer | 10 [ASSUMPTION] | % | Bei 10 Briefkästen etwa 1 Anfrage mehr |

### Technik
- `sim/`: Job-Zustand ohne Godot (Adressen, Ladung, Zustellung, Fehler, Zeit, Sterne, Lohn) mit Tests; Zustellen ist ein Befehl wie jede andere Aktion (passt zur [Befehls-Schicht](../multiplayer/design.md)). Die Jobs nutzen die vorhandenen Teile: Tragen und Gewichtsklassen, Werkbank und Zusammenbau, Router-Weboberfläche.
- `game/`: Grenze verschieben, Briefkästen und Klingeln als anklickbare Punkte, Werfen, Job-Streifen, Lieferwagen und Paket-Modelle.

### Edge cases (Minijobs)
- Alarm während einer Tour: Hinweis kommt, Job läuft weiter; Aufgeben bringt keinen Lohn.
- Spiel speichern mitten im Job: Job wird beim Laden abgebrochen (kein Lohn, Zeitungen weg), damit der Spielstand klein bleibt.
- Energie fällt im Job unter 30: alles langsamer, Sterne werden schwerer; Kaffee gibt es nur in der Garage.
- Paket fallen gelassen: liegt auf der Straße, kann wieder aufgehoben werden; „zerbrechlich“ gibt einen Fehler.
- Nacht: Zeitung gibt es nur morgens (Angebot bis 10:00), Pakete bis 20:00; Laternen sind an.

### Open questions (Minijobs)
- Brauchen wir Häuser auf der eigenen Straßenseite (für 10 Adressen), oder reichen 5 Häuser plus 5 an der Kreuzung?
- Fahrrad für die Zeitungstour (schneller, aber Werfen schwerer)? Erst nach dem ersten Playtest.
- Sollen gute Wertungen freischalten (z. B. „Stammzusteller“: Zeitung jeden Tag ohne Jobbörse)?

## History
- 2026-12-08: idea (D-007), dann designed.
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
- 2026-12-09: Überarbeitung designed (D-033): Minijobs zum Selbermachen (Zeitung, Pakete, Flyer auf der Straße; PC und WLAN in der Garage) statt Text-Szenen. Code steht aus.
