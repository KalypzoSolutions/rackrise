# Server-Zusammenbau

**Status:** in progress · **Updated:** 2026-12-08 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Du stellst ein offenes Gehäuse auf die Werkbank und steckst Teile hinein: Board, CPU, RAM, Platten, Netzteil, Netzwerkkarte. Jedes Teil hat Werte und einen Zustand. Ein fertiger Server ist die Summe seiner Teile, und du kannst jedes Teil jederzeit wieder ausbauen, um es zu tauschen, zu reparieren oder weiterzuverkaufen. Dient Pillar 2 (Hände an der Hardware) und Pillar 1 (vom Schrott nach oben).

## Rules
1. Ein Server braucht genau: 1 Gehäuse, 1 Mainboard, 1–2 CPUs (je nach Board-Sockeln), mindestens 1 RAM-Riegel, mindestens 1 Platte, 1 Netzteil. Netzwerkkarte optional (Board hat 1 × 1 Gbit onboard).
2. Teile passen nur, wenn sie kompatibel sind: CPU-Sockel = Board-Sockel, RAM-Generation = Board-Generation, Formfaktor des Boards passt ins Gehäuse, Platten-Schächte und RAM-Slots sind begrenzt. Inkompatible Teile lassen sich nicht einsetzen; ein Hinweis sagt, warum.
3. Einbauen: An der Werkbank wechselt die Kamera in eine feste Nahansicht (D-004). Teil aus dem Inventar nehmen, auf den leuchtenden Steckplatz ziehen, kurze Einbau-Animation (siehe Numbers). Ein- und Ausbauen nur bei ausgeschaltetem Server; Ausnahme: Platten in Hot-Swap-Schächten (nur bessere Gehäuse). Ein Board lässt sich erst ausbauen, wenn CPU, RAM und Netzwerkkarte runter sind; ein Gehäuse erst, wenn es leer ist.
4. Netzteil-Leistung muss ≥ Summe der Teile-Verbrauchswerte unter Last sein. Ist sie zu klein, startet der Server, stürzt aber unter Last ab.
5. Der Server-Wert für Kunden ergibt sich aus den Teilen: Kerne (Summe), RAM (Summe GB), Speicher (Summe TB, abhängig vom RAID-Modus in der [Konsole](../terminal/design.md)), Netz (beste NIC).
6. Ein fertiger Server muss eingeschaltet, mit Strom und Netz verbunden (Platz im Regal/Rack) und per Konsole installiert werden, bevor er Kunden bedienen kann.
6a. Ohne RAID 1 (Modus „single“) sind beim Ausbau einer Platte alle Daten weg: System und Dienste müssen neu installiert werden. Mit RAID 1 darf eine Platte raus.
7. Jedes Teil hat einen Zustand 0–100 %. Der schlechteste Zustand bestimmt die Ausfallwahrscheinlichkeit (Detail: Feature „Verschleiß & Wartung“).
8. Ab Stufe „Gewerbehalle“ gibt es Bauvorlagen: einen gebauten Server als Vorlage speichern und mit einem Klick nachbauen, wenn die Teile auf Lager sind.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Einbauzeit pro Teil | 1,5 [ASSUMPTION] | s | wirkt es befriedigend oder zäh? |
| Ausbauzeit pro Teil | 1,0 [ASSUMPTION] | s | |
| Startbudget | 800 [ASSUMPTION] | € | reicht es für genau 2 schwache Server? |
| Günstigster Komplett-Altserver (Markt) | 120–180 [ASSUMPTION] | € | |
| Typischer Gebraucht-Server Start | 4 Kerne, 16 GB, 2 × 500 GB, 180 W Last | — | |
| RAM-Slots / Platten-Schächte Startgehäuse | 4 / 2 [ASSUMPTION] | Stück | |
| Werkbank-Plätze Garage | 1 [ASSUMPTION] | Server gleichzeitig | |

## Edge cases
- Teil fällt beim Ausbauen runter? Nein, kein Zufallsschaden beim Schrauben.
- Server mit Kunden darauf ausschalten: Warnung „3 Kunden betroffen“; Ausfallzeit zählt gegen deren SLA.
- Letzte Platte ausbauen: Daten weg, betroffene Kunden kündigen sofort (vorher deutliche Warnung).
- Inventar voll: Teile liegen sichtbar auf dem Boden der Garage.

## Open questions
- [ASSUMPTION] Gibt es Kabel im Gehäuse (Strom-/SATA-Kabel)? Vorschlag: nein, zu fummelig.

## History
- 2026-12-08: designed.
- 2026-12-08: Werkbank-Nahansicht entschieden (D-004).
- 2026-12-08: Simulation gebaut (Regeln 1–6a); Ausbau-Reihenfolge und Datenverlust ohne RAID ergänzt.
