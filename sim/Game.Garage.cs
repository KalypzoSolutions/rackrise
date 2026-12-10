using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Ausrüstung, die man in der Blechbude oder im Bitbasar kaufen kann (nicht Teile).</summary>
public enum Equipment
{
    Fan,
    AirConditioner,
    PowerStrip,
    NetworkSwitch,
    CordlessScrewdriver,
    MagneticBit,
    Laptop,
    Cot,
    Sofa,
    CoffeeMachine,
    DustSpray,
}

/// <summary>Ein Angebot im Laden (Blechbude „Garage & Werkzeug“ oder Bitbasar „Sonstiges“).</summary>
public sealed record EquipmentOffer(Equipment Item, string Name, string Description, decimal PriceEuro, string Shop);

/// <summary>Garage: Werkzeug, Regal, Steckdosenleisten, Router, Tragen und Anschließen (Zusammenbau Regeln 11–13).</summary>
public sealed partial class Game
{
    /// <summary>Werkzeug: Akkuschrauber (schneller) und Magnet-Bit (keine runterfallenden Schrauben).</summary>
    public bool OwnsCordlessScrewdriver { get; private set; }
    public bool OwnsMagneticBit { get; private set; }

    /// <summary>Laptop (D-005): Konsole überall per Taste. Jeder Spieler hat seinen eigenen (Mehrspieler Regel 4).</summary>
    public bool OwnsLaptop => ActingPlayer.OwnsLaptop;

    /// <summary>Steckdosenleisten (je 6 Plätze), Router und Switches (Ports je Modell, D-029); tragbar und frei aufstellbar (D-018).</summary>
    // Start: Leiste steckt in der Wandsteckdose an der Werkbank (socket_bench), der Funkloch Kistchen 4 an der Internet-Dose.
    private readonly List<GarageDevice> _devices =
    [
        new(1, DeviceKind.PowerStrip) { Uplink = new PortRef(WallId, 1), Live = true, HostName = "strip1" },
        new(2, DeviceKind.Router) { Uplink = InternetPort, Live = true, HostName = "router1" },
    ];

    public IReadOnlyList<GarageDevice> Devices => _devices;
    public int PowerStrips => _devices.Count(d => d.Kind == DeviceKind.PowerStrip);
    public int NetworkSwitches => _devices.Count(d => d.Kind == DeviceKind.Switch);
    public GarageDevice? CarriedDevice => _devices.FirstOrDefault(IsCarriedByMe);

    private GarageDevice AddDevice(DeviceKind kind, NetworkDevice? hardware = null)
    {
        var device = new GarageDevice(_devices.Count == 0 ? 1 : _devices.Max(d => d.Id) + 1, kind, hardware);
        _devices.Add(device);
        NameDevices();
        return device;
    }

    /// <summary>Kurznamen router1, switch1, strip1 … nach Art und Id.</summary>
    private void NameDevices()
    {
        foreach (var group in _devices.GroupBy(d => d.Kind))
        {
            var prefix = group.Key switch { DeviceKind.Router => "router", DeviceKind.Switch => "switch", _ => "strip" };
            var n = 1;
            foreach (var d in group.OrderBy(d => d.Id)) d.HostName = $"{prefix}{n++}";
        }
    }

    public GarageDevice? FindDevice(string hostName) => _devices.FirstOrDefault(d => d.HostName.Equals(hostName, StringComparison.OrdinalIgnoreCase));

    /// <summary>Übrig gebliebene Schrauben (Gag, Regel 11: nach jedem Server bleibt eine übrig).</summary>
    public int LeftoverScrews { get; private set; }

    /// <summary>Server, den der handelnde Spieler gerade trägt.</summary>
    public Server? CarriedServer => _servers.FirstOrDefault(IsCarriedByMe);

    private bool IsCarriedByMe(Server s) => s.Location == ServerLocation.Carried && s.CarriedBy == ActingPlayer.Id;

    /// <summary>Trägt es der handelnde (beim Anzeigen: der lokale) Spieler?</summary>
    public bool IsCarriedByMe(GarageDevice d) => d.Carried && d.CarriedBy == ActingPlayer.Id;

    /// <summary>Wer trägt es gerade? Für „Ludo trägt kiste2.“ (Regel 5).</summary>
    private string Carrier(int playerId) => PlayerById(playerId)?.Name ?? "Jemand";

