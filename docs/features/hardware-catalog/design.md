# Hardware-Katalog: Hersteller, Klassen, Generationen

**Status:** designed · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · Logos: [logos/overview.html](logos/overview.html) (erzeugt von `tools/logos/make_logos.py`)

Du fängst mit dem an, was andere wegwerfen: alte Consumer-Teile aus der Garage von „ServerSchorsch“. Jede neue Generation macht deine Server schneller, sparsamer und leiser, kostet aber erst einmal Geld und Ruf. In der Mitte des Spiels fluten ausgemusterte Firmenserver den Markt: viele Kerne für wenig Geld, aber laut und hungrig. Am Ende kaufst du neue Enterprise-Hardware beim Großhändler. Zwölf fiktive Hersteller mit eigenem Charakter sorgen dafür, dass „welches Teil?“ eine echte Entscheidung ist. Dient Pillar 1 (vom Schrott zum Rechenzentrum) und Pillar 5 (Humor).

Alle Zahlen sind `[ANNAHME]`, bis sie im Playtest bestätigt sind. Alle Namen sind fiktiv (D-003); vor einer Veröffentlichung einmal gegen das Markenregister prüfen.

## Rules

### 1. Jedes Teil hat Hersteller, Serie, Klasse und Stufe
- **Hersteller** (Abschnitt 2) bestimmt Logo, Preisniveau und kleine Eigenschaften (Verschleiß, Verbrauch, Wirkungsgrad).
- **Serie** ist der Produktname, z. B. „Rechenknecht“. Eine Serie gibt es über mehrere Generationen.
- **Klasse:** Consumer `Einstieg` / `Mittel` / `Oberklasse`, Enterprise `Effizienz` / `Standard` / `Spitze`.
- **Stufe** (Abschnitt 3) bestimmt Sockel, RAM-Typ und wann das Teil freigeschaltet wird.
- Anzeige im Markt und an der Werkbank: Logo, „Taktwerk Rechenmeister 260“, darunter Klasse und Stufe als Plaketten („Mittel“, „Stufe 2“).

### 2. Hersteller

| Logo | Hersteller | Baut | Charakter und Spielwirkung | Slogan |
|---|---|---|---|---|
| ![](logos/taktwerk.svg) | **Taktwerk** | CPUs (Consumer + Enterprise) | Solide Ingenieure. Höchste Kernleistung, sparsam, aber +20 % Preis. | „Im Takt seit gestern.“ |
| ![](logos/silibaer.svg) | **Silibär** | CPUs (Consumer + Enterprise) | Der gemütliche Konkurrent: mehr Kerne fürs Geld, läuft dafür wärmer (+15 % Watt). | „Stark. Warm. Kuschelig.“ |
| ![](logos/platinenfreunde.svg) | **Platinenfreunde** | Consumer-Mainboards | Bastler-Marke, hat für jede Generation ein Brett. | „Gut verbunden.“ |
| ![](logos/grundplatte.svg) | **Grundplatte AG** | Server-Mainboards | Konservativer Familienbetrieb. Alle Boards haben den „Hausmeister-Chip“ (Fernwartung, Regel 8). | „Steht. Seit 1987.“ |
| ![](logos/merkwuerdig.svg) | **Merkwürdig** | RAM | Der Name ist Programm: merkt sich alles. ECC-Riegel heißen „Elefantengedächtnis“. | „Wir vergessen nichts. Fast.“ |
| ![](logos/rotorama.svg) | **Rotorama** | Festplatten (HDD) | Viel Platz für wenig Geld, Enterprise-Serie „Dauerläufer“ hält länger. | „Dreht sich um Ihre Daten.“ |
| ![](logos/blitzbirne.svg) | **Blitzbirne** | SSDs (SATA, NVMe) | Schnell, verschleißt halb so schnell wie HDDs, teurer pro GB. | „Schneller als gedacht.“ |
| ![](logos/saftladen.svg) | **Saftladen** | Billig-Netzteile | Gibt es immer und überall. Verschleiß ×1,5, Wirkungsgrad 75 %. Fiept früh. | „Strom zum kleinen Preis.“ |
| ![](logos/gleichrichter.svg) | **Gleichrichter & Söhne** | Qualitäts-Netzteile | Ab Stufe 2. Teuer, Verschleiß ×0,6, Wirkungsgrad 90–94 %, leise. | „Ruhige Spannung seit Generationen.“ |
| ![](logos/paketbote.svg) | **Paketbote** | Netzwerkkarten | Von 1 Gbit bis 25 Gbit. | „Kommt an. Meistens pünktlich.“ |
| ![](logos/kistenkoenig.svg) | **Kistenkönig** | Tower-Gehäuse | Von der Blechkiste bis zum Big Tower. | „Die Kiste ist der König.“ |
| ![](logos/schrankwand.svg) | **Schrankwand Systems** | Rack-Gehäuse, Komplettserver | Enterprise-OEM. Ihre Leasing-Rückläufer sind das Mid-Game. | „Ordnung muss sein.“ |
| ![](logos/funkloch.svg) | **Funkloch** | Consumer-Router | Billig und überall. Hängt sich ab und zu auf (Regel 10.3). Antennen, die nichts tun. | „Wir haben Empfang. Meistens.“ |
| ![](logos/weichensteller.svg) | **Weichensteller** | Switches (Desktop und 19″) | Die solide Mitte. Ab Stufe 2 „gemanagt“ (Regel 10.4). | „Wir stellen die Weichen.“ |
| ![](logos/knotenpunkt.svg) | **Knotenpunkt AG** | Enterprise-Router und -Switches (19″) | Teuer, laut, unkaputtbar. Redundante Netzteile. | „Alles läuft über uns.“ |

