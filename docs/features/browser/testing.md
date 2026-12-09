# Browser „Surfbrett“: testing

**Updated:** 2026-12-09 · [Design](design.md) · [Implementation](implementation.md)

Alle Tests: `dotnet test sim.Tests`. Der Godot-Client wurde headless und per Software-Rendering (Xvfb) mit den Kommandozeilen-Demos gestartet und auf Laufzeitfehler geprüft.

## Acceptance criteria
- [x] Kontoauszug mit Texten. *(`sim.Tests/BuddyFunWebTests.cs` › Wallet_keeps_a_statement)*
- [x] Käufe: bestellt, unterwegs, geliefert. *(BuddyFunWebTests › Purchases_go_from_ordered_to_delivered_at_eight)*
- [x] Merkliste behält verschwundene Inserate. *(BuddyFunWebTests › Watchlist_keeps_vanished_listings)*
- [x] Lesezeichen, Firmenadresse, Wetter. *(BuddyFunWebTests › Bookmarks_company_and_weather)*
- [x] Alles übersteht Speichern. *(BuddyFunWebTests › Everything_new_survives_save_and_load)*
- [ ] Alle Seiten laden ohne Fehler. *(not proven als Test: jede Adresse einmal headless mit `--url=` geöffnet, keine Fehler im Log)*

## History
- 2026-12-09: criteria written.