    public int PowerSockets => PowerStrips * Tuning.PowerStripSockets;
    public int NetworkPorts => _devices.Where(d => d.Kind is DeviceKind.Router or DeviceKind.Switch).Sum(d => d.Ports);
    /// <summary>Belegte Plätze an Leisten (Server ohne Platz aus alten Ständen zählen mit, Wandsteckdosen nicht).</summary>
    public int UsedPowerSockets =>
        _servers.Count(s => s.PowerPlugged && (s.PowerPort is null || s.PowerPort.DeviceId != WallId)) +
        _devices.Count(d => d.Uplink is { DeviceId: not WallId } && d.Kind == DeviceKind.PowerStrip);
    public int UsedNetworkPorts => _servers.Count(s => s.NetworkPlugged) + _devices.Count(d => d.Kind == DeviceKind.Switch && d.Uplink is not null);

    /// <summary>Sekunden pro Schraube: Schraubendreher oder Akkuschrauber, müde × 1,5.</summary>
    public double ScrewSeconds => (OwnsCordlessScrewdriver ? Tuning.ScrewSecondsCordless : Tuning.ScrewSecondsScrewdriver) * WorkFactor;

    public double CableSeconds => Tuning.CableSeconds * WorkFactor;

    public double InstallSeconds => Tuning.PartInstallSeconds * WorkFactor;

    /// <summary>Alles, was es an Ausrüstung zu kaufen gibt.</summary>
    public static IReadOnlyList<EquipmentOffer> EquipmentOffers { get; } =
    [
        new(Equipment.Fan, "Standventilator „Windmacher“", "−3 °C in der Garage, 50 W. Brummt beruhigend.", Tuning.FanEuro, "blechbude"),
        new(Equipment.AirConditioner, "Mobiles Klimagerät „Eisbär 9000“", "−10 °C, 900 W. Der Schlauch muss aus dem Fenster.", Tuning.AirConditionerEuro, "blechbude"),
        new(Equipment.PowerStrip, "Steckdosenleiste 6-fach", "6 weitere Stecker. Kommt ausgesteckt neben dem Tor an: Kabel in eine Wandsteckdose. Bitte nicht kaskadieren. (Wir wissen, dass du es tust.)", Tuning.PowerStripEuro, "blechbude"),
        new(Equipment.NetworkSwitch, NetworkCatalog.Weiche8.Name, "8 weitere Netzwerk-Ports, blinkt hübsch. Kommt sofort per Lastenrad, ausgesteckt: ein Kabel zum Router, belegt dort einen Port.", NetworkCatalog.Weiche8.ListPriceEuro, "blechbude"),
        new(Equipment.CordlessScrewdriver, "Akkuschrauber „Drehmoment-Dieter“", "Schraubt dreimal so schnell wie von Hand.", Tuning.CordlessScrewdriverEuro, "blechbude"),
        new(Equipment.MagneticBit, "Magnet-Bit", "Schrauben fallen nicht mehr runter. Fast schon langweilig.", Tuning.MagneticBitEuro, "blechbude"),
        new(Equipment.Laptop, "Laptop „Klappkiste“ (gebraucht)", "Konsole überall in der Garage, per Taste L. Aufkleber inklusive.", Tuning.LaptopEuro, "blechbude"),
        new(Equipment.Sofa, "Matratzen-Topper „Durchhalter“", $"+{Tuning.EnergyPerHourSofa:0} Energie pro Stunde Schlaf. Riecht neu.", Tuning.SofaEuro, "blechbude"),
        new(Equipment.Cot, "Matratze, kaum benutzt", $"+{Tuning.EnergyPerHourCot:0} Energie pro Stunde Schlaf. Riecht nur ein bisschen.", Tuning.CotEuro, "bitbasar"),
        new(Equipment.CoffeeMachine, "Kaffeemaschine „Brühbert“", "Ersatz für die alte. Brüht wie neu, weil neu.", Tuning.CoffeeMachineEuro, "bitbasar"),
        new(Equipment.DustSpray, "Druckluftspray", "Zum Entstauben (+20 Zustand für Lüfter und Netzteil).", Tuning.DustSprayEuro, "bitbasar"),
    ];

    /// <summary>Hat man das schon (für einmalige Sachen)?</summary>
    public bool Owns(Equipment item) => item switch
    {
        Equipment.Fan => OwnsFan,
        Equipment.AirConditioner => OwnsAirConditioner,
        Equipment.CordlessScrewdriver => OwnsCordlessScrewdriver,
        Equipment.MagneticBit => OwnsMagneticBit,
        Equipment.Laptop => OwnsLaptop,
        Equipment.Cot => Bed >= Bed.Cot,
        Equipment.Sofa => Bed >= Bed.Sofa,
        Equipment.CoffeeMachine => !CoffeeMachineBroken,
        _ => false,
    };

