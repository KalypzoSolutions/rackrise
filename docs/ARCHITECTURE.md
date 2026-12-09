# RackRise — Architecture

**Updated:** 2026-12-09 · [GDD](GDD.md)

## Aufteilung
| Ordner | Inhalt | Darf |
|---|---|---|
| `sim/` (`RackRise.Sim`) | Komplette Spiellogik: Teile, Server, Kunden, Geld, Zeit, Konsole, Spielstand | kein Godot |
| `sim.Tests/` | xUnit-Tests für `sim/` (`dotnet test sim.Tests`) | |
| `game/` (`RackRise.Client`) | Godot 4.7: Szene per Code, Eingabe, Fenster, HUD; ruft nur `sim/` auf | keine Spielregeln |
| `game/assets/models/` | 3D-Modelle (`.glb`) nach [MODELLE.md](MODELLE.md), erzeugt per Blender-Skript aus `tools/blender/`; geladen über `game/scripts/Models.cs` (Toon-Licht, Umriss-Shader `game/assets/shaders/outline.gdshader`, Anker und Slots) | keine Spiellogik; fehlt ein Modell, zeigt das Spiel den Greybox-Kasten |

Alle Zahlen stehen in `sim/Tuning.cs` und verweisen auf ihre Feature-Notiz (D-001).

## Spielschleife
`Main._Process` ruft jedes Frame `Game.Tick(delta)`. `Tick` ist der Einstieg für den Client: Welt (`Update`), Energie und Kaffee des Spielers, Schlaf im Zeitraffer (dann viele `Update`-Schritte pro Frame) und Kalles Nachrichten-Warteschlange. Tests der Welt rufen `Update` direkt; dort zählt die Spieler-Energie nicht. `Update` läuft in Schritten bis zur nächsten Tagesgrenze, damit Sekunden immer in der richtigen Woche zählen; pro Schritt: Neustarts und Jobs weiterzählen, Strom sammeln, Verfügbarkeit messen, Fristen prüfen. Am Wochenende feuert `GameClock.WeekEnded` → `Game.BillWeek` → `WeeklyStatement`. Pause (`Clock.IsPaused`) hält alles an.

Zeitaufwendige Aktionen (OS, Pakete) sind `ServerJob`s mit Art und Argument statt Callback, damit sie im Spielstand landen können.

