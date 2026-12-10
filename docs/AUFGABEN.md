# RackRise – Aufgabenliste für den Start

**Stand:** 2026-12-09 · Konzept: [GDD](GDD.md)

Ziel der ersten Etappe ist **M1 „Greybox Garage“**: aus Teilen einen Server bauen, ihn per Konsole einrichten und in der nächsten Spielwoche Geld von einem Kunden sehen. Grafik bleibt grau (Würfel statt Modelle). Erst muss der Loop Spaß machen, dann wird es hübsch.

## Phase 0: Entscheidungen klären (vor dem ersten Code)
- [x] Engine festlegen: Godot 4 + C# (D-001)
- [x] Kamera: Ego-Perspektive, Werkbank-Nahansicht (D-004)
- [x] Konsolen-Zugang: Admin-PC, später Laptop (D-005)
- [x] Name: „RackRise“ bleibt (D-006)

## Phase 1: Projekt aufsetzen
- [x] Godot 4.7.2 (.NET-Version) und .NET SDK 10 installieren
- [x] Projektstruktur anlegen (Solution `RackRise.slnx`, alles `net10.0`):
  - `game/`: Godot-Projekt (Darstellung, Eingabe, UI)
  - `sim/`: reines C#-Projekt mit der Spiellogik (keine Godot-Abhängigkeit)
  - `sim.Tests/`: xUnit-Tests für die Simulation
- [x] `CLAUDE.md` für die KI schreiben: Godot-Version, C#-Version, Ordnerstruktur, „Logik gehört in `sim/`, Tests mit `dotnet test`“, Szenen bevorzugt per Code
- [x] `.gitignore` für Godot und .NET, `README.md`
- [x] GitHub Actions: `dotnet test` und Build des Godot-Projekts bei jedem Push
- [x] Greybox-Garage per Code (Boden, Wand, Werkbank, Regal, Admin-PC, Kasse im HUD) startet in Godot

## Phase 2: Simulation ohne Grafik (M1-Kern, alles in `sim/` mit Tests, 60 Tests grün)
- [x] Teile-Datenmodell: Gehäuse, Board, CPU, RAM, Platte, Netzteil, NIC mit Werten und Zustand ([Server-Zusammenbau](features/server-assembly/design.md))
- [x] Kompatibilitätsprüfung: Sockel, RAM-Generation, Formfaktor, Slots, Schächte
- [x] Server aus Teilen berechnen: Kerne, RAM, Speicher, Verbrauch; Netzteil-Prüfung
- [x] Spielzeit: Spieltag, Spielwoche, Pause
- [x] Geld und wöchentliche Abrechnung
- [x] Ein fester Kunde (Mini-VPS) mit Bereitstellung und Abrechnung ([Kunden & Aufträge](features/customers/design.md))
- [x] Konsolen-Interpreter: Befehle parsen, `help`, `ssh`, `exit`, `install-os`, `apt install`, `systemctl`, `top` ([Konsole](features/terminal/design.md)); dazu Klick-Weg
- [x] Restliche Konsolen-Befehle: man, ls, cd, cat, df, free, lsblk, smartctl, ping, ip, journalctl, reboot, shutdown
- [x] Balancing Strom: Kundenpreise verdoppelt, Mini-VPS 12 €/Woche (D-009)

## Phase 3: Greybox in Godot (M1 spielbar)
- [x] Garage als grauer Raum mit Werkbank, Regal und Admin-PC; Ego-Steuerung (WASD, Maus, E benutzen)
- [x] Inventar mit Startteilen (fest, noch kein Markt)
- [x] Werkbank als Fenster: Teile per Klick ein- und ausbauen, Werte und Fehlergründe sehen
- [x] Werkbank-Nahansicht in 3D mit Ziehen auf Steckplätze (D-004), sobald es Modelle gibt (Auftrag: [MODELLE.md](MODELLE.md))
- [x] Server einschalten; fertige Server stehen im Regal, LED zeigt den Zustand (rot aus, gelb kein System/Neustart, grün läuft)
- [x] Admin-PC: Konsolen-Fenster mit Eingabe, Verlauf, Tab-Vervollständigung; Server-Liste mit Klick-Weg
- [x] Postfach mit der einen Kundenanfrage, annehmen, bereitstellen
- [x] HUD: Geld, Datum, Uhrzeit, Ruf, Wochenabrechnung als Einblendung
- [x] Speichern und Laden: Autosave alle 30 s und beim Beenden, Laden beim Start, Esc-Menü mit Speichern, Neues Spiel, Beenden

## Phase 4: M1 abschließen
*Freunde-Test verschoben nach „Später: Playtests“ (unten).*
- [x] Selbst einmal komplett durchspielen: Teile → Server → Konsole → Geld (2026-12-08: „sieht gut aus, halt nur eine Kundin, ist schnell gespielt“)
- [x] Erkenntnisse ins GDD einarbeiten, dann M2 planen (GDD 0.7, D-011, Phasen 5–11 unten)

## M2: Spielbare Garage (Reihenfolge D-011)
Ziel: Ein neuer Spieler kommt ohne Hilfe von 800 € auf 5 laufende Server und erlebt mindestens einen Plattenausfall.

Paralleler Strang **3D-Modelle** (Branch `feature/3d-modelle`, 27 Modelle, erzeugt per `tools/blender/`):
- [x] Modelle eingebaut: Garage, Werkbank mit Monitor, Tastatur, PC, Kaffeemaschine, Tasse, Ente, Steckdosenleiste; Stuhl, Regal, Pizzakarton, Kabelhaufen
- [x] Comic-Look: Toon-Licht und Umriss-Shader (D-008); HUD-Text mit dunklem Rand
- [x] Server im Regal auf `shelf_slot_*` mit LEDs (`*_glow`) und Animationen `power_on`/`power_off`
- [x] Halb gebauter Server liegt offen auf der Werkbank, Teile sitzen in ihren Slots
- [x] Werkbank-Nahansicht mit Ziehen auf Steckplätze (D-004, Phase 3)
- [x] Ego-Arme (`player/fp_arms.glb`) an die Kamera, Animationen beim Einbauen, Tippen, Trinken
- [x] Garagentor `door_open`/`door_close`, Lampe `lamp_flicker`, Bildschirm-Inhalt als Viewport-Textur
- [x] Modelle für spätere Features nutzen: Laptop (D-005), Flyer (Nebenjobs), Uptime-Altar (Eastereggs)

### Phase 5: Mehr Kunden ([Kunden](features/customers/design.md) Regeln 9–14)
- [x] Zufall mit Seed im Spielstand (`GameRandom`), Speicherformat v2 mit Migration von v1
- [x] Anfragen-Generator: täglich 08:00, 2 + Ruf/20 Anfragen, max. 6 offen, Verfall nach 1 Tag
- [x] Ruf-Stufen und neue Produkte Firmen-VPS, Dediziert
- [x] Firmen-Cluster (Ruf ≥ 60, 3 Server in einem Auftrag)
- [x] Laufzeit 4–12 Wochen, Verlängerung 70/30 %
- [x] Überlast: Ist-Last 60 % der Kerne, Verfügbarkeits-Faktor über 90 %; `top` zeigt Ist-Last
- [x] Mail-Vorlagen und Namenslisten je Produkt (witzig), Beschwerde nach 2 h Ausfall
- [x] Postfach in Godot: mehrere Anfragen, Server wählen, ablehnen

