// Reads the triangles a Fallout 4 model (.nif) shows, in the model's own space: every node's move, turn and scale applied,
// hidden and effect-only shapes left out, skinned shapes in their resting pose. No library is needed here, so the test
// program compiles this file too.
using System.Buffers.Binary;
using System.Text;

namespace SettlerBuiltSettlementsPreview;

public sealed record Mesh(string Name, List<Point> Points, List<Point> Directions, List<(int A, int B, int C)> Triangles, int Shader, int Blend);

public sealed class Nif
{
    static readonly HashSet<string> ShapeTypes = ["BSTriShape", "BSSubIndexTriShape", "BSMeshLODTriShape"];
    static readonly HashSet<string> NodeTypes = ["NiNode", "BSFadeNode", "BSValueNode", "NiSwitchNode", "BSOrderedNode", "NiBillboardNode", "BSLeafAnimNode",
        "BSTreeNode", "BSMultiBoundNode", "BSRangeNode", "BSDamageStage", "BSBlastNode", "BSDebrisNode"];

    readonly byte[] data;
    public readonly List<(string Type, int At, int Size)> Blocks = [];
    public readonly List<string> Texts = [];

    int Int(int at) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at));
    double Float(int at) => BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(at));
    double Half(int at) => (double)BinaryPrimitives.ReadHalfLittleEndian(data.AsSpan(at));
    int Short(int at) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(at));

    public Nif(byte[] file)
    {
        data = file;
        int p = Array.IndexOf(data, (byte)'\n') + 1;
        int count = Int(p + 9);
        if (Int(p) != 0x14020007 || Int(p + 5) != 12 || Int(p + 13) != 130) throw new InvalidDataException("not a Fallout 4 model");
        p += 17;
        for (int i = 0; i < 4; i++) p += 1 + data[p];               // author, process script, export script, file path
        var types = new string[Short(p)];
        p += 2;
        for (int i = 0; i < types.Length; i++) { types[i] = Encoding.Latin1.GetString(data, p + 4, Int(p)); p += 4 + Int(p); }
        int kinds = p, sizes = p + 2 * count;
        p = sizes + 4 * count;
        int texts = Int(p);
        p += 8;
        for (int i = 0; i < texts; i++) { Texts.Add(Encoding.Latin1.GetString(data, p + 4, Int(p))); p += 4 + Int(p); }
        p += 4 + 4 * Int(p);
        for (int i = 0; i < count; i++) { Blocks.Add((types[Short(kinds + 2 * i)], p, Int(sizes + 4 * i))); p += Int(sizes + 4 * i); }
        End = p;
    }

    // Where the last block ends; the file's list of roots follows, 8 bytes when there is one root.
    public int End { get; }
    public int Length => data.Length;

    string Text(int i) => i >= 0 && i < Texts.Count ? Texts[i] : "";

    // The shapes with their triangles; with effects: the effect shapes alone (flames, glows, and the previews of this mod).
    public List<Mesh> Meshes(bool effects = false)
    {
        var world = new Dictionary<int, Place>();
        var seen = new HashSet<int>();
        var shapes = new List<(string Name, Place Place, int At)>();
        var todo = new Stack<(int Block, Place Above, bool Hidden, int Depth)>();
        todo.Push((0, Place.Same, false, 0));
        while (todo.TryPop(out var now))
        {
            int i = now.Block;
            if (i < 0 || seen.Contains(i) || !(ShapeTypes.Contains(Blocks[i].Type) || NodeTypes.Contains(Blocks[i].Type))) continue;
            seen.Add(i);
            int p = Blocks[i].At;
            string name = Text(Int(p));
            p += 12 + 4 * Int(p + 4);
            int flags = Int(p);
            double scale = Float(p + 52);
            var place = now.Depth == 0 ? Place.Same : now.Above.Join(new([.. Enumerable.Range(0, 9).Select(k => Float(p + 16 + 4 * k) * scale)], new(Float(p + 4), Float(p + 8), Float(p + 12))));
            p += 60;                                                // past the collision link
            bool hidden = now.Hidden || (flags & 1) != 0 || name.StartsWith("editormarker", StringComparison.OrdinalIgnoreCase);
            world[i] = place;
            if (NodeTypes.Contains(Blocks[i].Type))
            {
                int children = Int(p);
                for (int k = 0; k < (Blocks[i].Type == "NiSwitchNode" ? Math.Min(1, children) : children); k++) todo.Push((Int(p + 4 + 4 * k), place, hidden, now.Depth + 1));
            }
            else if (!hidden) shapes.Add((name, place, p + 16));    // past the bounding ball
        }
        var meshes = new List<Mesh>();
        foreach (var (name, place, start) in shapes)
        {
            int p = start, skin = Int(p), shader = Int(p + 4), blend = Int(p + 8);
            ulong layout = BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(p + 12));
            int triangles = Int(p + 20), points = Short(p + 24), size = Int(p + 26);
            if (effects != (shader >= 0 && Blocks[shader].Type == "BSEffectShaderProperty")) continue;
            if (size == 0 && skin < 0) continue;                    // only where dust or smoke comes from: nothing drawn
            if (size == 0) throw new InvalidDataException($"shape '{name}' keeps its points elsewhere");
            p += 30;
            int step = (int)(layout & 0xF) * 4;
            ulong has = layout >> 44;
            Point Read(int at) => (has & 0x400) != 0 ? new(Float(at), Float(at + 4), Float(at + 8)) : new(Half(at), Half(at + 2), Half(at + 4));
            int d = (int)(layout >> 16 & 0xF) * 4;
            var places = new List<Place>();
            if (skin >= 0 && (has & 0x40) != 0)
            {
                int q = Blocks[skin].At, bones = Int(q + 8), list = Blocks[Int(q + 4)].At + 4;
                for (int b = 0; b < bones; b++)
                {
                    int f = list + b * 68 + 16;
                    double scale = Float(f + 48);
                    places.Add(world.GetValueOrDefault(Int(q + 12 + 4 * b), Place.Same).Join(
                        new([.. Enumerable.Range(0, 9).Select(k => Float(f + 4 * k) * scale)], new(Float(f + 36), Float(f + 40), Float(f + 44)))));
                }
            }
            int weights = (int)(layout >> 28 & 0xF) * 4;
            var mesh = new Mesh(name, new(points), new(points), new(triangles), shader, blend);
            for (int k = 0; k < points; k++)
            {
                int at = p + k * step;
                var own = place;
                if (places.Count > 0)
                {
                    // a lid or a lock hangs on one bone: the heaviest one is the point's place
                    int heaviest = 0;
                    for (int w = 1; w < 4; w++) if (Half(at + weights + 2 * w) > Half(at + weights + 2 * heaviest)) heaviest = w;
                    own = places[data[at + weights + 8 + heaviest]];
                }
                var direction = (has & 8) != 0 ? new Point(data[at + d] / 127.5 - 1, data[at + d + 1] / 127.5 - 1, data[at + d + 2] / 127.5 - 1) : new(0, 0, 1);
                mesh.Points.Add(own.Put(Read(at)));
                mesh.Directions.Add(Place.Unit(Place.Turned(own.Turn, direction)));
            }
            for (int k = 0; k < triangles; k++)
            {
                int at = p + points * step + 6 * k;
                mesh.Triangles.Add((Short(at), Short(at + 2), Short(at + 4)));
            }
            meshes.Add(mesh);
        }
        return meshes;
    }
}
