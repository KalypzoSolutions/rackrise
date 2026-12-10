using System.Text.Json;
using System.Text.Json.Serialization;
using RackRise.Sim.Customers;
using RackRise.Sim.Market;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Eine Änderung an der Welt als kleines, speicherbares Record (docs/features/multiplayer/design.md, Technik 1).
/// Der Client ändert die Welt nur über <see cref="Game.Execute(GameCommand)"/>. Verweise gehen über feste Ids
/// (<see cref="Game.AssignIds"/>) oder Namen, nie über Objekte oder Listenplätze.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "cmd")]
[JsonDerivedType(typeof(AddServer), nameof(AddServer))]
[JsonDerivedType(typeof(StartServerOnWorkbench), nameof(StartServerOnWorkbench))]
[JsonDerivedType(typeof(InstallPart), nameof(InstallPart))]
[JsonDerivedType(typeof(RemovePart), nameof(RemovePart))]
[JsonDerivedType(typeof(ToggleStep), nameof(ToggleStep))]
[JsonDerivedType(typeof(StripPart), nameof(StripPart))]
[JsonDerivedType(typeof(DisposePart), nameof(DisposePart))]
[JsonDerivedType(typeof(SellPart), nameof(SellPart))]
[JsonDerivedType(typeof(RenameServer), nameof(RenameServer))]
[JsonDerivedType(typeof(PowerOn), nameof(PowerOn))]
[JsonDerivedType(typeof(PowerOff), nameof(PowerOff))]
[JsonDerivedType(typeof(StartRebuild), nameof(StartRebuild))]
[JsonDerivedType(typeof(Dust), nameof(Dust))]
[JsonDerivedType(typeof(PickUp), nameof(PickUp))]
[JsonDerivedType(typeof(PlaceInRack), nameof(PlaceInRack))]
[JsonDerivedType(typeof(PutDown), nameof(PutDown))]
[JsonDerivedType(typeof(PutOnWorkbench), nameof(PutOnWorkbench))]
[JsonDerivedType(typeof(StoreServer), nameof(StoreServer))]
[JsonDerivedType(typeof(PickUpDevice), nameof(PickUpDevice))]
[JsonDerivedType(typeof(PutDownDevice), nameof(PutDownDevice))]
[JsonDerivedType(typeof(StackOn), nameof(StackOn))]
[JsonDerivedType(typeof(ConnectCable), nameof(ConnectCable))]
[JsonDerivedType(typeof(DisconnectCable), nameof(DisconnectCable))]
[JsonDerivedType(typeof(RerouteCable), nameof(RerouteCable))]
[JsonDerivedType(typeof(PlugIn), nameof(PlugIn))]
[JsonDerivedType(typeof(PlugDevice), nameof(PlugDevice))]
[JsonDerivedType(typeof(UnplugDevice), nameof(UnplugDevice))]
[JsonDerivedType(typeof(RerouteDevice), nameof(RerouteDevice))]
[JsonDerivedType(typeof(RestartDevice), nameof(RestartDevice))]
[JsonDerivedType(typeof(ResetDevice), nameof(ResetDevice))]
[JsonDerivedType(typeof(ChangePassword), nameof(ChangePassword))]
[JsonDerivedType(typeof(SetPort), nameof(SetPort))]
[JsonDerivedType(typeof(AddVlan), nameof(AddVlan))]
[JsonDerivedType(typeof(RemoveVlan), nameof(RemoveVlan))]
[JsonDerivedType(typeof(AssignVlan), nameof(AssignVlan))]
[JsonDerivedType(typeof(AllowPort), nameof(AllowPort))]
[JsonDerivedType(typeof(DenyPort), nameof(DenyPort))]
[JsonDerivedType(typeof(FixReachability), nameof(FixReachability))]
[JsonDerivedType(typeof(AcceptInquiry), nameof(AcceptInquiry))]
[JsonDerivedType(typeof(DeclineInquiry), nameof(DeclineInquiry))]
[JsonDerivedType(typeof(Provision), nameof(Provision))]
[JsonDerivedType(typeof(Migrate), nameof(Migrate))]
[JsonDerivedType(typeof(CancelContract), nameof(CancelContract))]
[JsonDerivedType(typeof(SetNoRenewal), nameof(SetNoRenewal))]
[JsonDerivedType(typeof(TakeLoan), nameof(TakeLoan))]
[JsonDerivedType(typeof(RepayLoan), nameof(RepayLoan))]
[JsonDerivedType(typeof(BuyListing), nameof(BuyListing))]
[JsonDerivedType(typeof(Bid), nameof(Bid))]
[JsonDerivedType(typeof(Haggle), nameof(Haggle))]
[JsonDerivedType(typeof(AddListingToCart), nameof(AddListingToCart))]
[JsonDerivedType(typeof(RemoveListingFromCart), nameof(RemoveListingFromCart))]
[JsonDerivedType(typeof(AddDealerItemToCart), nameof(AddDealerItemToCart))]
[JsonDerivedType(typeof(AddDealerKitToCart), nameof(AddDealerKitToCart))]
[JsonDerivedType(typeof(RemoveDealerItemFromCart), nameof(RemoveDealerItemFromCart))]
[JsonDerivedType(typeof(CheckoutBitbasar), nameof(CheckoutBitbasar))]
[JsonDerivedType(typeof(CheckoutBlechbude), nameof(CheckoutBlechbude))]
[JsonDerivedType(typeof(CancelParcel), nameof(CancelParcel))]
[JsonDerivedType(typeof(BuyPackpferd), nameof(BuyPackpferd))]
[JsonDerivedType(typeof(BuyEquipment), nameof(BuyEquipment))]
[JsonDerivedType(typeof(SaveSearch), nameof(SaveSearch))]
[JsonDerivedType(typeof(RemoveSearch), nameof(RemoveSearch))]
[JsonDerivedType(typeof(ToggleWatch), nameof(ToggleWatch))]
[JsonDerivedType(typeof(RemoveWatch), nameof(RemoveWatch))]
[JsonDerivedType(typeof(ToggleBookmark), nameof(ToggleBookmark))]
[JsonDerivedType(typeof(SetCompanyName), nameof(SetCompanyName))]
[JsonDerivedType(typeof(SetBreaker), nameof(SetBreaker))]
[JsonDerivedType(typeof(ResetFuse), nameof(ResetFuse))]
[JsonDerivedType(typeof(SetDoor), nameof(SetDoor))]
[JsonDerivedType(typeof(SetFan), nameof(SetFan))]
[JsonDerivedType(typeof(SetAirConditioner), nameof(SetAirConditioner))]
[JsonDerivedType(typeof(PowerOnAdminPc), nameof(PowerOnAdminPc))]
[JsonDerivedType(typeof(ShutDownAdminPc), nameof(ShutDownAdminPc))]
[JsonDerivedType(typeof(BrewCoffee), nameof(BrewCoffee))]
[JsonDerivedType(typeof(RepairCoffeeMachine), nameof(RepairCoffeeMachine))]
[JsonDerivedType(typeof(LieDown), nameof(LieDown))]
[JsonDerivedType(typeof(WakeUp), nameof(WakeUp))]
[JsonDerivedType(typeof(SetWakeOnCriticalAlert), nameof(SetWakeOnCriticalAlert))]
[JsonDerivedType(typeof(DoSideJob), nameof(DoSideJob))]
[JsonDerivedType(typeof(Acknowledge), nameof(Acknowledge))]
[JsonDerivedType(typeof(AcknowledgeAll), nameof(AcknowledgeAll))]
[JsonDerivedType(typeof(ChatToBuddy), nameof(ChatToBuddy))]
[JsonDerivedType(typeof(MuteBuddy), nameof(MuteBuddy))]
[JsonDerivedType(typeof(SaveDocument), nameof(SaveDocument))]
[JsonDerivedType(typeof(DeleteDocument), nameof(DeleteDocument))]
[JsonDerivedType(typeof(TerminalInput), nameof(TerminalInput))]
[JsonDerivedType(typeof(TerminalClick), nameof(TerminalClick))]
[JsonDerivedType(typeof(Cheat), nameof(Cheat))]
[JsonDerivedType(typeof(Join), nameof(Join))]
[JsonDerivedType(typeof(AskDuck), nameof(AskDuck))]
[JsonDerivedType(typeof(Leave), nameof(Leave))]
public abstract record GameCommand
{
    /// <summary>Wer den Befehl gibt (Mehrspieler); im Einzelspieler Spieler 1.</summary>
    public int Player { get; init; } = 1;

