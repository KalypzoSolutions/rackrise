using RackRise.Sim;
using RackRise.Sim.Desktop;

namespace RackRise.Sim.Tests;

public class DesktopTests
{
    private static string Type(string keys)
    {
        var calc = new Calculator();
        foreach (var k in keys.Split(' ')) calc.Press(k);
        return calc.Display;
    }

    [Theory]
    [InlineData("1 2 + 3 0 =", "42")]
    [InlineData("2 + 3 * 4 =", "20")] // wie ein Taschenrechner: von links nach rechts
    [InlineData("1 0 / 4 =", "2,5")]
    [InlineData("5 - 8 =", "-3")]
    [InlineData("2 + 3 = =", "8")] // nochmal = wiederholt + 3
    [InlineData("5 0 + 1 0 %", "5")] // 10 % von 50
    [InlineData("1 2 3 ⌫", "12")]
    [InlineData("7 ±", "-7")]
    [InlineData("1 , 5 * 2 =", "3")]
    [InlineData("1 2 3 4 5 6 7", "1.234.567")]
    [InlineData("9 + 9 CE 1 =", "10")]
    [InlineData("5 0 + 1 0 % + 1 =", "56")] // %-Ergebnis zählt, auch wenn danach ein Rechenzeichen kommt
    [InlineData("5 0 * 1 0 % + 1 =", "6")]
    public void Calculator_behaves_like_a_pocket_calculator(string keys, string display) =>
        Assert.Equal(display, Type(keys));

    [Fact]
    public void Calculator_refuses_division_by_zero_until_cleared()
    {
        var calc = new Calculator();
        foreach (var k in "5 / 0 =".Split(' ')) calc.Press(k);
        Assert.True(calc.HasError);
        Assert.Contains("null", calc.Display);
        calc.Press("3");
        Assert.True(calc.HasError);
        calc.Press("C");
        calc.Press("3");
        Assert.Equal("3", calc.Display);
    }

    [Fact]
    public void Calculator_percent_overflow_shows_an_error_instead_of_throwing()
    {
        var calc = new Calculator();
        foreach (var k in "9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 * 9 9 9 9 9 9 9 9 9 9 9 9 = +".Split(' ')) calc.Press(k);
        Assert.False(calc.HasError); // ca. 1e28 passt noch
        foreach (var k in "9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 % ".Trim().Split(' ')) calc.Press(k);
        Assert.True(calc.HasError);
    }

    [Fact]
    public void Documents_are_saved_listed_and_survive_saving()
    {
        var game = Game.NewGame(1);
        Assert.Equal("einkauf.txt", game.SaveDocument("einkauf", "Bohnen").Value);
        Assert.False(game.SaveDocument("a/b", "x").Ok);
        Assert.False(game.SaveDocument("  ", "x").Ok);

        var files = game.AdminFiles();
        Assert.Equal("Bohnen", files[$"{Game.DocumentsFolder}/einkauf.txt"]);
        Assert.Null(files[Game.DocumentsFolder]);
        Assert.Contains($"{Game.AdminHome}/todo.txt", files.Keys);

        Assert.False(game.SaveDocument("einkauf", "anderes").Ok); // nicht still überschreiben
        Assert.True(game.SaveDocument("einkauf", "Bohnen", replacing: "einkauf.txt").Ok);

        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal("Bohnen", loaded.Documents["einkauf.txt"]);
    }

    [Fact]
    public void Console_sees_the_same_documents()
    {
        var game = Game.NewGame(1);
        game.SaveDocument("plan", "Weltherrschaft");
        game.Terminal.Execute("cat Dokumente/plan.txt");
        Assert.Contains("Weltherrschaft", game.Terminal.Log[^1]);
    }
}
