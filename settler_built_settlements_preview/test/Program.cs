// Tests of what runs without the game. Prints "<n> checks, 0 failed" and ends with exit code 0, or names each
// failed check and ends with 1. The number of checks is pinned at the end: change it with the tests.
using SettlerBuiltSettlementsPreview;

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

// ---- The compiled-script header ----
byte[] Pex(string source, string user, string computer, byte[] rest)
{
    var stream = new MemoryStream();
    stream.Write(BitConverter.GetBytes(PexHeader.Mark));
    stream.Write([3, 9, 2, 0]);
    stream.Write(BitConverter.GetBytes(0x1122334455667788L));
    foreach (string text in new[] { source, user, computer })
    {
        stream.Write(BitConverter.GetBytes((ushort)text.Length));
        stream.Write(System.Text.Encoding.Latin1.GetBytes(text));
    }
    stream.Write(rest);
    return stream.ToArray();
}
byte[] rest = [0xA2, 0x00, 0x1B, 0x00, 0x41, 0x42, 0x43];
byte[] pex = Pex(@"D:\work\mod\scripts\Some\Script.psc", "someone", "SOME-PC", rest);
var read = PexHeader.Read(pex);
Check(read.Source == @"D:\work\mod\scripts\Some\Script.psc" && read.User == "someone" && read.Computer == "SOME-PC", "the three texts are read");
Check(pex.AsSpan(read.RestStart).SequenceEqual(rest), "the rest starts after the third text");
byte[] scrubbed = PexHeader.Scrub(pex);
var after = PexHeader.Read(scrubbed);
Check(after.Source == "Script.psc", "the source file keeps its name and loses its folder");
Check(after.User == "" && after.Computer == "", "the user and computer names are emptied");
Check(scrubbed.AsSpan(0, 16).SequenceEqual(pex.AsSpan(0, 16)), "the mark, the versions and the compile time stay");
Check(scrubbed.AsSpan(after.RestStart).SequenceEqual(rest), "the rest of the file is the same bytes");
string asText = System.Text.Encoding.Latin1.GetString(scrubbed);
Check(!asText.Contains("someone") && !asText.Contains("SOME-PC") && !asText.Contains("work"), "none of the three names is left anywhere");
Check(PexHeader.Read(PexHeader.Scrub(Pex("a/b/Script.psc", "u", "c", rest))).Source == "Script.psc", "a folder written with forward slashes is taken off too");
Check(PexHeader.Scrub(scrubbed).SequenceEqual(scrubbed), "scrubbing twice changes nothing more");
Check(Throws(() => PexHeader.Scrub([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 0, 0, 0, 0, 0, 0])), "a file without the mark is refused");
Check(Throws(() => PexHeader.Scrub(pex[..40])), "a header cut short is refused");
byte[] smallest = Pex("", "", "", []);
Check(!Throws(() => PexHeader.Scrub(smallest)), "a header with three empty texts and nothing after it is accepted");
Check(Throws(() => PexHeader.Scrub(smallest[..^1])), "the same header one byte shorter, cut inside a length, is refused");
Check(Throws(() => PexHeader.Scrub(smallest[..15])), "a file shorter than the fixed part of the header is refused");

