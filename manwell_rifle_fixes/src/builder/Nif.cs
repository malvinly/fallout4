// A Fallout 4 mesh file (NIF 20.2.0.7, Bethesda version 130) split into its header, its blocks and its footer,
// and the two edits the mod makes to one. Needs neither the game nor a library, so the tests compile it.
//
// Only what the edits need is read: the block list, the block types, the string table. A block is kept as bytes
// and written back with the size it has then, so a block may change length. A file of another version, or one
// that ends before its header, its blocks or its footer's root list do, throws InvalidDataException; so does
// an edit that does not find exactly what it is to change. What a block holds beyond that is not checked.
using System.Buffers.Binary;
using System.Text;

namespace ManwellRifleFixes;

public sealed class Nif
{
    readonly byte[] head;
    readonly int sizesAt;
    readonly ushort[] typeIndex;
    readonly byte[] tail;

    public IReadOnlyList<string> Types { get; }
    public IReadOnlyList<string> Strings { get; }
    public List<byte[]> Blocks { get; } = [];

    public Nif(byte[] data)
    {
        try
        {
            int p = Array.IndexOf(data, (byte)'\n') + 1;
            if (p == 0) throw new InvalidDataException("No header line.");
            // version (4), endian (1), user version (4), block count (4), Bethesda version (4)
            if (U32(data, p) != 0x14020007) throw new InvalidDataException($"File version {U32(data, p):X8}, not 20.2.0.7.");
            int blockCount = checked((int)U32(data, p + 9));
            if (U32(data, p + 13) != 130) throw new InvalidDataException($"Bethesda version {U32(data, p + 13)}, not 130.");
            p += 17;
            for (int i = 0; i < 4; i++) p += 1 + data[p];   // author, process script, export script, max file path

            int typeCount = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(p));
            p += 2;
            var types = new string[typeCount];
            for (int i = 0; i < typeCount; i++) types[i] = Sized(data, ref p);
            Types = types;

            typeIndex = new ushort[blockCount];
            for (int i = 0; i < blockCount; i++) typeIndex[i] = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(p + 2 * i));
            p += 2 * blockCount;
            sizesAt = p;
            var sizes = new int[blockCount];
            for (int i = 0; i < blockCount; i++) sizes[i] = checked((int)U32(data, p + 4 * i));
            p += 4 * blockCount;

            int stringCount = checked((int)U32(data, p));
            p += 8;                                         // the count and the longest string's length
            var strings = new string[stringCount];
            for (int i = 0; i < stringCount; i++) strings[i] = Sized(data, ref p);
            Strings = strings;

