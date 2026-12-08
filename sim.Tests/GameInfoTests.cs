using RackRise.Sim;

namespace RackRise.Sim.Tests;

public class GameInfoTests
{
    [Fact]
    public void Title_is_RackRise() => Assert.Equal("RackRise", GameInfo.Title);

    [Fact]
    public void Starting_cash_matches_design() => Assert.Equal(800, GameInfo.StartingCashEuro);
}