    internal abstract ActionResult Run(Game g);

    /// <summary>Sofort ausführen; Ergebnis als <see cref="ActionResult"/> bzw. <see cref="ActionResult{T}"/>.</summary>
    internal virtual object Boxed(Game g) => g.As(this, () => Run(g), ActionResult.Fail);

    internal virtual object Failed(string reason) => ActionResult.Fail(reason);

    /// <summary>In der Sitzung: ein kaputter Befehl wirft bei allen gleich und wird bei allen gleich zum Fehlschlag, statt das Spiel zu beenden.</summary>
    internal object BoxedSafely(Game g)
    {
        try { return Boxed(g); }
        catch (Exception e) when (e is not OutOfMemoryException) { return Failed($"Das ging schief ({e.GetType().Name})."); }
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static GameCommand FromJson(string json) =>
        JsonSerializer.Deserialize<GameCommand>(json, Json) ?? throw new InvalidDataException("Leerer Befehl.");

    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };
}

/// <summary>Befehl mit Rückgabewert (z. B. Konsolen-Ausgabe). Im Mehrspieler kommt der Wert erst mit der Bestätigung.</summary>
public abstract record GameCommand<T> : GameCommand
{
    internal abstract ActionResult<T> RunFor(Game g);

    internal sealed override object Boxed(Game g) => g.As(this, () => RunFor(g), ActionResult<T>.Fail);

