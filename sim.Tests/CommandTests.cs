using System.Reflection;
using System.Text.Json.Serialization;
using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim.Tests;

/// <summary>Befehls-Schicht (Mehrspieler Technik 1, AUFGABEN Phase 29).</summary>
public class CommandTests
{
    private static readonly Type[] CommandTypes = typeof(GameCommand).Assembly.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(GameCommand)) && !t.IsAbstract).ToArray();

    [Fact]
    public void Every_command_is_registered_for_json()
    {
        var registered = typeof(GameCommand).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => a.DerivedType).ToHashSet();
        Assert.Empty(CommandTypes.Where(t => !registered.Contains(t)).Select(t => t.Name));
    }

    [Fact]
    public void Every_command_survives_json_round_trip()
    {
        foreach (var type in CommandTypes)
        {
            var command = Sample(type);
            var json = command.ToJson();
            var back = GameCommand.FromJson(json);
            Assert.IsType(type, back);
            Assert.Equal(json, back.ToJson());
        }
    }

    /// <summary>Beispiel-Befehl mit Werten ungleich dem Standard, damit fehlende Felder auffallen.</summary>
    private static GameCommand Sample(Type type)
    {
        var ctor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        var args = ctor.GetParameters().Select(p => SampleValue(p.ParameterType)).ToArray();
        var command = (GameCommand)ctor.Invoke(args);
        return command with { Player = 3 };
    }

    private static object? SampleValue(Type t)
    {
        var inner = Nullable.GetUnderlyingType(t) ?? t;
        if (inner == typeof(int)) return 7;
        if (inner == typeof(decimal)) return 12.5m;
        if (inner == typeof(double)) return 1.25;
        if (inner == typeof(bool)) return true;
        if (inner == typeof(string)) return "kiste2";
        if (inner.IsEnum) return Enum.GetValues(inner).GetValue(Enum.GetValues(inner).Length - 1);
        if (inner == typeof(Placement)) return new Placement(1.5, 0, -0.9, 90);
        if (inner == typeof(PortRef)) return new PortRef(2, 3);
        if (inner == typeof(IReadOnlyList<CablePoint>)) return new List<CablePoint> { new(1, 0.01, 2), new(3, 0.01, 4) };
        if (inner == typeof(IReadOnlyList<int>)) return new List<int> { 4, 5 };
        throw new InvalidOperationException($"Kein Beispielwert für {t.Name}");
    }

    [Fact]
    public void Execute_runs_the_action_and_new_things_get_ids_at_once()
    {
        var game = Game.NewGame(1);
        var server = game.Execute(new StartServerOnWorkbench()).Value!;
        Assert.NotEqual(0, server.Id);
        var chassis = game.Inventory.OfType<Chassis>().First();
        Assert.True(game.Execute(new InstallPart(server.Id, chassis.Id, HandsOn: true)).Ok);
        Assert.Contains(chassis, server.Parts);
    }

    [Fact]
    public void Command_on_something_gone_says_too_late()
    {
        var game = Game.NewGame(1);
        var r = game.Execute(new PowerOn(9999));
        Assert.False(r.Ok);
        Assert.Equal(Game.TooLate, r.Reason);
    }

    [Fact]
    public void Commands_from_json_change_two_games_the_same_way()
    {
        var a = Game.NewGame(5);
        var b = Game.NewGame(5);
        var inquiry = a.Inquiries[0].Id;
        foreach (var json in new[] { new AcceptInquiry(inquiry).ToJson(), new BrewCoffee().ToJson(), new SetDoor(true).ToJson() })
        {
            a.Execute(GameCommand.FromJson(json));
            b.Execute(GameCommand.FromJson(json));
        }
        Assert.Equal(a.ToSaveJson(), b.ToSaveJson());
        Assert.Single(a.Contracts);
    }

    [Fact]
    public void Ids_survive_save_and_load()
    {
        var game = Game.NewGame(2);
        game.Execute(new StartServerOnWorkbench());
        var loaded = Game.FromSaveJson(game.ToSaveJson());
        Assert.Equal(game.Inventory.Select(p => p.Id), loaded.Inventory.Select(p => p.Id));
        Assert.Equal(game.Servers.Select(s => s.Id), loaded.Servers.Select(s => s.Id));
        Assert.Equal(game.Inquiries.Select(i => i.Id), loaded.Inquiries.Select(i => i.Id));
        Assert.Equal(game.Listings.SelectMany(l => l.Parts).Select(p => p.Id), loaded.Listings.SelectMany(l => l.Parts).Select(p => p.Id));
        // Neue Dinge bekommen danach in beiden dieselben Ids.
        game.Update(Tuning.RealSecondsPerDay);
        loaded.Update(Tuning.RealSecondsPerDay);
        Assert.Equal(game.ToSaveJson(), loaded.ToSaveJson());
    }

    [Fact]
    public void All_ids_are_unique()
    {
        var game = Game.NewGame(3);
        game.Update(Tuning.RealSecondsPerDay * 3);
        var ids = game.AllParts().Select(p => p.Id).Concat(game.Servers.Select(s => s.Id)).Concat(game.Inquiries.Select(i => i.Id)).ToList();
        Assert.DoesNotContain(0, ids);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }
}