Router und Switch aus dem Start (D-019) werden zu „Funkloch Kistchen 4“ und „Weichensteller Weiche 8“ (Abschnitt Netzwerkgeräte).

Bestehende Teile ordnen sich so ein: Blechkiste 2000 und Schnellwechsler HS4 → Kistenkönig; Bastelbrett B4 → Platinenfreunde; Rechenknecht Q4 → Taktwerk; Gedächtnisstütze → Merkwürdig; Drehscheibe 500 → Rotorama; Volt-O-Mat 300 → Saftladen; Netzflitzer 1G → Paketbote.

### 3. Stufen und Freischaltung

| Stufe | Name | Sockel | RAM | Freischaltung | Bezugsquelle |
|---|---|---|---|---|---|
| 1 | Altmetall | K1 | DDR3 | Start | Bitbasar (gebraucht) |
| 2 | Brauchbar | K2 | DDR4 | Ruf ≥ 20 | Bitbasar; Blechbude neu ab Ruf 30 |
| E1 | Leasing-Rückläufer | S1, 1–2 Sockel | DDR4 ECC-Reg | Ruf ≥ 35 **und** Standort Keller | nur Bitbasar (gebraucht), oft als Komplettserver |
| 3 | Aktuell | K3 | DDR5 | Ruf ≥ 45 | Bitbasar, Blechbude |
| E2 | Rechenzentrum | S2, 1–2 Sockel | DDR5 ECC-Reg | Ruf ≥ 70 **und** Standort Gewerbehalle | Großhandel „Kabelbinder & Co.“ (neu); später auch Bitbasar |

- Stufe 1–3 ersetzt die bisherigen Stufen Alt/Mittel/Neu aus dem [Gebrauchtmarkt](../used-market/design.md) (Regel 6); Sockel, RAM und Ruf-Schwellen bleiben gleich.
- **Seit D-025 sperrt die Freischaltung nichts mehr auf Bitbasar:** Alle Stufen tauchen dort von Anfang an auf, nur seltener und teurer („Neuheit“, Gebrauchtmarkt Regel 11). Die Ruf-Schwelle macht eine Stufe „marktüblich“ (häufiger, normaler Preis) und schaltet Neuware bei Blechbude und Großhandel frei. Standort-Bedingungen gelten nur für den Großhandel.
- **Der Kniff im Mid-Game:** E1 kommt *vor* Stufe 3. Ausgemusterte Firmenserver haben viele Kerne und kosten fast nichts, sind aber laut, heiß und stromhungrig. Stufe 3 ist das Gegenteil: wenige, schnelle, sparsame Kerne. Beides hat seinen Platz.
- Rack-Hardware (Schrankwand, Server-Boards) braucht einen Rack-Platz und den gibt es erst im Keller (Feature „Standorte & Ausbau“). Die Garage bleibt Consumer-Land.

### 4. Kompatibilität
1. Beide CPU-Hersteller nutzen denselben Sockel je Stufe (fiktiver Standard). Pillar 4: Die Entscheidung heißt Taktwerk *oder* Silibär, nicht „passt das?“.
2. Consumer-Boards nehmen nur normalen RAM ihrer Generation, Server-Boards nur ECC-Reg ihrer Generation.
3. Server-Boards passen nur in Rack-Gehäuse (Schrankwand) und in die Großraumkiste GT8.
4. M.2-SSDs brauchen einen M.2-Platz (Boards ab Stufe 2). SAS-Platten und U.2-SSDs brauchen ein Server-Board mit Backplane.
5. Netzteile sind generationsunabhängig (ATX). Ausnahme: redundante Netzteile passen nur in Rack-Gehäuse.

### 5. Kernleistung
Neuer Wert je CPU: **Kernleistung**, bezogen auf einen Kern der Stufe 1 (Rechenknecht Q4 = 1,0). Die **Rechenleistung** eines Servers ist Σ Kerne × Kernleistung. Kunden fordern weiter „Kerne“, gemeint sind Stufe-1-Kerne. Ein Gen-3-Kern mit 2,2 erfüllt also den Bedarf von 2,2 alten Kernen. So wird jedes Upgrade sofort als mehr Kundenplatz spürbar. Das ändert [Kunden](../customers/design.md) Regel 12 (Ist-Last); erst nach Freigabe übernehmen.

### 6. Hersteller-Eigenschaften

