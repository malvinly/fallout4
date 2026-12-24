// The simple shapes that stand for the game's models: a couch, a bed, a shack wall. Nothing is taken from a model but
// its size, which way it faces and where its openings are. models.tsv says which model gets which shape.
//
// A shape is made for a size (x, y, z) in game units, from the corner 0, 0, 0. What has a back, a head or a high side
// has it at the far y; what has a front (drawers, shelves) has it at y = 0. models.tsv gives the quarter turns from there.
namespace SettlerBuiltSettlementsPreview;

// One line of models.tsv: the shape's name, its quarter turns to the left, its own numbers.
public sealed record Row(string Shape, int Turns, double[] Numbers);

public static class Shapes
{
    delegate Solid Maker(double x, double y, double z, double[] n);

    static readonly Dictionary<string, Maker> Makers = new()
    {
        ["awning"] = (x, y, z, n) => Awning(x, y, z, At(n, 0), At(n, 1)),
        ["barrel"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x * .44, y * .44, 0, z).Round(x / 2, y / 2, x * .5, y * .5, z * .3, z * .36)
            .Round(x / 2, y / 2, x * .5, y * .5, z * .64, z * .7),
        ["bed"] = (x, y, z, n) => new Solid().Box(x * .03, x * .97, y * .04, y * .96, z * .34, z * .6).Box(x * .15, x * .85, y * .76, y * .94, z * .6, z * .74)
            .Box(0, x, y * .965, y, 0, z).Box(0, x, 0, y * .035, 0, z * .8),
        ["bellpost"] = (x, y, z, n) => BellPost(x, y, z),
        ["bench"] = (x, y, z, n) => new Solid().Box(0, x, 0, y * .75, z * .42, z * .5).Box(0, x, y * .85, y, z * .55, z).Box(x * .05, x * .1, 0, y, 0, z * .42)
            .Box(x * .9, x * .95, 0, y, 0, z * .42).Box(x * .05, x * .1, y * .85, y, z * .42, z).Box(x * .9, x * .95, y * .85, y, z * .42, z),
        ["boxcar"] = (x, y, z, n) => Boxcar(x, y, z),
        ["bus"] = (x, y, z, n) => new Solid().Box(0, x, y * .05, y * .95, z * .15, z * .55).Box(x * .03, x * .97, y * .1, y * .9, z * .55, z)
            .Box(.12 * x, (.12 + .1) * x, 0, y, 0, z * .28).Box(.78 * x, (.78 + .1) * x, 0, y, 0, z * .28),
        ["carframe"] = (x, y, z, n) => CarFrame(x, y, z),
        ["cages"] = (x, y, z, n) => Crate(x, y, z * .5).Box(x * .1, x * .8, y * .15, y * .75, z * .5, z),
        ["campfire"] = (x, y, z, n) => Campfire(x, y, z),
        ["candles"] = (x, y, z, n) => new Solid().Round(x * .32, y * .68, x * .32, y * .32, 0, z, n: 8).Round(x * .75, y * .35, x * .25, y * .25, 0, z * .5, n: 8)
            .Round(x * .3, y * .18, x * .2, y * .18, 0, z * .35, n: 8),
        ["canopy"] = (x, y, z, n) => new Solid().Box(0, x, 0, y, z - 14, z).Slant(x * .45, x * .5, y * .5, y, 0, 0, 8, 8).Slant(x * .45, x * .5, y * .5, y, 0, z - 22, 8, z - 14),
        ["carrycase"] = (x, y, z, n) => CarryCase(x, y, z),
        ["chair"] = (x, y, z, n) => new Solid().Box(0, x, 0, y * .9, z * .4, z * .5).Legs(x, y * .9, z * .4, Math.Min(x, y) * .1)
            .Corners(new(0, y * .75, z * .5), new(x, y * .75, z * .5), new(x, y * .88, z * .5), new(0, y * .88, z * .5), new(0, y * .88, z), new(x, y * .88, z), new(x, y, z), new(0, y, z)),
        ["chest"] = (x, y, z, n) => new Solid().Box(x * .04, x * .96, y * .05, y * .95, 0, z * .72).Box(0, x, 0, y, z * .72, z),
        ["corner"] = (x, y, z, n) => Corner(x, y, z, At(n, 0) != 0),
        ["couch"] = (x, y, z, n) => Couch(x, y, z),
        ["crate"] = (x, y, z, n) => Crate(x, y, z),
        ["cornerdesk"] = (x, y, z, n) => new Solid().Box(0, x, y * .55, y, z * .88, z).Box(x * .55, x, 0, y * .55, z * .88, z).Box(x * .05, x * .35, y * .58, y * .98, 0, z * .88)
            .Box(x * .6, x, y * .02, y * .35, 0, z * .88).Box(x * .9, x, y * .7, y * .98, 0, z * .88),
        ["crop"] = (x, y, z, n) => Crop(x, y, z),
        ["crossgable"] = (x, y, z, n) => Gable(x * .9, y, z).Move(p => new(p.X + x * .05, p.Y, p.Z)).Add(Gable(y * .54, x, z).Move(p => new(p.Y, p.X + y * .32, p.Z)).Flip()),
        ["cupola"] = (x, y, z, n) => new Solid().Corners(new(0, 0, 0), new(x, 0, 0), new(x, y, 0), new(0, y, 0), new(.35 * x, .35 * y, z * .35), new(.65 * x, .35 * y, z * .35),
                new(.65 * x, .65 * y, z * .35), new(.35 * x, .65 * y, z * .35))
            .Box(.36 * x, .64 * x, .36 * y, .64 * y, z * .35, z * .7).Round(x / 2, y / 2, x * .22, y * .22, z * .7, z * .9, .1, 4),
        ["curve"] = (x, y, z, n) => Curve(x, y, z),
        ["deck"] = (x, y, z, n) => new Solid().Box(0, x, 0, y, z - 14, z).Legs(x, y, z - 14, 10, 6),
        ["desk"] = (x, y, z, n) => Desk(x, y, z),
        ["diner"] = (x, y, z, n) => new Solid().Box(x * .1, x * .9, y * .36, y * .64, z * .62, z * .68).Box(x * .45, x * .55, y * .46, y * .54, 0, z * .62)
            .Box(0, x, 0, y * .08, 0, z).Box(0, x, y * .08, y * .3, 0, z * .42).Box(0, x, y * .92, y, 0, z).Box(0, x, y * .7, y * .92, 0, z * .42),
        ["disc"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x / 2, y / 2, 0, z, n: 16),
        ["door"] = (x, y, z, n) => Upright(x, y, (l, d) => new Solid().Box(0, l, d * .3, d * .7, 0, z).Box(l * .84, l * .92, 0, d, z * .43, z * .48)),
        ["drawers"] = (x, y, z, n) => Drawers(x, y, z, (int)n[0], At(n, 1) != 0),
        ["drum"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x / 2, y / 2, 0, z, n: 12),
        ["duffle"] = (x, y, z, n) => new Solid().Round(z * .45, y / 2, z * .45, y / 2, 0, x, n: 8).Move(p => new(p.Z, p.Y, p.X)).Flip()
            .Box(x * .35, x * .65, y * .44, y * .56, z * .94, z),
        ["fence"] = (x, y, z, n) => Fence(x, y, z, At(n, 0, .5)),
        ["figure"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x * .45, y * .45, 0, z * .1).Round(x / 2, y / 2, x * .2, y * .2, z * .1, z * .7, .8, 8)
            .Round(x / 2, y / 2, x * .16, y * .16, z * .74, z, n: 8).Box(x * .1, x * .9, y * .42, y * .58, z * .56, z * .64),
        ["frame"] = (x, y, z, n) => Frame(x, y, z),
        ["gable"] = (x, y, z, n) => Gable(x, y, z),
        ["gambrel"] = (x, y, z, n) => new Solid().Slant(0, x, 0, y * .9, 0, z * .41, z * .05, z * .46).Slant(0, x, y * .86, y, z * .4, z * .95, z * .45, z),
        ["glass"] = (x, y, z, n) => Glass(x, y, z),
        ["goblet"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x * .4, y * .4, 0, z * .05).Round(x / 2, y / 2, x * .08, y * .08, z * .05, z * .6, n: 6)
            .Round(x / 2, y / 2, x * .3, y * .3, z * .6, z, 1.6),
        ["grill"] = (x, y, z, n) => new Solid().Box(x * .05, x, y * .08, y * .9, z * .45, z * .68).Box(x * .4, x * .95, y * .6, y * .97, z * .68, z).Box(x * .3, x * .95, y * .1, y * .9, z * .1, z * .16)
            .Box(x * .3, x * .36, y * .1, y * .9, 0, z * .45).Box(x * .89, x * .95, 0, y, 0, z * .45),
        ["guardtower"] = (x, y, z, n) => GuardTower(x, y, z),
        ["hanging"] = (x, y, z, n) => Hanging(x, y, z),
        ["heap"] = (x, y, z, n) => new Solid().Round(x / 2, y * .55, x * .48, y * .43, 0, z * .55, .7, 8).Round(x / 2, y * .55, x * .3, y * .27, z * .55, z * .85, .4, 8)
            .Box(x * .08, x * .35, 0, y * .2, 0, z * .3),
        ["hip"] = (x, y, z, n) => Hip(x, y, z),
        ["hoop"] = (x, y, z, n) => new Solid().Box(0, x, y * .85, y, 0, z).Round(x / 2, y * .42, y * .4, y * .4, z * .12, z * .16),
        ["house"] = (x, y, z, n) => House(x, y, z),
        ["hut"] = (x, y, z, n) => Hut(x, y, z, n[0], n[1], n[2], n[3], n[4], n[5], n[6], At(n, 7), At(n, 8), At(n, 9), At(n, 10)),
        ["lamp"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x * .45, y * .45, 0, z * .2, .8).Round(x / 2, y / 2, x * .22, y * .22, z * .2, z * .65, n: 8)
            .Round(x / 2, y / 2, x * .36, y * .36, z * .65, z * .95, .3).Box(x * .04, x * .1, y * .42, y * .58, z * .1, z * .8).Box(x * .9, x * .96, y * .42, y * .58, z * .1, z * .8)
            .Box(x * .04, x * .96, y * .42, y * .58, z * .76, z * .8),
        ["lamppost"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x * .4, y * .4, 0, z * .2, .4, 6).Round(x / 2, y / 2, 2.5, 2.5, z * .2, z * .8, n: 6)
            .Round(x / 2, y / 2, x * .3, y * .3, z * .8, z, .6, 6),
        ["lounger"] = (x, y, z, n) => new Solid().Box(0, x, 0, y * .75, z * .2, z * .45).Legs(x, y * .8, z * .2, Math.Min(x, y) * .1, Math.Min(x, y) * .06)
            .Corners(new(0, y * .62, z * .3), new(x, y * .62, z * .3), new(x, y * .78, z * .3), new(0, y * .78, z * .3), new(0, y * .86, z), new(x, y * .86, z), new(x, y, z), new(0, y, z)),
        ["mat3"] = (x, y, z, n) => new Solid().Box(0, x / 2, 0, y, 0, z).Box(x / 2, x, 0, y / 2, 0, z),
        ["mattress"] = (x, y, z, n) => new Solid().Box(0, x, 0, y, 0, z * .7).Box(x * .15, x * .85, y * .78, y * .95, z * .7, z),
        ["opening"] = (x, y, z, n) => Opening(x, y, z, n[0], n[1], n[2], n[3], At(n, 4, .5)),
        ["parasol"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x / 2, y / 2, z * .82, z, .1).Round(x / 2, y / 2, 3, 3, 0, z * .82, n: 6)
            .Round(x / 2, y / 2, x * .3, y * .3, z * .36, z * .4),
        ["picnic"] = (x, y, z, n) => Picnic(x, y, z),
        ["picture"] = (x, y, z, n) => Picture(x, y, z),
        ["planks"] = (x, y, z, n) => Planks(x, y, z, At(n, 0, .5)),
        ["potplant"] = (x, y, z, n) => PotPlant(x, y, z, At(n, 0, .36)),
        ["pump"] = (x, y, z, n) => new Solid().Box(0, x, 0, y, 0, z * .28).Round(x / 2, y / 2, x * .09, y * .09, z * .28, z * .92, n: 8)
            .Box(x * .2, x * .5, y * .44, y * .56, z * .62, z * .69).Box(x * .2, x * .26, y * .44, y * .56, z * .5, z * .62)
            .Box(x * .5, x * .85, y * .45, y * .55, z * .86, z * .92).Box(x * .79, x * .85, y * .45, y * .55, z * .62, z * .86),
        ["rack"] = (x, y, z, n) => new Solid().Slant(0, x, 0, y, z * .48, z * .94, z * .54, z).Box(0, 5, 0, 5, 0, z * .5).Box(x - 5, x, 0, 5, 0, z * .5).Box(0, 5, y - 5, y, 0, z * .94).Box(x - 5, x, y - 5, y, 0, z * .94),
        ["rackpeak"] = (x, y, z, n) => Gable(x, y, z * .5).Move(p => new(p.X, p.Y, p.Z + z * .5)).Legs(x, y, z * .5, 5),
        ["radio"] = (x, y, z, n) => new Solid().Box(0, x, y * .06, y, 0, z * .62).Round(x * .85, y * .8, 1, 1, z * .62, z, n: 4)
            .Box(x * .1, x * .6, y * .01, y * .06, z * .15, z * .5).Box(x * .7, x * .85, 0, y * .06, z * .25, z * .4),
        ["railing"] = (x, y, z, n) => Railing(x, y, z),
        ["ring"] = (x, y, z, n) => Ring(x, y, z),
        ["rocket"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x * .36, y * .36, z * .1, z * .7).Round(x / 2, y / 2, x * .36, y * .36, z * .7, z, .3)
            .Box(0, x, y * .47, y * .53, 0, z * .25).Box(x * .47, x * .53, 0, y, 0, z * .25),
        ["roof"] = (x, y, z, n) => Roof(x, y, z),
        ["roundtable"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x / 2, y / 2, z * .92, z, n: 14).Round(x / 2, y / 2, x * .08, y * .08, z * .05, z * .92, n: 6)
            .Round(x / 2, y / 2, x * .3, y * .3, 0, z * .05),
        ["scaffold"] = (x, y, z, n) => Scaffold(x, y, z, (int)At(n, 0)),
        ["scavenging"] = (x, y, z, n) => new Solid().Box(0, x, 0, y, 0, z * .68).Box(x * .78, x * .93, y * .15, y * .8, z * .68, z),
        ["shelves"] = (x, y, z, n) => Shelves(x, y, z, (int)n[0], At(n, 1) != 0, At(n, 2) != 0),
        ["slab"] = (x, y, z, n) => new Solid().Box(0, x, 0, y, 0, z),
        ["slope"] = (x, y, z, n) => new Solid().Slant(0, x, 0, y, 0, z - Math.Min(14, z * .4), Math.Min(14, z * .4), z),
        ["stairs"] = (x, y, z, n) => Stairs(x, y, z, At(n, 0), At(n, 1, 1)),
        ["stairwell"] = (x, y, z, n) => Stairs(x * .4, y, z, 0, 1).Move(p => new(p.X + x * .3, p.Y, p.Z)).Box(0, x, 0, y, 0, 12)
            .Box(0, x * .25, 0, y, z - 12, z).Box(x * .75, x, 0, y, z - 12, z),
        ["steps"] = (x, y, z, n) => Steps(x, y, z),
        ["stocks"] = (x, y, z, n) => new Solid().Box(0, x, 0, y, 0, z * .1).Box(x * .4, x * .48, y * .7, y * .8, z * .1, z * .38).Box(x * .05, x * .8, y * .72, y * .77, z * .38, z * .5)
            .Box(x * .74, x, y * .68, y * .8, z * .1, z),
        ["stool"] = (x, y, z, n) => new Solid().Round(x / 2, y / 2, x * .4, y * .4, z * .9, z).Legs(x, y, z * .9, x * .1, x * .12),
        ["suitcase"] = (x, y, z, n) => new Solid().Box(0, x, y * .1, y, 0, z).Box(x * .38, x * .62, 0, y * .04, z * .4, z * .6)
            .Box(x * .38, x * .42, y * .04, y * .1, z * .4, z * .6).Box(x * .58, x * .62, y * .04, y * .1, z * .4, z * .6),
        ["table"] = (x, y, z, n) => Table(x, y, z, At(n, 0) != 0),
        ["tent"] = (x, y, z, n) => Tent(x, y, z),
        ["trestle"] = (x, y, z, n) => Trestle(x, y, z),
        ["triangle"] = (x, y, z, n) => new Solid().Corners(new(0, 0, 0), new(x, 0, 0), new(x, y, 0), new(x, y, 0), new(0, 0, z), new(x, 0, z), new(x, y, z), new(x, y, z)),
        ["tub"] = (x, y, z, n) => Tub(x, y, z, At(n, 0)),
        ["tyres"] = (x, y, z, n) => Tyres(x, y, z, (int)n[0]),
        ["vine"] = (x, y, z, n) => Vine(x, y, z),
        ["warehouse"] = (x, y, z, n) => Warehouse(x, y, z),
        ["watchtower"] = (x, y, z, n) => Watchtower(x, y, z),
        ["wedge"] = (x, y, z, n) => Upright(x, y, (l, d) => new Solid().Corners(new(0, 0, n[0] * z), new(l, 0, n[1] * z), new(l, d, n[1] * z), new(0, d, n[0] * z),
            new(0, 0, n[2] * z), new(l, 0, n[3] * z), new(l, d, n[3] * z), new(0, d, n[2] * z))),
        ["weights"] = (x, y, z, n) => Weights(x, y, z),
    };

