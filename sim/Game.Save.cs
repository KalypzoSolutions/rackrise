using System.Text.Json;
using System.Text.Json.Serialization;
using RackRise.Sim.Customers;
using RackRise.Sim.Economy;
using RackRise.Sim.Parts;
using RackRise.Sim.Save;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Speichern und Laden des kompletten Spielstands als JSON.</summary>
public sealed partial class Game
{
    /// <summary>So viele Konsolen-Zeilen kommen in den Spielstand.</summary>
    public const int SavedLogLines = 300;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string ToSaveJson() => JsonSerializer.Serialize(ToSaveData(), JsonOptions);

    /// <summary>Lädt einen Spielstand. Wirft <see cref="InvalidDataException"/> bei kaputten oder fremden Ständen.</summary>
    public static Game FromSaveJson(string json)
    {
        var game = FromSaveJson(json, session: false);
        // Nach dem Laden ist nur Spieler 1 da: Was Mitspieler trugen, wird abgestellt.
        foreach (var player in game._players.Where(p => p.Id != 1)) game.SetDownCarried(player);
        return game;
    }

    /// <summary><paramref name="session"/>: Beitritt (Welt des Hosts), getragene Geräte bleiben in den Armen.</summary>
    internal static Game FromSaveJson(string json, bool session)
    {
        SaveData? data;
        try
        {
            data = JsonSerializer.Deserialize<SaveData>(json, JsonOptions);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("Spielstand ist beschädigt.", e);
        }

        if (data is null) throw new InvalidDataException("Spielstand ist leer.");
        if (data.Version < SaveData.OldestSupportedVersion || data.Version > SaveData.CurrentVersion)
            throw new InvalidDataException($"Spielstand-Version {data.Version} wird nicht unterstützt (erwartet {SaveData.OldestSupportedVersion}–{SaveData.CurrentVersion}).");
        return FromSaveData(data, session);
    }

    private SaveData ToSaveData()
    {
        var outer = Unattended();
        try { return Snapshot(); }
        finally { _acting = outer; }
    }

