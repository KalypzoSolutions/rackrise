# RackRise — Game Design Document

**Version:** 0.21 · **Updated:** 2026-12-09 · [Features](#feature-index) · [Decisions](#decisions) · [Change log](#change-log) · [Architecture](ARCHITECTURE.md)

## Summary
Du startest mit 800 € und einer leeren Garage. Auf dem Gebrauchtmarkt kaufst du billige Altteile, schraubst daraus deine ersten Server zusammen, richtest sie über eine vereinfachte Linux-Konsole ein und vermietest sie an die ersten Kunden. Mit dem Geld kommen bessere Hardware, mehr Kunden, eine eigene Spezialisierung (Root-Server, Webhosting, Game-Server, Backup …) und irgendwann der Umzug aus der Garage ins echte Rechenzentrum. Defekte Platten, Hitze und Stromlimits halten dich auf Trab, Monitoring hilft dir, Probleme vor den Kunden zu sehen. Es gibt kein festes Ende: Ziel ist das eigene Rechenzentrum mit Ruf und Gewinn.

| | |
|---|---|
| Genre and camera | 3D-Aufbau- und Management-Simulation; Ego-Perspektive in der Halle, an der Werkbank und beim Warten Nahansicht zum Schrauben mit Zoom, Umschauen per Maus und Drehen des Servers per Tasten (D-004, D-023), am Admin-PC fährt die Kamera auf den Monitor und der PC läuft im Vollbild wie ein echter Rechner (D-013) |
| Audience | Technik-Interessierte ab ca. 14, Gelegenheits- bis Mittelspieler; Vorwissen nicht nötig [ASSUMPTION] |
| Platforms and input | PC (Windows, Linux), Maus + Tastatur; alles Wichtige geht allein mit den Maustasten, die Tastatur ist Abkürzung (D-024) [ASSUMPTION] |
| Session | 30–90 min pro Sitzung; Garage → Rechenzentrum in ca. 15–25 h [ASSUMPTION] |
| Engine | Godot 4 + C#, Simulation als eigenes C#-Projekt ohne Engine, siehe D-001 |
| Scope | Hobbyprojekt mit KI-Unterstützung, erst spielbarer Prototyp (M1–M2), kein Termin |
| References | Homelab-Szene (der Garagen-Start), Aufbau-Tycoons (Wachstum, Spezialisierung), PC-Bau-Simulatoren (Teile einbauen) — nur Genre-Ideen, nichts übernommen |

## Pillars
1. **Vom Schrott zum Rechenzentrum.** Der Aufstieg muss sich verdient anfühlen: Anfangs ist alles gebraucht, laut und wackelig. Jede neue Stufe (Halle, Hardware, Kundensegment) ändert spürbar, wie du spielst. Kein Startkapital-Shortcut.
2. **Hände an der Hardware.** Server sind keine Icons, sondern Kisten aus Teilen, die du einbaust, tauschst und reparierst. Später wird das automatisierbar, aber nie unsichtbar.
3. **Konsole lohnt sich, ist aber kein Zwang.** Alles Wichtige geht auch per Klick, aber die Konsole ist schneller, zeigt mehr und schaltet Automatisierung frei. Befehle ähneln echtem Linux, sind aber vereinfacht. Wer spielt, lernt nebenbei echte Grundlagen.
4. **Spaß vor Realismus.** Wenn Realismus nervt (Kabelsalat in jedem Detail, echte Netzwerkkonfiguration), wird vereinfacht. Ein Problem muss lösbar sein, ohne ein Handbuch zu lesen.
5. **Nerd-Humor überall.** Das Spiel nimmt die IT-Welt liebevoll auf die Schippe: Eastereggs, ITler-Witze, Kaffee-Abhängigkeit, Blinzeln ins Sonnenlicht. Humor darf nie den Fortschritt blockieren und muss auch ohne IT-Wissen schmunzeln lassen.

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
| Server-Zusammenbau | in progress | MVP | Server aus Gehäuse, Board, CPU, RAM, Platten, Netzteil, NIC zusammenbauen, wie in echt mit Schrauben und Kabeln (D-015); fertigen Server von Hand tragen, frei im Raum aufstellen (Ort egal, D-018) und mit sichtbaren Kabeln durch den Raum anschließen (D-016, D-019) | [design](features/server-assembly/design.md) |
| Konsole | in progress | MVP | Vereinfachte Linux-Konsole mit ssh, top, df, systemctl, smartctl …; Klick-Alternative für das Wichtigste | [design](features/terminal/design.md) |
| Kunden & Aufträge | in progress | MVP | Anfragen mit Ressourcenbedarf, Preis und SLA; tägliche Abrechnung, Wochenbericht; Auftragsübersicht, Umziehen, Kündigen (D-031); Ruf steigt oder fällt | [design](features/customers/design.md) |
| Admin-PC-Desktop | in progress | MVP | Der Admin-PC zeigt einen eigenen, hübschen Desktop im Stil von Windows bzw. Linux („Garagix Desktop“): Taskleiste, Startmenü, Fenster für Konsole, Postfach, Monitoring, Browser mit Titelleiste, verschieben, Größe ändern, minimieren. Im Vollbild mit eigener Maus, Tastenkürzeln, Hochfahren und Herunterfahren (D-013). Wer echt mehrere Monitore hat, kann jedes Fenster aus dem Spiel herausziehen und als eigenes Fenster auf jeden physischen Bildschirm legen, egal wie viele es sind (D-010). Überarbeitung mit Übersicht und weniger Klicks (D-021); bedient sich wie ein gewohnter Windows-PC, mit Dateien, Editor, Rechner und Task-Manager (D-028) | [design](features/admin-desktop/design.md) |
| Gebrauchtmarkt | in progress | MVP | Kleinanzeigen-Seite `bitbasar.gx` im Browser mit wechselnden Angeboten, Zustand, Filtern und Feilschen per Chat; Händler-Shop mit Neuware; vereinfachter Einkauf mit „Passt zu“-Filter und Bausätzen (D-020); großer Marktplatz wie ein echter Online-Flohmarkt mit ca. 150 Inseraten, Auktionen und Zukunfts-Hardware, eigene Warenkörbe je Shop mit Versandarten (D-025) | [design](features/used-market/design.md) |
| Steuerung | in progress | MVP | Aktionen statt fester Tasten, frei belegbar; Linksklick macht, Rechtsklick-Kreismenü, Daumentasten zurück, Klick-zum-Laufen, Ziehen grün/rot (D-024) | [design](features/controls/design.md) |
| Bank | designed | MVP | `sparschwein.gx`: Umsätze, Tagesabrechnungen, Kredite nach Ruf mit täglichen Raten, Dispozinsen, Mahnungen (D-031) | [design](features/bank/design.md) |
| Browser „Surfbrett“ | in progress | MVP | Browser am Admin-PC mit einem erfundenen Internet: Bitbasar, Blechbude, Bank, Jobbörse, Hersteller-Datenblätter, Lexikon, Wetter als Webseiten mit Adressen und Links (D-014) | [design](features/browser/design.md) |
| Hardware-Katalog | designed | MVP | 12 fiktive Hersteller mit Logos (Taktwerk, Silibär, Saftladen …); CPUs in Leistungsklassen über Generationen: Start mit altem Consumer-Kram, ab Mid-Game Enterprise (Leasing-Rückläufer, später Neuware) | [design](features/hardware-catalog/design.md) |
| Strom & Wärme | in progress | MVP | Jeder Server zieht Watt und erzeugt Wärme; Garage hat eine 16-A-Sicherung und keine Klimaanlage | [design](features/power-heat/design.md) |
| Verschleiß & Wartung | in progress | MVP | Teile altern, Platten fallen aus, Lüfter werden laut; Ersatzteile lagern und tauschen | [design](features/wear/design.md) |
| Monitoring | in progress | MVP | Dashboard und Alarme für Last, Temperatur, Plattenzustand, Erreichbarkeit; erst per Hand, dann als installierbarer Dienst | [design](features/monitoring/design.md) |
| Tutorial-Kumpel | in progress | MVP | Chat-Nachrichten eines erfahrenen Freundes führen durch die ersten Schritte und erklären Befehle | [design](features/buddy/design.md) |
| Grafik & Umgebung | designed | MVP | Volle Bildauflösung, feinere Modelle, Schatten der ganzen Spielfigur, Vorstadtstraße mit Häusern vor dem Garagentor (D-022); Überarbeitung mit eigenem Haus, Details, Spiegelungen und Server-Licht (D-026) | [design](features/graphics/design.md) |
| Netzwerk-Verwaltung | designed | M2.5 | Weboberflächen für Router und gemanagte Switches über ihre IP, zentrale „Schaltzentrale“ auf einem Server für alle Server und Netzwerkgeräte (Kunden, Auto-Neustart, RAID, VLANs, Firewall), DNS auf Server oder Router (D-030) | [design](features/network-admin/design.md) |
| Mehrspieler (Koop) | designed | M-Koop | 2–4 Freunde führen zusammen eine Garagen-Firma: gemeinsame Kasse und Server, jeder mit eigener Figur, Energie und Konsole; Host mit Spielstand, Beitritt per Adresse (D-032) | [design](features/multiplayer/design.md) |
| Spezialisierung | idea | later | Geschäftsfelder freischalten: Root-Server, VPS, Webhosting, Game-Server, Backup-Speicher, Colocation | — |
| Standorte & Ausbau | idea | later | Garage → Keller/Lagerraum → Gewerbehalle → Rechenzentrum; je mehr Strom, Kühlung, Platz, Netz | — |
| Netzwerk & Racks | idea | later | Racks, Switches, Uplink-Bandbreite, Kabel stecken (vereinfacht) | — |
| Automatisierung | idea | later | Kleine Skripte/Cronjobs in der Konsole übernehmen Routinearbeit | — |
| Personal | idea | later | Techniker einstellen, die Wartung und Bereitstellung übernehmen | — |
| Schlafen | in progress | MVP | Schlafplatz in der Garage; Nacht im Zeitraffer überspringen, Server laufen weiter, kritische Alarme wecken (D-012) | [design](features/sleep/design.md) |
| Kaffee & Energie | in progress | MVP | Spieler hat Energie; Kaffee füllt sie auf. Ist die Kaffeemaschine kaputt, wird alles langsamer (Einbauen, Tippen-Animationen), bis man sie repariert oder eine neue kauft | [design](features/coffee/design.md) |
| Nebenjobs | changed — code pending | MVP | Wenn das Geld knapp wird: Minijobs, die man selbst spielt (D-033): Zeitung und Pakete austragen, Flyer verteilen auf der Straße; Nachbars PC und Omas WLAN in der Garage. Retten aus dem Dispo | [design](features/side-jobs/design.md) |
| Eastereggs & Witze | in progress | MVP | ITler-Witze in Kundenmails, Konsole und Ereignissen; versteckte Befehle; nach langer Zeit drinnen hält sich die Spielfigur draußen geblendet die Hand vor die Augen | [design](features/easter-eggs/design.md) |
| Ereignisse | idea | later | Hitzewelle, Stromausfall, DDoS, Großkunde, Nachbar beschwert sich über Lärm | — |

## Milestones
1. **M1, Greybox Garage:** Server-Zusammenbau, Konsole (Grundbefehle), ein fester Kunde · done when: man kann aus Teilen einen Server bauen, ihn per Konsole einrichten und sieht in der Woche darauf Geld eingehen.
2. **M2, Spielbare Garage:** Gebrauchtmarkt, Kunden & Aufträge komplett, Strom & Wärme, Verschleiß & Wartung, Monitoring, Tutorial-Kumpel, Kaffee & Energie, Nebenjobs, erste Eastereggs · done when: ein neuer Spieler kommt ohne Hilfe von 800 € auf 5 laufende Server und erlebt mindestens einen Plattenausfall.
3. **M3, Erster Umzug:** Standorte & Ausbau (Keller/Lagerraum), Spezialisierung (2 Felder) · done when: der Umzug ist ein klar spürbarer Fortschritt.
4. **M-Koop, Zu zweit in der Garage:** [Mehrspieler](features/multiplayer/design.md) Phasen 29–35 · done when: zwei Leute auf zwei Rechnern spielen einen Abend lang (3+ Spieltage) ohne sichtbaren Abgleich-Ruckler, teilen sich die Arbeit und wollen weiterspielen. Phase 29 (Befehls-Schicht) kann schon parallel zu M2.5 laufen.

## Direction
**Art:** Comic-Look im Stil französischer Zeichentrick-Kinderserien (Inspiration: „Angelo!“ auf Toggo), umgesetzt in 3D mit Toon-Shading: flache, kräftige Farben, dicke dunkle Umrisslinien, übertriebene Proportionen (große Köpfe und Hände, schiefe Regale, krumme Kabel), Squash-and-Stretch-Animationen, Comic-Effekte wie Schweißtropfen, Rauchwölkchen und Sternchen bei Ausfällen. Nur der Stil wird übernommen, keine Figuren, Designs oder Namen aus der Serie (D-003, D-008).

**Bildqualität und Welt (D-022):** Das Spiel rendert in voller Bildschirmauflösung mit Kantenglättung; Modelle haben mehr Polygone und feine Fasen, damit sie auch an der Werkbank aus der Nähe sauber wirken. Die Spielfigur hat einen unsichtbaren Ganzkörper, der Schatten wirft: man sieht an Boden und Wand die ganze Figur, nicht nur Arme. Durch das offene Tor sieht man eine schiefe Comic-Vorstadt mit Straße, Häusern, Bäumen und Himmel mit Tag und Nacht ([Grafik & Umgebung](features/graphics/design.md)).

**Admin-PC-Oberfläche:** Soll gut aussehen und sich wie ein echtes Betriebssystem anfühlen, angelehnt an Windows und Linux-Desktops, aber eigenständig und mit Comic-Note (eigene Icons, kein Logo echter Systeme, D-003). Fenster verhalten sich wie gewohnt (ziehen, Größe ändern, minimieren, schließen, Taskleiste). Mehrere physische Monitore: Jedes Fenster lässt sich aus dem Spielfenster lösen und auf einen beliebigen Bildschirm schieben; Anzahl und Anordnung der Bildschirme werden zur Laufzeit erkannt. Positionen werden gespeichert und beim nächsten Start wiederhergestellt; fehlt ein Bildschirm, landet das Fenster auf dem Hauptbildschirm. Wird überarbeitet (D-021): volle Auflösung, Startseite „Übersicht“, aufgeräumtes Layout, weniger Klicks.

**Oberfläche (UI):** Die gesamte Oberfläche wird überarbeitet und folgt einem Stil (D-017). In der Garage gibt es nur ein schlankes HUD (Uhr, Geld, Energie, Interaktions-Hinweis mit Tastensymbol), alles andere passiert an Geräten: am PC im Vollbild-Desktop, an der Werkbank in der Nahansicht, am Regal an der Rückseite. Pausemenü, Hinweise und Dialoge bekommen denselben Comic-Look wie die Modelle (dicke Ränder, kräftige Farben, eine gemeinsame Schrift). Tastenkürzel und Mausverhalten am PC sind wie bei einem echten Betriebssystem.

**Steuerung (D-024):** Intuitiv und mausfreundlich: Man soll ohne Anleitung erraten können, was ein Klick tut, und alles Wichtige allein mit den Maustasten schaffen. Die Tastatur bleibt für Laufen (WASD), Tippen in der Konsole und als Abkürzung; jede Taste hat einen Maus-Weg.
- **Linksklick = machen:** benutzen, aufheben, einbauen, einstecken, abstellen (ersetzt E und G). Was man anklicken kann, bekommt beim Darüberfahren einen Umriss und einen kurzen Hinweis mit Maussymbol („🖱 Links: Einschalten“).
- **Rechtsklick = was geht hier?** Ein kurzer Rechtsklick öffnet am Objekt ein Kreismenü mit allen Aktionen (Benutzen, Aufheben, Kabel, Infos, Ersatz suchen …); Rechts gedrückt halten schaut in der Nahansicht um den Server herum (D-023). Rechtsklick ins Leere oder beim Tragen = abbrechen bzw. zurück.
- **Mausrad = drehen und zoomen:** beim Tragen in 15°-Schritten drehen, in der Nahansicht zoomen, in Listen scrollen.
- **Mittlere Maustaste = verschieben** (Nahansicht); **Daumentasten (Maus 4/5) = zurück/weiter** überall: Nahansicht oder Desktop verlassen, Browser-Seite zurück.
- **Ziehen = einbauen und verlegen:** Teile auf Steckplätze, Kabel zu Buchsen, Fenster und Waren in den Warenkorb ziehen; passende Ziele leuchten beim Ziehen grün, unpassende rot mit Grund.
- **Überall gleich:** dieselbe Taste tut in Garage, Nahansicht, Desktop und Browser dasselbe. Esc bleibt Pausemenü bzw. zurück. Tasten frei belegbar; Einstellung „Hinweise mit Maussymbolen / Tastensymbolen“.
- **Optional:** Doppelklick auf den Boden oder ein Gerät lässt die Figur dorthin laufen (Klick-zum-Laufen), damit man auch ganz ohne Tastatur spielen kann.

**Ton und Humor:** Freundlich-nerdig, nie zynisch. Witze kommen aus echten IT-Klischees und sind kurz. Ideensammlung (Feature „Eastereggs & Witze“):
- Nach mehreren Spieltagen ohne Tageslicht: beim Rausgehen Blend-Effekt, Figur hält die Hand vor die Augen, Kumpel schreibt „Das gelbe Ding am Himmel heißt Sonne.“
- `sudo make me a sandwich` → „Okay.“ (ohne sudo: „Mach es doch selbst.“); `rm -rf /` → der Kumpel ruft sofort an; `coffee` → „418 I'm a teapot“.
- Kunden-Support-Mails: „Haben Sie es schon aus- und wieder eingeschaltet?“, „Das Internet ist kaputt“, Ausfall am Freitagnachmittag nach einem Deploy.
- Bei unerklärlichen Fehlern steht im Log irgendwann: „It was DNS.“
- Gummiente auf der Werkbank: Draufklicken gibt einen Diagnose-Tipp (Rubber-Duck-Debugging).
- Ein Server mit sehr langer Uptime bekommt einen kleinen Altar mit Kerze; ein Neustart löscht ihn.

## Decisions

| ID | Date | Decision | Alternatives considered | Why | Affects |
|---|---|---|---|---|---|
| D-001 | 2026-12-08 | Godot 4 + C#, Simulation als reines C#-Projekt mit Tests | TypeScript + Three.js; Rust + Bevy; Unity | Moderne, schnelle Sprache, kostenloser Editor; mit KI gut baubar, wenn die Simulation per `dotnet test` prüfbar ist; Bevy-API ändert sich zu oft für KI-generierten Code | alle |
| D-002 | 2026-12-08 | Jede Konsolen-Aktion, die für den Fortschritt nötig ist, hat auch einen Klick-Weg | Konsole als Pflicht | Pillar 3: lernen ja, Hürde nein | [Konsole](features/terminal/design.md) |
| D-003 | 2026-12-08 | Fiktive Markt-, Hersteller- und Produktnamen | echte Marken | Rechtlich sicher; Spiel bleibt eigenständig | Gebrauchtmarkt, Server-Zusammenbau |
| D-004 | 2026-12-08 | Ego-Perspektive in der Halle, an der Werkbank feste Nahansicht mit Klick/Ziehen auf Steckplätze | nur Ego; Draufsicht (Tycoon) | Immersiv und trotzdem nicht fummelig beim Einbauen; leichter zu bauen | [Server-Zusammenbau](features/server-assembly/design.md) |
| D-005 | 2026-12-08 | Konsole anfangs nur am Admin-PC, später per gekauftem Laptop überall per Taste | immer per Taste | Garage bleibt greifbar; der Laptop ist ein spürbares Upgrade | [Konsole](features/terminal/design.md) |
| D-006 | 2026-12-08 | Arbeitstitel „RackRise“ bleibt | Name später wählen | Repo und Docs bleiben stabil | alle |
| D-007 | 2026-12-08 | Humor als eigene Leitlinie (Pillar 5); Kaffee & Energie, Nebenjobs und Eastereggs als MVP-Features | Humor nur als Deko später | Wunsch von Ludo; gibt dem Spiel Charakter und federt Frust ab (Nebenjobs statt Game Over) | Kaffee & Energie, Nebenjobs, Eastereggs & Witze, [Kunden & Aufträge](features/customers/design.md) |
| D-008 | 2026-12-08 | Comic-/Toon-Look nach Vorbild französischer Kinder-Zeichentrickserien („Angelo!“), eigene Figuren | realistischer Look; Low-Poly | Passt zu Pillar 5 (Humor), verzeiht einfache Modelle, sticht aus realistischen Simulatoren heraus | alle sichtbaren Features |
| D-009 | 2026-12-08 | Kundenpreise verdoppelt (Mini-VPS 12 €/Woche), Strompreis bleibt 0,35 €/kWh | Strom auf 0,20 €/kWh; so lassen (erst ab 2 Kunden Plus) | Erster Kunde soll den Startserver knapp tragen; realistischer Strompreis bleibt | [Kunden & Aufträge](features/customers/design.md) |
| D-010 | 2026-12-08 | Admin-PC als eigener Desktop mit echten, frei verschiebbaren Fenstern, die bei Mehrfachmonitoren auf jeden physischen Bildschirm gezogen werden können | Fenster nur im Spielbild; fester Vollbild-Dialog (jetziger Greybox-Stand) | Wunsch von Ludo; Admins arbeiten mit mehreren Bildschirmen, das macht die Konsole und das Monitoring glaubwürdig und praktisch | Admin-PC-Desktop, [Konsole](features/terminal/design.md), Monitoring |
| D-012 | 2026-12-09 | Schlafen am Schlafplatz als freiwilliger Zeitsprung; Simulation läuft weiter, kritische Alarme wecken | nur Einschlafen bei Energie 0; Schlafen pausiert die Server | Wunsch von Ludo; gibt dem Tag einen Rhythmus und macht Monitoring wertvoll | [Schlafen](features/sleep/design.md), [Kaffee](features/coffee/design.md) |
| D-013 | 2026-12-09 | Admin-PC im Vollbild wie ein echter Rechner (Kamerafahrt auf den Monitor, eigene Maus, Tastenkürzel, Hochfahren); ergänzt D-010 | Desktop als Fenster über dem Spielbild | Wunsch von Ludo; stärkstes Gefühl, wirklich Admin zu sein | [Admin-PC-Desktop](features/admin-desktop/design.md) |
| D-014 | 2026-12-09 | Markt, Händler, Bank und Jobbörse sind Webseiten in einem Ingame-Browser | je eine eigene App | Wunsch von Ludo; ein Ort für alles, Links zwischen Seiten, Platz für Witzseiten und Hilfe (Nerdpedia) | [Browser](features/browser/design.md), [Gebrauchtmarkt](features/used-market/design.md), Nebenjobs |
| D-015 | 2026-12-09 | Zusammenbau wie in echt mit Schrauben und Kabeln; Vergessenes zeigt sich als Fehlerbild beim Einschalten, nicht als Sperre | keine Kabel (alte Annahme); Kabel nur als Deko | Wunsch von Ludo; Pillar 2. Fehlerbilder mit klaren Hinweisen halten Pillar 4 ein | [Server-Zusammenbau](features/server-assembly/design.md) |
| D-016 | 2026-12-09 | Server von Hand ins Regal tragen und hinten Strom und Netz anstecken | Server per Menü ins Regal stellen | Wunsch von Ludo; macht Platz, Steckdosen und Ports spürbar | [Server-Zusammenbau](features/server-assembly/design.md), [Strom & Wärme](features/power-heat/design.md) |
| D-017 | 2026-12-09 | UI komplett überarbeiten: schlankes HUD, Bedienung an den Geräten, einheitlicher Comic-Stil | jetzige Greybox-Panels behalten | Wunsch von Ludo; Greybox-UI passt nicht zum Comic-Look der Modelle | alle Oberflächen |
| D-018 | 2026-12-09 | Server frei im Raum aufstellen (Boden, Tisch, Regal, beliebig gedreht); der Ort hat keinen Einfluss auf die Funktion | nur Regalplätze (D-016); Ort beeinflusst Kühlung | Wunsch von Ludo; Freiheit beim Einrichten, Pillar 4 (Spaß vor Realismus) | [Server-Zusammenbau](features/server-assembly/design.md) |
| D-019 | 2026-12-09 | Anschließen als echtes Verlegen: Kabel von der Server-Buchse durch den Raum zu Leiste, Router oder Switch ziehen; Kabel bleiben sichtbar liegen | Kabel nur als Klick an der Rückseite (D-016) | Wunsch von Ludo; Kabel durch den Raum machen die Garage glaubwürdig und den Aufbau sichtbar; Länge und Stolpern bewusst weggelassen (Pillar 4) | [Server-Zusammenbau](features/server-assembly/design.md), [Strom & Wärme](features/power-heat/design.md) |
| D-020 | 2026-12-09 | Einkauf vereinfachen: ein Warenkorb für Bitbasar und Blechbude, Kaufen direkt in der Liste, „Passt zu“-Filter, Bausätze, „Ersatz suchen“; Feilschen optional | Einkauf lassen wie gebaut (Inseratseite + Chat) | Wunsch von Ludo; Kaufen war zu umständlich, Neulinge ohne Hardware-Wissen brauchen einen kurzen Weg | [Gebrauchtmarkt](features/used-market/design.md), [Browser](features/browser/design.md) |
| D-021 | 2026-12-09 | Admin-PC-Desktop überarbeiten: volle Auflösung, Startseite „Übersicht“, aufgeräumtes Layout, Aktions-Knöpfe in Benachrichtigungen | Desktop lassen, nur Fehler beheben | Wunsch von Ludo; der PC ist der Ort, an dem man am meisten Zeit verbringt | [Admin-PC-Desktop](features/admin-desktop/design.md) |
| D-022 | 2026-12-09 | Grafik verbessern: volle Bildauflösung mit Kantenglättung, Modelle in höherer Auflösung, Ganzkörper-Schatten der Spielfigur, sichtbare Nachbarschaft vor der Garage | so lassen; erst nach M3 | Wunsch von Ludo; das Spiel wirkt sonst unscharf und leer, die Garage hängt im Nichts | [Grafik & Umgebung](features/graphics/design.md), [MODELLE](MODELLE.md) |
| D-023 | 2026-12-09 | Nahansicht frei: Mausrad zoomt bis an die Steckplätze, rechte Maustaste schaut um den Server herum, Tasten drehen und kippen den Server; Wartung auch direkt am Aufstellort; ersetzt die feste Kamera aus D-004 | feste Kamera mit Klick/Ziehen (D-004) | Wunsch von Ludo; feste Ansicht verdeckt Teile und Kabel, Schrauben und Warten soll sich wie in echt anfühlen (Pillar 2) | [Server-Zusammenbau](features/server-assembly/design.md), [Verschleiß](features/wear/design.md) |
| D-024 | 2026-12-09 | Steuerung intuitiv und mausfreundlich: Linksklick macht, Rechtsklick zeigt ein Kreismenü mit allen Aktionen, Mausrad dreht/zoomt, Daumentasten gehen zurück; jede Tasten-Aktion hat einen Maus-Weg, Klick-zum-Laufen optional | Tastatur-Kürzel als Hauptweg (E, G, F, Tab …) | Wunsch von Ludo; Neulinge sollen ohne Anleitung zurechtkommen (M2-Ziel „ohne Hilfe“), Pillar 3 | alle Bedienungen, [Server-Zusammenbau](features/server-assembly/design.md), [Admin-PC-Desktop](features/admin-desktop/design.md) |
| D-025 | 2026-12-09 | Einkauf wie im echten Netz: jeder Shop mit eigenem Warenkorb und Versandarten (Spar, Standard, Express, Kurier); Bitbasar als großer, dauerhafter Marktplatz (ca. 150 Inserate mit Laufzeit, Auktionen, Schnäppchen und Wucher); alle Hardware-Stufen von Anfang an kaufbar, Grenze ist nur das Geld; ersetzt den gemeinsamen Warenkorb aus D-020 und die tägliche Erneuerung | gemeinsamer Warenkorb (D-020); 8 Inserate pro Tag mit Ruf-Freischaltung | Wunsch von Philipp; Stöbern, Preisgefühl und Sparen auf ein Traumteil sind der Spaß am Einkaufen (Pillar 1), Versand macht Warten zur eigenen Entscheidung | [Gebrauchtmarkt](features/used-market/design.md), [Hardware-Katalog](features/hardware-catalog/design.md) |
| D-026 | 2026-12-09 | Nachbarschaft und Garage überarbeiten: eigenes Haus an der Garage (untervermietet, Gag-Nachbar Pingel), fünf verschiedene Haustypen mit vielen kleinen Details, detailliertere Garage innen und außen, gezielte Spiegelungen (gemalter Comic-Glanz, Reflection Probes, SSR nur auf Hoch), Lichter von Servern, Monitor und Außenlampen; drei Grafik-Stufen | Straße aus Phase 18 lassen; nur Texturen statt Geometrie | Wunsch von Philipp; die Kulisse wirkt leer und baukastenhaft, Server-Licht macht den Zustand der Garage nachts sichtbar (Pillar 2) | [Grafik & Umgebung](features/graphics/design.md), [MODELLE](MODELLE.md) 8, 28, 32 |
| D-027 | 2026-12-09 | Listenpreise (Neuware) deutlich über Gebrauchtpreisen: Listenpreis = Marktwert × Faktor je Stufe (5 / 3 / 2 / 1,3), Mindestpreise je Kategorie (CPU ab 80 €); Bitbasar bleibt beim Marktwert. Gebrauchte Komplettserver zum Laufenlassen oder Ausschlachten, billiger als die Teile einzeln, aber eine Wundertüte | Blechbude = Grundpreis × 1,4; nur neue Bausätze | Wunsch von Philipp; Neuware war kaum teurer als Gebrauchtes, so fehlte der Grund für den Gebrauchtmarkt; Ausschlachten ist typisches Homelab-Verhalten (Pillar 1) | [Hardware-Katalog](features/hardware-catalog/design.md), [Gebrauchtmarkt](features/used-market/design.md) |
| D-028 | 2026-12-09 | Admin-PC verhält sich wie ein gewohnter Windows-PC: Taskleiste mit Startknopf, Suche, angehefteten und laufenden Apps und Infobereich, Startmenü mit Suche, Symbolraster, Kontextmenüs, Andocken mit Vorschau; dazu Apps Dateien, Editor, Rechner, Task-Manager; eigene Dokumente liegen im Spielstand. Look bleibt eigener Comic-Stil (kein echtes Betriebssystem-Design) | nur D-021 umsetzen (Übersicht, Layout) | Wunsch von Philipp; wer am PC sitzt, soll ohne Nachdenken wissen, wo was ist (Pillar 3) | [Admin-PC-Desktop](features/admin-desktop/design.md) |
| D-029 | 2026-12-09 | Netzwerkgeräte mit Herstellern (Funkloch, Weichensteller, Knotenpunkt) und Modellen von Desktop bis 19″, alle gebraucht kaufbar; 19″-Geräte laufen auch ohne Rack. Server und Netzwerkgeräte lassen sich stapeln (Tragfähigkeit, max. 4 Ebenen, Stapel-Wärme) | ein fester Router und Switch; nur nebeneinander aufstellen | Wunsch von Philipp; Netzwerk wird eine eigene Kaufentscheidung, Stapeln spart Platz in der engen Garage (Pillar 1) | [Hardware-Katalog](features/hardware-catalog/design.md), [Server-Zusammenbau](features/server-assembly/design.md), [MODELLE](MODELLE.md) 33 |
| D-030 | 2026-12-09 | Netzwerk-Verwaltung: feste Adressen im 192.168.178.0/24, Weboberfläche und Geräte-Konsole für Router und gemanagte Switches, Firewall/Portfreigaben, VLANs, DNS auf Server (bind9) oder Router mit DNS-Eintrag je Server, Kunden-Domains; zentraler Verwaltungsdienst „Schaltzentrale“ für alle Geräte | Netzwerk nur über Kabel und Wachhund; Verwaltung erst mit „Automatisierung“ (M3+) | Wunsch von Philipp; echte Admin-Arbeit am Netz (Pillar 2), Konsole und Web gleichwertig (D-002), die Zentrale ist das spürbare Upgrade bei vielen Servern | [Netzwerk-Verwaltung](features/network-admin/design.md), [Konsole](features/terminal/design.md), [Hardware-Katalog](features/hardware-catalog/design.md) |
| D-031 | 2026-12-09 | Geld kommt täglich: Abrechnung jeden Spieltag um Mitternacht (Kunden, Strom, Raten), SLA und Ruf weiter wöchentlich mit Wochenbericht; Auftragsübersicht als App mit Einnahmen pro Tag/Woche; Umziehen und Kündigen von Aufträgen; Bank gibt Kredite nach Ruf | wöchentliche Abrechnung lassen; Kredite weglassen | Wunsch von Philipp; eine Spielwoche dauert 28 Minuten, so lange auf Geld zu warten ist zäh; Überblick über Aufträge fehlt; Kredite erlauben schnelleres Wachsen mit Risiko (Pillar 1) | [Kunden & Aufträge](features/customers/design.md), [Bank](features/bank/design.md), [Strom & Wärme](features/power-heat/design.md), [Admin-PC-Desktop](features/admin-desktop/design.md) |
| D-032 | 2026-12-09 | Mehrspieler als Koop (2–4, eine gemeinsame Firma), Host mit Spielstand; technisch Lockstep: alle rechnen die Simulation, Änderungen nur als Befehle zum vom Host vorgegebenen Zeitpunkt, Prüfsumme mit Abgleich über das Spielstand-Format; Figuren direkt mit 20 Hz | Host rechnet allein und schickt laufend den Zustand (Clients müssten Objekte ständig neu bauen, viel Bandbreite); jeder rechnet ohne Uhr-Vorgabe (läuft auseinander); Versus zuerst | Wunsch nach Mehrspieler; Koop passt zur Arbeitsteilung in der Garage (Pillar 2, 5). Die Simulation ist schon engine-frei, gesät und speicherbar (D-001), das macht Lockstep billig; Messung: Stand 24 KB komprimiert, Laden 8 ms | [Mehrspieler](features/multiplayer/design.md), alle Features mit Aktionen, [ARCHITECTURE](ARCHITECTURE.md) |
| D-033 | 2026-12-09 | Nebenjobs werden Minijobs zum Selbermachen (1–3 min): Zeitung, Pakete, Flyer auf der Straße (dafür wird sie im Job begehbar), PC und WLAN mit Werkbank und Router-Weboberfläche; Spielzeit läuft im Job langsamer | Text-Szene mit Antwort-Knöpfen (bisher) | Wunsch von Ludo: „richtige Minijobs, wo man was machen muss“; nutzt vorhandene Mechanik (Tragen, Werkbank, Weboberfläche) | [Nebenjobs](features/side-jobs/design.md), [Grafik](features/graphics/design.md) |
| D-011 | 2026-12-08 | M2-Reihenfolge: zuerst mehr Kunden (Anfragen-Generator, Ruf-Stufen), dann Markt, Verschleiß/Monitoring, Strom & Wärme, Desktop, Humor-Features; 3D-Modelle als paralleler Strang | Desktop zuerst; Modelle abwarten | Playtest-Feedback: „nur eine Kundin, ist schnell gespielt“ – ohne Kundenstrom fehlt der Grund für alles andere; Modelle haben noch keinen Termin | [Kunden & Aufträge](features/customers/design.md), alle M2-Features |

## Open questions
- **Assumptions to confirm:** Zielgruppe ab 14; PC only; Spieldauer 15–25 h; alle Startzahlen in den Feature-Notizen.
- **Risks:**
  - *Ist Schrauben auf Dauer spaßig?* Mit Schrauben, Kabeln und Tragen (D-015, D-016) dauert ein Server 2–3 min. Ab ca. 10 Servern nervt Handarbeit. Gegenmittel: Akkuschrauber, Bausätze, Vorlagen, Personal. Klären im M2-Playtest.
  - *Scope durch D-013 bis D-017:* Vollbild-PC, Browser mit vielen Seiten und echter Zusammenbau sind jeweils groß. Seiten und Bauschritte erst schlicht bauen, dann verschönern.
  - *Konsole zu schwer oder zu flach?* Mit 2–3 Leuten ohne Linux-Kenntnis testen.
  - *Scope:* Viele Systeme. M1 strikt klein halten.
  - *Leistung durch D-022:* Höhere Auflösung, mehr Polygone, Schatten und eine Außenwelt kosten Bildrate. Früh auf einem schwächeren Rechner messen; Einstellung „Grafik niedrig“ einplanen.
  - *Mehrspieler (D-032):* Die Befehls-Schicht (Phase 29) fasst ca. 80 Aufrufstellen im Client an, und jede neue Funktion vergrößert das. Früh machen. Lockstep verzeiht keine Zufälle außerhalb von `Game.Random` und keine Reihenfolge-Unterschiede; die Prüfsumme mit Abgleich fängt das auf, sollte aber selten nötig sein.
  - *Kabel durch den Raum (D-019):* Physik-Kabel können zappeln oder durch Wände gehen. Erst als einfache Kurve über Stützpunkte bauen, Physik nur wenn nötig.

## Change log
**0.21 (2026-12-09):** Nebenjobs neu entworfen als Minijobs zum Selbermachen (D-033). Aufgaben: Phasen 36–38.

**0.20 (2026-12-09):** Mehrspieler (Koop) entworfen (D-032): 2–4 Spieler, eine Firma, Host mit Spielstand, Lockstep mit Befehlen und Prüfsumme. Neuer Meilenstein M-Koop, Aufgaben: Phasen 29–35.

**0.19 (2026-12-09):** Geld und Aufträge (D-031): tägliche Abrechnung statt wöchentlich, Auftragsübersicht, Kunden umziehen und kündigen, Bank mit Krediten und Dispozinsen. Aufgaben: Phase 28.

**0.18 (2026-12-09):** Netzwerk-Verwaltung (D-030): Weboberflächen für Router und gemanagte Switches, Schaltzentrale als zentraler Verwaltungsdienst, Firewall, VLANs, DNS auf Server oder Router. Aufgaben: Phasen 25–27.

**0.17 (2026-12-09):** Netzwerkgeräte mit Herstellern und 19″-Modellen, alle im Gebrauchtmarkt; Stapeln von Servern und Geräten (D-029). Aufgaben: Phase 24.

**0.16 (2026-12-09):** Preise und Komplettserver (D-027): Listenpreis getrennt vom Marktwert (Neuware deutlich teurer, CPU ab 80 €), gebrauchte Komplettserver zum Ausschlachten. Aufgaben: Phase 23.

**0.15 (2026-12-09):** Konzept Nachbarschaft (D-026): eigenes Haus an der Garage, fünf Haustypen, detailliertere Garage, Spiegelungen und Lichter (auch von den Servern), drei Grafik-Stufen. Aufgaben: Phase 22.

**0.14 (2026-12-09):** Einkauf ausgearbeitet (D-025): eigene Warenkörbe je Shop mit Versandarten, Bitbasar als großer Marktplatz mit Laufzeiten, Auktionen, Schnäppchen und Wucher, alle Hardware-Stufen ab Start (nur Geld begrenzt). Aufgaben: Phase 16 neu.

**0.13 (2026-12-09):** Steuerungs-Konzept: alles Wichtige allein mit den Maustasten, Linksklick macht, Rechtsklick-Kreismenü, Daumentasten zurück, Hover-Hinweise mit Maussymbol, Klick-zum-Laufen optional (D-024). Aufgaben: Phase 20.

**0.12 (2026-12-09):** Konzept weitergeführt: Server frei im Raum aufstellen, Ort egal (D-018); Kabel als sichtbare Leitungen durch den Raum verlegen (D-019); Einkauf vereinfacht (D-020); Desktop-Überarbeitung (D-021); Nahansicht mit Zoom, Umschauen und Drehen, Wartung am Aufstellort (D-023); neues Feature Grafik & Umgebung mit voller Auflösung, feineren Modellen, Ganzkörper-Schatten und Vorstadt vor der Garage (D-022). Aufgaben: Phasen 14–19.

**0.11 (2026-12-09):** M2-Aufgaben gebaut (Phasen 5–12): Firmen-Cluster; Strom & Wärme mit Sicherung, Raumtemperatur und Kühlung; Rest von Monitoring (Raum-Alarme, 24-Std.-Verlauf, Töne); Garagix Desktop im Vollbild mit Fenstern, Herauslösen und Browser „Surfbrett“ (alle Seiten aus D-014); Kaffee & Energie, Schlafen, Nebenjobs, Kalle in Quassel, Eastereggs; echter Zusammenbau mit Schrauben und Kabeln, Werkbank-Nahansicht, Tragen und Anschließen; neues Comic-Theme und schlankes HUD (D-017). Spielstand Version 5. Ein Bot-Durchlauf (`sim.Tests/PlaythroughTests.cs`) erreicht das M2-Ziel mit den Startzahlen in 13–14 Spieltagen; der echte Playtest steht noch aus.

**0.10 (2026-12-09):** Konzept ergänzt: Schlafen (D-012), Admin-PC im Vollbild wie ein echter Rechner (D-013), Browser „Surfbrett“ mit Bitbasar und anderen Seiten (D-014), Zusammenbau mit Schrauben und Kabeln (D-015), Server von Hand ins Regal tragen und anschließen (D-016), UI-Überarbeitung (D-017). Garage hat jetzt Steckdosen, Lichtschalter und Kabelkanäle.

**0.9 (2026-12-09):** Phase 7 gebaut: Verschleiß, Ausfälle, RAID 1 degraded und Rebuild, Entstauben, node-exporter und Wachhund mit Alarmen.

**0.8 (2026-12-08):** 3D-Modelle vom Kollegen eingebaut (Comic-Look mit Umriss-Shader); Phase 5 „Mehr Kunden“ und Phase 6 „Gebrauchtmarkt“ gebaut.

**0.7 (2026-12-08):** Erster eigener Playtest („nur eine Kundin, schnell durchgespielt“); M2 entworfen: Kunden-Regeln 9–14 und Notizen für Gebrauchtmarkt, Verschleiß, Strom & Wärme, Monitoring, Admin-PC-Desktop, Kaffee, Nebenjobs, Tutorial-Kumpel, Eastereggs; Reihenfolge D-011.

**0.6 (2026-12-08):** Speichern und Laden gebaut, ARCHITECTURE.md angelegt; Feature Admin-PC-Desktop mit Mehrfachmonitoren (D-010).

**0.5 (2026-12-08):** Alle 20 Konsolen-Befehle gebaut; Kundenpreise verdoppelt (D-009).

**0.4 (2026-12-08):** Simulation für Server-Zusammenbau, Konsole und Kunden & Aufträge gebaut (Status in progress).

**0.3 (2026-12-08):** Art-Richtung Comic/Toon (D-008); Pillar 5 „Nerd-Humor überall“, Direction-Abschnitt, Features Kaffee & Energie, Nebenjobs, Eastereggs & Witze (D-007).

**0.2 (2026-12-08):** Engine, Kamera, Konsolen-Zugang und Name entschieden (D-001 final, D-004 bis D-006).

**0.1 (2026-12-08):** erster Entwurf; Server-Zusammenbau, Konsole und Kunden & Aufträge entworfen; D-001 bis D-003.