### Phase 6: Gebrauchtmarkt ([Notiz](features/used-market/design.md))
- [x] Teilekatalog auf drei Stufen erweitern (K1/K2/K3)
- [x] Inserate, Preise, Feilschen, Lieferung am nächsten Tag, Lager
- [x] Teile verkaufen; Händler Blechbude ab Ruf 30
- [x] Bitbasar-Fenster in Godot

### Phase 7: Verschleiß & Monitoring ([Verschleiß](features/wear/design.md), [Monitoring](features/monitoring/design.md))
- [x] Alterung pro Tag, Ausfall-Würfel, Folgen je Teil
- [x] RAID 1 degraded und Rebuild (`mdadm --add`), Entstauben
- [x] Paket `node-exporter`, Wachhund-Dashboard, Alarme
- [x] Rest nach Phase 8: Hitze-Faktor, Temperatur- und Strom-Alarm, Verlauf über 24 Std., Töne (Lüfter, Netzteil-Fiepen)

### Phase 8: Strom & Wärme ([Notiz](features/power-heat/design.md))
- [x] Gesamtverbrauch, Sicherung 3000 W, Sicherungskasten in der Garage
- [x] Raumtemperatur, Kühlung (Tor, Ventilator, Klimagerät), Folgen über 35/45/55 °C

### Phase 9: Admin-PC-Desktop und Browser ([Desktop](features/admin-desktop/design.md), [Browser](features/browser/design.md))
- [x] Vollbild: Kamerafahrt auf den Monitor, HUD aus, eigener Mauszeiger, Esc halten / „Aufstehen“ (D-013)
- [x] Desktop mit Taskleiste, Startmenü, Fenstern (verschieben, Größe, minimieren, Rand-Andocken), Alt+Tab, Super-Taste, Benachrichtigungen
- [x] Hochfahren, Anmelden, Herunterfahren
- [x] Browser „Surfbrett“: Tabs, Adresszeile, Verlauf, Lesezeichen, 404-Seite
- [x] Seiten: Bitbasar neu (Startseite, Filter, Inseratseite, Feilschen als Chat, Merkliste, Meine Käufe), Blechbude-Shop, Sparschwein-Bank, Findefix, Nerdpedia, Hersteller-Datenblätter, Wetter
- [x] Herauslösen auf echte Bildschirme (früh unter Linux/Wayland testen), `user://desktop.json` *(gebaut; Test mit echtem Zweitbildschirm und unter Wayland steht noch aus)*

### Phase 10: Humor und Hilfe
- [x] [Kaffee & Energie](features/coffee/design.md)
- [x] [Schlafen](features/sleep/design.md): Schlafplatz, Zeitraffer mit laufender Simulation, Wecken bei Alarm, Traum-Texte
- [x] [Nebenjobs](features/side-jobs/design.md) mit Jobbörse
- [x] [Tutorial-Kumpel](features/buddy/design.md) Kalle im Messenger Quassel
- [x] [Eastereggs](features/easter-eggs/design.md) in Konsole, Logs, Garage

### Phase 11: Hände an der Hardware ([Zusammenbau](features/server-assembly/design.md) Regeln 9–13)
- [x] Sim: Schrauben- und Kabelzustand je Teil, Fehlerbilder beim Einschalten (Tabelle Regel 10), mit Tests
- [x] Werkbank-Nahansicht: Schritte mit Leuchten, Schrauben, Hebel, Kabel ziehen, Sichtprüfung (F)
- [x] Werkzeug: Schraubendreher, Akkuschrauber, Magnet-Bit, runterfallende Schraube
- [x] Server tragen (Ego-Arme), ins Regal schieben, abstellen; Rückseite mit Strom- und Netzkabel, Einschaltknopf
- [x] Steckdosenleiste und Router mit begrenzten Plätzen

### Phase 12: UI-Überarbeitung (D-017)
- [x] Gemeinsamer Stil (Schrift, Farben, Ränder) als Godot-Theme; schlankes HUD mit Energie und Tastensymbolen
- [x] Pausemenü, Hinweise und Dialoge im neuen Stil; alte Greybox-Panels entfernen

### Phase 13: M2-Playtest
Verschoben nach „Später: Playtests“ (unten), weil dafür echte Menschen spielen müssen.

## M2.5: Überarbeitung (D-018 bis D-023)
Ziel: Die Garage fühlt sich frei und lebendig an. Server stehen, wo man will, Kabel liegen sichtbar im Raum, Einkaufen geht in wenigen Klicks, das Bild ist scharf und vor dem Tor liegt eine Straße.

### Phase 14: Server frei aufstellen ([Zusammenbau](features/server-assembly/design.md) Regel 12, D-018)
- [x] Sim: Server-Ort als freie Position + Drehung (`Placement`), Regalplätze bleiben; Spielstand v6 (alte Stände ohne Ort: Standardplatz vor dem Regal); Funktion hängt nicht vom Ort ab *(HandsOnAssemblyTests › Server_placed_anywhere_in_the_room_works_like_one_in_the_rack)*
- [x] Tragen: durchsichtiger Umriss beim Abstellen, rot bei Kollision oder schräger Fläche, Mausrad dreht in 15°-Schritten, G stellt ab *(gebaut, noch nicht im laufenden Spiel getestet)*
- [x] Abstellen auf Boden, Werkbank und jeder ebenen Fläche; Regal weiter über E am Regal (`shelf_slot_*`); E an einem frei stehenden Server öffnet Kabel, Einschalten, Aufheben *(gebaut, noch nicht im laufenden Spiel getestet)*
- [x] Sperre: Laufweg Tor → Rückwand und der Platz vor Werkbank und Stuhl bleiben auf dem Boden frei (Umriss rot)
- [x] Steckdosenleiste, Router und Switch ebenfalls tragbar und frei aufstellbar (E aufheben, G abstellen; Stecker bleiben drin); Router und Switch noch als Kiste, bis Modell 31 da ist *(HandsOnAssemblyTests › Power_strip_router_and_switch_can_be_carried_and_placed_anywhere)*

### Phase 15: Kabel durch den Raum ([Zusammenbau](features/server-assembly/design.md) Regel 13, D-019)
- [x] Sim: Kabel als Verbindung Buchse → Platz an Gerät mit Stützpunkten; Leisten brauchen Wand oder Leiste mit Strom, Switches den Router; im Spielstand (Version 7, alte Stände werden automatisch verkabelt); Abziehen eines laufenden Servers = Ausfall (Tests)
- [x] Rückseiten-Ansicht an jedem frei stehenden Server (Kamera schwenkt hinter den Server)
- [x] Kabelende an der Hand: Kabel rollt sich beim Gehen ab, liegt als Kurve auf dem Boden (Rohr-Mesh entlang Stützpunkten, Comic-Wellen)
- [x] Freie Plätze an Leiste, Wandsteckdose, Router, Switch leuchten auf; Einstecken, Abziehen; Geräte-Fenster für Leiste/Router/Switch
- [x] Kabel an Wände und Kabelkanäle clipsen, Kabelbinder (nur Optik); mehr Kalle-Kommentare *(Kabel in der Hand: E an Wand oder Decke clipst; teilen sich Kabel einen Clip, kommt ein Kabelbinder drum; Playtest offen)*
- [x] Hochheben eines verkabelten Servers zieht die Kabel ab; Kabel verlieren nicht beim Laden
- [x] Kabel neu verlegen, ohne es erst abzuziehen; Kabel bleibt beim Abziehen am Server hängen *(„Neu verlegen“ im Fenster; anderer Platz = umstecken)*
- [x] Router und Switch (Modell 31, in Phase 18 gebaut)
- [x] Stecker, Clip, Kabelbinder (Modell 31) aus [MODELLE.md](MODELLE.md); Buchsen als Empties im Servermodell statt fester Lage *(`port_power`, `port_network` in Blechkiste und Schnellwechsler)*