    private SaveData Snapshot() => new(
        SaveData.CurrentVersion,
        Clock.Day,
        Clock.SecondsIntoDay,
        Wallet.Balance,
        Reputation.Value,
        _electricityThisWeek,
        Inventory.Select(ToData).ToList(),
        _servers.Select(s => new ServerData(
            s.Name,
            s.Parts.Select(ToData).ToList(),
            s.IsPoweredOn,
            s.OsInstalled,
            s.StorageMode,
            s.InstalledServices.Order().ToList(),
            s.RunningServices.Order().ToList(),
            s.BootRemainingSeconds,
            s.Job is { } j ? new JobData(j.Kind, j.Argument, j.TotalSeconds, j.RemainingSeconds) : null,
            s.UnsyncedDriveIndexes.ToList(),
            s.AssemblyState, s.Location, s.RackSlot, s.PowerPlugged, s.NetworkPlugged, s.WobblyAfterCarry,
            s.UpSeconds, s.OverheatSeconds, s.PendingRebuild, s.Position,
            s.PowerPort, s.NetworkPort, s.PowerRoute.ToList(), s.NetworkRoute.ToList(), s.StackedOn?.StackKey, s.PartsRevealed, s.OldData, s.Id, s.CarriedBy)).ToList(),
        _contracts.Select(c => new ContractData(
            c.CustomerName, c.Product.Name, c.AcceptedAtDay, c.Status, c.Server?.Name, c.CancelReason,
            c.SlaMissesInARow, c.ActiveSecondsThisWeek, c.UpSecondsThisWeek,
            c.DurationWeeks, c.WeeklyPriceEuro, c.TermStartDay, c.Renewals, c.SlaMissedThisTerm, c.OfflineSeconds, c.ComplaintSent,
            c.Servers.Skip(1).Select(x => x.Name).ToList(), c.OwnNetwork, c.UnreachableSeconds,
            c.ActiveSecondsToday, c.NoRenewal, c.MigrationEndsAt, c.Id)).ToList(),
        _inquiries.Select(i => new InquiryData(i.CustomerName, i.Product.Name, i.Message, i.DurationWeeks, i.ExpiresAtDay, i.OwnNetwork, i.Id)).ToList(),
        new TerminalData(Terminal.Session?.Name, Terminal.Cwd, Terminal.Log.TakeLast(SavedLogLines).ToList()),
        LastStatement is { } st
            ? new StatementData(st.Week, st.Income, st.SlaCredits, st.Electricity, st.ReputationChange, st.CancelledCustomers.ToList())
            : null,
        Random.State,
        _mails.Select(m => new MailData(m.From, m.Subject, m.Body, m.Day)).ToList(),
        null,
        null,
        _nextListingId,
        DustSprays,
        _alerts.Select(a => new AlertData(a.Id, a.Day, a.Server, a.Text, a.Acknowledged, a.Critical)).ToList(),
        _activeAlertKeys.Order().ToList(),
        _nextAlertId,
        new PowerData(RoomCelsius, DoorOpen, OwnsFan, FanOn, OwnsAirConditioner, AirConditionerOn, AdminPcOn, FuseTripped, FuseTrips, _historyTimer, LastDoorOpenDay,
            BreakersOff.Order().ToList(), MeterKwh),
        PlayerToData(),
        BuddyToData(),
        WebToData(),
        new GarageData(OwnsCordlessScrewdriver, OwnsMagneticBit, OwnsLaptop, PowerStrips, NetworkSwitches, LeftoverScrews, _duckIndex,
            _devices.Select(d => new DeviceData(d.Id, d.Kind, d.Position, d.Uplink, d.UplinkRoute.ToList(),
                d.Model?.Name, d.Hardware?.Condition ?? 100, d.IsBroken, d.Hung, d.DeadPorts.Order().ToList(), d.StackedOn?.StackKey,
                d.Password, d.Forwards.ToList(), d.Denied.OrderBy(f => f.Port).ThenBy(f => f.Server, StringComparer.Ordinal).ToList(),
                new Dictionary<int, string>(d.Vlans.OrderBy(v => v.Key)), new Dictionary<int, int>(d.PortVlans.OrderBy(v => v.Key)), d.DisabledPorts.Order().ToList(),
                d.Hardware?.Id ?? 0, d.Carried ? d.CarriedBy : 0)).ToList()),
        new SideJobData(_sideJobOffers.ToList(), LastSideJobDay, FlyerJobsDone, _extraInquiriesTomorrow),
        Wallet.Transactions.Select(t => new TransactionData(t.Day, t.Text, t.Amount)).ToList(),
        _history.Select(h => new HistoryData(h.Day, h.RoomCelsius, h.Watts)).ToList(),
        MarketToData(),
        new Dictionary<string, string>(_documents),
        new BankData(_electricityToday, _incomeThisWeek,
            _loans.Select(l => new LoanData(l.Id, l.Amount, l.Weeks, l.Interest, l.TakenDay, l.DaysPaid, l.Overdue)).ToList(),
            MissedLoanRates, _nextLoanId,
            _dailyStatements.Select(d => new DailyStatementData(d.Day, d.Customers.Select(c => new CustomerLineData(c.Customer, c.Amount)).ToList(),
                d.Electricity, d.LoanRates, d.LateFees, d.OverdraftInterest)).ToList()),
        _nextId,
        PlayersToData());