// ---- The shapes ----
var table = Shapes.Table();
Check(table.Count == 424 && table.Values.All(r => Shapes.Has(r.Shape)) && table.Keys.All(k => k == k.ToLowerInvariant()), "all 424 rows of the table name a shape there is, for a model in lower case");
var kinds = table.Values.DistinctBy(r => (r.Shape, string.Join(' ', r.Numbers))).Select(r => r with { Turns = 0 }).ToList();
// Sizes at which no part of fixed thickness is larger than the shape: the huts' floors are at up to 264 units
Point Size(Row r) => r.Shape == "vine" ? new(210, 235, 29) : new(220, 180, 500);
double Volume(Solid s, IEnumerable<(int A, int B, int C)> part) => part.Sum(t =>
{
    var (a, b, c) = (s.Points[t.A], s.Points[t.B], s.Points[t.C]);
    return (a.X * (b.Y * c.Z - b.Z * c.Y) - a.Y * (b.X * c.Z - b.Z * c.X) + a.Z * (b.X * c.Y - b.Y * c.X)) / 6;
});
bool Inside(Solid s, Point low, Point high) => s.Points.All(p => p.X > low.X - .01 && p.Y > low.Y - .01 && p.Z > low.Z - .01 && p.X < high.X + .01 && p.Y < high.Y + .01 && p.Z < high.Z + .01);
var outside = kinds.Where(r => !Inside(Shapes.Make(r, default, Size(r)), default, Size(r))).ToList();
Check(outside.Count == 0, "no shape reaches out of the box it is made for" + string.Concat(outside.Select(r => " " + r.Shape)));
string[] leafy = ["crop", "potplant", "vine"];
// Each box or cylinder of a shape has points of its own, one after the other: a part ends where no triangle reaches across
bool Outwards(Row r, Point size)
{
    var s = Shapes.Make(r, default, size);
    var parts = new List<(int Last, List<(int, int, int)> Triangles)>();
    foreach (var t in s.Triangles.OrderBy(t => Math.Min(t.A, Math.Min(t.B, t.C))))
    {
        if (parts.Count == 0 || Math.Min(t.A, Math.Min(t.B, t.C)) > parts[^1].Last) parts.Add((-1, []));
        parts[^1].Triangles.Add(t);
        parts[^1] = (Math.Max(parts[^1].Last, Math.Max(t.A, Math.Max(t.B, t.C))), parts[^1].Triangles);
    }
    return parts.All(p => Volume(s, p.Triangles) > 0);
}
var insideOut = kinds.Where(r => !leafy.Contains(r.Shape) && !(Outwards(r, Size(r)) && Outwards(r, new(Size(r).Y, Size(r).X, Size(r).Z)))).ToList();
Check(insideOut.Count == 0, "no part of a closed shape is inside out, along x and along y" + string.Concat(insideOut.Select(r => " " + r.Shape)));
Point low = new(-100, 50, 10), high = new(80, 110, 73);
(double X, double Y) Top(int turns)
{
    var points = Shapes.Make(new("couch", turns, []), low, high).Points.Where(p => p.Z > high.Z - .01).ToList();
    return (points.Average(p => p.X), points.Average(p => p.Y));
}
Check(Math.Abs(Top(0).X + 10) < .01 && Top(0).Y > 100 && Top(1).X < -80 && Math.Abs(Top(1).Y - 80) < .01 && Top(2).Y < 60 && Top(3).X > 60,
    "a couch has its back at the far y, and each quarter turn takes it one side further to the left");
Check(Enumerable.Range(0, 4).All(t => Inside(Shapes.Make(new("couch", t, []), low, high), low, high)), "a turned shape stays in its box");
const string Warehouse = @"dlc05\architecture\workshop\warehouseworkshop\dlc05wrhsprefabfull01.nif";
var hall = Shapes.Make(table[Warehouse], default, new(100, 100, 100)).Points;
Check(hall.Where(p => p.X < 40).Max(p => p.Z) is > 40 and < 45 && hall.Where(p => p.X > 95).Max(p => p.Z) is > 60 and < 67 && hall.Where(p => p.Z > 67).All(p => p.X is > 50 and < 95 && p.Y is > 30 and < 70),
    "of the warehouse only its small tower stands above the two roofs, and one roof is lower than the other");
HashSet<(int, int, int)> Filled(Solid s) => Likeness.Cells(s.Triangles.Select(t => (s.Points[t.A], s.Points[t.B], s.Points[t.C])));
Point large = new(560, 548, 620);
var (right, plain) = (Filled(Shapes.Make(table[Warehouse], default, large)), Filled(Shapes.Make(new("house", 0, []), default, large)));
Check(Likeness.Unlike(right, plain) && Likeness.Unlike(plain, right) && !Likeness.Unlike(right, right), "a plain house in place of the warehouse is found");
Solid Room(int back, double from = 0) => Shapes.Make(new("hut", 0, [0, 210, 0, 0, 2, back, 0, from]), default, new(442, 450, 229));
Check(Likeness.Unlike(Filled(Room(2)), Filled(Room(0))) && Likeness.Unlike(Filled(Room(0)), Filled(Room(2))) && !Likeness.Unlike(Filled(Room(2)), Filled(Room(2, .05))),
    "a wall that is missing or one too many is found, an edge that is off by a step is not");