    internal sealed override object Failed(string reason) => ActionResult<T>.Fail(reason);

    internal sealed override ActionResult Run(Game g)
    {
        var r = RunFor(g);
        return new ActionResult(r.Ok, r.Reason);
    }
}

// ---------- Server und Teile ----------
public sealed record AddServer(string Name) : GameCommand<Server>
{ internal override ActionResult<Server> RunFor(Game g) => ActionResult<Server>.Success(g.AddServer(Name)); }
public sealed record StartServerOnWorkbench(string? Name = null) : GameCommand<Server>
{ internal override ActionResult<Server> RunFor(Game g) => g.StartServerOnWorkbench(Name); }
public sealed record InstallPart(int Server, int Part, bool HandsOn = false) : GameCommand
{ internal override ActionResult Run(Game g) => g.InstallPart(g.S(Server), g.P(Part), HandsOn); }
public sealed record RemovePart(int Server, int Part, bool HandsOn = false) : GameCommand
{ internal override ActionResult Run(Game g) => g.RemovePart(g.S(Server), g.P(Part), HandsOn); }
/// <summary>Schraube, Hebel oder Kabel an der Werkbank. Wert: eine Schraube ist runtergefallen.</summary>
public sealed record ToggleStep(int Server, int Part, string Step, bool Undo = false) : GameCommand<bool>
{ internal override ActionResult<bool> RunFor(Game g) => g.ToggleStep(g.S(Server), g.P(Part), Step, Undo); }
public sealed record StripPart(int Server, int Part) : GameCommand
{ internal override ActionResult Run(Game g) => g.StripPart(g.S(Server), g.P(Part)); }
public sealed record DisposePart(int Part) : GameCommand
{ internal override ActionResult Run(Game g) => g.Dispose(g.P(Part)); }
public sealed record SellPart(int Part) : GameCommand
{ internal override ActionResult Run(Game g) => g.Sell(g.P(Part)); }
public sealed record RenameServer(int Server, string Name) : GameCommand
{ internal override ActionResult Run(Game g) => g.RenameServer(g.S(Server), Name); }
public sealed record PowerOn(int Server) : GameCommand
{ internal override ActionResult Run(Game g) => g.PowerOn(g.S(Server)); }
/// <summary>Hart ausschalten (Knopf lange drücken).</summary>
public sealed record PowerOff(int Server) : GameCommand
{ internal override ActionResult Run(Game g) { g.S(Server).PowerOff(); return ActionResult.Success; } }
public sealed record StartRebuild(int Server, int Drive) : GameCommand
{ internal override ActionResult Run(Game g) => g.P(Drive) is Parts.Drive d ? g.StartRebuild(g.S(Server), d) : ActionResult.Fail("Das ist keine Platte."); }
public sealed record Dust(int Server) : GameCommand
{ internal override ActionResult Run(Game g) => g.Dust(g.S(Server)); }

