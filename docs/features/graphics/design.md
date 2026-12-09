# Grafik & Umgebung

**Status:** designed (Überarbeitung D-026) · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · Modelle: [MODELLE.md](../../MODELLE.md)

Das Spiel soll schärfer und lebendiger aussehen, ohne den Comic-Look (D-008) aufzugeben: höhere Bildauflösung, feinere Modelle, ein Schatten der ganzen Spielfigur und eine Nachbarschaft vor dem Garagentor (D-022). Dient Pillar 5 (Charakter, Humor) und macht die Garage zu einem Ort in einer Welt statt zu einer Kiste im Nichts.

## Rules
1. **Bildauflösung:** Das Spiel rendert in der vollen Auflösung des Bildschirms (Render-Skalierung 1,0), Standard 1920 × 1080, bis 4K. Kantenglättung MSAA 4× plus FXAA für die Umrisslinien; in den Einstellungen wählbar (Aus / 2× / 4× / 8×). Die UI skaliert mit (Godot `content_scale_mode = canvas_items`), Schrift bleibt scharf. Der Admin-PC-Desktop läuft in derselben Auflösung wie das Spielfenster (siehe [Admin-PC-Desktop](../admin-desktop/design.md) Regel 7).
2. **Feinere Modelle:** Alle Modelle werden mit höherem Polygon-Budget neu exportiert (siehe Numbers und [MODELLE.md](../../MODELLE.md) 2.3): runde Dinge (Lüfter, Kabel, Tasse, Ente, Hände) mit mehr Segmenten, Kanten mit kleiner Fase, damit der Umriss-Shader saubere Linien zieht. Kleinteile, die man an der Werkbank aus 20 cm Nähe sieht (CPU, RAM, Board, Stecker, Schrauben), bekommen die meisten Details. Flache Farben bleiben (D-008); Texturen für Ausnahmen (Aufdrucke, Flyer, Schilder) bis 1024 × 1024 px.
3. **Schatten der ganzen Figur:** Die Spielfigur hat einen vollständigen Körper (Kopf, Hoodie, Beine, Schuhe), der für die eigene Kamera unsichtbar ist und nur Schatten wirft (`CastShadow = ShadowsOnly`). Er läuft mit derselben Animation wie die Ego-Arme (gehen, tragen, tippen, trinken, sitzen). Ergebnis: Unter Neonröhre, Werkbanklampe und Sonne sieht man den Schatten der ganzen Figur an Boden und Wand, nicht nur zwei schwebende Arme.
4. **Schattenqualität:** Schatten-Atlas 4096 px, weiche Kanten (Soft Shadows, mittlere Stufe). Lampen in der Garage werfen Schatten; die Sonne draußen ist ein `DirectionalLight3D` mit 2 Kaskaden bis 40 m, damit Häuser und Bäume vor dem Tor Schatten werfen.
5. **Umgebung vor der Garage:** Durch das offene Tor (und das Fenster) sieht man eine Vorstadtstraße im Comic-Stil. Sie ist nur Kulisse: man kann vor die Garage auf die Einfahrt gehen, aber nicht weiter (unsichtbare Grenze am Bürgersteig, Kalle-Spruch: „Wo willst du hin? Deine Server brauchen dich.“). Inhalt:
   - Straße mit Bürgersteig, Bordstein, Zebrastreifen, Gullydeckel, Straßenlaternen (gehen nachts an).
   - Gegenüber 3–5 Häuser mit Vorgärten, Zäunen, Hecken, Briefkästen; alle etwas schief (D-008). Ein Haus hat eine Satellitenschüssel, eins ist Kalles Haus (Klingelschild „K. Kabel“).
   - Bäume, Büsche, Mülltonnen, ein parkendes Auto, ein Fahrrad am Zaun.
   - Dahinter Hügel, weitere Dächer als einfache Silhouetten und ein Himmel mit Comic-Wolken; Tag und Nacht nach Spieluhr (Sonne, Laternen, Fenster der Häuser leuchten abends).
   - Kleines Leben (später, nicht nötig für den Start): Nachbar mäht Rasen, Katze auf dem Zaun, Paketbote bringt Bitbasar-Lieferungen.
