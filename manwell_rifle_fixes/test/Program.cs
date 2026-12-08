// Tests of what runs without the game. Prints "<n> checks, 0 failed" and ends with exit code 0, or names each
// failed check and ends with 1. The number of checks is pinned at the end: change it with the tests.
//
// The mesh files and archives here are made up: a header, a string table and a few small blocks laid out as the
// game's are. None of the game's or the Creation's files is in this repository.
using System.IO.Compression;
using System.Text;
using ManwellRifleFixes;

int checks = 0, failed = 0;
void Check(bool holds, string name)
{
    checks++;
    if (!holds) { failed++; Console.WriteLine("FAILED: " + name); }
}
bool Throws(Action action)
{
    try { action(); return false; } catch (InvalidDataException) { return true; }
}

// ---- A made-up mesh file ----
static byte[] U32(uint value) => BitConverter.GetBytes(value);
static byte[] Sized(string text) => [.. U32((uint)text.Length), .. Encoding.Latin1.GetBytes(text)];
static byte[] Floats(params float[] values) => [.. values.SelectMany(BitConverter.GetBytes)];

static byte[] Points(params string[] names)
{
    // no name (-1), the count, then per point: parent, name, rotation (4), position (3), scale (1)
    var block = new List<byte>([.. U32(0xFFFFFFFF), .. U32((uint)names.Length)]);
    foreach (string name in names)
        block.AddRange([.. Sized("WeaponBarrel"), .. Sized(name), .. Floats(1, 0, 0, 0, 0.5f, 1.5f, 2.5f, 1)]);
    return [.. block];
}
static byte[] Shape(uint name, float height, int links = 1) =>
    // name, the extra data links, controller, flags, position, then whatever follows
    [.. U32(name), .. U32((uint)links), .. Enumerable.Repeat(U32(7), links).SelectMany(b => b), .. U32(0xFFFFFFFF), .. U32(14), .. Floats(0.25f, -1.5f, height), 0xAA, 0xBB, 0xCC];

static byte[] File(byte[][] blocks, ushort[] types, uint bethesdaVersion = 130, uint version = 0x14020007, int groups = 0)
{
    string[] typeNames = ["NiNode", "BSConnectPoint::Parents", "BSTriShape"];
    string[] strings = ["Root", "StockShape:0", "OtherShape:0"];
    var file = new List<byte>(Encoding.Latin1.GetBytes("Gamebryo File Format, Version 20.2.0.7\n"));
    file.AddRange([.. U32(version), 1, .. U32(12), .. U32((uint)blocks.Length), .. U32(bethesdaVersion)]);
    file.AddRange([1, 0, 1, 0, 1, 0, 1, 0]);                      // author, two scripts, max file path: each one byte
    file.AddRange(BitConverter.GetBytes((ushort)typeNames.Length));
    foreach (string name in typeNames) file.AddRange(Sized(name));
    foreach (ushort type in types) file.AddRange(BitConverter.GetBytes(type));
    foreach (byte[] block in blocks) file.AddRange(U32((uint)block.Length));
    file.AddRange([.. U32((uint)strings.Length), .. U32((uint)strings.Max(s => s.Length))]);
    foreach (string text in strings) file.AddRange(Sized(text));
    file.AddRange(U32((uint)groups));
    for (int i = 0; i < groups; i++) file.AddRange(U32(99));
    foreach (byte[] block in blocks) file.AddRange(block);
    file.AddRange([.. U32(1), .. U32(0)]);                        // the footer: one root, block 0
    return [.. file];
}
byte[] root = [.. U32(0), 1, 2, 3, 4, 5];
byte[] Barrel(params string[] points) => File([root, Points(points), Shape(1, -5.366f), Shape(2, 9f)], [0, 1, 2, 2]);
byte[] plain = Barrel("P-Scope001", "P-Muzzle");

