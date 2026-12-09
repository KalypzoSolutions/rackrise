# Tutorial-Kumpel

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Kalle, ein alter Schulfreund mit drei Homelabs und zu vielen Meinungen, schreibt dir im Messenger „Quassel“. Er erklärt die ersten Schritte und Befehle genau dann, wenn sie gebraucht werden. Pillar 3 (Lernen ohne Hürde).

## Rules
1. Tipps sind Ereignisse: Jeder Tipp hat einen Auslöser und wird nur einmal pro Spielstand geschickt. Start-Liste:
   - Spielbeginn: Begrüßung, „Bau erst mal den Server an der Werkbank zusammen.“
   - Erstes Teil eingebaut / Server komplett / erstes Einschalten
   - Erstes `ssh`: erklärt `install-os`, `apt install`, `systemctl`
   - Erste Anfrage im Postfach / erster Kunde bereitgestellt
   - Erste Tagesabrechnung: erklärt Strom; erster Wochenbericht: erklärt Ruf und SLA; erster Kredit: warnt vor Raten (D-031)
   - Erste Platte ≤ 60 %: erklärt `smartctl` und RAID 1
   - Erster Ausfall / erste geflogene Sicherung / Energie < 30
   - Konto im Minus: zeigt die Jobbörse
2. Jede Nachricht kommt mit „schreibt…“-Animation und Ton; ein Klick auf einen Befehl in der Nachricht kopiert ihn in die Konsole.
3. In den Einstellungen abschaltbar („Kalle stummschalten“), für Profis.
4. Kalle bleibt nach dem Tutorial: gelegentlich Witze, Tipps zu neuen Teilen, Prahlen mit seinem Homelab.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Verzögerung nach Auslöser | 3 [ASSUMPTION] | Sekunden Echtzeit | Fühlt sich das wie ein echter Chat an? |

## Edge cases
- Mehrere Auslöser gleichzeitig: Nachrichten kommen nacheinander mit je 3 s Abstand.

## History
- 2026-12-08: designed.
- 2026-12-09: gebaut (Simulation mit Tests, Godot-Client); Playtest offen.