    public static bool Has(string shape) => Makers.ContainsKey(shape);

    // {model path in lower case: its row}
    public static Dictionary<string, Row> ReadTable(TextReader text)
    {
        var rows = new Dictionary<string, Row>();
        while (text.ReadLine() is { } line)
        {
            if (line.Trim() == "" || line.StartsWith('#')) continue;
            var parts = line.Split('\t');
            rows.Add(parts[0], new(parts[1], int.Parse(parts[2]),
                [.. parts.Skip(3).Where(n => n != "").Select(n => double.Parse(n, System.Globalization.CultureInfo.InvariantCulture))]));
        }
        return rows;
    }

    public static Dictionary<string, Row> Table() =>
        ReadTable(new StreamReader(typeof(Shapes).Assembly.GetManifestResourceStream("models.tsv")!));

    // The shape of a row, stretched to the box from low to high; no side is thinner than 1 unit.
    public static Solid Make(Row row, Point low, Point high)
    {
        double sx = Math.Max(high.X - low.X, 1), sy = Math.Max(high.Y - low.Y, 1), sz = Math.Max(high.Z - low.Z, 1);
        var (x, y) = row.Turns % 2 == 1 ? (sy, sx) : (sx, sy);
        var solid = Makers[row.Shape](x, y, sz, row.Numbers);
        for (int i = 0; i < row.Turns; i++)             // a quarter turn to the left, back into the corner
        {
            double depth = y;
            solid.Move(p => new(depth - p.Y, p.X, p.Z));
            (x, y) = (y, x);
        }
        return solid.Move(p => new(p.X + low.X, p.Y + low.Y, p.Z + low.Z));
    }