            p += 4 + 4 * checked((int)U32(data, p));        // groups
            head = data[..p];
            foreach (int size in sizes)
            {
                Blocks.Add(data.AsSpan(p, size).ToArray());
                p += size;
            }
            tail = data[p..];
            // the footer: a count of roots and that many block numbers
            if (tail.Length < 4 || tail.Length != 4 + 4 * (long)U32(tail, 0)) throw new InvalidDataException("The footer is not a root list that ends the file.");
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException("The file ends before its header says it does.", e);
        }
    }

    /// <summary>A block's type. The index's top bit is a flag, not part of the index.</summary>
    public string TypeOf(int block) => (typeIndex[block] & 0x7FFF) < Types.Count ? Types[typeIndex[block] & 0x7FFF]
        : throw new InvalidDataException($"Block {block} has a type the file does not list.");

    /// <summary>The name of a block that starts with a name, as most do: an index into the string table.</summary>
    public string NameOf(int block)
    {
        if (Blocks[block].Length < 4) return "";
        int index = BinaryPrimitives.ReadInt32LittleEndian(Blocks[block]);
        return index >= 0 && index < Strings.Count ? Strings[index] : "";
    }

    /// <summary>The one block of a type, and of a name when one is given. Throws when there is none or more than one.</summary>
    public int Find(string type, string? name = null)
    {
        var hits = Enumerable.Range(0, Blocks.Count).Where(i => TypeOf(i) == type && (name is null || NameOf(i) == name)).ToList();
        return hits.Count == 1 ? hits[0] : throw new InvalidDataException($"Expected one {type} {name}, found {hits.Count}.");
    }

    public byte[] Write()
    {
        var bytes = new byte[head.Length + Blocks.Sum(b => b.Length) + tail.Length];
        head.CopyTo(bytes, 0);
        int p = head.Length;
        for (int i = 0; i < Blocks.Count; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(sizesAt + 4 * i), (uint)Blocks[i].Length);
            Blocks[i].CopyTo(bytes, p);
            p += Blocks[i].Length;
        }
        tail.CopyTo(bytes, p);
        return bytes;
    }

    // ---- Connect points: where one part of a weapon takes another ----

    /// <summary>The points of the file's one BSConnectPoint::Parents block, in order.</summary>
    public IReadOnlyList<string> ConnectPoints() => Points(Blocks[Find("BSConnectPoint::Parents")]).Select(p => p.Name).ToList();

    /// <summary>Renames the one connect point called <paramref name="from"/>. Throws when there is not exactly
    /// one, or when a point called <paramref name="to"/> is already there. Nothing else in the file changes but
    /// the block's length.</summary>
    public void RenameConnectPoint(string from, string to)
    {
        int block = Find("BSConnectPoint::Parents");
        var points = Points(Blocks[block]);
        var hits = points.Where(p => p.Name == from).ToList();
        if (hits.Count != 1 || points.Any(p => p.Name == to))
            throw new InvalidDataException($"Connect points are {string.Join(", ", points.Select(p => p.Name))}: expected one {from} and no {to}.");
        byte[] old = Blocks[block], name = Encoding.Latin1.GetBytes(to);
        int at = hits[0].At, oldLength = 4 + from.Length;
        var changed = new byte[old.Length - oldLength + 4 + name.Length];
        old.AsSpan(0, at).CopyTo(changed);
        BinaryPrimitives.WriteUInt32LittleEndian(changed.AsSpan(at), (uint)name.Length);
        name.CopyTo(changed, at + 4);
        old.AsSpan(at + oldLength).CopyTo(changed.AsSpan(at + 4 + name.Length));
        Blocks[block] = changed;
    }

    static List<(int At, string Name)> Points(byte[] block)
    {
        // Per point: the parent's name and the point's name, each a length and its characters, then rotation
        // (4 floats), position (3 floats) and scale (1 float).
        try
        {
            int p = 4, count = checked((int)U32(block, p));
            p += 4;
            var points = new List<(int, string)>();
            for (int i = 0; i < count; i++)
            {
                Sized(block, ref p);
                int at = p;
                points.Add((at, Sized(block, ref p)));
                p += 32;
            }
            if (p != block.Length) throw new InvalidDataException("The connect point block was not read to its end.");
            return points;
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentOutOfRangeException or OverflowException)
        {
            throw new InvalidDataException("The connect point block ends early.", e);
        }
    }

    // ---- A shape's place ----

    /// <summary>The height (the third position value) of the one BSTriShape of that name.</summary>
    public float ShapeHeight(string shape)
    {
        int block = Find("BSTriShape", shape);
        return BinaryPrimitives.ReadSingleLittleEndian(Blocks[block].AsSpan(HeightAt(Blocks[block])));
    }

    /// <summary>Sets that height. Four bytes of the block change.</summary>
    public void SetShapeHeight(string shape, float height)
    {
        int block = Find("BSTriShape", shape);
        BinaryPrimitives.WriteSingleLittleEndian(Blocks[block].AsSpan(HeightAt(Blocks[block])), height);
    }

    static int HeightAt(byte[] block)
    {
        // name (4), extra data count (4) and that many links, controller (4), flags (4), then the position
        int at = 4 + 4 + 4 * checked((int)U32(block, 4)) + 4 + 4 + 8;
        return at + 4 <= block.Length ? at : throw new InvalidDataException("The shape block ends before its position.");
    }

    static uint U32(byte[] data, int at) => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(at, 4));

    static string Sized(byte[] data, ref int p)
    {
        int length = checked((int)U32(data, p));
        string text = Encoding.Latin1.GetString(data, p + 4, length);
        p += 4 + length;
        return text;
    }
}
