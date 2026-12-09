# Admin-PC-Desktop

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Am Admin-PC öffnet sich „Garagix Desktop“: ein eigener, hübscher Desktop im Stil von Windows bzw. Linux mit Taskleiste, Startmenü und echten Fenstern. Wer im echten Leben mehrere Monitore hat, zieht Konsole, Wachhund oder Postfach auf jeden physischen Bildschirm (D-010). Ersetzt den jetzigen Vollbild-Dialog mit Tabs. Am PC fühlt sich das Spiel an wie ein echter Rechner im Vollbild: eigene Maus, Tastenkürzel, Hochfahren, Herunterfahren (D-013).

## Rules
0. **Vollbild wie ein echter PC** (D-013):
   - Hinsetzen (E am Admin-PC): Die Kamera fährt in 0,6 s auf den Monitor, bis der Bildschirm das ganze Spielbild füllt. Danach läuft der Desktop in voller Auflösung. Das Garagen-HUD ist ausgeblendet; Uhrzeit und Kontostand stehen in der Taskleiste.
   - Eigener Mauszeiger, Doppelklick öffnet, Rechtsklick öffnet ein Kontextmenü, Ziehen und Ablegen geht (z. B. Fenster, Lesezeichen).
   - Tastenkürzel wie gewohnt: Alt+Tab wechselt Fenster, die Super-/Windows-Taste öffnet das Startmenü, Strg+C/V in Konsole und Browser, Fenster an den Rand ziehen teilt den Bildschirm halb/halb.
   - Benachrichtigungen unten rechts (neue Mail, Alarm, Lieferung), Infobereich mit Netz-Symbol, Lautstärke und Uhr; Klick auf die Uhr zeigt einen Kalender mit Abrechnungstagen.
   - **Hochfahren:** Ist der PC aus (Stromausfall, Sicherung, selbst heruntergefahren), sieht man Piepton, Startlogo „Garagix“ und den Anmeldebildschirm (Benutzer `admin`, Passwort schon eingetragen: `admin`, Gag). Ab dem zweiten Mal kann man das mit einem Klick überspringen.
   - **Aufstehen:** Esc gehört am PC den Programmen (schließt Menüs und Dialoge). Aufstehen per Startmenü „Aufstehen“ oder Esc 0,5 s gedrückt halten. Das Pausemenü steht im Startmenü unter „Spiel“.
   - „Herunterfahren“ im Startmenü schaltet den PC wirklich aus; die Server laufen weiter.
1. **Apps** (Symbol auf dem Desktop und im Startmenü):
   - Konsole (mehrere Fenster möglich)
   - Surfbrett ([Browser](../browser/design.md)): Bitbasar, Blechbude, Bank und Jobbörse sind Webseiten darin, keine eigenen Apps mehr (D-014)
   - Briefkasten (Postfach mit Anfragen, Beschwerden, Werbung)
   - Wachhund ([Monitoring](../monitoring/design.md))
   - Quassel (Messenger mit [Kalle](../buddy/design.md))
   - Serverliste (Klick-Wege für alle Konsolen-Aktionen, D-002)
   - Papierkorb (leer, Gag: Doppelklick zeigt „Hier liegt nur deine Hoffnung auf Urlaub.“)