    static double At(double[] numbers, int i, double otherwise = 0) => i < numbers.Length ? numbers[i] : otherwise;

    // ---- Walls and other upright things ----

    // They are made along x; one that is thin in x is made that way and turned. make gets the length and the thickness.
    static Solid Upright(double x, double y, Func<double, double, Solid> make) =>
        x >= y ? make(x, y) : make(y, x).Move(p => new(p.Y, p.X, p.Z)).Flip();

    // What stands before and behind a wall of junk: two slanted beams on each side that reach as far out as the junk does.
    static Solid Beams(Solid s, double l, double d, double z, double y0, double y1)
    {
        foreach (double a in new[] { .12, .8 })
        {
            if (y0 > 15) s.Slant(a * l, a * l + 10, 0, y0, 0, z * .6, 10, z * .6 + 10);
            if (d - y1 > 15) s.Slant(a * l, a * l + 10, y1, d, z * .6, 0, z * .6 + 10, 10);
        }
        return s;
    }

    static Solid Picture(double x, double y, double z) => Upright(x, y, (l, thin) =>
    {
        double w = Math.Min(l, z) * .07, d = Math.Max(thin, 1.5);
        return new Solid().Box(w, l - w, d * .4, d * .8, w, z - w).Box(0, l, 0, d, 0, w).Box(0, l, 0, d, z - w, z).Box(0, w, 0, d, w, z - w).Box(l - w, l, 0, d, w, z - w);
    });

