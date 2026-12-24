// Where something stands: a turn (nine numbers, row by row) and a move.
namespace SettlerBuiltSettlementsPreview;

public sealed record Place(double[] Turn, Point Move)
{
    public static readonly Place Same = new([1, 0, 0, 0, 1, 0, 0, 0, 1], default);

    public static Point Turned(double[] r, Point v) =>
        new(r[0] * v.X + r[1] * v.Y + r[2] * v.Z, r[3] * v.X + r[4] * v.Y + r[5] * v.Z, r[6] * v.X + r[7] * v.Y + r[8] * v.Z);

    public Point Put(Point v)
    {
        var a = Turned(Turn, v);
        return new(a.X + Move.X, a.Y + Move.Y, a.Z + Move.Z);
    }

    // The way back: from the world into this place.
    public Point Back(Point v) =>
        Turned([Turn[0], Turn[3], Turn[6], Turn[1], Turn[4], Turn[7], Turn[2], Turn[5], Turn[8]], new(v.X - Move.X, v.Y - Move.Y, v.Z - Move.Z));

    public static double[] Times(double[] a, double[] b)
    {
        var c = new double[9];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                c[3 * i + j] = 0 + a[3 * i] * b[j] + a[3 * i + 1] * b[3 + j] + a[3 * i + 2] * b[6 + j];
        return c;
    }

    // Another place inside this one.
    public Place Join(Place inner) => new(Times(Turn, inner.Turn), Put(inner.Move));

    // The turn of a placed object, from its three angles in radians: about Z first, then Y, then X.
    public static double[] FromAngles(double x, double y, double z)
    {
        double cx = Math.Cos(x), sx = Math.Sin(x), cy = Math.Cos(y), sy = Math.Sin(y), cz = Math.Cos(z), sz = Math.Sin(z);
        return Times([1, 0, 0, 0, cx, sx, 0, -sx, cx], Times([cy, 0, -sy, 0, 1, 0, sy, 0, cy], [cz, sz, 0, -sz, cz, 0, 0, 0, 1]));
    }

    public static Point Unit(Point v)
    {
        double n = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
        return n == 0 ? v : new(v.X / n, v.Y / n, v.Z / n);
    }

    public static (Point Low, Point High) Box(IEnumerable<Point> points)
    {
        double x0 = double.MaxValue, y0 = x0, z0 = x0, x1 = double.MinValue, y1 = x1, z1 = x1;
        foreach (var p in points)
        {
            x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); z0 = Math.Min(z0, p.Z);
            x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); z1 = Math.Max(z1, p.Z);
        }
        return (new(x0, y0, z0), new(x1, y1, z1));
    }
}
