# RackRise – Anforderungsliste 3D-Modelle

**Stand:** 2026-12-08 · Konzept: [GDD](GDD.md) · Teile-Regeln: [Server-Zusammenbau](features/server-assembly/design.md) · Aufgaben: [AUFGABEN](AUFGABEN.md)

**Geliefert:** 2026-12-08 auf Branch `feature/3d-modelle` (Skripte in `tools/blender/`; Vorschaubilder erzeugt das Skript lokal in `docs/model-previews/`, sie liegen nicht im Repo), im Spiel eingebaut über `game/scripts/Models.cs`.

Alles mit `[ANNAHME]` war eine erfundene Zahl oder Festlegung. **Am 2026-12-08 von Ludo bestätigt: alle Annahmen gelten.** Ändert sich etwas, die Stelle hier anpassen.

## 1. Ziel und Kontext
- RackRise ist ein 3D-Datacenter-Simulator in Godot 4.7 (.NET). Man startet in einer Garage, schraubt Server aus Gebrauchtteilen zusammen und vermietet sie an Kunden.
- Kamera: Ego-Perspektive in der Garage (Augenhöhe 1,7 m). An der Werkbank gibt es eine feste Nahansicht, in der man Teile per Maus auf leuchtende Steckplätze zieht (D-004).
- Look: Comic/Toon nach dem Vorbild französischer Kinder-Zeichentrickserien. Flache, kräftige Farben, dicke dunkle Umrisse, übertriebene Proportionen, schiefe Regale, krumme Kabel (D-008). Humor ist Pillar 5.
- Diese Liste ersetzt die Greybox-Würfel aus `game/scripts/Main.cs` durch echte Modelle. Ein Modell-Agent baut die Modelle parallel und ohne Rückfragen.
- Hinweis: Laut `AUFGABEN.md` bleibt die Grafik in M1 eigentlich grau. „M1“ heißt hier: Diese Modelle ersetzen zuerst die M1-Greybox-Objekte und werden für die Werkbank-Ansicht gebraucht. `[ANNAHME]`

## 2. Technische Vorgaben für alle Modelle

### 2.1 Format und Koordinaten
| Punkt | Vorgabe |
|---|---|
| Format | glTF 2.0 binär (`.glb`), Import in Godot 4.7 |
| Einheit | 1 Blender-Einheit = 1 m, Unit Scale 1.0. Objekt-Skalierung vor dem Export anwenden (alle Objekte Scale 1/1/1). |
| Achsen (glTF/Godot) | **+Y = oben**. **+Z = Vorderseite** des Modells, also die Seite, die der Spieler normalerweise sieht. +X = rechts aus Sicht des Betrachters vor dem Modell. Ausnahme: die Ego-Arme (siehe 4.5). |
| Achsen in Blender | Exporter mit `export_yup=True`. Blender +Z wird zu glTF +Y, Blender −Y wird zu glTF +Z. In Blender schaut die Vorderseite also nach **−Y**. |
| Export | `export_format='GLB'`, `export_apply=True` (Modifier anwenden), keine Kameras und keine Lichter exportieren, Leer-Objekte (Empties) **mit** exportieren. |
| Wurzel | Genau ein Wurzel-Objekt (Empty) pro Datei, benannt wie der Dateiname ohne `.glb`. Alles andere hängt darunter. |
| Kollision | Nicht im Modell. Das Spiel baut einfache Box-Kollisionen selbst. Keine Godot-Import-Suffixe wie `-col`, `-colonly`, `-rigid`, `-noimp`, `-navmesh` an Namen. |

### 2.2 Ursprung (Pivot) je Modelltyp
| Modelltyp | Pivot (Ursprung des Wurzel-Objekts) |
|---|---|
| Möbel, Deko, fertiger Server, Gehäuse | Mitte der Grundfläche, auf Bodenhöhe (y = 0 ist die Unterkante) |
| Einbauteile (Board, CPU, RAM, Platte, Netzteil, NIC) | Mitte der Steck- bzw. Auflagefläche (siehe 3.3). Beim Einrasten bekommt das Teil exakt die Transformation des Slot-Nodes. |
| Raum (Garage) | Mitte des Fußbodens, Oberkante Boden = y 0 (wie `Main.cs`) |
| Ego-Arme | Augpunkt der Kamera (0, 0, 0) |

### 2.3 Polygon-Budgets (Dreiecke nach dem Triangulieren) `[ANNAHME]`
**[GEÄNDERT 2026-12-09, D-022]:** Für die höhere Auflösung gelten ab der nächsten Lieferung alle Budgets unten **×3** ([Grafik & Umgebung](features/graphics/design.md) Regel 2). Runde Formen mit mindestens 24 Segmenten (Kabel 12), harte Kanten mit 1–2 mm Fase (Bevel, 2 Segmente). Am meisten Details bekommen Teile, die man an der Werkbank aus der Nähe sieht.

| Kategorie | max. Dreiecke |
|---|---|
| Kleinteile (CPU, RAM, Platte, Netzteil, NIC) | 1 200 |
| Mainboard | 3 000 |
| Gehäuse offen | 3 000 |
| Fertiger Server (steht oft mehrfach im Regal) | 1 500 |
| Möbel (Werkbank, Regal, Stuhl, Monitor, PC) | 3 000 |
| Kleine Deko (Tasse, Ente, Flyer, Kabel …) | 1 500 |
| Raum (Garage inkl. Tor) | 6 000 |
| Ego-Arme (mit Rig) | 6 000 |

### 2.4 Materialien und Farben
- Nur flache Farben. Principled BSDF: Base Color aus der Palette unten, Roughness 1.0, Metallic 0.0, Specular 0, keine Normal- oder Roughness-Maps.
- Höchstens 5 Materialien pro Modell, dazu LED-, Bildschirm- und Flammen-Materialien.
- Materialnamen: `mat_<palettenname>` (z. B. `mat_blech_blau`). Gleiche Farbe = gleicher Name in allen Dateien, damit Godot sie zentral ersetzen kann.
- Texturen nur als Ausnahme: Pizza-Belag, Flyer-Motiv und Tassen-Aufdruck. Höchstens 1024 × 1024 px als PNG im `.glb` [GEÄNDERT, D-022; vorher 256 × 256]. Keine echte Schrift von Marken.
- **Umrisslinien nicht ins Modell bauen** (kein Inverted Hull, keine schwarzen Kanten-Meshes). Das macht später ein Shader in Godot.
- Normalen sauber halten: alle nach außen (beim Raum nach innen), keine umgedrehten oder doppelten Flächen, keine Flächen ohne Fläche (zero-area). „Shade Auto Smooth“ mit 30°: Kisten wirken hart, runde Dinge weich. Geschlossene Körper möglichst wasserdicht, das hilft dem Umriss-Shader.
- LEDs: eigene Mesh-Objekte mit eigenem Material (`mat_led_power`, `mat_led_disk`, `mat_led_error`) in der **Aus-Farbe**, Emission 0. Das Spiel schaltet Emission an. Dazu je ein Leucht-Mesh `<led>_glow` (gleiche Form, 1,15-fach, Material `mat_glow_<farbe>` mit Emission 1), standardmäßig mit Skalierung 0. Das Spiel oder eine Blink-Animation setzt es auf 1.
- Bildschirme: eigenes Mesh `screen`, Material `mat_screen`, UV füllt exakt 0–1, flach. Godot legt dort eine Viewport-Textur auf.
- **[NEU, D-026] Glanz-Ausnahmen:** Nur diese Materialien dürfen von Roughness 1 abweichen: `mat_glas` (Roughness 0,1), `mat_lack_*` (Autos, 0,3), `mat_chrom` (0,25, ab jetzt glänzend), `mat_pfuetze` (0,05). Godot setzt für sie Toon-Glanz und Spiegelung je nach Grafik-Stufe ([Grafik](features/graphics/design.md) Regel 10). Dazu auf jeder Glasfläche zwei schräge Glanzstreifen als eigene Meshes `<name>_shine` mit `mat_glanz` (weiß, unbeleuchtet, 30 % deckend, ohne Umriss).

### 2.5 Farbpalette (gemeinsam für alle Modelle) `[ANNAHME]`
| Palettenname | Hex | Verwendung |
|---|---|---|
| `tinte` | `#1E1B2E` | reserviert für den Umriss-Shader, nicht im Modell verwenden |
| `blech_blau` | `#4F7CAC` | Gehäuse Blechkiste, Server |
| `blech_grau` | `#A7B0BA` | Innenblech, Schrauben, Laufwerkskäfig |
| `chrom` | `#C7CED6` | Plattengehäuse, Kühlkörper |
| `platine_gruen` | `#2E9E5B` | Mainboard, RAM, NIC |
| `platine_dunkel` | `#1F6E45` | Leiterbahnen, Sockelrahmen |
| `gold` | `#E8B730` | Kontakte, Pins |
| `kupfer` | `#D9814A` | Kühler-Kern, Kabeladern |
| `plastik_schwarz` | `#2F2F3A` | Lüfter, Stecker, Kabel, Chips (nie reines Schwarz) |
| `plastik_beige` | `#E6D8B5` | vergilbter Admin-PC, Tastatur |
| `holz_hell` | `#C98E52` | Werkbank-Platte |
| `holz_dunkel` | `#8A5A2E` | Werkbank-Beine, Kanten |
| `regal_orange` | `#E8742A` | Schwerlastregal-Stützen |
| `spanplatte` | `#D7B98E` | Regalböden |
| `beton` | `#9A968F` | Garagenboden |
| `putz` | `#D8CFC0` | Garagenwände |
| `tor_gruen` | `#6E9E5E` | Garagentor |
| `asphalt` | `#5B5A5E` | Einfahrt draußen |
| `ente_gelb` | `#FFD23F` | Gummiente |
| `ente_orange` | `#FF8C1A` | Schnabel |
| `kaffee` | `#5B3A22` | Kaffee, Bohnen |
| `rot` | `#D9473F` | Tasse, Kaffeemaschine, Netzteil-Schalter |
| `kerze` | `#F4EEDD` | Kerze, Papier-Untergrund |
| `papier` | `#F7F4EA` | Flyer, Notizzettel |
| `karton` | `#C9A46A` | Pizzakarton |
| `kaese` | `#F2C14E` | Pizza-Käse, Netzwerkkabel gelb |
| `haut` | `#F2C9A0` | Ego-Hände |
| `hoodie` | `#6A4C93` | Ärmel der Spielfigur |
| `klebeband` | `#B9BDC2` | Gaffa-Tape-Flicken |
| `led_gruen_aus` / `glow_gruen` | `#1C4D2A` / `#3BE36B` | Power-LED |
| `led_orange_aus` / `glow_orange` | `#5A3A12` / `#FFA62B` | Platten-LED |
| `led_rot_aus` / `glow_rot` | `#5A1A1A` / `#FF3B3B` | Fehler-LED |
| `screen` | `#24313B` | Bildschirm aus (Platzhalter) |
| `flamme` | `#FFB627` | Kerzenflamme (Emission 1) |
| `glas` | `#8FB8D8` | [NEU, D-026] Fensterglas, Autoscheiben (glänzt, siehe 2.4) |
| `glanz` | `#FFFFFF` | [NEU] gemalte Glanzstreifen auf Glas |
| `pfuetze` | `#4A5560` | [NEU] Pfütze, nasser Ölfleck (glänzt) |
| `lack_blau` / `lack_gelb` | `#3B6FB6` / `#E8C547` | [NEU] Autolack (glänzt); `auto_rot` bleibt |
| `gardine` | `#F1E6CF` | [NEU] Gardinen, Rollos |
| `ziegel` | `#B5553C` | [NEU] Klinker-Sockel, Schornstein |
| `dunkelblau` | `#2A4673` | [NEU, D-029] `[ANNAHME]` Weichensteller-Gehäuse |
| `anthrazit` | `#43474F` | [NEU, D-029] `[ANNAHME]` Knotenpunkt-Gehäuse (Griffe in `ente_gelb`, Funkloch `papier` + `ente_orange`) |
| `glow_tv` | `#8FB4FF` | [NEU] Fernseher-Flackern im Fenster (Emission vom Spiel) |
| `dampf` | `#FFFFFF` | Dampf- und Rauchwölkchen |