    // A wall with a doorway or window: from a to b of its length, from low to high of its height; at as in Planks.
    static Solid Opening(double x, double y, double z, double a, double b, double low, double high, double at) => Upright(x, y, (l, d) =>
    {
        var (y0, y1) = d <= 45 ? (0, d) : (Math.Max(0, at * d - 8), Math.Min(d, at * d + 8));
        var s = new Solid().Box(0, a * l, y0, y1, 0, z).Box(b * l, l, y0, y1, 0, z);
        if (low > .03) s.Box(a * l, b * l, y0, y1, 0, low * z);
        if (high < .97) s.Box(a * l, b * l, y0, y1, high * z, z);
        return Beams(s, l, d, z, y0, y1);
    });

    // A frame with bars: greenhouse walls and roofs, flat or upright.
    static Solid Glass(double x, double y, double z)
    {
        double[] size = [x, y, z];
        const double Bar = 8;
        int[] sides = [.. Enumerable.Range(0, 3).OrderBy(i => size[i])];
        int thin = sides[0], u = Math.Min(sides[1], sides[2]), w = Math.Max(sides[1], sides[2]);
        var s = new Solid();
        void Strip(double u0, double u1, double w0, double w1)
        {
            var r = new (double A, double B)[3];
            r[thin] = (0, size[thin]);
            r[u] = (u0, u1);
            r[w] = (w0, w1);
            s.Box(r[0].A, r[0].B, r[1].A, r[1].B, r[2].A, r[2].B);
        }
        for (int i = 0; i < 5; i++) { double p = i / 4.0 * (size[u] - Bar); Strip(p, p + Bar, 0, size[w]); }
        for (int i = 0; i < 3; i++) { double p = i / 2.0 * (size[w] - Bar); Strip(0, size[u], p, p + Bar); }
        return s;
    }

    // at as in Planks.
    static Solid Fence(double x, double y, double z, double at) => Upright(x, y, (l, d) =>
    {
        var (y0, y1) = d <= 45 ? (0, d) : (at * d - 8, at * d + 8);
        double k = Math.Max(3, Math.Round(l / 22)), m = (y0 + y1) / 2;
        var s = new Solid().Box(0, l, y0, m, z * .2, z * .28).Box(0, l, y0, m, z * .68, z * .76);
        for (int i = 0; i < k; i++) s.Box((i + .12) * l / k, (i + .88) * l / k, m, y1, 0, z * (i % 2 == 1 ? 1 : .93));
        return Beams(s, l, d, z, y0, y1);
    });

    static Solid Railing(double x, double y, double z) => Upright(x, y, (l, d) =>
    {
        double w = l * .07;
        var s = new Solid().Box(0, w, 0, d, 0, z).Box(l - w, l, 0, d, 0, z);
        foreach (double low in new[] { .3, .55, .8 }) s.Box(w, l - w, d * .25, d * .75, low * z, (low + .12) * z);
        return s;
    });

    // A rough wall of boards between posts; at is where it stands in the depth, for walls with junk before or behind them.
    static Solid Planks(double x, double y, double z, double at) => Upright(x, y, (l, d) =>
    {
        double thick = Math.Min(d, 16), y0 = Math.Max(0, Math.Min(d - thick, at * d - thick / 2));
        var s = new Solid();
        foreach (double i in new[] { 0, .5, 1 }) s.Box(i * (l - 12), i * (l - 12) + 12, y0, y0 + thick, 0, z);
        for (int i = 0; i < 4; i++) s.Box(12, l - 12, y0 + thick * .25, y0 + thick * .75, (.03 + i * .23) * z, (.22 + i * .23) * z);
        return Beams(s, l, d, z, y0, y0 + thick);
    });

    // A shack wall with the narrow roof that slopes out over it at the front; with a doorway from a to b when given.
    static Solid Awning(double x, double y, double z, double a, double b)
    {
        double wall = Math.Min(20, y * .25);
        var s = new Solid().Slant(0, x, 0, y, z * .85, z * .95, z * .88, z)
            .Box(0, 12, y - wall, y, z * .08, z * .95).Box(x - 12, x, y - wall, y, z * .08, z * .95);
        for (int i = 0; i < 4; i++)
        {
            double low = (.1 + i * .2) * z, high = (.27 + i * .2) * z, y0 = y - wall * .8, y1 = y - wall * .2;
            if (b != 0 && i < 3) s.Box(12, a * x, y0, y1, low, high).Box(b * x, x - 12, y0, y1, low, high);
            else s.Box(12, x - 12, y0, y1, low, high);
        }
        return s;
    }

    // Two walls that meet at x = 0 and the far y; or a little further in, under a strip of roof that follows them.
    static Solid Corner(double x, double y, double z, bool roof)
    {
        double w = Math.Min(18, x * .15), a = roof ? .12 * x : 0;
        var s = Planks(x - a, w, z, .5).Move(p => new(p.X + a, p.Y + y - w - a, p.Z)).Add(Planks(w, y - a, z, .5).Move(p => new(p.X + a, p.Y, p.Z)));
        return roof ? s.Box(0, x, y * .68, y, z * .92, z).Box(0, x * .3, 0, y * .68, z * .92, z) : s;
    }