// ---------- Tragen und Abstellen ----------
public sealed record PickUp(int Server) : GameCommand
{ internal override ActionResult Run(Game g) => g.PickUp(g.S(Server)); }
public sealed record PlaceInRack(int Server, int Slot) : GameCommand
{ internal override ActionResult Run(Game g) => g.PlaceInRack(g.S(Server), Slot); }
public sealed record PutDown(int Server, Placement? At = null) : GameCommand
{ internal override ActionResult Run(Game g) => g.PutDown(g.S(Server), At); }
public sealed record PutOnWorkbench(int Server) : GameCommand
{ internal override ActionResult Run(Game g) => g.PutOnWorkbench(g.S(Server)); }
public sealed record StoreServer(int Server) : GameCommand
{ internal override ActionResult Run(Game g) => g.StoreServer(g.S(Server)); }
public sealed record PickUpDevice(int Device) : GameCommand
{ internal override ActionResult Run(Game g) => g.PickUpDevice(g.D(Device)); }
public sealed record PutDownDevice(int Device, Placement At) : GameCommand
{ internal override ActionResult Run(Game g) => g.PutDownDevice(g.D(Device), At); }
/// <summary>Getragenes obendrauf stellen. Oben und unten je ein Server oder ein Gerät (das andere 0).</summary>
public sealed record StackOn(int TopServer, int TopDevice, int BelowServer, int BelowDevice, Placement At, double RelYawDegrees = 0, double OffsetX = 0, double OffsetZ = 0) : GameCommand
{
    internal override ActionResult Run(Game g) =>
        g.StackOn(TopServer != 0 ? g.S(TopServer) : g.D(TopDevice), BelowServer != 0 ? g.S(BelowServer) : g.D(BelowDevice), At, RelYawDegrees, OffsetX, OffsetZ);
}

// ---------- Kabel und Netz ----------
public sealed record ConnectCable(int Server, bool Power, PortRef? Port = null, IReadOnlyList<CablePoint>? Route = null) : GameCommand
{ internal override ActionResult Run(Game g) => Power ? g.ConnectPower(g.S(Server), Port, Route) : g.ConnectNetwork(g.S(Server), Port, Route); }
public sealed record DisconnectCable(int Server, bool Power) : GameCommand
{
    internal override ActionResult Run(Game g)
    {
        if (Power) g.DisconnectPower(g.S(Server)); else g.DisconnectNetwork(g.S(Server));
        return ActionResult.Success;
    }
}
public sealed record RerouteCable(int Server, bool Power, IReadOnlyList<CablePoint> Route, PortRef? Port = null) : GameCommand
{ internal override ActionResult Run(Game g) => g.RerouteCable(g.S(Server), Power, Route, Port); }
/// <summary>Strom und Netz am nächsten freien Platz.</summary>
public sealed record PlugIn(int Server) : GameCommand
{ internal override ActionResult Run(Game g) => g.PlugIn(g.S(Server)); }
public sealed record PlugDevice(int Device, PortRef Port, IReadOnlyList<CablePoint>? Route = null) : GameCommand
{ internal override ActionResult Run(Game g) => g.PlugDevice(g.D(Device), Port, Route); }
public sealed record UnplugDevice(int Device) : GameCommand
{ internal override ActionResult Run(Game g) { g.UnplugDevice(g.D(Device)); return ActionResult.Success; } }
public sealed record RerouteDevice(int Device, IReadOnlyList<CablePoint> Route, PortRef? Port = null) : GameCommand
{ internal override ActionResult Run(Game g) => g.RerouteDevice(g.D(Device), Route, Port); }
public sealed record RestartDevice(int Device) : GameCommand
{ internal override ActionResult Run(Game g) => g.RestartDevice(g.D(Device)); }
public sealed record ResetDevice(int Device) : GameCommand
{ internal override ActionResult Run(Game g) => g.ResetDevice(g.D(Device)); }
public sealed record ChangePassword(int Device, string Password) : GameCommand
{ internal override ActionResult Run(Game g) => g.ChangePassword(g.D(Device), Password); }
public sealed record SetPort(int Device, int Port, bool Up) : GameCommand
{ internal override ActionResult Run(Game g) => g.SetPort(g.D(Device), Port, Up); }
public sealed record AddVlan(int Device, int Vlan, string Name) : GameCommand
{ internal override ActionResult Run(Game g) => g.AddVlan(g.D(Device), Vlan, Name); }
public sealed record RemoveVlan(int Device, int Vlan) : GameCommand
{ internal override ActionResult Run(Game g) => g.RemoveVlan(g.D(Device), Vlan); }
public sealed record AssignVlan(int Device, int Port, int Vlan) : GameCommand
{ internal override ActionResult Run(Game g) => g.AssignVlan(g.D(Device), Port, Vlan); }
/// <summary>Portfreigabe am Router (D-030); Server per Name wie in der Router-Oberfläche.</summary>
public sealed record AllowPort(int Port, string ServerName) : GameCommand
{ internal override ActionResult Run(Game g) => g.Allow(Port, ServerName); }
public sealed record DenyPort(int Port, string ServerName) : GameCommand
{ internal override ActionResult Run(Game g) => g.Deny(Port, ServerName); }
public sealed record FixReachability(int Contract) : GameCommand
{ internal override ActionResult Run(Game g) => g.FixReachability(g.C(Contract)); }

