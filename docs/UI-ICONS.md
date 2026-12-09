# RackRise – Anforderungsliste UI/UX: Icons und Menüs

**Stand:** 2026-12-09 · Konzept: [GDD](GDD.md) (Direction „Oberfläche“ D-017, „Steuerung“ D-024) · Aufgaben: [AUFGABEN](AUFGABEN.md) Phase 21

Diese Liste sammelt alle Icons und Menüs, die das Spiel für die Phasen 1–20 braucht. Heute stehen an vielen Stellen Unicode-Zeichen als Platzhalter (`▣`, `◉`, `⚡` …); sie sehen je nach Schrift anders aus und passen nicht zum Comic-Look. Spalte **heute** nennt den Platzhalter im Code, damit man ihn beim Ersetzen findet. Alles mit `[ANNAHME]` ist eine Festlegung ohne Rückfrage; ändert sich etwas, hier anpassen.

## 1. Vorgaben für alle Icons `[ANNAHME]`
| Punkt | Vorgabe |
|---|---|
| Format | SVG (Godot importiert SVG direkt und skaliert scharf), eine Datei pro Icon |
| Ablage | `game/assets/ui/icons/<bereich>/<name>.svg`, Namen klein, Englisch, mit `_` (wie die Modelle) |
| Raster | 64 × 64 px Zeichenfläche, 4 px Rand frei; wird in 16, 24, 32, 48, 64 px angezeigt und muss in 16 px noch lesbar sein |
| Stil | Comic wie die Modelle (D-008): dicke dunkle Umrisslinie (4 px bei 64 px, Farbe `Ui.Ink`), flache Füllung aus der Theme-Palette (`Ui.Yellow`, `Ui.Blue`, `Ui.Orange` …), leicht schief und rund, keine Verläufe, keine Schrift im Icon |
| Zustände | Icons sind einfarbig gefüllt; Hover, gedrückt, deaktiviert und Alarm färbt das Spiel per `Modulate` bzw. Theme, nicht per eigener Datei |
| Marken | Nur fiktive Logos (D-003); keine echten Betriebssystem-, Browser- oder Firmenlogos, auch nicht angelehnt |
| Einbau | `Ui.Icon(name, größe)` in `game/scripts/Ui.cs` liest das SVG zur Laufzeit und rastert es doppelt so groß wie angezeigt (scharf bei jeder UI-Skalierung); dazu `Ui.IconRect`, `Ui.IconLabel` und `Ui.Button(…, icon:)`. Jede SVG hat eine `.import`-Datei mit `importer="keep"` (schreibt `make_icons.py`): Godot macht keine Textur daraus und packt die Datei unverändert in den Export. Fehlt eine Datei, zeigt der Knopf nur Text und Godot warnt. Die Release-Pipeline bricht ab, wenn die Icons im Export fehlen. |

## 2. Icon-Liste

### 2.1 HUD und Garage (Phasen 3, 10, 12, 20)
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `hud/money` | Geld im HUD und in der Taskleiste | Text „€“ | 3, 12 |
| `hud/clock` | Datum/Uhrzeit | – | 3 |
| `hud/night` | Nacht-Anzeige an der Uhr | `☾` | 10 |
| `hud/energy` | Energie-Leiste (Kaffee & Energie) | `☕` | 10 |
| `hud/reputation` | Ruf | Text | 5 |
| `hud/crosshair` | Fadenkreuz, normal | `•` | 3 |
| `hud/crosshair_use` | Fadenkreuz über etwas Benutzbarem | – | 20 |
| `hud/crosshair_grab` | Fadenkreuz beim Tragen/Ziehen | – | 14, 20 |
| `hud/statement` | Wochenabrechnung-Einblendung | – | 3 |
| `hud/save` | Autosave-Hinweis | – | 3 |

### 2.2 Eingabe-Hinweise (Phasen 12, 19, 20)
Für Hinweiszeile, Tastenleiste und Einstellungen „Maus- oder Tastensymbole“ (D-024).
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `input/mouse_left` | Linksklick | – | 20 |
| `input/mouse_right` | Rechtsklick (kurz) | – | 20 |
| `input/mouse_right_hold` | Rechts halten (umschauen) | – | 19, 20 |
| `input/mouse_middle` | mittlere Taste (verschieben) | – | 19 |
| `input/mouse_wheel` | Mausrad (drehen, zoomen) | – | 14, 19 |
| `input/mouse_back` / `input/mouse_forward` | Daumentasten 4/5 | – | 20 |
| `input/mouse_drag` | Ziehen | – | 20 |
| `input/mouse_double` | Doppelklick (Einrahmen, Klick-zum-Laufen) | – | 19, 20 |
| `input/key` | leere Tastenkappe, Buchstabe wird darübergelegt | `Ui.KeyHint` als Kasten | 12 |
| `input/key_wide` | breite Taste (Esc, Tab, Leertaste, Alt) | `Ui.KeyHint` | 12 |