| Eigenschaft | Wirkung |
|---|---|
| Preisfaktor | Grundpreis × Faktor (Taktwerk 1,2; Gleichrichter 1,6; Saftladen 0,8; sonst 1,0) |
| Verschleiß-Faktor | Rate aus [Verschleiß](../wear/design.md) × Faktor (Saftladen 1,5; Gleichrichter 0,6; Rotorama Dauerläufer 0,6) |
| Wärme | Silibär +15 % Watt gegenüber den Tabellenwerten (schon eingerechnet) |
| Wirkungsgrad (nur Netzteile) | Strom aus der Steckdose = Last ÷ Wirkungsgrad. Saftladen 75 %, Gleichrichter 90–92 %, Zwillingsstrom 94 %. Der Verlust zählt für Sicherung, Wärme und Stromrechnung ([Strom & Wärme](../power-heat/design.md)). |

### 7. Markt
1. ~~Bitbasar-Inserate kommen aus allen freigeschalteten Stufen.~~ Ersetzt durch [Gebrauchtmarkt](../used-market/design.md) Regel 11: alle Stufen, gewichtet nach Häufigkeit.
2. **Leasing-Rückläufer (E1):** Preis = Grundpreis × 0,2 × Zustand ÷ 100 × Zufall 0,7–1,3. Jeder dritte E1-Eintrag ist ein Komplettserver von Schrankwand (Abschnitt 9); diese folgen seit D-027 den Regeln für Komplettserver ([Gebrauchtmarkt](../used-market/design.md) Regel 13). Beschreibung zum Beispiel „Aus Firmenauflösung. Läuft. Laut.“
3. **Wertverfall:** Wird eine neue Consumer-Stufe marktüblich (Ruf-Schwelle), sinkt der Grundpreis der Stufe davor um 25 % (Verkaufswert ebenfalls).
4. **Blechbude** führt Neuware der Stufen 1–3 zum Listenpreis (Regel 5, Regel 8 im Gebrauchtmarkt). **Großhandel „Kabelbinder & Co.“** (Gewerbehalle, Ruf ≥ 60) führt Neuware E1 und E2, Lieferung 2 Spieltage, dafür Mengenrabatt 10 % ab 5 gleichen Teilen.
5. **Listenpreis und Marktwert (D-027):** Neuware ist deutlich teurer als Gebrauchtes, wie in echt. Jedes Teil hat zwei Preise:
   - **Marktwert** = Grundpreis aus den Tabellen oben. Danach richten sich Bitbasar-Preise (Gebrauchtmarkt Regel 3/11), Verkaufswert (Regel 7) und Wertverfall (Regel 3).
   - **Listenpreis** (UVP) = Marktwert × Listenfaktor der Stufe, auf 5 € gerundet, mindestens der Mindest-Listenpreis der Kategorie. Den Listenpreis zahlt man bei Blechbude und Großhandel; er steht auf dem Hersteller-Datenblatt im Browser als „UVP“.

     | Stufe | Listenfaktor | Beispiel CPU |
     |---|---|---|
     | 1 | × 5 | Rechenknecht Q2: Markt 15 €, Liste 80 €; Q4: 30 € / 150 € |
     | 2 | × 3 | Rechenknecht 240: 70 € / 210 €; Rechenkönig 280: 200 € / 600 € |
     | 3 | × 2 | Rechenknecht 340: 150 € / 300 €; Brummbär 324: 520 € / 1 040 € |
     | E1, E2 | × 1,3 | Dirigent D1-14: 900 € / 1 170 € (E1 gebraucht ist ohnehin Leasing-Ware, Regel 2) |

     | Kategorie | Mindest-Listenpreis |
     |---|---|
     | CPU | 80 € |
     | Mainboard | 70 € |
     | RAM (je Riegel) | 30 € |
     | Platte / SSD | 40 € |
     | Netzteil | 45 € |
     | Gehäuse | 50 € |
     | Netzwerkkarte | 25 € |

   - Herstellerfaktoren (Abschnitt 6) gelten für beide Preise; die Beispiele oben sind ohne Herstellerfaktor gerechnet. Reihenfolge: Marktwert × Herstellerfaktor × Listenfaktor, runden, dann Mindestpreis. Hersteller-Bausätze bei der Blechbude kosten die Summe der Listenpreise.
   - Folge: Gebraucht kostet ein Stufe-1-Teil etwa ein Fünftel des Neupreises, Stufe 3 etwa die Hälfte. Neuware lohnt sich nur für die neueste Stufe oder wenn man es eilig hat (Blitzbote) und keine Lust auf „ungetestet“.

### 8. Enterprise-Eigenschaften
1. **ECC-RAM:** Ein defekter ECC-Riegel löst keine Neustarts aus (Verschleiß Regel 4), sondern nur eine Warnung im Monitoring. Er muss trotzdem getauscht werden.
2. **Hausmeister-Chip (Fernwartung):** Server mit Grundplatte-Board lassen sich per Konsole (`ipmi power on|off|reset <server>`) ein-, aus- und neu starten, ohne hinzulaufen. Pillar 3: Die Konsole lohnt sich.
3. **Redundante Netzteile:** Fällt ein Modul aus, läuft der Server weiter. Es gibt eine Warnung und ein Piepen, bis das Modul getauscht ist (Hot-Swap, Server bleibt an).
4. **Lautstärke:** Rack-Server sind laut. Jeder eingeschaltete Rack-Server zählt +1 zum Lärm-Pegel. Ab 4 beschwert sich im Keller der Nachbar (späteres Feature „Ereignisse“). Lüfter-Sound skaliert mit.
5. **Hot-Swap-Schächte** haben alle Rack-Gehäuse (Platten tauschen bei laufendem Server, Server-Zusammenbau Regel 3).