var flat = Place.Box(Shapes.Make(new("slab", 0, []), new(0, 0, 5), new(90, 80, 5)).Points);
Check(flat.Low.Z == 5 && flat.High.Z == 6, "nothing is thinner than 1 unit");
var read3 = Shapes.ReadTable(new StringReader("# a note\n\na\\b.nif\topening\t3\t0.5\t1\n"));
Check(read3.Count == 1 && read3["a\\b.nif"] is { Shape: "opening", Turns: 3 } row && row.Numbers.SequenceEqual([0.5, 1]), "a row is read, a note and an empty line are not");

// ---- Places ----
bool Near(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Z - b.Z) < 1e-9;
const double Quarter = Math.PI / 2;
Check(Near(Place.Turned(Place.FromAngles(0, 0, Quarter), new(1, 0, 0)), new(0, -1, 0)) && Near(Place.Turned(Place.FromAngles(Quarter, 0, 0), new(0, 1, 0)), new(0, 0, -1))
    && Near(Place.Turned(Place.FromAngles(0, Quarter, 0), new(0, 0, 1)), new(-1, 0, 0)), "a turn about each axis is clockwise seen from its far end, as the game's is");
double[] about(double x, double y, double z) => Place.FromAngles(x, y, z);
Point some = new(3, -5, 7);
Check(Near(Place.Turned(about(.3, .5, .7), some), Place.Turned(about(.3, 0, 0), Place.Turned(about(0, .5, 0), Place.Turned(about(0, 0, .7), some))))
    && !Near(Place.Turned(about(.3, .5, .7), some), Place.Turned(about(0, 0, .7), Place.Turned(about(0, .5, 0), Place.Turned(about(.3, 0, 0), some)))),
    "an object turns about Z first, then Y, then X");
Place place = new(about(.3, .5, .7), new(10, 20, 30)), inner = new(about(0, 1, 0), new(1, 2, 3));
Check(Near(place.Back(place.Put(some)), some), "a place's way back undoes it");
Check(Near(place.Join(inner).Put(some), place.Put(inner.Put(some))), "a place inside a place is the one after the other");

// ---- The model of a plan ----
var solid = Shapes.Make(new("slab", 0, []), default, new(10, 20, 30));
var shape = Ghost.Make(solid);
Point middle = new(1000, 2000, 300);
Piece[] pieces = [new("First", "a", new(about(0, 0, .5), new(1100, 2000, 300))), new("Second", "a", new(about(0, 0, 0), new(1000, 1950, 310)))];
byte[] file = Ghost.File("Plan", pieces, middle, _ => shape);
var nif = new Nif(file);
var meshes = nif.Meshes(effects: true).OrderBy(m => m.Shader).ToList();
Check(meshes.Select(m => m.Name).SequenceEqual(["First", "Second"]) && meshes.All(m => m.Triangles.Count == 12), "each piece is a shape of its own, under its object's name");
Check(meshes.SelectMany(m => new[] { m.Shader, m.Blend }).Distinct().Count() == 4 && meshes.All(m => nif.Blocks[m.Shader].Type == "BSEffectShaderProperty" && nif.Blocks[m.Blend].Type == "NiAlphaProperty"),
    "no two shapes share a look, even with the same model");
Check(nif.Blocks.Select(b => b.Type).Distinct().Order().SequenceEqual(["BSEffectShaderProperty", "BSTriShape", "NiAlphaProperty", "NiNode"]), "the model holds shapes and their look and nothing that collides");
Check(nif.End + 8 == file.Length, "the blocks' lengths add up to the file's");
string Print(string type) => string.Join(' ', nif.Blocks.Where(b => b.Type == type).Select(b => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file.AsSpan(b.At, b.Size)))[..12]).Distinct());
Check(Print("BSEffectShaderProperty") == "90D4A94C44AF" && Print("NiAlphaProperty") == "6CD50BEF5C17", $"the look and the blending of a shape are, byte for byte, what they were ({Print("BSEffectShaderProperty")}, {Print("NiAlphaProperty")})");
var ball = Enumerable.Range(0, 4).Select(i => BitConverter.ToSingle(file, nif.Blocks[1].At + 72 + 4 * i)).ToArray();
Check(ball[0] == 5 && ball[1] == 10 && ball[2] == 15 && Math.Abs(ball[3] - Math.Sqrt(25 + 100 + 225)) < .01, "a shape's ball reaches around all its points");
Check(meshes.Zip(pieces).All(m => solid.Points.All(p => m.First.Points.Any(q => Math.Abs(m.Second.Place.Put(p).X - middle.X - q.X) + Math.Abs(m.Second.Place.Put(p).Y - middle.Y - q.Y) + Math.Abs(m.Second.Place.Put(p).Z - middle.Z - q.Z) < .01))),
    "each piece stands at its own place, seen from the plan's middle");
