# Steuerung

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) („Steuerung“, D-024) · [UI-ICONS](../../UI-ICONS.md) 2.2, 2.3

Intuitiv und mausfreundlich: Man soll ohne Anleitung erraten können, was ein Klick tut, und alles Wichtige allein mit den Maustasten schaffen. Die Tastatur bleibt für Laufen, Tippen in der Konsole und als Abkürzung; jede Taste hat einen Maus-Weg.

## Rules
1. **Aktionen statt fester Tasten.** Alle Tasten sind Aktionen der Godot Input Map (`game/scripts/Controls.cs`). Einstellungen › Steuerung zeigt jede Aktion mit ihrer Taste und ihrem Maus-Weg; Klick auf die Taste, dann die neue drücken (Esc bricht ab). „Standardbelegung“ setzt alles zurück. Die Belegung liegt in `user://settings.cfg` (gehört zum Rechner, nicht zum Spielstand).
2. **Linksklick = machen** (im Gehen): benutzt das Objekt unter dem Fadenkreuz (wie E), steckt ein Kabel aus der Hand ein und stellt Getragenes auf einen freien Platz (wie G). Was man anklicken kann, bekommt einen gelben Umriss um seine Kiste; der Hinweis unten zeigt das Maussymbol.
3. **Rechtsklick = was geht hier?** Kurzer Rechtsklick öffnet in der Bildmitte ein Kreismenü:
   - am Objekt: Benutzen (Text wie im Hinweis), bei Servern Aufheben, Aufschrauben, Infos; bei Geräten Aufheben, Infos
   - beim Tragen: dazu Abstellen, nach links/rechts drehen
   - ins Leere: Laptop (wenn vorhanden), Speichern, Einstellungen, Pause
   - mit Kabel in der Hand: kein Menü, das Kabel fällt (abbrechen)
   Klick wählt; Rechtsklick, Esc, Maus 4 oder Klick daneben schließt. In der Nahansicht bleibt Rechts halten = Umschauen.
4. **Mausrad** dreht Getragenes in 15°-Schritten, zoomt in der Nahansicht, scrollt Listen.
5. **Daumentasten:** Maus 4 = zurück überall: Pausemenü eine Seite zurück, Dialog oder Nahansicht schließen, am PC im Browser/„Dateien“ eine Seite zurück, sonst aufstehen. Maus 5 = vor (Browser).
6. **Klick-zum-Laufen:** Doppelklick auf den Boden läuft dorthin, Doppelklick auf ein Objekt läuft bis kurz davor. Gerade Linie ohne Wegsuche; WASD, ein Hindernis (0,4 s kaum Bewegung) oder Ankommen beendet es.
7. **Ziehen mit Rückmeldung:** Teil aus dem Lager ziehen: passt es, leuchten die Plätze grün und die Karte am Mauszeiger ist grün; passt es nicht, ist die Karte rot mit dem Grund (gleiche Prüfung wie beim Einbauen, `Server.CanInstall`). Kabel: der Hinweis nennt den Grund, wenn kein Platz frei ist. Warenkorb: „Passt zu“ prüft vor dem Kauf ([Gebrauchtmarkt](../used-market/design.md)).
8. **Hinweise:** „Hinweise mit Maussymbolen“ (Standard an) zeigt in Hinweiszeile und Tastenleiste Maussymbole, wo es einen Maus-Weg gibt; aus = die belegten Tasten. Fließtext sagt dann „Linksklick“ statt „E“.

## Bestandsaufnahme (Taste → Maus-Weg)
| Bereich | Aktion | Taste (Standard) | Maus-Weg |
|---|---|---|---|
| Gehen | Laufen | W A S D | Doppelklick auf den Boden (Regel 6) |
| Gehen | Umschauen | Maus | Maus |
| Gehen | Benutzen, Kabel einstecken | E | Linksklick |
| Gehen | Abstellen, Kabel fallen lassen | G | Linksklick ins Leere / Rechtsklick (Kabel) |
| Gehen | Getragenes drehen | – | Mausrad, Kreismenü |
| Gehen | Laptop | L | Kreismenü ins Leere |
| Gehen | Zum Admin-PC laufen und hinsetzen | T | Doppelklick auf den PC |
| Gehen | Sprinten (halten, 4,5 statt 2,5 m/s) | Umschalt | – |
| Gehen | Springen | Leertaste | – |
| Gehen | Schleichen (halten, 1,2 m/s, Blick tiefer) | Strg | – |
| überall | Pause, zurück | Esc | Kreismenü „Pause“, Maus 4 |
| Nahansicht | Umschauen | – | Rechts halten |
| Nahansicht | Zoomen | – | Mausrad |
| Nahansicht | Verschieben | Leertaste halten | Mitte halten |
| Nahansicht | Server drehen / kippen | A D / W S | Knöpfe ⟲ ⟳ „Kippen“ |
| Nahansicht | Frei drehen | Q E halten | Rechts halten (Kamera statt Server) |
| Nahansicht | Ansicht zurücksetzen | R | Doppelklick ins Leere, Knopf |
| Nahansicht | Nächster Schritt | Tab | Knopf „Weiter“ |
| Nahansicht | Lösen statt festmachen | L | Schalter |
| Nahansicht | Sichtprüfung | F | Knopf „Prüfen“ |
| Nahansicht | Tastenleiste aus | H | – (nur Anzeige) |
| Nahansicht | Verlassen | Esc | Maus 4 |
| Admin-PC | Aufstehen | Esc halten | Startmenü „Aufstehen“, Maus 4 |
| Admin-PC | Startmenü, Fenster wechseln | Super, Alt+Tab | Startknopf, Taskleiste |
| Admin-PC | Serverliste, Konsole, Briefkasten, Wachhund | F1, F2, F3, F4 | Symbole, Taskleiste |
| Konsole | Ergänzen | Tab (mehrere Treffer: gemeinsamer Anfang, Liste darunter) | – |
| Konsole | Tippen | Tastatur | Klick-Wege in Serverliste und Wachhund (D-002) |

## Numbers
| Name | Value | Unit | Note |
|---|---|---|---|
| Klick-zum-Laufen, Reichweite | 25 [ASSUMPTION] | m | |
| Halt vor einem Objekt | 1,0 [ASSUMPTION] | m | |
| Aufgeben, wenn festgefahren | 0,4 [ASSUMPTION] | s | unter 30 % der Laufgeschwindigkeit |
| Kreismenü, Radius | 150 (ab 7 Einträgen 190) [ASSUMPTION] | px | |
| Drehen beim Tragen | 15 | ° | wie [Zusammenbau](../server-assembly/design.md) |

## Edge cases
- Mehrere Aktionen auf derselben Taste (W gehen / W kippen in der Nahansicht) sind gewollt: es gilt nur die Aktion des offenen Bereichs.
- Tasten, die das Betriebssystem abfängt (Super+D, Alt+F4), lassen sich belegen, kommen aber evtl. nie an.

## Open questions
- Ein Durchlauf bis zum ersten bezahlten Server nur mit Maus (außer Konsoleneingabe) ist noch nicht gespielt (Phase 20).
- Mausknöpfe (Maus 4/5, Mitte) selbst neu belegen: noch nicht, nur Tasten.

## History
- 2026-12-09: Notiz angelegt und umgesetzt (Phase 20): Eingabe-Schicht, Linksklick, Kreismenü, Daumentasten, Klick-zum-Laufen, Ziehen grün/rot, Maus-/Tastensymbole.
- 2026-12-09: Sprinten, Springen, Schleichen; mit einem Server in den Armen geht keins davon außer Schleichen.
