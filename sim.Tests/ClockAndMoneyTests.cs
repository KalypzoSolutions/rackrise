using RackRise.Sim.Economy;
using RackRise.Sim.Time;

namespace RackRise.Sim.Tests;

public class ClockAndMoneyTests
{
    [Fact]
    public void A_day_lasts_the_tuned_real_seconds()
    {
        var clock = new GameClock();
        clock.Advance(Tuning.RealSecondsPerDay - 1);
        Assert.Equal(1, clock.Day);
        clock.Advance(1);
        Assert.Equal(2, clock.Day);
    }

    [Fact]
    public void Week_ends_after_seven_days()
    {
        var clock = new GameClock();
        var ended = new List<int>();
        clock.WeekEnded += ended.Add;
        clock.Advance(Tuning.RealSecondsPerDay * 7);
        Assert.Equal([1], ended);
        Assert.Equal(2, clock.Week);
    }

    [Fact]
    public void Paused_clock_does_not_move()
    {
        var clock = new GameClock { IsPaused = true };
        clock.Advance(1000);
        Assert.Equal(0, clock.TotalDays);
    }

    [Fact]
    public void Purchases_may_use_the_overdraft_but_not_go_past_it()
    {
        var wallet = new Wallet(100m);
        Assert.True(wallet.TrySpend(400m));
        Assert.Equal(-300m, wallet.Balance);
        Assert.False(wallet.TrySpend(0.01m));
        Assert.False(wallet.CanBuy);
    }

    [Fact]
    public void Forced_charges_can_go_past_the_overdraft()
    {
        var wallet = new Wallet(-300m);
        wallet.Charge(10m);
        Assert.Equal(-310m, wallet.Balance);
    }

    [Fact]
    public void Reputation_is_clamped()
    {
        var rep = new Reputation(10);
        rep.Change(-50);
        Assert.Equal(0, rep.Value);
        rep.Change(500);
        Assert.Equal(100, rep.Value);
    }
}