// ---- Reading and writing ----
var nif = new Nif(plain);
Check(nif.Blocks.Count == 4, "four blocks read");
Check(nif.TypeOf(0) == "NiNode" && nif.TypeOf(1) == "BSConnectPoint::Parents" && nif.TypeOf(3) == "BSTriShape", "each block's type");
Check(nif.NameOf(0) == "Root" && nif.NameOf(2) == "StockShape:0", "a block's name from the string table");
Check(nif.NameOf(1) == "", "a block whose name index is -1 has no name");
Check(nif.Write().SequenceEqual(plain), "a file read and written unchanged is the same bytes");
Check(nif.Find("BSTriShape", "OtherShape:0") == 3, "a block found by type and name");
Check(Throws(() => nif.Find("BSTriShape")), "two blocks of a type and no name given: refused");
Check(Throws(() => nif.Find("BSTriShape", "Missing:0")), "no block of that name: refused");
Check(Throws(() => new Nif(plain[..(plain.Length - 20)])), "a file cut short: refused");
Check(Throws(() => new Nif(plain[..60])), "a file cut inside its header: refused");
Check(Throws(() => new Nif(Encoding.Latin1.GetBytes("no line end"))), "a file without a header line: refused");
Check(Throws(() => new Nif(File([root], [0], bethesdaVersion: 100))), "another Bethesda version than 130: refused");
Check(Throws(() => new Nif(File([root], [0], version: 0x14020008))), "another file version than 20.2.0.7: refused");
Check(Throws(() => new Nif(plain[..(plain.Length - 1)])), "a file cut inside its footer: refused");
Check(Throws(() => new Nif([.. plain, 0])), "a file with a byte after its footer: refused");
Check(new Nif(File([[.. U32(2), 9], [.. U32(3), 9]], [0, 0])).NameOf(0) == "OtherShape:0" && new Nif(File([[.. U32(2), 9], [.. U32(3), 9]], [0, 0])).NameOf(1) == "",
    "the last name index that fits is read, the first that does not gives no name");
Check(new Nif(File([root, Shape(1, 4f)], [0, 0x8002])).ShapeHeight("StockShape:0") == 4f, "a block type index with its top bit set is the same type");
Check(Throws(() => new Nif(File([root], [3])).TypeOf(0)), "a block type the file does not list: refused");
var grouped = File([root, Shape(1, 4f)], [0, 2], groups: 2);
Check(new Nif(grouped).ShapeHeight("StockShape:0") == 4f && new Nif(grouped).Write().SequenceEqual(grouped), "a file with groups: its blocks are found after them");

// ---- Renaming a connect point ----
Check(nif.ConnectPoints().SequenceEqual(["P-Scope001", "P-Muzzle"]), "the connect points in order");
nif.RenameConnectPoint("P-Scope001", "P-Scope");
byte[] renamed = nif.Write();
Check(nif.ConnectPoints().SequenceEqual(["P-Scope", "P-Muzzle"]), "the point is renamed and the other kept");
Check(renamed.Length == plain.Length - 3, "the file is three bytes shorter");
Check(renamed.SequenceEqual(Barrel("P-Scope", "P-Muzzle")), "the renamed file is the file that had the name from the start");
var again = new Nif(renamed);
Check(again.Blocks[1].Length == nif.Blocks[1].Length && again.Blocks[2].SequenceEqual(new Nif(plain).Blocks[2]),
    "written and read again: the block sizes were written, the block after it is unchanged");
Check(Throws(() => new Nif(plain).RenameConnectPoint("P-Grip", "P-Scope")), "no point of the old name: refused");
Check(Throws(() => new Nif(Barrel("P-Scope001", "P-Scope")).RenameConnectPoint("P-Scope001", "P-Scope")), "a point of the new name is already there: refused");
Check(Throws(() => new Nif(Barrel("P-Scope001", "P-Scope001")).RenameConnectPoint("P-Scope001", "P-Scope")), "two points of the old name: refused");
var unchanged = new Nif(plain);
Throws(() => unchanged.RenameConnectPoint("P-Grip", "P-Scope"));
Check(unchanged.Write().SequenceEqual(plain), "a refused rename changes nothing");
var second = new Nif(Barrel("P-Muzzle", "P-Scope001"));
second.RenameConnectPoint("P-Scope001", "P-Scope");
Check(second.Write().SequenceEqual(Barrel("P-Muzzle", "P-Scope")), "the point to rename is the second: it is renamed and the first kept");
byte[] cut = Points("P-Scope001");
Check(Throws(() => new Nif(File([root, cut[..(cut.Length - 4)]], [0, 1])).ConnectPoints()), "a connect point block cut short: refused");
Check(Throws(() => new Nif(File([root, [.. cut, 0]], [0, 1])).ConnectPoints()), "a connect point block with a byte left over: refused");