    // A wall along a quarter of a circle around the corner 0, 0.
    static Solid Curve(double x, double y, double z)
    {
        const double Thick = 34;
        var s = new Solid();
        for (int i = 0; i < 5; i++)
        {
            double a = Math.PI / 2 * i / 5, b = Math.PI / 2 * (i + 1) / 5;
            var p = new[] { (1 - Thick / x, a), (1, a), (1, b), (1 - Thick / x, b) }.Select(q => (X: q.Item1 * x * Math.Cos(q.Item2), Y: q.Item1 * y * Math.Sin(q.Item2))).ToList();
            s.Corners([.. p.Select(q => new Point(q.X, q.Y, 0)), .. p.Select(q => new Point(q.X, q.Y, z))]);
        }
        return s;
    }

    // A floor with a low wall on three sides, open at the far y.
    static Solid Ring(double x, double y, double z)
    {
        double w = Math.Min(14, x * .1);
        return new Solid().Box(0, x, 0, w, 0, z).Box(0, w, w, y, 0, z).Box(x - w, x, w, y, 0, z).Box(w, x - w, w, y, 0, Math.Min(6, z * .1));
    }

    // A platform with a low wall on three sides and a ramp down from it to the far y.
    static Solid GuardTower(double x, double y, double z)
    {
        double a = x * .06, b = x * .94, w = x * .05;
        return new Solid().Box(a, b, y * .05, y * .52, z * .58, z * .64).Box(a, a + w, y * .15, y * .52, 0, z).Box(b - w, b, y * .15, y * .52, 0, z).Box(x * .2, x * .8, 0, y * .05, 0, z)
            .Corners(new(a, y * .15, 0), new(x * .2, 0, 0), new(x * .2, y * .05, 0), new(a + w, y * .18, 0), new(a, y * .15, z), new(x * .2, 0, z), new(x * .2, y * .05, z), new(a + w, y * .18, z))
            .Corners(new(x * .8, 0, 0), new(b, y * .15, 0), new(b - w, y * .18, 0), new(x * .8, y * .05, 0), new(x * .8, 0, z), new(b, y * .15, z), new(b - w, y * .18, z), new(x * .8, y * .05, z))
            .Slant(x * .1, x * .9, y * .52, y, z * .56, 0, z * .62, z * .06);
    }

    // ---- Roofs, floors, stairs, huts ----

    // A roof corner: high at the far y and the far x, low on the two sides away from there.
    static Solid Hip(double x, double y, double z)
    {
        double t = Math.Min(14, z * .15);
        return new Solid().Corners(new(0, 0, 0), new(x, 0, 0), new(x, y, z - t), new(0, y, 0), new(0, 0, t), new(x, 0, t), new(x, y, z), new(0, y, t));
    }

    static Solid Roof(double x, double y, double z)
    {
        var s = new Solid().Slant(0, x, 0, y, z * .3, z * .86, z * .44, z);
        foreach (double a in new[] { 0, x - 10 })
            s.Slant(a, a + 10, y * .05, y * .97, 0, 0, z * .1 + 6, z * .1 + 6).Box(a, a + 10, y * .93, y * .97, 0, z * .86);
        return s;
    }

    // Two slopes that meet over the middle of x.
    static Solid Gable(double x, double y, double z)
    {
        double t = Math.Min(14, z * .12), m = x / 2;
        return new Solid().Corners(new(0, 0, 0), new(m, 0, z - t), new(m, y, z - t), new(0, y, 0), new(0, 0, t), new(m, 0, z), new(m, y, z), new(0, y, t))
            .Corners(new(m, 0, z - t), new(x, 0, 0), new(x, y, 0), new(m, y, z - t), new(m, 0, z), new(x, 0, t), new(x, y, t), new(m, y, z));
    }

    static Solid Steps(double x, double y, double z)
    {
        var s = new Solid();
        foreach (var (i, h) in new[] { (0, .5), (1, 1) })
        {
            double a = i * y / 2, b = (i + 1) * y / 2;
            s.Box(0, x, a, b, h * z - 5, h * z).Box(x * .05, x * .13, a + 2, b - 2, 0, h * z - 5).Box(x * .87, x * .95, a + 2, b - 2, 0, h * z - 5);
        }
        return s;
    }

    // Climbs towards the far y, between two shares of y; past them a landing at either end.
    static Solid Stairs(double x, double y, double z, double low, double high)
    {
        double a = low * y, b = high * y, w = x * .06;
        double n = Math.Max(4, Math.Round(z / 22));
        var s = new Solid();
        if (low > .03) s.Box(0, x, 0, a, 0, 10);
        if (high < .97) s.Box(0, x, b, y, z - 10, z);
        foreach (double e in new[] { 0, x - w }) s.Slant(e, e + w, a, b, 0, z - 24, 24, z);
        for (int i = 0; i < n; i++) s.Box(w, x - w, a + i * (b - a) / n, a + (i + .8) * (b - a) / n, (i + .6) * z / n, (i + .6) * z / n + 4);
        return s;
    }

