# Admin-PC-Desktop: implementation

**Updated:** 2026-12-09 · [Design](design.md) · [Testing](testing.md)

## Approach
Der Desktop (`GaragixDesktop`) lebt dauerhaft in einem `SubViewport`. Im Stehen ist er die Textur des Monitor-Meshes `screen`; beim Hinsetzen fährt die Kamera in 0,6 s vor den Bildschirm, dann wird der `SubViewportContainer` im Vollbild eingeblendet und bekommt die Eingaben. Fenster (`DesktopWindow`) lassen sich verschieben, in der Größe ändern, minimieren, maximieren, an den Rand andocken und herauslösen: dann wandert der Inhalt in ein echtes `Window` (`GuiEmbedSubwindows = false`). Lage und Zustand stehen in `user://desktop.json`. Strom weg (Sicherung) schaltet den PC aus; danach Hochfahren und Anmelden.

## Code map
| File / module | Role in this feature |
|---|---|
| `game/scripts/Desktop/GaragixDesktop.cs` | Taskleiste, Startmenü, Kalender, Benachrichtigungen, Alt+Tab, Super, Esc halten, Hochfahren/Anmelden/Herunterfahren, `desktop.json`, Hintergründe |
| `game/scripts/Desktop/DesktopWindow.cs` | Fenster mit Titelleiste, Größe, Andocken, Herauslösen/Zurückholen |
| `game/scripts/Desktop/Apps.cs` | Konsole (bis 4, eigene Shell je Fenster), Briefkasten, Wachhund, Quassel, Serverliste, Einstellungen |
| `game/scripts/Main.cs` | SubViewport, Monitor-Textur, Kamerafahrt, eigener Mauszeiger, Aufstehen |
| `sim/Game.Power.cs` | `AdminPcOn`, `PowerOnAdminPc`, `ShutDownAdminPc` (150 W) |

## Data and config
- Konstanten im Client: `MaxConsoles` 4, Hochfahren 5 s, Esc halten 0,5 s, Mindestgröße 320 × 200
- **Persistence:** Spielstand Version 5 (`sim/Save/SaveData.cs`); ältere Stände laden mit Standardwerten.

## Deviations from design
- Rechtsklick-Kontextmenü gibt es an den Desktop-Symbolen, noch nicht in Fenstern.
- Herauslösen ist unter Windows gedacht; unter Linux/Wayland ist es noch nicht getestet (keine Testumgebung mit mehreren Bildschirmen).

## History
- 2026-12-09: gebaut.
