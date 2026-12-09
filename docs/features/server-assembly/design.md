# Server-Zusammenbau

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Du stellst ein offenes Gehäuse auf die Werkbank und steckst Teile hinein: Board, CPU, RAM, Platten, Netzteil, Netzwerkkarte. Jedes Teil hat Werte und einen Zustand. Ein fertiger Server ist die Summe seiner Teile, und du kannst jedes Teil jederzeit wieder ausbauen, um es zu tauschen, zu reparieren oder weiterzuverkaufen. Dient Pillar 2 (Hände an der Hardware) und Pillar 1 (vom Schrott nach oben). Zusammengebaut wird wie in echt, mit Schrauben und Kabeln, und der fertige Server wird von Hand irgendwo im Raum aufgestellt und mit echten Kabeln angeschlossen (D-015, D-016, D-018, D-019).

## Rules
1. Ein Server braucht genau: 1 Gehäuse, 1 Mainboard, 1–2 CPUs (je nach Board-Sockeln), mindestens 1 RAM-Riegel, mindestens 1 Platte, 1 Netzteil. Netzwerkkarte optional (Board hat 1 × 1 Gbit onboard).
2. Teile passen nur, wenn sie kompatibel sind: CPU-Sockel = Board-Sockel, RAM-Generation = Board-Generation, Formfaktor des Boards passt ins Gehäuse, Platten-Schächte und RAM-Slots sind begrenzt. Inkompatible Teile lassen sich nicht einsetzen; ein Hinweis sagt, warum.
3. Einbauen: An der Werkbank wechselt die Kamera in die Nahansicht (D-004), in der man zoomen, sich umschauen und den Server drehen kann (Regel 14, D-023). Teil aus dem Inventar nehmen, auf den leuchtenden Steckplatz ziehen, kurze Einbau-Animation (siehe Numbers). Ein- und Ausbauen nur bei ausgeschaltetem Server; Ausnahme: Platten in Hot-Swap-Schächten (nur bessere Gehäuse). Ein Board lässt sich erst ausbauen, wenn CPU, RAM und Netzwerkkarte runter sind; ein Gehäuse erst, wenn es leer ist.
4. Netzteil-Leistung muss ≥ Summe der Teile-Verbrauchswerte unter Last sein. Ist sie zu klein, startet der Server, stürzt aber unter Last ab.
5. Der Server-Wert für Kunden ergibt sich aus den Teilen: Kerne (Summe), RAM (Summe GB), Speicher (Summe TB, abhängig vom RAID-Modus in der [Konsole](../terminal/design.md)), Netz (beste NIC).
6. Ein fertiger Server muss irgendwo im Raum abgestellt (Regel 12), mit Strom und Netz verkabelt (Regel 13), eingeschaltet und per Konsole installiert werden, bevor er Kunden bedienen kann.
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
12. **Tragen und frei aufstellen** (D-016, D-018): Ein Server lässt sich an der Werkbank mit E aufheben, auch offen oder halb gebaut (UX-Update): So kann man ihn zur Seite stellen und den nächsten anfangen. Weiterbauen an Board, CPU, Netzteil und NIC geht nur an der Werkbank (Regel 14), einschalten erst, wenn er fertig ist; offen abgestellt sieht man das Innenleben. Die Ego-Arme tragen ihn vor dem Körper; man läuft langsamer und kann nichts anderes benutzen. Abstellen geht **überall im Raum**: auf dem Boden, auf der Werkbank, auf einem Tisch, im Regal. Beim Tragen zeigt ein durchsichtiger Umriss, wo der Server landet; Mausrad dreht ihn in 15°-Schritten, G stellt ab (ins Regal weiter mit E am Regal). Der Umriss ist rot, wenn der Platz belegt ist (Kollision mit Wand, Möbel, anderem Server), die Fläche nicht eben ist oder er auf dem Boden im Laufweg stünde (Mitte vom Tor bis zur Rückwand, vor Werkbank und Stuhl). E an einem frei stehenden Server öffnet seine Rückseite (Kabel, Einschalten, Aufheben). Im Regal rastet er weiterhin auf `shelf_slot_*` ein, nötig ist das Regal aber nicht. **Der Ort hat keinen Einfluss auf die Funktion:** ein Server auf dem Boden läuft genauso wie im Regal (Pillar 4). Ein laufender Server lässt sich nicht hochheben; erst ausschalten.
13. **Anschließen mit echten Kabeln** (D-019): E an einem abgestellten Server zeigt seine Rückseite mit Netzteil-Buchse und Netzwerk-Port (Kamera schwenkt hinter den Server, wie die Werkbank-Nahansicht). Anschließen geht so:
    - Kabel nehmen: Klick auf die Buchse am Server hängt ein Kabelende an die Hand (Strom: schwarzes Kaltgerätekabel, Netz: blaues LAN-Kabel).
    - Durch den Raum gehen: Das Kabel rollt sich hinter einem ab und liegt als sichtbare, leicht durchhängende Leitung auf dem Boden (Physik-Kurve, Comic-Wellen, D-008).
    - Einstecken: An Steckdosenleiste, Wandsteckdose, Router oder Switch leuchten freie Plätze auf; Klick steckt ein. Das Kabel bleibt im Raum liegen und folgt dem Weg, den man gelaufen ist (vereinfacht zu wenigen Stützpunkten).
    - Abziehen: Klick auf einen Stecker zieht ihn; das Kabel bleibt am Server hängen (liegt lose auf seinem alten Weg) und lässt sich neu verlegen. Abziehen eines laufenden Servers ist ein Ausfall (Warnung vorher). Erst beim Aufheben des Servers kommt das Kabel mit.
    - Neu verlegen: Ein steckendes Kabel lässt sich neu verlegen, ohne es abzuziehen („Neu verlegen“ im Fenster): man geht den neuen Weg ab, E am alten Platz ist fertig (kein Ausfall), E an einem freien Platz steckt um (Strom eines laufenden Servers umstecken = Ausfall). G bricht ab, der alte Weg bleibt.
    - Ordnen (optional, nur Optik): Mit dem Kabel in der Hand clipst E es an die Wand oder Decke, auf die man schaut (Kabelkanäle hängen an Wand und Decke; das Tor nimmt keine Clips). Unter einem Wand-Clip läuft das Kabel senkrecht hoch, zwischen zwei Clips an derselben Wand an ihr entlang. Clipst man neben einen vorhandenen Clip (≤ 10 cm), kommt das Kabel in denselben und ein Kabelbinder bündelt sie. Keine Wirkung auf Funktion, nur auf Kalles Kommentare („Ordentlich! Fast wie ein echtes Rechenzentrum.“).
    - Kabellänge: Jedes Kabel ist lang genug für die ganze Garage (keine Längen kaufen) [ASSUMPTION]. Über Kabel kann man laufen, man stolpert nicht.

    Steckdosenleiste, Router und Switches sind eigene Geräte, die man wie Server tragen und frei aufstellen kann; auch sie hängen per Kabel an der Wand bzw. am Router. Genauer (gebaut in Phase 15):
    - Die Garage hat 3 Wandsteckdosen (Tor, Werkbank, Regal). Server und Leisten dürfen direkt in die Wand.
    - Eine Leiste hat nur Strom, wenn ihr Kabel in der Wand oder in einer Leiste mit Strom steckt (Leiste in Leiste geht, Kalle kommentiert). Zieht man sie, gehen alle Server daran hart aus.
    - Ein Switch hat nur Netz, wenn sein Kabel im Router oder in einem verbundenen Switch steckt; er belegt dort einen Port. Kreise sind nicht möglich.
    - Neu gekaufte Leisten und Switches kommen ausgesteckt neben dem Tor an.
    - E an Leiste, Router oder Switch öffnet ein kleines Fenster: belegte Plätze, eigenes Kabel nehmen oder ziehen, aufheben.
    - Steht ein Server frei im Raum, schwenkt die Kamera beim Öffnen hinter ihn. Sie haben begrenzt Plätze (siehe Numbers), das ist der erste Grund für einen Switch und eine zweite Leiste. Alles hängt an derselben Sicherung ([Strom & Wärme](../power-heat/design.md)). Danach vorne den Einschaltknopf drücken.

