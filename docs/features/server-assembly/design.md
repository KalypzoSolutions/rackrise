# Server-Zusammenbau

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Du stellst ein offenes Gehäuse auf die Werkbank und steckst Teile hinein: Board, CPU, RAM, Platten, Netzteil, Netzwerkkarte. Jedes Teil hat Werte und einen Zustand. Ein fertiger Server ist die Summe seiner Teile, und du kannst jedes Teil jederzeit wieder ausbauen, um es zu tauschen, zu reparieren oder weiterzuverkaufen. Dient Pillar 2 (Hände an der Hardware) und Pillar 1 (vom Schrott nach oben). Zusammengebaut wird wie in echt, mit Schrauben und Kabeln, und der fertige Server wird von Hand ins Regal getragen und angeschlossen (D-015, D-016).

## Rules
1. Ein Server braucht genau: 1 Gehäuse, 1 Mainboard, 1–2 CPUs (je nach Board-Sockeln), mindestens 1 RAM-Riegel, mindestens 1 Platte, 1 Netzteil. Netzwerkkarte optional (Board hat 1 × 1 Gbit onboard).
2. Teile passen nur, wenn sie kompatibel sind: CPU-Sockel = Board-Sockel, RAM-Generation = Board-Generation, Formfaktor des Boards passt ins Gehäuse, Platten-Schächte und RAM-Slots sind begrenzt. Inkompatible Teile lassen sich nicht einsetzen; ein Hinweis sagt, warum.
3. Einbauen: An der Werkbank wechselt die Kamera in eine feste Nahansicht (D-004). Teil aus dem Inventar nehmen, auf den leuchtenden Steckplatz ziehen, kurze Einbau-Animation (siehe Numbers). Ein- und Ausbauen nur bei ausgeschaltetem Server; Ausnahme: Platten in Hot-Swap-Schächten (nur bessere Gehäuse). Ein Board lässt sich erst ausbauen, wenn CPU, RAM und Netzwerkkarte runter sind; ein Gehäuse erst, wenn es leer ist.
4. Netzteil-Leistung muss ≥ Summe der Teile-Verbrauchswerte unter Last sein. Ist sie zu klein, startet der Server, stürzt aber unter Last ab.
5. Der Server-Wert für Kunden ergibt sich aus den Teilen: Kerne (Summe), RAM (Summe GB), Speicher (Summe TB, abhängig vom RAID-Modus in der [Konsole](../terminal/design.md)), Netz (beste NIC).
6. Ein fertiger Server muss ins Regal getragen (Regel 12), mit Strom und Netz verbunden, eingeschaltet und per Konsole installiert werden, bevor er Kunden bedienen kann.
6a. Ohne RAID 1 (Modus „single“) sind beim Ausbau einer Platte alle Daten weg: System und Dienste müssen neu installiert werden. Mit RAID 1 darf eine Platte raus.
7. Jedes Teil hat einen Zustand 0–100 %. Der schlechteste Zustand bestimmt die Ausfallwahrscheinlichkeit (Detail: Feature „Verschleiß & Wartung“).
8. Ab Stufe „Gewerbehalle“ gibt es Bauvorlagen: einen gebauten Server als Vorlage speichern und mit einem Klick nachbauen, wenn die Teile auf Lager sind.
9. **Schritte wie in echt** (D-015). In der Nahansicht leuchtet immer, was als Nächstes dran sein kann. Jede Schraube, jeder Hebel und jedes Kabel ist ein Klick oder ein Ziehen:
   - **Gehäuse:** 2 Rändelschrauben hinten lösen, Seitenteil abnehmen.
   - **Mainboard:** I/O-Blende einsetzen, Board auf die Abstandshalter legen, festschrauben (4–6 Schrauben je nach Formfaktor).
   - **CPU:** Sockelhebel öffnen, CPU mit der Markierung richtig herum einsetzen, Hebel schließen, Wärmeleitpaste auftragen, Kühler aufsetzen und mit 4 Schrauben festziehen, Lüfterkabel an `CPU_FAN`.
   - **RAM:** Halteclips öffnen, Riegel eindrücken, bis er einrastet. Keine Schrauben.
   - **Platten:** in den Schacht schieben, 4 Schrauben (Hot-Swap-Gehäuse: werkzeuglos im Schlitten), SATA-Datenkabel zum Board, SATA-Strom vom Netzteil.
   - **Netzteil:** einsetzen, 4 Schrauben hinten; 24-Pin-Stecker ans Board, 8-Pin-CPU-Strom ans Board.
   - **Netzwerkkarte:** Slotblech abschrauben, Karte in den Steckplatz, mit derselben Schraube festmachen.
   - **Frontpanel:** Kabel vom Einschaltknopf auf die zwei winzigen Pins (Gag: Beschriftung unlesbar klein, mit Lupe lesbar).
   - **Zumachen:** Seitenteil drauf, 2 Schrauben. Ohne Seitenteil läuft der Server, setzt aber schneller Staub an ([Verschleiß](../wear/design.md)).
   Ausbauen geht in umgekehrter Reihenfolge.