Check(nif.Meshes().Count == 0, "an effect shape does not count as a part of a game model");
Check(Throws(() => Ghost.Make([], [], [])) && Throws(() => Ghost.Make([.. new Point[65536]], [.. new Point[65536]], [(0, 1, 2)])) && !Throws(() => Ghost.Make([.. new Point[65535]], [.. new Point[65535]], [(0, 1, 2)])),
    "a shape with no triangle or more points than a shape can hold is refused");
byte[] older = [.. file];
older[Array.IndexOf(older, (byte)'\n') + 1 + 13] = 100;
Check(Throws(() => new Nif(older)), "a model of another game is refused");

// ---- The game's models: a small one made here ----
// The root is moved and turned, which must not count. Under it: a node (scaled by 2, turned a quarter about Z, moved)
// with a shape in full precision; a hidden node with a shape; an editor marker; a switch of which the first shape counts;
// a shape on a bone; one whose points are only where smoke comes from; and an effect.
byte[] GameModel(bool elsewhere = false)
{
    string[] types = ["NiNode", "BSTriShape", "NiSwitchNode", "BSLightingShaderProperty", "BSEffectShaderProperty", "BSSkin::Instance", "BSSkin::BoneData"];
    string[] names = ["Root", "Node", "Full", "Hidden", "EditorMarker01", "First", "Second", "Skinned", "Smoke", "Glow"];
    float[] none = [1, 0, 0, 0, 1, 0, 0, 0, 1], quarter = [0, -1, 0, 1, 0, 0, 0, 0, 1];
    byte[] Bytes(Action<BinaryWriter> write) { var m = new MemoryStream(); write(new BinaryWriter(m)); return m.ToArray(); }
    void Head(BinaryWriter w, string name, uint flags, float[] move, float[] turn, float scale)
    {
        w.Write(Array.IndexOf(names, name)); w.Write(0); w.Write(-1); w.Write(flags);
        foreach (float x in move.Concat(turn).Append(scale)) w.Write(x);
        w.Write(-1);
    }
    byte[] Node(string name, uint flags, float[] move, float[] turn, float scale, params int[] children) =>
        Bytes(w => { Head(w, name, flags, move, turn, scale); w.Write(children.Length); foreach (int c in children) w.Write(c); });
    // One triangle: 0 0 0, 1 0 0, 0 2 0; in full precision its points also say which way they face: along x
    byte[] Shape(string name, int shader, bool full = false, int skin = -1, bool empty = false) => Bytes(w =>
    {
        Head(w, name, 14, [0, 0, 0], none, 1);
        for (int i = 0; i < 4; i++) w.Write(0f);
        w.Write(skin); w.Write(shader); w.Write(-1);
        int place = full ? 16 : 8, step = place + (full ? 4 : 0) + (skin >= 0 ? 12 : 0);
        w.Write((ulong)(uint)(step / 4) | (skin >= 0 ? (ulong)(uint)(place / 4) << 28 : 0) | (full ? (ulong)(uint)(place / 4) << 16 : 0) | (1UL | (full ? 0x408UL : 0) | (skin >= 0 ? 0x40UL : 0)) << 44);
        w.Write(empty ? 0 : 1); w.Write((ushort)(empty ? 0 : 3)); w.Write(empty ? 0 : 3 * step + 6);
        if (empty) return;
        foreach (var (x, y) in new[] { (0, 0), (1, 0), (0, 2) })
        {
            if (full) { w.Write((float)x); w.Write((float)y); w.Write(0f); w.Write(0f); w.Write([255, 128, 128, 0]); }
            else { w.Write((Half)x); w.Write((Half)y); w.Write((Half)0); w.Write((Half)0); }
            if (skin >= 0) { w.Write((Half).25f); w.Write((Half).75f); w.Write((Half)0); w.Write((Half)0); w.Write([0, 1, 0, 0]); }
        }
        w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)2);
    });
    var blocks = new (int Type, byte[] Bytes)[]
    {
        (0, Node("Root", 14, [500, 0, 0], quarter, 3, 1, 3, 5, 6, 9, 10, 14)),
        (0, Node("Node", 14, [10, 0, 0], quarter, 2, 2)), (1, Shape("Full", 12, full: true)),
        (0, Node("Hidden", 15, [0, 0, 0], none, 1, 4)), (1, Shape("First", 12)),
        (1, Shape("EditorMarker01", 12)),
        (2, [.. Node("Node", 14, [0, 0, 7], none, 1, 7, 8), 0, 0, 0, 0, 0, 0]), (1, Shape("First", 12)), (1, Shape("Second", 12)),
        (1, Shape("Skinned", 12, skin: 11)), (1, Shape("Smoke", 12, empty: true, skin: elsewhere ? 11 : -1)),
        (5, Bytes(w => { w.Write(0); w.Write(13); w.Write(2); w.Write(0); w.Write(1); w.Write(0); })),
        (3, new byte[8]),
        (6, Bytes(w =>
        {
            w.Write(2);
            for (int bone = 0; bone < 2; bone++)
            {
                for (int i = 0; i < 4; i++) w.Write(0f);
                foreach (float x in none.Concat([0f, 0f, bone == 1 ? 5f : 100f, 1f])) w.Write(x);
            }
        })),
        (1, Shape("Glow", 15)), (4, new byte[8]),
    };
    return Bytes(w =>
    {
        w.Write("Gamebryo File Format, Version 20.2.0.7\n"u8);
        w.Write(0x14020007); w.Write((byte)1); w.Write(12); w.Write(blocks.Length); w.Write(130);
        for (int i = 0; i < 4; i++) { w.Write((byte)1); w.Write((byte)0); }
        w.Write((ushort)types.Length);
        foreach (string t in types) { w.Write(t.Length); w.Write(System.Text.Encoding.Latin1.GetBytes(t)); }
        foreach (var b in blocks) w.Write((ushort)b.Type);
        foreach (var b in blocks) w.Write(b.Bytes.Length);
        w.Write(names.Length); w.Write(names.Max(n => n.Length));
        foreach (string n in names) { w.Write(n.Length); w.Write(System.Text.Encoding.Latin1.GetBytes(n)); }
        w.Write(0);
        foreach (var b in blocks) w.Write(b.Bytes);
        w.Write(1); w.Write(0);
    });
}
var game = new Nif(GameModel()).Meshes().ToLookup(m => m.Name);
bool Stands(string name, params Point[] at) => game[name].Count() == 1 && game[name].Single().Points.Zip(at).All(p => Near(p.First, p.Second));
Check(game.Select(m => m.Key).Order().SequenceEqual(["First", "Full", "Skinned"]) && game["First"].Count() == 1, "of a game model only what is drawn counts: nothing hidden, no editor marker, one shape of a switch, no effect");
Check(Stands("Full", new(10, 0, 0), new(10, 2, 0), new(6, 0, 0)), "a shape in full precision stands where its node's scale, turn and move put it, and the root's own place does not count");
bool Faces(string name, Point way) => game[name].Single().Directions is { Count: 3 } all && all.All(v => Math.Abs(v.X - way.X) + Math.Abs(v.Y - way.Y) + Math.Abs(v.Z - way.Z) < .02);
Check(Faces("Full", new(0, 1, 0)) && Faces("First", new(0, 0, 1)), "a point faces the way the model says, turned with its node, or up when the model does not say");
Check(Stands("First", new(0, 0, 7), new(1, 0, 7), new(0, 2, 7)), "the first shape of a switch is the one that counts, in half precision");
Check(Stands("Skinned", new(10, 0, 10), new(10, 2, 10), new(6, 0, 10)), "a point on two bones goes with the heavier one, in its resting pose");
Check(new Nif(GameModel()).Meshes(effects: true).Single().Name == "Glow" && Throws(() => new Nif(GameModel(elsewhere: true)).Meshes()), "effects are read only when asked for, and a skinned shape without points of its own is refused");