14. **Nahansicht mit Zoom, Umschauen und Drehen** (D-023, ersetzt die feste Kamera aus D-004). Gilt an der Werkbank und beim Warten direkt am Aufstellort:
    - **Umschauen:** Rechte Maustaste halten und Maus bewegen: Die Kamera kreist um den Server (oben/unten begrenzt, nie durch die Tischplatte). Ohne gedrückte Taste bleibt die Maus frei zum Klicken und Ziehen.
    - **Zoomen:** Mausrad zoomt stufenlos zum Punkt unter dem Mauszeiger, vom ganzen Server bis ganz nah an einen Steckplatz (Pins, Beschriftung, Frontpanel-Pins lesbar ohne Lupe-Gag-Zwang). Doppelklick auf ein Bauteil fährt weich heran und rahmt es ein; Doppelklick ins Leere fährt zurück.
    - **Verschieben:** Mittlere Maustaste halten oder Leertaste + Maus verschiebt den Blickpunkt.
    - **Server drehen:** A/D dreht den Server in 90°-Schritten um die senkrechte Achse (Vorderseite, Seite, Rückseite), W/S kippt ihn auf die Seite bzw. wieder hoch, damit man von oben ins offene Gehäuse schaut. Drehen ist animiert (0,3 s, leichtes Nachfedern, D-008). Q/E dreht stufenlos, solange gedrückt.
    - **Zurücksetzen:** R stellt Kamera und Server auf die Standardansicht (Lösen/Festmachen umschalten liegt deshalb auf L). Tab springt zum nächsten leuchtenden Schritt (Regel 9) und richtet Kamera und Server passend aus, für alle, die nicht selbst suchen wollen (Pillar 4).
    - **Warten am Aufstellort:** Ein ausgeschalteter Server muss für Wartung nicht zur Werkbank. „Aufschrauben“ im Fenster eines abgestellten Servers (E am Server oder am Regal) öffnet dieselbe Nahansicht vor Ort: Seitenteil ab, Platte tauschen, RAM nachstecken, entstauben ([Verschleiß](../wear/design.md)). Platten in Hot-Swap-Schächten gehen auch im laufenden Betrieb. Die Werkbank bleibt nötig für den Erstaufbau und für Board, CPU, Netzteil und Netzwerkkarte [ASSUMPTION].
    - **Hilfen:** Kleine Tastenleiste unten zeigt die Steuerung (ausblendbar). Teile, die verdeckt sind, werden beim Darüberfahren durchsichtig umrissen. Maus-Empfindlichkeit und „Y umkehren“ aus den Einstellungen gelten auch hier.

