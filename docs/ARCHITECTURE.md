# RackRise — Architecture

**Updated:** 2026-12-08 · [GDD](GDD.md)

## Aufteilung
| Ordner | Inhalt | Darf |
|---|---|---|
| `sim/` (`RackRise.Sim`) | Komplette Spiellogik: Teile, Server, Kunden, Geld, Zeit, Konsole, Spielstand | kein Godot |
| `sim.Tests/` | xUnit-Tests für `sim/` (`dotnet test sim.Tests`) | |
| `game/` (`RackRise.Client`) | Godot 4.7: Szene per Code, Eingabe, Fenster, HUD; ruft nur `sim/` auf | keine Spielregeln |
| `game/assets/models/` | 3D-Modelle (`.glb`) nach [MODELLE.md](MODELLE.md), erzeugt per Blender-Skript aus `tools/blender/`; geladen über `game/scripts/Models.cs` (Toon-Licht, Umriss-Shader `game/assets/shaders/outline.gdshader`, Anker und Slots) | keine Spiellogik; fehlt ein Modell, zeigt das Spiel den Greybox-Kasten |

Alle Zahlen stehen in `sim/Tuning.cs` und verweisen auf ihre Feature-Notiz (D-001).

## Spielschleife
`Main._Process` ruft jedes Frame `Game.Update(delta)`. `Update` läuft in Schritten bis zur nächsten Tagesgrenze, damit Sekunden immer in der richtigen Woche zählen; pro Schritt: Neustarts und Jobs weiterzählen, Strom sammeln, Verfügbarkeit messen, Fristen prüfen. Am Wochenende feuert `GameClock.WeekEnded` → `Game.BillWeek` → `WeeklyStatement`. Pause (`Clock.IsPaused`) hält alles an.

Zeitaufwendige Aktionen (OS, Pakete) sind `ServerJob`s mit Art und Argument statt Callback, damit sie im Spielstand landen können.

## Spielstand
- Format: JSON, `sim/Save/SaveData.cs`, Version `SaveData.CurrentVersion` = 4 (v2: Zufallszustand, Mails, Laufzeiten; v3: Markt-Inserate und Lieferungen; v4: Zustand als Kommazahl, Flag `Broken` an Teilen, ungespiegelte RAID-Platten, Druckluftspray, Alarme). Version 1 wird beim Laden umgewandelt: neue Felder sind optional und bekommen Standardwerte. Teile polymorph über das Feld `type`, Enums als Text.
- `Game.ToSaveJson()` / `Game.FromSaveJson()`; kaputte, leere oder fremde Versionen → `InvalidDataException`.
- Gespeichert wird alles, was den Verlauf beeinflusst: Zeit (Tag + Sekunden im Tag), Kasse, Ruf, Strom der laufenden Woche, Inventar, Server mit Teilen, Zustand, Diensten, Neustart und Job, Aufträge mit SLA-Messung, Anfragen, Konsolen-Sitzung, Ordner und die letzten 300 Log-Zeilen, letzte Abrechnung.
- Datei: `user://savegame.json` (Windows: `%APPDATA%\Godot\app_userdata\RackRise\`). Schreiben atomar über `.tmp`. Kaputter Stand wird als `savegame.kaputt.json` gesichert, dann startet ein neues Spiel.
- Autosave alle 30 s, beim Schließen und über das Esc-Menü (`game/scripts/SaveSystem.cs`, `Main.cs`).
- Ändert sich das Format: Version erhöhen und alte Stände umwandeln oder sauber ablehnen.

## Kommandozeile (für Screenshots und Tests)
`Godot --path game -- --screenshot=<pfad.png> [--demo] [--demo-bau] [--demo-wachhund] [--open=werkbank|admin|postfach|server|markt|wachhund|pause] [--look=werkbank|regal|admin]`. Mit `--screenshot` wird kein Spielstand gelesen oder geschrieben.
