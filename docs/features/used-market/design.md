# Gebrauchtmarkt

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

„Bitbasar“, die Kleinanzeigen-Seite `bitbasar.gx` im [Browser](../browser/design.md) am Admin-PC: wechselnde gebrauchte Teile mit Zustand, Fotos mit fragwürdiger Beleuchtung und Verkäufern wie „ServerSchorsch“. Feilschen spart Geld, kostet aber manchmal das Angebot. Hier beginnt Pillar 1 (klein anfangen) und die Werkbank bekommt Nachschub.

## Rules
1. ~~Jeden Spieltag um 08:00 erneuert sich das Angebot: 8 Inserate.~~ **Ersetzt durch Regel 11 (D-025):** ein großer, dauerhafter Marktplatz, auf dem Inserate einzeln kommen und gehen.
2. Jedes Inserat hat: Teil, Zustand (30–95 %), Preis, Verkäufername, einen witzigen Beschreibungstext („Lief nur sonntags bei Oma“).
3. Preis = Grundpreis × (Zustand ÷ 100) × Zufallsfaktor 0,7–1,3, auf ganze Euro gerundet.
4. **Feilschen:** Spieler bietet einen Betrag. ≥ 90 % des Preises: angenommen. 70–90 %: 50 % Chance, sonst Gegenangebot in der Mitte. < 70 %: abgelehnt, Verkäufer ist beleidigt, Inserat weg. Pro Inserat nur einmal feilschen.
5. Gekaufte Teile kommen per Versand (Regel 12) und liegen dann im Lager (Regal). Kauf geht nur ohne gesperrtes Konto (Dispo-Grenze, [Kunden](../customers/design.md) Regel 5).
6. Teilekatalog in drei Generationen; jede Stufe hat eigene Sockel/RAM-Typen, sodass Teile nicht beliebig mischbar sind:

   | Stufe | Sockel | RAM | Freischaltung |
   |---|---|---|---|
   | Alt | K1 | DDR3 | Start |
   | Mittel | K2 | DDR4 | Ruf ≥ 20 |
   | Neu | K3 | DDR5 | Ruf ≥ 45 |

   Je Stufe mindestens: 2 Gehäuse, 2 Boards, 2 CPUs, 2 RAM-Riegel, 3 Platten (HDD/SSD), 2 Netzteile, 1 Netzwerkkarte. Zahlen in `sim/Parts/Catalog.cs`, Namen fiktiv (D-003).
   Hersteller, Leistungsklassen, die Enterprise-Stufen E1/E2 und der komplette Katalog: [Hardware-Katalog](../hardware-catalog/design.md) (designed, noch nicht freigegeben).
7. **Verkaufen:** Eigene Teile aus dem Lager für 50 % × Grundpreis × Zustand. Sofort Geld, kein Feilschen.
8. **Händler „Blechbude“** (Ruf ≥ 30): Neuware mit Zustand 100 %, fester Preis = Listenpreis ([Hardware-Katalog](../hardware-catalog/design.md) Abschnitt 7 Regel 5; vorher Grundpreis × 1,4, geändert durch D-027), kein Zufall. Lieferung nach Regel 12. Eigene Seite `blechbude.gx` mit Kategorien, Warenkorb und Kasse.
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
    - ~~Ein Warenkorb für alles~~ **Ersetzt durch Regel 12 (D-025):** Jeder Shop hat seinen eigenen Warenkorb und seine eigene Kasse.
    - **„Kaufen“ direkt in der Ergebnisliste:** Jede Zeile hat einen Knopf „In den Warenkorb“; die Inseratseite ist nur noch für Details und Feilschen nötig.
    - **„Passt zu …“ als Standard-Filter:** Oben in der Liste ein Auswahlfeld mit den eigenen Servern und der Werkbank („Passt zu: Server 2“). Ist er gesetzt, sieht man nur kompatible Teile; Inkompatibles wird nie still gekauft, sondern im Warenkorb rot markiert mit Grund („Sockel K2, dein Board hat K1“).
    - **Bausätze:** „Komplett-Server“ als ein Paket (Gehäuse, Board, CPU, RAM, Platte, Netzteil, alles kompatibel). Bei Bitbasar sind es Inserate von Verkäufern wie jedes andere („Server komplett, lief bis gestern“), bei der Blechbude feste Angebote zum Summenpreis. Hilft Neulingen ohne Hardware-Wissen (Pillar 4).
    - **Nachkaufen mit einem Klick:** In der Serverliste und im Wachhund hat ein defektes Teil den Knopf „Ersatz suchen“: öffnet Bitbasar mit Filter auf genau diesen Teiletyp und „Passt zu“ auf diesen Server.
    - **Feilschen optional:** Der Kaufpreis gilt sofort; „Preisvorschlag“ bleibt für alle, die sparen wollen (Regel 4).
    - **Lieferung sichtbar:** Pakete stehen zur Lieferzeit (Regel 12) als Karton vor dem Garagentor; E trägt den Karton rein, er landet automatisch im Lager. Wer ihn stehen lässt, hat die Teile trotzdem im Lager (kein Zwang).
    - Die Kauf-App „Einkaufen“ auf dem Desktop ist nur eine Verknüpfung auf `bitbasar.gx` mit Warenkorb ([Admin-PC-Desktop](../admin-desktop/design.md) Regel 7).