// ---- The game's archives ----
byte[] Pack(int version, string kind = "GNRL")
{
    byte[] plain = [1, 2, 3, 4, 5], text = [.. Enumerable.Repeat((byte)7, 500)];
    var packed = new MemoryStream();
    using (var z = new System.IO.Compression.ZLibStream(packed, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(text);
    var stream = new MemoryStream();
    var w = new BinaryWriter(stream, System.Text.Encoding.Latin1);
    long start = 24 + 2 * 36;
    w.Write("BTDX"u8); w.Write(version); w.Write(System.Text.Encoding.Latin1.GetBytes(kind)); w.Write(2); w.Write(start + plain.Length + packed.Length);
    foreach (var (at, small, size) in new[] { (start, 0, plain.Length), (start + plain.Length, (int)packed.Length, text.Length) })
    {
        w.Write(new byte[16]); w.Write(at); w.Write(small); w.Write(size); w.Write(0);
    }
    w.Write(plain); w.Write(packed.ToArray());
    foreach (string name in new[] { "Meshes/Plain.nif", "Meshes\\Packed.nif" }) { w.Write((ushort)name.Length); w.Write(System.Text.Encoding.Latin1.GetBytes(name)); }
    return stream.ToArray();
}
Check(new[] { 1, 7, 8 }.All(v => Ba2.Read(new MemoryStream(Pack(v)), _ => true) is { Count: 2 } all && all["meshes\\plain.nif"].SequenceEqual(new byte[] { 1, 2, 3, 4, 5 })
    && all["meshes\\packed.nif"].Length == 500 && all["meshes\\packed.nif"].All(b => b == 7)), "a plain and a packed file come out of an archive of each known version");
Check(Ba2.Read(new MemoryStream(Pack(1)), n => n.EndsWith("packed.nif")).Count == 1, "only what is wanted is read");
Check(Throws(() => Ba2.Read(new MemoryStream(Pack(3)), _ => true)) && Throws(() => Ba2.Read(new MemoryStream(Pack(1, "DX10")), _ => true)), "an archive of another version or kind is refused");

// ---- The hand-written links between the builder, the script and the MCM page ----
// Read as text from the source folder: a name or an ID written in two files has to be the same in both.
static string Here([System.Runtime.CompilerServices.CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
string src = Path.Combine(Here(), "..", "src");
string builder = File.ReadAllText(Path.Combine(src, "builder", "Program.cs")).ReplaceLineEndings("\n");
string script = File.ReadAllText(Path.Combine(src, "scripts", "SettlerBuiltSettlementsPreview", "MainScript.psc")).ReplaceLineEndings("\n");
using var page = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(src, "mcm", "config.json")));
using var keys = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(src, "mcm", "keybinds.json")));
List<string> Matches(string text, string pattern) =>
    System.Text.RegularExpressions.Regex.Matches(text, pattern).Select(m => m.Groups[1].Value).ToList();

