# Mehrspieler (Koop)

**Status:** designed · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · D-032

2 bis 4 Freunde führen zusammen eine Garagen-Firma: Einer schraubt an der Werkbank, einer sitzt am Admin-PC und richtet ein, einer verlegt Kabel und kocht Kaffee. Alles ist gemeinsam: Kasse, Ruf, Lager, Server, Kunden. Der Reiz ist Arbeitsteilung und das Chaos dabei („Wer hat kiste3 ausgeschaltet?!“). Stärkt Pillar 2 (Hände an der Hardware: es gibt mehr zu tun, als einer schafft) und Pillar 5 (Humor entsteht von selbst).

## Rules
1. **Koop, eine Firma** [ASSUMPTION]: 2–4 Spieler teilen Kasse, Ruf, Lager, Server, Kunden, Warenkörbe und Dokumente. Es gibt keine Rechte und keine Rollen; jeder darf alles. Ein Versus-Modus ist ein eigenes, späteres Feature (Open questions).
2. **Host und Spielstand:** Ein Spieler hostet mit einem seiner Spielstände. Gespeichert wird nur beim Host (Autosave wie bisher). Was zu einem Mitspieler gehört (Name, Farbe, Ort, Energie, Laptop, getragenes Teil), steht im Spielstand des Hosts unter dem Spielernamen und wird beim nächsten Beitritt wiederhergestellt. Ein Koop-Spielstand lässt sich allein weiterspielen; die Mitspieler fehlen dann einfach.
3. **Beitreten:** Hauptmenü „Mitspielen“ → „Hosten“ (Spielstand, Port, optional Passwort, max. Spieler) oder „Beitreten“ (Adresse:Port, Name, Farbe). Beitritt geht jederzeit (Drop-in); das Spiel läuft für die anderen weiter. Gleiche Spielversion ist Pflicht, sonst kommt eine klare Meldung mit beiden Versionsnummern.
4. **Eigene Figur:** gleiches Modell, eigene Farbe (Latzhose und Kappe, 8 Farben zur Wahl), Name über dem Kopf. Jeder hat eigene Energie und Müdigkeit ([Kaffee](../coffee/design.md)), trägt höchstens ein Ding und hat seinen eigenen Laptop, sobald er einen kauft ([Konsole](../terminal/design.md), D-005).
5. **Geräte sind belegt, nicht geteilt:** Admin-PC (Stuhl), Werkbank-Nahansicht oder Wartung je Server, Tragen eines Gegenstands, Kabel ziehen. Ist etwas belegt, zeigt der Hinweis wer („Philipp sitzt hier. Kauf dir einen zweiten PC.“). Ein zweiter Admin-PC mit Tisch ist im Blechbude-Shop kaufbar; jeder Spieler hat am Desktop seine eigene Fensteranordnung, Dateien und Lesezeichen sind gemeinsam.
6. **Konsole:** Jeder Spieler hat eigene Sitzungen (ssh, Ordner, Verlauf). Jobs bleiben je Server exklusiv („Der Server ist beschäftigt: Ludo installiert nginx“). Neue Befehle `who` (wer ist wo eingeloggt), `wall <text>` (Nachricht an alle Konsolen) und `last` (wer hat sich zuletzt eingeloggt). Logs nennen den Spieler: `journalctl` zeigt `shutdown by philipp`.
7. **Zeit:** läuft für alle gleich schnell. Das Pausemenü hält das Spiel nicht an (Hinweis „Läuft weiter, ihr seid zu zweit“); nur der Host kann „Pause für alle“ drücken. Speichern und Beenden darf nur der Host.
8. **Schlafen** ([Schlafen](../sleep/design.md)): Zeitraffer gibt es nur, wenn alle schlafen. Wer allein schläft, ruht in Echtzeit (Energie füllt sich nach Bett-Rate), sieht „Warte auf Ludo …“ und kann jederzeit aufstehen. Kritische Alarme wecken alle Schlafenden.
9. **Reden und zeigen:** Team-Chat (Enter öffnet eine Zeile unten links, auch als Kanal in Quassel), Markierung über das Kreismenü „Hier gucken!“ (Comic-Pfeil, 10 s sichtbar, alle hören ein „Pling“). Kalle schreibt an das Team, jede Tipp-Nachricht nur einmal. Sprachchat gibt es nicht (dafür nutzt man eigene Programme).
10. **Wer war's:** Kontoauszug und Käufe nennen den Spieler. Der Wochenbericht bekommt einen Abschnitt „Team“ mit Gag-Titeln (meiste getauschte Platten, meiste Tassen Kaffee, „Hat am häufigsten neu gestartet“).
11. **Verbindung weg:** Die Figur bleibt 2 Minuten stehen (schläft im Stehen, „Zzz“), danach verschwindet sie. Getragenes fällt sofort auf den Boden, Belegungen werden frei, Konsolen-Sitzungen enden. Geht der Host, speichert er; die Mitspieler landen mit „Host hat das Spiel beendet“ im Hauptmenü.
12. **Humor:** Wollen zwei gleichzeitig dasselbe (selben Server ausschalten, letztes Inserat kaufen), gewinnt der Erste, der Zweite liest „Zu spät. Ihr solltet mal reden.“ Ist die Kaffeekanne leer, steht im Log, wer sie geleert hat. `rm -rf /` von einem Mitspieler lässt bei allen das Telefon klingeln.

