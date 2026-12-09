# Nebenjobs

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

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

## History
- 2026-12-08: idea (D-007), dann designed.
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