10. **Fehler zeigen sich erst beim Einschalten**, statt das Einbauen zu sperren. Nur Inkompatibles (Regel 2) und eine falsch herum gehaltene CPU passen gar nicht. Jeder Fehler hat ein klares Zeichen, damit man ihn ohne Handbuch findet (Pillar 4):

    | Vergessen | Was passiert | Hinweis |
    |---|---|---|
    | 24-Pin-Stecker | Server bleibt komplett tot | Kein Lüfter dreht |
    | 8-Pin-CPU-Strom | Lüfter drehen, Server startet nicht | 3 kurze Pieptöne |
    | Frontpanel-Kabel | Einschaltknopf tut nichts | Kalle: „Hast du den Knopf überhaupt angeschlossen?“ |
    | Lüfterkabel CPU | Nach 5 min Notabschaltung wegen Hitze | Wachhund: CPU-Temperatur steigt steil |
    | Wärmeleitpaste | CPU läuft 15 °C wärmer und drosselt (−20 % Leistung) | Wachhund zeigt hohe Temperatur |
    | SATA-Daten oder -Strom | Platte fehlt im System | `lsblk` zeigt sie nicht, RAID meldet „degraded“ |
    | Schrauben (Board, Platte, Netzteil) | Teil wackelt, Verschleiß doppelt so schnell | Klappern beim Tragen |
    | Board-Schrauben alle | Server startet, gelegentlich Absturz beim Tragen | „Irgendwas klappert.“ |

    An der Werkbank gibt es dazu die **Sichtprüfung** (Taste F): Für 2 s leuchten alle offenen Stecker und fehlenden Schrauben auf.