var scriptProperties = Matches(script, @"(?m)^\S+ Property (\w+) Auto Const Mandatory");
var pluginProperties = Matches(builder, @"(?:Link|Numbers)\(""(\w+)""").Concat(Matches(builder, @"ListProperty \{ Name = ""(\w+)""")).ToList();
Check(scriptProperties.Count == 8 && scriptProperties.Order().SequenceEqual(pluginProperties.Order()), "the plugin fills exactly the script's 8 properties, by the same names");
Check(Matches(script, @"(?m)^Scriptname (\S+)").SequenceEqual(Matches(builder, "const string ScriptName = \"([^\"]+)\"")), "the plugin names the script by its own name");
Check(page.RootElement.GetProperty("pluginRequirements")[0].GetString() == "Settler Built Settlements Preview.esp"
    && builder.Contains("const string PluginName = \"Settler Built Settlements Preview.esp\"") && script.Contains("GetFormFromFile(0x000800, \"Settler Built Settlements Preview.esp\")") && builder.Contains("new Quest(Own(0x800)"),
    "the page, the builder and the script name the same plugin file, and the script fetches the quest by the ID the builder gives it");
Check(page.RootElement.GetProperty("modName").GetString() == keys.RootElement.GetProperty("modName").GetString(), "the page and the key file name the same mod");
var key = keys.RootElement.GetProperty("keybinds")[0];
Check(keys.RootElement.GetProperty("keybinds").GetArrayLength() == 1 && key.GetProperty("action").GetProperty("script").GetString() == Matches(script, @"(?m)^Scriptname (\S+)")[0]
    && script.Contains("Function " + key.GetProperty("action").GetProperty("function").GetString() + "() Global")
    && key.GetProperty("action").GetProperty("type").GetString() == "CallGlobalFunction"
    && page.RootElement.GetProperty("content").EnumerateArray().Count(c => c.GetProperty("type").GetString() == "hotkey") == 1
    && page.RootElement.GetProperty("content").EnumerateArray().Any(c => c.TryGetProperty("type", out var t) && t.GetString() == "hotkey" && c.GetProperty("id").GetString() == key.GetProperty("id").GetString()),
    "the page's one hotkey calls a global function the script has");