### 2.3 Kreismenü und Aktionen (Phasen 11, 14, 15, 19, 20)
Diese Icons stehen im Rechtsklick-Kreismenü (D-024) und auf den Knöpfen der Garage-Dialoge.
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `action/use` | Benutzen | Taste E | 20 |
| `action/pick_up` | Aufheben/Tragen | Taste E | 14 |
| `action/place` | Abstellen | Taste G | 14 |
| `action/rotate` | Drehen | – | 14, 19 |
| `action/power_plug` / `action/power_unplug` | Strom stecken/ziehen | `⚡` | 11, 15 |
| `action/net_plug` / `action/net_unplug` | Netz stecken/ziehen | `⇄` | 11, 15 |
| `action/power_button` | Einschalten/Ausschalten | Text | 3, 11 |
| `action/open_case` | Aufschrauben (Nahansicht öffnen) | `🔧` | 11, 19 |
| `action/info` | Infos zum Objekt | – | 20 |
| `action/find_spare` | Ersatz suchen | – | 16 |
| `action/cable_clip` | Kabel clipsen | – | 15 |
| `action/cancel` | Abbrechen/zurück | – | 20 |
| `action/inspect` | Sichtprüfung (F) | Taste F | 11 |

### 2.4 Werkbank-Nahansicht (Phasen 3, 11, 19)
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `bench/screw` | Schraub-Schritt | `⊕` | 11 |
| `bench/cable` | Kabel-Schritt | `⌁` | 11 |
| `bench/panel` | Seitenteil | `□` | 11 |
| `bench/lever` | Hebel/Sockel | `↓` | 11 |
| `bench/paste` | Wärmeleitpaste | `●` | 11 |
| `bench/cooler` | Kühler | `❄` | 11 |
| `bench/io_shield` | I/O-Blende | `▭` | 11 |
| `bench/remove` | Teil ausbauen | `↑` | 3 |
| `bench/warning` | Fehlergrund, Netzteil zu schwach | `⚠` | 3 |
| `bench/screwdriver` / `bench/drill` / `bench/magnet_bit` | Werkzeug-Auswahl | Text | 11 |
| `bench/dust` | Entstauben | Text | 7 |
| `bench/next_step` | Tab: nächster Bauschritt | – | 19 |
| `bench/reset_view` | R: Ansicht zurücksetzen | – | 19 |
| `bench/zoom` | Zoom/Einrahmen | – | 19 |

### 2.5 Teile und Geräte (Phasen 2, 6, 7, 8, 15, 16)
Für Inventar, Lager, Warenkorb, Serverliste, Bitbasar-Filter.
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `part/case`, `part/board`, `part/cpu`, `part/ram`, `part/disk`, `part/psu`, `part/nic` | die sieben Teile-Arten | Text | 2, 6 |
| `part/kit` | Bausatz „Komplett-Server“ | – | 16 |
| `device/server` | Server (Liste, Benachrichtigung) | Text | 3 |
| `device/power_strip`, `device/router`, `device/switch`, `device/wall_socket` | Anschluss-Geräte | Text | 11, 14, 15 |
| `device/fuse_box` | Sicherungskasten | Text | 8 |
| `device/fan`, `device/air_conditioner`, `device/garage_door` | Kühlung | Text | 8 |
| `device/coffee_machine`, `device/bed`, `device/laptop` | Garage-Geräte | Text | 10 |
| `state/wear_ok`, `state/wear_worn`, `state/wear_broken` | Zustand eines Teils | Text | 7 |

### 2.6 Server- und Alarm-Zustände (Phasen 3, 7, 8)
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `state/off` / `state/booting` / `state/no_os` / `state/no_net` / `state/running` | Server-Zustand (passt zu LED rot/gelb/grün) | Text | 3 |
| `state/raid_degraded`, `state/rebuild` | RAID | Text | 7 |
| `alert/info`, `alert/warning`, `alert/critical` | Wachhund-Alarme, Benachrichtigungen | `◉` | 7 |
| `alert/temperature`, `alert/power`, `alert/fuse` | Raum-Alarme | Text | 8 |
| `state/ok` / `state/fail` | Erfolg/Fehler in Listen | `✔` / `✘` | 3 |
| `state/altar` | Uptime-Altar | `✦` | 10 |

