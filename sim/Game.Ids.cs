using RackRise.Sim.Customers;
using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>
/// Feste Ids für alles, worauf Befehle zeigen (docs/features/multiplayer/design.md, Technik 1).
/// Vergeben wird nach jedem Befehl und jedem Simulationsschritt in fester Reihenfolge; weil alle Spieler dieselbe
/// Welt in derselben Reihenfolge rechnen, bekommt ein neues Teil überall dieselbe Id. Ids liegen im Spielstand.
/// </summary>
public sealed partial class Game
{
    private int _nextId = 1;

    /// <summary>Alle Teile der Welt: Lager, Server, Markt, Pakete, Geräte.</summary>
    internal IEnumerable<Part> AllParts() =>
        Inventory
            .Concat(_servers.SelectMany(s => s.Parts))
            .Concat(_listings.SelectMany(l => l.Parts))
            .Concat(_parcels.SelectMany(p => p.Parts))
            .Concat(_devices.Select(d => d.Hardware).OfType<Part>());

    /// <summary>Gibt allem ohne Id eine neue. Ändert nichts, wenn alles schon eine hat.</summary>
    internal void AssignIds()
    {
        foreach (var s in _servers) if (s.Id == 0) s.Id = _nextId++;
        foreach (var p in AllParts()) if (p.Id == 0) p.Id = _nextId++;
        foreach (var c in _contracts) if (c.Id == 0) c.Id = _nextId++;
        foreach (var i in _inquiries) if (i.Id == 0) i.Id = _nextId++;
    }

    public Server? ServerById(int id) => _servers.FirstOrDefault(s => s.Id == id);
    public Part? PartById(int id) => AllParts().FirstOrDefault(p => p.Id == id);
    public Contract? ContractById(int id) => _contracts.FirstOrDefault(c => c.Id == id);
    public Inquiry? InquiryById(int id) => _inquiries.FirstOrDefault(i => i.Id == id);
}