### 9. Fortschritt in einem typischen Spiel

| Phase | Ruf / Standort | Typischer Server | Woran man merkt, dass es weitergeht |
|---|---|---|---|
| Start | 10, Garage | Blechkiste, Rechenknecht Q4, 16 GB DDR3, 2 × 500 GB, Volt-O-Mat 300 | Lena zahlt die ersten 12 € |
| Früh | 20–30, Garage | Rechenmeister 260 oder Brummbär 208, 32 GB DDR4, SSD, Ruhepol 550 | Sicherung fliegt seltener, mehr Kunden pro Server |
| Mitte | 35–45, Keller | Leasing-Flunder 1U mit 2 × Dirigent D1-14, 64 GB ECC (gebraucht, ~300 €) | Plötzlich 28 Kerne für einen Apfel und ein Ei, aber der Keller dröhnt |
| Mitte+ | 45–60, Keller | Rechenkönig 380 im Schnellwechsler HS4 | Stromrechnung sinkt, Game-Server-Kunden lieben die Kernleistung |
| Spät | 70+, Gewerbehalle | Doppeldecker 2U mit 2 × Höhlenbär H2-96, 512 GB ECC, Flutlicht-NVMe, Zwillingsstrom | Großkunden-Cluster, Fernwartung, keine Wege mehr |

### 10. Netzwerkgeräte (D-029)
1. **Router und Switches sind Geräte mit Hersteller, Modell und Stufe** wie alle Teile (Abschnitt 1). Sie unterscheiden sich in Ports, Watt, Lautstärke, Verschleiß, Bauform und Preis. Tabelle: Katalog, Abschnitt „Netzwerkgeräte“.
2. **Bauform:** *Desktop* (kleines Kästchen, steht auf Tisch, Regal oder Boden) oder *19″* (flach, 1 HE: 0,44 × 0,044 × 0,30 m, mit Rack-Ohren). 19″-Geräte gibt es ab Stufe 2. Sie laufen auch ohne Rack: In der Garage liegen sie flach im Regal, auf dem Tisch oder in einem Stapel (Zusammenbau Regel 15). Das Rack (Feature „Standorte & Ausbau“) ordnet sie später nur in Höheneinheiten ein, die Funktion ist gleich (Pillar 4). Kalle beim ersten 19″-Gerät ohne Rack: „Das gehört in einen Schrank. Aber gut, ich hab meins auch auf dem Klo stehen.“
3. **Funkloch-Router hängen sich auf:** Im Schnitt einmal pro Spielwoche hängt ein Funkloch-Router, bis man ihn aus- und einschaltet (E am Gerät → „Neu starten“). Alle Server dahinter sind solange offline; der Wachhund meldet „Router antwortet nicht“. Knotenpunkt-Router tun das nie.
4. **Gemanagte Switches** (Weichensteller ab „Stellwerk“, alle Knotenpunkt): zeigen im Wachhund je Port, ob ein Kabel steckt und Verkehr fließt, und lassen sich per Konsole abfragen (`switch status <name>`). Ungemanagte Switches sind stumm. Gemanagte Switches und alle Router haben eine Weboberfläche und eine eigene Konsole ([Netzwerk-Verwaltung](../network-admin/design.md), D-030). Bandbreite und VLANs zählen erst mit „Netzwerk & Racks“ (M3+); bis dahin ist die Geschwindigkeit (1G/10G/25G) nur eine Angabe.
5. **Verschleiß:** Netzwerkgeräte altern wie Netzteile ([Verschleiß](../wear/design.md)), nur halb so schnell. Ein defekter Switch oder Router nimmt alle Geräte dahinter vom Netz, ein Port kann einzeln ausfallen (rote Port-LED). Beim täglichen Ausfallwürfel (Verschleiß Regel 3) trifft ein Treffer zu 50 % nur einen Port [ASSUMPTION]; der Wachhund meldet tote Ports nur bei gemanagten Switches.
7. **Internet-Dose:** Der Router steckt an der Internet-Dose der Garage (ein Platz). Wer einen neuen Router kauft, zieht den alten ab und steckt den neuen ein; nur der eingesteckte Router bringt Netz. Router und Switches haben Kurznamen für Konsole und Wachhund (`router1`, `switch1` …).
6. **Kaufen:** Netzwerkgeräte sind auf Bitbasar eine eigene Kategorie „Netzwerk“ mit allen Regeln für Einzelteile (Zustand, Verkäufer-Sterne, ungetestet, Auktionen, Häufigkeit nach Stufe), ca. 10 % der Inserate. Blechbude führt Stufe 1–3 zum Listenpreis (Regel 7.5), Großhandel E1/E2. Komplettserver (Gebrauchtmarkt Regel 13) enthalten keine Netzwerkgeräte, aber Firmenauflösungen bieten manchmal „Switch + Router im Paket“.

