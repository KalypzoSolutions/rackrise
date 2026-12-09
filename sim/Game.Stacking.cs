using RackRise.Sim.Parts;
using RackRise.Sim.Servers;

namespace RackRise.Sim;

/// <summary>Stapeln von Servern und Geräten (docs/features/server-assembly/design.md Regel 15, D-029).</summary>
public sealed partial class Game
{
    /// <summary>Alles, was stehen und gestapelt werden kann.</summary>
    public IEnumerable<IStackable> Stackables => _servers.Cast<IStackable>().Concat(_devices);

    /// <summary>Was direkt obendrauf steht.</summary>
    public IStackable? TopOf(IStackable bottom) => Stackables.FirstOrDefault(x => x.StackedOn == bottom);

    /// <summary>Ebene im Stapel: 1 = steht auf Boden, Tisch oder Regal.</summary>
    public static int StackLevel(IStackable item) => item.StackedOn is { } below ? StackLevel(below) + 1 : 1;

    /// <summary>Unterstes Teil des Stapels.</summary>
    public static IStackable StackRoot(IStackable item) => item.StackedOn is { } below ? StackRoot(below) : item;

    /// <summary>Oberkante in Metern über dem Boden (Unterkante des Stapels + alle Höhen bis einschließlich <paramref name="item"/>).</summary>
    public static double StackTopMeters(IStackable item) =>
        item.Height + (item.StackedOn is { } below ? StackTopMeters(below) : item.Position?.Y ?? 0);

    /// <summary>Ab der 4. Ebene wackelt der Stapel beim Vorbeilaufen (nur Optik).</summary>
    public bool Wobbles(IStackable item) => StackLevel(item) >= Tuning.StackMaxLevels;

    private static bool IsSetDown(IStackable item) => item switch
    {
        Server s => s.IsPlaced,
        GarageDevice d => !d.Carried,
        _ => false,
    };

    private static bool IsCarried(IStackable item) => item switch
    {
        Server s => s.Location == ServerLocation.Carried,
        GarageDevice d => d.Carried,
        _ => false,
    };

    /// <summary>
    /// Darf <paramref name="top"/> auf <paramref name="bottom"/>? Versatz und Drehung relativ zur Mitte der Oberseite des unteren Geräts
    /// (der Client rastet auf <c>anchor_stack_top</c> ein). Grün/rot mit Grund für den Tragen-Umriss.
    /// </summary>
    public ActionResult CanStack(IStackable top, IStackable bottom, double relYawDegrees = 0, double offsetX = 0, double offsetZ = 0)
    {
        if (ReferenceEquals(top, bottom)) return ActionResult.Fail("Auf sich selbst? Die Physik sagt nein.");
        if (!IsSetDown(bottom)) return ActionResult.Fail("Das untere Gerät muss selbst erst stehen.");
        if (TopOf(bottom) is { } occupied && !ReferenceEquals(occupied, top)) return ActionResult.Fail($"Auf {bottom.Name} steht schon {occupied.Name}. Ganz oben weiterstapeln.");
        if (top.Weight > bottom.Weight) return ActionResult.Fail($"{bottom.Name} ist doch kein Hocker.");
        var root = StackRoot(bottom);
        if (root is Server { Location: ServerLocation.Rack })
        {
            if (top is not GarageDevice { Hardware: not null } || !ReferenceEquals(root, bottom))
                return ActionResult.Fail("Im Regal passt nur ein flaches Gerät (Router, Switch) auf den Server.");
        }
        else if (StackTopMeters(bottom) + top.Height > Tuning.StackMaxTopMeters + 1e-9)
            return ActionResult.Fail($"Zu hoch: Oberkante {StackTopMeters(bottom) + top.Height:0.00} m, erlaubt sind {Tuning.StackMaxTopMeters:0.0} m.");
        if (StackLevel(bottom) + 1 > Tuning.StackMaxLevels) return ActionResult.Fail($"Höchstens {Tuning.StackMaxLevels} Ebenen. Server-Jenga hat Grenzen.");
        var overlap = OverlapShare(top, bottom, relYawDegrees, offsetX, offsetZ);
        if (overlap < Tuning.StackMinOverlap - 1e-9)
            return ActionResult.Fail($"Liegt nur zu {overlap * 100:0} % auf. Mindestens {Tuning.StackMinOverlap * 100:0} % müssen drauf sein.");
        return ActionResult.Success;
    }