// ---- A shape's height ----
var shaped = new Nif(plain);
Check(shaped.ShapeHeight("StockShape:0") == -5.366f && shaped.ShapeHeight("OtherShape:0") == 9f, "each shape's height");
shaped.SetShapeHeight("StockShape:0", -5.638f);
byte[] moved = shaped.Write();
Check(shaped.ShapeHeight("StockShape:0") == -5.638f, "the height is set");
Check(moved.Length == plain.Length && Enumerable.Range(0, plain.Length).Count(i => moved[i] != plain[i]) is > 0 and <= 4,
    "at most four bytes of the file differ, and its length is the same");
Check(moved.SequenceEqual(File([root, Points("P-Scope001", "P-Muzzle"), Shape(1, -5.638f), Shape(2, 9f)], [0, 1, 2, 2])),
    "the file is the file that had the height from the start: the other shape and both other positions are untouched");
Check(Throws(() => shaped.SetShapeHeight("Missing:0", 1f)), "no shape of that name: refused");
Check(Throws(() => new Nif(File([root, Shape(1, 1f)[..31]], [0, 2])).ShapeHeight("StockShape:0")), "a shape block one byte short of its position: refused");
foreach (int links in new[] { 0, 2 })
{
    var linked = new Nif(File([root, Shape(1, 6f, links)], [0, 2]));
    linked.SetShapeHeight("StockShape:0", 7f);
    Check(linked.Write().SequenceEqual(File([root, Shape(1, 7f, links)], [0, 2])), $"a shape with {links} extra data links: its height is found and set");
}
Check(new Nif(File([root, Shape(1, 2f)[..32]], [0, 2])).ShapeHeight("StockShape:0") == 2f, "a shape block that ends with its position: read");

// ---- Reading an archive ----
static byte[] Archive(uint version, string kind, params (string Path, byte[] Bytes, bool Pack)[] files)
{
    static byte[] Zlib(byte[] bytes)
    {
        var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.Optimal)) zlib.Write(bytes);
        return packed.ToArray();
    }
    var stored = files.Select(f => f.Pack ? Zlib(f.Bytes) : f.Bytes).ToList();
    long at = 24 + 36 * files.Length;
    var archive = new List<byte>([.. Encoding.Latin1.GetBytes("BTDX"), .. U32(version), .. Encoding.Latin1.GetBytes(kind), .. U32((uint)files.Length),
        .. BitConverter.GetBytes((ulong)(at + stored.Sum(s => s.Length)))]);
    for (int i = 0; i < files.Length; i++)
    {
        archive.AddRange([.. U32(1), .. U32(2), .. U32(3), .. U32(0), .. BitConverter.GetBytes((ulong)at),
            .. U32(files[i].Pack ? (uint)stored[i].Length : 0), .. U32((uint)files[i].Bytes.Length), .. U32(0xBAADF00D)]);
        at += stored[i].Length;
    }
    foreach (byte[] bytes in stored) archive.AddRange(bytes);
    foreach (var file in files) archive.AddRange([.. BitConverter.GetBytes((ushort)file.Path.Length), .. Encoding.Latin1.GetBytes(file.Path)]);
    return [.. archive];
}
byte[] long1 = [.. Enumerable.Range(0, 5000).Select(i => (byte)(i % 7))], short1 = [1, 2, 3];
byte[] made = Archive(8, "GNRL", ("Meshes/A/One.nif", long1, true), ("Meshes/A/B/Two.nif", short1, false));
var ba2 = new Ba2(made);
Check(ba2.Paths.SequenceEqual([@"Meshes\A\One.nif", @"Meshes\A\B\Two.nif"]), "the paths, in order, with backslashes");
Check(ba2.Read(@"Meshes\A\One.nif").SequenceEqual(long1), "a packed file is unpacked");
Check(ba2.Read(@"meshes\a\b\two.NIF").SequenceEqual(short1), "a file that is not packed, found whatever the case of its path");
Check(ba2.Holds(@"Meshes\A\One.nif") && !ba2.Holds(@"Meshes\A\Three.nif"), "what it holds and what it does not");
Check(Throws(() => ba2.Read(@"Meshes\A\Three.nif")), "a path the archive does not hold: refused");
Check(new Ba2(Archive(1, "GNRL", ("a.nif", short1, false))).Paths.Count == 1 && new Ba2(Archive(7, "GNRL", ("a.nif", short1, false))).Paths.Count == 1, "versions 1 and 7 are read");
Check(Throws(() => new Ba2(Archive(2, "GNRL", ("a.nif", short1, false)))) && Throws(() => new Ba2(Archive(9, "GNRL", ("a.nif", short1, false)))), "versions 2 and 9: refused");
Check(Throws(() => new Ba2(Archive(8, "DX10", ("a.dds", short1, false)))), "a texture archive: refused");
Check(Throws(() => new Ba2(made[..(made.Length - 1)])), "an archive cut inside its names: refused");
Check(Throws(() => new Ba2(made[..40])), "an archive cut inside its file list: refused");
Check(Throws(() => new Ba2(Archive(8, "GNRL", ("a.nif", short1, false), ("A.NIF", short1, false)))), "one path twice: refused");
byte[] lying = Archive(8, "GNRL", ("a.nif", long1, true));
BitConverter.GetBytes((uint)(long1.Length + 1)).CopyTo(lying, 24 + 28);
Check(Throws(() => new Ba2(lying).Read("a.nif")), "a file that unpacks to another size than its entry says: refused");

