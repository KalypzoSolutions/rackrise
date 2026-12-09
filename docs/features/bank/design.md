# Bank „Sparschwein“

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · D-031

Die Bank ist die Webseite `sparschwein.gx` im [Browser](../browser/design.md). Sie zeigt Kontostand, Umsätze und Tagesabrechnungen und gibt Kredite: Wer einen zweiten Server will, aber noch nicht genug verdient hat, kann sich das Geld leihen und zahlt es täglich in kleinen Raten zurück. Treibt Pillar 1 (Aufstieg verdienen): schneller wachsen gegen Zinsen und Risiko.

## Rules
1. **Konto:** Kontostand, Dispo-Rahmen, Umsätze der letzten 7 Spieltage (Kunden, Strom, Käufe, Nebenjobs, Raten, Zinsen) und die Tagesabrechnungen ([Kunden](../customers/design.md) Regel 5). Klick auf einen Tag zeigt die Abrechnung je Kunde.
2. **Kredit aufnehmen** (Seite „Kredit“): Betrag in 50-€-Schritten, Laufzeit 1, 2 oder 4 Spielwochen. Die Seite zeigt vorher Tagesrate, Zinsen gesamt und Rückzahlung gesamt. Ein Klick auf „Kredit aufnehmen“ (mit Rückfrage) bucht das Geld sofort aufs Konto.
3. **Kreditrahmen nach Ruf:** Die Summe aller offenen Kredite darf den Rahmen nicht übersteigen (siehe Numbers). Höchstens 2 Kredite gleichzeitig.
4. **Zinsen:** fester Satz pro Woche Laufzeit auf den Betrag, beim Aufnehmen festgelegt. Rückzahlung täglich um Mitternacht mit der Tagesabrechnung: Rate = (Betrag + Zinsen) ÷ Laufzeit in Tagen.
5. **Früher zurückzahlen** geht jederzeit ohne Strafe; die Zinsen für die restlichen Tage entfallen.
6. **Rate platzt:** Reicht das Geld für die Rate nicht (Dispo-Grenze erreicht), wird sie nicht abgebucht, sondern verschoben; dazu 10 € Mahngebühr und eine Mahnung im Briefkasten. Bei 3 geplatzten Raten sperrt die Bank neue Kredite, bis alles bezahlt ist. Kein Spielende, kein Pfänden (Spaß vor Realismus).
7. **Dispozinsen:** Ist das Konto um Mitternacht im Minus, kostet das Zinsen auf den Minusbetrag (siehe Numbers). Steht als eigene Zeile in der Tagesabrechnung.
8. **Humor:** Die Bank ist steif und blau (Browser Regel 7). Kreditprüfung mit Fortschrittsbalken „Prüfe Bonität … Prüfe Kaffeekonsum … Genehmigt!“. Bewertung „Schweinchen-Score“ von 1 bis 5 Ferkeln (Ruf und geplatzte Raten). Kalle kommentiert den ersten Kredit („Schulden machen ist wie Server übertakten: geht gut, bis es nicht mehr geht.“).
9. **Konsole:** keine Kredite per Konsole (Bank ist eine Webseite); `balance` bleibt wie es ist.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Kreditrahmen Ruf 0–29 | 500 [ASSUMPTION] | € | Reicht für einen gebrauchten zweiten Server? |
| Kreditrahmen Ruf 30–59 | 2 000 [ASSUMPTION] | € | |
| Kreditrahmen Ruf 60–100 | 6 000 [ASSUMPTION] | € | |
| Max. Kredite gleichzeitig | 2 [ASSUMPTION] | Stück | |
| Zins | 3 [ASSUMPTION] | % pro Woche Laufzeit | 500 € auf 2 Wochen = 30 € Zinsen |
| Laufzeiten | 1 / 2 / 4 | Spielwochen | |
| Mahngebühr | 10 [ASSUMPTION] | € je geplatzter Rate | |
| Sperre nach | 3 [ASSUMPTION] | geplatzte Raten | |
| Dispozins | 0,5 [ASSUMPTION] | % pro Tag auf den Minusbetrag | −300 € kosten 1,50 €/Tag |

## Edge cases
- Kredit aufnehmen, während das Konto im Dispo ist: geht, das Geld gleicht zuerst das Minus aus.
- Ruf fällt unter die Stufe: laufende Kredite bleiben, nur neue werden kleiner.
- Spielstand alt (vor der Bank): keine Kredite, Umsatzliste beginnt leer.

## Open questions
- Ob Zinsen den frühen Aufstieg zu leicht oder zu schwer machen, zeigt erst der Playtest; Bot-Durchlauf mit und ohne Kredit vergleichen.

## History
- 2026-12-09: designed (D-031).
- 2026-12-09: gebaut (Phase 28, `sim/Game.Bank.cs`, `sim.Tests/BankTests.cs`). Schweinchen-Score = 1 + Ruf ÷ 25 − geplatzte Raten (1–5) [ASSUMPTION]. Die Sperre endet, sobald kein Kredit mehr offen ist. Die Rückfrage ist ein zweiter Klick auf denselben Knopf.
