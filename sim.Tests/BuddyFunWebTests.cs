using RackRise.Sim.Market;
using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using static RackRise.Sim.Tests.TestHelpers;

namespace RackRise.Sim.Tests;

/// <summary>docs/features/buddy, easter-eggs, browser; Kontoauszug und Spielstand v5</summary>
public class BuddyFunWebTests
{
    // ---------- Kalle ----------

    [Fact]
    public void Kalle_greets_after_typing_delay()
    {
        var game = Game.NewGame(seed: 1);
        var received = new List<ChatMessage>();
        game.BuddyMessage += received.Add;
        game.Tick(1);
        Assert.Empty(received);
        Assert.True(game.BuddyTyping);
        game.Tick(Tuning.BuddyDelaySeconds);
        Assert.Single(received);
        Assert.Equal(Game.BuddyName, received[0].From);
        // Zweite Nachricht kommt 3 s später
        game.Tick(Tuning.BuddyDelaySeconds + 0.1);
        Assert.Equal(2, received.Count);
    }

    [Fact]
    public void Tips_come_once_per_save_and_carry_commands()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game); // ssh, Server an, System
        for (var i = 0; i < 20; i++) game.Tick(Tuning.BuddyDelaySeconds + 0.1);
        Assert.Contains("first_ssh", game.SentTips);
        Assert.Contains(game.Chat, m => m.Command == "ssh kiste1");
        Assert.Contains(game.Chat, m => m.Command == "install-os --raid1");
        var count = game.Chat.Count;

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        var tips = loaded.SentTips.Count;
        for (var i = 0; i < 5; i++) loaded.Tick(Tuning.BuddyDelaySeconds + 0.1);
        Assert.DoesNotContain(loaded.Chat.Skip(count), m => m.Command == "ssh kiste1"); // kein Tipp doppelt
    }

    [Fact]
    public void Muted_kalle_stays_quiet()
    {
        var game = Game.NewGame(seed: 1);
        game.BuddyMuted = true;
        for (var i = 0; i < 5; i++) game.Tick(Tuning.BuddyDelaySeconds + 0.1);
        Assert.Empty(game.Chat);
    }

    [Fact]
    public void Kalle_points_to_side_jobs_when_broke()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Charge(900);
        for (var i = 0; i < 10; i++) game.Tick(Tuning.BuddyDelaySeconds + 0.1);
        Assert.Contains(game.Chat, m => m.Text.Contains("nebenher.gx"));
    }

    // ---------- Eastereggs ----------

    [Theory]
    [InlineData("sudo make me a sandwich", "Okay.")]
    [InlineData("make me a sandwich", "What? Make it yourself.")]
    [InlineData("coffee", "418 I'm a teapot")]
    [InlineData("ping sonne", "Destination unreachable. Go outside.")]
    public void Console_jokes(string command, string expected)
    {
        Assert.Contains(expected, Game.NewGame(seed: 1).Terminal.Execute(command));
    }

    [Fact]
    public void Rm_rf_deletes_nothing()
    {
        var game = Game.NewGame(seed: 1);
        var server = ReadyServer(game);
        Assert.Contains("Nice try. This is a garage, not a crime scene.", game.Terminal.Execute("sudo rm -rf /"));
        Assert.True(server.OsInstalled);
    }

    [Fact]
    public void Vim_traps_until_q()
    {
        var term = Game.NewGame(seed: 1).Terminal;
        Assert.Contains("Type :q! to escape", term.Execute("vim"));
        Assert.Contains("still in vim", term.Execute("help"));
        Assert.Contains("frei", term.Execute(":q!"));
        Assert.Contains("Befehle", term.Execute("help"));
    }

    [Fact]
    public void Fortune_and_uptime()
    {
        var game = Game.NewGame(seed: 1);
        Assert.Contains(game.Terminal.Execute("fortune"), Console.Terminal.Fortunes);
        var server = ReadyServer(game);
        game.Update(Tuning.RealSecondsPerDay * Tuning.AltarAfterDays);
        Assert.Contains("up 7 days", game.Terminal.Execute("uptime"));
        Assert.Contains("Altar", game.Terminal.Execute("uptime"));
        Assert.True(Game.HasAltar(server));
        server.Reboot();
        Assert.False(Game.HasAltar(server)); // Traurig.
    }

    [Fact]
    public void Sun_blinds_after_two_days_inside()
    {
        var game = Game.NewGame(seed: 1);
        var blinded = 0;
        game.SunBlinded += () => blinded++;
        game.SetDoor(true);
        game.SetDoor(false);
        Assert.Equal(0, blinded);
        game.Update(Tuning.RealSecondsPerDay * 2.1);
        game.SetDoor(true);
        Assert.Equal(1, blinded);
    }

    [Fact]
    public void Duck_gives_debug_tips_in_turn()
    {
        var game = Game.NewGame(seed: 1);
        var first = game.Execute(new AskDuck()).Value;
        Assert.NotEqual(first, game.Execute(new AskDuck()).Value);
        Assert.StartsWith("Quak", first);
    }

    // ---------- Bank, Bitbasar-Seite, Browser ----------

    [Fact]
    public void Wallet_keeps_a_statement()
    {
        var game = Game.NewGame(seed: 1);
        var listing = game.Listings.First(l => l.Kind == ListingKind.FixedPrice && !l.PickupOnly);
        Assert.True(game.Buy(listing).Ok);
        Assert.Contains(game.Wallet.Transactions, t => t.Text.Contains(listing.Title) && t.Amount == -(listing.PriceEuro + Tuning.BitbasarStandardEuro));
        game.Update(Tuning.RealSecondsPerDay * 7);
        Assert.Contains(game.Wallet.Transactions, t => t.Text.Contains("Strom Tag 1"));
    }

    [Fact]
    public void Parcels_go_from_ordered_to_delivered()
    {
        var game = Game.NewGame(seed: 1);
        game.Buy(game.Listings.First(l => l.Kind == ListingKind.FixedPrice && !l.PickupOnly));
        var parcel = game.Parcels.Single();
        Assert.Equal(ParcelStatus.Ordered, parcel.StatusAt(game.Clock.TotalDays));
        game.Update(Tuning.RealSecondsPerDay * 1.1);
        Assert.Equal(ParcelStatus.OnTheWay, parcel.StatusAt(game.Clock.TotalDays));
        game.Update(Tuning.RealSecondsPerDay * 1.3);  // Standard: 2 Tage, 08:00
        Assert.Equal(ParcelStatus.Delivered, parcel.StatusAt(game.Clock.TotalDays));
    }

    [Fact]
    public void Watchlist_keeps_vanished_listings()
    {
        var game = Game.NewGame(seed: 1);
        var listing = game.Listings[0];
        game.ToggleWatch(listing);
        Assert.True(game.IsWatched(listing.Id));
        game.Update(Tuning.RealSecondsPerDay * 8); // Laufzeit höchstens 7 Tage
        Assert.Null(game.FindListing(listing.Id));
        Assert.Single(game.Watchlist);
    }

    [Fact]
    public void Bookmarks_company_and_weather()
    {
        var game = Game.NewGame(seed: 1);
        Assert.Equal(Game.DefaultBookmarks, game.Bookmarks);
        game.ToggleBookmark("wetter.gx");
        Assert.Contains("wetter.gx", game.Bookmarks);
        game.CompanyName = "Kellerkind Hosting";
        Assert.Equal("kellerkindhosting.gx", game.CompanyAddress);
        Assert.Equal(3, game.Forecast3Days().Count);
        Assert.All(game.Forecast3Days(), f => Assert.Equal(Tuning.OutsideCelsius, f.Celsius));
    }

    [Fact]
    public void Everything_new_survives_save_and_load()
    {
        var game = Game.NewGame(seed: 1);
        game.Wallet.Earn(1000, "Test");
        game.BuyEquipment(Equipment.Fan);
        game.SetFan(true);
        game.SetDoor(true);
        game.BuyEquipment(Equipment.Laptop);
        game.BuyEquipment(Equipment.Cot);
        game.ToggleWatch(game.Listings[1]);
        game.Buy(game.Listings.First(l => l.Kind == ListingKind.FixedPrice && !l.PickupOnly));
        game.ToggleBookmark("wetter.gx");
        game.CompanyName = "Kabelsalat GmbH";
        game.Energy = 42;
        game.DoSideJob(game.SideJobOffers[0], 0);
        for (var i = 0; i < 5; i++) game.Tick(Tuning.BuddyDelaySeconds + 0.1);
        game.Update(Tuning.RealSecondsPerDay / 6);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.True(loaded.OwnsFan && loaded.FanOn && loaded.DoorOpen && loaded.OwnsLaptop);
        Assert.Equal(Bed.Cot, loaded.Bed);
        Assert.Equal(game.Energy, loaded.Energy, 6);
        Assert.Equal(game.RoomCelsius, loaded.RoomCelsius, 6);
        Assert.Equal(game.History.Count, loaded.History.Count);
        Assert.Equal(game.Watchlist, loaded.Watchlist);
        Assert.Equal(game.Parcels.Select(p => (p.Id, p.Title, p.ArriveAt)), loaded.Parcels.Select(p => (p.Id, p.Title, p.ArriveAt)));
        Assert.Equal(game.Bookmarks, loaded.Bookmarks);
        Assert.Equal("Kabelsalat GmbH", loaded.CompanyName);
        Assert.True(loaded.Chat.Count >= game.Chat.Count); // Nachrichten in der Warteschlange werden beim Speichern zugestellt
        Assert.Equal(game.SentTips.Order(), loaded.SentTips.Order());
        Assert.Equal(game.LastSideJobDay, loaded.LastSideJobDay);
        Assert.Equal(game.Wallet.Transactions.Count, loaded.Wallet.Transactions.Count);
        Assert.Equal(game.ToSaveJson(), loaded.ToSaveJson());
    }

    [Fact]
    public void Sleep_state_survives_save()
    {
        var game = Game.NewGame(seed: 1);
        game.Energy = 30;
        game.LieDown(SleepPlan.Nap);
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.True(loaded.IsSleeping);
        Assert.Equal(game.SleepUntilDay, loaded.SleepUntilDay, 6);
    }
}
