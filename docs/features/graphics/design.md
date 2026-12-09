# Grafik & Umgebung

**Status:** designed · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · Modelle: [MODELLE.md](../../MODELLE.md)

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
| Umgebung gesamt | 60 000 [ASSUMPTION] | Dreiecke | |
| Begehbarer Bereich draußen | Einfahrt bis Bürgersteig, ca. 6 × 5 [ASSUMPTION] | m | |
| Ziel-Bildrate | 60 | fps | |

## Edge cases
- Spieler trägt einen Server: Der Schattenkörper trägt ihn mit (Server wirft ebenfalls Schatten).
- Sitzen am Admin-PC: Schattenkörper sitzt auf dem Stuhl.
- Sonnenlicht-Gag ([Eastereggs](../easter-eggs/design.md)): Schatten hebt die Hand vor die Augen.
- Sehr schwacher Rechner: Einstellung „Grafik niedrig“ schaltet MSAA aus, Schatten-Atlas 2048, Umgebung nur Silhouetten.

## Open questions
- Soll man später die Straße betreten können (Nebenjobs „Flyer verteilen“ draußen statt als Minispiel)? Erst nach M3.

## History
- 2026-12-09: designed (D-022).
- 2026-12-09: umgesetzt (Phase 18). Schattenfigur als Gelenk-Hierarchie ohne Armature; Sonne von Osten über Süden nach Westen, Tag 5:30–20:30 mit Übergang; Laternen und Fenster ab Dämmerung. Grafik-Einstellungen im Pausemenü, gespeichert in `user://settings.cfg`. Zum Vorgarten hin kann man bis zum Bürgersteig gehen.