11. **Bitbasar als großer Marktplatz** (D-025, ersetzt Regel 1). Bitbasar fühlt sich an wie ein echter Online-Flohmarkt: viel Auswahl, viel Schrott, ab und zu ein Schnäppchen. Ob man zuschlägt, hängt am Kontostand und am eigenen Gespür, nicht an einer Freischaltung.
    - **Kein Tageswechsel:** Es sind immer ca. 150 Inserate online. Jedes Inserat hat eine Laufzeit von 1–7 Spieltagen („endet in 2 T 4 Std“). Neue Inserate kommen über den Tag verteilt nach, im Schnitt 2 pro Spielstunde; tagsüber mehr als nachts. Ein Inserat verschwindet, wenn die Laufzeit abläuft, wenn du es kaufst oder wenn ein anderer schneller war (Regel 11, „Kevin“).
    - **Alles ist im Angebot, auch Zukunfts-Hardware:** Inserate kommen aus allen Stufen des [Hardware-Katalogs](../hardware-catalog/design.md), auch Stufe 3, E1 und E2, schon am ersten Tag. Es gibt keine Ruf-Sperre beim Kaufen. Was man noch nicht haben „soll“, ist einfach teuer und selten: Eine Spitzen-CPU für 1 800 € liegt neben dem Q4 für 15 €. Wer spart oder ein Schnäppchen findet, darf früh aufrüsten. Grenzen setzt der Rest des Spiels: Strom (16-A-Sicherung), Hitze, Lautstärke und passende Teile (Sockel, RAM, ECC).
    - **Häufigkeit nach Stufe:** Stufe 1 45 %, Stufe 2 30 %, Stufe 3 12 %, E1 10 %, E2 3 %. Hat der Ruf die Schwelle einer Stufe erreicht (Hardware-Katalog Abschnitt 3), gilt sie als „marktüblich“: doppelt so häufig, Preis wie normal. Vorher ist sie eine „Neuheit“: selten und Preisfaktor × 1,5.
    - **Preise streuen stark, damit Gespür zählt:** Preis = Grundpreis × Zustand ÷ 100 × Verkäufer-Faktor. Der Faktor ist meist 0,8–1,3; jedes 10. Inserat ist ein **Schnäppchen** (0,35–0,6), jedes 8. ist **Wucher** (1,6–2,5). Es gibt keine Anzeige „guter Preis“. Anhaltspunkte sind nur „Ähnliche Artikel“ unter dem Inserat und die UVP auf dem Hersteller-Datenblatt bzw. bei der Blechbude. Die UVP liegt seit D-027 weit über dem Gebrauchtpreis (Stufe 1 etwa × 5): Ein Inserat „nur 60 % vom Neupreis!“ kann also trotzdem Wucher sein.
    - **Angebotsarten:** Sofort-Kaufen (Festpreis, „Preisvorschlag“ nach Regel 4 möglich) oder **Auktion** (ca. 30 % der Inserate). Auktion: Startpreis 1 € bis 50 % des Werts, Ende zu einer festen Uhrzeit. Du gibst ein Höchstgebot; ein Bietagent erhöht für dich in 1-€-Schritten. Andere Bieter („Kevin“, „Hardware_Harald“) bieten mit, ihr Limit ist Wert × 0,6–1,1. Die meisten Gebote kommen in der letzten Spielstunde. Wer am Ende vorn liegt, kauft zum zweithöchsten Gebot + 1 €.
    - **Zustand ist nicht immer ehrlich:** Ein Teil des Angebots ist „ungetestet“ oder „für Bastler“: Preis × 0,5, aber 30 % davon sind bei Lieferung defekt. Verkäufer-Sterne zeigen, wie ehrlich jemand ist: Bei 1–2 Sternen liegt der echte Zustand 0–25 Punkte unter der Angabe, ab 4 Sternen stimmt er. (Klärt die alte offene Frage zu Betrug.)
    - **Andere Käufer:** Sofort-Kaufen-Inserate unter Marktwert werden schneller weggekauft. Ein Schnäppchen ist im Schnitt nach 3 Spielstunden weg, Wucher bleibt bis zum Ende der Laufzeit stehen. So lohnt es sich, regelmäßig reinzuschauen.
    - **Suchen statt Scrollen:** Bei 150 Inseraten sind Suche, Filter (Regel 9), Sortierung nach „endet bald“, „neu eingestellt“ und „Preis“ sowie 20 Treffer pro Seite Pflicht. Gespeicherte Suchen melden neue Treffer als Benachrichtigung („Neu: Rechenkönig 380 für 210 €“).
    - **Beobachten:** Der Stern aus Regel 9 heißt jetzt „Beobachten“. Beobachtete Auktionen melden sich 1 Spielstunde vor Ende und bei Überboten.
    - **Geld:** Bieten und Bezahlen geht nur mit genug Guthaben (Dispo zählt nicht). Gewinnst du eine Auktion und das Geld reicht am Ende nicht, ist sie verloren und du darfst 1 Spieltag nicht bieten („Zahlungserinnerung von Bitbasar“).