## Technik (Plan)
Die Simulation bleibt das Herz und läuft bei **allen** Spielern. Gleich werden die Welten über dieselben Befehle zur selben Spielzeit („Lockstep mit Host als Uhr“):

1. **Befehle statt direkter Aufrufe:** Jede Änderung an der Welt wird ein `GameCommand` (kleines, speicherbares Record mit Spieler-Id), ausgeführt über `Game.Execute(cmd)`. Der Client ruft keine ändernden `Game`-Methoden mehr direkt auf (heute ca. 80 Stellen in `game/scripts`). Im Einzelspieler führt `Execute` den Befehl sofort aus, sonst nichts Neues.
2. **Host ist die Uhr:** Nur der Host lässt die Zeit laufen. Er sammelt Befehle, gibt ihnen eine Nummer und den Spielzeitpunkt und schickt sie mit „Zeit bis t“ an alle. Clients rechnen genau bis t und führen Befehle zum selben Zeitpunkt aus. Ergebnis eines eigenen Befehls (z. B. „Zu wenig Geld“) sieht der Spieler nach einer Runde zum Host (LAN < 10 ms, Internet ca. 50–150 ms); bis dahin zeigt der Knopf „…“.
3. **Prüfsumme und Abgleich:** Alle 10 s Echtzeit (1 Spielstunde) schicken Clients eine Prüfsumme ihrer Welt. Weicht sie ab (Rundung zwischen Windows, Linux und macOS, Fehler in der Reihenfolge), schickt der Host den kompletten Stand (das Spielstand-Format, komprimiert ca. 25 KB) und der Client lädt ihn neu („Synchronisiere …“, unter 1 s). Derselbe Weg dient beim Beitreten.
4. **Figuren:** Ort, Blickrichtung, getragenes Ding und Animation jedes Spielers gehen 20-mal pro Sekunde direkt an alle (nicht über Befehle), Clients glätten die Bewegung.
5. **Netz:** Godot `ENetMultiplayerPeer` (UDP, zuverlässig und geordnet für Befehle, unzuverlässig für Figuren). Protokoll und Sitzungslogik (Lobby, Befehlsliste, Uhr, Prüfsumme) liegen als reines C# in `sim/Net/` mit Tests über eine Test-Leitung im Speicher; `game/` steckt nur ENet an.
6. **Gemessen (2026-12-09):** Spielstand nach dem Bot-Durchlauf (5 Server, ca. 20 Kunden): 310 KB JSON, 24 KB komprimiert, Schreiben 3–4 ms, Laden ca. 8 ms. Voller Stand als Beitritts- und Notfall-Abgleich ist damit billig; als laufender Abgleich (jede Sekunde) zu teuer, weil der Client seine Objekte neu bauen müsste.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Spieler | 2–4 [ASSUMPTION] | Personen | Wird es mit 4 zu eng in der Garage? |
| Figur-Updates | 20 | pro Sekunde | Ruckeln über Internet? |
| Vorlauf der Host-Uhr | 100 [ASSUMPTION] | ms | Zu groß: Klicks fühlen sich träge an |
| Prüfsumme | alle 10 | s Echtzeit (= 1 Spielstunde) | Wie oft wird abgeglichen? Sollte selten sein |
| Abgleich-Paket | ca. 25 | KB komprimiert | |
| Wartezeit nach Verbindungsabbruch | 2 [ASSUMPTION] | Minuten | |
| Markierung sichtbar | 10 | s | |
| Zweiter Admin-PC mit Tisch | 250 [ASSUMPTION] | € Listenpreis | Lohnt er sich früh genug? |
| Standard-Port | 24680 [ASSUMPTION] | UDP | |

