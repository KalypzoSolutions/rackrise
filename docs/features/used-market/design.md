# Gebrauchtmarkt

**Status:** in progress · **Updated:** 2026-12-08 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

„Bitbasar“, der Kleinanzeigen-Markt am Admin-PC: wechselnde gebrauchte Teile mit Zustand, Fotos mit fragwürdiger Beleuchtung und Verkäufern wie „ServerSchorsch“. Feilschen spart Geld, kostet aber manchmal das Angebot. Hier beginnt Pillar 1 (klein anfangen) und die Werkbank bekommt Nachschub.

## Rules
1. Jeden Spieltag um 08:00 erneuert sich das Angebot: 8 Inserate, zufällig aus dem Teilekatalog (Regel 6) und der Freischaltung durch den Ruf. Nicht gekaufte Inserate verschwinden.
2. Jedes Inserat hat: Teil, Zustand (30–95 %), Preis, Verkäufername, einen witzigen Beschreibungstext („Lief nur sonntags bei Oma“).
3. Preis = Grundpreis × (Zustand ÷ 100) × Zufallsfaktor 0,7–1,3, auf ganze Euro gerundet.
4. **Feilschen:** Spieler bietet einen Betrag. ≥ 90 % des Preises: angenommen. 70–90 %: 50 % Chance, sonst Gegenangebot in der Mitte. < 70 %: abgelehnt, Verkäufer ist beleidigt, Inserat weg. Pro Inserat nur einmal feilschen.
5. Gekaufte Teile werden am nächsten Spieltag um 08:00 geliefert und liegen dann im Lager (Regal). Kauf geht nur ohne gesperrtes Konto (Dispo-Grenze, [Kunden](../customers/design.md) Regel 5).
6. Teilekatalog in drei Generationen; jede Stufe hat eigene Sockel/RAM-Typen, sodass Teile nicht beliebig mischbar sind:

   | Stufe | Sockel | RAM | Freischaltung |
   |---|---|---|---|
   | Alt | K1 | DDR3 | Start |
   | Mittel | K2 | DDR4 | Ruf ≥ 20 |
   | Neu | K3 | DDR5 | Ruf ≥ 45 |

   Je Stufe mindestens: 2 Gehäuse, 2 Boards, 2 CPUs, 2 RAM-Riegel, 3 Platten (HDD/SSD), 2 Netzteile, 1 Netzwerkkarte. Zahlen in `sim/Parts/Catalog.cs`, Namen fiktiv (D-003).
7. **Verkaufen:** Eigene Teile aus dem Lager für 50 % × Grundpreis × Zustand. Sofort Geld, kein Feilschen.
8. **Händler „Blechbude“** (Ruf ≥ 30): Neuware mit Zustand 100 %, fester Preis = Grundpreis × 1,4, sofort lieferbar, kein Zufall.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Inserate pro Tag | 8 [ASSUMPTION] | Stück | Genug Auswahl ohne Scrollorgie? |
| Zustand | 30–95 [ASSUMPTION] | % | |
| Preis-Zufall | 0,7–1,3 [ASSUMPTION] | Faktor | |
| Feilschen sicher / Glück / beleidigt | ≥ 90 / 70–90 / < 70 | % des Preises | |
| Feilschen Glück-Chance | 50 [ASSUMPTION] | % | |
| Lieferzeit | 1 | Spieltag | Nervt Warten? Expressversand für +10 €? |
| Verkaufswert | 50 [ASSUMPTION] | % von Grundpreis × Zustand | |
| Händler-Aufschlag | 1,4 [ASSUMPTION] | Faktor | |

## Edge cases
- Inserat ist am nächsten Tag weg, während der Spieler noch feilscht: Kauf schlägt fehl mit „Schon verkauft. An einen Typen namens Kevin.“
- Lieferung kommt, Lager voll: Teil liegt auf dem Boden vor dem Regal; zählt als Lager, sieht aber chaotisch aus.
- Teil mit Zustand 30 % kann sofort kaputt sein: Verschleiß-Regeln gelten ab Einbau ([Verschleiß](../wear/design.md)).

## Open questions
- Betrügerische Inserate (Teil kommt kaputt an) als Ereignis? Erst nach M2-Playtest.

## History
- 2026-12-08: designed.
- 2026-12-08: gebaut (Phase 6), siehe Implementation.