12. **Eigene Warenkörbe und Versand** (D-025, ersetzt den gemeinsamen Warenkorb aus Regel 10). Jeder Shop hat einen eigenen Warenkorb mit Zähler oben rechts auf seiner Seite und eine eigene Kasse. In der Kasse wählt man die Versandart; die Wahl gilt für die ganze Bestellung.
    - **Bitbasar:** Jeder Verkäufer verschickt selbst, Versandkosten fallen also pro Verkäufer an. Der Warenkorb gruppiert nach Verkäufer.

      | Versandart | Preis je Verkäufer | Lieferung | Haken |
      |---|---|---|---|
      | Sparversand | 1,99 € | in 2–4 Spieltagen um 08:00 | 10 % Chance „Karton eingedellt“: Zustand −5 Punkte |
      | Standard | 4,99 € | übernächster Spieltag 08:00 | – |
      | Express | 12,99 € | nächster Spieltag 08:00 | nicht jeder Verkäufer bietet es an (ca. 50 %) |

      Manche Inserate haben „Nur Abholung in Wanne-Kleinschrott“: nicht kaufbar, nur zum Ärgern. Auktionen werden nach dem Ende im Warenkorb „bezahlen“ abgeschlossen; dort wählt man ebenfalls den Versand.
    - **Blechbude:** Ein Paket pro Bestellung.

      | Versandart | Preis | Lieferung |
      |---|---|---|
      | Standard | 5,99 €, ab 150 € Bestellwert kostenlos | nächster Spieltag 08:00 |
      | Express | 9,99 € | heute 18:00, wenn bis 14:00 bestellt, sonst morgen 08:00 |
      | Kurier „Blitzbote“ | 24,99 € | in 2 Spielstunden, klingelt am Tor (auch nachts, Nachbarn freuen sich) |

    - **Lieferung:** Jede Lieferung ist ein Karton vor dem Tor (Regel 10). „Meine Käufe“ zeigt je Paket Versandart, Zustand bestellt → verschickt → unterwegs → zugestellt und die erwartete Uhrzeit. Ein gelieferter, eingedellter oder defekter Artikel steht dort mit Hinweis.
    - **Bestellung ändern:** Bis zum Verschicken kann man stornieren und bekommt alles zurück (bei Auktionen nicht).

