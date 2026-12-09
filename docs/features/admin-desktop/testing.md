# Admin-PC-Desktop: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [ ] Hinsetzen, Desktop im Vollbild, Esc halten zum Aufstehen. *(not proven: Godot-Client; mit `--open=admin --app=…` gestartet und per Screenshot geprüft)*
- [ ] Fenster herauslösen auf einen zweiten Bildschirm. *(not proven: braucht echte Mehrschirm-Umgebung)*
- [ ] Hochfahren/Anmelden nach Sicherung. *(not proven: nur Client)*

## History
- 2026-12-09: criteria written.
