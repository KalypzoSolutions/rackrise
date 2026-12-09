# Verschleiß & Wartung

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Teile altern, solange der Server läuft. Platten zuerst, dann Netzteile, CPU und RAM kaum. Wer aufpasst (SMART, Monitoring, RAID 1), tauscht rechtzeitig; wer nicht aufpasst, bekommt nachts eine Mail von Lena. Erfüllt das M2-Ziel „mindestens ein Plattenausfall“.

## Rules
1. Jedes Teil hat einen Zustand 0–100 % (wie schon im Code). Läuft der Server, sinkt der Zustand pro Spieltag um die Rate des Teils (Numbers); ausgeschaltet altert nichts.
2. Hitze beschleunigt: Über 35 °C Raumtemperatur doppelte Rate ([Strom & Wärme](../power-heat/design.md)).
3. **Ausfall:** Einmal pro Spieltag würfelt jedes Teil. Zustand ≤ 25 %: 10 % Ausfallchance, ≤ 10 %: 40 %, 0 %: sicher kaputt. Ein kaputtes Teil hat Zustand 0 und das Flag „defekt“.
4. Folgen nach Teil:
   - **Platte, Einzelbetrieb:** Server stürzt ab, Daten weg; nach Tausch muss das OS neu installiert werden.
   - **Platte im RAID 1:** Server läuft „degraded“ weiter (`lsblk`/`df` zeigen es). Neue Platte einbauen, dann Rebuild (60 s) per `mdadm --add` bzw. Klick. Fällt die zweite Platte vorher aus: wie Einzelbetrieb.
   - **Netzteil:** Server geht sofort aus.
   - **RAM:** zufällige Neustarts (einmal pro Spielstunde 20 % Chance) bis zum Tausch.
   - **CPU / Board / NIC:** Server startet nicht mehr.
5. **Warnzeichen:** `smartctl` zeigt schon jetzt Werte ≤ 60 % als „PRE-FAIL“; Lüfter werden unter 30 % Zustand hörbar lauter (Ton), Netzteile fiepen.
6. **Wartung:** Server ausschalten, Teil tauschen (vorhandene Ein-/Ausbau-Regeln). Platten, RAM und Entstauben gehen direkt am Aufstellort in der Nahansicht, Board und Netzteil nur an der Werkbank ([Zusammenbau](../server-assembly/design.md) Regel 14, D-023). „Entstauben“ mit Druckluftspray (5 €, Bitbasar) hebt den Zustand aller Lüfter- und Netzteile eines Servers um 20 Punkte, höchstens bis 90 %.
7. Kaputte Teile lassen sich nicht verkaufen, aber für 2 € beim Wertstoffhof entsorgen (Klick auf die Tonne). Oder man stapelt sie ehrfürchtig im Regal (Achievement „Friedhof der Kuscheltiere“, später).

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Rate Platte (HDD) | 0,8 [ASSUMPTION] | % pro Spieltag | Erster Ausfall nach ca. 1–2 Spielwochen bei 70 %-Startplatte? |
| Rate Platte (SSD) | 0,4 [ASSUMPTION] | % pro Spieltag | |
| Rate Netzteil | 0,2 [ASSUMPTION] | % pro Spieltag | |
| Rate CPU, RAM, Board, NIC | 0,05 [ASSUMPTION] | % pro Spieltag | |
| Hitze-Faktor über 35 °C | 2 | × | |
| Ausfallchance ≤ 25 % / ≤ 10 % / 0 % | 10 / 40 / 100 [ASSUMPTION] | % pro Spieltag | |
| RAID-Rebuild | 60 | Sekunden Echtzeit | |
| RAM-defekt Neustart-Chance | 20 [ASSUMPTION] | % pro Spielstunde | |
| Entstauben | +20, max. 90 | Zustandspunkte | |

## Edge cases
- Platte fällt während des Rebuilds aus: Ist es die Quellplatte, stürzt der Server ab (Daten weg). Ist es die neue Platte, bricht nur der Rebuild ab; das RAID bleibt degraded.
- Server ist gerade beim Booten, als das Netzteil stirbt: Boot bricht ab, Server bleibt aus.
- Ausfall-Würfel und Speichern: Zufall über den Seed im Spielstand, damit Laden nicht „rerollt“.

## Open questions
- Garantie bei der Blechbude (Neuware 4 Wochen Tausch)? Später.

## History
- 2026-12-08: designed.
- 2026-12-09: Phase 7 gebaut, Status in progress (Hitze-Faktor, Töne fehlen noch). Präzisiert: Fällt die *neue* Platte während des Rebuilds aus, bricht nur der Rebuild ab; fällt die *letzte heile* Platte aus, stürzt der Server ab.