13. **Komplettserver zum Ausschlachten** (D-027). Neben den Bausätzen (Regel 10, neu und passend) gibt es auf Bitbasar **gebrauchte, fertig montierte Server**, die man laufen lassen oder an der Werkbank in Teile zerlegen kann. Sie sind die günstigste Art, an viele Teile auf einmal zu kommen, aber eine Wundertüte.
    - **Herkunft und Anteil:** ca. 8 % der Inserate. Stufe gewichtet wie Regel 11 (E1-Leasing-Server aus dem Hardware-Katalog Abschnitt 9 gehören dazu). Titel und Text erzählen, woher er kommt: „Firmenauflösung Steuerbüro“, „Dachbodenfund, lief zuletzt 2014“, „Schul-PC ausgemustert“, „Opas Rechner, Opa sagt Internet ist kaputt“.
    - **Inhalt:** Gehäuse, passendes Board, CPU, RAM (1–4 Riegel), Platten (0–4), Netzteil, manchmal eine Netzwerkkarte. Jedes Teil hat einen eigenen Zustand (20–95 %). In 15 % fehlt etwas, das steht dann im Titel („ohne Platten“, „Netzteil fehlt“). In 10 % steckt ein Bonus drin, der nicht im Inserat stand (zusätzlicher RAM-Riegel, Netzwerkkarte, Gag-Fund).
    - **Preis:** Summe der Marktwerte der Teile × Zustand ÷ 100 × **Ausschlacht-Faktor 0,5–0,8** × Verkäufer-Faktor (Regel 11, inklusive Schnäppchen und Wucher). Im Schnitt also deutlich billiger als dieselben Teile einzeln; das Risiko trägt der Käufer. Auktionen gibt es wie bei Einzelteilen.
    - **Was das Inserat verrät:** Verkäufer mit 4–5 Sternen listen alle Teile mit Zustand. Bei 1–3 Sternen steht nur eine grobe Angabe („4 Kerne, 8 GB, 2 Platten, lief super“); welche Teile es genau sind und wie gut sie sind, sieht man erst nach dem Aufschrauben an der Werkbank. „Ungetestet“-Server (Regel 11): Preis × 0,5, jedes Teil ist mit 20 % Chance defekt.
    - **Lieferung:** Ein großer Karton vor dem Tor (eigenes Modell `parcel_box_large`, hochkant, staubig). Reingetragen ist es ein ganzer Server zum Tragen wie ein selbst gebauter (Zusammenbau Regel 12). Er hat noch kein System für deine Kunden: Einsatz nach Neuinstallation über die Konsole, wie ein frisch gebauter Server.
    - **Ausschlachten:** An der Werkbank lassen sich alle Teile ausbauen, sie landen im Lager und können eingebaut oder verkauft (Regel 7) werden. Das leere Gehäuse bleibt als Teil erhalten.
    - **Gag-Funde (Pillar 5):** Ab und zu sind die Platten nicht gelöscht. Beim ersten Einschalten erscheinen Kalle-Sprüche oder Konsolen-Funde („/home/opa/urlaub_mallorca_2009/ — 3 400 Fotos“, „buchhaltung_FINAL_final2.xls“). Auswahl: Daten behalten oder `wipe` (kostet 10 Spielminuten). Behalten bringt nichts außer schlechtem Gewissen und einem Kalle-Spruch über Datenschutz.