// ---------- Kunden und Bank ----------
public sealed record AcceptInquiry(int Inquiry) : GameCommand<Contract>
{
    internal override ActionResult<Contract> RunFor(Game g)
    {
        var inquiry = g.I(Inquiry);
        return g.CanAccept(inquiry) is { Ok: false } no ? ActionResult<Contract>.Fail(no.Reason!) : ActionResult<Contract>.Success(g.AcceptInquiry(inquiry));
    }
}
public sealed record DeclineInquiry(int Inquiry) : GameCommand
{ internal override ActionResult Run(Game g) { g.DeclineInquiry(g.I(Inquiry)); return ActionResult.Success; } }
public sealed record Provision(int Contract, IReadOnlyList<int> Servers) : GameCommand
{ internal override ActionResult Run(Game g) => g.Provision(g.C(Contract), Servers.Select(g.S).ToList()); }
public sealed record Migrate(int Contract, int Server) : GameCommand
{ internal override ActionResult Run(Game g) => g.Migrate(g.C(Contract), g.S(Server)); }
public sealed record CancelContract(int Contract) : GameCommand
{ internal override ActionResult Run(Game g) => g.CancelContract(g.C(Contract)); }
public sealed record SetNoRenewal(int Contract, bool NoRenewal) : GameCommand
{ internal override ActionResult Run(Game g) => g.SetNoRenewal(g.C(Contract), NoRenewal); }
public sealed record TakeLoan(decimal Amount, int Weeks) : GameCommand
{ internal override ActionResult Run(Game g) => g.TakeLoan(Amount, Weeks); }
public sealed record RepayLoan(int Loan) : GameCommand
{ internal override ActionResult Run(Game g) => g.RepayLoan(g.Loans.FirstOrDefault(l => l.Id == Loan) ?? throw new Game.MissingTarget()); }