### 2.7 Garagix Desktop (Phasen 9, 17)
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `os/logo` | Garagix-Logo (Start, Startknopf, Hochfahren) | `⚙ Garagix` | 9 |
| `app/console` | Konsole | `▣` | 9 |
| `app/browser` | Surfbrett | `◎` | 9 |
| `app/mail` | Briefkasten | `✉` | 9 |
| `app/watchdog` | Wachhund | `◉` | 9 |
| `app/chat` | Quassel (Kalle) | `✎` | 9, 10 |
| `app/server_list` | Serverliste | `☰` | 9 |
| `app/contracts` | App „Aufträge“ (Klemmbrett mit Ampel-Zeilen) | `≡` | 28 |
| `app/trash` / `app/trash_full` | Papierkorb | `♻` | 9 |
| `app/settings` | Einstellungen | `⚙` | 9 |
| `app/overview` | Übersicht | – | 17 |
| `app/shop` | Verknüpfung „Einkaufen“ | – | 16 |
| `app/files` | Dateien (Ordner-Ansicht) | – | 17 |
| `app/editor` | Editor (Textdateien, Notizen) | – | 17 |
| `app/calculator` | Rechner | – | 17 |
| `app/task_manager` | Task-Manager | – | 17 |
| `os/folder`, `os/file` | Ordner und Datei in „Dateien“ | – | 17 |
| `os/restore` | Fenster-Knopf „Wiederherstellen“ (maximiert) | – | 17 |
| `os/delivery` | Lieferung-Benachrichtigung | `▤` | 6 |
| `os/pause` / `os/stand_up` / `os/shutdown` | Startmenü-Einträge | `‖` / `↩` / `○` | 9 |
| `os/popout` | Fenster herausgelöst | `⇱` | 9 |
| `os/minimize`, `os/maximize`, `os/close` | Fenster-Knöpfe | `_`, `□`, `x` | 9 |
| `os/search` | Suchfeld Startmenü | – | 17 |
| `os/network`, `os/volume` | Tray | `▮▮▮ ♪` | 9 |

### 2.8 Browser „Surfbrett“ und Seiten (Phasen 9, 16)
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `web/back`, `web/forward`, `web/reload`, `web/home` | Navigation | `◀` `▶` `⟳` `⌂` | 9 |
| `web/bookmark` / `web/bookmark_set` | Lesezeichen | `☆` / `★` | 9 |
| `web/menu` | Browser-Menü | `≡` | 9 |
| `web/tab_new`, `web/tab_close` | Tabs | Text | 9 |
| `web/cart` / `web/cart_add` | Warenkorb, „In den Warenkorb“ | – | 16 |
| `web/fits` / `web/not_fits` | Kompatibilität im Warenkorb, Filter „Passt zu“ | – | 16 |
| `web/watch` / `web/watch_set` | Merkliste | `♡` / `♥` | 6, 9 |
| `web/haggle` | Feilschen | Text | 6 |
| `web/filter` | Filter | Text | 9 |
| **Seiten-Logos** (Favicons, je 1): `site/bitbasar`, `site/blechbude`, `site/sparschwein`, `site/findefix`, `site/nerdpedia`, `site/nebenher`, `site/wetter`, `site/istesdns`, Hersteller `site/taktwerk`, `site/silibaer`, `site/platinenfreunde`, `site/grundplatte`, `site/merkwuerdig`, `site/rotorama`, `site/blitzbirne`, `site/saftladen`, `site/gleichrichter`, `site/paketbote`, `site/kistenkoenig`, `site/schrankwand`, `site/funkloch`, `site/weichensteller`, `site/knotenpunkt` (D-029) | Tab, Lesezeichen, Seitenkopf | – | 9 |

### 2.9 Einstellungen (Phasen 9, 18, 20)
| Name | Wofür | heute | Phase |
|---|---|---|---|
| `settings/graphics`, `settings/controls`, `settings/audio`, `settings/display` | Reiter | – | 18, 20 |
| `settings/ui_scale` | UI-Skalierung | – | 17 |

**Summe:** ca. 150 Icons (davon 20 Seiten-Logos). Vorrang: zuerst alles, was heute ein Platzhalter-Zeichen hat (ca. 45), dann die Icons der offenen Phasen 15–20.

## 3. Menüs und Fenster
Bestand und Bedarf. **Neu** = gibt es noch nicht; **Umbau** = gibt es, braucht Icons oder Kreismenü/Maus-Weg (D-024).

