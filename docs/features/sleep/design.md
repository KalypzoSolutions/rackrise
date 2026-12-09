# Schlafen

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

In der Garage steht ein Schlafplatz. Wer müde ist, legt sich hin und überspringt die Nacht, während die Server weiterlaufen. Das ist der freiwillige Gegenpart zum Einschlafen auf der Tastatur ([Kaffee & Energie](../coffee/design.md) Regel 4) und macht das Monitoring wertvoll: Was nachts kaputtgeht, merkt nur der Wachhund (D-012).

## Rules
1. **Schlafplatz:** Zum Start steht ein altes Einzelbett in der Ecke links vorn (Modell `bed`). Im Bitbasar gibt es eine bessere Matratze, später in der Blechbude einen Matratzen-Topper; das Bett sieht gleich aus, nur die Werte steigen. Besseres Bett = mehr Energie pro Stunde.
2. **Hinlegen:** Mit E am Schlafplatz öffnet sich eine Auswahl: „Bis morgen 07:00“, „Nickerchen (2 Std.)“ oder „Doch nicht“. Ist die Energie ≥ 80, kommt nur der Hinweis: „Du bist nicht müde. Du willst nur nicht arbeiten.“
3. **Schlafen:** Das Bild blendet ab, die Spieluhr läuft im Zeitraffer, eine kleine Uhr zeigt die Zeit. Die Simulation rechnet dabei normal weiter: Aufträge, Verschleiß, Ausfälle, Lieferungen um 08:00, Kundenmails.
4. **Energie:** Pro geschlafener Spielstunde steigt sie um den Wert des Betts (siehe Numbers), höchstens auf 100.
5. **Geweckt werden:** Im Wachhund gibt es den Schalter „Bei kritischem Alarm wecken“ (Standard an). Kommt ein kritischer Alarm, endet der Schlaf sofort. Die Figur schreckt hoch, der Alarm wird angezeigt, die bis dahin gewonnene Energie bleibt.
6. **Nachts:** Zwischen 23:00 und 06:00 sinkt die Energie doppelt so schnell. Schlafen ist also kein Muss, aber durcharbeiten kostet viel Kaffee.
7. **Speichern:** Das Hinlegen löst ein automatisches Speichern aus.
8. **Aufwachen:** Kurzer Text, was in der Nacht passiert ist (Geld rein, Ausfälle, neue Mails), dazu ein zufälliger Traum, z. B. „Du hast von einem Rechenzentrum mit Klimaanlage geträumt.“ oder „Du hast geträumt, DNS war es diesmal nicht. Albtraum.“

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Energie Isomatte | +12 [ASSUMPTION] | pro Spielstunde | Reicht eine Nacht (8 h) nicht ganz für 100? Gewollt. |
| Energie Matratze | +18 [ASSUMPTION], 40 € | pro Spielstunde | |
| Energie Topper | +25 [ASSUMPTION], 120 € | pro Spielstunde | |
| Hinlegen erlaubt unter | 80 | Energie | |
| Nachtfaktor Energie-Abbau | 2 | × | Nervt das oder macht es den Tag rund? |
| Zeitraffer beim Schlafen | 1 Spielstunde pro 0,5 s [ASSUMPTION] | Echtzeit | Muss sich kurz anfühlen, Alarme aber noch sichtbar sein |
| Nickerchen | 2 | Spielstunden | |

## Edge cases
- Hinlegen, während ein Server auf der Werkbank offen ist: geht, Teile bleiben liegen.
- Konsolen-Job läuft: läuft im Schlaf weiter und ist beim Aufwachen fertig (wie Kaffee Regel 4).
- Sicherung fliegt nachts raus ([Strom & Wärme](../power-heat/design.md)): zählt als kritischer Alarm und weckt, wenn der Schalter an ist.
- Schlafen ohne Wachhund (noch nicht eingerichtet): niemand weckt dich; die Aufwach-Zusammenfassung ist dann die erste Nachricht über Ausfälle.

## Open questions
- Soll man auch zu Hause schlafen können (Garage verlassen)? Erst mit dem Feature „Standorte“.

## History
- 2026-12-09: designed (D-012).
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
