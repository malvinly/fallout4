// The colour presets and the palette texture computed for each. Nothing here needs the game or a library, so the
// test program (..\..\test) compiles this file too.
//
// A palette is a 32 x 32 texture, uncompressed B8G8R8A8 with six mip levels and a DX10 header: the layout of the
// game's own palette for its detect-life shader, which was read for its layout only. Every pixel here is computed:
// fully transparent along the top row, the preset's full colour along the bottom row, and brighter from the left
// column to the right. How the game samples a palette (which way each axis runs) is inferred, not read.
namespace CollectorsGlow;

public readonly record struct Preset(string Name, byte R, byte G, byte B);

public static class Gradient
{
    public const int Size = 32;
    public const int Mips = 6;          // 32, 16, 8, 4, 2, 1
    public const int HeaderBytes = 148; // "DDS ", the 124-byte header, the 20-byte DX10 header

    // The order is what a save keeps: MCM stores a colour as its place in this list. Add new colours at the end.
    public static readonly Preset[] Presets =
    [
        new("Gold", 0xFF, 0xC8, 0x3C),
        new("Orange", 0xFF, 0x7A, 0x1E),
        new("Red", 0xFF, 0x3B, 0x30),
        new("Pink", 0xFF, 0x5F, 0xB4),
        new("Purple", 0xB3, 0x6B, 0xFF),
        new("Blue", 0x3D, 0x8B, 0xFF),
        new("Cyan", 0x3C, 0xE0, 0xFF),
        new("Green", 0x5C, 0xFF, 0x5C),
        new("White", 0xFF, 0xFF, 0xFF),
    ];

    // How opaque a row is: 0 at the top, 1 at the bottom, rising slowly at first.
    public static double Opacity(int y, int size) => size == 1 ? 1.0 : Math.Pow(y / (double)(size - 1), 1.5);

    // How bright a column is: 0.4 at the left, 1 at the right.
    public static double Brightness(int x, int size) => size == 1 ? 1.0 : 0.4 + 0.6 * x / (size - 1);

    // One pixel as the file stores it: blue, green, red, alpha.
    public static (byte B, byte G, byte R, byte A) Pixel(Preset preset, int x, int y, int size)
    {
        double brightness = Brightness(x, size);
        static byte Scale(byte channel, double by) => (byte)Math.Round(channel * by);
        return (Scale(preset.B, brightness), Scale(preset.G, brightness), Scale(preset.R, brightness),
            (byte)Math.Round(255 * Opacity(y, size)));
    }

    // The whole .dds file. Each mip level is computed at its own size, not shrunk from the one above, so the
    // top row stays transparent and the bottom row stays full at every size.
    public static byte[] Dds(Preset preset)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(0x20534444u);                  // "DDS "
        writer.Write(124u);                         // header size
        writer.Write(0x1u | 0x2u | 0x4u | 0x1000u | 0x20000u); // caps, height, width, pixel format, mip count
        writer.Write((uint)Size);                   // height
        writer.Write((uint)Size);                   // width
        writer.Write(0u);                           // pitch
        writer.Write(0u);                           // depth
        writer.Write((uint)Mips);
        for (int i = 0; i < 11; i++) writer.Write(0u);
        writer.Write(32u);                          // pixel format size
        writer.Write(0x4u);                         // the format is named by a four-character code
        writer.Write(0x30315844u);                  // "DX10"
        for (int i = 0; i < 5; i++) writer.Write(0u);
        writer.Write(0x8u | 0x1000u | 0x400000u);   // complex, texture, mip map
        for (int i = 0; i < 4; i++) writer.Write(0u);
        writer.Write(87u);                          // DXGI_FORMAT_B8G8R8A8_UNORM
        writer.Write(3u);                           // a 2D texture
        writer.Write(0u);
        writer.Write(1u);                           // one texture
        writer.Write(0u);
        for (int size = Size; size >= 1; size /= 2)
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var (b, g, r, a) = Pixel(preset, x, y, size);
                    writer.Write(b); writer.Write(g); writer.Write(r); writer.Write(a);
                }
        return stream.ToArray();
    }
}