| Menü / Fenster | Code | Stand | Was fehlt | Phase |
|---|---|---|---|---|
| HUD (Geld, Uhr, Energie, Hinweiszeile) | `Hud.cs` | da | Icons, Hinweise mit Maussymbol | 12, 20 |
| Pausemenü (Weiter, Speichern, Einstellungen, Neues Spiel, Beenden) | `PauseMenu.cs` | da | – | 12, 18, 20 |
| Einstellungen im Spiel (Grafik, Steuerung, Ton, Maus) | `PauseMenu.cs` | da | Umschalter Maus/Tasten, Tastenbelegung | 18, 19, 20 |
| Tastenbelegung | `PauseMenu.cs` (Steuerung) | da | Liste der Aktionen, Taste/Maustaste neu belegen | 20 |
| Kreismenü am Objekt | `RadialMenu.cs` | da | Rechtsklick, Aktionen je Objekt mit Icons | 20 |
| Regal (Rückseite) | `GaragePanels.cs` `RackPanel` | da | Icons, später ersetzt durch Kabel im Raum | 11, 15 |
| Server (Rückseite) | `ServerPanel` | da | Icons Strom/Netz/Ein; Kreismenü | 11, 20 |
| Rückseiten-Ansicht 3D | – | **neu** | Kamera hinter den Server, Buchsen anklickbar | 15 |
| Sicherungskasten | `FusePanel` | da | Icons | 8 |
| Kaffeemaschine „Brühbert“ | `CoffeePanel` | da | Icons | 10 |
| Schlafplatz + Schlaf-Einblendung | `SleepPanel`, `SleepOverlay` | da | Icons | 10 |
| Laptop „Klappkiste“ | `LaptopPanel` | da | – | 10 |
| Werkbank-Nahansicht + Werkzeugleiste | `WorkbenchView.cs` | da | Bauschritt-Icons, Tastenleiste unten (ausblendbar) | 11, 19 |
| Garagix: Hochfahren, Anmelden, Desktop, Taskleiste, Startmenü | `GaragixDesktop.cs` | da | App-Icons, Startmenü-Suche, größere Taskleiste | 9, 17 |
| Desktop-Fenster (Titelleiste, Knöpfe) | `DesktopWindow.cs` | da | Fenster-Icons, Animation | 9, 17 |
| Benachrichtigungen | `GaragixDesktop.Notify` | da | Icons je Art, Aktions-Knöpfe | 9, 17 |
| Desktop-Kontextmenü (Rechtsklick auf Symbol) | `GaragixDesktop.cs` | da | Icons | 9 |
| Übersicht (Kacheln) | – | **neu** | Kacheln Geld, Anfragen, Alarme, Server, Lieferungen | 17 |
| Apps: Konsole, Briefkasten, Serverliste, Wachhund, Quassel, Einstellungen | `Apps.cs` | da | Icons, Comic-Theme | 9, 17 |
| Browser-Rahmen (Tabs, Adresszeile, Lesezeichen) | `BrowserApp.cs` | da | Navigations-Icons, Warenkorb oben rechts | 9, 16 |
| Warenkorb + Kasse | – | **neu** | Liste, Kompatibilität, eine Kasse | 16 |
| Webseiten (20 Seiten) | `WebPages.cs` | da | Seiten-Logos | 9 |

## 4. Herstellung `[ANNAHME]`
- Icons werden per Skript erzeugt (`tools/icons/`, z. B. Python, das SVG-Pfade schreibt), wie die Modelle über `tools/blender/`. Damit bleibt der Stil einheitlich und Änderungen an Linienstärke oder Palette gehen für alle Icons auf einmal.
- Stand 2026-12-09: `python tools/icons/make_icons.py` erzeugt alle 156 Icons aus Abschnitt 2 nach `game/assets/ui/icons/` und bricht ab, wenn eins aus der Liste fehlt. Übersicht: `docs/ui-icon-preview/index.html`. Im Spiel eingebaut in HUD, Garage-Dialogen, Werkbank, Desktop, Apps, Browser und Benachrichtigungen; noch ungenutzt sind die Icons für spätere Phasen (Kreismenü, Maussymbole, Warenkorb, Übersicht, Einstellungen).
- Hersteller-Seitenlogos werden nicht neu gezeichnet: das Skript übernimmt die Logos aus `tools/logos/make_logos.py` (`docs/features/hardware-catalog/logos/`) verkleinert übernehmen.
- Das Skript erzeugt zusätzlich eine Vorschau-Seite (alle Icons in 16/32/64 px auf hellem und dunklem Grund) zum Prüfen; die Vorschau liegt nicht im Repo.
