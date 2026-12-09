# RackRise

3D-Datacenter-Simulator: Starte mit billiger Gebraucht-Hardware in der eigenen Garage, schraub deine Server selbst zusammen, richte sie über eine (vereinfachte) Linux-Konsole ein und bau dir Schritt für Schritt dein eigenes Rechenzentrum auf.

**Status:** Konzeptphase

- Konzept: [docs/GDD.md](docs/GDD.md)
- Aufgaben für den Start: [docs/AUFGABEN.md](docs/AUFGABEN.md)
- Anforderungen an die 3D-Modelle: [docs/MODELLE.md](docs/MODELLE.md)
- Icons und Menüs: [docs/UI-ICONS.md](docs/UI-ICONS.md)

Technik: Godot 4 + C# (siehe D-001 im GDD).

## Spielbare Versionen

Ein Tag `v*` (z. B. `git tag v0.2.0 && git push origin v0.2.0`) baut über [.github/workflows/release.yml](.github/workflows/release.yml) Windows-, Linux- und macOS-Versionen und hängt sie an ein [Release](https://github.com/KalypzoSolutions/rackrise/releases). Entpacken und starten, keine Installation nötig. macOS: beim ersten Start Rechtsklick → Öffnen (nicht notarisiert).

## Lizenz

MIT, siehe [LICENSE](LICENSE).