15. **Stapeln** (D-029): Server, Switches, Router und Steckdosenleisten lassen sich aufeinanderstellen, auch frei im Raum.
    - Beim Tragen rastet der Umriss auch auf der Oberseite eines abgestellten Geräts ein (Mausrad dreht weiter in 15°-Schritten). Grün, wenn mindestens 70 % der Grundfläche aufliegen und das untere Gerät das obere tragen kann; sonst rot mit Grund.
    - **Tragfähigkeit nach Gewichtsklasse:** leicht (Desktop-Router, Desktop-Switch, Leiste), mittel (19″-Geräte, Tower-Server), schwer (Rack-Server ab 2 HE). Auf ein Gerät passt nur Gleiches oder Leichteres („Der Switch ist doch kein Hocker.“).
    - **Höhe:** höchstens 4 Ebenen und Oberkante höchstens 1,9 m. Ab der 4. Ebene wackelt der Stapel beim Vorbeilaufen leicht (nur Optik). Kalle: „Server-Jenga. Mutig.“
    - **Abheben:** Nur das oberste Gerät eines Stapels lässt sich aufheben. Unten ziehen geht nicht („Erst den Turm abbauen.“). Kabel bleiben stecken und ziehen mit (Regel 13).
    - **Wärme:** Ein laufender Server, auf dem ein anderes laufendes Gerät steht, wird wärmer: Verschleiß seiner Lüfter und Netzteile × 1,2 (Stapel-Wärme). Desktop-Router und -Switches zählen nicht. Platz sparen kostet also ein bisschen Haltbarkeit.
    - **Warten am Aufstellort** (Regel 14) geht auch im Stapel: Seitenteil, Platten und RAM sind von der Seite erreichbar. Fürs Zerlegen an der Werkbank muss er oben liegen.
    - Funktion bleibt ortsunabhängig (Regel 12, Pillar 4): Ein Gerät im Stapel läuft wie jedes andere.
    - Im Regal gilt das auch: Auf einem Regalplatz kann ein flaches Gerät (Switch, Router, 19″) auf einem Server liegen.