    // A floor (on legs when it is off the ground), posts, a roof, and on each side no wall (0), half a wall (1) or a whole
    // one (2). floor and eaves are heights in units; rise is 1 when the roof climbs towards the far y, -1 when it falls
    // that way, 0 when it is flat, 2 when it is level with a slope on every side and a smaller roof above its middle. The last four numbers say how far
    // the roof stands out over each side, as a share of the box.
    static Solid Hut(double x, double y, double z, double floor, double eaves, double rise, double front, double right, double back, double left,
        double overFront, double overRight, double overBack, double overLeft)
    {
        double x0 = x * overLeft, x1 = x * (1 - overRight), y0 = y * overFront, y1 = y * (1 - overBack);
        var s = new Solid().Box(x0, x1, y0, y1, Math.Max(0, floor - 12), Math.Max(4, floor));
        if (floor > 40)
            foreach (double a in new[] { x0 + 4, x1 - 16 })
                foreach (double b in new[] { y0 + 4, y1 - 16 }) s.Box(a, a + 12, b, b + 12, 0, floor - 12);
        if (rise == 2)
        {
            Point[] edge = [new(0, 0, eaves), new(x, 0, eaves), new(x, y, eaves), new(0, y, eaves)];
            Point[] flat = [new(x * .12, y * .14, z * .83), new(x * .85, y * .14, z * .83), new(x * .85, y * .86, z * .83), new(x * .12, y * .86, z * .83)];
            for (int i = 0; i < 4; i++)
            {
                Point[] slope = [edge[i], edge[(i + 1) % 4], flat[(i + 1) % 4], flat[i]];
                s.Corners([.. slope, .. slope.Select(p => p with { Z = p.Z + 10 })]);
            }
            s.Box(x * .12, x * .85, y * .14, y * .86, z * .83, z * .85).Slant(x * .12, x * .7, y * .22, y * .76, z * .88, z * .97, z * .91, z);
        }
        else if (rise == 1) s.Slant(0, x, 0, y, eaves, z - 10, eaves + 10, z);
        else if (rise == -1) s.Slant(0, x, 0, y, z - 10, eaves, z, eaves + 10);
        else s.Box(0, x, 0, y, z - 12, z);
        double top = rise != 0 ? eaves : z - 12;
        foreach (double a in new[] { x0 + 2, x1 - 12 })
            foreach (double b in new[] { y0 + 2, y1 - 12 })
                s.Box(a, a + 10, b, b + 10, floor, top);
        void Wall(double kind, double a0, double a1, double b0, double b1)
        {
            if (kind != 0) s.Box(a0, a1, b0, b1, floor, floor + (top - floor) * (kind == 2 ? 1 : .45));
        }
        Wall(front, x0 + 12, x1 - 12, y0 + 4, y0 + 9);
        Wall(back, x0 + 12, x1 - 12, y1 - 9, y1 - 4);
        Wall(left, x0 + 4, x0 + 9, y0 + 12, y1 - 12);
        Wall(right, x1 - 9, x1 - 4, y0 + 12, y1 - 12);
        return s;
    }

    // Closed at both ends, with a doorway in the middle of either long side.
    static Solid Boxcar(double x, double y, double z)
    {
        double w = Math.Min(x, y) * .05;
        var s = new Solid().Box(0, x, 0, y, 0, w).Slant(0, x, 0, y, z * .8, z * .8, z * .85, z * .85).Box(x * .15, x * .85, 0, y, z * .85, z)
            .Box(w, x - w, 0, w, w, z * .8).Box(w, x - w, y - w, y, w, z * .8);
        foreach (double a in new[] { 0, x - w }) s.Box(a, a + w, 0, y * .21, w, z * .8).Box(a, a + w, y * .6, y, w, z * .8);
        return s;
    }

    static Solid Scaffold(double x, double y, double z, int levels)
    {
        var s = new Solid().Legs(x, y, z, 5);
        foreach (double h in Enumerable.Range(1, levels).Select(i => z * i / (levels + 1)).Prepend(z - 6))
        {
            if (levels > 0) s.Box(0, x, 0, y, h, h + 6);
            else s.Box(0, x, 0, 4, h, h + 4).Box(0, x, y - 4, y, h, h + 4).Box(0, 4, 0, y, h, h + 4).Box(x - 4, x, 0, y, h, h + 4);
        }
        return s;
    }

    // Five platforms that climb around a tower of poles, the highest at the near left.
    static Solid Watchtower(double x, double y, double z)
    {
        var s = new Solid();
        void Deck(double x0, double x1, double y0, double y1, double top)
        {
            s.Box(x0 * x, x1 * x, y0 * y, y1 * y, top * z - 6, top * z);
            foreach (double a in new[] { x0 * x, x1 * x - 5 })
                foreach (double b in new[] { y0 * y, y1 * y - 5 }) s.Box(a, a + 5, b, b + 5, 0, top * z - 6);
        }
        Deck(0, .7, 0, .4, .89);
        Deck(.33, .7, .4, .7, .89);
        Deck(0, .4, .4, 1, .67);
        Deck(.55, 1, .66, 1, .44);
        Deck(.62, 1, .36, .66, .39);
        Deck(.58, 1, 0, .36, .22);
        return s.Box(0, 5, 0, 5, z * .89, z).Box(x * .7 - 5, x * .7, 0, 5, z * .89, z);
    }

    // The rails and cross bars of a car without its body, raised over the wheels.
    static Solid CarFrame(double x, double y, double z)
    {
        var s = new Solid();
        foreach (double b in new[] { .1, .75 })
            s.Box(0, x, y * b, y * (b + .15), z * .2, z * .5).Box(0, x * .24, y * b, y * (b + .15), z * .5, z).Box(x * .76, x, y * b, y * (b + .15), z * .5, z);
        foreach (var (a, b) in new[] { (.0, .05), (.27, .4), (.63, .67), (.78, .83) }) s.Box(x * a, x * b, 0, y, 0, z * .45);
        return s;
    }

    static Solid House(double x, double y, double z) => Gable(x, y, z * .45).Move(p => new(p.X, p.Y, p.Z + z * .55))
        .Box(x * .08, x * .35, y * .05, y * .1, 0, z * .6).Box(x * .65, x * .92, y * .05, y * .1, 0, z * .6).Box(x * .08, x * .13, y * .1, y * .95, 0, z * .6)
        .Box(x * .87, x * .92, y * .1, y * .95, 0, z * .6).Box(x * .13, x * .87, y * .9, y * .95, 0, z * .6);

    // A hall in two halves side by side along x, the first lower than the second, each with its ridge along x; on the
    // second a small tower with a spire. The far end of the second half is open.
    static Solid Warehouse(double x, double y, double z)
    {
        var s = new Solid().Box(x * .02, x * .98, y * .02, y * .98, 0, z * .02);
        void Hall(double x0, double x1, double eaves, double ridge)
        {
            s.Add(Gable(y, x1 - x0, ridge - eaves).Move(p => new(p.Y + x0, p.X, p.Z + eaves)).Flip());
            foreach (double a in new[] { x0 + x * .02, x1 - x * .04 })                                 // the gable ends
                s.Corners(new(a, 0, eaves), new(a + x * .02, 0, eaves), new(a + x * .02, y, eaves), new(a, y, eaves),
                          new(a, y / 2, ridge), new(a + x * .02, y / 2, ridge), new(a + x * .02, y / 2, ridge), new(a, y / 2, ridge));
            foreach (double b in new[] { y * .02, y * .95 }) s.Box(x0 + x * .02, x1 - x * .02, b, b + y * .03, 0, eaves);
        }
        Hall(0, x * .46, z * .25, z * .44);
        Hall(x * .44, x, z * .45, z * .66);
        s.Box(x * .02, x * .04, y * .05, y * .95, 0, z * .25).Box(x * .46, x * .48, y * .05, y * .95, z * .3, z * .45);
        foreach (double b in new[] { .05, .79 }) s.Box(x * .96, x * .98, y * b, y * (b + .16), 0, z * .45);
        s.Box(x * .96, x * .98, y * .21, y * .79, z * .31, z * .45);
        return s.Box(x * .59, x * .85, y * .41, y * .59, z * .6, z * .8).Round(x * .72, y / 2, x * .2, y * .16, z * .8, z * .88, .1, 4).Round(x * .72, y / 2, 2, 2, z * .88, z, n: 4);
    }

