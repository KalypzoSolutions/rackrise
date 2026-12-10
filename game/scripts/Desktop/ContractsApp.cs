using Godot;
using RackRise.Sim.Customers;

namespace RackRise.Client.Desktop;

/// <summary>App „Aufträge“ (Kunden Regeln 15–17): Summen, eine Zeile je Auftrag, Umziehen, Kündigen, nicht verlängern.</summary>
public partial class ContractsApp(Sim.Game game, GaragixDesktop desktop) : ListApp
{
    private enum Sort { Income, TimeLeft, Server }
    private Sort _sort = Sort.Income;
    private Contract? _open;
    private Contract? _confirmCancel;

    protected override double RefreshSeconds => 1;

    private List<Contract> Rows() => game.Contracts.Where(c => c.Status is ContractStatus.Active or ContractStatus.WaitingForProvisioning).ToList();

    protected override string Signature =>
        $"{_sort}/{_open?.CustomerName}/{_confirmCancel?.CustomerName}/{game.EarnedToday}/{(int)(game.HourOfDay * 4)}/" +
        string.Join("|", Rows().Select(c => $"{c.CustomerName}{c.Status}{c.Server?.Name}{game.IsOnline(c)}{c.NoRenewal}{game.WeekAvailabilityPercent(c):0.0}"));

    public static double LeftDays(Sim.Game game, Contract c) => c.TermEndDay is { } end ? Math.Max(0, end - game.Clock.TotalDays) : double.MaxValue;

    protected override void Build()
    {
        var rows = Rows();
        var running = rows.Where(c => c.Status == ContractStatus.Active).ToList();
        var perWeek = running.Sum(c => c.WeeklyPriceEuro);
        var power = decimal.Round((decimal)(game.TotalWatts * 24 * 7 / 1000.0) * Sim.Tuning.ElectricityEuroPerKwh, 2);
        var sums = new VBoxContainer();
        sums.AddChild(Ui.Title($"Heute schon verdient: {Ui.Euro(game.EarnedToday)}", 20));
        sums.AddChild(Ui.Label($"Erwartet: {Ui.Euro(perWeek / Sim.Tuning.DaysPerWeek)} pro Tag · {Ui.Euro(perWeek)} pro Woche · Strom ca. {Ui.Euro(power)} pro Woche (jetzt {game.TotalWatts} W)", wrap: false));
        sums.AddChild(Ui.Label($"Gewinn pro Woche: {Ui.Euro(perWeek - power)}", perWeek - power < 0 ? Ui.Red : Ui.Green, wrap: false));
        sums.AddChild(Ui.Label("Abrechnung jeden Tag um Mitternacht. SLA, Ruf und Gutschriften kommen im Wochenbericht.", Ui.Muted));
        List.AddChild(Ui.Card(Ui.Yellow, sums));

        if (rows.Count == 0)
        {
            List.AddChild(Ui.Label("Noch keine Aufträge. Im Briefkasten warten Anfragen.", Ui.Muted));
            List.AddChild(Ui.Button("Briefkasten öffnen", () => desktop.Open("briefkasten")));
            return;
        }
        var sorting = new HFlowContainer();
        sorting.AddChild(Ui.Label("Sortieren:", Ui.Muted, wrap: false));
        foreach (var (sort, label) in new[] { (Sort.Income, "Einnahmen"), (Sort.TimeLeft, "Restlaufzeit"), (Sort.Server, "Server") })
            sorting.AddChild(Ui.Button(label, () => { _sort = sort; Refresh(); }, _sort != sort));
        List.AddChild(sorting);

        IEnumerable<Contract> sorted = _sort switch
        {
            Sort.TimeLeft => rows.OrderBy(c => LeftDays(game, c)),
            Sort.Server => rows.OrderBy(c => c.Server?.Name ?? "~", StringComparer.Ordinal),
            _ => rows.OrderByDescending(c => c.WeeklyPriceEuro),
        };
        foreach (var contract in sorted) List.AddChild(Row(contract));
        List.AddChild(Ui.Label("Klick auf einen Auftrag zeigt Mail und Aktionen. Konsole: contracts, migrate <kunde> <server>, cancel <kunde>.", Ui.Muted));
    }

