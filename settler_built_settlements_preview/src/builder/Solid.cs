// A simple solid made of boxes, cylinders and slanted slabs, in game units. Every face turns its front outwards.
namespace SettlerBuiltSettlementsPreview;

public readonly record struct Point(double X, double Y, double Z);

public sealed class Solid
{
    public List<Point> Points = [];
    public List<(int A, int B, int C)> Triangles = [];

    // Eight corners: four around the bottom, counterclockwise seen from above, then the four above them.
    public Solid Corners(params Point[] p)
    {
        int k = Points.Count;
        Points.AddRange(p);
        foreach (var (a, b, c, d) in new[] { (3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7) })
        {
            Triangles.Add((k + a, k + b, k + c));
            Triangles.Add((k + a, k + c, k + d));
        }
        return this;
    }

    public Solid Box(double x0, double x1, double y0, double y1, double z0, double z1) => Slant(x0, x1, y0, y1, z0, z0, z1, z1);

    // A box whose underside and top run from one height at y0 to another at y1.
    public Solid Slant(double x0, double x1, double y0, double y1, double low0, double low1, double top0, double top1) =>
        Corners(new(x0, y0, low0), new(x1, y0, low0), new(x1, y1, low1), new(x0, y1, low1),
                new(x0, y0, top0), new(x1, y0, top0), new(x1, y1, top1), new(x0, y1, top1));

    // A cylinder, or a cone when top, the size of its upper end, is not 1.
    public Solid Round(double cx, double cy, double rx, double ry, double z0, double z1, double top = 1, int n = 10)
    {
        int k = Points.Count;
        var ring = Enumerable.Range(0, n).Select(i => (C: Math.Cos(2 * Math.PI * i / n), S: Math.Sin(2 * Math.PI * i / n))).ToList();
        Points.AddRange(ring.Select(r => new Point(cx + rx * r.C, cy + ry * r.S, z0)));
        Points.AddRange(ring.Select(r => new Point(cx + rx * top * r.C, cy + ry * top * r.S, z1)));
        Points.Add(new(cx, cy, z0));
        Points.Add(new(cx, cy, z1));
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Triangles.AddRange([(k + i, k + j, k + n + j), (k + i, k + n + j, k + n + i), (k + 2 * n, k + j, k + i), (k + 2 * n + 1, k + n + i, k + n + j)]);
        }
        return this;
    }

    public Solid Legs(double x, double y, double z, double w, double inset = 0)
    {
        foreach (double a in new[] { inset, x - w - inset })
            foreach (double b in new[] { inset, y - w - inset })
                Box(a, a + w, b, b + w, 0, z);
        return this;
    }

    public Solid Move(Func<Point, Point> to)
    {
        Points = Points.ConvertAll(p => to(p));
        return this;
    }

    // After a move that swaps left and right the faces are turned round again.
    public Solid Flip()
    {
        Triangles = Triangles.ConvertAll(t => (t.A, t.C, t.B));
        return this;
    }

    public Solid Add(Solid other)
    {
        int k = Points.Count;
        Points.AddRange(other.Points);
        Triangles.AddRange(other.Triangles.Select(t => (t.A + k, t.B + k, t.C + k)));
        return this;
    }
}