// ---------- Markt ----------
public sealed record BuyListing(int Listing, Shipping Shipping = Shipping.Standard) : GameCommand
{ internal override ActionResult Run(Game g) => g.Buy(g.L(Listing), Shipping); }
public sealed record Bid(int Listing, decimal MaxBid) : GameCommand
{ internal override ActionResult Run(Game g) => g.Bid(g.L(Listing), MaxBid); }
public sealed record Haggle(int Listing, decimal Offer) : GameCommand<HaggleResult>
{ internal override ActionResult<HaggleResult> RunFor(Game g) => ActionResult<HaggleResult>.Success(g.Haggle(g.L(Listing), Offer)); }
public sealed record AddListingToCart(int Listing) : GameCommand
{ internal override ActionResult Run(Game g) => g.AddToCart(g.L(Listing)); }
public sealed record RemoveListingFromCart(int Listing) : GameCommand
{ internal override ActionResult Run(Game g) { g.RemoveFromCart(g.L(Listing)); return ActionResult.Success; } }
public sealed record AddDealerItemToCart(string Name) : GameCommand
{ internal override ActionResult Run(Game g) => g.DealerOffers.FirstOrDefault(e => e.Name == Name) is { } e ? g.AddToCart(e) : ActionResult.Fail("Das hat die Blechbude (noch) nicht."); }
public sealed record AddDealerKitToCart(string Name) : GameCommand
{ internal override ActionResult Run(Game g) => g.DealerKits.FirstOrDefault(k => k.Name == Name) is { } k ? g.AddToCart(k) : ActionResult.Fail("Den Bausatz hat die Blechbude (noch) nicht."); }
public sealed record RemoveDealerItemFromCart(string Name) : GameCommand
{ internal override ActionResult Run(Game g) { g.RemoveFromCart(Name); return ActionResult.Success; } }
public sealed record CheckoutBitbasar(Shipping Shipping) : GameCommand
{ internal override ActionResult Run(Game g) => g.CheckoutBitbasar(Shipping); }
public sealed record CheckoutBlechbude(Shipping Shipping) : GameCommand
{ internal override ActionResult Run(Game g) => g.CheckoutBlechbude(Shipping); }
public sealed record CancelParcel(int Parcel) : GameCommand
{ internal override ActionResult Run(Game g) => g.Cancel(g.Parcels.FirstOrDefault(p => p.Id == Parcel) ?? throw new Game.MissingTarget()); }
public sealed record BuyPackpferd(string Name, bool Gallop = false) : GameCommand
{ internal override ActionResult Run(Game g) => Parts.Catalog.Find(Name) is { } e ? g.BuyPackpferd(e, Gallop) : ActionResult.Fail("Gibt es nicht."); }
public sealed record BuyEquipment(Equipment Item) : GameCommand
{ internal override ActionResult Run(Game g) => g.BuyEquipment(Item); }
public sealed record SaveSearch(string Query) : GameCommand
{ internal override ActionResult Run(Game g) { g.SaveSearch(Query); return ActionResult.Success; } }
public sealed record RemoveSearch(string Query) : GameCommand
{ internal override ActionResult Run(Game g) { g.RemoveSearch(Query); return ActionResult.Success; } }
public sealed record ToggleWatch(int Listing) : GameCommand
{ internal override ActionResult Run(Game g) { g.ToggleWatch(g.L(Listing)); return ActionResult.Success; } }
public sealed record RemoveWatch(int Listing) : GameCommand
{ internal override ActionResult Run(Game g) { g.RemoveWatch(Listing); return ActionResult.Success; } }
public sealed record ToggleBookmark(string Address) : GameCommand
{ internal override ActionResult Run(Game g) { g.ToggleBookmark(Address); return ActionResult.Success; } }
public sealed record SetCompanyName(string Name) : GameCommand
{
    internal override ActionResult Run(Game g)
    {
        if (Name.Trim().Length == 0) return ActionResult.Fail("Ohne Namen keine Firma.");
        g.CompanyName = Name.Trim();
        return ActionResult.Success;
    }
}

// ---------- Garage ----------
public sealed record SetBreaker(Breaker Breaker, bool On) : GameCommand
{ internal override ActionResult Run(Game g) => g.SetBreaker(Breaker, On); }
public sealed record ResetFuse : GameCommand
{ internal override ActionResult Run(Game g) => g.ResetFuse(); }
public sealed record SetDoor(bool Open) : GameCommand
{ internal override ActionResult Run(Game g) { g.SetDoor(Open); return ActionResult.Success; } }
public sealed record SetFan(bool On) : GameCommand
{ internal override ActionResult Run(Game g) => g.SetFan(On); }
public sealed record SetAirConditioner(bool On) : GameCommand
{ internal override ActionResult Run(Game g) => g.SetAirConditioner(On); }
public sealed record PowerOnAdminPc : GameCommand
{ internal override ActionResult Run(Game g) => g.PowerOnAdminPc(); }
public sealed record ShutDownAdminPc : GameCommand
{ internal override ActionResult Run(Game g) { g.ShutDownAdminPc(); return ActionResult.Success; } }

