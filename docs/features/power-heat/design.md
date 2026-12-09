# Strom & Wärme

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Die Garage hängt an einer 16-A-Sicherung und hat keine Klimaanlage. Jeder Server zieht Watt, die Kaffeemaschine auch. Zu viel auf einmal: Sicherung fliegt, alles dunkel. Zu warm: Teile altern schneller. Bremst das Wachstum in der Garage und macht den Umzug (M3) begehrenswert.

## Rules
1. Verbrauch = Summe aller eingeschalteten Geräte. Server nach Teilen (wie im Code), Admin-PC 150 W, Kaffeemaschine 1000 W während des Brühens (10 s), Klimagerät 900 W.
2. **Sicherung:** Übersteigt der Verbrauch 3000 W (16 A × 230 V, abgerundet), fliegt die Sicherung: alle Server gehen hart aus (zählt als Ausfall), Licht aus, Ton „Klack“. Zurücksetzen am Sicherungskasten neben dem Garagentor (Interaktion). Server müssen danach einzeln eingeschaltet werden.
3. **Temperatur:** Raumtemperatur = Außen 20 °C + 0,6 °C je 100 W Verbrauch − Kühlung. Sie nähert sich dem Zielwert langsam (halbe Strecke pro Spielstunde).
4. **Kühlung:** Garagentor offen −5 °C (nachts und im Winter wirkt das gleich, wir sind nicht so genau), Standventilator −3 °C (80 €, 50 W), mobiles Klimagerät −10 °C (400 €, 900 W).
5. **Folgen:** Über 35 °C doppelter Verschleiß ([Verschleiß](../wear/design.md)). Über 45 °C drosseln die CPUs (Last zählt × 1,5 für die Überlast-Regel). Über 55 °C schalten sich Server zum Schutz ab.
6. Strom wird täglich mit der Tagesabrechnung abgezogen (D-031, vorher wöchentlich; 0,35 €/kWh); der Admin-PC und die Kaffeemaschine zählen ab M2 mit.
7. `top` zeigt zusätzlich die Raumtemperatur, das Monitoring zeigt Verbrauch und Temperatur als Verlauf.
8. **Sicherungen einzeln:** Im Sicherungskasten lässt sich jeder der 7 Automaten von Hand rausmachen und wieder reinmachen: Hauptschalter (= die Sicherung aus Regel 2, von Hand zählt nicht als „geflogen“ und gibt keinen Alarm), Licht, Steckdose am Tor, Steckdose Werkbank, Steckdose Regal (alles, was an dieser Wanddose hängt, auch über Leisten, geht hart aus), Schreibtisch & Netzwerk (Admin-PC, Router, Switches; Kunden sind offline), Kaffee & Klima (Kaffeemaschine, Ventilator, Klimagerät).
9. **Stromzähler** neben dem Sicherungskasten zählt die verbrauchten kWh wirklich mit (Zählwerk mit Zehnteln, Drehscheibe läuft mit dem Verbrauch). Startstand vom Vormieter: 4711 kWh.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Sicherungs-Grenze | 3000 | W | Bei wie vielen Servern fliegt sie? Ziel: ca. 8–10 |
| Zählerstand bei Spielbeginn | 4711 | kWh | Gag, keine Spielwirkung |
| Admin-PC | 150 [ASSUMPTION] | W | |
| Kaffeemaschine beim Brühen | 1000 [ASSUMPTION] | W | Witzig, wenn genau sie die Sicherung auslöst |
| Außentemperatur | 20 | °C | |
| Erwärmung | 0,6 [ASSUMPTION] | °C je 100 W | |
| Tor offen / Ventilator / Klimagerät | −5 / −3 / −10 [ASSUMPTION] | °C | |
| Preis Ventilator / Klimagerät | 80 / 400 [ASSUMPTION] | € | |
| Verschleiß ×2 / Drosseln / Notaus | 35 / 45 / 55 | °C | |
| Annäherung an die Zieltemperatur | halbe Differenz [ASSUMPTION] | pro Spielstunde | Reagiert die Garage spürbar, aber nicht hektisch? |
| Außentemperatur im Wetter | fest 20 [ASSUMPTION] | °C | Hitzewellen kommen später; `wetter.gx` zeigt nur den Himmel |
| Verlauf im Wachhund | 24 | Punkte (je Spielstunde) |  |

## Edge cases
- Sicherung fliegt während eines RAID-Rebuilds: Rebuild startet nach dem Einschalten neu.
- Spieler schaltet alles gleichzeitig ein: Einschalten ist pro Server, also keine Spitze; Kaffeemaschine kann trotzdem knapp drüber kippen.

## Open questions
- Tageszeit- und Jahreszeitenwetter (Hitzewelle) gehört ins spätere Feature „Ereignisse“.

## History
- 2026-12-08: designed.
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
- 2026-12-09: Regeln 8–9: Sicherungen einzeln von Hand (`sim/Game.Breakers.cs`), Stromzähler zählt mit (`BreakerTests`).