2. **Fenster:** Titelleiste mit Name und Symbol, verschieben, Größe ändern, minimieren, maximieren, schließen. Taskleiste zeigt offene Fenster und Uhrzeit/Tag des Spiels. Nur Comic-Look (D-008), eigene Symbole, keine echten Betriebssystem-Designs.
3. **Mehrfachmonitor:** Jedes Fenster hat oben rechts einen Knopf „Herauslösen“. Dann wird es ein echtes Betriebssystem-Fenster (Godot `Window` mit `GuiEmbedSubwindows = false`), das sich auf jeden Bildschirm ziehen lässt (`DisplayServer.GetScreenCount()`, beliebig viele). „Zurückholen“ setzt es wieder in den Desktop.
4. Herausgelöste Fenster bleiben offen und aktuell, wenn der Spieler vom Admin-PC aufsteht und durch die Garage läuft. Tastatureingaben gehen an das Fenster mit Fokus.
5. Lage, Größe, Bildschirm und Zustand jedes Fensters werden in `user://desktop.json` gespeichert (nicht im Spielstand, weil es zum Rechner gehört). Fehlt ein gespeicherter Bildschirm, kommt das Fenster auf den Hauptbildschirm.
6. Hintergrundbild wählbar (3 Comic-Motive, eins davon ein Server mit Sonnenbrille).
7. **Überarbeitung** (D-021). Der Desktop soll aufgeräumter, schärfer und schneller zu bedienen sein:
   - **Volle Auflösung und Schärfe:** Der Desktop rendert in der Auflösung des Spielfensters (bis 4K), nicht als hochskalierte Viewport-Textur. Schrift und Symbole sind Vektor bzw. in 2 Größen hinterlegt; UI-Skalierung 100/125/150 % in den Einstellungen ([Grafik](../graphics/design.md) Regel 1).
   - **Startseite „Übersicht“** als feste Kachel-Ansicht beim Anmelden: Kontostand und nächste Abrechnung, offene Anfragen, Alarme, laufende Server mit LED-Farbe, nächste Lieferung. Jede Kachel öffnet mit einem Klick die passende App.
   - **Aufgeräumtes Layout:** Desktop-Symbole in einem festen Raster, gruppiert (Arbeit: Konsole, Serverliste, Wachhund · Kontakt: Briefkasten, Quassel · Internet: Surfbrett, Einkaufen). Startmenü mit Suchfeld (Tippen startet App oder Webseite).
   - **Einheitlicher Look:** Alle Apps nutzen dasselbe Comic-Theme (D-017): gleiche Titelleisten, Knöpfe, Listen, Abstände; keine Reste der Greybox-Fenster. Fenster öffnen mit kurzer Squash-Animation.
   - **Weniger Klicks:** Benachrichtigungen haben Aktions-Knöpfe („Annehmen“, „Zum Server“, „Ansehen“); Doppelklick auf einen Server in Serverliste oder Wachhund öffnet direkt eine Konsole mit `ssh` darauf.
   - **Taskleiste:** größere Symbole mit Vorschau beim Darüberfahren, Infobereich mit Geld, Energie und Spieluhr.
   - Was am jetzigen Desktop konkret stört, wird im nächsten eigenen Durchspielen gesammelt und hier ergänzt (Open questions).
8. **Wie ein gewohnter PC** (D-028). Bedienung und Aufbau wie bei Windows, Aussehen im eigenen Comic-Stil:
   - **Taskleiste unten:** Startknopf (Logo), Suchfeld (öffnet das Startmenü), je App ein Symbol: angeheftet (Dateien, Surfbrett, Konsole, Briefkasten, Wachhund) oder offen. Strich darunter = läuft, langer gelber Strich = aktives Fenster. Klick öffnet, holt nach vorn oder minimiert; mehrere Fenster einer App reihum. Rechtsklick: Fensterliste, „Neues Fenster“, „Fenster schließen“. Rechts Geld, Watt, Netz, Lautstärke (Klick: Regler), Uhr mit Tag (Klick: Kalender), ganz rechts der Streifen „Desktop anzeigen“.
   - **Startmenü:** Suchfeld oben (Apps, Webseiten, Server; Enter startet den ersten Treffer, sonst Findefix), darunter alle Apps als Kacheln, unten Benutzer „admin“, „Aufstehen“ und Ein/Aus-Menü (Spiel, Aufstehen, Herunterfahren). Die Super-Taste öffnet es beim Loslassen.
   - **Desktop:** Symbole spaltenweise im Raster (Papierkorb, Dateien, Übersicht · Konsole, Serverliste, Wachhund · Briefkasten, Quassel · Surfbrett, Einkaufen). Klick wählt aus, Doppelklick oder Enter öffnet. Rechtsklick ins Leere: Aktualisieren, Anzeigeeinstellungen, Hintergrund ändern, Übersicht, Konsole.
   - **Fenster:** Titelleiste mit Symbol und Name, Knöpfe Herauslösen, Minimieren, Maximieren/Verkleinern, Schließen (rot beim Darüberfahren). Aktives Fenster kräftiger, inaktive blass. Größe an allen Kanten und Ecken; an den Rand ziehen dockt halb, in die Ecke ein Viertel, nach oben maximiert, mit Vorschau. Aus dem Andocken herausziehen holt die alte Größe zurück. Rechtsklick auf die Titelleiste: Fenstermenü.
   - **Aufträge** (D-031): alle Kundenaufträge mit Einnahmen pro Tag/Woche, SLA, Restlaufzeit; Umziehen, Kündigen ([Kunden](../customers/design.md) Regel 15).
   - **Neue Apps:** Dateien (Ordner des Admin-PCs wie ein Datei-Explorer: Schnellzugriff, Adresszeile, Zurück/Nach oben, große Symbole), Editor (Textdateien öffnen, eigene in „Dokumente“ speichern, andere schreibgeschützt; Strg+S), Rechner (wie ein Taschenrechner, auch per Tastatur), Task-Manager (Prozesse = offene Fenster, „Task beenden“; Reiter Server mit CPU, Temperatur, Strom, Doppelklick = ssh).
   - **Dateien des Admin-PCs** sind dieselben in Konsole (`ls`, `cat`) und App „Dateien“: `todo.txt`, `kaffee.txt`, `Dokumente/` (eigene Dokumente, im Spielstand), `Dokumente/Abrechnungen/` (letzte Wochenabrechnung), `Downloads/` (Lieferscheine zugestellter Pakete).
   - **Kürzel (UX-Update):** F1 Serverliste, F2 Konsole, F3 Briefkasten, F4 Wachhund, frei belegbar unter Steuerung. „Überspringen“ beim Hochfahren gibt es immer; das Passwortfeld hat sofort den Fokus (Enter meldet an).
   - **Serverliste (UX-Update):** je Server Kunden und freie Kerne/RAM/Platte, Hinweis „offen“/„unfertig“, sortierbar (Probleme zuerst, am vollsten, Name), „Umbenennen“ (= `hostnamectl set-hostname`) und „Einrichten“ (ein `apt install` mit Wachhund-Exporter und den fehlenden Diensten seiner Kunden).
   - **Briefkasten (UX-Update):** Anfragen zeigen, auf welchen Servern Platz ist. Wartende Aufträge haben „Bereitstellen auf …“ für den Server mit dem meisten freien RAM, darunter nur Server, die passen; fehlen nur Dienste, installiert ein Knopf sie.
   - Tastenkürzel, die das echte Betriebssystem abfängt (Super+D, Super+E, Alt+F4, Super+Pfeile), nutzt das Spiel bewusst nicht.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Mindestgröße Fenster | 320 × 200 | px | |
