using RackRise.Sim.Servers;
using RackRise.Sim.Market;
using RackRise.Sim.Parts;

namespace RackRise.Sim;

/// <summary>Eine Antwort in der Szene eines Nebenjobs. <see cref="Funny"/> bringt manchmal +5 € (Regel 4).</summary>
public sealed record SideJobAnswer(string Text, string Reaction, bool Funny = false);

/// <summary>Ein Nebenjob aus der Jobbörse nebenher.gx (docs/features/side-jobs/design.md).</summary>
public sealed record SideJob(string Id, string Title, decimal Pay, string Extra, string Scene, IReadOnlyList<SideJobAnswer> Answers);

/// <summary>Was ein erledigter Nebenjob gebracht hat.</summary>
public sealed record SideJobResult(string Text, decimal Pay);

/// <summary>Nebenjobs: drei Angebote pro Tag, einer annehmbar, 0,25 Spieltag (Regeln 1–4).</summary>
public sealed partial class Game
{
    private readonly List<string> _sideJobOffers = [];

    /// <summary>Alle Jobs (Start-Liste, Regel 3).</summary>
    public static IReadOnlyList<SideJob> SideJobs { get; } =
    [
        new("flyer", "Flyer für die eigene Firma verteilen", 25m, $"+{Tuning.FlyerExtraInquiries} Anfragen am nächsten Tag",
            "Du stehst mit 200 Flyern vor dem Supermarkt. Eine ältere Dame fragt, was ein „Server“ ist.",
            [
                new("„Ein Computer, der nie schläft. Im Gegensatz zu mir.“", "Sie lacht und nimmt drei Flyer. Für ihre Enkel."),
                new("„Ein Kellner für Daten.“", "„Ah, dann bringen Sie mir bitte einen Kaffee.“ Sie nimmt trotzdem einen Flyer.", Funny: true),
                new("Schweigend einen Flyer überreichen.", "Sie liest ihn, nickt weise und benutzt ihn als Lesezeichen."),
            ]),
        new("nachbar", "Nachbars PC reparieren", 40m, "Ruf +1",
            "Herr Krause von nebenan sagt, sein Computer „macht das Ding wieder“. Er zeigt auf einen ausgeschalteten Bildschirm.",
            [
                new("Bildschirm einschalten.", "Es geht. Herr Krause nennt dich ab jetzt „den Hacker“."),
                new("„Haben Sie es schon mit Aus- und Einschalten versucht?“", "Er schaltet den Bildschirm ein. Es geht. Er ist beeindruckt von deiner Methode.", Funny: true),
                new("Ernst gucken und „Hm.“ sagen.", "Das beruhigt ihn ungemein. Dann schaltest du den Bildschirm ein."),
            ]),
        new("oma", "Omas WLAN einrichten", 30m, $"Kuchen: +{Tuning.CakeEnergy:0} Energie",
            "Oma Hilde hat einen Router geschenkt bekommen. Er liegt noch originalverpackt neben dem Telefon mit Wählscheibe.",
            [
                new("Passwort „Hilde1947“ vorschlagen.", "Sie findet es zu unsicher und nimmt „Hilde1948“."),
                new("Passwort auf einen Zettel unter die Tastatur kleben.", "„Wie die Profis“, sagt sie zufrieden. Es gibt Kuchen.", Funny: true),
                new("Das WLAN „Kuchenfunk“ nennen.", "Oma kichert. Der Nachbar nennt seins jetzt „Keksfunk“. Es beginnt ein Krieg."),
            ]),
        new("verein", "Kabel im Vereinsheim verlegen", 40m, "–",
            "Im Vereinsheim der Kaninchenzüchter liegt seit 1998 ein Kabel quer durch den Raum. Alle sind schon drübergestolpert.",
            [
                new("Ordentlich im Kabelkanal verlegen.", "Der Vorsitzende hält eine Rede. Sie dauert länger als das Verlegen."),
                new("Ein Warnschild „Kabel!“ daneben stellen.", "Man stolpert jetzt über das Schild. Fortschritt.", Funny: true),
            ]),
        new("drucker", "Drucker beim Steuerberater „reparieren“", 35m, $"{Tuning.PrinterFailChance:0} % Chance: Drucker bleibt kaputt, nur {Tuning.PrinterFailEuro:0} €",
            "Der Drucker zeigt „PC LOAD LETTER“. Niemand weiß, was das heißt. Auch der Drucker nicht.",
            [
                new("Papier nachlegen.", "Der Drucker zieht drei Blätter gleichzeitig ein und guckt dich an."),
                new("Dem Drucker gut zureden.", "Er druckt. Danach weint der Steuerberater ein bisschen vor Glück.", Funny: true),
                new("Stecker ziehen, zehn Sekunden warten, wieder rein.", "Ein Klassiker. Der Drucker respektiert dich jetzt."),
            ]),
        new("neffe", "Bewerbungsfotos für den Neffen ausdrucken", 15m, "+1 Bitbasar-Inserat (Neffe verkauft alte Teile)",
            "Der Neffe des Bäckers braucht Bewerbungsfotos. Auf allen trägt er eine Sonnenbrille.",
            [
                new("Die mit der kleinsten Sonnenbrille nehmen.", "Er ist zufrieden und erwähnt, dass er noch alte PC-Teile hat."),
                new("„Die Sonnenbrille macht dich seriös.“", "Er glaubt dir. Er wird es weit bringen. Als Dank verkauft er dir alte Teile.", Funny: true),
            ]),
    ];

