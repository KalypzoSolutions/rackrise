using RackRise.Sim.Customers;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Kunden ab M2: Anfragen-Generator, Laufzeiten, Überlast, Mails (docs/features/customers/design.md, Regeln 9–14).</summary>
public sealed partial class Game
{
    private readonly List<Mail> _mails = [];

    /// <summary>Beschwerden, Dankesmails, Laufzeit-Enden. Neueste zuletzt.</summary>
    public IReadOnlyList<Mail> Mails => _mails;

    /// <summary>Wird bei jeder neuen Mail oder Anfrage ausgelöst (für Hinweise im HUD).</summary>
    public event Action<string>? MailArrived;

    /// <summary>Uhrzeit der neuen Anfragen in Echtzeit-Sekunden ab Tagesbeginn.</summary>
    private static double InquirySecondsIntoDay => Tuning.InquiryHour / 24 * Tuning.RealSecondsPerDay;

    /// <summary>Wie viele Anfragen heute Morgen kommen: 2 + Ruf/20.</summary>
    public int InquiriesPerDay => Tuning.InquiriesBase + Reputation.Value / Tuning.ReputationPerExtraInquiry + _extraInquiriesTomorrow;

    /// <summary>Zusätzliche Anfragen am nächsten Morgen (Nebenjob „Flyer verteilen“).</summary>
    private int _extraInquiriesTomorrow;

    /// <summary>Morgens um 08:00: alte Anfragen weg, neue Anfragen ins Postfach.</summary>
    private void OnInquiryHour()
    {
        if (Clock.Day < Tuning.FirstGeneratedInquiryDay) return;
        var products = Product.AvailableAt(Reputation.Value);
        var count = InquiriesPerDay;
        _extraInquiriesTomorrow = 0;
        for (var i = 0; i < count; i++)
        {
            var product = Random.Pick(products);
            var name = UnusedName(product);
            // Firmen ab Ruf 40 wollen manchmal ein eigenes Netz (Netzwerk-Verwaltung Regel 5).
            var ownNetwork = product.Business && Reputation.Value >= Tuning.ReputationOwnNetwork && Random.Chance(Tuning.OwnNetworkPercent);
            var inquiry = new Inquiry(
                name,
                product,
                CustomerPool.RandomMessage(product, Random) + (ownNetwork ? " Wichtig: Wir brauchen ein eigenes Netz (VLAN). Unsere IT-Abteilung (Herr Krause) besteht darauf." : ""),
                product.FixedWeeks ?? Random.Range(Tuning.MinContractWeeks, Tuning.MaxContractWeeks),
                Clock.TotalDays + Tuning.InquiryExpiryDays,
                ownNetwork);
            AddInquiry(inquiry);
        }
        MailArrived?.Invoke($"{count} neue Anfragen im Postfach.");
    }

    private string UnusedName(Product product)
    {
        var name = CustomerPool.RandomName(product, Random);
        for (var tries = 0; tries < 5 && IsNameInUse(name); tries++)
            name = CustomerPool.RandomName(product, Random);
        return name;
    }

    private bool IsNameInUse(string name) =>
        _inquiries.Any(i => i.CustomerName == name) ||
        _contracts.Any(c => c.CustomerName == name && c.Status is ContractStatus.Active or ContractStatus.WaitingForProvisioning);

    /// <summary>Anfrage ins Postfach. Bei mehr als <see cref="Tuning.MaxOpenInquiries"/> fällt die älteste verfallende weg.</summary>
    internal void AddInquiry(Inquiry inquiry)
    {
        _inquiries.Add(inquiry);
        while (_inquiries.Count > Tuning.MaxOpenInquiries)
        {
            var oldest = _inquiries.FirstOrDefault(i => i.ExpiresAtDay is not null) ?? _inquiries[0];
            _inquiries.Remove(oldest);
        }
    }

    /// <summary>Anfrage ablehnen. Kostet nichts.</summary>
    internal void DeclineInquiry(Inquiry inquiry) => _inquiries.Remove(inquiry);

    private void ExpireInquiries(double now) => _inquiries.RemoveAll(i => i.ExpiresAtDay <= now);

    // ---------- Last ----------