// ---- What a barrel takes over from the stock ----
Check(Stock.Handling.Length == 8, "eight handling values");
Check(Stock.Handling.Select(h => h.Property).Distinct().Count() == 8, "no property twice");
Check(!Stock.Handling.Any(h => h.Property is "Weight" or "Value" or "Rank" or "Keywords"), "not the stock's weight, price, rank or keywords");
Check(Stock.Handling.Single(h => h.Property == "AimModelConeIronSightsMultiplier").Value == -0.4f, "the aim share is pinned at -0.4");
Check(Stock.Handling.Single(h => h.Property == "AttackActionPointCost").Value == 0.2f, "the action point share is pinned at 0.2");

// ---- What each barrel holds before the fix ----
Check(Stock.Barrels.Length == 7 && Stock.Barrels.Select(b => b.Id).Distinct().Count() == 7 && Stock.Barrels.Select(b => b.EditorId).Distinct().Count() == 7, "seven barrels, no record twice");
Check(Stock.Barrels.All(b => Stock.Before(b, "AimModelBaseStability") is null && Stock.Before(b, "SecondaryDamage") is null && Stock.Before(b, "AimModelRecoilShotsForRunaway") is null),
    "no barrel holds stability, bash or recoil build-up before the fix");
var shortBarrel = Stock.Barrels.Single(b => b.EditorId.EndsWith("_Barrel_Short"));
Check(Stock.Before(shortBarrel, "AimModelConeIronSightsMultiplier") == -0.1f && Stock.Before(shortBarrel, "AttackActionPointCost") == -0.1f
    && Stock.Before(shortBarrel, "AimModelRecoilMaxDegPerShot") == Stock.Before(shortBarrel, "AimModelRecoilMinDegPerShot") && Stock.Before(shortBarrel, "SightedTransitionSeconds") is null,
    "the Short Barrel as read: aim and cost -0.1, one recoil value for both ends, no sighting time");
Check(Stock.Before(Stock.Barrels.Single(b => b.EditorId.EndsWith("_Barrel_Long")), "SightedTransitionSeconds") == 0.03f, "the Long Barrel's sighting time as read");
bool refused = false;
try { Stock.Before(shortBarrel, "Weight"); } catch (ArgumentException) { refused = true; }
Check(refused, "a property that is not one of the eight, the weight among them: refused");

// ---- What keeps the built zip off GitHub ----
string project = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "builder", "builder.csproj"));
Check(System.Text.RegularExpressions.Regex.Matches(project, "<GitHubZip>false</GitHubZip>").Count == 1 && System.Text.RegularExpressions.Regex.Matches(project, "GitHubZip").Count == 2,
    "the project says <GitHubZip>false</GitHubZip> once, spelled as the release script reads it, and names it nowhere else");
Check(Stock.Combined(null, 0.2f) == 0.2f, "a barrel without the property gets the stock's value");
Check(Stock.Combined(-0.1f, -0.4f) == -0.1f + -0.4f, "a barrel with the property gets the sum");
Check(Stock.Combined(0f, 0.2f) == 0.2f, "a barrel that holds the property at 0 gets the stock's value");

const int Expected = 66;
if (checks != Expected) { failed++; Console.WriteLine($"FAILED: {checks} checks ran, {Expected} are pinned"); }
Console.WriteLine($"{checks} checks, {failed} failed");
return failed == 0 ? 0 : 1;