    // A three-cornered cloth on three poles: steep below the highest pole, nearly level from there on.
    static Solid Tent(double x, double y, double z)
    {
        var corners = new (double X, double Y, double Z)[] { (.1 * x, .8 * y, .98 * z), (.88 * x, .07 * y, .56 * z), (.93 * x, .97 * y, .44 * z) };
        var s = new Solid();
        Point peak = new(.06, .83, .98), p = new(.15, .74, .72), q = new(.17, .87, .72), r = new(.52, .45, .6), t = new(.55, .88, .6), near = new(.9, .02, .54), far = new(.94, .97, .45);
        foreach (var (a, b, c) in new[] { (peak, p, q), (p, r, t), (p, t, q), (r, near, far), (r, far, t) })
        {
            Point At(Point o, double up) => new(o.X * x, o.Y * y, o.Z * z + up);
            s.Corners(At(a, -4), At(b, -4), At(c, -4), At(c, -4), At(a, 0), At(b, 0), At(c, 0), At(c, 0));
        }
        foreach (var (a, b, h) in corners) s.Box(Math.Max(0, a - 6), Math.Min(x, a + 6), Math.Max(0, b - 6), Math.Min(y, b + 6), 0, h);
        return s.Box(0, 12, 0, 12, 0, 6).Box(x - 12, x, y - 12, y, 0, 6).Box(x * .1 - 3, x * .1 + 3, y * .8 - 3, y * .8 + 3, z * .97, z);
    }

    // ---- Furniture ----

    static Solid Couch(double x, double y, double z)
    {
        var s = new Solid().Box(x * .1, x * .9, 0, y * .8, z * .15, z * .5).Box(x * .04, x * .96, y * .78, y, z * .15, z);
        int n = x > y * 1.6 ? 2 : 1;
        for (int i = 0; i < n; i++) s.Box(x * (.105 + i * .8 / n), x * (.095 + (i + 1) * .8 / n), y * .02, y * .75, z * .5, z * .58);
        foreach (double a in new[] { 0, .9 }) s.Box(a * x, (a + .1) * x, 0, y * .95, z * .15, z * .68);
        return s.Legs(x, y, z * .15, Math.Min(x, y) * .06, Math.Min(x, y) * .04);
    }

    static Solid Table(double x, double y, double z, bool shelf)
    {
        double w = Math.Min(x, y) * .08;
        var s = new Solid().Box(0, x, 0, y, z * .92, z).Legs(x, y, z * .92, w, w * .5);
        return shelf ? s.Box(w, x - w, w, y - w, z * .42, z * .47) : s;
    }

    static Solid Picnic(double x, double y, double z)
    {
        var s = new Solid().Box(0, x, y * .27, y * .73, z * .92, z).Box(0, x, 0, y * .16, z * .5, z * .58).Box(0, x, y * .84, y, z * .5, z * .58);
        foreach (double a in new[] { .15, .8 })
            s.Box(a * x, (a + .05) * x, y * .05, y * .95, z * .42, z * .5).Box(a * x, (a + .05) * x, y * .3, y * .36, 0, z * .92).Box(a * x, (a + .05) * x, y * .64, y * .7, 0, z * .92);
        return s;
    }

    static Solid Desk(double x, double y, double z)
    {
        var s = new Solid().Box(0, x, 0, y, z * .93, z);
        foreach (double a in new[] { .02, .7 })
        {
            s.Box(a * x, (a + .28) * x, y * .06, y * .96, z * .08, z * .93);
            for (int i = 0; i < 3; i++) s.Box((a + .03) * x, (a + .25) * x, y * .02, y * .06, z * (.14 + i * .26), z * (.36 + i * .26));
        }
        return s;
    }

    static Solid Drawers(double x, double y, double z, int rows, bool legs)
    {
        double low = legs ? z * .2 : 0;
        var s = new Solid().Box(0, x, y * .05, y, low, z);
        if (legs) s.Legs(x, y, low, Math.Min(x, y) * .1, 1);
        double h = (z - low) / rows;
        for (int i = 0; i < rows; i++)
            s.Box(x * .06, x * .94, y * .02, y * .05, low + (i + .1) * h, low + (i + .9) * h).Box(x * .42, x * .58, 0, y * .02, low + (i + .5) * h, low + (i + .6) * h);
        return s;
    }

    // An open cupboard; with drawer its uppermost shelf is closed.
    static Solid Shelves(double x, double y, double z, int rows, bool drawer, bool legs)
    {
        double low = legs ? z * .25 : 0, w = Math.Min(x, y) * .06;
        var s = new Solid().Box(0, w, 0, y, low, z).Box(x - w, x, 0, y, low, z).Box(w, x - w, y - w, y, low, z);
        if (legs) s.Legs(x, y, low, w * 1.5);
        for (int i = 0; i <= rows; i++)
        {
            double h = low + i * (z - low - w) / rows;
            s.Box(w, x - w, 0, y - w, h, h + w);
        }
        if (drawer) s.Box(w, x - w, y * .03, y - w, low + (rows - 1) * (z - low - w) / rows + w, z - w).Box(x * .4, x * .6, 0, y * .03, z * .72, z * .78);
        return s;
    }

    // ---- Boxes and round things ----

    static Solid Crate(double x, double y, double z)
    {
        var s = new Solid().Box(x * .04, x * .96, y * .04, y * .96, z * .04, z * .96);
        return x < y ? s.Box(0, x, y * .08, y * .2, 0, z).Box(0, x, y * .8, y * .92, 0, z) : s.Box(x * .08, x * .2, 0, y, 0, z).Box(x * .8, x * .92, 0, y, 0, z);
    }

    // A box with a handle on its lid.
    static Solid CarryCase(double x, double y, double z) => Upright(x, y, (l, d) => new Solid().Box(0, l, 0, d, 0, z * .82).Box(l * .25, l * .75, d * .42, d * .58, z * .93, z)
        .Box(l * .25, l * .32, d * .42, d * .58, z * .82, z).Box(l * .68, l * .75, d * .42, d * .58, z * .82, z));

