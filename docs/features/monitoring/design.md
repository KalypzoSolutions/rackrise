# Monitoring

**Status:** in progress · **Updated:** 2026-12-09 · [GDD](../../GDD.md) · [Implementation](implementation.md) · [Testing](testing.md)

Ohne Monitoring erfährst du von Problemen erst, wenn sich Kunden beschweren. Mit dem Dienst `node-exporter` auf jedem Server und dem Dashboard „Wachhund“ am Admin-PC siehst du Last, Temperatur, Plattenzustand und Erreichbarkeit und bekommst Alarme, bevor es knallt. Pillar 2 (Echte Admin-Arbeit).

## Rules
1. Monitoring ist ein Paket: `apt install node-exporter` auf einem Server und `systemctl start node-exporter`; Klick-Weg im Server-Fenster (D-002). Nur Server mit laufendem Exporter erscheinen im Wachhund.
2. Das Dashboard „Wachhund“ ist eine App auf dem [Admin-PC-Desktop](../admin-desktop/design.md) (bis dahin ein Tab). Pro Server eine Kachel: Status (an/aus/bootet/degraded), CPU-Last, RAM, Speicher, schlechtester Plattenzustand, Verbrauch. Dazu Raumtemperatur und Gesamtverbrauch mit Verlauf über 24 Spielstunden.
3. **Alarme** (Pop-up auf dem Desktop, Ton, HUD-Meldung, auch wenn der Spieler gerade in der Garage läuft):
   - Server nicht erreichbar
   - Plattenzustand ≤ 60 % (einmal pro Platte)
   - Raumtemperatur > 40 °C
   - Verbrauch > 90 % der Sicherung
   - SLA eines Kunden in dieser Woche in Gefahr (Verfügbarkeit fällt unter SLA + 1 %)
4. **Ohne Monitoring** gibt es keine Alarme. Ausfälle merkst du am roten LED im Regal oder an der Beschwerdemail des Kunden ([Kunden](../customers/design.md) Regel 13).
5. Alarme lassen sich quittieren; quittierte Alarme bleiben in einer Liste („Alarmhistorie“).
6. **Netzwerk** (D-030, [Netzwerk-Verwaltung](../network-admin/design.md)): Wachhund warnt zusätzlich bei Standard-Passwort an Router/Switch, offenen Ports ohne Dienst, „DNS antwortet nicht“ und „Schaltzentrale nicht erreichbar“. Handeln geht in der Schaltzentrale, nicht im Wachhund.

## Numbers
| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| Verlauf | 24 | Spielstunden | |
| Platten-Alarm | ≤ 60 | % Zustand | gleiche Schwelle wie SMART PRE-FAIL |
| Temperatur-Alarm | > 40 [ASSUMPTION] | °C | |
| Strom-Alarm | > 90 | % der Sicherung | |
| SLA-Puffer | 1 [ASSUMPTION] | Prozentpunkte | |

## Edge cases
- Server mit Exporter fällt aus: Kachel wird rot „DOWN“, letzte Werte grau.
- Exporter installiert, aber nicht gestartet: Kachel grau „no data“ mit Tipp `systemctl start node-exporter`.

## History
- 2026-12-08: designed.
- 2026-12-09: Phase 7 gebaut, Status in progress (Temperatur- und Strom-Alarm, Verlauf und Ton fehlen noch).
- 2026-12-09: Netzwerk-Warnungen ergänzt (Regel 6, D-030).