### Phase 16: Einkauf wie im echten Netz ([Gebrauchtmarkt](features/used-market/design.md) Regeln 10–12, D-020, D-025)
**Marktplatz (Sim, mit Tests)**
- [x] Dauerhafter Markt statt Tagesangebot: ca. 150 Inserate mit Laufzeit 1–7 Tage, Nachschub über den Tag (tags mehr als nachts), Ablauf; Zeitraffer beim Schlafen läuft mit
- [x] Alle Hardware-Stufen ab Start, gewichtet (45/30/12/10/3 %); „Neuheit“ × 1,5 bis zur Ruf-Schwelle, danach marktüblich und doppelt so häufig
- [x] Preisstreuung: normal 0,8–1,3, Schnäppchen 0,35–0,6, Wucher 1,6–2,5; andere Käufer schnappen Schnäppchen weg („Kevin“)
- [x] „Ungetestet/für Bastler“ (× 0,5, 30 % defekt) und Verkäufer-Sterne mit geschöntem Zustand bei 1–2 Sternen
- [x] Auktionen (30 %): Startpreis, Ende zur festen Zeit, Bietagent mit Höchstgebot, NPC-Bieter mit Limit 0,6–1,1 × Wert, Gebote vor allem in der letzten Stunde, Zuschlag zum zweithöchsten Gebot + 1 €; unbezahlt = 1 Tag Biet-Sperre
- [x] Bausätze „Komplett-Server“ als Bitbasar-Inserate (~5 %), immer kompatibel
- [x] Feste Bausätze bei der Blechbude *(je Stufe „Sparfuchs“ und „Volle Hütte“ zum Summenpreis)*
- [x] Spielstand Version 8: Inserate, Gebote, Beobachtungsliste, gespeicherte Suchen, Warenkörbe, Pakete; Umstellung alter Stände

**Warenkörbe und Versand (Sim, mit Tests)**
- [x] Eigener Warenkorb je Shop (Bitbasar, Blechbude), eigene Kasse; „Passt zu“-Prüfung im Warenkorb (rot mit Grund, blockiert nicht)
- [x] Bitbasar-Versand je Verkäufer: Spar 1,99 € (2–4 Tage, 10 % eingedellt), Standard 4,99 € (2 Tage), Express 12,99 € (1 Tag, nur ca. 50 % der Verkäufer); „Nur Abholung“-Inserate
- [x] Blechbude-Versand je Bestellung: Standard 5,99 € (ab 150 € frei, nächster Tag), Express 9,99 € (heute 18:00 bis 14:00 bestellt), Kurier 24,99 € (2 Spielstunden)
- [x] Pakete mit Status bestellt → verschickt → unterwegs → zugestellt; Stornieren bis zum Verschicken (nicht bei Auktionen)

**Oberfläche**
- [x] Bitbasar: Suche, Filter, Sortierung („endet bald“, „neu“, „Preis“), 20 Treffer pro Seite, Restlaufzeit und Gebote in jeder Zeile
- [x] „In den Warenkorb“ direkt in der Ergebnisliste; Warenkorb-Zähler in der Shop-Navigation
- [x] „Bieten“ direkt in der Ergebnisliste
- [x] Inseratseite: Auktionsbox mit Höchstgebot, „Ähnliche Artikel“ mit Preisen (Gespür), Verkäufer-Sterne
- [x] Gebotsverlauf auf der Inseratseite *(Spielstand Version 10: eigene Gebote mit Zeit)*
- [x] Kasse je Shop mit Versandauswahl, Lieferdatum und Summe; „Meine Käufe“ mit Paketstatus
- [x] Beobachten und gespeicherte Suchen mit Benachrichtigungen (Auktion endet in 1 Std, überboten, neuer Treffer)
- [x] Filter „Passt zu: <Server/Werkbank>“ oben in der Liste (im Warenkorb gibt es die Prüfung schon) *(eine Auswahl für Liste und Warenkorb)*
- [x] „Ersatz suchen“ in Serverliste und Wachhund bei defekten Teilen *(öffnet die Liste mit Teileart und `?passt=<Server>`)*
- [x] Lieferkarton zur Lieferzeit vor dem Tor (Modell 30, mehrere als Stapel), Kurier klingelt; reintragen optional
- [x] Desktop-Verknüpfung „Einkaufen“ *(Phase 17)*
- [x] Prüfen: Bot-Durchlauf (`PlaythroughTests`) erreicht das M2-Ziel weiter; Startgeld und Preise ggf. nachziehen

### Phase 17: Desktop überarbeiten ([Admin-PC-Desktop](features/admin-desktop/design.md) Regel 7, D-021)
- [ ] Beim eigenen Durchspielen notieren, was am jetzigen Desktop stört; Liste in der Feature-Notiz ergänzen
- [x] Desktop in voller Fensterauflösung statt hochskalierter Viewport-Textur; UI-Skalierung 100/125/150 % *(Einstellungen › Anzeige)*
- [x] Startseite „Übersicht“ mit Kacheln (Geld, Anfragen, Alarme, Server, Lieferungen, Garage); öffnet beim Anmelden
- [x] Symbole im Raster und gruppiert; Startmenü mit Suchfeld (Apps, Webseiten, Server)
- [x] Alle Apps auf das Comic-Theme umstellen, Greybox-Reste entfernen; Fenster-Animation
- [x] Benachrichtigungen mit Aktions-Knöpfen; Doppelklick auf Server öffnet Konsole mit `ssh` *(Serverliste, Wachhund, Task-Manager)*
- [x] Taskleiste mit größeren Symbolen, Vorschau (Fenstertitel beim Darüberfahren), Geld, Energie, Uhr
- [x] Bedienung wie ein gewohnter Windows-PC (D-028): Startknopf, Suche, angeheftete/laufende Apps, Kontextmenüs, Andocken halb/Viertel mit Vorschau, Größe an allen Kanten, Fenstermenü, „Desktop anzeigen“
- [x] Neue Apps: Dateien, Editor (Dokumente im Spielstand, Version 9), Rechner, Task-Manager *(sim.Tests/DesktopTests.cs)*
- [x] Vorschaubild der Fenster beim Darüberfahren über die Taskleiste (heute nur Titel) *(Ausschnitt aus dem letzten Bild; minimierte behalten ihr letztes Bild; Klick holt das Fenster nach vorn)*

### Phase 18: Grafik & Umgebung ([Notiz](features/graphics/design.md), D-022)
- [x] Auflösung: Render-Skalierung 1,0, Standard 1920 × 1080, `content_scale_mode = canvas_items`; MSAA 4× + FXAA; Grafik-Einstellungen im Pausemenü (Kantenglättung, Schatten, Vollbild, „Grafik niedrig“) in `user://settings.cfg` *(Auflösung folgt der Fenstergröße; eigene Auswahl erst mit dem Einstellungsmenü aus Phase 21)*
- [x] Schatten: Atlas 4096, weiche Schatten; Sonne als `DirectionalLight3D` mit 2 Kaskaden
- [x] Ganzkörperfigur `player_body` (Modell 29) als reiner Schattenwerfer (`CastShadow = ShadowsOnly`): stehen, gehen, tragen, sitzen, tippen
- [ ] Schattenfigur: trinken, greifen und Sonnen-Gag (Hand vor die Augen)
- [x] Alle Modelle mit dreifachem Polygon-Budget, Fasen und mehr Segmenten neu exportieren (`tools/blender/`, [MODELLE.md](MODELLE.md) 2.3; Blender 5.2) *(Texturen: die Modelle nutzen nur Flächenfarben)*
- [x] Router und Switch (Modell 31) statt Platzhalter-Kisten
- [x] Vorstadtstraße `street_scene` (Modell 28): Straße, Bürgersteig, 5 Häuser, Bäume, Laternen, Auto, Fahrrad, Hügel, Wolken; Einfahrt begehbar, Grenze am Bürgersteig mit Spruch
- [x] Tag und Nacht nach Spieluhr: Sonne, Himmel, Laternen und Hausfenster abends an
- [x] Umgebung nur zeichnen, wenn Tor offen oder Fenster im Blick
- [ ] Bildrate auf einem schwächeren Rechner messen (Ziel 60 fps)