6. **Leistung:** Die Umgebung ist eine eigene Szene mit wenig Details (Budget siehe Numbers), weit Entferntes als flache Silhouetten. Bei geschlossenem Tor wird sie nicht gezeichnet (Sichtbarkeit am Tor-Zustand).

### Überarbeitung Nachbarschaft, Garage und eigenes Haus (D-026)
Die erste Straße (Phase 18) ist eine Bühne aus Klötzen: fünf gleiche Häuser, leere Rasenfläche, keine Türen, die nach Tür aussehen. Ziel der Überarbeitung: **gleicher Comic-Look (D-008), aber viel mehr kleine Dinge, die man beim zweiten Hinsehen entdeckt.** Faustregel: Alles, was man in echt aus 5 m erkennt (Klinke, Klingel, Hausnummer, Regenrinne, Fensterbank, Gardine), ist als eigene Form da. Alles Kleinere ist weggelassen oder aufgemalt.

7. **Eigenes Haus an der Garage:** Links an die Garage (−X) wird ein Wohnhaus gebaut, zu dem die Garage gehört (Modell 32 `player_house`). Es teilt sich die linke Garagenwand und steht mit der Front zur Straße (+Z) in einer Flucht mit dem Tor, etwas zurückgesetzt.
   - **Geschichte [VORSCHLAG]:** Es ist dein Haus, aber du hast es untervermietet, um die ersten 800 € zusammenzukratzen. Deshalb schläfst du in der Garage (passt zu [Schlafen](../sleep/design.md)). Der Untermieter, Herr Pingel, ist nie zu sehen, aber zu hören und zu lesen: Klingelschild „Pingel / (Garage: Chef)“, Zettel an der Verbindungstür („Die Lüfter sind ZU LAUT. MfG Pingel“), nachts flackert bei ihm der Fernseher. Spätere Gags (nicht für den Start): Zettel wechseln mit der Lautstärke der Server, Pingel klopft bei Lärm.
   - **Von außen:** zweistöckig, Satteldach mit Gaube, Haustür mit Vordach, Stufen, Fußmatte („Kein Zutritt für Bugs“), Klingel mit Namensschildern, Hausnummer 42, Briefkasten an der Wand, Außenlampe neben der Tür, Fenster mit Fensterbänken, Gardinen und Blumenkasten, Regenrinne und Fallrohr, ein Kellerfenster, Gasuhr-/Stromzählerkasten an der Seite. Vorgarten mit Weg, kleinem Beet, Gartenzwerg mit Netzwerkkabel in der Hand.
   - **Von innen (Garage):** In der linken Garagenwand eine Verbindungstür zum Haus (Holz, Klinke, Türschild, Zettel von Pingel). Sie ist zu und lässt sich nicht öffnen; Klick: Kalle-Spruch („Da wohnt jetzt Pingel. Lass den Mann in Ruhe.“). Darunter ein Lichtspalt, wenn Pingel abends Licht an hat. Lage: freie Stelle zwischen Kaffee-Ecke und Schlafplatz (beim Bau gegen `anchor_coffee_corner` und den Schlafplatz prüfen).
   - Das Haus ist nicht begehbar. Begehbarer Bereich bleibt Einfahrt bis Bürgersteig (Regel 5).
