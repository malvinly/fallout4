// Reads one file out of a general Fallout 4 archive (.ba2). Read-only.
//
// The layout (little-endian): "BTDX", a version, "GNRL", the number of files, the place of the list of names; then
// 36 bytes for each file, with its place at 16, its packed size at 24 (0: not packed) and its size at 28; then the
// files; then the names, each a 2-byte length and that many bytes.
using System.IO.Compression;
using System.Text;

namespace CodsworthStuckFix;

public static class Ba2
{
    public static byte[] Extract(string archive, string name)
    {
        using var file = File.OpenRead(archive);
        using var reader = new BinaryReader(file, Encoding.Latin1);
        string mark = new(reader.ReadChars(4));
        reader.ReadUInt32();
        string kind = new(reader.ReadChars(4));
        if (mark != "BTDX" || kind != "GNRL") throw new InvalidDataException($"{archive} is not a general archive.");
        uint count = reader.ReadUInt32();
        long names = reader.ReadInt64();
        file.Position = names;
        for (uint i = 0; i < count; i++)
        {
            string entry = new(reader.ReadChars(reader.ReadUInt16()));
            if (!entry.Replace('/', '\\').Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            file.Position = 24 + 36L * i + 16;
            long place = reader.ReadInt64();
            int packed = reader.ReadInt32(), size = reader.ReadInt32();
            file.Position = place;
            if (packed == 0) return reader.ReadBytes(size);
            using var unpacked = new ZLibStream(new MemoryStream(reader.ReadBytes(packed)), CompressionMode.Decompress);
            var data = new byte[size];
            unpacked.ReadExactly(data);
            return data;
        }
        throw new FileNotFoundException($"{archive} holds no {name}.");
    }
}