11. **Werkzeug und Schrauben:** Die Schraubendose auf der Werkbank wird nie leer; nach jedem Server bleibt eine Schraube übrig (Gag, keine Wirkung). Startwerkzeug ist der Schraubendreher von der Lochwand. Ein Akkuschrauber (Bitbasar/Blechbude) macht das Schrauben schneller. Ohne magnetisches Bit fällt ab und zu eine Schraube runter und rollt unter die Werkbank: 2 s Suchen, kein Schaden.
12. **Ins Regal tragen** (D-016): Ein zugeschraubter Server lässt sich an der Werkbank mit E aufheben. Die Ego-Arme tragen ihn vor dem Körper; man läuft langsamer und kann nichts anderes benutzen. Schaut man auf einen freien Regalplatz, leuchtet er auf; E schiebt den Server hinein. Mit G stellt man ihn auf den Boden. Aus dem Regal holen geht genauso, aber nur bei ausgeschaltetem Server.
13. **Anschließen:** Am Regalplatz zeigt E die Rückseite. Stromkabel zur Steckdosenleiste ziehen, Netzwerkkabel zu einem freien Port am Router ziehen, dann vorne den Einschaltknopf drücken. Steckdosenleiste und Router haben begrenzt Plätze (siehe Numbers), das ist der erste Grund für einen Switch und eine zweite Leiste. Die Leiste steckt in einer Wandsteckdose der Garage; alles hängt an derselben Sicherung ([Strom & Wärme](../power-heat/design.md)).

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
| Schraube Schraubendreher / Akkuschrauber | 0,6 / 0,2 [ASSUMPTION] | s pro Schraube | |
| Akkuschrauber | 35 [ASSUMPTION] | € | |
| Schraube fällt runter (ohne Magnet-Bit) | 5 [ASSUMPTION] | % pro Schraube | Witzig oder nervig? |
| Magnet-Bit | 4 [ASSUMPTION] | € | |
| Kabel stecken | 0,8 [ASSUMPTION] | s pro Kabel | |
| Erster Server von Hand | 2–3 [ASSUMPTION] | min | Spaß beim 1., Frust beim 10.? |
| Gehtempo beim Tragen | 60 | % | |
| Plätze Steckdosenleiste / Router | 6 / 4 | Stecker / LAN-Ports | |
| Sichtprüfung | 2 | s Leuchten | |
| Board-Schrauben ITX / mATX / ATX | 4 / 5 / 6 [ASSUMPTION] | Stück | |
| Steckdosenleiste (weitere) / Switch 8 Ports | 15 / 30 [ASSUMPTION] | € | |
| CPU-Lüfterkabel fehlt: Notaus nach | 300 [ASSUMPTION] | s Echtzeit | |
| Wärmeleitpaste fehlt | +15 °C, Leistung ×0,8 [ASSUMPTION] | — | |
| Lose Schraube / Gehäuse offen | Verschleiß ×2 / Staub ×1,5 [ASSUMPTION] | — | |

## Edge cases
- Teil fällt beim Ausbauen runter? Nein, kein Zufallsschaden beim Schrauben.
- Server mit Kunden darauf ausschalten: Warnung „3 Kunden betroffen“; Ausfallzeit zählt gegen deren SLA.
- Letzte Platte ausbauen: Daten weg, betroffene Kunden kündigen sofort (vorher deutliche Warnung).
- Inventar voll: Teile liegen sichtbar auf dem Boden der Garage.
- Server wird getragen, während die Energie auf 0 fällt ([Kaffee](../coffee/design.md) Regel 4): Er wird vorher automatisch auf den Boden gestellt.
- Server mit fehlenden Board-Schrauben wird getragen: kann beim Abstellen einmal neu starten müssen, kein Teileschaden.
- Ein Kabel wird an die falsche Buchse gezogen (z. B. SATA-Strom an die Lüfterbuchse): passt nicht, schnappt zurück.

## Open questions
- ~~Gibt es Kabel im Gehäuse?~~ Ja, entschieden mit D-015 (Regeln 9–10).
- Ab wie vielen Servern wird Schrauben lästig? Abhilfe: Akkuschrauber, Bauvorlagen (Regel 8) und später Personal. Im M2-Playtest messen.
- Kabelmanagement (Kabelbinder → bessere Kühlung, −2 °C)? Erst mit [Strom & Wärme](../power-heat/design.md).

## History
- 2026-12-08: designed.
- 2026-12-08: Werkbank-Nahansicht entschieden (D-004).
- 2026-12-08: Simulation gebaut (Regeln 1–6a); Ausbau-Reihenfolge und Datenverlust ohne RAID ergänzt.
- 2026-12-09: Schrauben und Kabel (Regeln 9–11, D-015), Tragen und Anschließen von Hand (Regeln 12–13, D-016).
- 2026-12-09: Regeln 9–13 gebaut (Schrauben, Kabel, Fehlerbilder, Werkbank-Nahansicht, Tragen, Regal, Steckdosenleiste und Router); Playtest offen.