8. **Nachbarschaft neu (Modell 28 überarbeitet):**
   - **Häuser verschieden statt fünfmal gleich.** Fünf Bautypen, jeder mit eigenem Witz: (a) Bungalow mit Flachdach und Solarzellen, (b) hohes Spitzdachhaus mit zwei Gauben und Erker, (c) Kalles Haus: Antennenwald auf dem Dach, ein Kabel quer über den Vorgarten, nachts blinken grüne LEDs im Kellerfenster (sein Homelab), Klingelschild „K. Kabel“, (d) penibles Haus mit Gartenzwergen, akkurat geschnittener Hecke und Trampolin, (e) Doppelhaushälfte mit eigener Garage und Wohnwagen in der Einfahrt. Haus 4 rechts (durchs Fenster) wird Typ (d), damit man durchs Garagenfenster den Zwerg sieht.
   - **Jedes Haus hat:** Haustür mit Rahmen, Füllungen, Klinke, Briefschlitz, Klingel, Hausnummer, Stufe, Vordach oder Lampe; Fenster mit Rahmen, Sprossen, Fensterbank, Gardine oder Rollo halb unten; Regenrinne, Fallrohr, Schornstein; Gartenweg, Briefkasten, Mülltonnen-Box. Kein Detail doppelt in gleicher Lage: Rollos, Gardinen und Blumenkästen werden pro Haus gewürfelt (fester Seed).
   - **Straße:** Gullys an beiden Bordsteinen, Schachtdeckel, abgesenkter Bordstein an jeder Einfahrt, Fugen im Gehweg (Platten als Linien), Straßenschild „Platinenweg“ (erfunden), Tempo-30-Schild, eine Parkbank, ein grauer Verteilerkasten mit Aufkleber „Glasfaser kommt bald!“ (vergilbt), ein Hydrant, eine Bushaltestelle am linken Rand mit Fahrplan-Aushang. Zwei Autos (eins mit Dachbox), ein Fahrrad, ein Roller.
   - **Natur:** Bäume in zwei Formen (rund und spitz), Büsche, Blumenbeete mit Farbtupfern, Laub unter den Bäumen, etwas Unkraut in den Gehwegfugen.
   - **Tiefe:** Am Straßenende links eine Kurve und rechts eine Kreuzung, damit die Straße nicht am Rand der Welt endet. Dahinter wie bisher Hügel und Dächer als Silhouetten, neu: ein Funkmast und ein Kirchturm als Landmarken.
9. **Garage detaillierter (Modell 8 überarbeitet):** Innen: Torrahmen mit Laibung und Führungsschienen, Federn und Seilzug am Schwingtor, Stromzähler neben der Unterverteilung, Regale mit Kartons und alten Farbdosen über der Werkbank, Haken mit Verlängerungskabel, Feuerlöscher an der Wand (Pillar-5-Gag: Aufkleber „Für Netzteile“), Spinnweben in den Ecken, Fußleisten, Lüftungsgitter, Kratzer und Reifenspuren am Boden. Außen: Putz mit Sockel, Regenrinne und Fallrohr, Außenlampe über dem Tor mit Bewegungsmelder, Hausnummer 42a, Garagentor mit Griff, Schloss und Lüftungsschlitzen auch außen, Einfahrt mit Pflasterfugen und Ölfleck.
10. **Spiegelungen:** Der Look bleibt flach (Roughness 1), aber **ausgewählte Materialien glänzen** (MODELLE.md 2.4, Ausnahmen):
    - Glas (Fenster aller Häuser, Garagenfenster, Autoscheiben, Monitor), Lack (Autos), Chrom (Klinken, Radkappen, Laternen), die Pfütze/der Ölfleck auf der Einfahrt.
    - **Gemalter Comic-Glanz:** Auf jeder Glasfläche liegen zwei schräge weiße Streifen als eigene flache Meshes (Material `glanz`, unbeleuchtet, 30 % deckend). Das ist der Haupt-Effekt und kostet fast nichts; er funktioniert auch auf „Grafik niedrig“.
    - **Echte Spiegelung (ab Grafik „Mittel“):** Je ein `ReflectionProbe` in der Garage und vor der Garage (Box-Projektion, Update `Once`; neu rendern beim Umschalten von Tag/Nacht, Licht an/aus und alle 15 Spielminuten in der Dämmerung). Glas und Lack nutzen Toon-Glanz (`SpecularMode = Toon`), damit Lichtpunkte hart und comichaft bleiben.
    - **Bildschirm-Spiegelung (nur „Hoch“):** Screen-Space Reflections für Boden-Ölfleck, Pfütze und Monitor-Glas.