    /// <summary>Getragenes Gerät oder getragenen Server obendrauf abstellen. <paramref name="at"/> = Weltlage für den Client.</summary>
    public ActionResult StackOn(IStackable top, IStackable bottom, Placement at, double relYawDegrees = 0, double offsetX = 0, double offsetZ = 0)
    {
        if (!IsCarried(top)) return ActionResult.Fail($"{top.Name} trägst du gerade nicht.");
        var check = CanStack(top, bottom, relYawDegrees, offsetX, offsetZ);
        if (!check.Ok) return check;
        switch (top)
        {
            case Server s:
                s.Location = ServerLocation.Floor;
                s.Position = at;
                s.StackedOn = bottom;
                break;
            case GarageDevice d:
                d.Carried = false;
                d.Position = at;
                d.StackedOn = bottom;
                break;
        }
        var level = StackLevel(top);
        if (level >= Tuning.StackMaxLevels) BuddyTrigger("stack_jenga");
        return ActionResult.Success;
    }

    /// <summary>Nur das oberste Gerät lässt sich aufheben (Regel 15).</summary>
    private ActionResult CanLift(IStackable item) =>
        TopOf(item) is { } above ? ActionResult.Fail($"Erst den Turm abbauen. Oben drauf steht {above.Name}.") : ActionResult.Success;

    /// <summary>Stapel-Wärme: laufender Server mit laufendem Gerät obendrauf (Desktop-Router/-Switches zählen nicht).</summary>
    public bool HasStackHeat(Server server) => server.IsPoweredOn && TopOf(server) switch
    {
        Server s => s.IsPoweredOn,
        GarageDevice { Model.Form: DeviceForm.Rack19 } d => !d.IsBroken,
        _ => false,
    };

    /// <summary>Anteil der Grundfläche von <paramref name="top"/>, der auf <paramref name="bottom"/> aufliegt (Rechtecke, Draufsicht).</summary>
    public static double OverlapShare(IStackable top, IStackable bottom, double relYawDegrees, double offsetX, double offsetZ)
    {
        var a = relYawDegrees * Math.PI / 180;
        var (cos, sin) = (Math.Cos(a), Math.Sin(a));
        var (hw, hd) = (top.Width / 2, top.Depth / 2);
        var poly = new List<(double X, double Z)>();
        foreach (var (x, z) in new[] { (-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd) })
            poly.Add((offsetX + x * cos - z * sin, offsetZ + x * sin + z * cos));
        var (bw, bd) = (bottom.Width / 2, bottom.Depth / 2);
        // Sutherland-Hodgman: an den vier Kanten des unteren Rechtecks abschneiden.
        poly = Clip(poly, p => p.X >= -bw, (p, q) => Lerp(p, q, (-bw - p.X) / (q.X - p.X)));
        poly = Clip(poly, p => p.X <= bw, (p, q) => Lerp(p, q, (bw - p.X) / (q.X - p.X)));
        poly = Clip(poly, p => p.Z >= -bd, (p, q) => Lerp(p, q, (-bd - p.Z) / (q.Z - p.Z)));
        poly = Clip(poly, p => p.Z <= bd, (p, q) => Lerp(p, q, (bd - p.Z) / (q.Z - p.Z)));
        double area = 0;
        for (var i = 0; i < poly.Count; i++)
        {
            var (p, q) = (poly[i], poly[(i + 1) % poly.Count]);
            area += p.X * q.Z - q.X * p.Z;
        }
        return Math.Abs(area) / 2 / (top.Width * top.Depth);
    }

    private static (double X, double Z) Lerp((double X, double Z) p, (double X, double Z) q, double t) => (p.X + (q.X - p.X) * t, p.Z + (q.Z - p.Z) * t);

    private static List<(double X, double Z)> Clip(List<(double X, double Z)> poly, Func<(double X, double Z), bool> inside,
        Func<(double X, double Z), (double X, double Z), (double X, double Z)> cut)
    {
        var result = new List<(double X, double Z)>();
        for (var i = 0; i < poly.Count; i++)
        {
            var (p, q) = (poly[i], poly[(i + 1) % poly.Count]);
            if (inside(p)) result.Add(p);
            if (inside(p) != inside(q)) result.Add(cut(p, q));
        }
        return result;
    }
}