    /// <summary>Heute angebotene Jobs (3 aus der Liste).</summary>
    public IReadOnlyList<SideJob> SideJobOffers => _sideJobOffers.Select(id => SideJobs.First(j => j.Id == id)).ToList();

    /// <summary>Tag, an dem zuletzt ein Job erledigt wurde (Regel 2: einer pro Tag).</summary>
    public int LastSideJobDay { get; private set; }

    /// <summary>Wie oft Flyer verteilt wurden (für den Flyer-Stapel in der Garage).</summary>
    public int FlyerJobsDone { get; private set; }

    public bool SideJobDoneToday => LastSideJobDay == Clock.Day;

    /// <summary>Morgens neue Angebote.</summary>
    private void OfferSideJobs()
    {
        _sideJobOffers.Clear();
        var pool = SideJobs.Select(j => j.Id).ToList();
        for (var i = 0; i < Tuning.SideJobsPerDay && pool.Count > 0; i++)
        {
            var id = Random.Pick(pool);
            pool.Remove(id);
            _sideJobOffers.Add(id);
        }
    }

    /// <summary>Job annehmen und die Szene mit Antwort <paramref name="answer"/> spielen. Zeit springt 0,25 Spieltag vor.</summary>
    internal ActionResult<SideJobResult> DoSideJob(SideJob job, int answer)
    {
        if (!_sideJobOffers.Contains(job.Id)) return ActionResult<SideJobResult>.Fail("Der Job ist heute nicht im Angebot.");
        if (SideJobDoneToday) return ActionResult<SideJobResult>.Fail("Ein Job pro Tag reicht. Du hast auch noch eine Firma.");
        if (answer < 0 || answer >= job.Answers.Count) return ActionResult<SideJobResult>.Fail("Diese Antwort gibt es nicht.");
        if (IsSleeping) return ActionResult<SideJobResult>.Fail("Du schläfst.");
        SetDownCarried(ActingPlayer);

        LastSideJobDay = Clock.Day;
        _sideJobOffers.Remove(job.Id);
        // Server laufen weiter (Edge case). Zusammen läuft die Zeit für die anderen normal weiter: kein Vorspulen.
        if (_players.Count(p => p.Online) == 1) Update(Tuning.SideJobDays * Tuning.RealSecondsPerDay);

        var chosen = job.Answers[answer];
        var pay = job.Pay;
        var text = chosen.Reaction;
        switch (job.Id)
        {
            case "flyer":
                _extraInquiriesTomorrow += Tuning.FlyerExtraInquiries;
                FlyerJobsDone++;
                text += $" Morgen kommen {Tuning.FlyerExtraInquiries} Anfragen mehr.";
                break;
            case "nachbar":
                Reputation.Change(1);
                text += " Ruf +1.";
                break;
            case "oma":
                Energy = Math.Min(100, Energy + Tuning.CakeEnergy);
                text += $" Kuchen! +{Tuning.CakeEnergy:0} Energie.";
                break;
            case "drucker" when Random.Chance(Tuning.PrinterFailChance):
                pay = Tuning.PrinterFailEuro;
                text = "Der Drucker druckt eine Seite und stirbt dann theatralisch. Der Steuerberater gibt dir trotzdem 10 € „für die Mühe“.";
                break;
            case "neffe":
                AddNephewListing();
                text += " Im Bitbasar ist jetzt ein Inserat vom Neffen.";
                break;
        }
        if (chosen.Funny && Random.Chance(Tuning.FunnyAnswerBonusChance))
        {
            pay += Tuning.FunnyAnswerBonusEuro;
            text += $" Für den Spruch gibt's {Tuning.FunnyAnswerBonusEuro:0} € extra.";
        }
        Wallet.Earn(pay, $"Nebenjob: {job.Title}");
        return ActionResult<SideJobResult>.Success(new SideJobResult(text, pay));
    }

    private void AddNephewListing()
    {
        var entry = Random.Pick(Catalog.AvailableAt(Reputation.Value));
        var condition = Random.Range(50, 85);
        var price = Math.Max(1m, decimal.Round(entry.BasePriceEuro * condition / 100m * 0.6m, 0));
        _listings.Add(new Listing(_nextListingId++, entry.Create(condition), price, "Neffe_vom_Bäcker", "Brauch Geld für ne neue Sonnenbrille. Teil läuft, Ehrenwort.")
        {
            PostedAt = Clock.TotalDays, EndsAt = Clock.TotalDays + 3, Stars = 4, ValueEuro = entry.BasePriceEuro * condition / 100m,
        });
        MarketVersion++;
    }
}