11. **Lichter:**
    - **Server leuchten in den Raum:** Jeder laufende Server, Switch und Router bekommt ein kleines `OmniLight3D` ohne Schatten vor der Front (Reichweite 1,2 m). Farbe und Helligkeit folgen den LEDs: Grün gedämpft bei Betrieb, oranges Flackern bei Plattenzugriff, rotes Pulsieren bei Fehlern. Bei Neonröhre aus und Nacht ist das das Hauptlicht in der Garage: die Garage glüht grün, ein Fehler färbt die Ecke rot (Monitoring wird sichtbar, Pillar 2). Ab mehr Servern als Licht-Budget (Numbers) behalten nur die der Kamera nächsten ein Licht; die übrigen zeigen nur ihre Leucht-LEDs.
    - **Monitor:** Der Admin-Monitor wirft ein bläuliches Rechtecklicht (`SpotLight3D`, breit, ohne Schatten) auf Tastatur, Stuhl und Gesicht-Schatten; Farbe nach Desktop-Hintergrund.
    - **Draußen nachts:** Laternen mit Lichtkegel (Licht plus aufgemalter, halbtransparenter Kegel als Mesh), beleuchtete Fenster werfen schwache Lichtflecken auf Rasen/Gehweg (aufgemalte Flächen, keine Lichter), Außenlampen an den Haustüren, Pingels Fernseher-Flackern, Kalles Kellerfenster blinkt. Die Garagen-Außenlampe geht an, wenn der Spieler nachts auf die Einfahrt tritt.
    - **Durchs Tor:** Bei offenem Tor fällt nachts das Garagenlicht (Neonröhre und Server-Glühen) als Lichtfläche auf die Einfahrt (Spotlight aus der Toröffnung, nur wenn eine Lampe an ist).
12. **Grafik-Stufen:** Das bisherige „Grafik niedrig“ wird zu drei Stufen *Niedrig / Mittel / Hoch*. Niedrig: keine Server-Lichter (nur Leucht-Meshes), keine Probes, keine SSR, Umgebung mit Sichtweiten-LOD und nur Silhouetten ab 25 m. Mittel (Standard): Server-Lichter mit kleinem Budget, Probes. Hoch: großes Licht-Budget, SSR, Schatten der Außenlampen.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Render-Skalierung | 1,0 | Faktor | Läuft es auf schwächeren Rechnern mit 60 fps? |
| Standard-Auflösung | 1920 × 1080 | px | |
| MSAA Standard | 4× [ASSUMPTION] | | |
| Schatten-Atlas | 4096 [ASSUMPTION] | px | |
| Sonnen-Schatten Reichweite | 40 [ASSUMPTION] | m | |
| Polygon-Budget gegenüber MODELLE.md 2.3 (alt) | ×3 [ASSUMPTION] | Faktor | |
| Textur max. (Ausnahmen) | 1024 × 1024 [ASSUMPTION] | px | |
| Umgebung gesamt | 60 000 → 180 000 (D-026) [ASSUMPTION] | Dreiecke | Mit Mesh-LOD und Sichtweiten; fps bei offenem Tor prüfen |
| Eigenes Haus (`player_house`) | 25 000 [ASSUMPTION] | Dreiecke | |
| Garage (Raum inkl. Tor, außen) | 40 000 [ASSUMPTION] | Dreiecke | vorher 18 000 (6 000 × 3) |
| Sichtweite Detail-Stufe draußen | 25 [ASSUMPTION] | m | Ab hier Häuser ohne Kleinteile (Klinke, Gardine, Zwerg) |
| Server-Licht Reichweite | 1,2 [ASSUMPTION] | m | Wirkt die Garage nachts zu bunt? |
| Server-Licht Helligkeit (Betrieb) | 0,25 [ASSUMPTION] | Energie | |
| Licht-Budget Server/Geräte (Niedrig / Mittel / Hoch) | 0 / 12 / 32 [ASSUMPTION] | Lichter | darüber nur die nächsten Server mit Licht |
| Lichter draußen gleichzeitig (ohne Sonne) | 10 [ASSUMPTION] | Lichter | Laternen, Außenlampen, Garagen-Außenlampe |
| Comic-Glanz auf Glas | 30 [ASSUMPTION] | % Deckkraft | |
| Probe neu rendern in der Dämmerung | 15 [ASSUMPTION] | Spielminuten | Ruckler beim Neu-Rendern? |
| Begehbarer Bereich draußen | Einfahrt bis Bürgersteig, ca. 6 × 5 [ASSUMPTION] | m | |
| Ziel-Bildrate | 60 | fps | |