Check(Matches(File.ReadAllText(Path.Combine(src, "builder", "Plans.cs")), @"new\(""(\w+)"", ""SBS - ").SequenceEqual(["AbernathyFarm", "Castle", "CoastalCottage", "CountyCrossing", "CroupManor", "FinchFarm",
    "Graygarden", "HangmansAlley", "JamaicaPlain", "KingsportLighthouse", "EgretToursMarina", "NordhagenBeach", "OberlandStation", "OutpostZimonja", "SomervillePlace", "StarlightDriveIn",
    "SunshineTidings", "TaffingtonBoathouse", "TenpinesBluff", "TheSlog", "SanctuaryRepair", "SanctuaryCultivation", "SanctuaryIndustrialization"]),
    "the 23 plans stand in the order that gives each model its form ID");
Check(builder.Contains("const uint FirstModel = 0x801;") && builder.Contains("mod.ModHeader.Flags |= Fallout4ModHeader.HeaderFlag.Small;"), "the models' form IDs start where they always have, and the plugin is light");

string buildScript = File.ReadAllText(Path.Combine(src, "build.ps1")).ReplaceLineEndings("\n");
Check(buildScript.Contains("\n    $said = $Detailed ? 'Every piece is the model itself' : 'Every shape is a simple one'\n    if (-not ($out | Where-Object { $_ -match \"^$said\" })) { throw ")
    && builder.Contains("Console.WriteLine(detailed ? $\"Every piece is the model itself") && builder.Contains(": $\"Every shape is a simple one") && buildScript.Contains("\n$dist = Join-Path $mod ($Detailed ? 'dist-detailed' : 'dist')\n")
    && File.ReadAllLines(Path.Combine(src, "..", "..", ".gitignore")).Contains("/*/dist-detailed/"),
    "build.ps1 holds the line that stops when a build is not of the models it was asked for, the detailed one has a folder of its own, and git ignores it");

string project = File.ReadAllText(Path.Combine(src, "builder", "builder.csproj"));
Check(System.Text.RegularExpressions.Regex.Matches(project, "<GitHubZip>false</GitHubZip>").Count == 1 && System.Text.RegularExpressions.Regex.Matches(project, "GitHubZip").Count == 2,
    "the project says <GitHubZip>false</GitHubZip> once, spelled as the release script reads it, and names it nowhere else");
Check(!buildScript.Contains("'-r'"), "the script is not compiled in release mode, which would take its messages out");

// ---- The script's guards, read as text ----
// These cannot show that the script works. They hold the lines they name to what was thought through; they do not catch
// a change elsewhere. Comments are cut off first (no text of the script holds a semicolon).
string code = string.Join("\n", script.Split('\n').Select(line => line.Split(';')[0].TrimEnd()));
string Body(string start, string end)
{
    int at = code.IndexOf(start, StringComparison.Ordinal);
    return code[at..code.IndexOf(end, at, StringComparison.Ordinal)];
}
Check(Matches(code, @"\bmarker\.(\w+)").SequenceEqual(["IsDisabled"]), "a plan's marker is only asked whether it is off");
string toggle = Body("Function Toggle()", "EndFunction");
Check(toggle.Contains("\tIf busy || (now >= lastPress && now - lastPress < Pause)\n\t\tReturn\n\tEndIf\n\tbusy = True\n") && toggle.TrimEnd().EndsWith("\tlastPress = Utility.GetCurrentRealTime()\n\tbusy = False")
    && code.Contains("Float Property Pause = 1.0 AutoReadOnly"), "a press within a second of the last, or while one runs, does nothing");