### Phase 19: Zusammenbauen und Warten verbessern ([Zusammenbau](features/server-assembly/design.md) Regel 14, D-023)
- [x] Orbit-Kamera in der Nahansicht: rechte Maustaste umschauen, Grenzen oben/unten, nie unter die Tischplatte
- [x] Mausrad-Zoom zum Punkt unter dem Mauszeiger, Doppelklick rahmt ein Bauteil ein, Doppelklick ins Leere zurück
- [x] Verschieben mit mittlerer Maustaste oder Leertaste + Maus
- [x] Server drehen: A/D 90° um senkrechte Achse, W/S kippen, Q/E stufenlos; animiert mit Nachfedern; R zurücksetzen (Lösen/Festmachen jetzt auf L)
- [x] Tab springt zum nächsten Bauschritt und richtet Kamera und Server aus
- [x] Tastenleiste unten (H blendet aus)
- [x] Verdeckte Teile beim Darüberfahren durchsichtig umreißen *(WorkbenchView: Röntgen-Umriss ohne Tiefentest, Name als Tooltip)*
- [x] Sim: Wartung am Aufstellort erlaubt (Seitenteil, Platte, RAM), Board/CPU/Netzteil/NIC nur an der Werkbank *(HandsOnAssemblyTests › Drives_ram_and_side_panel_can_be_serviced_where_the_server_stands)*
- [x] „Aufschrauben“ an einem abgestellten Server (Regal oder frei) öffnet die Nahansicht vor Ort; Hot-Swap-Platten im Betrieb
- [x] Maus-Empfindlichkeit und „Y umkehren“ auch in der Nahansicht *(Einstellungen › Steuerung, gilt im Gehen und in der Nahansicht)*

### Phase 20: Steuerung intuitiv und per Maus ([GDD Direction „Steuerung“](GDD.md#direction), D-024)
- [x] Bestandsaufnahme: alle Tasten im Spiel auflisten (E, G, F, Tab, L, T, R, WASD in der Nahansicht …) und je einen Maus-Weg festlegen *([Steuerung](features/controls/design.md))*
- [x] Gemeinsame Eingabe-Schicht (Godot Input Map): Aktionen statt fester Tasten, Tasten frei belegbar, Maus und Tastatur lösen dieselbe Aktion aus *(Controls.cs; Einstellungen › Steuerung)*
- [x] Linksklick benutzt, hebt auf, baut ein, stellt ab (ersetzt E/G); Umriss und Hinweis mit Maussymbol beim Darüberfahren
- [x] Kurzer Rechtsklick öffnet am Objekt ein Kreismenü mit allen Aktionen; Rechts halten bleibt Umschauen (Nahansicht); Rechtsklick ins Leere oder beim Tragen = abbrechen/zurück *(Abweichung: ins Leere öffnet ein allgemeines Menü mit Laptop/Pause, beim Tragen eins mit Abstellen/Drehen; abbrechen nur mit Kabel in der Hand)*
- [x] Daumentasten Maus 4/5: zurück/weiter in Nahansicht, Desktop und Browser
- [x] Ziehen mit Rückmeldung: passende Ziele grün, unpassende rot mit Grund (Teile, Kabel, Warenkorb) *(Teile: `Server.CanInstall`, Test; Kabel und Warenkorb über Hinweis bzw. „Passt zu“)*
- [x] HUD-Hinweise und Tastenleiste zeigen wahlweise Maus- oder Tastensymbole (Einstellung)
- [x] Optional: Doppelklick auf Boden/Gerät = hinlaufen (Klick-zum-Laufen) *(gerade Linie, ohne Wegsuche)*
- [ ] Prüfen: ein Durchlauf bis zum ersten bezahlten Server nur mit Maus (außer Konsoleneingabe, die einen Klick-Weg hat, D-002)

### Phase 21: Icons und Menüs ([UI-ICONS.md](UI-ICONS.md), D-017, D-024)
- [x] Stil-Muster: 5 Probe-Icons (Geld, Konsole, Strom stecken, Schraube, Linksklick) in 16/32/64 px; Linienstärke und Palette festlegen, dann Rest
- [x] Icon-Skript `tools/icons/` erzeugt alle SVGs aus [UI-ICONS.md](UI-ICONS.md) Abschnitt 2 nach `game/assets/ui/icons/`, dazu eine Vorschau-Seite (nicht im Repo)
- [x] Zuerst die ca. 45 Icons, die heute ein Platzhalter-Zeichen haben (Spalte „heute“); dann Teile, Zustände, Alarme, Seiten-Logos
- [x] `Ui.Icon` in `Ui.cs`: lädt Icons nach Namen (SVG zur Laufzeit gerastert, scharf in jeder Größe); Hilfen `IconRect`, `IconLabel`, `Button(…, icon:)`
- [x] Platzhalter-Zeichen in HUD, Garage-Dialogen, Werkbank, Desktop, Apps, Browser und Benachrichtigungen durch Icons ersetzen
- [x] Desktop: App-Symbole, Startmenü, Fenster-Knöpfe, Tray mit Icons; Seiten-Logos in Tabs und Lesezeichen
- [x] Eingabe-Symbole (Maustasten, Tastenkappe) in Hinweiszeile und Tastenleiste: `Ui.Key` zeigt für „LMT“, „RMT“, „MMT“, „Rad“, „Doppelklick“, „Ziehen“, „M4/M5“ das Maus-Icon, sonst die Tastenkappe
- [x] Umschalter Maus/Tasten in Einstellungen › Steuerung
- [x] Neue Menüs aus [UI-ICONS.md](UI-ICONS.md) Abschnitt 3, die noch keine Phase haben: Einstellungen im Spiel (Grafik, Steuerung, Ton) aus dem Pausemenü erreichbar *(Reiter mit Icons, Esc geht zurück zur Pause; Maus-Empfindlichkeit 0,25–3×, „Y umkehren“, Lautstärke 0–100 %; in `user://settings.cfg`)*
- [x] Prüfen: jedes Icon in 16 px auf hellem und dunklem Grund erkennbar; keine Platzhalter-Zeichen mehr im Code (`grep` nach den Zeichen aus der Liste) *(übrig nur Pfeile in Tooltips wie „Alt+←“, der Link „← alle Artikel“ und der Aufkleber-Witz „Ich ❤ RAID“)*