## Katalog
Grundpreis = **Marktwert** in € (Basis für Bitbasar und Verkaufen, siehe Abschnitt 7 Regel 5). Der **Listenpreis** (Neupreis beim Händler) liegt deutlich darüber und wird nach Regel 5 daraus berechnet. Watt = unter Last. LP = Leistungspunkte (Kerne × Kernleistung). Alle Werte `[ANNAHME]`.

### CPUs

| Stufe | Hersteller | Modell | Klasse | Kerne | Kernleistung | LP | Watt | Grundpreis |
|---|---|---|---|---|---|---|---|---|
| 1 | Taktwerk | Rechenknecht Q2 | Einstieg | 2 | 1,0 | 2 | 65 | 15 |
| 1 | Taktwerk | **Rechenknecht Q4** (Start) | Mittel | 4 | 1,0 | 4 | 95 | 30 |
| 1 | Taktwerk | Rechenmeister Q6 | Oberklasse | 6 | 1,1 | 6,6 | 130 | 60 |
| 1 | Silibär | Brummbär 4 | Einstieg | 4 | 0,8 | 3,2 | 110 | 20 |
| 1 | Silibär | Brummbär 6 | Mittel | 6 | 0,8 | 4,8 | 125 | 35 |
| 1 | Silibär | Brummbär 8 | Oberklasse | 8 | 0,85 | 6,8 | 160 | 55 |
| 2 | Taktwerk | Rechenknecht 240 | Einstieg | 4 | 1,5 | 6 | 65 | 70 |
| 2 | Taktwerk | Rechenmeister 260 | Mittel | 6 | 1,6 | 9,6 | 80 | 120 |
| 2 | Taktwerk | Rechenkönig 280 | Oberklasse | 8 | 1,7 | 13,6 | 105 | 200 |
| 2 | Silibär | Brummbär 206 | Einstieg | 6 | 1,3 | 7,8 | 95 | 85 |
| 2 | Silibär | Brummbär 208 | Mittel | 8 | 1,35 | 10,8 | 105 | 130 |
| 2 | Silibär | Brummbär 212 | Oberklasse | 12 | 1,4 | 16,8 | 140 | 220 |
| 3 | Taktwerk | Rechenknecht 340 | Einstieg | 6 | 2,2 | 13,2 | 65 | 150 |
| 3 | Taktwerk | Rechenmeister 360 | Mittel | 12 | 2,4 | 28,8 | 95 | 280 |
| 3 | Taktwerk | Rechenkönig 380 | Oberklasse | 16 | 2,6 | 41,6 | 125 | 480 |
| 3 | Silibär | Brummbär 308 | Einstieg | 8 | 2,0 | 16 | 90 | 170 |
| 3 | Silibär | Brummbär 316 | Mittel | 16 | 2,1 | 33,6 | 140 | 320 |
| 3 | Silibär | Brummbär 324 | Oberklasse | 24 | 2,2 | 52,8 | 170 | 520 |
| E1 | Taktwerk | Dirigent D1-8 | Effizienz | 8 | 1,3 | 10,4 | 85 | 400 |
| E1 | Taktwerk | Dirigent D1-14 | Standard | 14 | 1,3 | 18,2 | 120 | 900 |
| E1 | Taktwerk | Dirigent D1-22 | Spitze | 22 | 1,25 | 27,5 | 145 | 1 800 |
| E1 | Silibär | Höhlenbär H1-16 | Effizienz | 16 | 1,15 | 18,4 | 155 | 700 |
| E1 | Silibär | Höhlenbär H1-24 | Standard | 24 | 1,15 | 27,6 | 180 | 1 300 |
| E1 | Silibär | Höhlenbär H1-32 | Spitze | 32 | 1,1 | 35,2 | 200 | 2 200 |
| E2 | Taktwerk | Dirigent D2-16 | Effizienz | 16 | 2,3 | 36,8 | 150 | 1 200 |
| E2 | Taktwerk | Dirigent D2-32 | Standard | 32 | 2,3 | 73,6 | 250 | 2 800 |
| E2 | Taktwerk | Dirigent D2-64 | Spitze | 64 | 2,2 | 140,8 | 350 | 6 500 |
| E2 | Silibär | Höhlenbär H2-48 | Effizienz | 48 | 2,0 | 96 | 280 | 3 200 |
| E2 | Silibär | Höhlenbär H2-96 | Standard | 96 | 2,0 | 192 | 360 | 7 200 |
| E2 | Silibär | Höhlenbär H2-128 | Spitze | 128 | 1,9 | 243,2 | 400 | 11 000 |