Check(Body("Event Actor.OnPlayerLoadGame", "EndEvent").EndsWith("""
	Int waits = 0
	While busy && waits < 120
		Utility.Wait(0.5)
		waits += 1
	EndWhile
	If busy || shownPlugin != ""
		HideByItself()
	EndIf

""".ReplaceLineEndings("\n")) && Body("Event OnQuestInit", "EndEvent").Contains("RegisterForRemoteEvent(Game.GetPlayer(), \"OnPlayerLoadGame\")"),
    "a loaded save waits for a press under way, for a limited time, then hides what is shown and frees the key");
Check(Body("Event OnTimer", "EndEvent").EndsWith("""
	If shownPlugin == ""
		Return
	EndIf
	String here = PluginHere()
	If shownPlugin == ""
		Return
	EndIf
	If !busy && here != shownPlugin
		HideByItself()
	Else
		StartTimer(LookEvery)
	EndIf

""".ReplaceLineEndings("\n")), "the timer asks where the player is before it looks at what is shown, and ends when nothing is");
Check(Body("Function HideByItself()", "EndFunction") == "Function HideByItself()\n\tbusy = True\n\tHide()\n\tDebug.Notification(\"Settler Built Settlements Preview: off\")\n\tbusy = False\n",
    "a preview that hides by itself keeps presses out from its first line to its last, and lets them in again");
Check(toggle.Contains("\tString was = shownPlugin\n\tIf was != \"\"\n\t\tHide()\n\tEndIf\n"), "a press takes away what is shown before it shows anything");
string here = Body("String Function PluginHere()", "EndFunction");
Check(here.Contains("\tIf player.GetWorldSpace() != Commonwealth\n\t\tReturn \"\"\n") && here.Contains("""
		If away < Reach[i] * Reach[i] && (found == "" || away < nearest)
			found = PlanPlugins[i]
			nearest = away
		EndIf
""".ReplaceLineEndings("\n")), "the settlement is that of the nearest plan in reach, as the builder checks it");
string show = Body("Function Show(String plugin)", "EndFunction");
Check(show.Contains("\t\t\t\tIf marker.IsDisabled()\n\t\t\t\t\tunbuilt = True\n\n\t\t\t\t\tObjectReference made = ") && Matches(code, @"\b(PlaceAtMe)\(").Count == 1, "a model is placed only for a plan whose marker is off");
Check(show.Contains("\tIf shown.Length > 0\n\t\tshownPlugin = plugin\n\t\tStartTimer(LookEvery)\n") && Matches(code, @"\b(StartTimer)\(").Count == 2, "the timer starts only once something is shown");
Check(Body("Function Hide()", "EndFunction") == """
	Function Hide()
		CancelTimer()
		Int i = 0
		While shown && i < shown.Length
			shown[i].Disable()
			shown[i].Delete()
			i += 1
		EndWhile
		shown = None
		shownPlugin = ""

	""".ReplaceLineEndings("\n") && show.Contains("\t\t\t\t\tIf made\n\t\t\t\t\t\tshown.Add(made)\n") && Matches(code, @"\b(PlaceAtMe|PlaceActorAtMe|AddItem)\(").Count == 1,
    "what the script places it also deletes, and the timer ends with it");
Check(show.Contains("\t\t\t\t\t\tmade.Enable()\n\t\t\t\t\t\tIf !shown\n\n\t\t\t\t\t\t\tmade.Disable()\n\t\t\t\t\t\t\tmade.Delete()\n\t\t\t\t\t\tEndIf\n"), "a model placed after its press was given up is taken away again");

const int Expected = 68;
if (checks != Expected) { failed++; Console.WriteLine($"FAILED: {checks} checks ran, {Expected} are pinned"); }
Console.WriteLine($"{checks} checks, {failed} failed");
return failed == 0 ? 0 : 1;