14. **Packpferd** (Lager-Update): Versandhandel für Neuware, `packpferd.gx`, ab Spielstart offen, ohne Ruf-Grenze. Hat alles aus dem Katalog (auch Netzwerkgeräte) zum Listenpreis. Kein Warenkorb: „Jetzt kaufen mit 1-Klick“ macht je Kauf ein Paket. Standard kommt übermorgen um 08:00 (gratis ab 39 €, sonst 3,99 €), „Galopp“ morgen um 08:00 für 6,99 €. Einordnung: Bitbasar ist billiger, die Blechbude schneller (Express, Kurier) und hat Bausätze und Werkzeug.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Inserate pro Tag | ~~8~~ ersetzt durch Regel 11 | Stück | |
| Inserate gleichzeitig online | ~150 [ASSUMPTION] | Stück | Findet man noch was? Fühlt es sich voll an? |
| Neue Inserate | 2 [ASSUMPTION] | pro Spielstunde (tags 3, nachts 0,5) | |
| Laufzeit | 1–7 [ASSUMPTION] | Spieltage | |
| Anteil Stufe 1 / 2 / 3 / E1 / E2 | 45 / 30 / 12 / 10 / 3 [ASSUMPTION] | % | Sieht man Zukunfts-Hardware oft genug zum Träumen? |
| Neuheit-Preisaufschlag (Stufe noch nicht marktüblich) | × 1,5 [ASSUMPTION] | Faktor | |
| Verkäufer-Faktor normal / Schnäppchen / Wucher | 0,8–1,3 / 0,35–0,6 (10 %) / 1,6–2,5 (12,5 %) [ASSUMPTION] | Faktor | Erkennt man Schnäppchen mit etwas Übung? |
| Schnäppchen weg nach | ~3 [ASSUMPTION] | Spielstunden | Frust oder Reiz? |
| Auktionsanteil | 30 [ASSUMPTION] | % | |
| NPC-Bieterlimit | Wert × 0,6–1,1 [ASSUMPTION] | Faktor | Gewinnt man zu leicht? |
| „Ungetestet“: Preis / Defektchance | × 0,5 / 30 [ASSUMPTION] | Faktor / % | |
| Sterne-Lüge (1–2 Sterne) | 0–25 [ASSUMPTION] | Zustandspunkte | |
| Bieten gesperrt nach unbezahlter Auktion | 1 [ASSUMPTION] | Spieltag | |
| Bitbasar Spar / Standard / Express | 1,99 / 4,99 / 12,99 [ASSUMPTION] | € je Verkäufer | Lohnt Express sich je? |
| Bitbasar Lieferung Spar / Standard / Express | 2–4 / 2 / 1 [ASSUMPTION] | Spieltage, 08:00 | |
| Sparversand „eingedellt“ | 10 % / −5 Punkte [ASSUMPTION] | | |
| Blechbude Standard / Express / Kurier | 5,99 (ab 150 € frei) / 9,99 / 24,99 [ASSUMPTION] | € je Bestellung | |
| Blechbude Lieferung Standard / Express / Kurier | nächster Tag 08:00 / heute 18:00 (bis 14:00) / 2 Spielstunden [ASSUMPTION] | | |
| Zustand | 30–95 [ASSUMPTION] | % | |
| Preis-Zufall | 0,7–1,3 [ASSUMPTION] | Faktor | |
| Feilschen sicher / Glück / beleidigt | ≥ 90 / 70–90 / < 70 | % des Preises | |
| Feilschen Glück-Chance | 50 [ASSUMPTION] | % | |
| Lieferzeit | siehe Versand (Regel 12) | | |
| Verkaufswert | 50 [ASSUMPTION] | % von Grundpreis × Zustand | |
| Händler-Aufschlag | 1,4 [ASSUMPTION] | Faktor | |
| Bausätze (Bitbasar) | ~5 % der Inserate [ASSUMPTION] | | Kaufen Neulinge nur noch Bausätze? |
| Bausatz-Preis | Summe der Teile ×1,0 [ASSUMPTION] | Faktor | |
| Feste Bausätze Blechbude | 2 je freigeschalteter Stufe („Sparfuchs“: günstigste Teile, „Volle Hütte“: teuerste; Netzteil das günstigste, das reicht) [ASSUMPTION] | Stück | Greifen Neulinge zum Bausatz? |
| Blechbude-Preis | Listenpreis (Hardware-Katalog Abschnitt 7 Regel 5), vorher Grundpreis × 1,4 | € | |
| Komplettserver: Anteil der Inserate | 8 [ASSUMPTION] | % | Findet man genug? Lohnt Ausschlachten gegenüber Einzelkauf? |
| Komplettserver: Ausschlacht-Faktor | 0,5–0,8 [ASSUMPTION] | × Summe Marktwert | |
| Komplettserver: fehlendes Teil / Bonus | 15 / 10 [ASSUMPTION] | % | |
| Komplettserver: Zustand je Teil | 20–95 [ASSUMPTION] | % | |
| Komplettserver ungetestet: Defekt je Teil | 20 [ASSUMPTION] | % | |
| Komplettserver: Platten nicht gelöscht | 25 [ASSUMPTION] | % | |
| Komplettserver: mit Netzwerkkarte | 30 [ASSUMPTION] | % | |
| `wipe` | 10 [ASSUMPTION] | Spielminuten | |

| Packpferd Versand | 3,99 (gratis ab 39), Galopp 6,99 [ASSUMPTION] | € | Wird die Blechbude noch genutzt? |
| Packpferd Lieferzeit | übermorgen / morgen 08:00 [ASSUMPTION] | | |