    private Control Row(Contract c)
    {
        var waiting = c.Status == ContractStatus.WaitingForProvisioning;
        var migrating = c.MigrationEndsAt > game.Clock.TotalDays;
        var online = !waiting && game.IsOnline(c);
        var (status, color) = waiting ? ("wartet auf Bereitstellung", Ui.Orange)
            : migrating ? ("zieht um …", Ui.Orange)
            : !online ? ("gestört", Ui.Red)
            : c.NoRenewal ? ("endet", Ui.Muted)
            : ("läuft", Ui.Green);
        var availability = game.WeekAvailabilityPercent(c);
        var slaColor = availability is not { } a ? Ui.Muted : a >= c.Product.SlaPercent ? Ui.Green : a >= c.Product.SlaPercent - 3 ? Ui.Orange : Ui.Red;
        var left = LeftDays(game, c);

        var box = new VBoxContainer();
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 10);
        head.AddChild(new ColorRect { Color = color, CustomMinimumSize = new Vector2(12, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        head.AddChild(Ui.Label($"{c.CustomerName} · {c.Product.Name} · {(c.Product.ServerCount > 1 ? string.Join(", ", c.Servers.Select(s => s.Name)) : c.Server?.Name ?? "kein Server")} · {status}", wrap: false));
        box.AddChild(head);
        var info = new HBoxContainer();
        info.AddThemeConstantOverride("separation", 16);
        info.AddChild(Ui.Label($"{Ui.Euro(c.WeeklyPriceEuro)}/Woche · {Ui.Euro(c.WeeklyPriceEuro / Sim.Tuning.DaysPerWeek)}/Tag", Ui.Muted, wrap: false));
        info.AddChild(Ui.Label(availability is { } av ? $"SLA {av:0.0} % / {c.Product.SlaPercent} %" : $"SLA – / {c.Product.SlaPercent} %", slaColor, wrap: false));
        if (!waiting)
        {
            var renew = c.NoRenewal ? "verlängert nicht" : c.SlaMissedThisTerm ? $"Verlängerung {Sim.Tuning.RenewalChanceAfterSlaMiss:0} %" : $"Verlängerung {Sim.Tuning.RenewalChanceClean:0} %";
            info.AddChild(Ui.Label($"noch {left:0.0} Tage · {renew}", Ui.Muted, wrap: false));
        }
        box.AddChild(info);

        if (_open == c) box.AddChild(Details(c, waiting));
        var card = Ui.Card(Ui.Paper, box);
        card.MouseFilter = MouseFilterEnum.Stop;
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _open != c)
            {
                _open = c;
                _confirmCancel = null;
                Refresh();
            }
        };
        return card;
    }

    private Control Details(Contract c, bool waiting)
    {
        var box = new VBoxContainer();
        if (game.Mails.LastOrDefault(m => m.From == c.CustomerName) is { } mail)
            box.AddChild(Ui.Label($"„{mail.Body}“", Ui.Muted));
        var actions = new HFlowContainer();
        if (waiting) actions.AddChild(Ui.Button("Bereitstellen im Briefkasten", () => desktop.Open("briefkasten")));
        if (c.Server is { } server) actions.AddChild(Ui.Button($"Konsole auf {server.Name}", () => desktop.OpenConsoleFor(server.Name), icon: "app/console"));
        if (!waiting && c.Product.ServerCount == 1)
            foreach (var target in game.Servers.Where(s => game.CanMigrate(c, s).Ok))
            {
                var t = target;
                actions.AddChild(Ui.Button($"Umziehen auf {t.Name} ({Sim.Game.MigrationMinutes(c):0} min)", () => Report(game.Execute(new Sim.Migrate(c.Id, t.Id)), $"{c.CustomerName} zieht auf {t.Name} um.")));
            }
        if (!waiting)
            actions.AddChild(Ui.Button(c.NoRenewal ? "Doch verlängern lassen" : "Nicht verlängern",
                () => { Report(game.Execute(new Sim.SetNoRenewal(c.Id, !c.NoRenewal)), c.NoRenewal ? "Endet zum Laufzeitende, ohne Ruf-Verlust." : "Darf wieder verlängern."); Refresh(); }));
        if (_confirmCancel == c)
            actions.AddChild(Ui.Button($"Wirklich kündigen? Ruf −{Sim.Tuning.ReputationLossPlayerCancel}", () =>
            {
                Report(game.Execute(new Sim.CancelContract(c.Id)), $"{c.CustomerName} ist gekündigt.");
                _confirmCancel = null;
                _open = null;
                Refresh();
            }));
        else actions.AddChild(Ui.Button("Kündigen", () => { _confirmCancel = c; Refresh(); }));
        box.AddChild(actions);
        return box;
    }
}