// ---------- Spieler ----------
public sealed record BrewCoffee : GameCommand
{ internal override ActionResult Run(Game g) => g.BrewCoffee(); }
public sealed record RepairCoffeeMachine : GameCommand
{ internal override ActionResult Run(Game g) => g.RepairCoffeeMachine(); }
public sealed record LieDown(SleepPlan Plan) : GameCommand
{ internal override ActionResult Run(Game g) => g.LieDown(Plan); }
public sealed record WakeUp : GameCommand
{ internal override ActionResult Run(Game g) { g.WakeUp(); return ActionResult.Success; } }
public sealed record SetWakeOnCriticalAlert(bool On) : GameCommand
{ internal override ActionResult Run(Game g) { g.WakeOnCriticalAlert = On; return ActionResult.Success; } }
public sealed record DoSideJob(string Job, int Answer) : GameCommand<SideJobResult>
{
    internal override ActionResult<SideJobResult> RunFor(Game g) =>
        Game.SideJobs.FirstOrDefault(j => j.Id == Job) is { } job ? g.DoSideJob(job, Answer) : ActionResult<SideJobResult>.Fail("Den Job gibt es nicht.");
}

// ---------- Admin-PC ----------
public sealed record Acknowledge(int Alert) : GameCommand
{ internal override ActionResult Run(Game g) { g.Acknowledge(g.Alerts.FirstOrDefault(a => a.Id == Alert) ?? throw new Game.MissingTarget()); return ActionResult.Success; } }
public sealed record AcknowledgeAll : GameCommand
{ internal override ActionResult Run(Game g) { g.AcknowledgeAll(); return ActionResult.Success; } }
public sealed record ChatToBuddy(string Text) : GameCommand
{ internal override ActionResult Run(Game g) { g.ChatToBuddy(Text); return ActionResult.Success; } }
public sealed record MuteBuddy(bool Muted) : GameCommand
{ internal override ActionResult Run(Game g) { g.BuddyMuted = Muted; return ActionResult.Success; } }
/// <summary>Dokument speichern; Wert: der Name, unter dem es liegt.</summary>
public sealed record SaveDocument(string Name, string Text, string? Replacing = null) : GameCommand<string>
{ internal override ActionResult<string> RunFor(Game g) => g.SaveDocument(Name, Text, Replacing); }
public sealed record DeleteDocument(string Name) : GameCommand
{ internal override ActionResult Run(Game g) => g.DeleteDocument(Name) ? ActionResult.Success : ActionResult.Fail("Das Dokument gibt es nicht."); }

/// <summary>Zeile in eine Konsole des Spielers (Regel 6). Wert: die Ausgabe.</summary>
public sealed record TerminalInput(string Console, string Text) : GameCommand<string>
{ internal override ActionResult<string> RunFor(Game g) => ActionResult<string>.Success(g.ConsoleOf(g.ActingPlayer, Console).Execute(Text)); }
/// <summary>Nur für Demos und Screenshots (Startoptionen „--demo-…“): Geld, Ruf, ein Startset ins Lager, ein Teil auf Zustand 0.</summary>
public sealed record Cheat(decimal Money = 0, int Reputation = 0, bool StarterKit = false, int WearOutPart = 0) : GameCommand
{
    internal override ActionResult Run(Game g)
    {
        if (Money > 0) g.Wallet.Earn(Money, "Demo");
        g.Reputation.Change(Reputation);
        if (StarterKit) g.Inventory.AddRange(Parts.Catalog.StarterKit());
        if (WearOutPart != 0) g.P(WearOutPart).ConditionPercent = 0;
        return ActionResult.Success;
    }
}

/// <summary>Quietscheente fragen; die Tipps kommen der Reihe nach (zählt im Spielstand mit). Wert: der Tipp.</summary>
public sealed record AskDuck : GameCommand<string>
{ internal override ActionResult<string> RunFor(Game g) => ActionResult<string>.Success(g.DuckTip()); }

/// <summary>Mitspieler kommt dazu (nur vom Host). Wert: seine Spieler-Id.</summary>
public sealed record Join(string Name) : GameCommand<int>
{ internal override ActionResult<int> RunFor(Game g) => ActionResult<int>.Success(g.Join(Name).Id); }

/// <summary>Mitspieler ist weg (nur vom Host).</summary>
public sealed record Leave(int Who) : GameCommand
{ internal override ActionResult Run(Game g) => g.Leave(Who); }

/// <summary>Konsolen-Befehl per Knopf (Kreismenü, Serververwaltung). Wert: die Ausgabe.</summary>
public sealed record TerminalClick(int Server, string Command) : GameCommand<string>
{ internal override ActionResult<string> RunFor(Game g) => ActionResult<string>.Success(g.ConsoleOf(g.ActingPlayer, Game.MainConsole).ExecuteViaClick(g.S(Server), Command)); }
