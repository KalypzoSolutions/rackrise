using Godot;
using RackRise.Sim;
using RackRise.Sim.Market;

namespace RackRise.Client;

/// <summary>Lieferkartons vor dem Tor (D-020, docs/features/used-market/design.md Regel 12). Die Teile liegen schon im Lager, der Karton ist Optik.</summary>
public partial class Main
{
    // shortcut: Kartons gibt es nur in der laufenden Sitzung (nicht im Spielstand), weil die Teile schon im Lager sind; speichern, falls Auspacken mal Spiellogik wird.
    private readonly List<(int Id, StaticBody3D Body)> _parcelBoxes = [];
    private const int MaxParcelBoxes = 6;

    private void HookParcels()
    {
        _game.ParcelArrived += OnParcelArrived;
        _game.MarketNotice += text => _desktop?.Notify("Bitbasar", text, "surfbrett", icon: "web/cart");
    }

    private void OnParcelArrived(Parcel parcel)
    {
        // Text kommt über MailArrived; hier nur Klingel und Karton.
        if (parcel.Shipping == Shipping.Courier)
        {
            Sfx.Play("ding", -4);
            GetTree().CreateTimer(0.35).Timeout += () => Sfx.Play("ding", -6);
        }
        if (_parcelBoxes.Count >= MaxParcelBoxes) RemoveParcelBox(_parcelBoxes[0].Id);

        // Links neben dem Tor, außerhalb des Laufwegs, nebeneinander.
        var slot = Enumerable.Range(0, MaxParcelBoxes).First(i => _parcelBoxes.All(b => SlotOf(b.Body) != i));
        var body = new StaticBody3D { Name = $"Paket {parcel.Id}", Position = SlotPosition(slot), RotationDegrees = new Vector3(0, (parcel.Id * 37) % 20 - 10, 0) };
        body.SetMeta("interact", $"paket:{parcel.Id}");
        body.SetMeta("slot", slot);
        // Komplettserver: großer Karton, hochkant (Modell parcel_box_large, Gebrauchtmarkt Regel 13)
        var size = parcel.CompleteServer ? new Vector3(0.36f, 0.6f, 0.56f) : new Vector3(0.4f, 0.3f, 0.3f);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(0, size.Y / 2, 0) });
        // shortcut: der große Karton nutzt denselben Platz wie kleine und kann Nachbarn berühren; eigener Platz, falls es stört.
        if (Models.Spawn(parcel.CompleteServer ? "props/parcel_box_large.glb" : "props/parcel_box.glb") is { } box) body.AddChild(box);
        AddChild(body);
        _parcelBoxes.Add((parcel.Id, body));
    }

    private static int SlotOf(Node body) => body.GetMeta("slot").AsInt32();

    private static Vector3 SlotPosition(int slot) => new(-1.0f - (slot % 3) * 0.48f, 0.3f * (slot / 3), GarageSize.Z / 2 - 0.45f);

    private void OpenParcel(string tag)
    {
        if (!int.TryParse(tag["paket:".Length..], out var id)) return;
        var parcel = _game.Parcels.FirstOrDefault(p => p.Id == id);
        RemoveParcelBox(id);
        Sfx.Play("whoosh", -8);
        _player.PlayArms("grab");
        _hud.Notify(parcel is null ? "Karton aufgerissen. Leer? Komisch." :
            parcel.CompleteServer ? "Großer Karton auf. Der Server steht schon da, riecht nach Keller. Seitenteil ab oder ab auf die Werkbank." :
            parcel.Parts.Any(p => p.IsBroken) ? $"Karton auf: {parcel.Title}. Eins davon ist tot. Ab ins Lager, oder zu Schrotti."
            : $"Karton auf: {parcel.Title} liegt jetzt im Lager. Die Luftpolsterfolie behältst du.", 4);
    }

    private void RemoveParcelBox(int id)
    {
        var i = _parcelBoxes.FindIndex(b => b.Id == id);
        if (i < 0) return;
        _parcelBoxes[i].Body.QueueFree();
        _parcelBoxes.RemoveAt(i);
    }

    /// <summary>Testbild: Geld, Warenkorb voll, ein Gebot, zwei Kurier-Pakete vor dem Tor.</summary>
    private void DemoShopping()
    {
        _game.Execute(new Cheat(Money: 3000, Reputation: 30 - _game.Reputation.Value));
        foreach (var l in _game.Listings.Where(l => l.Kind == ListingKind.FixedPrice && !l.PickupOnly).Take(3).ToList()) _game.Execute(new AddListingToCart(l.Id));
        var auction = _game.Listings.Where(l => l.Kind == ListingKind.Auction).MaxBy(l => l.EndsAt);
        if (auction is not null) _game.Execute(new Bid(auction.Id, _game.ShownPrice(auction) + 20));
        foreach (var name in new[] { "Rechenknecht Q4", "Volt-O-Mat 450" })
        {
            _game.Execute(new AddDealerItemToCart(Sim.Parts.Catalog.Find(name)!.Name));
            _game.Execute(new CheckoutBlechbude(Shipping.Courier));
        }
        _game.Execute(new SaveSearch("DDR4"));
        _game.Tick(2.1 / 24 * Sim.Tuning.RealSecondsPerDay);
        _game.Execute(new BuyListing(_game.Listings.First(l => l.Kind == ListingKind.FixedPrice && !l.PickupOnly && !_game.BitbasarCart.Contains(l.Id)).Id, Shipping.Spar));
        _game.Execute(new AddDealerItemToCart(Sim.Parts.Catalog.Find("Merkhilfe 16 GB DDR4")!.Name));
        _game.Execute(new AddDealerItemToCart(Sim.Parts.Catalog.Find("Merkhilfe 16 GB DDR4")!.Name));
    }
}