    static Solid Tub(double x, double y, double z, double legs)
    {
        double low = z * legs, w = Math.Min(x, y) * .08;
        var s = new Solid().Box(0, x, 0, y, low, low + w).Box(0, x, 0, w, low, z).Box(0, x, y - w, y, low, z).Box(0, w, w, y - w, low, z).Box(x - w, x, w, y - w, low, z);
        return legs != 0 ? s.Legs(x, y, low, w) : s;
    }

    static Solid Tyres(double x, double y, double z, int n)
    {
        double r = Math.Min(Math.Min(x, y), 110) / 2;
        var s = new Solid();
        if (n == 1) return s.Round(x / 2, y / 2, x / 2, y / 2, 0, z * .5, n: 14).Round(x / 2, y / 2, x / 2, y / 2, z * .5, z, .75, 14);
        for (int i = 0; i < n; i++)
            s.Round(r + (x - 2 * r) * (i * .37 % 1), r + (y - 2 * r) * i / (n - 1), r, r, z * (i % 3) / 3, z * (i % 3 + .85) / 3, n: 12);
        return s;
    }

    // ---- Plants, poles and the rest ----

    // Flat leaves around a middle, one-sided: the red surface is drawn from both sides.
    static Solid Leaves(Solid s, double cx, double cy, double rx, double ry, double z0, double z1, int n = 7)
    {
        for (int i = 0; i < n; i++)
        {
            double w = 2 * Math.PI * i / n, c = Math.Cos(w), q = Math.Sin(w), up = i % 2 == 1 ? .55 : 1;
            int k = s.Points.Count;
            s.Points.AddRange([new(cx, cy, z0), new(cx + (.55 * c - .22 * q) * rx, cy + (.55 * q + .22 * c) * ry, z0 + (z1 - z0) * up * .6),
                new(cx + c * rx, cy + q * ry, z0 + (z1 - z0) * up), new(cx + (.55 * c + .22 * q) * rx, cy + (.55 * q - .22 * c) * ry, z0 + (z1 - z0) * up * .6)]);
            s.Triangles.AddRange([(k, k + 1, k + 2), (k, k + 2, k + 3)]);
        }
        return s;
    }

    static Solid PotPlant(double x, double y, double z, double pot)
    {
        double r = Math.Min(Math.Min(x, y), z * .7) * .3;
        var s = new Solid().Round(x / 2, y / 2, r * .7, r * .7, 0, z * pot, 1.45).Round(x / 2, y / 2, r * .12, r * .12, z * pot, z * .6, n: 6);
        return Leaves(s, x / 2, y / 2, x / 2, y / 2, z * (pot + .1), z);
    }

    static Solid Crop(double x, double y, double z)
    {
        var s = new Solid().Round(x / 2, y / 2, 3, 3, 0, z * .85, n: 5);
        for (int i = 0; i < 3; i++) Leaves(s, x / 2, y / 2, x / 2, y / 2, z * i * .27, z * (i * .27 + .46), 5);
        return s;
    }

    static Solid Vine(double x, double y, double z)
    {
        var s = Leaves(Leaves(new Solid(), x * .3, y * .3, x * .3, y * .3, 0, z * .5), x * .7, y * .7, x * .3, y * .3, 0, z * .5);
        foreach (var (a, b) in new[] { (.3, .35), (.6, .3), (.65, .7) }) s.Round(a * x, b * y, z * .5, z * .5, 0, z, .7, 8);
        return s;
    }

    static Solid BellPost(double x, double y, double z)
    {
        double w = Math.Min(y, 12);
        return new Solid().Box(x - w, x, y / 2 - w / 2, y / 2 + w / 2, 0, z).Box(0, x - w, y * .45, y * .55, z * .88, z * .91)
            .Round(y / 2, y / 2, y / 2, y / 2, z * .7, z * .88, .4, 8);
    }

    // Two uprights on feet, with bars between them.
    static Solid Frame(double x, double y, double z) => Upright(x, y, (l, d) =>
    {
        var s = new Solid();
        foreach (double a in new[] { 0, l - 6 }) s.Box(a, a + 6, d * .45, d * .55, 0, z).Box(a, a + 6, 0, d, 0, 5);
        foreach (double h in z > l ? new[] { .95, .5 } : [.92]) s.Box(0, l, d * .45, d * .55, h * z, h * z + 5);
        return s;
    });

    // Things hung from a line.
    static Solid Hanging(double x, double y, double z) => Upright(x, y, (l, d) =>
    {
        double k = Math.Max(1, Math.Round(l / 40));
        var s = new Solid().Box(0, l, d * .47, d * .53, z * .95, z);
        for (int i = 0; i < k; i++) s.Round((i + .5) * l / k, d / 2, Math.Min(16, l * .5), d / 2, z * (i % 2 == 1 ? .1 : .3), z * .8, .6, 6);
        return s;
    });

    static Solid Trestle(double x, double y, double z)
    {
        var s = new Solid().Box(0, x, y * .3, y * .7, z * .85, z).Box(x * .2, x * .8, y * .2, y * .8, z * .55, z * .85);
        foreach (double a in new[] { .08, .86 })
            s.Slant(a * x, (a + .06) * x, 0, y * .4, 0, z * .8, z * .08, z * .88).Slant(a * x, (a + .06) * x, y * .6, y, z * .8, 0, z * .88, z * .08);
        return s;
    }

    static Solid Weights(double x, double y, double z)
    {
        var s = new Solid().Box(x * .35, x * .65, 0, y * .8, z * .42, z * .52).Box(x * .45, x * .55, y * .05, y * .1, 0, z * .42).Box(0, x, y * .83, y * .87, z * .85, z * .9);
        foreach (double a in new[] { .25, .7 }) s.Box(a * x, (a + .05) * x, y * .82, y * .9, 0, z * .85);
        foreach (double a in new[] { .02, .92 }) s.Box(a * x, (a + .06) * x, y * .7, y, z * .74, z);
        return s;
    }

    static Solid Campfire(double x, double y, double z)
    {
        var s = new Solid().Round(x / 2, y / 2, x * .25, y * .25, 0, z, .1, 6);
        for (int i = 0; i < 8; i++)
        {
            double w = 2 * Math.PI * i / 8, a = x / 2 + .42 * x * Math.Cos(w), b = y / 2 + .42 * y * Math.Sin(w);
            s.Box(a - x * .07, a + x * .07, b - y * .07, b + y * .07, 0, z * .3);
        }
        return s;
    }
}