    /// <summary>Ausrüstung kaufen. Kommt sofort (die Blechbude liefert per Lastenrad).</summary>
    internal ActionResult BuyEquipment(Equipment item)
    {
        switch (item)
        {
            case Equipment.Fan: return BuyFan();
            case Equipment.AirConditioner: return BuyAirConditioner();
            case Equipment.DustSpray: return BuyDustSpray();
            case Equipment.CoffeeMachine: return BuyCoffeeMachine();
        }
        var offer = EquipmentOffers.First(o => o.Item == item);
        if (Owns(item)) return ActionResult.Fail("Hast du schon.");
        if (!Wallet.TrySpend(offer.PriceEuro, $"{(offer.Shop == "bitbasar" ? "Bitbasar" : "Blechbude")}: {offer.Name}")) return NoMoney();
        switch (item)
        {
            case Equipment.PowerStrip: AddDevice(DeviceKind.PowerStrip); break;
            case Equipment.NetworkSwitch: AddDevice(DeviceKind.Switch); break;
            case Equipment.CordlessScrewdriver: OwnsCordlessScrewdriver = true; break;
            case Equipment.MagneticBit: OwnsMagneticBit = true; break;
            case Equipment.Laptop: ActingPlayer.OwnsLaptop = true; break;
            case Equipment.Cot: Bed = Bed.Cot; break;
            case Equipment.Sofa: Bed = Bed.Sofa; break;
        }
        MarketVersion++;
        return ActionResult.Success;
    }

    // ---------- Werkbank ----------

    /// <summary>Teil an der Werkbank festmachen oder lösen (Schraube, Hebel, Kabel). Liefert true, wenn eine Schraube runtergefallen ist.</summary>
    internal ActionResult<bool> ToggleStep(Server server, Part part, string step, bool undo = false)
    {
        if (CanWorkOn(server, part) is { Ok: false } where) return ActionResult<bool>.Fail(where.Reason!);
        var wasClosed = server.IsClosed;
        var result = server.ToggleStep(part, step, undo);
        if (!result.Ok) return ActionResult<bool>.Fail(result.Reason!);
        if (!wasClosed && server.IsClosed && server.IsComplete) LeftoverScrews++;
        if (!server.SidePanelOn) Reveal(server); // aufgeschraubt: jetzt sieht man, was drin ist
        // Ohne Magnet-Bit fällt ab und zu eine Schraube runter (Regel 11). Kein Schaden, nur Suchen.
        var dropped = Assembly.IsScrew(step) && !undo && !OwnsMagneticBit && Random.Chance(Tuning.ScrewDropChance);
        return ActionResult<bool>.Success(dropped);
    }

    /// <summary>
    /// Wo an einem Teil geschraubt werden darf (Regel 14, D-023): an der Werkbank alles; am Aufstellort (Regal oder frei)
    /// Seitenteil, Platten und RAM bei ausgeschaltetem Server; Platten in Hot-Swap-Schächten auch im Betrieb.
    /// </summary>
    public static ActionResult CanWorkOn(Server server, Part part)
    {
        if (server.Location == ServerLocation.Workbench) return ActionResult.Success;
        if (part is Drive && server.Chassis?.HotSwap == true) return ActionResult.Success;
        if (!server.IsPlaced) return ActionResult.Fail("Erst abstellen.");
        if (part is not (Drive or Ram or Chassis)) return ActionResult.Fail($"{Catalog.KindOf(part)} tauschen geht nur an der Werkbank.");
        if (server.IsPoweredOn) return ActionResult.Fail("Erst ausschalten. Am laufenden Server schraubt man nicht.");
        return ActionResult.Success;
    }

    /// <summary>Sichtprüfung (Taste F): alle offenen Stecker und fehlenden Schrauben.</summary>
    public static IReadOnlyList<AssemblyIssue> Inspect(Server server) => server.Issues.ToList();

    // ---------- Tragen (Regel 12) ----------

