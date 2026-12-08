# RackRise – Aufgabenliste für den Start

**Stand:** 2026-12-08 · Konzept: [GDD](GDD.md)

Ziel der ersten Etappe ist **M1 „Greybox Garage“**: aus Teilen einen Server bauen, ihn per Konsole einrichten und in der nächsten Spielwoche Geld von einem Kunden sehen. Grafik bleibt grau (Würfel statt Modelle). Erst muss der Loop Spaß machen, dann wird es hübsch.

## Phase 0: Entscheidungen klären (vor dem ersten Code)
- [x] Engine festlegen: Godot 4 + C# (D-001)
- [x] Kamera: Ego-Perspektive, Werkbank-Nahansicht (D-004)
- [x] Konsolen-Zugang: Admin-PC, später Laptop (D-005)
- [x] Name: „RackRise“ bleibt (D-006)
- [ ] Startzahlen in den Feature-Notizen beim ersten Durchspielen prüfen (laufend, keine Blockade)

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
- [ ] Werkbank-Nahansicht in 3D mit Ziehen auf Steckplätze (D-004), sobald es Modelle gibt (Auftrag: [MODELLE.md](MODELLE.md))
- [x] Server einschalten; fertige Server stehen im Regal, LED zeigt den Zustand (rot aus, gelb kein System/Neustart, grün läuft)
- [x] Admin-PC: Konsolen-Fenster mit Eingabe, Verlauf, Tab-Vervollständigung; Server-Liste mit Klick-Weg
- [x] Postfach mit der einen Kundenanfrage, annehmen, bereitstellen
- [x] HUD: Geld, Datum, Uhrzeit, Ruf, Wochenabrechnung als Einblendung
- [x] Speichern und Laden: Autosave alle 30 s und beim Beenden, Laden beim Start, Esc-Menü mit Speichern, Neues Spiel, Beenden

## Phase 4: M1 abschließen
- [ ] Selbst einmal komplett durchspielen: Teile → Server → Konsole → Geld
- [ ] 1–2 Freunde testen lassen (ohne Erklärung) und Notizen machen
- [ ] Erkenntnisse ins GDD einarbeiten, dann M2 planen (Markt, Strom & Wärme, Verschleiß, Monitoring)

## Später (M2+, noch nicht planen)
Admin-PC-Desktop mit Mehrfachmonitoren (D-010) · Gebrauchtmarkt · Strom & Wärme · Verschleiß & Wartung · Monitoring · Tutorial-Kumpel · Kaffee & Energie · Nebenjobs · Eastereggs & Witze · Spezialisierung · Standorte · Netzwerk & Racks · Automatisierung · Personal · Ereignisse