Namensschema: Stufe 1 hieß noch nach Kernen („Q4“), ab Stufe 2 gilt `<Stufe><Klasse>` bei Taktwerk (2**6**0 = Mittel) und `<Stufe><Kerne>` bei Silibär (2**08** = 8 Kerne). Enterprise: `D` = Dirigent, `H` = Höhlenbär, Ziffer = Stufe, danach Kerne. Leistung pro Watt steigt von 0,04 LP/W (Q4) auf 0,33 LP/W (Rechenkönig 380) und 0,61 LP/W (Höhlenbär H2-128): In der Garage mit 3000-W-Sicherung ist das der wichtigste Grund aufzurüsten.

### Mainboards

| Stufe | Hersteller | Modell | Sockel × Anzahl | RAM-Slots | Besonderes | Grundpreis |
|---|---|---|---|---|---|---|
| 1 | Platinenfreunde | Bastelbrett B2 Mini | K1 × 1 | 2 | – | 25 |
| 1 | Platinenfreunde | **Bastelbrett B4** (Start) | K1 × 1 | 4 | 1 Erweiterungsslot | 40 |
| 2 | Platinenfreunde | Werkbank W4 | K2 × 1 | 4 | 1 × M.2 | 90 |
| 2 | Platinenfreunde | Werkbank W4 Pro | K2 × 1 | 4 | 2 × M.2, 2,5 Gbit onboard | 140 |
| 3 | Platinenfreunde | Meisterstück M4 | K3 × 1 | 4 | 2 × M.2, 2,5 Gbit | 180 |
| 3 | Platinenfreunde | Meisterstück M4 Pro | K3 × 1 | 4 | 3 × M.2, 10 Gbit onboard | 280 |
| E1 | Grundplatte AG | Fundament F1 Mono | S1 × 1 | 8 | Hausmeister-Chip, SAS | 350 |
| E1 | Grundplatte AG | Fundament F1 | S1 × 2 | 16 | Hausmeister-Chip, SAS | 600 |
| E2 | Grundplatte AG | Fundament F2 Mono | S2 × 1 | 12 | Hausmeister-Chip, SAS, U.2 | 900 |
| E2 | Grundplatte AG | Fundament F2 | S2 × 2 | 24 | Hausmeister-Chip, SAS, U.2 | 1 500 |

### RAM (Merkwürdig)

| Stufe | Serie | Typ | Größen (GB) | Grundpreis je Größe |
|---|---|---|---|---|
| 1 | **Gedächtnisstütze** (Start: 4 GB) | DDR3 | 2 / 4 / 8 | 4 / 8 / 18 |
| 2 | Eselsbrücke | DDR4 | 8 / 16 / 32 | 20 / 38 / 75 |
| 3 | Spickzettel | DDR5 | 16 / 32 / 64 | 45 / 85 / 170 |
| E1 | Elefantengedächtnis | DDR4 ECC-Reg | 16 / 32 / 64 | 60 / 110 / 220 |
| E2 | Elefantengedächtnis+ | DDR5 ECC-Reg | 32 / 64 / 128 | 160 / 300 / 600 |

### Speicher

| Stufe | Hersteller | Modell | Art | Größe | Anschluss | Grundpreis |
|---|---|---|---|---|---|---|
| 1 | Rotorama | **Drehscheibe 500** (Start) | HDD | 500 GB | SATA | 15 |
| 1 | Blitzbirne | Blitzbirne 120 | SSD | 120 GB | SATA | 25 |
| 2 | Rotorama | Drehscheibe 2000 | HDD | 2 TB | SATA | 45 |
| 2 | Blitzbirne | Blitzbirne 1000 | SSD | 1 TB | SATA | 70 |
| 2 | Blitzbirne | Turbobirne 1000 | SSD | 1 TB | M.2 NVMe | 90 |
| 3 | Rotorama | Drehscheibe 8000 | HDD | 8 TB | SATA | 140 |
| 3 | Blitzbirne | Turbobirne 4000 | SSD | 4 TB | M.2 NVMe | 260 |
| E1 | Rotorama | Dauerläufer 12T | HDD, Verschleiß ×0,6 | 12 TB | SAS | 250 |
| E2 | Rotorama | Dauerläufer 24T | HDD, Verschleiß ×0,6 | 24 TB | SAS | 480 |
| E2 | Blitzbirne | Flutlicht 7.68T | SSD | 7,68 TB | U.2 NVMe | 900 |

### Netzteile

| Stufe | Hersteller | Modell | Leistung | Wirkungsgrad | Besonderes | Grundpreis |
|---|---|---|---|---|---|---|
| 1 | Saftladen | **Volt-O-Mat 300** (Start) | 300 W | 75 % | Verschleiß ×1,5 | 20 |
| 1 | Saftladen | Volt-O-Mat 450 | 450 W | 75 % | Verschleiß ×1,5 | 30 |
| 2 | Saftladen | Volt-O-Mat 650 | 650 W | 75 % | Verschleiß ×1,5 | 45 |
| 2 | Gleichrichter & Söhne | Ruhepol 550 | 550 W | 90 % | Verschleiß ×0,6, leise | 85 |
| 3 | Gleichrichter & Söhne | Ruhepol 850 | 850 W | 92 % | Verschleiß ×0,6, leise | 130 |
| E1 | Gleichrichter & Söhne | Zwillingsstrom 800R | 2 × 800 W | 94 % | redundant, Rack | 350 |
| E2 | Gleichrichter & Söhne | Zwillingsstrom 1600R | 2 × 1600 W | 94 % | redundant, Rack | 700 |