    /// <summary>Server aufheben: von der Werkbank (auch offen oder unfertig), aus dem Regal oder vom Boden. Nur ausgeschaltet.</summary>
    internal ActionResult PickUp(Server server)
    {
        if (CarriedServer is { } carried) return ActionResult.Fail($"Du trägst schon {carried.Name}. Zwei Server schafft nur Kalle. Sagt er.");
        if (CarriedDevice is { } device) return ActionResult.Fail($"Erst {device.Name} abstellen.");
        if (server.Location == ServerLocation.Carried) return ActionResult.Fail($"{Carrier(server.CarriedBy)} trägt {server.Name} gerade.");
        if (server.IsPoweredOn) return ActionResult.Fail("Erst ausschalten. Laufende Server trägt man nicht spazieren.");
        if (CanLift(server) is { Ok: false } stacked) return stacked;
        // Auch offen oder halb gebaut tragbar (UX-Update); weiterbauen geht nur an der Werkbank (Regel 14).
        Unplug(server, power: true, keepRoute: false);
        Unplug(server, power: false, keepRoute: false);
        server.RackSlot = null;
        server.Position = null;
        server.StackedOn = null;
        server.Location = ServerLocation.Carried;
        server.CarriedBy = ActingPlayer.Id;
        if (server.BoardUnscrewed) server.WobblyAfterCarry = true;
        return ActionResult.Success;
    }

    /// <summary>Freie Regalplätze 0–11.</summary>
    public bool IsShelfSlotFree(int slot) =>
        slot is >= 0 and < Tuning.ShelfSlots && !_servers.Any(s => s.Location == ServerLocation.Rack && s.RackSlot == slot);

    /// <summary>Erster freier Regalplatz, sonst null.</summary>
    public int? FirstFreeShelfSlot()
    {
        for (var slot = 0; slot < Tuning.ShelfSlots; slot++)
            if (IsShelfSlotFree(slot)) return slot;
        return null;
    }

    /// <summary>Getragenen Server auf einen freien Regalplatz schieben.</summary>
    internal ActionResult PlaceInRack(Server server, int slot)
    {
        if (!IsCarriedByMe(server)) return ActionResult.Fail("Den Server trägst du gerade nicht.");
        if (!IsShelfSlotFree(slot)) return ActionResult.Fail("Der Platz ist belegt.");
        server.Location = ServerLocation.Rack;
        server.RackSlot = slot;
        return ActionResult.Success;
    }

    /// <summary>Getragenen Server frei im Raum abstellen (Taste G, D-018). Ob der Platz frei ist, prüft der Client per Kollision.</summary>
    internal ActionResult PutDown(Server server, Placement? at = null)
    {
        if (!IsCarriedByMe(server)) return ActionResult.Fail("Den Server trägst du gerade nicht.");
        server.Location = ServerLocation.Floor;
        server.Position = at;
        return ActionResult.Success;
    }

    /// <summary>Automatisch absetzen (Einschlafen, Hinlegen, Nebenjob): erst ein freier Regalplatz, sonst Standardplatz des Clients.</summary>
    internal void SetDownCarried(PlayerState player)
    {
        var before = _acting;
        _acting = player;
        try
        {
            if (CarriedDevice is { } device) (device.Carried, device.Position) = (false, null); // auf seinen Standardplatz
            if (CarriedServer is not { } server) return;
            if (FirstFreeShelfSlot() is { } slot) PlaceInRack(server, slot);
            else PutDown(server);
        }
        finally { _acting = before; }
    }

    /// <summary>Getragenen Server zurück auf die Werkbank legen (zum Umbauen).</summary>
    internal ActionResult PutOnWorkbench(Server server)
    {
        if (!IsCarriedByMe(server)) return ActionResult.Fail("Den Server trägst du gerade nicht.");
        if (WorkbenchServer is { } other) return ActionResult.Fail($"Auf der Werkbank liegt schon {other.Name}.");
        server.Location = ServerLocation.Workbench;
        Reveal(server);
        return ActionResult.Success;
    }

    /// <summary>Leiste, Router oder Switch aufheben. Die Stecker bleiben drin, die Kabel gehen mit (keine Kabellängen, Regel 13).</summary>
    internal ActionResult PickUpDevice(GarageDevice device)
    {
        if (CarriedServer is { } server) return ActionResult.Fail($"Du trägst schon {server.Name}.");
        if (CarriedDevice is { } other) return ActionResult.Fail($"Du trägst schon {other.Name}.");
        if (device.Carried) return ActionResult.Fail($"{Carrier(device.CarriedBy)} trägt {device.Name} gerade.");
        if (CanLift(device) is { Ok: false } stacked) return stacked;
        device.Carried = true;
        device.CarriedBy = ActingPlayer.Id;
        device.Position = null;
        device.StackedOn = null;
        return ActionResult.Success;
    }

    /// <summary>Getragenes Gerät frei abstellen (Taste G).</summary>
    internal ActionResult PutDownDevice(GarageDevice device, Placement at)
    {
        if (!IsCarriedByMe(device)) return ActionResult.Fail($"{device.Name} trägst du gerade nicht.");
        device.Carried = false;
        device.Position = at;
        return ActionResult.Success;
    }
}