### Phase 22: Nachbarschaft, eigenes Haus und Licht ([Notiz](features/graphics/design.md) Regeln 7–12, D-026)
Reihenfolge so, dass nach jedem Schritt etwas Sichtbares im Spiel ist. Modelle als eigenständige Blender-Skripte, die parallel gebaut werden können (je Skript eine Vorschau unter `docs/model-previews/`).
- [ ] Offene Frage klären: Wer wohnt im Haus (Pingel oder leer)?
- [x] Gemeinsame Bausteine in `tools/blender/common.py` bzw. neues `tools/blender/town.py`: Tür, Fenster (mit Sprossen, Bank, Gardine/Rollo, Glas + `_shine`), Regenrinne/Fallrohr, Satteldach mit Gaube, Klingel/Hausnummer, Briefkasten, Zaun, Baum rund/spitz
- [x] Neue Palettenfarben und Glanz-Ausnahmen (MODELLE.md 2.4/2.5); `Models.ApplyLook` setzt für `mat_glas`, `mat_lack_*`, `mat_chrom`, `mat_pfuetze` Toon-Glanz und niedrige Roughness, `mat_glanz` unbeleuchtet ohne Umriss
- [x] Server-Licht: kleines Licht je laufendem Server/Switch/Router, Farbe nach LED-Zustand (Betrieb, Platte, Fehler), Licht-Budget (nur die nächsten Server); Stromausfall schaltet alles aus
- [x] Monitor-Licht auf Tastatur und Stuhl
- [x] `garage_room` überarbeiten (Modell 8, Regel 9): Innen- und Außendetails, Verbindungstür mit Zettel und Lichtspalt, Außenlampe mit Bewegungsmelder, Pfütze
- [x] `player_house` bauen (Modell 32) und einsetzen; Klick auf die Verbindungstür mit Spruch; Pingels Fernseher-Flackern nachts
- [x] `street_scene` überarbeiten (Modell 28): fünf Haustypen, Straßenmöbel, Autos mit Glanz, Kurve/Kreuzung, Landmarken; Details je Haus unter `house_<n>_details` mit Sichtweite
- [x] Nachtlicht draußen: Laternen-Kegel, Lichtflecken unter Fenstern, Haustürlampen, Kalles Kellerfenster-LEDs, Licht aus dem offenen Tor auf die Einfahrt
- [x] Reflection Probes (Garage, Einfahrt) mit Neu-Rendern bei Tag/Nacht und Lichtschalter; SSR auf „Hoch“
- [x] Grafik-Stufen Niedrig / Mittel / Hoch („Licht & Spiegelungen“ im Pausemenü, „Grafik niedrig“ setzt Niedrig); Umschalten ohne Neustart *(nicht in Godot getestet: kein Godot auf dem Bau-Rechner)*
- [ ] Im Spiel prüfen: Import der drei glb, Glanz/Glanzstreifen, Lichtkegel durchscheinend, Server-Licht nachts, Probes, Sichtweite der Haus-Details
- [ ] Bildrate messen: offenes Tor bei Nacht mit 20 Servern, Ziel 60 fps auf „Mittel“; Budgets in der Notiz nachziehen

### Phase 23: Listenpreise und Komplettserver ([Hardware-Katalog](features/hardware-catalog/design.md) Abschnitt 7 Regel 5, [Gebrauchtmarkt](features/used-market/design.md) Regel 13, D-027)
- [x] Sim: Listenpreis = Marktwert × Listenfaktor der Stufe, gerundet auf 5 €, Mindestpreis je Kategorie (Tests: Q4 mit Marktwert 30 € kostet neu 150 €; eine CPU mit Marktwert 10 € kostet neu 80 €) *(CompleteServerTests)*
- [x] Blechbude und Bausätze zum Listenpreis; Hersteller-Datenblatt zeigt „UVP“; Bitbasar und Verkaufen bleiben beim Marktwert
- [x] Sim: Komplettserver-Inserate (~8 %) mit Teileliste, Zustand je Teil, fehlendem Teil / Bonus, Preis mit Ausschlacht-Faktor; ungetestet mit 20 % Defekt je Teil
- [ ] E1-Leasing-Server als Komplettserver: wartet auf die Stufen E1/E2 im Katalog (gibt es im Code noch nicht)
- [x] Sim: Kauf liefert einen fertigen Server (ohne System für Kunden), zerlegbar an der Werkbank; Spielstand Version 12
- [x] Inserat: volle Teileliste ab 4 Sternen, sonst grobe Angabe; Teile werden beim Aufschrauben aufgedeckt
- [x] Großer Lieferkarton (Modell 30, doppelte Größe)
- [x] Gag-Funde auf nicht gelöschten Platten mit `wipe` in der Konsole
- [x] Prüfen: Bot-Durchlauf (`PlaythroughTests`) erreicht das M2-Ziel weiter
- [ ] Im Spiel prüfen: Komplettserver kaufen, großer Karton, Server aufschrauben, `wipe`

### Phase 24: Netzwerkgeräte und Stapeln ([Hardware-Katalog](features/hardware-catalog/design.md) Abschnitt 10, [Zusammenbau](features/server-assembly/design.md) Regel 15, D-029)
**Netzwerkgeräte (Sim, mit Tests)** *(`sim/Parts/NetworkDevice.cs`, `Game.Network.cs`; Tests `NetworkDeviceTests`)*
- [x] Geräte-Modelle statt fester Werte: Hersteller, Modell, Stufe, Art (Router/Switch), Bauform (Desktop/19″), Ports, Watt, Lautstärke, gemanagt, Grundpreis; Tabelle aus dem Katalog; `Tuning.RouterPorts`/`SwitchPorts` entfallen
- [x] Start-Geräte heißen „Funkloch Kistchen 4“ und „Weichensteller Weiche 8“; alte Spielstände übernehmen sie (Spielstand-Version 11) *(Router steckt jetzt an einer „Internet-Dose“ (ein Platz), damit man ihn tauschen kann; alte Stände stecken ihn dort ein)*
- [x] Watt der Geräte zählt für Sicherung und Stromrechnung; laute Geräte zählen zum Lärm-Pegel *(`Game.NoiseLevel`; Rack-Server zählen erst, wenn es sie gibt)*
- [x] Verschleiß (halbe Netzteil-Rate), defektes Gerät nimmt alles dahinter vom Netz, einzelner Port kann ausfallen *(Ausfallwürfel wie Teile; ein Treffer ist zu 50 % nur ein Port [ANNAHME])*
- [x] Funkloch hängt sich auf (1 / 0,5 pro Woche); „Neu starten“ am Gerät (Fenster und Kreismenü); Wachhund-Meldung „Router antwortet nicht“
- [x] Bitbasar-Kategorie „Netzwerk“ (~10 %), alle Inserat-Regeln; Blechbude Stufe 1–3 zum Listenpreis; Paket „Switch + Router“ aus Firmenauflösung *(20 % der Netzwerk-Inserate [ANNAHME]; Listenpreis nur für Netzwerkgeräte, die übrigen Teile folgen mit Phase 23; Lieferungen stehen ausgesteckt neben dem Tor)*
- [x] Gemanagte Switches: Port-Status im Wachhund, Konsole `switch status <name>` *(Kurznamen router1, switch1 …; Port-Status auch im Geräte-Fenster; Wachhund meldet tote Ports nur bei gemanagten Switches)*

**Stapeln (Sim, mit Tests)** *(`Game.Stacking.cs`; Tests `StackingTests`)*
- [x] Gerät steht auf einem anderen (Bezug im Spielstand); Prüfung Auflage ≥ 70 %, Gewichtsklasse, max. 4 Ebenen, Oberkante ≤ 1,9 m
- [x] Nur oberstes Gerät aufheben; Kabel ziehen mit
- [x] Stapel-Wärme: Verschleiß × 1,2 für laufende Server mit laufendem Gerät obendrauf
- [x] Flaches Gerät auf Server im Regalplatz

