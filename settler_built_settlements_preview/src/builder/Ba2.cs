// Reads files out of a general archive (.ba2). Mutagen 0.54.4 has a reader of its own, but it gives back the files of the
// game's newer archives (version 8, as in 1.11.240) still compressed.
//
// The layout (little-endian): "BTDX", a version, "GNRL", the number of files, and where the names start; then for each file
// 36 bytes, of which bytes 16 to 23 say where it lies, 24 to 27 its packed size (0: not compressed) and 28 to 31 its size;
// at the end the names, each a 2-byte length and that many bytes. The game's versions are 1, 7 and 8.
using System.IO.Compression;
using System.Text;

namespace SettlerBuiltSettlementsPreview;

public static class Ba2
{
    // {path in lower case with backslashes: its bytes} of the files that are wanted
    public static Dictionary<string, byte[]> Read(Stream archive, Func<string, bool> wanted)
    {
        using var r = new BinaryReader(archive, Encoding.Latin1, leaveOpen: true);
        if (Encoding.Latin1.GetString(r.ReadBytes(4)) != "BTDX" || r.ReadUInt32() is not (1 or 7 or 8) || Encoding.Latin1.GetString(r.ReadBytes(4)) != "GNRL")
            throw new InvalidDataException("Not a general archive of a version known here.");
        int count = r.ReadInt32();
        long names = r.ReadInt64();
        var places = new (long At, int Packed, int Size)[count];
        for (int i = 0; i < count; i++)
        {
            r.ReadBytes(16);
            places[i] = (r.ReadInt64(), r.ReadInt32(), r.ReadInt32());
            r.ReadBytes(4);
        }
        archive.Position = names;
        var files = new Dictionary<string, (long At, int Packed, int Size)>();
        for (int i = 0; i < count; i++)
        {
            string name = Encoding.Latin1.GetString(r.ReadBytes(r.ReadUInt16())).ToLowerInvariant().Replace('/', '\\');
            if (wanted(name)) files[name] = places[i];
        }
        return files.ToDictionary(f => f.Key, f =>
        {
            archive.Position = f.Value.At;
            byte[] bytes = r.ReadBytes(f.Value.Packed == 0 ? f.Value.Size : f.Value.Packed);
            if (f.Value.Packed == 0) return bytes;
            var whole = new byte[f.Value.Size];
            using var unpack = new ZLibStream(new MemoryStream(bytes), CompressionMode.Decompress);
            unpack.ReadExactly(whole);
            return whole;
        });
    }
}
