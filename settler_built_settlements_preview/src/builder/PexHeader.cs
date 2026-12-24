// A compiled script (.pex) starts with a header that names the source file with its full folder, the user who
// compiled it and the computer it was compiled on. None of that may leave the build machine, so the build
// rewrites the header: the source file's name without its folder, and both names empty. Nothing else in the
// file moves by position, so the rest is copied as it is.
//
// The layout, as the compiler writes it for Fallout 4 (little-endian): a 4-byte mark, two version bytes, a
// 2-byte game number, an 8-byte compile time, then three texts, each a 2-byte length and that many bytes:
// source file, user, computer. No game or library is needed here, so the test program compiles this file too.
namespace SettlerBuiltSettlementsPreview;

public static class PexHeader
{
    public const uint Mark = 0xFA57C0DE;
    const int TextsStart = 16;

    // The header's three texts and where the rest of the file starts.
    public static (string Source, string User, string Computer, int RestStart) Read(byte[] pex)
    {
        if (pex.Length < TextsStart || BitConverter.ToUInt32(pex, 0) != Mark)
            throw new InvalidDataException("Not a Fallout 4 compiled script: the mark at its start is missing.");
        int at = TextsStart;
        var texts = new string[3];
        for (int i = 0; i < 3; i++)
        {
            if (at + 2 > pex.Length) throw new InvalidDataException("The compiled script's header is cut short.");
            int length = BitConverter.ToUInt16(pex, at);
            at += 2;
            if (at + length > pex.Length) throw new InvalidDataException("The compiled script's header is cut short.");
            texts[i] = System.Text.Encoding.Latin1.GetString(pex, at, length);
            at += length;
        }
        return (texts[0], texts[1], texts[2], at);
    }

    // The same file with the folder taken off the source file's name and the user and computer names emptied.
    public static byte[] Scrub(byte[] pex)
    {
        var (source, _, _, restStart) = Read(pex);
        string name = source[(source.LastIndexOfAny(['\\', '/']) + 1)..];
        using var stream = new MemoryStream();
        stream.Write(pex, 0, TextsStart);
        foreach (string text in new[] { name, "", "" })
        {
            byte[] bytes = System.Text.Encoding.Latin1.GetBytes(text);
            stream.Write(BitConverter.GetBytes((ushort)bytes.Length));
            stream.Write(bytes);
        }
        stream.Write(pex, restStart, pex.Length - restStart);
        return stream.ToArray();
    }
}