    private static Game FromSaveData(SaveData data, bool session)
    {
        // Version 1 hatte noch keinen Zufall: neu starten.
        var game = new Game(data.Balance, data.RandomState == 0 ? null : new GameRandom(data.RandomState));
        game.Clock.Restore(data.Day, data.SecondsIntoDay);
        game.Reputation.Restore(data.Reputation);
        game._electricityThisWeek = data.ElectricityThisWeek;
        game.Inventory.AddRange(data.Inventory.Select(FromData));

        foreach (var sd in data.Servers)
        {
            var server = game.AddServer(sd.Name, plug: false); // Kabel kommen aus dem Spielstand
            foreach (var part in sd.Parts.Select(FromData))
            {
                var result = server.TryInstall(part);
                if (!result.Ok) throw new InvalidDataException($"Spielstand: {part.Name} passt nicht in {sd.Name}: {result.Reason}");
            }
            var job = sd.Job is { } j ? new ServerJob(j.Kind, j.Argument, j.TotalSeconds, j.RemainingSeconds) : null;
            server.RestoreState(sd.PoweredOn, sd.OsInstalled, sd.StorageMode, sd.InstalledServices, sd.RunningServices, sd.BootRemainingSeconds, job, sd.UnsyncedDrives);
            server.RestoreAssembly(sd.Assembly);
            server.Location = sd.Location;
            // Ältere Stände kennen keine Plätze: dann bleibt der Platz aus AddServer.
            server.RackSlot = sd.Location is ServerLocation.Rack or ServerLocation.Storage ? sd.RackSlot ?? server.RackSlot : null;
            server.Position = sd.Location == ServerLocation.Floor ? sd.Position : null;
            server.PowerConnected = sd.PowerConnected;
            server.NetworkConnected = sd.NetworkConnected;
            server.PowerPort = sd.PowerPort; // vor Version 7 null: AutoPlug unten
            server.NetworkPort = sd.NetworkPort;
            server.PowerRoute = sd.PowerRoute ?? [];
            server.NetworkRoute = sd.NetworkRoute ?? [];
            server.WobblyAfterCarry = sd.WobblyAfterCarry;
            server.UpSeconds = sd.UpSeconds;
            server.OverheatSeconds = sd.OverheatSeconds;
            server.PendingRebuild = sd.PendingRebuild;
            server.PartsRevealed = sd.PartsRevealed;
            server.OldData = sd.OldData;
            server.Id = sd.Id;
            server.CarriedBy = sd.CarriedBy;
        }

        foreach (var cd in data.Contracts)
        {
            var product = Product.ByName(cd.Product);
            var contract = new Contract(cd.CustomerName, product, cd.AcceptedAtDay, cd.DurationWeeks > 0 ? cd.DurationWeeks : Tuning.DefaultContractWeeks)
            {
                OwnNetwork = cd.OwnNetwork,
                UnreachableSeconds = cd.UnreachableSeconds,
                WeeklyPriceEuro = cd.WeeklyPrice ?? product.WeeklyPriceEuro,
                // Version 1: aktive Aufträge beginnen ihre Laufzeit beim Laden.
                TermStartDay = cd.TermStartDay ?? (cd.Status == ContractStatus.Active ? game.Clock.TotalDays : null),
                Renewals = cd.Renewals,
                SlaMissedThisTerm = cd.SlaMissedThisTerm,
                OfflineSeconds = cd.OfflineSeconds,
                ComplaintSent = cd.ComplaintSent,
                Status = cd.Status,
                CancelReason = cd.CancelReason,
                SlaMissesInARow = cd.SlaMissesInARow,
                ActiveSecondsThisWeek = cd.ActiveSecondsThisWeek,
                UpSecondsThisWeek = cd.UpSecondsThisWeek,
                // vor Version 14 wurde wöchentlich bezahlt: die bisherige Woche kommt mit der nächsten Tagesabrechnung
                ActiveSecondsToday = data.Bank is null ? cd.ActiveSecondsThisWeek : cd.ActiveSecondsToday,
                NoRenewal = cd.NoRenewal,
                MigrationEndsAt = cd.MigrationEndsAt,
                Id = cd.Id,
            };
            foreach (var name in (cd.Server is null ? [] : new[] { cd.Server }).Concat(cd.ExtraServers ?? []))
                contract.Servers.Add(game.FindServer(name) ?? throw new InvalidDataException($"Spielstand: Server {name} fehlt."));
            game._contracts.Add(contract);
        }

        game._inquiries.AddRange(data.Inquiries.Select(i => new Inquiry(
            i.CustomerName, Product.ByName(i.Product), i.Message,
            i.DurationWeeks > 0 ? i.DurationWeeks : Tuning.DefaultContractWeeks, i.ExpiresAtDay, i.OwnNetwork) { Id = i.Id }));
        game._mails.AddRange((data.Mails ?? []).Select(m => new Mail(m.From, m.Subject, m.Body, m.Day)));

        // Version 1–2 kannten keinen Markt: heute neue Inserate.
        game._nextListingId = Math.Max(1, data.NextListingId);
        game.RestoreMarket(data);
        game.RestoreDocuments(data.Documents);
        game.DustSprays = data.DustSprays;
        game._alerts.AddRange((data.Alerts ?? []).Select(a => new Alert(a.Id, a.Day, a.Server, a.Text, a.Critical) { Acknowledged = a.Acknowledged }));
        game._activeAlertKeys.UnionWith(data.ActiveAlertKeys ?? []);
        game._nextAlertId = Math.Max(1, data.NextAlertId);
        game.Terminal.Log.AddRange(data.Terminal.Log);
        game.Terminal.Restore(data.Terminal.Session is null ? null : game.FindServer(data.Terminal.Session), data.Terminal.Cwd);

        if (data.Power is { } pw)
        {
            game.RoomCelsius = pw.RoomCelsius;
            game.DoorOpen = pw.DoorOpen;
            game.OwnsFan = pw.OwnsFan;
            game.FanOn = pw.FanOn;
            game.OwnsAirConditioner = pw.OwnsAirConditioner;
            game.AirConditionerOn = pw.AirConditionerOn;
            game.AdminPcOn = pw.AdminPcOn;
            game.FuseTripped = pw.FuseTripped;
            game.FuseTrips = pw.FuseTrips;
            game._historyTimer = pw.HistoryTimer;
            game.LastDoorOpenDay = pw.LastDoorOpenDay;
            game.RestoreBreakers(pw.BreakersOff, pw.MeterKwh);
        }
        else game.LastDoorOpenDay = game.Clock.TotalDays; // alte Stände: nicht gleich geblendet
        game._history.AddRange((data.History ?? []).Select(h => new HistoryPoint(h.Day, h.RoomCelsius, h.Watts)));
        game.RestorePlayer(data.Player);
        game.RestorePlayers(data.Players);
        game.RestoreBuddy(data.Buddy);
        game.RestoreWeb(data.Web);
        if (data.Garage is { } g)
        {
            game.OwnsCordlessScrewdriver = g.CordlessScrewdriver;
            game.OwnsMagneticBit = g.MagneticBit;
            if (data.Players is null) game._players[0].OwnsLaptop = g.Laptop; // ab Version 15 je Spieler
            if (g.Devices is { Count: > 0 } devices)
            {
                // Getragenes Gerät landet beim Laden auf seinem Standardplatz (Position null).
                game._devices.Clear();
                foreach (var d in devices)
                {
                    // Vor Version 11 gab es nur ein Router- und ein Switch-Modell: Funkloch Kistchen 4 und Weichensteller Weiche 8.
                    var hardware = d.Model is { } name && NetworkCatalog.Find(name) is { } model ? new NetworkDevice(model) : null;
                    var device = new GarageDevice(d.Id, d.Kind, hardware) { Position = d.Position, Uplink = d.Uplink, UplinkRoute = d.UplinkRoute ?? [], Hung = d.Hung };
                    if (device.Hardware is { } hw)
                    {
                        hw.Condition = d.Condition;
                        hw.Id = d.HardwareId;
                        if (d.Broken) hw.Break();
                    }
                    device.DeadPorts.UnionWith(d.DeadPorts ?? []);
                    device.Password = d.Password;
                    device.Forwards.AddRange(d.Forwards ?? []);
                    device.Denied.UnionWith(d.Denied ?? []);
                    foreach (var (id, vlan) in d.Vlans ?? []) device.Vlans[id] = vlan;
                    foreach (var (port, id) in d.PortVlans ?? []) device.PortVlans[port] = id;
                    device.DisabledPorts.UnionWith(d.DisabledPorts ?? []);
                    if (session && d.CarriedBy != 0) (device.Carried, device.CarriedBy, device.Position) = (true, d.CarriedBy, null);
                    game._devices.Add(device);
                }
            }
            else
            {
                for (var i = 1; i < g.PowerStrips; i++) game.AddDevice(DeviceKind.PowerStrip);
                for (var i = 0; i < g.Switches; i++) game.AddDevice(DeviceKind.Switch);
            }
            game.LeftoverScrews = g.LeftoverScrews;
            game._duckIndex = g.DuckIndex;
        }
        game.NameDevices();
        if (data.Version < 11) // Router hingen früher fest am Internet, jetzt an der Internet-Dose
            foreach (var r in game._devices.Where(d => d.Kind == DeviceKind.Router && d.Uplink is null && game.IsPortFree(InternetPort)).Take(1))
                r.Uplink = InternetPort;
        var stackables = game.Stackables.ToDictionary(x => x.StackKey);
        IStackable? Below(string? key) => key is not null && stackables.TryGetValue(key, out var x) ? x : null;
        foreach (var (sd, server) in data.Servers.Zip(game._servers)) server.StackedOn = Below(sd.StackedOn);
        foreach (var dd in data.Garage?.Devices ?? []) if (game.DeviceById(dd.Id) is { } dev) dev.StackedOn = Below(dd.StackedOn);
        if (data.Version < 7)
        {
            foreach (var d in game._devices.Where(d => d.Kind != DeviceKind.Router)) d.Uplink = null; // alte Stände: alles automatisch verkabeln
            game.AutoPlug();
        }
        game.RefreshLinks();
        if (data.Version < 13) // vor den Portfreigaben (D-030): bestehende Kunden bleiben erreichbar, egal welcher Router
            foreach (var c in game._contracts.Where(c => c.Status == ContractStatus.Active))
                foreach (var f in game.MissingForwards(c)) game.Allow(f.Port, f.Server);
        if (data.SideJobs is { } sj)
        {
            game._sideJobOffers.AddRange(sj.Offers.Where(id => SideJobs.Any(j => j.Id == id)));
            game.LastSideJobDay = sj.LastDay;
            game.FlyerJobsDone = sj.FlyerJobsDone;
            game._extraInquiriesTomorrow = sj.ExtraInquiriesTomorrow;
        }
        else game.OfferSideJobs();
        game.Wallet.RestoreTransactions((data.Transactions ?? []).Select(t => new Economy.Transaction(t.Day, t.Text, t.Amount)));

        if (data.Bank is { } bank)
        {
            game._electricityToday = bank.ElectricityToday;
            game._incomeThisWeek = bank.IncomeThisWeek;
            game._loans.AddRange(bank.Loans.Select(l => new Economy.Loan(l.Id, l.Amount, l.Weeks, l.Interest, l.TakenDay) { DaysPaid = l.DaysPaid, Overdue = l.Overdue }));
            game.MissedLoanRates = bank.MissedLoanRates;
            game._nextLoanId = bank.NextLoanId;
            game._dailyStatements.AddRange(bank.Statements.Select(d => new Economy.DailyStatement(d.Day,
                d.Customers.Select(c => (c.Customer, c.Amount)).ToList(), d.Electricity, d.LoanRates, d.LateFees, d.OverdraftInterest)));
        }
        else game._electricityToday = data.ElectricityThisWeek; // alter Stand: Strom der Woche kommt mit der nächsten Tagesabrechnung

        if (data.LastStatement is { } st)
            game.LastStatement = new WeeklyStatement(st.Week, st.Income, st.SlaCredits, st.Electricity, st.ReputationChange, st.CancelledCustomers);
        game._nextId = Math.Max(1, data.NextId); // vor Version 15 sind alle Ids 0 und werden hier vergeben
        game.AssignIds();
        return game;
    }

