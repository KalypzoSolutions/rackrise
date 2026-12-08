# Admin-PC-Desktop

**Status:** designed · **Updated:** 2026-12-08 · [GDD](../../GDD.md)

Am Admin-PC öffnet sich „Garagix Desktop“: ein eigener, hübscher Desktop im Stil von Windows bzw. Linux mit Taskleiste, Startmenü und echten Fenstern. Wer im echten Leben mehrere Monitore hat, zieht Konsole, Wachhund oder Postfach auf jeden physischen Bildschirm (D-010). Ersetzt den jetzigen Vollbild-Dialog mit Tabs.

## Rules
1. **Apps** (Symbol auf dem Desktop und im Startmenü):
   - Konsole (mehrere Fenster möglich)
   - Briefkasten (Postfach mit Anfragen, Beschwerden, Werbung)
   - Wachhund ([Monitoring](../monitoring/design.md))
   - Bitbasar ([Gebrauchtmarkt](../used-market/design.md))
   - Bank (Kontostand, Wochenabrechnungen)
   - Quassel (Messenger mit [Kalle](../buddy/design.md))
   - Jobbörse ([Nebenjobs](../side-jobs/design.md))
   - Serverliste (Klick-Wege für alle Konsolen-Aktionen, D-002)
2. **Fenster:** Titelleiste mit Name und Symbol, verschieben, Größe ändern, minimieren, maximieren, schließen. Taskleiste zeigt offene Fenster und Uhrzeit/Tag des Spiels. Nur Comic-Look (D-008), eigene Symbole, keine echten Betriebssystem-Designs.
3. **Mehrfachmonitor:** Jedes Fenster hat oben rechts einen Knopf „Herauslösen“. Dann wird es ein echtes Betriebssystem-Fenster (Godot `Window` mit `GuiEmbedSubwindows = false`), das sich auf jeden Bildschirm ziehen lässt (`DisplayServer.GetScreenCount()`, beliebig viele). „Zurückholen“ setzt es wieder in den Desktop.
4. Herausgelöste Fenster bleiben offen und aktuell, wenn der Spieler vom Admin-PC aufsteht und durch die Garage läuft. Tastatureingaben gehen an das Fenster mit Fokus.
5. Lage, Größe, Bildschirm und Zustand jedes Fensters werden in `user://desktop.json` gespeichert (nicht im Spielstand, weil es zum Rechner gehört). Fehlt ein gespeicherter Bildschirm, kommt das Fenster auf den Hauptbildschirm.
6. Hintergrundbild wählbar (3 Comic-Motive, eins davon ein Server mit Sonnenbrille).

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Mindestgröße Fenster | 320 × 200 | px | |
| Max. offene Konsolen | 4 [ASSUMPTION] | Fenster | |

## Edge cases
- Spieler zieht ein herausgelöstes Fenster und lädt einen anderen Spielstand: Fenster bleiben, Inhalt wechselt.
- Bildschirm wird im Spiel abgesteckt: Godot meldet weniger Bildschirme, Fenster wandert auf den Hauptbildschirm.

## Open questions
- Funktioniert das Herauslösen unter Linux mit Wayland zuverlässig? Früh testen (Phase 9).

## History
- 2026-12-08: idea (D-010), dann designed.