## Edge cases
- Zwei kaufen dasselbe Inserat im selben Moment: Der Host ordnet, der erste Befehl gewinnt; der zweite scheitert mit Hinweis (Regel 12).
- Einer trägt einen Server, ein anderer will ihn an der Werkbank öffnen: belegt, Hinweis mit Name.
- Mitspieler steht im Weg: Figuren schieben sich sanft weg, keine Kollision, die festhält.
- Host schläft, Mitspieler wach: kein Zeitraffer; Host ruht in Echtzeit (Regel 8).
- Beitritt während des Zeitraffers: Zeitraffer endet, weil nicht alle schlafen.
- Abweichung kurz vor einer Abrechnung: Der Host-Stand gilt, Clients zeigen nach dem Abgleich den richtigen Kontostand; Geld wird nie doppelt gebucht, weil nur Befehle und Zeit die Welt ändern.
- Spieler mit gleichem Namen: Beitritt bekommt „Ludo (2)“.
- Koop-Stand im Einzelspieler laden: Mitspieler-Daten bleiben erhalten, ihre getragenen Teile liegen am Boden.

## Open questions
- **Versus später?** Mehrere Garagen nebeneinander in der Vorstadt-Straße (D-026), gleicher Markt, Kunden wechseln zum Besseren. Eigenes Feature nach Koop.
- **Wie findet man sich übers Internet?** Start: Adresse und Port (LAN, Portfreigabe, VPN wie ZeroTier). Später Einladungscode über einen Vermittlungsdienst oder eine Spieleplattform; hängt davon ab, wo das Spiel erscheint.
- **Host-Wechsel** (Spiel läuft weiter, wenn der Host geht) und **eigener Server ohne Spieler** (Dedicated): erst, wenn jemand danach fragt.
- **Mehr Kunden mit mehr Spielern?** Bei 4 Spielern ist die Garage schnell voll; eventuell Anfragen pro Morgen × (1 + 0,25 je Mitspieler). Nach dem ersten Koop-Playtest entscheiden.

## History
- 2026-12-09: designed (D-032).
- 2026-12-10: erste spielbare Sitzung (Phase 30, Teile von 31, 33, 34): `sim/Net` mit TCP statt ENet (JSON-Zeilen, Port 24680). Der Host führt Befehle aus und schickt Befehle und Zeitschritte nummeriert an alle, alle 2 s die Prüfsumme; passt sie nicht, kommt die Welt neu (Szene lädt neu). Eigene Befehle des Mitspielers warten auf die Bestätigung. Mitspieler dürfen nicht `Join`, `Leave`, `Cheat`. „Online“ ist nicht im Spielstand: nach dem Laden spielt der Host allein, Offline-Spieler verlieren keine Energie und halten den Zeitraffer nicht auf. Quietscheente ist jetzt ein Befehl (`AskDuck`), weil sie mitzählt. Nach dem Review: Passwort (`--passwort=`), höchstens 4 Spieler, Verbindungen ohne Hallo fliegen nach 5 s raus; Spielstand enthält alle Konsolen und wer ein Gerät trägt (nur beim Beitritt wiederhergestellt); was Mitspieler beim Speichern trugen, wird beim Laden abgestellt; Konsolen-Text und unbenutzte Konsolen zählen nicht zur Prüfsumme; Mengen im Spielstand sortiert.
- 2026-12-10: Phase 29 (Fundament): Befehle (`sim/Commands.cs`), feste Ids, `PlayerState`, `StateHash`, Zwei-Prozess-Test. Ändernde Methoden sind `internal`, damit `game/` nur über `Game.Execute` ändern kann. Abweichend vom Plan: Bett und Kaffeemaschine gehören der Firma, nicht dem Spieler; der Client legt die Kultur auf de-DE fest, sonst würden Zahlen in Spieltexten je Systemsprache verschieden und die Prüfsumme wiche ab.