### 2.6 Maßstab und Proportionen
- Bezug: Garage innen 6,0 × 2,6 × 6,0 m (B × H × T). Ego-Kamera auf 1,7 m Augenhöhe. Werkbank-Oberkante auf 0,9 m, also Hüfthöhe.
- **Einbauteile haben echte Maße** (ATX-Board, 3,5"-Platte, ATX-Netzteil), weil sie exakt in die Steckplätze passen müssen. Comic-Übertreibung findet **innerhalb der Hüllmaße** statt: dicke Schrauben, gewölbte Kondensatoren, Beulen, zu große Lüfter-Naben.
- Möbel und Deko dürfen übertreiben: schiefe Stützen (bis 3°), krumme Kabel, bauchige Formen. Abstellflächen bleiben aber waagerecht, damit nichts runterrutscht.
- Alle Maße in diesem Dokument: **B × H × T = Ausdehnung in X × Y × Z** (glTF-Achsen, Modell in Ruhelage). Toleranz ±5 %.

### 2.7 Ablage und Namen
- Ablage: `game/assets/models/<kategorie>/<name>.glb`. Kategorien: `parts`, `servers`, `garage`, `furniture`, `props`, `player`, `rack` ([NEU, D-029] 19″-Netzwerkgeräte).
- Namen in snake_case, nur ASCII (ä → ae, ö → oe, ü → ue, ß → ss), keine Leerzeichen.
- Objektnamen im Modell: Meshes beschreibend (`fan_blades`, `side_panel`). Empties mit Präfix: `slot_*` / `bay_*` (Steckplätze), `anchor_*` (Abstellpunkte), `state_*` (Zustände), `fx_*` (Effekt-Startpunkte), `cam_*` (Kamerapunkte), `grip_*` (Haltepunkte).
- **Zustände** (heil/kaputt, voll/leer, offen/zu): Alle in **einer** Datei als Geschwister-Nodes `state_<name>`. Alle werden sichtbar exportiert, das Spiel blendet um. Der erste in der Tabelle ist der Standard.

### 2.8 Verboten
- Echte Marken, Logos, Hersteller- und Produktnamen, auch angedeutet (D-003). Keine erkennbaren Lüfter-, Platinen- oder Gehäuse-Designs echter Hersteller.
- Figuren, Designs, Namen oder Farbschemata aus echten Serien, auch nicht aus „Angelo!“. Nur der allgemeine Stil wird übernommen (D-008).
- Fotos oder Fremd-Texturen aus dem Netz. Alle Inhalte werden per Skript erzeugt.
- Umrisslinien im Modell, Lichter und Kameras im Export.

### 2.9 Animationen: allgemeine Regeln
- **24 FPS** `[ANNAHME]`, Keys auf ganzen Frames. Dauer in Sekunden wie in den Tabellen, ±1 Frame.
- Animationen liegen **im `.glb`** und werden mitexportiert (Blender: `export_animations=True`, `export_animation_mode='NLA_TRACKS'`). NLA-Track-Name = Animationsname.
- Namen in snake_case wie unten angegeben. **Schleifen enden auf `_loop`**. Godot erkennt das beim Import, das Spiel setzt Loop zusätzlich selbst. Bei Schleifen sind erster und letzter Frame gleich.
- **Keine Root-Motion:** Das Wurzel-Objekt wird nie animiert. Bewegt wird ein Kind-Node, bei Einbauteilen immer `body`, unter dem alle Meshes **und Slots** hängen.
- Comic-Stil: Squash and Stretch (Volumen ungefähr erhalten: Y 0,85 ↔ X/Z 1,08), Vorbereitung (Anticipation) vor großen Bewegungen, Überschwingen und Nachfedern, Ease-in/Ease-out. Lieber zu viel als zu steif.
- Nur Transformationen (Position, Rotation, Skalierung) von Nodes und Knochen animieren. Keine Material- oder Shape-Key-Animation (unsicher im Godot-Import). Leuchten und Blinken über das Skalieren der `*_glow`-Meshes.
- Nach jeder Einmal-Animation (nicht `_loop`) steht das Modell wieder in Ruhelage, außer es ist anders angegeben (z. B. `door_open`, `remove`).

## 3. Anschlusspunkte (Steckplätze)

### 3.1 Grundregel
- Ein Steckplatz ist ein **Empty** mit festem Namen. Das Spiel hängt das Teil als Kind an den Empty und setzt seine lokale Transformation auf die Einheitsmatrix. Pivot und Achsen des Teils fallen dann mit denen des Slots zusammen.
- Die Achsen des Slots (in glTF-/Godot-Koordinaten) sind bindend. Die Positionen sind Richtwerte (±1 cm). Der Agent darf sie verschieben, solange sich nichts überschneidet und die Teile sichtbar im Gehäuse sitzen.
- **Einsteckrichtung** (für Animation und Vorschau):
  - `slot_*`: Das Teil wird entlang der **lokalen −Y** des Slots aufgesetzt. Es kommt von +Y.
  - `bay_*`: Die Platte wird entlang der **lokalen +Z** des Slots eingeschoben, Anschlussseite voran. Sie kommt von −Z.
- Slots hängen unter `body` des Elternteils. So wandern sie mit, wenn das Elternteil animiert wird.
- Die leuchtende Markierung beim Ziehen baut das Spiel selbst. Im Modell gibt es dafür keine Meshes.

### 3.2 Slots im Gehäuse „Blechkiste 2000“
Gehäuse-Koordinaten: Pivot Mitte unten, Gehäuse 0,22 × 0,50 × 0,48 m, Wände 0,01 m. Vorderseite +Z, **offene Seite −X** (Seitenteil links), Mainboard-Träger innen an der **+X-Wand** (x = +0,10). Rückwand bei z = −0,24.

| Name | Position (x, y, z) in m `[ANNAHME]` | lokale +Y zeigt nach | lokale +Z zeigt nach | Bedeutung |
|---|---|---|---|---|
| `slot_board` | (+0,094, 0,170, −0,108) | −X (zur offenen Seite) | +Z (vorne) | Mainboard auf Abstandshaltern (6 mm). I/O-Kante zeigt nach hinten. |
| `slot_psu` | (+0,100, 0,410, −0,160) | −X | −Z (hinten) | Netzteil oben hinten, auf die Seite gelegt. Anschlussseite zeigt nach hinten durch die Rückwand. |
| `bay_0` | (+0,100, 0,080, +0,140) | −X | −Z (hinten) | Platte 1, unten vorne, liegt flach an der Trägerwand. Wird nach hinten Richtung Board eingeschoben. |
| `bay_1` | (+0,100, 0,210, +0,140) | −X | −Z | Platte 2, über `bay_0` |

Die Rückwand braucht Aussparungen für die I/O-Blende (Board), das Netzteil und einen Erweiterungsslot auf Höhe y ≈ 0,11 (NIC-Blech).

### 3.3 Slots auf dem Mainboard „Bastelbrett B4“
Board-Koordinaten: Platine liegt flach in der XZ-Ebene, Bauteile zeigen nach +Y. Größe 0,305 (X) × 0,244 (Z), Dicke 0,002. Die **I/O-Kante liegt bei −Z**. +X zeigt im eingebauten Zustand nach oben. Alle Slots auf der Oberseite (y = 0,002), **lokale Achsen = Board-Achsen** (keine Drehung).

| Name | Position (x, y, z) in m `[ANNAHME]` | Bedeutung |
|---|---|---|
| `slot_cpu_0` | (+0,060, 0,002, −0,040) | CPU-Sockel K1. Die Dreiecks-Markierung der CPU zeigt nach +Z. |
| `slot_cpu_1` | nicht vorhanden | Reserviert für spätere Boards mit 2 Sockeln (2. Sockel bei +Z neben dem ersten) |
| `slot_ram_0` | (+0,060, 0,002, +0,040) | RAM-Slot DDR3. Riegel steht hochkant, die Länge liegt entlang X. |
| `slot_ram_1` | (+0,060, 0,002, +0,052) | wie oben, Abstand 0,012 |
| `slot_ram_2` | (+0,060, 0,002, +0,064) | wie oben |
| `slot_ram_3` | (+0,060, 0,002, +0,076) | wie oben |
| `slot_nic` | (−0,060, 0,002, −0,060) | Erweiterungsslot. Die Karte liegt entlang Z, das Slotblech sitzt an der I/O-Kante (−Z). |

### 3.4 Pivot und Achsen der Einbauteile (müssen zu den Slots passen)
| Teil | Ruhelage im eigenen `.glb` | Pivot | lokale +Z = |
|---|---|---|---|
| Mainboard | flach, Bauteile oben | Mitte der Platinen-Unterseite | Vorderkante (I/O-Kante bei −Z) |
| CPU (mit Kühler) | flach, Lüfter oben | Mitte der Kontaktfläche unten | Seite mit der Dreiecks-Markierung |
| RAM | hochkant auf der Kontaktleiste, Länge entlang X | Mitte der Kontaktleiste unten | Seite mit den Chips |
| Platte | flach, Etikett oben | Mitte der Unterseite | Anschlussseite (SATA-Stecker) |
| Netzteil | flach, Lüfter oben | Mitte der Unterseite | Anschlussseite (Buchse und Schalter) |
| NIC | hochkant auf der Kontaktleiste, Länge entlang Z | Mitte der Kontaktleiste unten | weg vom Slotblech (Blech bei −Z) |

### 3.5 Weitere Anschlusspunkte
| Name | Wo | Bedeutung |
|---|---|---|
| `shelf_slot_<ebene>_<platz>` | Regal | Stellplatz für einen fertigen Server. Achsen wie das Regal, Server-Front nach +Z. |
| `anchor_*` | Werkbank, Raum, Kaffeemaschine, Server | Abstellpunkt für ein anderes Modell (dessen Pivot kommt dorthin) |
| `cam_closeup` | Werkbank | optional: Kameraposition der Nahansicht. Die lokale −Z blickt auf `anchor_server`. |
| `fx_*` | diverse | Startpunkt für Comic-Effekte des Spiels (Rauch, Sternchen, Schweißtropfen) |
| `grip_r` | Ego-Arme, an den Handknochen gehängt | Hier hängt das Spiel das gehaltene Teil ein. |

## 4. Asset-Liste

### 4.0 Übersicht
| # | Datei | Prio | B × H × T (m) | Budget | Zustände | Anschlusspunkte |
|---|---|---|---|---|---|---|
| 1 | `parts/blechkiste_2000.glb` | M1 | 0,22 × 0,50 × 0,48 `[ANNAHME]` | 3 000 | – | `slot_board`, `slot_psu`, `bay_0`, `bay_1`, `fx_top` |
| 2 | `parts/bastelbrett_b4.glb` | M1 | 0,305 × 0,035 × 0,244 | 3 000 | – | `slot_cpu_0`, `slot_ram_0`–`3`, `slot_nic` |
| 3 | `parts/rechenknecht_q4.glb` | M1 | 0,09 × 0,07 × 0,09 `[ANNAHME]` | 1 200 | – | – |
| 4 | `parts/gedaechtnisstuetze_4gb_ddr3.glb` | M1 | 0,133 × 0,034 × 0,008 | 600 | – | – |
| 5 | `parts/drehscheibe_500.glb` | M1 | 0,102 × 0,026 × 0,147 | 800 | `state_ok`, `state_defekt` | `fx_smoke` |
| 6 | `parts/volt_o_mat_300.glb` | M1 | 0,150 × 0,086 × 0,140 | 1 200 | – | `fx_smoke` |
| 7 | `servers/server_blechkiste_2000.glb` | M1 | 0,22 × 0,50 × 0,48 | 1 500 | an/aus/Fehler über LEDs | `anchor_altar`, `fx_top`, `port_power`, `port_network` |
| 8 | `garage/garage_room.glb` | M1 | 6,0 × 2,6 × 6,0 innen | 40 000 (D-026) | Tor zu/offen (Animation) | `anchor_workbench`, `anchor_shelf`, `anchor_chair`, `anchor_spawn`, `anchor_coffee_corner` |
| 9 | `furniture/workbench.glb` | M1 | 1,8 × 0,9 × 0,7 | 3 000 | – | `anchor_server`, `anchor_monitor`, `anchor_keyboard`, `anchor_duck`, `anchor_mug`, `anchor_coffee`, `anchor_pc_tower`, `anchor_power_strip`, `cam_closeup` |
| 10 | `furniture/heavy_shelf.glb` | M1 | 1,0 × 1,8 × 0,5 | 2 500 | – | `shelf_slot_0_0` … `shelf_slot_3_2` (12) |
| 11 | `furniture/admin_monitor.glb` | M1 | 0,50 × 0,45 × 0,22 `[ANNAHME]` | 1 500 | – | Mesh `screen` |
| 12 | `furniture/admin_pc_tower.glb` | M1 | 0,18 × 0,38 × 0,40 `[ANNAHME]` | 1 000 | – | – |
| 13 | `furniture/keyboard.glb` | M1 | 0,45 × 0,04 × 0,16 `[ANNAHME]` | 1 500 | – | – |
| 14 | `parts/netzflitzer_1g.glb` (NIC) | M2 | 0,020 × 0,100 × 0,125 `[ANNAHME]` | 800 | – | – |
| 15 | `furniture/office_chair.glb` | M2 | 0,60 × 1,00 × 0,60 `[ANNAHME]` | 2 500 | – | – |
| 16 | `props/power_strip.glb` | M2 | 0,36 × 0,045 × 0,06 `[ANNAHME]` | 600 | an/aus über LED | `fx_spark` |
| 17 | `props/cable_power_1m.glb` | M2 | 1,0 × 0,03 × 0,25 `[ANNAHME]` | 600 | – | – |
| 18 | `props/cable_pile.glb` | M2 | 0,50 × 0,15 × 0,40 `[ANNAHME]` | 1 500 | – | – |
| 19 | `props/coffee_machine.glb` | M2 | 0,22 × 0,36 × 0,28 `[ANNAHME]` | 1 500 | `state_ok`, `state_kaputt` | `anchor_cup`, `fx_steam`, `fx_smoke` |
| 20 | `props/coffee_mug.glb` | M2 | 0,11 × 0,10 × 0,08 `[ANNAHME]` | 600 | `state_voll`, `state_leer` | `fx_steam` |
| 21 | `props/rubber_duck.glb` | M2 | 0,09 × 0,10 × 0,11 `[ANNAHME]` | 1 000 | – | `fx_tip` |
| 22 | `props/server_altar.glb` | M2 | 0,16 × 0,12 × 0,08 `[ANNAHME]` | 1 000 | – | – |
| 23 | `props/flyer_stack.glb` | M2 | 0,15 × 0,05 × 0,21 | 400 | `state_voll`, `state_wenig` | – |
| 24 | `props/pizza_box.glb` | M2 | 0,33 × 0,05 × 0,33 (zu) | 800 | Deckel zu/offen (Animation) | – |
| 25 | `player/fp_arms.glb` | M2 | ca. 0,70 × 0,40 × 0,65 | 6 000 | – | `grip_r` |
| 26 | `parts/schnellwechsler_hs4.glb` (Hot-Swap) | später | 0,22 × 0,50 × 0,48 `[ANNAHME]` | 3 000 | – | `slot_board`, `slot_psu`, `bay_0`–`bay_3`, `fx_top`, `port_power`, `port_network` |
| 27 | `props/laptop.glb` (D-005) | später | 0,34 × 0,025 × 0,24 (zu) `[ANNAHME]` | 1 500 | Deckel zu/offen (Animation) | Mesh `screen` |

Summe: **13 × M1, 12 × M2, 2 × später = 27 Modelle.**

Nicht im Katalog, aber hier erfunden: Netzwerkkarte „Netzflitzer 1G“ (`sim/Parts/Catalog.cs` hat noch keine NIC) und Hot-Swap-Gehäuse „Schnellwechsler HS4“. Beide Namen sind `[ANNAHME]`.

### 4.1 Server-Teile (Startteile aus `sim/Parts/Catalog.cs`)

Alle Einbauteile bekommen dieselben zwei Animationen. Bewegt wird immer `body`, das Wurzel-Objekt bleibt am Slot. „Von außen“ heißt: entgegen der Einsteckrichtung, also +Y bei `slot_*` und −Z bei `bay_*`.

| Animation | Dauer | Loop | Bewegung |
|---|---|---|---|
| `install` | 1,5 s | nein | `body` startet 0,12 m außerhalb, 8° gekippt. 0–0,3 s kurz anheben (Anticipation). 0,3–1,1 s mit Ease-in hineingleiten und dabei geradeziehen. 1,1 s Kontakt mit Squash (Einsteckachse 0,85, quer 1,08). 1,3 s Stretch 1,05. 1,5 s Ruhelage exakt im Slot. Länge laut design.md. |
| `remove` | 1,0 s | nein | 0–0,2 s kurz tiefer drücken (Squash 0,9). 0,2–0,6 s mit Stretch 1,1 herausploppen bis 0,15 m außerhalb. 0,6–1,0 s nachfedern. **Endet außerhalb** (0,15 m), dann übernimmt das Spiel. Länge laut design.md. |

#### 1 · `blechkiste_2000` – Gehäuse „Blechkiste 2000“ (M1)
- **Aussehen:** Billiger Midi-Tower aus dünnem Blech in `blech_blau`, innen `blech_grau`. Die Front ist leicht bauchig und hat oben links eine Beule wie nach einem Tritt. Ein kreisrunder Power-Knopf ist viel zu groß (Ø 4 cm). Darunter liegen zwei kleine LEDs (Power grün, Platte orange). Die Front hat drei Lüftungsschlitze, die wie ein schiefes Grinsen aussehen. Einer der vier Füße fehlt und ist durch einen Bierdeckel-Stapel ersetzt (`karton`, ohne Aufdruck). Das Gehäuse steht dadurch 1–2° schief.
- **Innen:** Mainboard-Träger mit 6 dicken Abstandshaltern. Netzteil-Platz oben hinten. Kleiner Plattenkäfig vorne unten an der Trägerwand. Hinten ein Gehäuselüfter (Node `fan_0`, 0,08 m, Nabe zu groß), Aussparungen in der Rückwand (siehe 3.2).
- **Seitenteil:** Eigener Mesh-Node `side_panel` auf der −X-Seite. Das Spiel blendet ihn in der Werkbank-Ansicht aus. Ein Streifen Gaffa-Tape (`klebeband`) hält ihn.
- **Maße/Pivot:** 0,22 × 0,50 × 0,48 m, Pivot Mitte unten. Knapp Kniehöhe neben dem Spieler (1,7 m Auge). Alle Teile aus 4.1 passen ohne Überschneidung hinein (Positionen 3.2).
- **Werkbank:** Das Spiel legt das Gehäuse in der Nahansicht auf die +X-Seite (offene Seite nach oben). Das Modell selbst steht aufrecht.
- **LEDs:** `led_power`, `led_disk` mit `_glow` (siehe 2.4).
- **Animationen:**

| Name | Dauer | Loop | Bewegung |
|---|---|---|---|
| `fan_spin_loop` | 0,5 s | ja | `fan_0` dreht sich einmal um die eigene Achse (360°) |
| `led_disk_blink_loop` | 0,5 s | ja | `led_disk_glow`: Skalierung 0 → 1 → 0 → 1 → 0, unregelmäßig (Plattenzugriff) |
| `wobble` | 0,6 s | nein | Ein Kind-Node `body` (alles außer Wurzel) wackelt ±3° um die Bodenkante, wenn ein Teil einrastet |

#### 2 · `bastelbrett_b4` – Mainboard „Bastelbrett B4“ (M1)
- **Aussehen:** ATX-Platine in `platine_gruen` mit dicken, geschwungenen Leiterbahnen in `platine_dunkel`, eher Comic-Muster als Realismus. Hervorgehoben (alles in `plastik_schwarz` mit `gold`-Kontakten): CPU-Sockel als quadratischer Rahmen mit Hebel, 4 RAM-Slots mit weißen Clips (`kerze`), ein Erweiterungsslot, I/O-Blende an der −Z-Kante (Netzwerkbuchse, 2 USB). Fünf Kondensatoren als dicke Zylinder, einer davon sichtbar aufgebläht mit gewölbtem Deckel (Altteil-Gag). Eine Ecke ist mit einem dicken Klecks Lötzinn „repariert“ (`chrom`). Ein kleiner aufgeklebter Notizzettel (`papier`) liegt auf der Platine, ohne Schrift.
- **Maße/Pivot:** 0,305 × 0,035 × 0,244 m (Platine 2 mm, Bauteile bis 3,5 cm hoch). Pivot Mitte der Platinen-Unterseite. Slots siehe 3.3.
- **Animationen:** `install` 1,5 s, `remove` 1,0 s (siehe Tabelle oben).

#### 3 · `rechenknecht_q4` – CPU „Rechenknecht Q4“ (M1)
- **Aussehen:** Vereinfacht ist die CPU **mit aufgesetztem Kühler ein einziges Teil**, weil es im Spiel keinen eigenen Kühler gibt. Unten sitzt ein flacher Chip (0,04 × 0,004 × 0,04, `chrom`-Deckel, `gold`-Kante, Dreiecks-Markierung an der +Z-Ecke). Darauf ein Kühlkörper mit 7 Lamellen in `chrom` und `kupfer`-Kern. Oben ein Lüfter (`plastik_schwarz`) mit 5 bauchigen, leicht krummen Blättern und viel zu großer Nabe. Der Lüfter sitzt 2° schief. Dicke Klammer seitlich.
- **Maße/Pivot:** 0,09 × 0,07 × 0,09 m `[ANNAHME]`, Pivot Mitte der Chip-Unterseite.
- **Animationen:** `install`, `remove`, dazu `fan_spin_loop` (0,4 s, ja, Node `fan` dreht 360°, leichtes Eiern ±2° um die Querachse).

#### 4 · `gedaechtnisstuetze_4gb_ddr3` – RAM „Gedächtnisstütze 4 GB DDR3“ (M1)
- **Aussehen:** Riegel in `platine_gruen` mit 8 Chips in `plastik_schwarz` auf der +Z-Seite. Die Chips sind bewusst unterschiedlich hoch, wie schief aufgelötete Zähne. Unten eine Kontaktleiste in `gold` mit Kerbe (außermittig). Ein kleiner runder Aufkleber (`papier`) mit einem großen Fragezeichen als einfache Geometrie, keine Schrift.
- **Maße/Pivot:** 0,133 × 0,034 × 0,008 m, Pivot Mitte der Kontaktleiste unten. Vier Riegel nebeneinander im Abstand 0,012 dürfen sich nicht berühren.
- **Animationen:** `install`, `remove`.

#### 5 · `drehscheibe_500` – Platte „Drehscheibe 500“ (M1)
- **Aussehen:** 3,5"-Platte in `chrom` mit Deckel in `blech_grau`. Sechs dicke Schrauben auf dem Deckel. Ein rundes Etikett (`papier`) mit einem großen Spiral-Symbol, keine Schrift. An der +Z-Seite SATA-Stecker in `plastik_schwarz`. Die Unterseite zeigt eine grüne Platine. Der Katalog-Zustand ist 70 %, deshalb hat sie zwei Kratzer als dunklere Streifen-Geometrie.
- **Zustände:** `state_ok` (wie beschrieben) und `state_defekt`: Deckel leicht gewölbt, eine Schraube fehlt, ein Riss im Etikett als Zickzack-Geometrie.
- **Maße/Pivot:** 0,102 × 0,026 × 0,147 m, Pivot Mitte Unterseite. `fx_smoke` oben mittig.
- **Animationen:**

| Name | Dauer | Loop | Bewegung |
|---|---|---|---|
| `install` | 1,5 s | nein | wie oben, aber entlang Z (Bay) |
| `remove` | 1,0 s | nein | wie oben, entlang Z |
| `failing_shake_loop` | 0,5 s | ja | `body` zittert (±1,5 mm Position, ±2° Rotation), alle 0,25 s ein kleiner Hüpfer |

#### 6 · `volt_o_mat_300` – Netzteil „Volt-O-Mat 300“ (M1)
- **Aussehen:** Kantiger Kasten in `blech_grau` mit großem runden Lüftergitter oben (Node `fan` darunter, sichtbar). An der +Z-Seite Kaltgerätebuchse und ein knallroter Kippschalter (`rot`), der zu groß ist. An der −Z-Seite quillt ein dicker, krummer Kabelstrang (`plastik_schwarz`) heraus und endet nach 0,15 m in einem Knoten. Ein gelbes Warndreieck aus Geometrie (`kaese`) mit Blitz.
- **Maße/Pivot:** 0,150 × 0,086 × 0,140 m (Kabelstrang zusätzlich, max. 0,15 m nach −Z). Pivot Mitte Unterseite. Im Gehäuse liegt es auf der Seite (siehe 3.2).
- **Animationen:** `install`, `remove`, `fan_spin_loop` (0,5 s, ja, `fan` dreht 360°).

#### 14 · `netzflitzer_1g` – Netzwerkkarte (M2, Teil für den Gebrauchtmarkt)
- **Aussehen:** Kurze Steckkarte in `platine_gruen`, Slotblech in `chrom` an der −Z-Seite mit einer Netzwerkbuchse (`plastik_schwarz`) und zwei LEDs. Auf der Karte ein Chip mit kleinem Kühlkörper, der wie ein Irokesenschnitt aussieht. Kontaktleiste `gold`.
- **Maße/Pivot:** 0,020 × 0,100 × 0,125 m (Karte 0,065 hoch, Blech 0,10 hoch) `[ANNAHME]`, Pivot Mitte der Kontaktleiste unten.
- **Animationen:** `install`, `remove`.

### 4.2 Fertiger Server im Regal

#### 7 · `server_blechkiste_2000` – zusammengebauter Server (M1)
- **Aussehen:** Wie `blechkiste_2000`, aber **geschlossen und vereinfacht**: kein Innenleben, Seitenteil fest, gleiche Beule, gleiches Grinse-Gitter, gleicher Bierdeckel-Fuß. Front mit Power-Knopf und drei LEDs: `led_power` (grün), `led_disk` (orange), `led_error` (rot), je mit `_glow`. Hinten der Lüfter `fan_0`, das Netzteil-Ende und die I/O-Blende; die Buchsen sind Empties `port_power` (Kaltgerätebuchse) und `port_network` (Netzwerkbuchse), lokale +Z zeigt nach hinten raus. Das Kabel steckt das Spiel dort ein (früher: festes gelbes Kabelstück). Steht in großer Zahl im Regal, deshalb sparsam.
- **Ein/aus/Fehler:** Das Spiel setzt Emission der LED-Materialien und skaliert `*_glow`. Aus: alle Glows 0. An: `led_power_glow` 1. Fehler: `led_error_glow` blinkt.
- **Maße/Pivot:** 0,22 × 0,50 × 0,48 m, Pivot Mitte unten, Front +Z. `anchor_altar` an der Frontoberkante (0, 0,47, +0,24), `fx_top` oben mittig (0, 0,50, 0).
- **Animationen:**

| Name | Dauer | Loop | Bewegung |
|---|---|---|---|
| `power_on` | 0,6 s | nein | `body` duckt sich (Squash 0,92), hüpft 2 cm hoch (Stretch 1,05), landet und federt nach. `led_power_glow` geht bei 0,2 s an. |
| `power_off` | 0,5 s | nein | `body` sackt kurz zusammen (Squash 0,95) und richtet sich auf. `led_power_glow` geht auf 0. |
| `fan_spin_loop` | 0,5 s | ja | `fan_0` dreht 360° |
| `led_disk_blink_loop` | 0,5 s | ja | `led_disk_glow` blinkt unregelmäßig (wie Gehäuse) |
| `led_error_blink_loop` | 1,0 s | ja | `led_error_glow` 0,5 s an, 0,5 s aus |
| `crash_shake` | 1,0 s | nein | Absturz: `body` zittert stark (±3°), springt bei 0,6 s kurz hoch und landet schief, dann wieder gerade |

### 4.3 Garage und Möbel
Positionen aus `game/scripts/Main.cs`: Werkbank-Mitte (−1,5 / 0 / −2,5), Regal-Mitte (1,8 / 0 / −2,6), Admin-Monitor auf der Werkbank hinten (−1,5 / 0,9 / −2,7). Rückwand bei z = −3,0, Kamera-Start bei (0 / 1,7 / 2,5) mit Blick nach −Z.

#### 8 · `garage_room` – Garage mit Tor (M1)
- **Aussehen:** Einzelgarage, innen 6,0 × 2,6 × 6,0 m. Boden aus `beton` mit einem dunkleren Ölfleck (flache Scheibe, leicht erhöht) und Riss-Geometrie. Wände in `putz`, nicht ganz gerade: die Rückwand leicht gewölbt, Ecken etwas schief. An der Rückwand eine Lochwand mit echtem Werkzeug an Haken (Hammer, Maulschlüssel, zwei Schraubendreher, Kombizange, Maßband, Fuchsschwanz), dahinter aufgemalte Umrisse; ein Umriss ist leer. [GEÄNDERT] Elektrik auf Putz und nachvollziehbar verlegt: Unterverteilung `fuse_box` rechts neben dem Tor, weiße Kabelkanäle (`cable_ducts`) als Trasse 0,16 m unter der Decke mit senkrechten Abgängen. Lichtschalter `light_switch_door` (Tor, schaltet `lamp`) und `light_switch_bench` (Werkbank, schaltet `work_lamp`), je mit Wippe `<name>_rocker`. Steckdosen: `socket_door` (Feuchtraum, doppelt), `socket_bench` (Schuko doppelt, Steckdosenleiste steckt drin), `socket_shelf` (Feuchtraum, Kabel zum Regal), `socket_cee` (rote CEE-Dose 400 V). LED-Pendelleuchte `work_lamp` mit `work_lamp_glow` über der Werkbank. [GEÄNDERT] An der rechten Wand (+X) ein kleines hohes Fenster mit Sonnenstrahl-Fläche (`mat_glow_sun`, `#FFF2B0`, Emission 1). An der Decke eine Neonröhre (Node `lamp`, `kerze`-Röhre plus `lamp_glow`). An der Vorderwand (+Z) ein Schwingtor in `tor_gruen` mit Sicken und einem schiefen Griff. Draußen vor dem Tor eine Einfahrt aus `asphalt`, 6 × 3 m (Node `exterior`), damit offenes Tor nicht ins Leere zeigt. [GEÄNDERT, D-022] Dahinter schließt die Straße an (Modell 28 `street_scene`).
- **Maße/Pivot:** Innenraum 6,0 × 2,6 × 6,0 m. Wände 0,1 m dick, mittig auf der Raumgrenze (±3,0 m, wie `Main.cs`). Pivot = Mitte Fußboden, Oberkante Boden y = 0. Normalen innen. Wände außen mit Rückfläche, weil man bei offenem Tor rausschaut. Toröffnung 2,4 × 2,1 m `[ANNAHME]`, mittig in der +Z-Wand.
- **Anschlusspunkte:** `anchor_workbench` (−1,5, 0, −2,5), `anchor_shelf` (1,8, 0, −2,6), `anchor_chair` (−1,5, 0, −1,7), `anchor_coffee_corner` (−2,6, 0, −1,0) `[ANNAHME]`, `anchor_spawn` (0, 0, 2,5) mit Blick −Z. Tor-Node `door_panel`, Pivot an der Oberkante der Toröffnung (Drehachse X).
- **Animationen:**

| Name | Dauer | Loop | Bewegung |
|---|---|---|---|
| `door_open` | 2,0 s | nein | `door_panel` ruckelt 0,3 s (klemmt), schwingt dann um X nach oben und innen bis waagerecht unter die Decke und federt nach. **Endet offen.** |
| `door_close` | 2,0 s | nein | umgekehrt, schlägt am Ende mit Squash 0,95 auf den Boden |
| `lamp_flicker` | 1,2 s | nein | `lamp_glow` flackert beim Einschalten 3× (Skalierung 0/1), dann an |

- **[NEU, D-026] Überarbeitung:** Details aus [Grafik](features/graphics/design.md) Regel 9: innen Torrahmen mit Laibung, Führungsschienen, Federn und Seilzug; Stromzähler `power_meter` neben `fuse_box`; Wandbrett über der Werkbank mit Kartons und Farbdosen; Feuerlöscher `extinguisher` (Aufkleber „Für Netzteile“); Fußleisten, Lüftungsgitter, Spinnweben, Reifenspuren. Verbindungstür `house_door` in der linken Wand (Rahmen, Klinke `house_door_handle`, Zettel `house_door_note`, Lichtspalt `house_door_gap_glow` unter `lights_night`). Außen: Putzsockel in `ziegel`, Regenrinne mit Fallrohr, Außenlampe `outdoor_lamp` mit `_glow` und `anchor_outdoor_lamp_light`, Hausnummer „42a“, Tor außen mit Schloss und Lüftungsschlitzen, Einfahrt mit Pflasterfugen und Pfütze in `pfuetze`. Glanzstreifen `window_shine` am Fenster. Neue Anker: `anchor_door_light` (Mitte Toröffnung innen, für das Licht auf die Einfahrt). Budget 40 000.

#### 9 · `workbench` – Werkbank (M1)
- **Aussehen:** Dicke Holzplatte in `holz_hell` mit Brandfleck, Kaffeeringen (flache dunkle Ringe aus `kaffee`) und abgerundeten Kanten. Vier Beine in `holz_dunkel`, eins kürzer und mit einem Buch-Stapel unterlegt. Ein großer Schraubstock in `rot` an der linken Ecke. Unter der Platte ein Zwischenbrett für den Admin-PC-Tower. Wirkt solide und gemütlich, leicht durchhängend in der Mitte (2 cm).
- **Maße/Pivot:** 1,8 × 0,9 × 0,7 m (wie `Main.cs`). Pivot Mitte unten. Oberkante 0,9 m = Hüfthöhe bei 1,7 m Auge. Die Abstellfläche bleibt an den Anker-Stellen waagerecht.
- **Anschlusspunkte (lokal)** `[ANNAHME]`: `anchor_server` (+0,55, 0,9, 0,0) für das Gehäuse in der Nahansicht, `anchor_monitor` (0, 0,9, −0,2), `anchor_keyboard` (0, 0,9, +0,15), `anchor_duck` (−0,75, 0,9, +0,2), `anchor_mug` (−0,45, 0,9, +0,2), `anchor_coffee` (−0,7, 0,9, −0,2), `anchor_pc_tower` (−0,55, 0,1, 0,0) auf dem Zwischenbrett, `anchor_power_strip` (+0,3, 0,9, −0,3), `cam_closeup` (+0,55, 1,45, +0,40) mit −Z auf `anchor_server` gerichtet.
- **Animationen:** `wobble` (0,5 s, nein): `body` wackelt ±1,5° seitlich, wenn ein Teil eingerastet ist oder der Spieler draufhaut.

#### 10 · `heavy_shelf` – Schwerlastregal (M1)
- **Aussehen:** Stecksystem aus vier Stützen in `regal_orange` mit Lochmuster und vier Böden aus `spanplatte`. Die Stützen sind sichtbar schief (bis 3°), eine ist mit Gaffa-Tape (`klebeband`) geflickt. Ein Boden hängt sichtbar 1 cm durch. Die Stellflächen an den Slots bleiben waagerecht. Oben auf dem Regal ein vergessener Karton (einfache Box, `karton`).
- **Maße/Pivot:** 1,0 × 1,8 × 0,5 m (wie `Main.cs`). Pivot Mitte unten. 4 Böden, Oberkanten bei y = 0,08 / 0,64 / 1,20 / 1,76, Bodenstärke 0,03. Lichte Höhe 0,53 m reicht für einen Server (0,50). 3 Server pro Boden.
- **Anschlusspunkte:** `shelf_slot_<e>_<p>` mit e = 0–3 (Boden von unten), p = 0–2 (links → rechts) an x = −0,33 / 0 / +0,33, y = Boden-Oberkante, z = 0. Achsen wie das Regal. 12 Plätze.
- **Animationen:** `wobble` (0,8 s, nein): `body` schwankt ±2° um die Bodenkante und schwingt 2× nach, wenn ein Server abgestellt wird.

#### 11 · `admin_monitor` – Monitor des Admin-PCs (M1)
- **Aussehen:** Alter, bauchiger Röhrenmonitor-Look in `plastik_beige` (vergilbt), leicht zu groß im Kopf auf einem dünnen Standfuß, wie ein Kopf auf einem Hals. Der Bildschirm ist leicht nach außen gewölbt dargestellt, aber das Mesh `screen` ist **flach**. Unten rechts ein kleiner Power-Knopf und `led_power` mit `_glow`. Am Rahmen klebt ein Notizzettel (`papier`), ohne Schrift. Hinten ein dickes krummes Kabel, 0,1 m.
- **Maße/Pivot:** 0,50 × 0,45 × 0,22 m inkl. Fuß `[ANNAHME]` (Greybox: 0,5 × 0,4 × 0,1). Pivot Mitte unten am Fuß. Mesh `screen` 0,40 × 0,30 m (4:3) `[ANNAHME]`, UV 0–1, Mitte ca. 0,25 m über dem Fuß, also auf rund 1,15 m Höhe auf der Werkbank.
- **Animationen:** `power_on` (0,5 s, nein): Monitor hüpft kurz (Squash/Stretch), `led_power_glow` geht an.

#### 12 · `admin_pc_tower` – Rechner des Admin-PCs (M1)
- **Aussehen:** Kleiner vergilbter Tower in `plastik_beige` mit Diskettenschlitz-Andeutung (nur ein Schlitz, kein Logo), großem rundem Knopf und `led_power`/`led_disk` mit `_glow`. Ein Aufkleber-Rechteck (`papier`) mit einem großen Kaffeebohnen-Symbol als Geometrie.
- **Maße/Pivot:** 0,18 × 0,38 × 0,40 m `[ANNAHME]`, Pivot Mitte unten. Steht auf dem Zwischenbrett der Werkbank (`anchor_pc_tower`).
- **Animationen:** `led_disk_blink_loop` (0,5 s, ja), `fan_spin_loop` (0,5 s, ja, hinterer Lüfter `fan_0`).

#### 13 · `keyboard` – Tastatur und Maus (M1)
- **Aussehen:** Dicke, alte Tastatur in `plastik_beige` mit sichtbaren einzelnen Tasten (vereinfacht zu Reihen, ca. 60 Tasten). Die Leertaste ist riesig. Eine Taste fehlt (Loch). Daneben rechts eine Kugelmaus (Node `mouse`) mit krummem Kabel. Keine Beschriftung, keine Logos. 8 einzelne Tasten-Nodes `key_0` … `key_7` für die Tipp-Animation.
- **Maße/Pivot:** 0,45 × 0,04 × 0,16 m (Tastatur 0,38 breit plus Maus) `[ANNAHME]`, Pivot Mitte unten der Tastatur.
- **Animationen:** `typing_loop` (0,8 s, ja): `key_0` … `key_7` tauchen versetzt kurz 3 mm ab und federn hoch.

#### 15 · `office_chair` – Bürostuhl (M2)
- **Aussehen:** Schäbiger Drehstuhl: Sitz und Lehne in `rot`, Sitzfläche mit X-förmigem Gaffa-Tape-Flicken. Die Lehne hängt 8° nach hinten weg. Fünfstern-Fuß in `plastik_schwarz`, eine Rolle fehlt und ist durch einen Holzklotz ersetzt. Gasdruckfeder etwas zu lang.
- **Maße/Pivot:** 0,60 × 1,00 × 0,60 m `[ANNAHME]`, Sitzhöhe 0,48 m. Pivot Mitte unten. Node `seat` (alles über dem Fuß) dreht sich.
- **Animationen:** `spin` (1,0 s, nein): `seat` dreht 360° mit Ausrollen. `sag` (0,6 s, nein): Sitz sackt 4 cm ab (Squash) und kommt langsam hoch.

### 4.4 Humor und Leben

#### 16 · `power_strip` – Steckdosenleiste (M2)
- **Aussehen:** Sechsfach-Leiste in `kerze` (weiß), bauchig und leicht verbogen. Ein roter Kippschalter (`rot`) mit `led_power` plus `_glow`. Drei Stecker stecken schon drin (`plastik_schwarz`), ein Mehrfachstecker auf einem Mehrfachstecker als Gag. Kabel ringelt sich 0,2 m weg.
- **Maße/Pivot:** 0,36 × 0,045 × 0,06 m (ohne Kabel und Stecker) `[ANNAHME]`, Pivot Mitte unten. `fx_spark` am Mehrfachstecker.
- **Animationen:** `overload_shake` (0,8 s, nein): `body` zittert, der Schalter springt um (Rotation 20°), danach ruhig.

#### 17 · `cable_power_1m` – krummes Stromkabel (M2)
- **Aussehen:** Dickes Kabel (Ø 1,5 cm, übertrieben) in `plastik_schwarz`, eine weiche Schlangenlinie mit einem Knoten in der Mitte, an einem Ende ein Stecker (`plastik_schwarz`, Kontakte `chrom`). 8–10 Segmente rund (6 Seiten). Liegt flach auf dem Boden.
- **Maße/Pivot:** 1,0 × 0,03 × 0,25 m `[ANNAHME]`, Pivot am Stecker-Ende unten. Ohne Animation.

#### 18 · `cable_pile` – Kabelsalat-Haufen (M2)
- **Aussehen:** Verknäulter Haufen aus 5–6 Kabeln in `plastik_schwarz`, `kaese` (gelbes Netzwerkkabel) und `blech_blau`, aus dem ein einzelner Stecker wie eine Hand herausragt. Darauf ein Zettel (`papier`), ohne Schrift.
- **Maße/Pivot:** 0,50 × 0,15 × 0,40 m `[ANNAHME]`, Pivot Mitte unten. Ohne Animation.

#### 19 · `coffee_machine` – Kaffeemaschine (M2, Feature „Kaffee & Energie“)
- **Aussehen `state_ok`:** Filtermaschine in `rot` mit Bauch, Wassertank hinten, schräg aufgesetztem Deckel, Glaskanne (`chrom`-Rand, Inhalt `kaffee` als Mesh `coffee_level`). Ein großer runder Knopf in `kerze` mit `led_power` plus `_glow`. Wirkt wie ein stolzes, rundes Tierchen.
- **Aussehen `state_kaputt`:** Gleiche Grundform, aber der Deckel steht schief offen, eine Feder (Spirale, `chrom`) ragt heraus, die Kanne hat einen Sprung (Zickzack-Geometrie) und ein Pflaster-Kreuz (`klebeband`). Über allem ein festes Rauchwölkchen-Mesh `smoke_puff` (3 Kugeln, `dampf`, Grau-Ton `#C9C9C9`).
- **Maße/Pivot:** 0,22 × 0,36 × 0,28 m `[ANNAHME]`, Pivot Mitte unten. `anchor_cup` unter dem Auslauf, `fx_steam` über dem Tank, `fx_smoke` oben.
- **Animationen:**

| Name | Dauer | Loop | Bewegung |
|---|---|---|---|
| `brew` | 4,0 s | nein | `state_ok`: Maschine atmet 3× (Squash/Stretch 0,95/1,05), Deckel hebt sich kurz, `coffee_level` wächst von Skalierung Y 0 auf 1, am Ende ein zufriedener Hüpfer |
| `broken_idle_loop` | 2,0 s | ja | `state_kaputt`: Maschine zuckt alle ~0,7 s kurz zur Seite (±4°), die Feder schwingt, `smoke_puff` pulsiert (Skalierung 0,8 ↔ 1,2) |
| `broken_sputter` | 1,5 s | nein | `state_kaputt`: Versuch zu brühen, 3 heftige Ruckler, der Deckel klappt auf und fällt zu, `smoke_puff` wird groß (1,5) und wieder klein |

#### 20 · `coffee_mug` – Kaffeetasse (M2)
- **Aussehen:** Dicke Tasse in `rot` mit übergroßem Henkel und einer abgeschlagenen Stelle am Rand. Aufdruck als kleine Textur oder Geometrie: ein zwinkernder Smiley mit Augenringen (eigenes Motiv). `state_voll`: Kaffee-Scheibe `kaffee` 1 cm unter dem Rand. `state_leer`: brauner Ring innen am Boden.
- **Maße/Pivot:** 0,11 × 0,10 × 0,08 m inkl. Henkel (Henkel zeigt nach +X) `[ANNAHME]`, Pivot Mitte unten. `fx_steam` über der Öffnung.
- **Animationen:** `steam_loop` (1,5 s, ja): Node `steam` (2 kleine Dampf-Kringel, `dampf`) steigt auf, wird größer und verschwindet (Skalierung 1 → 0). Nur bei `state_voll` sichtbar.

#### 21 · `rubber_duck` – Gummiente (M2, Rubber-Duck-Debugging)
- **Aussehen:** Klassische Badeente in `ente_gelb` mit dickem `ente_orange`-Schnabel, aber eigenes Design: große Augen mit Brille (zwei Ringe, `plastik_schwarz`) und ein Mini-Headset-Bügel über dem Kopf, als würde sie Support machen. Leicht nach vorn geneigt, neugierig. Sehr rund, Squash-freundlich.
- **Maße/Pivot:** 0,09 × 0,10 × 0,11 m `[ANNAHME]` (übertrieben groß für eine Badeente), Pivot Mitte unten. `fx_tip` über dem Kopf (dort erscheint die Sprechblase).
- **Animationen:**

| Name | Dauer | Loop | Bewegung |
|---|---|---|---|
| `squeak` | 0,4 s | nein | `body` wird flachgedrückt (Y 0,7, XZ 1,2), schießt hoch (Y 1,2, XZ 0,9), federt 2× nach. Schnabel öffnet sich (Node `beak_lower` Rotation 15°). |
| `idle_loop` | 3,0 s | ja | sanftes Wippen ±3°, Kopf neigt sich einmal zur Seite |

#### 22 · `server_altar` – kleiner Server-Altar (M2, Uptime-Gag)
- **Aussehen:** Kleines Holzbrett (`holz_dunkel`) mit zwei Klammern (`blech_grau`), die vorn oben am Server einhaken. Darauf ein Teelicht/Kerzenstummel in `kerze` mit Wachsnase, Flamme `flame` (Tropfenform, `flamme`, Emission). Daneben ein winziger Bilderrahmen (Inhalt: Platte mit Herz als Geometrie) und eine Mini-Blume in einer Flasche (`kaese`-Blüte).
- **Maße/Pivot:** 0,16 × 0,12 × 0,08 m `[ANNAHME]`, Pivot an der Hinterkante der Klammern (sitzt auf `anchor_altar` des Servers), Front +Z.
- **Animationen:** `flame_flicker_loop` (1,0 s, ja): `flame` wackelt ±8° und skaliert unregelmäßig 0,85–1,15. `appear` (0,8 s, nein): Altar ploppt aus Skalierung 0 mit Überschwingen 1,2 auf 1.

#### 23 · `flyer_stack` – Flyer-Stapel (M2, Nebenjob „Flyer verteilen“)
- **Aussehen:** Stapel A5-Zettel in `papier`, unordentlich, ein paar Blätter verrutscht und eins mit Eselsohr. Motiv auf dem obersten Blatt (kleine Textur oder Geometrie): ein Server mit Smiley und ein Pfeil nach oben, **kein Firmenname**. Ein Gummiband (`rot`) um den Stapel. `state_voll`: ca. 5 cm hoch. `state_wenig`: 3 lose Blätter.
- **Maße/Pivot:** 0,15 × 0,05 × 0,21 m, Pivot Mitte unten. Ohne Animation.

#### 24 · `pizza_box` – Pizzakarton (M2, Deko)
- **Aussehen:** Fettiger Pizzakarton in `karton` mit dunklem Fettfleck und einem gemalten Schnurrbart-Koch-Gesicht als eigene Geometrie (kein Markenlogo). Deckel-Node `lid` mit Scharnier an der Hinterkante (−Z). Innen: eine einzige übrig gebliebene Pizza-Ecke (`kaese`, `rot`-Salami-Kreise) und Krümel.
- **Maße/Pivot:** 0,33 × 0,05 × 0,33 m geschlossen, Pivot Mitte unten.
- **Animationen:** `lid_open` (0,6 s, nein): `lid` klappt um 100° auf und federt nach. **Endet offen.** `lid_close` (0,5 s, nein): klappt zu mit Squash.

### 4.5 Spielfigur

#### 25 · `fp_arms` – Ego-Arme (M2)
- **Aussehen:** Zwei Unterarme mit Händen, sichtbar ab Mitte Unterarm. Ärmel eines Hoodies in `hoodie` mit dicken Bündchen. Hände in `haut`, **übertrieben groß** (ca. 1,4-fach), cartoonhaft mit 4 Fingern, weiche runde Formen. Am linken Handgelenk eine billige Digitaluhr (`plastik_schwarz`), am rechten Daumen ein Pflaster (`klebeband`). Für den Schatten gibt es zusätzlich die Ganzkörperfigur (Modell 29 `player_body`).
- **Koordinaten (Ausnahme):** Diese Datei hängt an der Kamera. Pivot = Augpunkt (0, 0, 0), **Blick nach −Z**, +Y oben. In Ruhe liegen die Hände ca. 0,35 m unter dem Auge und 0,45 m vor dem Auge, ±0,2 m seitlich.
- **Rig:** Eine Armature `rig` mit je Seite `upperarm`, `forearm`, `hand` und je Finger 2 Knochen (Daumen 2). Knochennamen mit Suffix `_l`/`_r`. Empty `grip_r` am Knochen `hand_r` (Handfläche) zum Einhängen von Teilen.
- **Maße:** Hülle ca. 0,70 × 0,40 × 0,65 m in Ruhepose. Budget 6 000.
- **Animationen:**

| Name | Dauer | Loop | Bewegung |
|---|---|---|---|
| `idle_loop` | 3,0 s | ja | leichtes Atmen: Arme heben und senken sich 1 cm, Finger zucken einmal |
| `grab` | 0,4 s | nein | rechte Hand greift nach vorn-unten, Finger schließen sich, kurzer Squash der Hand beim Zugreifen |
| `hold_loop` | 1,0 s | ja | rechte Hand hält etwas vor sich (an `grip_r`), wippt leicht |
| `insert` | 1,5 s | nein | passend zu `install`: Hand führt nach unten, drückt bei 1,1 s fest zu (Hand squasht), zieht zurück |
| `pull` | 1,0 s | nein | passend zu `remove`: Hand greift, ruckt bei 0,2 s, zieht nach oben |
| `type_loop` | 0,8 s | ja | beide Hände tippen versetzt, Finger hüpfen, ab und zu ein übertriebener Enter-Schlag mit rechts |
| `drink` | 2,0 s | nein | rechte Hand führt eine Tasse (an `grip_r`) zum Gesicht, kippt sie, kurzes Zittern vor Glück, zurück |
| `shield_eyes` | 3,0 s | nein | Sonnenlicht-Gag: 0–0,3 s beide Hände zucken erschrocken hoch (Anticipation), 0,3–0,6 s rechte Hand schnellt als Schirm vor die Augen (flach, Daumen unten), 0,6–2,5 s hält zitternd, linke Hand tastet seitlich, 2,5–3,0 s langsam runter |

### 4.6 Später

#### 26 · `schnellwechsler_hs4` – Hot-Swap-Gehäuse (später)
- **Aussehen:** Robuster Tower in `blech_grau` mit `blech_blau`-Akzenten, gerade und ordentlich (als Kontrast zur Blechkiste: „das erste richtige Gehäuse“). Vorn 4 Plattenschächte mit Klappen-Griffen in `rot`, je eine `led_disk_<n>` mit `_glow`. Gleiche Innenaufteilung wie die Blechkiste, damit Board und Netzteil gleich sitzen.
- **Maße/Pivot:** 0,22 × 0,50 × 0,48 m `[ANNAHME]`, Pivot Mitte unten. `slot_board` und `slot_psu` exakt wie in 3.2.
- **Bays:** `bay_0` … `bay_3` an x = 0, y = 0,02 / 0,055 / 0,09 / 0,125, z = +0,1665 `[ANNAHME]`. Lokale +Y → +Y (Platte liegt flach), lokale +Z → −Z (Anschlussseite nach hinten), Einschub von vorn. Die Schachtklappen sind eigene Nodes `bay_door_<n>`.
- **Animationen:** `fan_spin_loop` (0,5 s, ja), `bay_door_<n>_open` / `bay_door_<n>_close` (je 0,3 s, nein, Klappe 90° um X mit Nachfedern), `led_disk_blink_loop` (0,5 s, ja, alle vier versetzt).

#### 27 · `laptop` – Laptop (später, D-005)
- **Aussehen:** Dicker, alter Laptop in `blech_grau` mit Aufklebern als einfache Geometrie (Stern, Kaffeebohne, Ente). Ein Scharnier hält mit Gaffa-Tape. Mesh `screen` (UV 0–1, 16:10) im Deckel-Node `lid`.
- **Maße/Pivot:** 0,34 × 0,025 × 0,24 m geschlossen `[ANNAHME]`, Pivot Mitte unten, Scharnier an −Z.
- **Animationen:** `lid_open` (0,8 s, nein, `lid` auf 110° mit Nachfedern, endet offen), `lid_close` (0,5 s, nein).

### 4.7 Umgebung und Ganzkörper (D-022)
Details und Zahlen: [Grafik & Umgebung](features/graphics/design.md).

#### 28 · `street_scene` – Vorstadtstraße vor der Garage
- **Aussehen:** Schiefe Comic-Vorstadt. Ab der Einfahrt (z = +6) Bürgersteig mit Bordstein, dann eine zweispurige Straße mit Zebrastreifen, Gullydeckeln und 3 Straßenlaternen (`lamp_post_<n>` mit `_glow`). Gegenüber 3–5 Häuser mit Satteldach, Vorgarten, Zaun, Hecke, Briefkasten; Fenster als eigene Meshes `house_<n>_windows` mit Material `mat_glow_window` (Emission vom Spiel gesteuert, abends an). Ein Haus mit Satellitenschüssel, eins mit Klingelschild „K. Kabel“ (Kalle). Bäume (runde Comic-Kronen), Büsche, 2 Mülltonnen, ein parkendes Auto (erfunden, kein echtes Modell), ein Fahrrad am Zaun. Dahinter Hügel und Dächer als flache Silhouetten-Karten.
- **Maße/Pivot:** ca. 40 × 12 × 40 m, Pivot = Mitte Garagen-Fußboden wie `garage_room` (passt ohne Verschieben). Budget 60 000 gesamt, entfernte Teile als Silhouette.
- **Anschlusspunkte:** `anchor_parcel` (vor dem Tor, für Lieferkarton), `anchor_sun` (Richtung der Sonne mittags), `bound_walk` (Empty mit Ausdehnung des begehbaren Bereichs).
- **Animationen:** `trees_sway_loop` (4,0 s, ja, Kronen wiegen leicht). *(noch nicht gebaut)*
- **Stand (D-026, Überarbeitung gebaut):** `tools/blender/models/street_scene.py`, ca. 142 000 Dreiecke (vorher ca. 51 000; Budget 180 000), 227 Mesh-Objekte (je Gruppe und Material eins: `street`, `props`, `plants`, `backdrop`, `house_<n>`, `house_<n>_details`). Häuser: `house_0` Bungalow, `house_1` Spitzdachhaus, `house_2` Kalle, `house_3` Doppelhaus mit Garage und Wohnwagen, `house_4` penibles Haus rechts neben der Garage. Anker: `anchor_lamp_light_0…3` (4 Laternen, je zwei pro Straßenseite), `anchor_porch_light_0…4` (direkt unter `house_<n>`), `anchor_parcel`, `anchor_sun`, `bound_walk`. Unter `lights_night`: `house_<n>_lit` (alle hellen Scheiben eines Hauses als ein Mesh), `light_patches` (alle Lichtflecken, eigenes Material `mat_glow_patch`, Emission 0,5, damit das Spiel sie halbtransparent machen kann), `lamp_post_<n>_glow`, `lamp_post_<n>_cone` (`mat_glow_window`, deckend exportiert: das Spiel muss ihn durchscheinend machen, sonst verdeckt der Kegel die Sicht), `porch_light_<n>_glow` (bei Haus 3 zusätzlich `porch_light_3_a_glow` der zweiten Hälfte, ohne Anker), `kalle_leds_0…4`. Abweichungen: Häuser heißen `house_<n>` statt `house_bungalow` usw.; kein `tv_flicker` in der Straße (der Fernseher gehört zu Modell 32); Fensterglas bleibt unter `house_<n>` (auch in der Ferne sichtbar), Rahmen/Gardinen unter `_details`; Haus 4 steht absichtlich kerzengerade (Witz des peniblen Hauses), sein Zwerg sitzt auf dem Vordach, weil das Garagenfenster über Augenhöhe liegt und man den Boden nicht sieht; Maße ca. 195 × 57 × 135 m wegen Hügeln, Kurve und Kreuzung. Der Rasen liegt 6 cm unter der Einfahrt, sonst flackern beide. Frei gehalten: x −3,3…+3,3 bei z 2,8…8,2 und x −12,4…−2,9 bei z < 6 (prüft das Skript per `assert`). Vorschauen aus Spielersicht: `docs/model-previews/street_scene*.png`.

- **[NEU, D-026] Überarbeitung:** siehe [Grafik](features/graphics/design.md) Regel 8. Fünf Haustypen statt einem: `house_bungalow`, `house_tall`, `house_kalle`, `house_neat` (Haus 4 rechts, durchs Garagenfenster sichtbar), `house_semi`. Jedes Haus mit Tür (Rahmen, Füllungen, Klinke, Briefschlitz, Klingel, Hausnummer, Stufe, Vordach/Lampe), Fenstern mit Rahmen, Sprossen, Fensterbank, Gardine/Rollo (gewürfelt, fester Seed), Glas in `glas` mit `_shine`, Regenrinne, Fallrohr, Schornstein, Mülltonnen-Box. Straße: Gullys, Schachtdeckel, abgesenkte Bordsteine an Einfahrten, Gehwegfugen, Schilder („Platinenweg“, Tempo 30), Bank, Verteilerkasten („Glasfaser kommt bald!“), Hydrant, Bushaltestelle, zwei Autos (Lack + Glas glänzend, eins mit Dachbox), Fahrrad, Roller, Laub, Blumenbeete, Bäume rund und spitz. Straßenende: Kurve links, Kreuzung rechts; Landmarken Funkmast und Kirchturm als Silhouette. Nachts unter `lights_night`: beleuchtete Fenster, Lichtflecken unter den Fenstern (flache Meshes), Lichtkegel der Laternen `lamp_post_<n>_cone`, Kalles Kellerfenster-LEDs `kalle_leds_<n>`, Fernseher-Fläche `tv_flicker` (`glow_tv`). Neue Anker: `anchor_porch_light_<n>` je Haustür. **Detailstufen:** Kleinteile jedes Hauses unter einem Empty `house_<n>_details`, das Spiel blendet es ab 25 m aus (`VisibilityRange`). Budget 180 000.

#### 32 · `player_house` – eigenes Haus an der Garage (D-026)
- **Aussehen:** Zweistöckiges Wohnhaus, links an die Garage gebaut (teilt die Wand bei x = −3,0), Front zur Straße (+Z), 1 m hinter der Torflucht. Putz in `haus_weiss` mit Sockel in `ziegel`, Satteldach in `dach_rot` mit einer Gaube, Schornstein. Haustür mit Vordach, zwei Stufen, Fußmatte („Kein Zutritt für Bugs“), Klingel mit zwei Schildern („Pingel“, „Garage: Chef“), Hausnummer 42, Wandbriefkasten, Außenlampe `porch_lamp` mit `_glow`. Fenster mit Fensterbänken, Gardinen, ein Blumenkasten, Rollo im Obergeschoss halb unten; Kellerfenster und Kellertür an der Seite (für einen späteren Ausbau). Regenrinne, Fallrohr, Zählerkasten. Vorgarten mit Weg, Beet und Gartenzwerg mit LAN-Kabel. Leicht schief (D-008).
- **Maße/Pivot:** ca. 9 × 8,5 × 8 m; Pivot = Mitte Garagen-Fußboden wie `garage_room` (passt ohne Verschieben). Budget 25 000.
- **Nachts:** unter `lights_night`: zwei beleuchtete Fenster, `tv_flicker` in Pingels Wohnzimmerfenster (Spiel lässt die Emission flackern), `porch_lamp_glow`. Anker `anchor_porch_lamp_light`, `anchor_tv_light` (Spiel setzt ein flackerndes Licht).
- **Abnahme extra:** Keine Lücke und kein Z-Fighting an der gemeinsamen Wand mit `garage_room`; die Garagen-Verbindungstür sitzt an derselben Stelle wie eine (geschlossene) Tür im Flur dahinter — es reicht eine schwarze Fläche hinter dem Lichtspalt.
- **Stand:** gebaut mit `tools/blender/models/player_house.py`, ca. 20 600 Dreiecke, 27 Mesh-Objekte (je Material eins). Außenmaße mit Dachüberstand, Antenne und Vorgarten ca. 10,2 × 9,7 × 11,5 m; Baukörper x −12…−3,06, z −5…+2, Traufe 5,3 m, First 8,0 m. Abweichungen: Der Lampen-Anker heißt `anchor_porch_lamp_light` (nicht `anchor_porch_light`), die Lampe `porch_lamp_glow`. Beleuchtete Fenster `win_kitchen_lit` und `win_up_r_lit`. Fenster und Türen sind auf die Wand gesetzt (keine Wandöffnungen); Gardinen, Rollos und Leuchtscheiben liegen vor dem Glas, weil `mat_glas` im Spiel deckend ist. Die rechte Hauswand endet bei x = −3,06 (1 cm vor der Garagen-Außenwand); eine schwarze Fläche hinter der Verbindungstür gibt es nicht, die Garagenwand ist dort geschlossen. Fensterrahmen in `holz_dunkel` statt Weiß (auf weißem Putz sonst unsichtbar), kein Zaun.

#### 29 · `player_body` – Ganzkörperfigur für den Schatten
- **Aussehen:** Dieselbe Figur wie `fp_arms`: Hoodie in `hoodie`, Jeans, dicke Turnschuhe, großer Kopf mit wuscheligen Haaren (Comic-Proportionen, D-008). Wird nur als Schatten gesehen, Silhouette ist daher wichtiger als Details.
- **Maße/Pivot:** ca. 0,6 × 1,8 × 0,4 m, Pivot zwischen den Füßen auf dem Boden, Augpunkt bei 1,7 m (Empty `eye`). Budget 8 000.
- **Rig:** Ganzkörper-Armature, Arm-Knochen gleich benannt wie in `fp_arms`, damit beide dieselben Animationen abspielen. Empty `grip_r`.
- **Stand (Phase 18):** gebaut mit `player_body.py`, ca. 6 800 Dreiecke. Abweichung: statt Armature eine Gelenk-Hierarchie aus Empties (`hips`, `torso`, `upperarm_l` …), für einen Schatten reicht das. Vorhanden: `idle_loop`, `walk_loop`, `carry_loop`, `sit_loop`, `type_loop`; `drink`, `grab`, `insert`, `shield_eyes` fehlen noch.
- **Animationen:** `idle_loop`, `walk_loop`, `carry_loop`, `sit_loop`, `type_loop`, `drink`, `grab`, `insert`, `shield_eyes`; Namen und Zeiten wie bei `fp_arms`.

#### 30 · `parcel_box` – Lieferkarton
- **Aussehen:** Brauner Karton mit Klebeband in `klebeband` und einem Bitbasar-Aufkleber (erfunden). Leicht eingedellt.
- **Maße/Pivot:** 0,40 × 0,30 × 0,30 m, Pivot Mitte unten. Budget 1 500. *Stand: gebaut (`tools/blender/models/parcel_box.py`, ca. 450 Dreiecke).* Der große Karton für Komplettserver ist dasselbe Modell, im Spiel doppelt so groß skaliert.

#### 31 · Kabel-Bauteile für verlegte Kabel (D-019)
- `props/cable_plug_power.glb` (Kaltgerätestecker und Schuko-Stecker), `props/cable_plug_lan.glb` (RJ45 mit Knickschutz), `props/cable_clip.glb` (Wandclip), `props/cable_tie.glb` (Kabelbinder). Je ≤ 1 500 Dreiecke. Pivots: Stecker an der Steckfläche, Stecker zeigt nach −Z, Kabel kommt bei +Z heraus; `cable_plug_power` hat die Zustände `state_kaltgeraet` (Server-Ende) und `state_schuko` (Leiste/Wand). Clip: Rückseite auf der Wand, +Z von der Wand weg, Kabel entlang X bei z = 0,0075. Kabelbinder: Ringmitte, Ring um die X-Achse. Das Kabel selbst baut das Spiel als Rohr entlang einer Kurve; Materialien `mat_plastik_schwarz` (Strom) und `mat_kabel_blau` (LAN, neue Palettenfarbe `#3E7CCF` `[ANNAHME]`).
- `props/switch_8.glb` (8-Port-Switch mit `port_<n>` und LED `led_port_<n>` mit `_glow`) und `props/router.glb` (4 Ports wie oben, 2 Antennen). Je ≤ 3 000 Dreiecke. *Stand: Router und Switch gebaut (je ca. 1 500 Dreiecke); Stecker, Clip und Kabelbinder gebaut (Phase 15, je ≤ 800 Dreiecke).*

#### 33 · Netzwerkgeräte (D-029)
- **Aussehen:** je Modell aus dem [Hardware-Katalog](features/hardware-catalog/design.md) „Netzwerkgeräte“ ein eigenes Modell, Comic-Look, Hersteller an Farbe erkennbar: Funkloch weiß-orange mit nutzlosen Antennen, Weichensteller dunkelblau, Knotenpunkt anthrazit mit gelben Griffen. Ports als Reihe mit `port_<n>` und LED `led_port_<n>` (+ `_glow`) wie `switch_8`; Power-LED `led_power`. 19″-Geräte: 0,44 × 0,044 × 0,30 m mit Rack-Ohren, Lüftungsgittern und Typenschild.
- **Dateien:** `props/router_kistchen4.glb` (= bisher `router.glb`), `props/router_kistchen4plus.glb`, `props/router_turm8.glb`, `props/switch_weiche5.glb`, `props/switch_weiche8.glb` (= bisher `switch_8.glb`), `props/switch_weiche16.glb`, `rack/router_k1.glb`, `rack/router_k2.glb`, `rack/switch_stellwerk24.glb`, `rack/switch_stellwerk48.glb`, `rack/switch_kernweiche48x.glb`, `rack/switch_kernweiche32q.glb`. 48-Port-Geräte dürfen Ports und LEDs als ein Mesh je Reihe haben; das Spiel schaltet dann nur `led_power` und eine Leuchtreihe.
- **Stapel-Anker:** Jedes Gerät und jeder Server bekommt `anchor_stack_top` (Mitte Oberseite) für Regel 15 im Zusammenbau.
- **Budget:** Desktop ≤ 2 000, 19″ ≤ 3 000 Dreiecke (vor Faktor 3).
- **Maße (B × H × T, ±5 %, ohne Antennen; die Sim rechnet damit fürs Stapeln):** `router_kistchen4` 0,25 × 0,05 × 0,15 · `router_kistchen4plus` 0,28 × 0,05 × 0,17 · `router_turm8` 0,22 × 0,06 × 0,18 · `switch_weiche5` 0,20 × 0,04 × 0,12 · `switch_weiche8` 0,30 × 0,045 × 0,18 · `switch_weiche16` 0,33 × 0,045 × 0,20 · alle 19″ 0,44 × 0,044 × 0,30. Antennen (Meshes `antenna*`) ragen über die Höhe hinaus, `anchor_stack_top` liegt trotzdem auf dem Deckel (y = H). Pivot Mitte unten, Front +Z.
- **Ports:** `port_<n>` ab 0, bei zwei Reihen oben zuerst (links → rechts), dann unten; Uplinks hinter den normalen Ports. Kistchen 4 0–3, Kistchen 4 Plus 0–3, Turm 8 0–7, Weiche 5 0–4, Weiche 8 0–7, Weiche 16 0–15, K1 0–7 (1G) + 8–9 (10G), K2 0–7, Stellwerk 24 0–23 (2 × 12), Stellwerk 48 0–47 (2 × 24) + 48–51 (10G, 2 × 2), Kernweiche 48X 0–47 (2 × 24), Kernweiche 32Q 0–31 (2 × 16).
- *Stand: gebaut (`tools/blender/models/<name>.py`, gemeinsame Teile in `tools/blender/netz.py`). Dreiecke: Kistchen 4 ≈ 1 600, Kistchen 4 Plus ≈ 1 850, Turm 8 ≈ 2 600, Weiche 5 ≈ 1 450, Weiche 8 ≈ 1 950, Weiche 16 ≈ 3 250, K1 ≈ 1 500, K2 ≈ 1 500, Stellwerk 24 ≈ 1 950, Stellwerk 48 ≈ 2 950, Kernweiche 48X ≈ 2 950, Kernweiche 32Q ≈ 2 400 (Desktop-Geräte Turm 8 und Weiche 16 liegen über 2 000, aber unter dem Limit mit Faktor 3). `router.glb` und `switch_8.glb` bleiben vorerst liegen, bis das Spiel umgestellt ist; Kistchen 4 und Weiche 8 haben dieselben Port-Namen und -Positionen. `anchor_stack_top` auch in `server_blechkiste_2000` (0, 0,504, 0; gemessener Deckel) und `power_strip` (0, 0,047, 0; Oberkante der Dosen), jeweils am Wurzel-Objekt, damit Animationen den Stapel nicht bewegen.*
- [GEÄNDERT] **Rack-Ohren** liegen innerhalb der 0,44 m Breite (Gehäuse 0,40 + 2 × 0,02); Knotenpunkt-Griffe ragen 1,4 cm nach vorn (T gesamt 0,314, in der Toleranz).
- [GEÄNDERT] **Port-LEDs der 19″-Geräte** sind kleine Quader (je `led_port_<n>` + `_glow`, auch bei 48 Ports einzeln statt einer Leuchtreihe); bei 48/32 Ports sind nur die Buchsen je Reihe ein Mesh (`ports_<rj45|sfp>_<start>_row_<r>`). Die Empties `port_<n>` gibt es für jeden Port.
- [GEÄNDERT] **Turm 8** ist kein Turm-Gehäuse, sondern ein flaches Kästchen (Maße oben) mit vier langen Antennen als „Turm“.

### 4.8 Lager-Ecke (Lager-Update)

#### 34 · `storage_shelf` – Lagerregal
- Verzinktes Steckregal mit schiefem Pappschild „LAGER“, 1,2 × 1,9 × 0,55 m, Pivot Mitte unten. Böden-Oberkanten 0,05 / 0,62 / 1,19 / 1,76. Anker `server_slot_0`–`5` (Böden 1–2, x −0,38/0/+0,38), `box_slot_0`–`3` (Boden 3, x −0,42/−0,14/+0,14/+0,42), `carton_slot_0`–`2` (Boden 4). *Stand: gebaut (`tools/blender/models/storage_shelf.py`, ca. 3 400 Dreiecke).*

#### 35 · `moving_box` – Umzugskarton
- Brauner Karton mit Grifflöchern und Klebeband, 0,36 × 0,30 × 0,45 m, Anker `label` vorne (Godot setzt ein Label3D mit Art und Anzahl). *Stand: gebaut (ca. 150 Dreiecke).*

#### 36 · `parts_bin` – Kleinteilekiste
- Blauer Sichtlagerkasten, 0,25 × 0,18 × 0,40 m, Anker `label` am Etikettenhalter. *Stand: gebaut (ca. 240 Dreiecke).*

#### 37 · `bed` – Einzelbett
- Holzrahmen, Matratze, zerknüllte Decke, Kissen, 0,95 × 0,75 × 2,05 m, Kopfende −Z. Steht in der Ecke links vorn (Schlafen Regel 1). *Stand: gebaut (ca. 2 700 Dreiecke).*

### 4.9 Teile-Varianten und Klima (Modell-Update 1)
Bisher bekamen alle Katalogteile ohne eigenes Modell das Startteil ihres Typs. Jetzt gibt es je Bauart ein Modell; die Zuordnung Katalogname → Datei steht in `game/scripts/Models.cs` (`PartModels`). Pivot, Achsen und Einsteckrichtung wie in 3.4, damit alle Varianten in dieselben Slots passen. Geprüft mit `slot_test.py -- <gehäuse> <startteil>=<variante> …` (Blechkiste 2000 und Schnellwechsler HS4: keine Überschneidungen). Gemeinsame Bausteine: `tools/blender/teile.py`, `ram.py`, `cpu.py`. Dreiecke unten sind echte Werte (Budget × 3 nach D-022).

| # | Datei | gilt für | B × H × T (m) | Dreiecke | Gag | Anschlusspunkte / Animationen |
|---|---|---|---|---|---|---|
| 38 | `parts/flitzplatte.glb` | Flitzplatte 120/480/1000/2000 | 0,102 × 0,026 × 0,147 | 724 | 2,5″-SSD mit Gaffa-Kreuz schief in einen 3,5″-Rahmen geklebt, Blitz auf dem Etikett | `fx_smoke`; `install`, `remove` (von −Z) |
| 39 | `parts/blitzplatte_nv.glb` | Blitzplatte NV 1000 | 0,102 × 0,020 × 0,147 | 864 | M.2-Riegel auf schwarzem Schlitten, Kühlkörper mit Rennstreifen, Flammen-Aufkleber | `fx_smoke`; `install`, `remove` (von −Z) |
| 40 | `parts/merkhilfe_ddr4.glb` | Merkhilfe 8/16 GB DDR4 | 0,133 × 0,035 × 0,008 | 888 | blaues Kühlblech mit Sägezahn-Kante, drei rote Rennstreifen | `install`, `remove` |
| 41 | `parts/elefantengedaechtnis_ddr5.glb` | Elefantengedächtnis 16/32 GB DDR5 | 0,133 × 0,043 × 0,008 | 944 | graues Kühlblech läuft in einen Elefantenkopf mit rosa Ohr und Rüssel aus | `install`, `remove` |
| 42 | `parts/rechenknecht_x.glb` | Rechenknecht X8/X12 (K2) | 0,09 × 0,127 × 0,073 | 1 288 | Tower-Kühler, Lüfter hinten mit Gaffa-Streifen | `install`, `remove`, `fan_spin_loop` |
| 43 | `parts/denkmaschine.glb` | Denkmaschine 16/32 (K3) | 0,11 × 0,171 × 0,082 | 2 836 | Doppelturm mit Lüfter dazwischen, nach −Z versetzt (RAM frei, Gehäuselüfter frei); Glühbirne obendrauf | `bulb_glow` (Scale 0, leuchtet im offenen Gehäuse, solange der Server läuft; 4.11); `install`, `remove`, `fan_spin_loop` |
| 44 | `parts/ampere_monster.glb` | Ampère-Monster 800/1200 | 0,152 × 0,090 × 0,237 (mit Kabel) | 2 436 | anthrazit, rote Blitze, roter Lüfterring, modulare Buchsen mit nur einem gesteckten Strang | `fx_smoke`; `install`, `remove`, `fan_spin_loop` |
| 45 | `parts/netzflitzer_10g.glb` | Netzflitzer 10G/25G | 0,027 × 0,100 × 0,125 | 892 | zwei SFP-Käfige, riesiger Kühlkörper mit winzigem, hysterisch schnellem Lüfter | `led_link`, `led_act` (+ `_glow`); `install`, `remove`, `fan_spin_loop` (0,2 s) |
| 46 | `props/ventilator.glb` | Ventilator (Blechbude) | 0,42 × 1,24 × 0,57 | 5 172 | Standventilator, Kopf 6° schief, Gaffa an der Klemmstelle | Nodes `head`, `rotor`, `fx_wind`; `fan_spin_loop`, `oscillate_loop` (4 s, ±30°), `wobble` |
| 47 | `props/klimageraet.glb` | Klimagerät (Blechbude) | 0,53 × 1,29 × 0,76 | 2 376 | Abluftschlauch endet an einem mit Gaffa angeklebten Stück Karton; Eimer unter dem Ablauf | `flap`, `fx_cold`, `fx_drip`, `led_power` (+ `_glow`); `flap_swing_loop`, `power_on` |

- **Im Spiel:** Ventilator und Klimagerät stehen erst nach dem Kauf in der Garage (`Main.cs`, `SpawnClimate`): Ventilator hinten zwischen Werkbank und Regal, bläst zum Regal; Klimagerät vorn links neben dem Tor, Schlauch zur Vorderwand. Anklicken schaltet ein/aus. Läuft das Gerät (und die Sicherung ist drin), spielt `fan_spin_loop` bzw. `flap_swing_loop`; Kopfschwenken und Anlauf-Rütteln siehe 4.11.
- **Modell-Update 2** (Gehäuse, Mainboards, fertige Server): siehe 4.10.

### 4.10 Gehäuse, Mainboards und fertige Server (Modell-Update 2)
Jedes Katalog-Gehäuse und -Board hat jetzt ein eigenes Modell (Zuordnung in `Models.cs`, `PartModels`). Die Varianten entstehen aus den parametrisierten Bau-Funktionen der Vorlagen; die Vorlagen selbst bauen unverändert. Gags gemeinsam für Gehäuse und Server in `tools/blender/gags.py`, Mainboards in `tools/blender/board.py`.

**Gehäuse** (alle 0,22 × 0,50 × 0,48 wie die Blechkiste, weil Regal, Kabelstecker und Kollision im Spiel damit rechnen; Slots `slot_board`/`slot_psu` wie 3.2). Höhe mit Gag höchstens 0,512 (Regalboden 2 hängt durch, lichte Höhe dort 0,512).

| # | Datei | Vorlage | Schächte | Gag |
|---|---|---|---|---|
| 48 | `parts/kellerkasten_mini.glb` | Blechkiste (`build(outer, bay_ys, side_tape, extra)`) | `bay_0` (stehend) | beige, Spinnweben oben vorn, Staubschicht |
| 49 | `parts/blechkiste_3000.glb` | Blechkiste | `bay_0`–`2` (stehend, y 0,08/0,21/0,34) | dunkelblau, flacher Heckspoiler, Rennstreifen |
| 50 | `parts/turmbau_t6.glb` | HS4 (`build(n_bays, outer, hot_swap=False, extra)`) | `bay_0`–`5` (liegend, Abstand 0,035) | große Fronttür statt Klappen, Burgzinnen auf dem Dach |
| 51 | `parts/schnellwechsler_hs8.glb` | HS4 | `bay_0`–`7` (liegend) + `bay_door_<n>_open/close` | schiefer Klebezettel („nicht ziehen“, ohne Schrift) |

**Mainboards** (Pivot, Achsen, Montagelöcher wie 3.3/3.4). [GEÄNDERT gegenüber 3.3] Der zweite Sockel liegt **neben** dem ersten (entlang X), nicht bei +Z: dort sind die RAM-Slots. Bei zwei Sockeln rückt `slot_nic` an den Rand (x = −0,126), genau vor die unterste Slotblende. Die Gehäuse haben dafür zwei eigene Blenden-Knoten: `slot_cover_mid` (Standard-NIC, Board-x −0,06) und `slot_cover_low` (Doppelsockel); das Spiel blendet die aus, hinter der das NIC-Blech sitzt (`Main.BuildOpenServer`). RAM-Abstand 0,0095 bei 8 Slots je Bank (ab z = 0,036), Slots über alle Bänke durchnummeriert. Platz für Kühler: Board-z bis CPU-z +0,036.

| # | Datei | Sockel (`slot_cpu_*`) | RAM (`slot_ram_*`) | Gag |
|---|---|---|---|---|
| 52 | `parts/sparbrett_mu2.glb` | K1 (0,06/−0,04) | 2 | µATX 0,244 breit, roter Rabatt-Aufkleber, Knopfzelle mit Klebeband |
| 53 | `parts/werkelbrett_w8.glb` | K2 (0,06/−0,04) | 8 | Wäscheklammer hält einen RAM-Clip |
| 54 | `parts/doppelherz_dh2.glb` | 2 × K2 (0,077 und −0,045 / −0,04) | 4 + 4 | Herz auf dem Chipsatz-Kühler |
| 55 | `parts/profibrett_p16.glb` | K3 | 8 | schwarze Platine, I/O-Abdeckung trägt Krawatte |
| 56 | `parts/zwillingswerk_z2.glb` | 2 × K3 | 8 + 8 | zwei Chipsatz-Kühler mit Gesichtern, 2 SFP-Käfige (10G onboard) |

**Fertige Server** (`servers/server_<gehäuse>.glb`, Ableitung von `server_blechkiste_2000` mit Farbe und Gag, gleiche Nodes und Animationen): `server_kellerkasten_mini`, `server_blechkiste_3000` (`anchor_stack_top` 0,512), `server_turmbau_t6` (`anchor_stack_top` 0,516, über den Zinnen). Hot-Swap-Gehäuse (HS4, HS8) zeigen sich geschlossen weiter als Gehäusemodell. Das Spiel wählt über `Models.SpawnServer`; Gehäuse ohne eigenes Servermodell bekommen den Blechkiste-Server.

**Geprüft:** `slot_test.py` belegt jetzt jeden `bay_<n>`, `slot_cpu_<n>` und `slot_ram_<n>` des (getauschten) Gehäuses/Boards, z. B. `-- schnellwechsler_hs8 bastelbrett_b4=zwillingswerk_z2 rechenknecht_q4=denkmaschine …` (29 Teile). Keine Überschneidungen in: Blechkiste 2000/HS4 (Standard), Kellerkasten + Sparbrett, Blechkiste 3000 + Werkelbrett + X + DDR4 + SSD, Turmbau + Doppelherz/Zwillingswerk + Denkmaschine, HS8 + Zwillingswerk + Denkmaschine + DDR5 + NVMe + Ampère-Monster + 10G, Blechkiste 2000 + Profibrett + Denkmaschine + DDR5.

### 4.11 Kaputte Teile (Defekt-Zustände)
Jedes Teilmodell (`parts/`) hat wie die Drehscheibe die Knoten `state_ok` (leer) und `state_defekt` (Brandfleck aus zwei zackigen Scheiben, Comic-Rauchwölkchen `smoke_*` aus drei grauen Kugeln, bei Netzteilen und Mainboards ein geplatzter Elko `cap_burst_*`). Gebaut von `teile.defekt(body, scorch, smoke, caps)` in `tools/blender/teile.py`. Gehäuse: Brandfleck auf dem Deckel, Rauch aus dem hinteren Lüfter. Rauch ragt über die Maße hinaus und zählt bei `check`/`validate` nicht mit. Das Spiel schaltet beim Erzeugen nach `Part.IsBroken` um (`Models.SpawnPart` → `Models.SetBroken`); Werkbank, Nahansicht und Lagerkisten bauen neu, sobald ein Teil kaputtgeht.

Außerdem im Spiel angeschlossen: Ventilator schwenkt den Kopf (`head`, ±30°, 4 s) per Code, weil der AnimationPlayer schon `fan_spin_loop` spielt; das Klimagerät rüttelt beim Einschalten (`power_on`, dann `flap_swing_loop`); die Glühbirne der Denkmaschine (`bulb_glow`) leuchtet im offenen Gehäuse, solange der Server läuft.

### 4.12 Teile-Fotos und großer Karton
**Fotos** (`tools/blender/thumbs.py`, Ausgabe `game/assets/ui/parts/`, WebP 384 × 288, `.import` mit `importer="keep"`, zur Laufzeit gelesen wie die SVG-Icons): Je Modell aus `parts/`, `servers/`, `rack/`, den Netzgeräten in `props/` (`router_*`, `switch_*`; Foto über `NetworkDeviceModel.ModelFile`) und dem Werkzeug-/Garagen-Kram mit Modell (Ventilator, Klimagerät, Steckdosenleiste, Laptop, Kaffeemaschine, Matratze = `bed`; `Models.Photo(Equipment)`) ein Katalogfoto `<modell>.webp` (heller Studio-Hintergrund, zwei weiche Flächenlichter, Comic-Umriss als aufgeblähte Rückseiten-Hülle ohne Schatten) und drei Kleinanzeigen-Fotos `used/<modell>_<szene>.webp`:
- `keller`: Bruchsteinwand, Kupferrohr, nackte Glühbirne (warm, harte Schatten), Spinnweben an Rohr und Teil.
- `dachboden`: Dielen, Dachsparren, Karton, schmaler Lichtstreifen aus der Luke, sonst duster, Spinnweben am Sparren und am Teil.
- `teppich`: Siebziger-Karoteppich, Holzvertäfelung, Handy-Blitz von vorn, ein Kabel liegt quer.
Kamera beim Gebrauchtfoto schief und mit festem Zufall je Modell und Szene. Gezeigt in: Bitbasar (Karte und Inserat, Szene = Inserat-Nr. mod 3; Komplettserver zeigen den fertigen Server, Bausätze das Gehäuse), Blechbude und Packpferd (Katalogfoto, Bausätze als fertiger Server), Werkbank-Lager (Knopf-Icon, 64 px) und Lagerregal-Fenster (Teile und eingelagerte Server). Werkzeug-Angebote der Blechbude mit Katalogfoto, Bitbasar-„Ausrüstung von Privat“ mit Gebrauchtfoto. Helfer: `Models.Photo(part)`, `Models.Photo(parts, assembled)`, `Ui.Photo`, `Ui.PhotoRect`. Neu rendern nach Modelländerungen: `blender --background --factory-startup --python tools/blender/thumbs.py [-- modell …]` (ca. 30 s je Modell).

**Großer Karton** `props/parcel_box_large.glb` (0,36 × 0,60 × 0,56, Budget 900, ersetzt den doppelt skalierten `parcel_box` bei Komplettservern): hochkant, Grifflöcher, Zerbrechlich-Glas mit Sprung und zwei Pfeile (ohne Schrift), drei Generationen Klebeband (eins abgerissen), alter Aufkleber halb abgezogen, Staubflecken und Spinnwebe oben: stand lange im Keller.

### 4.13 Später: 19″-Rack, Rack-Server, Kalle
Für „Standorte & Ausbau“ (GDD, later) und Nebenjobs; im Spiel noch nicht verwendet.
- `props/rack_19.glb`: offenes Rack, 24 HE, 0,60 × 1,32 × 0,80. Slots `rack_u_0…23` an der vorderen Schiene (Unterkante der HE); ein Rack-Server sitzt mit Identität. Gags: eine Rolle fehlt, zwei Bücher stützen die Ecke; Kabelbündel mit Klettband; Kaffeetasse oben.
- `servers/rack_server_1he.glb`, `servers/rack_server_2he.glb` (Bau: `tools/blender/rack.py`): 0,483 breit mit Ohren, 0,60 tief; Lüftungsschlitze, 4 Einschübe je HE, `led_power`/`led_disk`/`led_error` mit `_glow`, `anchor_stack_top`, Animationen `power_on`, `led_disk_blink_loop`. Gag: Gepäckanhänger am Griff, Aufkleber-Rest auf dem Deckel.
- `player/figure_kalle.glb`: Kalle („K. Kabel“), 1,83 m mit Antenne, Gelenke aus Empties wie `player_body`, Animationen `idle_loop`, `wave` (LED-Anstecker blinkt dabei). Kappe mit Mini-Antenne, Brille, Vollbart, Haarkranz, Bauch, Netzwerkkabel über der Schulter, Cargo-Shorts, Tennissocken in Sandalen.
- Pingel bekommt bewusst keine Figur: er ist nie zu sehen, nur zu hören und zu lesen ([Grafik](features/graphics/design.md) Regel 7).

## 5. Abnahmekriterien (je Modell abhaken)

**Für jedes Modell:**
- [ ] Datei liegt unter `game/assets/models/<kategorie>/<name>.glb`, Name exakt wie in 4.0.
- [ ] Datei lädt in Godot 4.7 ohne Fehler und Warnungen im Import (Editor öffnen oder `godot --headless --path game --import`, Ausgabe prüfen).
- [ ] Genau ein Wurzel-Node, benannt wie die Datei. Wurzel ohne Animation.
- [ ] Maße (Bounding Box in Ruhelage) entsprechen B × H × T aus 4.0, je Achse ±5 %.
- [ ] Pivot korrekt nach 2.2 / 3.4. Vorderseite zeigt nach +Z, oben ist +Y (Arme: Blick −Z).
- [ ] Objekt-Skalierung überall 1, keine negativen Skalierungen.
- [ ] Dreiecke ≤ Budget aus 4.0.
- [ ] Nur Materialien aus der Palette (2.5), Namen `mat_*`, Roughness 1, Metallic 0. Höchstens 5 plus LED/Bildschirm/Flamme.
- [ ] Keine umgedrehten Normalen (Blender „Face Orientation“ überall blau, beim Raum innen blau), keine doppelten Vertices, keine Zero-Area-Flächen.
- [ ] Keine eingebauten Umrisslinien, keine Lichter, keine Kameras.
- [ ] Keine echten Marken, Logos, Produktnamen und keine Serienfiguren. Kein lesbarer Text außer fiktiven Namen aus diesem Dokument.
- [ ] Alle Zustände aus 4.0 als `state_*`-Nodes vorhanden.
- [ ] Alle Animationen aus Kapitel 4 vorhanden, Namen exakt, Dauer ±1 Frame bei 24 FPS. Loops enden auf `_loop`, erster und letzter Frame gleich. Nach Einmal-Animationen Ruhelage (außer bei „endet offen/außerhalb“).
- [ ] Erzeugt durch ein Skript unter `tools/blender/`, das die Datei reproduzierbar neu baut.

**Zusätzlich für Gehäuse, Board und Regal:**
- [ ] Alle Anschluss-Empties vorhanden und exakt benannt (3.2, 3.3, 3.5), Achsen wie in der Tabelle.
- [ ] Testaufbau: Ein Skript setzt alle Startteile auf ihre Slots (Teil-Transform = Slot-Transform). Keine Überschneidungen zwischen den Teilen, kein Teil ragt aus dem Gehäuse (Kabelstrang und NIC-Blech ausgenommen).

**Zusätzlich für Einbauteile:**
- [ ] Alle Meshes unter dem Node `body`. `install` (1,5 s) und `remove` (1,0 s) bewegen nur `body` entlang der Einsteckrichtung aus 3.1.

**Zusätzlich für Server, Monitor, PC, Leiste:**
- [ ] LED-Meshes mit eigenem Material und `*_glow`-Mesh (Standard-Skalierung 0).
- [ ] Bildschirm: Mesh `screen`, Material `mat_screen`, UV exakt 0–1, flach.

## 6. Hinweise für den Modell-Agenten
- **Reihenfolge:** zuerst alle M1-Modelle (Nr. 1–13), darin zuerst Teile und Gehäuse (1–7), weil die Werkbank-Ansicht sie braucht. Dann M2 (14–25), dann „später“ (26–27).
- **Werkzeug:** Blender headless per Python, z. B. `blender --background --factory-startup --python tools/blender/models/<name>.py`. Ist Blender nicht installiert, **nicht selbst installieren**, sondern den Nutzer fragen.
- **Skripte reproduzierbar ablegen:**
  - `tools/blender/common.py`: Palette (2.5) als Materialien, Hilfsfunktionen (Box mit Fase, Zylinder, Empty mit Achsen, Export mit festen Einstellungen, Dreieck-Zählung).
  - `tools/blender/models/<name>.py`: ein Skript pro Modell, baut die Szene von null und exportiert nach `game/assets/models/...`.
  - `tools/blender/validate.py`: prüft Maße, Budget, Namen der Empties, Material-Namen und Animationsnamen aller `.glb` gegen diese Liste.
  - `tools/blender/build_all.py`: baut alles neu.
  - Keine Zufallswerte ohne festen Seed.
- **Parallel arbeiten:** Erst `common.py` fertig machen, dann können Modelle parallel entstehen. Gehäuse (1) und Board (2) vor den Slot-Tests der Teile 3–6 bauen.
- **Vorschaubilder (optional, nicht ins Repo):** je Modell ein PNG `docs/model-previews/<name>.png` (steht in `.gitignore`), 3/4-Ansicht von vorn rechts oben, neutraler grauer Hintergrund, Workbench- oder EEVEE-Render. Für Gehäuse zusätzlich ein Bild mit allen eingesetzten Teilen.
- **Nicht tun:** keine Änderungen an `sim/`, `game/scripts/` oder den Docs außer dieser Liste bei Abweichungen. Keine Commits und kein Push ohne Rückfrage beim Nutzer (Commits als `Ludo <dev.ludoo@gmail.com>`, ohne KI-Attribution).
- **Abweichungen:** Muss ein Maß, eine Slot-Position oder ein Name abweichen, hier im Dokument anpassen und als `[GEÄNDERT]` markieren. Slot-Namen und Achsen nie ohne Rückfrage ändern.
- **Godot-Seite** (nicht Aufgabe des Modell-Agenten): Umriss-Shader, Toon-Shading, Kollision, Einbinden der Modelle in `Main.cs`.
