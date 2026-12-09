# Gebrauchtmarkt

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

„Bitbasar“, die Kleinanzeigen-Seite `bitbasar.gx` im [Browser](../browser/design.md) am Admin-PC: wechselnde gebrauchte Teile mit Zustand, Fotos mit fragwürdiger Beleuchtung und Verkäufern wie „ServerSchorsch“. Feilschen spart Geld, kostet aber manchmal das Angebot. Hier beginnt Pillar 1 (klein anfangen) und die Werkbank bekommt Nachschub.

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
   Hersteller, Leistungsklassen, die Enterprise-Stufen E1/E2 und der komplette Katalog: [Hardware-Katalog](../hardware-catalog/design.md) (designed, noch nicht freigegeben).
7. **Verkaufen:** Eigene Teile aus dem Lager für 50 % × Grundpreis × Zustand. Sofort Geld, kein Feilschen.
8. **Händler „Blechbude“** (Ruf ≥ 30): Neuware mit Zustand 100 %, fester Preis = Grundpreis × 1,4, sofort lieferbar, kein Zufall. Eigene Seite `blechbude.gx` mit Kategorien, Warenkorb und Kasse.
9. **Bitbasar als Webseite** (D-014, ersetzt das jetzige Bitbasar-Fenster). Die Zahlen aus Regel 1–8 bleiben, nur die Oberfläche wird neu:
   - **Startseite:** Suchfeld, Kategorien (Gehäuse, Mainboards, CPUs, RAM, Platten, Netzteile, Netzwerk, Sonstiges), „Neu heute“ mit den frischen Inseraten, Werbebanner im Comic-Stil.
   - **Ergebnisliste:** Filter für Kategorie, Sockel, RAM-Typ, Höchstpreis und Mindestzustand; Sortieren nach Preis, Zustand oder Neu. Jede Zeile hat Vorschaubild, Titel, Preis und Zustandsbalken.
   - **Inseratseite:** Großes „Foto“ (Bild des 3D-Modells mit schiefer Blitzlicht-Beleuchtung), Datentabelle, Beschreibungstext, Verkäuferprofil mit Sternen und einem Spruch. Hinweis „Passt zu: …“ nennt Boards oder Server im eigenen Lager und auf der Werkbank, zu denen das Teil kompatibel ist.
   - **Feilschen als Chat:** „Preisvorschlag“ öffnet einen Nachrichtenverlauf mit dem Verkäufer. Antworten kommen nach ein paar Sekunden und folgen Regel 4 („Mein letztes Wort: 45 €. Und das tut mir weh.“).
   - **Merkliste** mit Stern-Knopf; gemerkte Inserate, die verschwinden, werden durchgestrichen statt gelöscht.
   - **Meine Käufe:** Status bestellt → unterwegs → geliefert (08:00) und ein Link zum Lagerplatz.
   - **Verkaufen:** Teil aus dem Lager wählen; der Sofort-Ankäufer „Schrotti“ zahlt Regel 7.
   - Verkäufer-Sterne sind zunächst nur Witz und Stimmung; ob sie später etwas bedeuten (Betrug), steht unter Open questions.
10. **Einkauf vereinfacht** (D-020). Kaufen soll in wenigen Klicks gehen; Feilschen und Stöbern bleiben als Bonus, sind aber kein Muss:
    - **Ein Warenkorb für alles:** Bitbasar und Blechbude teilen sich einen Warenkorb oben rechts im Browser. Eine Kasse, ein Klick „Bezahlen“. Lieferzeiten bleiben je Händler (Bitbasar nächster Tag 08:00, Blechbude sofort).
    - **„Kaufen“ direkt in der Ergebnisliste:** Jede Zeile hat einen Knopf „In den Warenkorb“; die Inseratseite ist nur noch für Details und Feilschen nötig.
    - **„Passt zu …“ als Standard-Filter:** Oben in der Liste ein Auswahlfeld mit den eigenen Servern und der Werkbank („Passt zu: Server 2“). Ist er gesetzt, sieht man nur kompatible Teile; Inkompatibles wird nie still gekauft, sondern im Warenkorb rot markiert mit Grund („Sockel K2, dein Board hat K1“).
    - **Bausätze:** Auf der Startseite „Komplett-Server“ als ein Paket (Gehäuse, Board, CPU, RAM, Platte, Netzteil, alles kompatibel) zum Summenpreis der Teile; aus dem täglichen Angebot zusammengestellt, 1–2 pro Tag. Hilft Neulingen ohne Hardware-Wissen (Pillar 4).
    - **Nachkaufen mit einem Klick:** In der Serverliste und im Wachhund hat ein defektes Teil den Knopf „Ersatz suchen“: öffnet Bitbasar mit Filter auf genau diesen Teiletyp und „Passt zu“ auf diesen Server.
    - **Feilschen optional:** Der Kaufpreis gilt sofort; „Preisvorschlag“ bleibt für alle, die sparen wollen (Regel 4).
    - **Lieferung sichtbar:** Pakete stehen um 08:00 als Karton vor dem Garagentor; E trägt den Karton rein, er landet automatisch im Lager. Wer ihn stehen lässt, hat die Teile trotzdem im Lager (kein Zwang).
    - Die Kauf-App „Einkaufen“ auf dem Desktop ist nur eine Verknüpfung auf `bitbasar.gx` mit Warenkorb ([Admin-PC-Desktop](../admin-desktop/design.md) Regel 7).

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
| Bausätze pro Tag | 1–2 [ASSUMPTION] | Stück | Kaufen Neulinge nur noch Bausätze? |
| Bausatz-Preis | Summe der Teile ×1,0 [ASSUMPTION] | Faktor | |

## Edge cases
- Inserat ist am nächsten Tag weg, während der Spieler noch feilscht: Kauf schlägt fehl mit „Schon verkauft. An einen Typen namens Kevin.“
- Lieferung kommt, Lager voll: Teil liegt auf dem Boden vor dem Regal; zählt als Lager, sieht aber chaotisch aus.
- Teil mit Zustand 30 % kann sofort kaputt sein: Verschleiß-Regeln gelten ab Einbau ([Verschleiß](../wear/design.md)).

## Open questions
- Betrügerische Inserate (Teil kommt kaputt an) als Ereignis? Erst nach M2-Playtest.
- Bausätze mit Rabatt (z. B. ×0,9), damit sie sich lohnen, oder ohne, damit Selbersuchen belohnt wird? Im Playtest entscheiden.

## History
- 2026-12-08: designed.
- 2026-12-08: gebaut (Phase 6), siehe Implementation.
- 2026-12-09: Neue Oberfläche als Webseite im Browser entworfen (Regel 9, D-014); Blechbude als eigener Shop.
- 2026-12-09: Einkauf vereinfacht (Regel 10, D-020): gemeinsamer Warenkorb, Kaufen in der Liste, „Passt zu“-Filter, Bausätze, Ersatz suchen, Paket vor dem Tor.
