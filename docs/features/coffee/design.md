# Kaffee & Energie

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Der Spieler hat Energie. Kaffee füllt sie auf. Geht die Kaffeemaschine kaputt, wird alles zäh, bis man sie repariert oder eine neue kauft. Ein kleiner Kreislauf mit viel Humor (Pillar 5, D-007).

## Rules
1. Energie 0–100, Start 100. Sie sinkt in Echtzeit um 1 alle 10 Sekunden, solange das Spiel nicht pausiert ist.
2. **Kaffee:** Interaktion mit der Kaffeemaschine; 10 s Brühen (Animation, 1000 W, siehe [Strom & Wärme](../power-heat/design.md)), dann +35 Energie, Kosten 0,50 € (Bohnen). Mehr als 4 Tassen pro Spieltag: Zittern-Effekt (Kamera wackelt leicht) für 1 Spielstunde.
3. **Müde** (Energie < 30): Einbauen, Brühen und Konsolen-Jobs dauern 1,5 × so lang; Bildrand leicht dunkel; Gähnen.
4. **Eingeschlafen** (Energie 0): Bild wird schwarz, das Spiel springt 0,25 Spieltag vor (Server laufen weiter), Energie danach 60. Kalle schreibt „Alter, du hast auf der Tastatur geschlafen. Da steht jetzt 400-mal j.“ Freiwillig und erholsamer schläft man am Schlafplatz ([Schlafen](../sleep/design.md)).
5. **Defekt:** Bei jeder Tasse 3 % Chance, dass die Maschine kaputt geht (Rauchwölkchen). Reparatur 30 € (Klick, 20 s Fummelei) oder neue Maschine 60 € im Bitbasar.
6. Ohne funktionierende Maschine: Energie sinkt doppelt so schnell („Entzug“), bis repariert.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Energie-Abbau | 1 pro 10 [ASSUMPTION] | Sekunden Echtzeit | Muss man alle 4–5 min Kaffee holen? Nervig oder charmant? |
| Kaffee | +35, 0,50 € | Energie, € | |
| Müde-Schwelle | 30 | Energie | |
| Müde-Faktor | 1,5 | × Dauer | |
| Schlaf-Sprung | 0,25 | Spieltag | |
| Defekt-Chance | 3 [ASSUMPTION] | % pro Tasse | |
| Reparatur / neu | 30 / 60 [ASSUMPTION] | € | |

## Edge cases
- Kaffee kochen löst die Sicherung aus: Kaffee ist trotzdem fertig („Prioritäten.“).
- Energie 0 während eines Konsolen-Jobs: Job läuft im Schlaf weiter und ist beim Aufwachen fertig.

## History
- 2026-12-08: idea (D-007), dann designed.
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
