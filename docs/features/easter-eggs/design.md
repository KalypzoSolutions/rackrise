# Eastereggs & Witze

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Versteckte Befehle, Witze in Mails und Logs und kleine Szenen, die ITler wiedererkennen. Pillar 5. Keine Witze auf Kosten echter Firmen oder Personen (D-003).

## Rules
1. **Konsole** (alle Ausgaben Englisch):
   - `sudo make me a sandwich` → „Okay.“ (ohne sudo: „What? Make it yourself.“)
   - `rm -rf /` → dramatischer Countdown, dann „Nice try. This is a garage, not a crime scene.“ Nichts wird gelöscht.
   - `coffee` → „418 I'm a teapot“
   - `vim` → öffnet nichts, aber: „You are now trapped. Type :q! to escape.“ (und `:q!` funktioniert)
   - `fortune` → zufälliger IT-Spruch aus einer eigenen Liste
   - `ping sonne` → „Destination unreachable. Go outside.“
   - `uptime` → echte Uptime plus Kommentar ab 7 Tagen
2. **Logs:** `journalctl` streut selten „It was DNS.“ und „It's not DNS. There's no way it's DNS.“ ein.
3. **Gummiente** auf dem Schreibtisch: Klick → zufälliger Debug-Tipp.
4. **Sonnenblind:** Wer zwei Spieltage oder mehr die Garage nicht verlassen hat (Tor nicht geöffnet), hält beim nächsten Öffnen des Tors die Hand vor die Augen; Bild überstrahlt, Spielfigur sagt „Was ist das für ein heller Ball?“
5. **Uptime-Altar:** Läuft ein Server 7 Spieltage ohne Neustart, erscheint eine kleine Kerze daneben. Neustarten löscht sie. Traurig.
6. **Kundenmails** mit Witzen (Pool je Produkt, siehe [Kunden](../customers/design.md) Regel 13).

## Edge cases
- Eastereggs dürfen nie Fortschritt blockieren oder Daten löschen.

## History
- 2026-12-08: idea (D-007), dann designed.
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