16. **Lagerregal** (Lager-Update): In der Ecke rechts vorn steht ein zweites, verzinktes Regal (Modell `storage_shelf`). E öffnet das Lager: eingelagerte Server und alle Teile nach Kisten, mit Zustand, Schrotti-Wert und „Verkaufen“. Was drin ist, sieht man: bis zu 3 echte Teile liegen verkleinert in jeder Kiste, ein Umzugskarton mit Inhalt steht offen und die Teile schauen oben heraus.
    - **Server einlagern:** E mit einem getragenen Server stellt ihn auf einen der 6 Plätze der unteren Böden, auch offen oder unfertig. Dort ist er aus und ohne Kabel; „Herausnehmen“ gibt ihn wieder in die Arme. Server mit laufenden Kunden lassen sich nicht einlagern; eingelagerte Server melden im Wachhund keinen Ausfall.
    - **Teile:** liegen nach Art in Kisten: Gehäuse, Mainboards und Netzteile in Umzugskartons (oberster Boden), CPU, RAM, Platten und Netzwerkkarten in Kleinteilekisten. Jede Kiste zeigt Art und Anzahl. Startteile und Lieferungen landen hier; der Karton vor dem Tor bleibt Optik.
17. **Ausschlachten mit einem Klick** (Lager-Update): Im Werkbank-Fenster steht jedes ausbaubare Teil mit Schrotti-Wert. Ein Klick löst Seitenteil, Stecker und Schrauben und baut das Teil aus, samt allem, was vorher raus muss (Board: CPU, RAM, Netzwerkkarte). „Alles ausbauen“ zerlegt den ganzen Server. Es dauert so lange wie die Einzelschritte zusammen. Am Aufstellort geht das nur mit Teilen aus Regel 14. Ist der Server fertig oder „Lösen“ an, steht der Ausbau oben im Fenster.
## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Plätze für Server im Lagerregal | 6 [ASSUMPTION] | Server | Reicht das? |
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
| Wandsteckdosen Garage | 3 | Stück | reicht das für Leisten plus Klimagerät später? |
| Abstand der Kabel-Stützpunkte | 0,5 (höchstens 40 Punkte) | m | |
| Drehen beim Abstellen | 15 | ° pro Mausrad-Raste | |
| Kabel-Stützpunkte beim Verlegen | alle 0,5 [ASSUMPTION] | m gelaufener Weg | Sieht das Kabel natürlich aus? |
| Kabellänge | unbegrenzt in der Garage [ASSUMPTION] | m | Fehlt der Reiz von Kabellängen? |
| Sichtprüfung | 2 | s Leuchten | |
| Zoom Nahansicht | 0,08–1,2 [ASSUMPTION] | m Abstand zum Ziel | Kommt man nah genug an die Frontpanel-Pins? |
| Umschauen senkrecht | −10 bis 85 [ASSUMPTION] | ° | |
| Server drehen (A/D, W/S) | 90 / 0,3 | ° pro Druck / s Animation | |
| Stufenlos drehen (Q/E) | 120 [ASSUMPTION] | ° pro s | |
| Kamerafahrt bei Doppelklick / Tab | 0,4 | s | |
| Board-Schrauben ITX / mATX / ATX | 4 / 5 / 6 [ASSUMPTION] | Stück | |
| Steckdosenleiste (weitere) / Switch 8 Ports | 15 / 30 [ASSUMPTION] | € | |
| CPU-Lüfterkabel fehlt: Notaus nach | 300 [ASSUMPTION] | s Echtzeit | |
| Wärmeleitpaste fehlt | +15 °C, Leistung ×0,8 [ASSUMPTION] | — | |
| Lose Schraube / Gehäuse offen | Verschleiß ×2 / Staub ×1,5 [ASSUMPTION] | — | |
| Stapel: Auflage mindestens / Ebenen / Höhe | 70 % / 4 / 1,9 m [ASSUMPTION] | — | Zu streng? Will man höher stapeln? |
| Stapel-Wärme (laufendes Gerät obendrauf) | Verschleiß Lüfter und Netzteil × 1,2 [ASSUMPTION] | — | Merkt man das? |

