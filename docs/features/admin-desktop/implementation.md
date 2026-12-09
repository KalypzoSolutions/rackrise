# Admin-PC-Desktop: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Der Desktop (`GaragixDesktop`) lebt im Stehen in einem `SubViewport` (1920 × 1080) und ist die Textur des Monitor-Meshes `screen`. Beim Hinsetzen fährt die Kamera in 0,6 s vor den Bildschirm, dann wird der Desktop in eine eigene `CanvasLayer` im Spielfenster umgehängt (`Main.FitDesktopHost`): Er zeichnet dort in voller Fensterauflösung, 1 Desktop-Einheit = Fensterhöhe/1080 × UI-Skalierung Pixel. Beim Aufstehen kommt er zurück in den SubViewport. Menüs (Kontext-, Fenster-, Taskleistenmenü, Lautstärke, Kalender) zeichnet der Desktop selbst, damit sie mitskalieren. Fenster (`DesktopWindow`) lassen sich verschieben, in der Größe ändern, minimieren, maximieren, an den Rand andocken und herauslösen: dann wandert der Inhalt in ein echtes `Window` (`GuiEmbedSubwindows = false`). Lage und Zustand stehen in `user://desktop.json`, bei maximierten und angedockten Fenstern auch die Größe davor (`RestoreRect`), damit „Wiederherstellen“ nach einem Neustart wirkt. Die Taskleiste zeigt beim Darüberfahren je Fenster ein Vorschaubild: `DesktopWindow.TakeSnapshot` schneidet das Fenster aus dem zuletzt gezeichneten Bild des Viewports (SubViewport oder Spielfenster); ist es verdeckt oder minimiert, bleibt das letzte Bild (beim Minimieren wird eins genommen). Strom weg (Sicherung) schaltet den PC aus; danach Hochfahren und Anmelden.

## Code map
| File / module | Role in this feature |
|---|---|
| `game/scripts/Desktop/GaragixDesktop.cs` | Taskleiste, Startmenü, Kalender, Benachrichtigungen, Alt+Tab, Super, Esc halten, Hochfahren/Anmelden/Herunterfahren, `desktop.json`, Hintergründe |
| `game/scripts/Desktop/DesktopWindow.cs` | Fenster mit Titelleiste, Größe, Andocken, Herauslösen/Zurückholen |
| `game/scripts/Desktop/Apps.cs` | Konsole (bis 4, eigene Shell je Fenster), Briefkasten, Wachhund, Quassel, Serverliste (Doppelklick = ssh), Einstellungen (Anzeige, Personalisierung, Ton, Garage, Info) |
| `game/scripts/Desktop/MoreApps.cs` | Übersicht, Dateien, Editor, Rechner, Task-Manager |
| `sim/Game.Documents.cs` | eigene Dokumente, `AdminFiles()` für Konsole und Dateien |
| `sim/Desktop/Calculator.cs` | Rechner-Logik (Tests in `sim.Tests/DesktopTests.cs`) |
| `game/scripts/Main.cs` | SubViewport, Monitor-Textur, Kamerafahrt, eigener Mauszeiger, Aufstehen |
| `sim/Game.Power.cs` | `AdminPcOn`, `PowerOnAdminPc`, `ShutDownAdminPc` (150 W) |

## Data and config
- Konstanten im Client: `MaxConsoles` 4, Hochfahren 5 s, Esc halten 0,5 s, Mindestgröße 320 × 200
- **Persistence:** Spielstand Version 9 (`sim/Save/SaveData.cs`, Feld `Documents`); ältere Stände laden ohne Dokumente. UI-Skalierung, Hintergrund und Fenster in `user://desktop.json`.
- Konstanten im Client: `MaxEditors` 4, `TaskbarHeight` 52, `UiScales` 100/125/150

## Deviations from design
- Aufklappmenüs von Auswahlfeldern (OptionButton) und das Rechtsklick-Menü in „Dateien“ sind Godot-Popups und skalieren mit dem Spiel-UI statt mit der Desktop-Skalierung.
- Herauslösen ist unter Windows gedacht; unter Linux/Wayland ist es noch nicht getestet (keine Testumgebung mit mehreren Bildschirmen).

## History
- 2026-12-09: gebaut.
- 2026-12-09: Phase 17 (D-021, D-028): volle Auflösung, Windows-artige Taskleiste, Startmenü, Raster, Menüs, Andocken; neue Apps.
- 2026-12-09: Taskleisten-Vorschaubilder der Fenster; Größe vor Maximieren/Andocken in `desktop.json`, „Wiederherstellen“ nach Neustart geht wieder.
