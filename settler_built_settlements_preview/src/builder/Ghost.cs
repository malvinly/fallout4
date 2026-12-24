// Writes a whole plan as one red see-through model without collision, one shape for each piece. No library is needed
// here, so the test program compiles this file too.
using System.Text;

namespace SettlerBuiltSettlementsPreview;

// One piece of a plan: its object's name, its model, where it stands.
public sealed record Piece(string Name, string Model, Place Place);

public static class Ghost
{
    static readonly float[] Red = [1.0f, 0.04f, 0.02f, 1.0f];
    const float Bright = 0.6f, Face = 0.12f, Edge = 0.45f;          // how solid a surface looks from the front and from the side
    const string White = @"textures\Effects\ColorWhiteUtility.dds";
    static readonly string[] Types = ["NiNode", "BSTriShape", "BSEffectShaderProperty", "NiAlphaProperty"];

    // The end of a shape block, ready to be written for every piece that uses it.
    public sealed record Shape(byte[] Ball, byte[] Rest, int Triangles);

    static byte[] Bytes(Action<BinaryWriter> write)
    {
        var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, Encoding.Latin1)) write(w);
        return stream.ToArray();
    }

    static void Text(BinaryWriter w, string s) { w.Write(s.Length); w.Write(Encoding.Latin1.GetBytes(s)); }

    public static Shape Make(List<Point> points, List<Point> directions, List<(int A, int B, int C)> triangles)
    {
        if (triangles.Count == 0 || points.Count > 65535) throw new InvalidDataException($"{triangles.Count} triangles and {points.Count} points do not make one shape");
        var (low, high) = Place.Box(points);
        Point c = new((low.X + high.X) / 2, (low.Y + high.Y) / 2, (low.Z + high.Z) / 2);
        double far = points.Max(p => (p.X - c.X) * (p.X - c.X) + (p.Y - c.Y) * (p.Y - c.Y) + (p.Z - c.Z) * (p.Z - c.Z));
        static byte Byte(double x) => (byte)Math.Clamp(Math.Round((x + 1) * 127.5), 0, 255);
        return new(Bytes(w => { foreach (double x in new[] { c.X, c.Y, c.Z, Math.Sqrt(far) }) w.Write((float)x); }), Bytes(w =>
        {
            w.Write(0x0001B00000430205UL);
            w.Write(triangles.Count);
            w.Write((ushort)points.Count);
            w.Write(points.Count * 20 + triangles.Count * 6);
            for (int i = 0; i < points.Count; i++)
            {
                foreach (double x in new[] { points[i].X, points[i].Y, points[i].Z, 1.0, 0.5, 0.5 }) w.Write((Half)x);
                w.Write([Byte(directions[i].X), Byte(directions[i].Y), Byte(directions[i].Z), 128, 255, 128, 128, 128]);
            }
            foreach (var t in triangles) { w.Write((ushort)t.A); w.Write((ushort)t.B); w.Write((ushort)t.C); }
        }), triangles.Count);
    }

    // A simple solid: every triangle gets points of its own, so that each face has one direction.
    public static Shape Make(Solid solid)
    {
        var points = new List<Point>();
        var directions = new List<Point>();
        foreach (var t in solid.Triangles)
        {
            Point a = solid.Points[t.A], b = solid.Points[t.B], c = solid.Points[t.C];
            double px = b.X - a.X, py = b.Y - a.Y, pz = b.Z - a.Z, qx = c.X - a.X, qy = c.Y - a.Y, qz = c.Z - a.Z;
            Point cross = new(py * qz - pz * qy, pz * qx - px * qz, px * qy - py * qx);
            if (cross == default) continue;
            points.AddRange([a, b, c]);
            directions.AddRange(Enumerable.Repeat(Place.Unit(cross), 3));
        }
        return Make(points, directions, [.. Enumerable.Range(0, points.Count / 3).Select(i => (3 * i, 3 * i + 1, 3 * i + 2))]);
    }

    public static byte[] File(string name, IReadOnlyList<Piece> pieces, Point middle, Func<string, Shape> shapeOf)
    {
        // Blocks: the node, then a shape, its look and its blending for each piece. Never one look for several shapes: the
        // game then draws only a piece or two at a time.
        List<string> texts = [name, .. pieces.Select(p => p.Name), ""];
        int none = texts.Count - 1;
        var blocks = new List<(ushort Type, byte[] Bytes)>
        {
            (0, Bytes(w =>
            {
                w.Write(0); w.Write(0); w.Write(-1); w.Write(14);
                foreach (float x in new float[] { 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 1 }) w.Write(x);
                w.Write(-1);
                w.Write(pieces.Count);
                for (int k = 0; k < pieces.Count; k++) w.Write(3 * k + 1);
            })),
        };
        byte[] look = Bytes(w =>
        {
            w.Write(none); w.Write(0); w.Write(-1);
            w.Write(0x80000040); w.Write(0x10);                     // depth test and edge falloff; both sides
            foreach (float x in new float[] { 0, 0, 1, 1 }) w.Write(x);
            Text(w, White);
            w.Write([3, 0x80, 0, 0]);                               // how textures repeat; half lit by the surroundings
            foreach (float x in new[] { 1.0f, 0.1f, Face, Edge }) w.Write(x);
            foreach (float x in Red) w.Write(x);
            w.Write(Bright); w.Write(64.0f);
            for (int i = 0; i < 4; i++) Text(w, "");
            w.Write(1.0f);
        });
        byte[] blending = Bytes(w => { w.Write(none); w.Write(0); w.Write(-1); w.Write((ushort)0x10ED); w.Write((byte)0x80); });
        for (int k = 0; k < pieces.Count; k++)
        {
            var (at, shape) = (pieces[k].Place, shapeOf(pieces[k].Model));
            blocks.Add((1, Bytes(w =>
            {
                w.Write(k + 1); w.Write(0); w.Write(-1); w.Write(14);
                foreach (double x in new[] { at.Move.X - middle.X, at.Move.Y - middle.Y, at.Move.Z - middle.Z }) w.Write((float)x);
                foreach (double x in at.Turn) w.Write((float)x);
                w.Write(1.0f); w.Write(-1);
                w.Write(shape.Ball);
                w.Write(-1); w.Write(3 * k + 2); w.Write(3 * k + 3);
                w.Write(shape.Rest);
            })));
            blocks.Add((2, look));
            blocks.Add((3, blending));
        }
        return Bytes(w =>
        {
            w.Write(Encoding.ASCII.GetBytes("Gamebryo File Format, Version 20.2.0.7\n"));
            w.Write(0x14020007); w.Write((byte)1); w.Write(12); w.Write(blocks.Count); w.Write(130);
            for (int i = 0; i < 4; i++) { w.Write((byte)1); w.Write((byte)0); }
            w.Write((ushort)Types.Length);
            foreach (string t in Types) Text(w, t);
            foreach (var b in blocks) w.Write(b.Type);
            foreach (var b in blocks) w.Write(b.Bytes.Length);
            w.Write(texts.Count); w.Write(texts.Max(t => t.Length));
            foreach (string t in texts) Text(w, t);
            w.Write(0);
            foreach (var b in blocks) w.Write(b.Bytes);
            w.Write(1); w.Write(0);
        });
    }
}
