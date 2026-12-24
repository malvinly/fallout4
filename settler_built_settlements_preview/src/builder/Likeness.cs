// Compares two surfaces in space, to find a simple shape that fills its model's box and still looks like something else.
namespace SettlerBuiltSettlementsPreview;

public static class Likeness
{
    const double Side = 35;             // game units, about half a metre

    // The cells of space a surface passes through.
    public static HashSet<(int X, int Y, int Z)> Cells(IEnumerable<(Point A, Point B, Point C)> surface)
    {
        var cells = new HashSet<(int, int, int)>();
        foreach (var (a, b, c) in surface)
        {
            double Far(Point p, Point q) => Math.Max(Math.Abs(p.X - q.X), Math.Max(Math.Abs(p.Y - q.Y), Math.Abs(p.Z - q.Z)));
            int n = Math.Max(1, (int)Math.Ceiling(Math.Max(Far(a, b), Math.Max(Far(b, c), Far(a, c))) / Side * 2));
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n - i; j++)
                {
                    int Cell(double p, double q, double r) => (int)Math.Floor((p * (n - i - j) + q * i + r * j) / n / Side);
                    cells.Add((Cell(a.X, b.X, c.X), Cell(a.Y, b.Y, c.Y), Cell(a.Z, b.Z, c.Z)));
                }
        }
        return cells;
    }

    // How many cells of one have nothing of the other in them or next to them.
    public static int Alone(HashSet<(int X, int Y, int Z)> one, HashSet<(int X, int Y, int Z)> other)
    {
        int[] near = [-1, 0, 1];
        return one.Count(c => !near.Any(x => near.Any(y => near.Any(z => other.Contains((c.X + x, c.Y + y, c.Z + z))))));
    }

    // Unlike when more than 24 cells and a twentieth of either surface are alone: a wall too many, or one that is missing.
    public static bool Unlike(HashSet<(int X, int Y, int Z)> one, HashSet<(int X, int Y, int Z)> other) =>
        new[] { (one, other), (other, one) }.Any(p => Alone(p.Item1, p.Item2) is var alone && alone > 24 && alone > p.Item1.Count / 20);
}