    private static PartData ToData(Part part) => ((PartData)(part switch
    {
        Chassis c => new ChassisData(c.Name, c.PriceEuro, c.Condition, c.MaxBoard, c.DriveBays, c.HotSwap, c.Watts),
        Motherboard b => new BoardData(b.Name, b.PriceEuro, b.Condition, b.FormFactor, b.Socket, b.Memory, b.CpuSockets, b.RamSlots, b.OnboardNicGbit, b.Watts),
        Cpu c => new CpuData(c.Name, c.PriceEuro, c.Condition, c.Socket, c.Cores, c.Watts),
        Ram r => new RamData(r.Name, r.PriceEuro, r.Condition, r.Generation, r.SizeGb, r.Watts),
        Drive d => new DriveData(d.Name, d.PriceEuro, d.Condition, d.SizeGb, d.Watts, d.Ssd),
        PowerSupply p => new PsuData(p.Name, p.PriceEuro, p.Condition, p.CapacityWatts),
        NetworkCard n => new NicData(n.Name, n.PriceEuro, n.Condition, n.Gbit, n.Watts),
        NetworkDevice n => new NetDeviceData(n.Name, n.PriceEuro, n.Condition),
        _ => throw new InvalidOperationException($"Unbekannter Teiltyp {part.GetType().Name}"),
    })) with { Broken = part.IsBroken, Id = part.Id };