### Netzwerkkarten (Paketbote)

| Stufe | Modell | Ports | Grundpreis |
|---|---|---|---|
| 1 | **Netzflitzer 1G** | 1 × 1 Gbit | 15 |
| 2 | Netzflitzer 2×1G | 2 × 1 Gbit | 30 |
| 2 | Glasfaserflitzer 10G | 1 × 10 Gbit (SFP+) | 90 |
| E2 | Lichtblitz 25G | 2 × 25 Gbit | 300 |

Bandbreite zählt erst mit dem Feature „Netzwerk & Racks“. Bis dahin sind NICs vor allem Voraussetzung für Kunden mit Bandbreiten-Bedarf.

### Netzwerkgeräte (D-029)

Watt = Dauerverbrauch. Lautstärke: still / leise / laut / sehr laut (laut und mehr zählt zum Lärm-Pegel wie Rack-Server, Abschnitt 8). Alle Werte `[ANNAHME]`.

| Stufe | Hersteller | Modell | Art | Bauform | Ports | Besonderes | Watt | Lautstärke | Grundpreis |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Funkloch | **Kistchen 4** (Start) | Router | Desktop | 4 × 1G | hängt sich auf | 8 | still | 15 |
| 1 | Funkloch | Kistchen 4 Plus | Router | Desktop | 4 × 1G | drei Antennen, hängt sich auf | 12 | still | 25 |
| 2 | Funkloch | Turm 8 | Router | Desktop | 8 × 1G | hängt sich halb so oft auf | 15 | still | 60 |
| 3 | Knotenpunkt | Kantenrouter K1 | Router | 19″ 1 HE | 8 × 1G + 2 × 10G | hängt nie | 40 | leise | 250 |
| E1 | Knotenpunkt | Kantenrouter K2 | Router | 19″ 1 HE | 8 × 10G | redundante Netzteile | 80 | laut | 600 |
| 1 | Weichensteller | Weiche 5 | Switch | Desktop | 5 × 1G | – | 4 | still | 10 |
| 1 | Weichensteller | **Weiche 8** (Start) | Switch | Desktop | 8 × 1G | – | 6 | still | 15 |
| 2 | Weichensteller | Weiche 16 | Switch | Desktop | 16 × 1G | – | 12 | still | 40 |
| 2 | Weichensteller | Stellwerk 24 | Switch | 19″ 1 HE | 24 × 1G | gemanagt | 25 | leise | 90 |
| 3 | Weichensteller | Stellwerk 48 | Switch | 19″ 1 HE | 48 × 1G + 4 × 10G | gemanagt | 45 | laut | 180 |
| E1 | Knotenpunkt | Kernweiche 48X | Switch | 19″ 1 HE | 48 × 10G | gemanagt, redundante Netzteile | 120 | sehr laut | 900 |
| E2 | Knotenpunkt | Kernweiche 32Q | Switch | 19″ 1 HE | 32 × 25G | gemanagt, redundante Netzteile | 250 | sehr laut | 2 500 |

### Gehäuse

| Stufe | Hersteller | Modell | Form | Board | Schächte | Besonderes | Grundpreis |
|---|---|---|---|---|---|---|---|
| 1 | Kistenkönig | **Blechkiste 2000** (Start) | Midi-Tower | ATX | 2 | – | 25 |
| 2 | Kistenkönig | Schnellwechsler HS4 | Midi-Tower | ATX | 4 Hot-Swap | – | 90 |
| 3 | Kistenkönig | Großraumkiste GT8 | Big Tower | ATX, Server-Board | 8 | einziges Tower für Server-Boards | 140 |
| E1 | Schrankwand | Flunder 1U | Rack 1 HE | Server-Board | 4 Hot-Swap | laut | 250 |
| E1 | Schrankwand | Doppeldecker 2U | Rack 2 HE | Server-Board | 12 Hot-Swap | – | 450 |
| E2 | Schrankwand | Speicherhai 4U | Rack 4 HE | Server-Board | 36 Hot-Swap | Speicher-Spezialist | 900 |

**Komplettserver (Leasing-Rückläufer, nur Bitbasar):**

| Modell | Inhalt | typischer Preis |
|---|---|---|
| Flunder 1U „aus Firmenauflösung“ | 2 × Dirigent D1-14, 64 GB Elefantengedächtnis, 2 × Dauerläufer 12T, Zwillingsstrom 800R | 250–450 € |
| Doppeldecker 2U „Leasing-Rückläufer“ | 2 × Höhlenbär H1-24, 128 GB, 4 × Dauerläufer 12T, Zwillingsstrom 800R | 400–700 € |

## Numbers

| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Freischaltung Stufe 2 / E1 / 3 / E2 | Ruf 20 / 35 + Keller / 45 / 70 + Gewerbehalle | – | Kommt E1 zu früh und macht Stufe 3 überflüssig? |
| Anteil neueste Stufe im Bitbasar | 50 | % | |
| Leasing-Preisfaktor E1 | 0,2 | × Grundpreis | Zu billig? Ziel: E1-Server ≈ Preis eines Stufe-2-Servers |
| Wertverfall alte Stufe | 25 | % | |
| Preisfaktor Taktwerk / Gleichrichter / Saftladen | 1,2 / 1,6 / 0,8 | × | |
| Listenfaktor Stufe 1 / 2 / 3 / E1–E2 (D-027) | 5 / 3 / 2 / 1,3 [ASSUMPTION] | × Marktwert | Wirkt Neuware absurd teuer? Kauft überhaupt jemand bei der Blechbude? |
| Mindest-Listenpreis CPU / Board / RAM / Platte / Netzteil / Gehäuse / NIC | 80 / 70 / 30 / 40 / 45 / 50 / 25 [ASSUMPTION] | € | |
| Silibär Mehrverbrauch | +15 | % Watt | |
| Wirkungsgrad Saftladen / Gleichrichter / Zwillingsstrom | 75 / 90–92 / 94 | % | Merkt man den Unterschied auf der Stromrechnung? |
| Lärm-Grenze Nachbar | 4 | Rack-Server gleichzeitig an | |
| Funkloch hängt sich auf (Kistchen / Turm) | 1 / 0,5 [ASSUMPTION] | pro Spielwoche | Nervt es oder macht es Spaß? |
| Verschleiß Netzwerkgeräte | 0,5 [ASSUMPTION] | × Netzteil-Rate | |
| Anteil Netzwerk-Inserate auf Bitbasar | 10 [ASSUMPTION] | % | |
| davon „Switch + Router im Paket“ | 20 [ASSUMPTION] | % | |
| Ausfall trifft nur einen Port | 50 [ASSUMPTION] | % der Ausfälle | |
| Großhandel Lieferzeit / Mengenrabatt | 2 Tage / 10 % ab 5 Stück | – | |

## Edge cases
- Spielstand mit alten Teilen ohne Hersteller (vor diesem Feature): Beim Laden bekommen bekannte Namen ihren Hersteller nach der Zuordnung in Abschnitt 2. Werte bleiben gleich.
- Server-Board gekauft, aber noch kein Keller: Teil liegt im Lager; die Werkbank sagt „Braucht ein Rack-Gehäuse oder die Großraumkiste GT8.“
- Gemischte CPUs auf einem 2-Sockel-Board: nicht erlaubt (beide gleich). Hinweis „Die beiden müssen gleich sein. Wie Socken.“
- ECC-RAM in Consumer-Board: passt nicht (Regel 4.2). Hinweis „Zu vornehm für dieses Brett.“
- Redundantes Netzteil, beide Module defekt: Server geht aus wie bei einem normalen Netzteil-Ausfall.

## Open questions
- **Kernleistung (Regel 5):** Ändert die Kunden-Regel 12. Übernehmen oder nur als Anzeige?
- **Wirkungsgrad (Regel 6):** Ändert die Strom-Regel 1. Übernehmen oder vereinfachen?
- **Logos an den 3D-Modellen:** [MODELLE.md](../../MODELLE.md) erlaubt Texturen nur für drei Ausnahmen. Logos als kleine Decal-Textur (≤ 256 px) erlauben, oder als Geometrie, oder nur in der UI?
- **Neue 3D-Modelle Netzwerk (D-029):** siehe [MODELLE.md](../../MODELLE.md) Modell 33.
- **Neue 3D-Modelle:** Rack (19"), Flunder 1U, Doppeldecker 2U, Speicherhai 4U, Server-Board, Großraumkiste GT8, M.2-SSD, SATA-SSD, SFP-Netzwerkkarte, redundantes Netzteil-Modul. Varianten bestehender Teile (andere Hersteller) zunächst nur über Farbe und Aufkleber.
- Brauchen Grafikkarten (GPU-Server für „KI-Kunden“) einen eigenen Hersteller? Später, mit dem Feature „Spezialisierung“.

## History
- 2026-12-09: designed (Hersteller, Logos, Stufen 1–3 und E1–E2, Katalog).
- 2026-12-09: Listenpreis (UVP) getrennt vom Marktwert, Listenfaktor je Stufe und Mindestpreise je Kategorie (D-027).
- 2026-12-09: Netzwerkgeräte mit Herstellern Funkloch, Weichensteller, Knotenpunkt; Desktop- und 19″-Modelle, alle im Gebrauchtmarkt (D-029).
- 2026-12-09: Listenpreis für alle Teile gebaut (Phase 23): Blechbude, Bausätze und Datenblatt-UVP. Abweichung: Herstellerfaktoren (Abschnitt 6) gibt es im Code noch nicht; der Listenpreis rechnet direkt mit dem Marktwert aus dem Katalog.
- 2026-12-09: Netzwerkgeräte gebaut (Phase 24): Internet-Dose (Regel 10.7), Port-Ausfall und Paket-Anteil als Annahmen. Listenpreis gilt im Code vorerst nur für Netzwerkgeräte (übrige Teile mit Phase 23).