**Spiel und Modelle**
- [x] Tragen-Umriss rastet auf `anchor_stack_top` ein, rot mit Grund; Wackeln ab Ebene 4; Kalle-Sprüche *(Umriss mittig, Mausrad dreht relativ zum unteren Gerät; Grund steht in der Hinweiszeile; Demo `--demo-stapel --look=stapel`)*
- [x] 12 Netzwerk-Modelle (MODELLE.md 33) in `tools/blender/`; `anchor_stack_top` für Server und Geräte; Server-/Geräte-Licht (D-026) für alle Modelle *(Geräte-Licht rot, wenn es hängt)*
- [x] Logos für Funkloch, Weichensteller, Knotenpunkt (`docs/features/hardware-catalog/logos/`)
- [x] Prüfen: Bot-Durchlauf (`PlaythroughTests`) erreicht das M2-Ziel weiter *(Bot startet hängende Router neu; alle drei Seeds an Tag 9)*
- [x] Hersteller-Seiten `funkloch.gx`, `weichensteller.gx`, `knotenpunkt.gx` mit Datenblättern und UVP, Seiten-Logos
- [ ] Im Spiel prüfen: Stapeln per Maus, Router tauschen an der Internet-Dose, Fenster mit Port-Status

### Phase 25: Adressen und Geräte-Weboberflächen ([Netzwerk-Verwaltung](features/network-admin/design.md) Regeln 1–5, D-030; braucht Phase 24)
**Sim (mit Tests)**
- [x] Adressen für Router (.1), Admin-PC (.2), gemanagte Switches (.3–.9), Server (ab .10); Typenschild-Daten; Spielstand Version 13 *(NetAdminTests)*
- [x] Geräte-Zugang mit Standard-Passwort je Hersteller, `passwd`, Warnung bei Standard-Passwort
- [x] Geräte-Konsole über `ssh admin@<ip>`: `show status/ports/clients`, `port up/down`, `reboot`
- [x] Router: Firewall-Regeln und Portfreigaben; Kunde ohne Freigabe nach Schonfrist nicht erreichbar; Funkloch gibt automatisch frei, Knotenpunkt blockiert; Warnung bei offenen Ports ohne Dienst
- [x] Gemanagte Switches: VLANs anlegen, Ports zuordnen; Server im falschen VLAN nicht erreichbar; Aussperren und Reset am Gerät
- [x] Kundenanfragen „eigenes Netz“ (ab Ruf 40, +20 %), nur mit gemanagtem Switch annehmbar

**Oberfläche**
- [x] Surfbrett: lokale Adressen, Login-Seite, Fehlerseite ohne Kabel/Gerät aus
- [x] Weboberflächen im Look je Hersteller (Funkloch bunt mit Werbung, Weichensteller blau, Knotenpunkt grau mit vielen Tabs): Router (Übersicht, Firewall, Portfreigaben, Neustart, Firmware-Gag), Switch (Ports, VLANs, Neustart)
- [x] Kunden-Fenster: „Erreichbarkeit prüfen“ setzt fehlende Freigaben mit einem Klick
- [x] Wachhund-Warnungen: Standard-Passwort, offener Port ohne Dienst
- [ ] Im Spiel prüfen: Anmelden, Switch-Seiten (Ports, VLANs), Aussperren und Reset, Kunde mit eigenem Netz

### Phase 26: DNS ([Netzwerk-Verwaltung](features/network-admin/design.md) Regel 6, D-030)
- [ ] Offene Frage klären: Kunden-Domains als neue Kunden-Bedingung (mit Ludo)
- [ ] Sim: DNS-Server je Server (Standard Router), `resolvectl dns <ip>`, `/etc/resolv.conf`; Namensauflösung über diesen DNS; Fehler bei `apt install`, `ssh`/`ping` per Name und Kundendiensten mit Domain; `journalctl` „It was DNS.“ (Tests)
- [ ] Sim: `apt install bind9` mit `dns add/del/list`; Router-DNS (Funkloch nur `*.lan`, Knotenpunkt auch Domains); mehrere DNS-Server
- [ ] Sim: Kunden-Domains ab Ruf 30, DNS-Eintrag nötig, Schonfrist; Umzug braucht neuen Eintrag
- [ ] Oberfläche: DNS-Seite in der Router-Weboberfläche, DNS im Server-Fenster (Klick-Weg), Kunden-Domains im Browser aufrufbar mit Gag-Seiten
- [ ] Wachhund: „DNS antwortet nicht“

### Phase 27: Schaltzentrale ([Netzwerk-Verwaltung](features/network-admin/design.md) Regel 7, D-030; braucht Phasen 25 und 26)
- [ ] Sim: `apt install schaltzentrale` (2 GB RAM, 0,5 Kern), `zentrale-agent`, Server und Netzwerkgeräte hinterlegen (falsches Passwort = rot) (Tests)
- [ ] Sim: Auto-Neustart nach 2 Spielminuten ohne Antwort; geplanter Neustart; RAID-Rebuild anstoßen; DNS-Server für viele Server setzen; Kunden umziehen
- [ ] Sim: Ausfall des Zentrale-Servers stoppt nur Oberfläche und Auto-Neustarts; Warnung vor dem Zerlegen
- [ ] Oberfläche: Schaltzentrale im Browser (`:8080` bzw. `zentrale.lan`) mit Server- und Netzwerk-Seiten; Änderungen gehen an die Geräte
- [ ] Kalle-Tipp ab 5 laufenden Servern; Wachhund „Schaltzentrale nicht erreichbar“
- [ ] Prüfen: Bot-Durchlauf (`PlaythroughTests`) erreicht das M2-Ziel weiter; alte Spielstände laufen (Adressen, DNS = Router, Funkloch-Freigaben für bestehende Kunden)

### Phase 28: Geld, Aufträge und Bank ([Kunden](features/customers/design.md) Regeln 5, 15–17, [Bank](features/bank/design.md), D-031)
- [x] Sim: Tagesabrechnung um Mitternacht (Tagespreis anteilig zur aktiven Zeit, Strom des Tages, Raten, Dispozinsen); Wochenbericht mit SLA, Ruf und Gutschriften bleibt wöchentlich; Spielstand-Version erhöhen (Tests)
- [x] Tagesabrechnung als kurze Mail und auf `sparschwein.gx`; Übersicht-Kachel „nächste Abrechnung“ auf Mitternacht; Kalle erklärt die erste
- [x] Sim: `migrate <kunde> <server>` mit Prüfung wie Bereitstellung, Dauer nach Speicher, Ausfallzeit zählt (Tests)
- [x] Sim: `cancel <kunde>` (Ruf −10, Abschiedsmail) und „nicht verlängern“ ohne Ruf-Verlust; Server mit Kunden verkaufen nur nach Umzug oder Kündigung (Tests). *Ganze Server kann man nicht verkaufen; einlagern geht mit Kunden schon heute nicht (Lager-Update).*
- [x] Konsole `contracts` (Liste mit Einnahmen, SLA, Restlaufzeit)
- [x] App „Aufträge“ (Desktop, Startmenü, Kachel in der Übersicht): Summen heute/Tag/Woche, Strom, Gewinn; Zeilen mit Status, SLA-Ampel, Restlaufzeit; Umziehen, Kündigen, Nicht verlängern; Umziehen auch in der Serverliste
- [x] Sim: Kredite nach Ruf (Rahmen, max. 2, Zins je Woche, tägliche Rate, früh zurückzahlen ohne Strafe), geplatzte Raten mit Mahngebühr und Sperre, Dispozinsen (Tests)
- [x] `sparschwein.gx`: Seiten Konto (Umsätze 7 Tage, Tagesabrechnungen), Kredit (Rechner, Rückfrage, Bonitäts-Gag, Schweinchen-Score), laufende Kredite mit „Zurückzahlen“; Mahnungen im Briefkasten
- [x] Prüfen: Bot-Durchlauf (`PlaythroughTests`) erreicht das M2-Ziel weiter; alte Spielstände laden (`BankTests`)
- [ ] Bot-Durchlauf mit und ohne Kredit vergleichen (Bank, offene Frage)
- [ ] Handtest im Spiel: Tagesabrechnung um Mitternacht, App „Aufträge“ (Umziehen, Kündigen, nicht verlängern), Kredit aufnehmen und zurückzahlen

