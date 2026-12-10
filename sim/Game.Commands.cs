using RackRise.Sim.Customers;
using RackRise.Sim.Market;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Befehle ausführen (docs/features/multiplayer/design.md, Technik 1). Im Einzelspieler sofort, sonst nichts Neues.</summary>
public sealed partial class Game
{
    /// <summary>Hauptkonsole am Admin-PC; bei Spieler 1 ist das <see cref="Terminal"/>.</summary>
    public const string MainConsole = "konsole-1";

    /// <summary>Regel 12: Was der Befehl meint, gibt es nicht mehr (z. B. hat es ein Mitspieler eben gekauft).</summary>
    public const string TooLate = "Zu spät. Ihr solltet mal reden.";

    public ActionResult Execute(GameCommand command)
    {
        var r = (IActionResult)(Forward?.Invoke(command) ?? command.Boxed(this));
        return new ActionResult(r.Ok, r.Reason);
    }

    public ActionResult<T> Execute<T>(GameCommand<T> command) => (ActionResult<T>)(Forward?.Invoke(command) ?? command.Boxed(this));

    /// <summary>Mehrspieler (sim/Net): Die Sitzung bringt jeden Befehl in die gemeinsame Reihenfolge. Rückgabe wie <see cref="GameCommand.Boxed"/>.</summary>
    internal Func<GameCommand, object>? Forward;

    /// <summary>Gerade in einer Sitzung (dann pausiert Esc nicht, und nur der Host speichert).</summary>
    public bool Online => Forward is not null;

    internal TResult As<TResult>(GameCommand command, Func<TResult> run, Func<string, TResult> fail)
    {
        if (PlayerById(command.Player) is not { } player) return fail("Diesen Spieler gibt es nicht.");
        var before = _acting;
        _acting = player;
        try { return run(); }
        catch (MissingTarget) { return fail(TooLate); }
        finally
        {
            _acting = before;
            AssignIds(); // neue Dinge bekommen sofort ihre Id, damit der nächste Befehl auf sie zeigen kann
        }
    }

    /// <summary>Ein Befehl zeigt auf etwas, das es nicht (mehr) gibt.</summary>
    internal sealed class MissingTarget : Exception;

    internal Server S(int id) => ServerById(id) ?? throw new MissingTarget();
    internal Part P(int id) => PartById(id) ?? throw new MissingTarget();
    internal Contract C(int id) => ContractById(id) ?? throw new MissingTarget();
    internal Inquiry I(int id) => InquiryById(id) ?? throw new MissingTarget();
    internal Listing L(int id) => FindListing(id) ?? throw new MissingTarget();
    internal GarageDevice D(int id) => DeviceById(id) ?? throw new MissingTarget();

    /// <summary>Konsole eines Spielers (Regel 6: eigene Sitzungen). Wird beim ersten Befehl angelegt, bei allen Spielern gleich.</summary>
    public Console.Terminal ConsoleOf(PlayerState player, string name)
    {
        if (player.Id == 1 && name == MainConsole) return Terminal;
        if (!player.Consoles.TryGetValue(name, out var terminal)) player.Consoles[name] = terminal = new Console.Terminal(this);
        return terminal;
    }
}
