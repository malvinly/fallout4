// Reads a Fallout 4 general archive (.ba2, kind GNRL): the paths it holds and each file's bytes. Needs neither
// the game nor a library, so the tests compile it. Used for the Creation's archive, which the meshes are made
// from, and for reading back the archive the build packs.
//
// The layout: "BTDX", version, "GNRL", file count, where the names start (24 bytes); then per file 36 bytes
// (name hash, extension, folder hash, flags, where the data starts, packed size, size, an end mark); the
// data; then the names, each a 2-byte length and its characters. A file with a packed size is zlib data.
// Versions 1, 7 and 8 are read (the game's own archives and those its Archive2 writes); any other is refused.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace ManwellRifleFixes;

public sealed class Ba2
{
    readonly byte[] data;
    readonly Dictionary<string, (long At, int Packed, int Size)> files = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The paths in the archive, with backslashes, in its order.</summary>
    public IReadOnlyList<string> Paths { get; }

    public Ba2(byte[] data)
    {
        this.data = data;
        try
        {
            if (Encoding.Latin1.GetString(data, 0, 4) != "BTDX") throw new InvalidDataException("Not an archive: it does not start with BTDX.");
            uint version = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4));
            if (version is not (1 or 7 or 8)) throw new InvalidDataException($"Archive version {version}, not 1, 7 or 8.");
            if (Encoding.Latin1.GetString(data, 8, 4) != "GNRL") throw new InvalidDataException("Not a general archive.");
            int count = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(12)));
            int names = checked((int)BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(16)));
            var paths = new List<string>();
            for (int i = 0; i < count; i++)
            {
                int row = 24 + 36 * i;
                long at = checked((long)BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(row + 16)));
                int packed = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(row + 24)));
                int size = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(row + 28)));
                if (at < 24 + 36L * count || at + (packed != 0 ? packed : size) > data.Length)
                    throw new InvalidDataException("A file's data lies outside the archive.");
                int length = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(names));
                string path = Encoding.Latin1.GetString(data, names + 2, length).Replace('/', '\\');
                names += 2 + length;
                if (!files.TryAdd(path, (at, packed, size))) throw new InvalidDataException($"The archive holds {path} twice.");
                paths.Add(path);
            }
            Paths = paths;
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException("The archive ends before its header says it does.", e);
        }
    }

    public bool Holds(string path) => files.ContainsKey(path);

    /// <summary>A file's bytes, unpacked. Throws when the archive has no such path or the data is not what the
    /// file's entry says.</summary>
    public byte[] Read(string path)
    {
        if (!files.TryGetValue(path, out var file)) throw new InvalidDataException($"The archive holds no {path}.");
        if (file.Packed == 0) return data.AsSpan((int)file.At, file.Size).ToArray();
        var unpacked = new MemoryStream();
        using (var zlib = new ZLibStream(new MemoryStream(data, (int)file.At, file.Packed), CompressionMode.Decompress))
            zlib.CopyTo(unpacked);
        return unpacked.Length == file.Size ? unpacked.ToArray()
            : throw new InvalidDataException($"{path} unpacks to {unpacked.Length} bytes, not the {file.Size} its entry says.");
    }
}