### UX-Update: weniger Klicks, bessere Serververwaltung
- [x] Sim: Server auch offen oder halb gebaut tragen ([Server-Bau](features/server-assembly/design.md) Regel 12); offen abgestellt zeigt das Innenleben
- [x] Sim: `RenameServer` / `hostnamectl set-hostname` (Freigaben und Alarme ziehen mit), `apt install` mit mehreren Paketen als ein Job, `CanProvision`, `BestServerFor`, `ServersWithRoomFor`, `SetupPackages`, `PlugIn` (Tests in `UxTests`)
- [x] Tasten: T läuft zum Admin-PC und setzt sich; F1–F4 öffnen Serverliste, Konsole, Briefkasten, Wachhund (frei belegbar); Hochfahren immer überspringbar, Passwortfeld mit Fokus; Tab-Ergänzung mit gemeinsamem Anfang und Kandidatenliste, auch Geräte
- [x] Serverliste: Kunden, freie Kerne/RAM/Platte, offen/unfertig, Sortieren, Umbenennen, „Einrichten“
- [x] Briefkasten: „Passt auf …“ bei Anfragen, „Bereitstellen auf <bester Server>“, nur passende Server, fehlende Dienste mit einem Klick
- [x] Kreismenü am Server: Anschließen, Einschalten/Herunterfahren, Ersatz suchen; „Anschließen“ auch im Server-Fenster
- [ ] Handtest im Spiel: T zum PC, F1–F4, Umbenennen, Einrichten, Bester Server, halbfertigen Server tragen und wieder auf die Werkbank

### Lager-Update: Lagerregal, Bett, Packpferd, Ausschlachten
- [x] Modelle `storage_shelf`, `moving_box`, `parts_bin`, `bed` ([MODELLE.md](MODELLE.md) 4.8)
- [x] Sim: Server einlagern (`StoreServer`, 6 Plätze, Spielstand speichert den Platz), Ausbauen mit einem Klick (`StripPart`, `StripOrder`, `StripSeconds`), Packpferd (`BuyPackpferd`) (Tests in `StorageTests`)
- [x] Lagerregal in der Ecke rechts vorn: Server auf den unteren Böden, Kisten und Umzugskartons mit Anzahl, Lager-Fenster mit Herausnehmen und Verkaufen
- [x] Werkbank: Ausbauen je Teil mit Wert, „Alles ausbauen“
- [x] Bett in der Ecke links vorn; Ausbaustufen heißen jetzt Matratze und Topper
- [x] `packpferd.gx` mit 1-Klick und Galopp
- [ ] Handtest im Spiel: Server einlagern und herausnehmen, Ausbauen an der Werkbank, Packpferd-Lieferung kommt an

## M-Koop: Mehrspieler ([Notiz](features/multiplayer/design.md), D-032)
Reihenfolge ist Pflicht: Phase 29 zuerst, und zwar möglichst früh, weil jedes neue Feature weitere direkte Aufrufe aus `game/` in die Simulation bringt. Phase 29 ändert am Einzelspieler nichts Sichtbares.

### Phase 29: Fundament im Einzelspieler (Technik 1, 3)
- [x] Sim: `GameCommand`-Records für alle ändernden Aktionen (Kaufen, Einbauen, Tragen, Kabel, Konsole, Kaffee, Schlafen …) mit Spieler-Id; `Game.Execute(cmd)` gibt das `ActionResult` zurück; Befehle als JSON speicherbar (Tests in `CommandTests`: jeder Befehl hin und zurück, per Reflection auch neue)
- [x] Client: alle ändernden `Game`-Aufrufe in `game/scripts` auf `Execute` umstellen; Prüfung im CI: die ändernden Methoden sind `internal`, der CI-Build von `game/` scheitert also an jedem direkten Aufruf (statt einer Liste erlaubter Lese-Methoden). Demos nutzen den Befehl `Cheat`.
- [x] Sim: Spieler-Zustand je Spieler (`PlayerState`: Name, Farbe, Ort, Energie, Müdigkeit, Bett/Schlaf, getragenes Ding, Laptop, Konsolen-Sitzungen); Einzelspieler = Spieler 1; Spielstand-Version 15, ältere Stände werden Spieler 1. Bett und Kaffeemaschine bleiben gemeinsam; die Regeln rechnen für den Spieler des Befehls, sonst Spieler 1 (nie für den lokalen Rechner)
- [x] Sim: feste Ids für alles, worauf Befehle zeigen: Teile, Server, Aufträge, Anfragen neu (`Game.AssignIds` nach jedem Befehl und Simulationsschritt, im Spielstand); Geräte, Inserate, Pakete, Kredite, Alarme hatten schon Ids; Kabel hängen an Server oder Gerät
- [x] Sim: Prüfsumme der Welt (`Game.StateHash()`, Kommazahlen auf 4 Stellen) über das Spielstand-Format; Reihenfolge-Prüfung: kein `GetHashCode`, Zufall nur über `GameRandom`; Test (`LockstepTests`): ein zweiter `dotnet`-Prozess spielt denselben Bot-Durchlauf mit denselben Befehlen, Prüfsummen 72 Spielstunden lang gleich. Client stellt die Kultur fest auf de-DE (Zahlen in Spieltexten)
- [x] Prüfen: alle Tests grün, Bot-Durchlauf unverändert
- [ ] Handtest im Spiel: Einzelspieler fühlt sich gleich an (Werkbank, Tragen, Kabel, Konsole, Laptop, Markt, Demos `--demo-…`)

### Phase 30: Sitzung und Netz (Technik 2–5)
*Stand 2026-12-10: erste spielbare Fassung. Ein Spieler hostet im eigenen Spiel (`HostSession`, TCP-Port 24680), Mitspieler treten per IP bei (`ClientSession`). Statt ENet: TCP mit JSON-Zeilen in `sim/Net`, ohne Godot testbar. Statt „…“-Zustand: `Execute` wartet beim Mitspieler auf die Bestätigung (im LAN wenige ms, höchstens 5 s), damit die Oberfläche unverändert bleibt. Tests: `SessionTests`.*
- [ ] Sim `sim/Net/`: Nachrichten (Hallo mit Version und Name, Willkommen mit Stand, Befehl, Befehl bestätigt mit Nummer und Zeitpunkt, Zeit bis t, Prüfsumme, Abgleich, Figur, Chat, Tschüss); Host-Sitzung und Client-Sitzung; Test-Leitung im Speicher mit Verzögerung (Tests: zwei und vier Spieler, gleiche Prüfsummen nach 3 Spieltagen Bot-Durchlauf)
- [ ] Sim: Abgleich bei abweichender Prüfsumme und beim Beitritt (Tests: absichtlich verfälschter Client wird repariert)
- [ ] Client: ENet-Anbindung (Host auf Port, Beitritt per Adresse), Befehle mit „…“-Zustand bis zur Bestätigung, Meldungen für falsche Version, volles Spiel, falsches Passwort, Abbruch
- [x] Prüfen: zwei Spiele auf einem Rechner (localhost): `--name=Pia --host` und `--name=Lars --join=127.0.0.1`, 40 s ohne Abgleich
- [ ] Prüfen: zwei Rechner im LAN
- [ ] Rest: Chat, Test-Leitung mit Verzögerung, Test mit vier Spielern (Passwort und höchstens 4 Spieler sind drin)