## Spielstand
- Format: JSON, `sim/Save/SaveData.cs`, Version `SaveData.CurrentVersion` = 6 (v2: Zufallszustand, Mails, Laufzeiten; v3: Markt-Inserate und Lieferungen; v4: Zustand als Kommazahl, Flag `Broken` an Teilen, ungespiegelte RAID-Platten, Druckluftspray, Alarme). Version 1 wird beim Laden umgewandelt: neue Felder sind optional und bekommen Standardwerte. Teile polymorph über das Feld `type`, Enums als Text.
- Version 5: Strom & Wärme (`PowerData`, Verlauf), Spieler (Energie, Kaffee, Schlaf, Bett), Kalle (Chat, gesendete Tipps), Browser-Daten (Käufe, Merkliste, Lesezeichen, Firmenname), Garage (Werkzeug, Steckdosenleisten, Switches, übrige Schrauben), Nebenjobs, Kontoauszug, Zusammenbau-Zustand, Ort, Regalplatz und Kabel je Server, Cluster-Server je Auftrag. Fehlt ein Feld (ältere Stände), gelten die alten Regeln: Teile fertig verschraubt, Server im Regal und angeschlossen.
- Version 8: Marktplatz (D-025): `Market` mit allen Inseraten (auch verdeckte Werte wie echter Zustand und Bieter-Limit), Paketen, Warenkörben je Shop, gespeicherten Suchen und Biet-Sperre. Ältere Stände bekommen einen frisch gefüllten Markt; offene Lieferungen werden Standard-Pakete für 08:00. „Meine Käufe“ alter Stände entfällt.
- Version 7: Kabel (D-019): je Server `PowerPort`/`NetworkPort` (`PortRef`: Geräte-Id, Platz; Id 0 = Wandsteckdosen) und Verlauf als Stützpunkte, je Gerät `Uplink` und `UplinkRoute`. Ältere Stände werden automatisch verkabelt (Leisten an die Wand, Switches an den Router, Server auf freie Plätze).
- Version 6: freier Aufstellort je Server (`Placement`: X, Y, Z, Drehung; D-018) und Geräte (Steckdosenleisten, Router, Switches) mit Ort in `GarageData.Devices`; fehlt die Liste, wird sie aus den alten Zählern erzeugt. Fehlt er bei einem Server auf dem Boden, stellt der Client ihn auf einen Standardplatz vor dem Regal.
- `Game.StateHash()`: Prüfsumme über den Spielstand mit gerundeten Kommazahlen (Mehrspieler-Abgleich, D-032). Ein geladener Stand läuft exakt wie das Original weiter (`DeterminismTests`); alles, was den Verlauf beeinflusst, muss deshalb im Spielstand stehen.
- `Game.ToSaveJson()` / `Game.FromSaveJson()`; kaputte, leere oder fremde Versionen → `InvalidDataException`.
- Gespeichert wird alles, was den Verlauf beeinflusst: Zeit (Tag + Sekunden im Tag), Kasse, Ruf, Strom der laufenden Woche, Inventar, Server mit Teilen, Zustand, Diensten, Neustart und Job, Aufträge mit SLA-Messung, Anfragen, Konsolen-Sitzung, Ordner und die letzten 300 Log-Zeilen, letzte Abrechnung.
- Fensterlage des Desktops steht getrennt in `user://desktop.json` (gehört zum Rechner, nicht zum Spielstand).
- Datei: `user://savegame.json` (Windows: `%APPDATA%\Godot\app_userdata\RackRise\`). Schreiben atomar über `.tmp`. Kaputter Stand wird als `savegame.kaputt.json` gesichert, dann startet ein neues Spiel.
- Autosave alle 30 s, beim Schließen und über das Esc-Menü (`game/scripts/SaveSystem.cs`, `Main.cs`).
- Ändert sich das Format: Version erhöhen und alte Stände umwandeln oder sauber ablehnen.

## Client (game/scripts)
| Datei | Inhalt |
|---|---|
| `Main.cs` | Garage per Code, Interaktionen (E), Tragen (G), Laptop (L), Regal, Werkbank-Modell, Tor, Licht, Töne, Admin-PC als `SubViewport` (Monitor-Textur, Vollbild beim Hinsetzen) |
| `Player.cs` | Ego-Steuerung, Ego-Arme, Kamerafahrten |
| `Hud.cs`, `Ui.cs`, `PauseMenu.cs` | schlankes HUD, gemeinsames Comic-Theme (D-017), Pause |
| `WorkbenchView.cs` | Werkbank-Nahansicht (D-004, Zusammenbau Regeln 9–11) |
| `GaragePanels.cs` | Regal von hinten, Sicherungskasten, Kaffeemaschine, Schlafplatz und Zeitraffer, Laptop |
| `Desktop/*.cs` | Garagix Desktop, Fenster, Apps (auch Dateien, Editor, Rechner, Task-Manager), Browser „Surfbrett“ mit allen Seiten |
| `Sfx.cs` | per Code erzeugte Töne (Klack, Piepen, Lüfter, Netzteil-Fiepen) |

## Kommandozeile (für Screenshots und Tests)
`Godot --path game -- --screenshot=<pfad.png> [--frames=N] [--demo] [--demo-bau] [--demo-wachhund] [--demo-hitze] [--demo-schlaf] [--open=werkbank|admin|regal|sicherung|kaffee|schlafplatz|laptop|pause] [--app=konsole|surfbrett|briefkasten|wachhund|quassel|serverliste|einstellungen] [--url=bitbasar.gx] [--look=werkbank|regal|tor|schlafplatz|nah|admin] [--licht=aus]`. Mit `--screenshot` wird kein Spielstand gelesen oder geschrieben; mit `--headless` gibt es kein Bild, das Spiel läuft nur `--frames` Bilder lang (Laufzeit-Test). Screenshots ohne Grafikkarte: `xvfb-run Godot --rendering-driver opengl3 …`.