## Edge cases
- Spieler trägt einen Server: Der Schattenkörper trägt ihn mit (Server wirft ebenfalls Schatten).
- Sitzen am Admin-PC: Schattenkörper sitzt auf dem Stuhl.
- Sonnenlicht-Gag ([Eastereggs](../easter-eggs/design.md)): Schatten hebt die Hand vor die Augen.
- Sehr schwacher Rechner: Einstellung „Grafik niedrig“ schaltet MSAA aus, Schatten-Atlas 2048, Umgebung nur Silhouetten.

- Viele Server, Neonröhre aus: Licht-Budget voll → nur die nächstgelegenen Server haben ein Licht. Ein gemeinsames Licht je Regal erst, wenn Playtests sichtbares Umspringen beim Laufen zeigen.
- Stromausfall/Sicherung raus: alle Server-Lichter und der Monitor gehen gleichzeitig aus, die Garage wird nachts fast schwarz (nur Laterne durchs Fenster). Gewollt, das ist der Schreckmoment.
- Klick auf die Verbindungstür mit einem Server in der Hand: gleicher Spruch, Server bleibt in der Hand.
- Grafik von Hoch auf Niedrig während des Spiels: Lichter und Probes werden sofort entfernt, kein Neustart.

## Open questions
- Wer wohnt im eigenen Haus? Vorschlag Untermieter Pingel (Regel 7); Alternative: leer und verrammelt, „Renovierung ab Umsatz 10 000 €“. Entscheiden Ludo/Philipp.
- Soll das Haus später ein Standort-Ausbau werden (Keller als Serverraum, siehe GDD „Standorte & Ausbau“)? Dann jetzt schon Kellerfenster und Kellertür außen vorsehen (ist in Regel 7 drin).
- ~~Soll man später die Straße betreten können?~~ Ja, aber nur während eines Draußen-Minijobs, bis Kurve und Kreuzung ([Nebenjobs](../side-jobs/design.md) Regel 8, D-033).

## History
- 2026-12-09: designed (D-022).
- 2026-12-09: umgesetzt (Phase 18). Schattenfigur als Gelenk-Hierarchie ohne Armature; Sonne von Osten über Süden nach Westen, Tag 5:30–20:30 mit Übergang; Laternen und Fenster ab Dämmerung. Grafik-Einstellungen im Pausemenü, gespeichert in `user://settings.cfg`. Seit Phase 21 im Pausemenü unter „Einstellungen“ mit den Reitern Grafik, Steuerung (Maus-Empfindlichkeit 0,25–3×, „Y umkehren“) und Ton (Lautstärke 0–100 %) `[ASSUMPTION]`. Zum Vorgarten hin kann man bis zum Bürgersteig gehen.
- 2026-12-09: Überarbeitung designed (D-026): eigenes Haus an der Garage, Nachbarschaft mit fünf Haustypen und mehr Details, detailliertere Garage, Spiegelungen (gemalter Glanz, Probes, SSR) und Lichter (Server, Monitor, Außenlampen); drei Grafik-Stufen.
- 2026-12-09: Überarbeitung gebaut (Phase 22): Garage ca. 28 800, eigenes Haus ca. 20 600, Straße ca. 142 000 Dreiecke; Server-, Monitor- und Außenlichter, Probes, SSR auf Hoch, Stufe „Licht & Spiegelungen“. Licht-Budget nimmt die nächsten Server statt Gruppen je Regal. Noch nicht in Godot angesehen.