### Phase 31: Mitspieler sehen
- [ ] Modell Spielfigur mit Farbe (Latzhose, Kappe) und Namensschild, Lauf-, Trage-, Sitz-, Schlaf- und Winke-Animation ([MODELLE](MODELLE.md))
- [ ] Figuren aus den 20-Hz-Updates mit Glättung; Getragenes in der Hand des anderen; gezogenes Kabel sichtbar *(Stand: Kapsel in Spielerfarbe mit Namensschild, 10 Hz mit Glättung; Getragenes und Kabel fehlen noch)*
- [ ] Belegt-Anzeige: Stuhl am Admin-PC, Werkbank, Server in Wartung; Hinweis mit Name (Regel 5); Monitor eines belegten PCs zeigt „Ludo arbeitet“ statt des fremden Desktops [ASSUMPTION]
- [ ] Figuren schieben sich sanft weg (Edge case)

### Phase 32: Zusammen arbeiten (Regeln 4–6, 9, 10, 12)
- [ ] Sim: Belegungen (Stuhl, Werkbank, Wartung, Tragen, Kabel) mit Freigabe bei Abbruch (Tests)
- [ ] Sim: Konsole je Spieler; `who`, `wall`, `last`; Log-Zeilen mit Spielername; Kontoauszug und Käufe mit Name (Tests)
- [ ] Zweiter Admin-PC mit Tisch im Blechbude-Shop, frei aufstellbar; Fensteranordnung je Spieler, Dateien gemeinsam
- [ ] Team-Chat (Enter) und Quassel-Kanal „Team“; Markierung „Hier gucken!“ im Kreismenü
- [ ] Wochenbericht-Abschnitt „Team“ mit Gag-Titeln; Gags aus Regel 12

### Phase 33: Zeit, Schlaf, Pause (Regeln 7, 8, 11)
- [x] Sim: Zeitraffer nur, wenn alle schlafen; allein schlafen in Echtzeit; Alarme wecken alle Schlafenden (Tests)
- [ ] Pausemenü ohne Anhalten, „Pause für alle“ nur beim Host; Speichern/Beenden nur Host *(Stand: Esc hält zusammen nicht an, nur der Host speichert; „Pause für alle“ fehlt)*
- [ ] Verbindung weg: Figur 2 min „Zzz“, Getragenes fällt, Belegungen frei; Wiederkommen holt den alten Zustand (Tests in `sim/Net`) *(Stand: Getragenes fällt sofort, gleicher Name = derselbe Spieler; „Zzz“ fehlt)*

### Phase 34: Menüs und Beitreten (Regeln 2, 3)
- [ ] Hauptmenü „Mitspielen“: Hosten (Spielstand, Port, Passwort, max. Spieler), Beitreten (Adresse:Port, Name, Farbe); letzte Adressen merken; Profil (Name, Farbe) in `user://profile.json` *(Stand: Esc-Menü „Zusammen spielen“ mit Name, Hosten, Beitreten per Adresse[:Port]; Farbe automatisch)*
- [ ] Spielerliste mit Ping (Tab gedrückt halten), Host kann Spieler entfernen
- [ ] Hilfe-Seite in der Nerdpedia: Portfreigabe und VPN erklärt, mit Witz

### Phase 35: Koop-Test
- [ ] Zwei Rechner im LAN, dann über Internet (Portfreigabe), gemischt Windows und Linux; Abgleiche zählen (sollten fast nie nötig sein), Bandbreite messen
- [ ] Koop-Playtest mit 2–3 Leuten *(braucht echte Menschen)*; Zahlen aus der Notiz nachziehen, Frage „mehr Kunden mit mehr Spielern?“ entscheiden

## Minijobs zum Selbermachen ([Nebenjobs](features/side-jobs/design.md) Regeln 5–12, D-033)
Unabhängig von M-Koop; kann parallel laufen.

### Phase 36: Grundlage in der Simulation
- [ ] Sim: Job-Zustand (Adressen, Ladung, Zustellen, Fehler, Zeit, Sterne, Lohn), Annehmen nur mit leeren Händen, Aufgeben ohne Lohn, Abbruch beim Laden (Tests)
- [ ] Sim: Job-Tempo der Spielzeit; im Koop aus (Tests)
- [ ] Sim: Jobbörse mit Ort, Dauer und Lohnspanne; Zeitung nur bis 10:00, Pakete bis 20:00; alte Text-Jobs Drucker, Fotos, Vereinsheim raus (Tests)
- [ ] Oberfläche: Job-Streifen oben, Ende mit Sternen und Witz-Sprechblase

### Phase 37: Draußen-Jobs
- [ ] Grafik: 10 Adressen mit Briefkasten, Klingel und Namensschild; Lieferwagen; Zeitungs- und Paket-Modelle (Offene Frage: Häuser auf der eigenen Seite?)
- [ ] Grenze im Job bis Kurve und Kreuzung, zurück an der Einfahrt
- [ ] Zeitung austragen: Abo-Zettel, Einstecken und Werfen
- [ ] Pakete austragen: Tragen nach Gewicht, Klingeln, Nachbar oder Karte, ein Paket für dich
- [ ] Flyer verteilen: „Keine Werbung“ beachten, Anfrage-Chance je Flyer
- [ ] Im Spiel prüfen: jede Tour einmal mit 3 Sternen und einmal mit Fehlern

### Phase 38: Garagen-Jobs
- [ ] Nachbars PC: Rechner auf die Werkbank, zufälliger Fehler (Staub, RAM, Kabel, Teil), Piepton-Hinweis
- [ ] Omas WLAN: Router an der Werkbank, Weboberfläche am Admin-PC, eigenes Passwort = Extra-Stern (braucht Phase 25)
- [ ] Im Spiel prüfen: beide Jobs von Annehmen bis Lohn

## Später: Playtests (nach dem Merge von M2)
- [ ] Startzahlen in den Feature-Notizen beim ersten Durchspielen prüfen (laufend, keine Blockade). *Stand 2026-12-09: Bot-Durchlauf `sim.Tests/PlaythroughTests.cs` (3 Seeds) kommt mit 800 € in 13–14 Spieltagen auf 5 laufende Server mit Plattenausfall, Tiefststand 310–340 €. Ersetzt nicht das eigene Durchspielen.*
- [ ] 1–2 Freunde testen lassen (ohne Erklärung) und Notizen machen *(braucht echte Menschen)*
- [ ] Selbst spielen, dann 1–2 Freunde ohne Erklärung; Zahlen in den Feature-Notizen nachziehen *(braucht echte Menschen; Vorarbeit: Bot-Durchlauf siehe oben, alle neuen Werte sind in den Feature-Notizen als [ASSUMPTION] markiert)*

## Später (M3+, noch nicht planen)
Spezialisierung · Standorte · Netzwerk & Racks · Automatisierung · Personal · Ereignisse · Versus-Mehrspieler · Einladungscode/Spieleplattform
