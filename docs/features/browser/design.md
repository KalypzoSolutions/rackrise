# Browser „Surfbrett“ und Webseiten

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Auf dem [Admin-PC](../admin-desktop/design.md) läuft ein eigener Browser mit einem kleinen, erfundenen Internet. Bitbasar, Blechbude, Bank und Jobbörse sind keine eigenen Programme mehr, sondern Webseiten mit Adressen, Links und Unterseiten (D-014). Es gibt kein echtes Internet: Alle Seiten baut das Spiel aus den Daten der Simulation.

## Rules
1. **Browser:** Tabs, Adresszeile, Zurück/Vor/Neu laden, Lesezeichenleiste, Verlauf, Startseite. Adressen kann man eintippen. Strg+T, Strg+W, Strg+L, Strg+Tab und Alt+Pfeil funktionieren wie gewohnt.
2. **Seiten-Adressen** haben die erfundene Endung `.gx`. Startumfang:

   | Adresse | Seite | Inhalt |
   |---|---|---|
   | `findefix.gx` | Suchmaschine, Startseite | Suchfeld; findet alle Seiten und Bitbasar-Inserate |
   | `bitbasar.gx` | [Gebrauchtmarkt](../used-market/design.md) | Kleinanzeigen, siehe Gebrauchtmarkt Regel 9 |
   | `blechbude.gx` | Händler (Ruf ≥ 30) | Shop mit Kategorien, Warenkorb und Kasse |
   | `sparschwein.gx` | Bank | Kontostand, Umsätze, Tagesabrechnungen, Wochenberichte, Dispo, Kredite ([Bank](../bank/design.md), D-031) |
   | `nebenher.gx` | Jobbörse | [Nebenjobs](../side-jobs/design.md) |
   | Hersteller-Seiten, z. B. `taktwerk.gx` | [Hardware-Katalog](../hardware-catalog/design.md) | Datenblätter mit Sockel, RAM-Typ und Watt; hilft beim Kompatibilität-Prüfen |
   | `nerdpedia.gx` | Lexikon | Erklärt Konsolen-Befehle, RAID und Begriffe; Hilfe ohne Handbuch (Pillar 4) |
   | `wetter.gx` | Wetter | 3-Tage-Vorhersage; kündigt Hitzewellen an ([Strom & Wärme](../power-heat/design.md)) |
   | eigene Firmenseite | Firmen-Homepage | Zeigt Firmenname, Ruf und Angebot; später Ausbau als Werbung |

3. **Unbekannte Adresse:** Witzige 404-Seite („Dieses Internet gibt es nicht. Noch nicht.“). Ein paar versteckte Spaßseiten (z. B. `istesdns.gx` zeigt nur „Ja.“) gehören zu den [Eastereggs](../easter-eggs/design.md).
3a. **Lokale Adressen** (D-030): `http://192.168.178.x` und Namen aus dem eigenen DNS (`*.lan`, Kunden-Domains) öffnen die Weboberflächen von Router, Switch und Schaltzentrale bzw. die Seite des Kunden ([Netzwerk-Verwaltung](../network-admin/design.md)). Nur mit Kabel am Admin-PC.
4. **Laden:** Jede Seite lädt kurz mit Fortschrittsbalken (siehe Numbers), damit es sich nach Internet anfühlt. Ohne Netz (Router aus, Stromausfall) kommt die Seite „Keine Verbindung. Hast du es schon aus- und wieder eingeschaltet?“
5. **Verknüpfungen ins Spiel:** Links können Spielaktionen auslösen, z. B. „In den Warenkorb“, „Preisvorschlag senden“, „Job annehmen“. Die Regeln dahinter stehen in den Feature-Notizen der jeweiligen Seite, der Browser ist nur die Oberfläche.
6. **Lesezeichen** sind zum Start: Findefix, Bitbasar, Sparschwein, Nerdpedia. Eigene Lesezeichen werden mit dem Spielstand gespeichert.
7. **Look:** Jede Seite hat ein eigenes, erkennbares Design im Comic-Stil (D-008): Bitbasar bunt und vollgestopft, Bank steif und blau, Nerdpedia schlicht. Keine echten Seiten nachbauen, keine echten Logos (D-003).

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Ladezeit pro Seite | 0,3 [ASSUMPTION] | s | Charmant oder nervig? |
| Max. Tabs | 8 [ASSUMPTION] | Stück | |
| Verlauf | 50 | Einträge | |
| Werkzeug in der Blechbude | ohne Ruf-Grenze [ASSUMPTION] | — | Teile weiter erst ab Ruf 30 |

## Edge cases
- Seite ist offen, während sich der Inhalt ändert (neuer Tag, Inserat verkauft): Beim nächsten Klick erscheint der Hinweis „Diese Seite ist veraltet“ und lädt neu.
- Browser-Fenster ist herausgelöst ([Admin-PC](../admin-desktop/design.md) Regel 3): funktioniert genauso.
- Kein Geld oder Konto gesperrt: Kaufknöpfe sind ausgegraut, mit Hinweis auf `sparschwein.gx`.

## History
- 2026-12-09: designed (D-014).
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
- 2026-12-09: Lokale Adressen für Weboberflächen (Regel 3a, D-030).