| Max. offene Konsolen | 4 [ASSUMPTION] | Fenster | |
| Kamerafahrt zum Monitor | 0,6 | s | |
| Hochfahren | 5 [ASSUMPTION] | s | Immer überspringbar (UX-Update) |
| Esc halten zum Aufstehen | 0,5 | s | Wird es versehentlich ausgelöst? |
| Laptop „Klappkiste“ (Blechbude) | 150 [ASSUMPTION] | € | Lohnt er sich? |
| UI-Skalierung | 100 / 125 / 150, Standard 100 [ASSUMPTION] | % von 1080p | Bei 1440p und 4K lesbar? |
| Taskleiste | 52 [ASSUMPTION] | px bei 100 % | |
| Max. offene Editoren | 4 [ASSUMPTION] | Fenster | |
| Eigene Dokumente | 50 Stück, je 20 000 Zeichen [ASSUMPTION] | | |

## Edge cases
- Spieler zieht ein herausgelöstes Fenster und lädt einen anderen Spielstand: Fenster bleiben, Inhalt wechselt.
- Bildschirm wird im Spiel abgesteckt: Godot meldet weniger Bildschirme, Fenster wandert auf den Hauptbildschirm.

## Open questions
- Funktioniert das Herauslösen unter Linux mit Wayland zuverlässig? Früh testen (Phase 9).
- Überarbeitung (Regel 7): Welche Stellen am jetzigen Desktop stören Ludo am meisten? Beim nächsten Durchspielen notieren und priorisieren.

## History
- 2026-12-08: idea (D-010), dann designed.
- 2026-12-09: Vollbild wie ein echter PC (Regel 0, D-013); Browser statt einzelner Apps für Markt, Bank, Jobbörse (D-014).
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
- 2026-12-09: Überarbeitung entworfen (Regel 7, D-021): volle Auflösung, Übersicht, aufgeräumtes Layout, weniger Klicks.
- 2026-12-09: Regel 7 umgesetzt (Phase 17) und Regel 8 ergänzt (D-028): Bedienung wie ein gewohnter Windows-PC, Apps Dateien, Editor, Rechner, Task-Manager; Spielstand Version 9 (eigene Dokumente).