    /// <summary>Kerne, die ein Auftrag auf seinem Server belegt (dediziert: alle).</summary>
    private static double CoresOn(Contract c, Server server) => c.Product.Dedicated ? server.Cores : c.Product.Cores;

    /// <summary>
    /// Tatsächliche CPU-Last in %: zugewiesene Kerne × 60 % ÷ Kerne (Regel 12). Ohne Wärmeleitpaste leistet die CPU 20 % weniger
    /// (Zusammenbau Regel 10), über 45 °C Raumtemperatur zählt die Last × 1,5 (Strom &amp; Wärme Regel 5).
    /// </summary>
    public double CpuLoadPercent(Server server)
    {
        if (server.Cores == 0) return 0;
        var capacity = server.Cores * (server.MissingPaste ? Tuning.MissingPastePerformance : 1);
        var load = ContractsOn(server).Sum(c => CoresOn(c, server)) * Tuning.AverageCoreUsage / capacity * 100;
        return Throttling ? load * Tuning.ThrottleLoadFactor : load;
    }

    /// <summary>Anteil der Zeit, die bei Überlast als verfügbar zählt (1 = voll).</summary>
    public double AvailabilityFactor(Server server)
    {
        var load = CpuLoadPercent(server);
        if (load <= Tuning.OverloadThresholdPercent) return 1;
        return Math.Max(0, 1 - (load - Tuning.OverloadThresholdPercent) / (Tuning.OverloadZeroAtPercent - Tuning.OverloadThresholdPercent));
    }

    // ---------- Laufender Auftrag ----------

    /// <summary>Einen aktiven Auftrag <paramref name="seconds"/> lang messen; Laufzeit-Ende und Beschwerden prüfen.</summary>
    private void SimulateActiveContract(Contract contract, double seconds, double now)
    {
        var untilEnd = (contract.TermEndDay!.Value - now) * Tuning.RealSecondsPerDay;
        var counted = seconds;
        var termEnds = untilEnd <= seconds;
        var renewed = termEnds && RollRenewal(contract);
        if (termEnds && !renewed) counted = Math.Max(0, untilEnd);

        contract.ActiveSecondsThisWeek += counted;
        contract.ActiveSecondsToday += counted;
        SimulateReachability(contract, counted);
        if (IsOnline(contract))
        {
            contract.UpSecondsThisWeek += counted * contract.Servers.Min(AvailabilityFactor);
            if (contract.ComplaintSent && Random.Chance(Tuning.ThankYouChance))
                AddMail(contract.CustomerName, "Re: Störung", Random.Pick(CustomerPool.ThankYous));
            contract.OfflineSeconds = 0;
            contract.ComplaintSent = false;
        }
        else
        {
            contract.OfflineSeconds += counted;
            if (!contract.ComplaintSent && contract.OfflineSeconds >= Tuning.ComplaintAfterGameHours / 24 * Tuning.RealSecondsPerDay)
            {
                contract.ComplaintSent = true;
                AddMail(contract.CustomerName, "Störung!!!", Random.Pick(CustomerPool.Complaints));
            }
        }

        if (!termEnds) return;
        if (renewed)
        {
            contract.TermStartDay = contract.TermEndDay;
            contract.Renewals++;
            contract.SlaMissedThisTerm = false;
            AddMail(contract.CustomerName, "Verlängerung", $"Wir bleiben! Noch mal {contract.DurationWeeks} Wochen, gleiche Konditionen.");
        }
        else
        {
            contract.Status = ContractStatus.Ended;
            contract.CancelReason = "Laufzeit beendet, nicht verlängert.";
            AddMail(contract.CustomerName, "Laufzeit endet", "Danke für alles! Wir ziehen weiter. Der Server ist ab jetzt wieder frei für dich.");
        }
    }

    private bool RollRenewal(Contract contract) => !contract.NoRenewal &&
        Random.Chance(contract.SlaMissedThisTerm ? Tuning.RenewalChanceAfterSlaMiss : Tuning.RenewalChanceClean);

    private void AddMail(string from, string subject, string body)
    {
        _mails.Add(new Mail(from, subject, body, Clock.Day));
        if (_mails.Count > Tuning.MaxMails) _mails.RemoveAt(0);
        MailArrived?.Invoke($"Mail von {from}: {subject}");
    }
}
