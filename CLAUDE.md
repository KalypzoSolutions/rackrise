# RackRise – Hinweise für die KI

3D-Datacenter-Simulator. Konzept: `docs/GDD.md`, Feature-Regeln und Zahlen: `docs/features/<slug>/design.md`, Aufgaben: `docs/AUFGABEN.md`.

## Technik
- **Godot 4.7 (.NET-Version) + C#.** Nur Godot-4-APIs verwenden, keine Godot-3-Namen (`Spatial`, `KinematicBody`, `yield` usw. gibt es nicht mehr).
- **.NET SDK 10 (LTS).** `sim/` und `sim.Tests/` verwenden dasselbe `TargetFramework` wie das Godot-Projekt in `game/`.

## Ordner
- `sim/`: Spiellogik als reines C# (Teile, Server, Kunden, Geld, Zeit, Konsolen-Interpreter). **Keine Godot-Abhängigkeit.**
- `sim.Tests/`: xUnit-Tests für `sim/`.
- `game/`: Godot-Projekt. Nur Darstellung, Eingabe und UI; ruft `sim/` auf.
- `docs/`: Konzept. Zahlen stehen nur in den Feature-Notizen, Code-Konstanten verweisen darauf.

## Regeln
- Neue Logik gehört nach `sim/` und bekommt Tests. Vor jedem Abschluss: `dotnet test` muss grün sein.
- Szenen bevorzugt per Code aufbauen; `.tscn` klein halten.
- Ändert sich eine Regel oder Zahl aus `docs/features/`, die Feature-Notiz mit anpassen.
- Spieltexte auf Deutsch, Konsolen-Befehle und -Ausgaben auf Englisch.
- Nur fiktive Marken und Produktnamen (D-003).
- Grafik: Comic-/Toon-Look mit Umrisslinien und kräftigen Farben (D-008). Keine Figuren oder Designs aus echten Serien übernehmen.
- Humor ist Pillar 5: Texte dürfen witzig sein (Ideen im GDD unter „Direction“).
- Commits als `Ludo <dev.ludoo@gmail.com>` oder `CrayonGamerHD-Philipp <69846467+CrayonGamerHD-Philipp@users.noreply.github.com>` (beide arbeiten am Projekt; im Zweifel die lokale git-Konfiguration), ohne KI-Attribution. Commit und Push nur nach Rückfrage.
