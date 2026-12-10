using RackRise.Sim;
using RackRise.Sim.Net;
using RackRise.Sim.Servers;
using Xunit;

namespace RackRise.Sim.Tests;

/// <summary>Mehrspieler-Sitzung (docs/features/multiplayer/design.md, Technik 2): ein Spieler hostet, einer tritt bei.</summary>
public class SessionTests
{
    private static readonly double Hour = Tuning.RealSecondsPerDay / 24;

    [Fact]
    public void A_loaded_copy_keeps_running_exactly_like_the_live_world()
    {
        // Beitritt = Spielstand vom Host; danach rechnen beide weiter. Geht nur, wenn der Spielstand nichts vergisst.
        var live = Game.NewGame(7);
        for (var h = 0; h < 30; h++)
        {
            live.Tick(Hour / 3);
            LockstepTests.Bot(live, h, c => live.Execute(c));
        }
        var copy = Game.FromSaveJson(live.ToSaveJson());
        for (var h = 30; h < 72; h++)
        {
            foreach (var g in new[] { live, copy })
            {
                for (var i = 0; i < 20; i++) g.Tick(Hour / 60);
                LockstepTests.Bot(g, h, c => g.Execute(c));
            }
            Assert.Equal(live.StateHash(), copy.StateHash());
        }
    }

    [Fact]
    public void Host_and_guest_play_together_and_stay_in_sync()
    {
        var hostGame = Game.NewGame(3);
        using var host = new HostSession(hostGame, "Pia", port: 0);
        using var stop = new CancellationTokenSource();
        var hostLoop = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                host.Poll(0.05);
                host.Tick(30); // schnell, damit in kurzer Zeit viel passiert
                Thread.Sleep(5);
            }
        });

        var guest = ClientSession.Join("127.0.0.1", host.Port, "Lars");
        var game = guest.Game;
        Assert.Equal(2, game.LocalPlayer);
        Assert.Equal(["Pia", "Lars"], game.Players.Select(p => p.Name));

        var server = game.Execute(new AddServer("lars1"));
        Assert.True(server.Ok, server.Reason);
        Assert.Equal("lars1", server.Value!.Name);
        foreach (var part in game.Inventory.ToList()) { var r = game.Execute(new InstallPart(server.Value.Id, part.Id)); Assert.True(r.Ok, r.Reason); }
        Assert.True(game.Execute(new PickUp(server.Value.Id)).Ok);
        Assert.Same(server.Value, game.CarriedServer); // Lars trägt, nicht Pia
        Assert.Equal("Das darf nur der Host.", game.Execute(new Cheat(Money: 1_000_000)).Reason);
        var brew = game.Execute(new BrewCoffee());
        Assert.True(brew.Ok, brew.Reason);

        stop.Cancel();
        hostLoop.Wait();
        host.Poll(); // was noch unterwegs ist
        var deadline = Environment.TickCount64 + 5000;
        while (guest.Game.StateHash() != hostGame.StateHash() && Environment.TickCount64 < deadline)
        {
            Thread.Sleep(20);
            guest.Poll();
        }
        Assert.Equal(hostGame.StateHash(), guest.Game.StateHash());
        Assert.Equal(0, guest.Resyncs);
        Assert.Equal(2, hostGame.FindServer("lars1")!.CarriedBy);

        // Lars geht: der Server landet auf dem Boden, Lars ist offline.
        guest.Dispose();
        deadline = Environment.TickCount64 + 5000;
        while (hostGame.Players[1].Online && Environment.TickCount64 < deadline)
        {
            Thread.Sleep(20);
            host.Poll();
        }
        Assert.False(hostGame.Players[1].Online);
        Assert.NotEqual(ServerLocation.Carried, hostGame.FindServer("lars1")!.Location);
        Assert.Equal("Lars ist dabei.", host.Notices.Dequeue());
    }

    [Fact]
    public void A_second_guest_with_the_same_name_is_refused_and_a_returning_one_is_the_same_player()
    {
        var hostGame = Game.NewGame(3);
        using var host = new HostSession(hostGame, "Pia", port: 0);
        ClientSession Join(string name)
        {
            var t = Task.Run(() => ClientSession.Join("127.0.0.1", host.Port, name));
            while (!t.IsCompleted) { host.Poll(); Thread.Sleep(5); }
            return t.GetAwaiter().GetResult();
        }

        var lars = Join("Lars");
        Assert.Contains("schon da", Assert.Throws<IOException>(() => Join("Lars")).Message);
        Assert.Contains("schon da", Assert.Throws<IOException>(() => Join("Pia")).Message);
        lars.Dispose();
        while (hostGame.Players[1].Online) { host.Poll(); Thread.Sleep(5); }
        var again = Join("Lars");
        Assert.Equal(2, again.Game.LocalPlayer);
        Assert.Equal(2, hostGame.Players.Count);
        again.Dispose();
    }

    [Fact]
    public void Time_lapse_only_when_everyone_online_sleeps()
    {
        var game = Game.NewGame(1);
        var lars = game.Execute(new Join("Lars")).Value;
        foreach (var p in game.Players) p.Energy = 10;
        Assert.True(game.Execute(new LieDown(SleepPlan.Nap)).Ok);
        var before = game.Clock.TotalDays;
        game.Tick(1);
        Assert.Equal(1 / Tuning.RealSecondsPerDay, game.Clock.TotalDays - before, 9); // Lars ist wach: Echtzeit
        Assert.True(game.Players[0].Energy > 10); // Pia erholt sich trotzdem

        Assert.True(game.Execute(new LieDown(SleepPlan.Nap) { Player = lars }).Ok);
        before = game.Clock.TotalDays;
        game.Tick(1);
        Assert.True(game.Clock.TotalDays - before > 1 / 24.0); // beide schlafen: Zeitraffer

        Assert.True(game.Execute(new Leave(lars)).Ok); // wer geht, hält niemanden mehr auf
        Assert.False(game.Players[1].IsSleeping);
    }

    [Fact]
    public void The_local_player_only_changes_what_the_screen_shows()
    {
        var game = Game.NewGame(1);
        game.Execute(new Join("Lars"));
        game.Players[1].Energy = 5;
        game.LocalPlayer = 2;
        Assert.Equal(5, game.Energy);
        var hash = game.StateHash();
        game.LocalPlayer = 1;
        Assert.Equal(hash, game.StateHash());
    }
}