## Edge cases
- Teil fällt beim Ausbauen runter? Nein, kein Zufallsschaden beim Schrauben.
- Server mit Kunden darauf ausschalten: Warnung „3 Kunden betroffen“; Ausfallzeit zählt gegen deren SLA.
- Letzte Platte ausbauen: Daten weg, betroffene Kunden kündigen sofort (vorher deutliche Warnung).
- Inventar voll: Teile liegen sichtbar auf dem Boden der Garage.
- Server wird getragen, während die Energie auf 0 fällt ([Kaffee](../coffee/design.md) Regel 4): Er wird vorher automatisch auf den Boden gestellt.
- Server mit fehlenden Board-Schrauben wird getragen: kann beim Abstellen einmal neu starten müssen, kein Teileschaden.
- Ein Kabel wird an die falsche Buchse gezogen (z. B. SATA-Strom an die Lüfterbuchse): passt nicht, schnappt zurück.
- Server steht mitten im Weg: erlaubt; man läuft drumherum. Die Spielfigur kann nicht eingesperrt werden (Abstellen wird rot, wenn der Weg zu Tür oder Werkbank ganz zu wäre).
- Ein verkabelter, ausgeschalteter Server wird hochgehoben: Kabel ziehen sich automatisch ab und bleiben am Server hängen.
- Man trägt ein Kabelende und drückt Esc oder G: Das Ende fällt auf den Boden und kann später wieder aufgenommen werden.
- Alter Spielstand mit Servern im Regal: Server bleiben dort, ihre Kabel werden als gerade Leitung zur Steckdosenleiste und zum Router erzeugt.

## Open questions
- ~~Gibt es Kabel im Gehäuse?~~ Ja, entschieden mit D-015 (Regeln 9–10).
- Ab wie vielen Servern wird Schrauben lästig? Abhilfe: Akkuschrauber, Bauvorlagen (Regel 8) und später Personal. Im M2-Playtest messen.
- Kabelmanagement (Kabelbinder → bessere Kühlung, −2 °C)? Vorerst nur Optik (Regel 13, D-019); Wirkung später prüfen.

## History
- 2026-12-08: designed.
- 2026-12-08: Werkbank-Nahansicht entschieden (D-004).
- 2026-12-08: Simulation gebaut (Regeln 1–6a); Ausbau-Reihenfolge und Datenverlust ohne RAID ergänzt.
- 2026-12-09: Schrauben und Kabel (Regeln 9–11, D-015), Tragen und Anschließen von Hand (Regeln 12–13, D-016).
- 2026-12-09: Regeln 9–13 gebaut (Schrauben, Kabel, Fehlerbilder, Werkbank-Nahansicht, Tragen, Regal, Steckdosenleiste und Router); Playtest offen.
- 2026-12-09: Nahansicht mit Zoom, Umschauen per Maus, Server drehen per Tasten und Warten am Aufstellort (Regel 14, D-023).
- 2026-12-09: Server frei im Raum aufstellen, Ort ohne Einfluss auf Funktion (Regel 12, D-018); Kabel als sichtbare Leitungen durch den Raum verlegen (Regel 13, D-019).
- 2026-12-09: Kabel gebaut (Phase 15): Platz je Stecker, Verlauf als Stützpunkte, Leisten an der Wand, Switches am Router, Rückseiten-Ansicht. Clips, Kabelbinder und eigene Stecker-Modelle fehlen noch.
- 2026-12-09: Stapeln von Servern und Netzwerkgeräten (Regel 15, D-029).
- 2026-12-09: Kabel fertig (Phase 15): Clips an Wand und Decke, Kabelbinder beim Bündeln, Neu-Verlegen ohne Abziehen, abgezogene Kabel bleiben am Server hängen, Stecker-, Clip- und Kabelbinder-Modelle, Buchsen als Empties im Servermodell.
- 2026-12-09: Stapeln gebaut (Regel 15, Phase 24): Umriss rastet mittig auf `anchor_stack_top` ein, das Mausrad dreht relativ zum unteren Gerät; alle Gehäuse zählen vorerst als Tower (mittel, 0,22 × 0,50 × 0,48 m).