## Edge cases
- Inserat ist am nächsten Tag weg, während der Spieler noch feilscht: Kauf schlägt fehl mit „Schon verkauft. An einen Typen namens Kevin.“
- Lieferung kommt, Lager voll: Teil liegt auf dem Boden vor dem Regal; zählt als Lager, sieht aber chaotisch aus.
- Teil mit Zustand 30 % kann sofort kaputt sein: Verschleiß-Regeln gelten ab Einbau ([Verschleiß](../wear/design.md)).
- Auktion endet, während der Spieler schläft oder im Nebenjob ist: Der Bietagent bietet weiter bis zum Höchstgebot; das Ergebnis steht danach in den Benachrichtigungen.
- Zeitraffer beim Schlafen: Inserate laufen weiter ab und kommen nach; Schnäppchen sind morgens oft weg. Gewollt.
- Mehrere Pakete am selben Morgen: ein Kartonstapel vor dem Tor statt vieler einzelner Kartons.
- Spitzen-Hardware gekauft, aber nichts passt (z. B. E2-CPU ohne S2-Board): Kauf ist erlaubt; „Passt zu“ im Warenkorb warnt rot, verhindert aber nichts.
- Spielstand: Laufende Inserate, Gebote, Warenkörbe und Pakete werden gespeichert (Spielstand Version 8).

## Open questions
- ~~Betrügerische Inserate~~ geklärt in Regel 11 (Sterne und „ungetestet“).
- Eigene Teile als Inserat einstellen (statt nur an Schrotti verkaufen)? Später, nach Phase 16.
- Bausätze mit Rabatt (z. B. ×0,9), damit sie sich lohnen, oder ohne, damit Selbersuchen belohnt wird? Im Playtest entscheiden.

## History
- 2026-12-08: designed.
- 2026-12-08: gebaut (Phase 6), siehe Implementation.
- 2026-12-09: Neue Oberfläche als Webseite im Browser entworfen (Regel 9, D-014); Blechbude als eigener Shop.
- 2026-12-09: Einkauf vereinfacht (Regel 10, D-020): gemeinsamer Warenkorb, Kaufen in der Liste, „Passt zu“-Filter, Bausätze, Ersatz suchen, Paket vor dem Tor.
- 2026-12-09: Großer Marktplatz statt Tagesangebot, Auktionen, alle Hardware-Stufen von Anfang an (nur Geld begrenzt), eigene Warenkörbe je Shop und Versandarten (Regeln 11 und 12, D-025).
- 2026-12-09: Regeln 11 und 12 gebaut (Phase 16, Spielstand Version 8). Abweichungen: Gewonnene Auktionen gehen immer mit Standardversand raus; Werkzeug der Blechbude kauft man direkt (nicht über den Warenkorb); der Karton vor dem Tor ist Optik, die Teile liegen bei Zustellung schon im Lager. Noch offen: Bieten direkt in der Liste, Gebotsverlauf, „Passt zu“ als Listenfilter, feste Bausätze der Blechbude, „Ersatz suchen“, Desktop-Verknüpfung „Einkaufen“.
- 2026-12-09: Komplettserver zum Ausschlachten (Regel 13) und Blechbude zum Listenpreis (D-027).
- 2026-12-09: Regel 13 gebaut (Phase 23, Spielstand Version 12). Abweichungen: Ein Komplettserver kommt je in einem eigenen großen Karton (Versand nur einmal je Verkäufer bezahlt); der große Karton ist das Lieferkarton-Modell in doppelter Größe; Ausschlacht-Wert = Summe Marktwert × Zustand der gelisteten Teile × Faktor (der heimliche Bonus zählt nicht); Netzteil im Komplettserver ist das günstigste, das reicht; nicht gelöschte Daten liegen im Rettungssystem unter /mnt/altplatte, `install-os` löscht sie auch (mit Kalle-Spruch). E1-Leasing-Server fehlen noch, weil es die Stufe E1 im Katalog noch nicht gibt.
- 2026-12-09: Phase-16-Reste gebaut: feste Bausätze der Blechbude (2 je Stufe, Summenpreis), „Bieten“ in der Ergebnisliste, Gebotsverlauf auf der Inseratseite (eigene Gebote mit Zeit, Spielstand Version 10; fremde Gebote aus der Bieterkurve), „Passt zu“-Filter oben in der Liste (eine Auswahl für Liste und Warenkorb, Werkbank inklusive), „Ersatz suchen“ in Serverliste und Wachhund. Abweichung: Bausätze kommen als Einzelteile in den Warenkorb (ein Paket, gleiche Summe).