    private static Part FromData(PartData data)
    {
        Part part = data switch
        {
            ChassisData c => new Chassis(c.Name, c.Price, c.MaxBoard, c.DriveBays, c.HotSwap, c.Watts),
            BoardData b => new Motherboard(b.Name, b.Price, b.FormFactor, b.Socket, b.Memory, b.CpuSockets, b.RamSlots, b.OnboardNicGbit, b.Watts),
            CpuData c => new Cpu(c.Name, c.Price, c.Socket, c.Cores, c.Watts),
            RamData r => new Ram(r.Name, r.Price, r.Generation, r.SizeGb, r.Watts),
            DriveData d => new Drive(d.Name, d.Price, d.SizeGb, d.Watts, ssd: d.Ssd),
            PsuData p => new PowerSupply(p.Name, p.Price, p.CapacityWatts),
            NicData n => new NetworkCard(n.Name, n.Price, n.Gbit, n.Watts),
            NetDeviceData n => new NetworkDevice(NetworkCatalog.Find(n.Name) ?? throw new InvalidDataException($"Unbekanntes Netzwerkgerät {n.Name} im Spielstand.")),
            _ => throw new InvalidDataException("Unbekannter Teiltyp im Spielstand."),
        };
        part.Condition = data.Condition;
        part.Id = data.Id;
        if (data.Broken) part.Break();
        return part;
    }

}
