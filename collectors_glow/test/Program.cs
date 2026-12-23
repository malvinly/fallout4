// Tests of what runs without the game. Prints "<n> checks, 0 failed" and ends with exit code 0, or names each
// failed check and ends with 1. The number of checks is pinned at the end: change it with the tests.
using CollectorsGlow;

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

// ---- The colour presets ----
Check(Gradient.Presets.Length == 9, "nine colour presets");
Check(Gradient.Presets.Select(p => p.Name).Distinct().Count() == 9, "no preset name twice");
Check(Gradient.Presets[0].Name == "Gold" && Gradient.Presets[2].Name == "Red" && Gradient.Presets[6].Name == "Cyan",
    "Gold, Red and Cyan at the places the plugin's defaults and saves name");
Check(Gradient.Presets.All(p => p.Name.All(char.IsAsciiLetter)), "preset names are plain letters: they become file names");

// ---- One palette texture ----
var gold = Gradient.Presets[0];
byte[] dds = Gradient.Dds(gold);
int pixels = 32 * 32 + 16 * 16 + 8 * 8 + 4 * 4 + 2 * 2 + 1;
Check(dds.Length == Gradient.HeaderBytes + 4 * pixels, "file size: the header and six mip levels of four bytes a pixel");
Check(dds.Length == 5608, "file size is 5,608 bytes");
uint At(int offset) => BitConverter.ToUInt32(dds, offset);
Check(At(0) == 0x20534444, "starts with 'DDS '");
Check(At(12) == 32 && At(16) == 32, "32 high and 32 wide");
Check(At(28) == 6, "six mip levels");
Check(At(84) == 0x30315844, "the format is named by a DX10 header");
Check(At(128) == 87, "the DX10 format is B8G8R8A8");

(byte B, byte G, byte R, byte A) Stored(int x, int y)
{
    int at = Gradient.HeaderBytes + 4 * (y * 32 + x);
    return (dds[at], dds[at + 1], dds[at + 2], dds[at + 3]);
}
Check(Enumerable.Range(0, 32).All(x => Stored(x, 0).A == 0), "the top row is fully transparent");
Check(Enumerable.Range(0, 32).All(x => Stored(x, 31).A == 255), "the bottom row is fully opaque");
Check(Stored(31, 31) == (gold.B, gold.G, gold.R, (byte)255), "the bottom right pixel is the preset's full colour, stored blue first");
Check(Stored(0, 31).R < Stored(31, 31).R && Stored(0, 31).R > 0, "the left column is dimmer than the right, and not black");
var all = Enumerable.Range(0, 32);
Check(all.All(x => Enumerable.Range(1, 31).All(y => Stored(x, y).A >= Stored(x, y - 1).A)), "no column gets more transparent downwards");
Check(all.All(y => Enumerable.Range(1, 31).All(x => Stored(x, y).R >= Stored(x - 1, y).R)), "no row gets dimmer to the right");
Check(all.All(y => all.All(x => Stored(x, y).A == Stored(0, y).A)), "every pixel of a row is equally opaque");
Check(At(4) == 124 && At(8) == 0x21007 && At(76) == 32 && At(80) == 4 && At(108) == 0x401008, "header size, flags, pixel format and caps as the game's own palette has them");
Check(At(132) == 3 && At(136) == 0 && At(140) == 1 && At(144) == 0, "the DX10 header names one 2D texture");
int lastMip = dds.Length - 4;
Check(dds[lastMip + 3] == 255 && dds[lastMip + 2] == gold.R, "the one-pixel mip level is the full colour");
int secondMip = Gradient.HeaderBytes + 4 * 32 * 32;
Check(dds[secondMip + 3] == 0 && dds[secondMip + 4 * (16 * 15) + 3] == 255, "the second mip level is transparent at its top and opaque at its bottom");
var white = Gradient.Presets[8];
byte[] whiteDds = Gradient.Dds(white);
Check(whiteDds.Length == dds.Length && !whiteDds.SequenceEqual(dds), "another preset gives another texture of the same size");
Check(whiteDds[Gradient.HeaderBytes + 4 * (31 * 32 + 31)] == 255 && dds[Gradient.HeaderBytes + 4 * (31 * 32 + 31)] == gold.B, "white's blue is full where gold's is its own");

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

// ---- The hand-written links between the builder, the script and the MCM page ----
// Read as text from the source folder: a name or an ID written in two files has to be the same in both.
static string Here([System.Runtime.CompilerServices.CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
string src = Path.Combine(Here(), "..", "src");
string builder = File.ReadAllText(Path.Combine(src, "builder", "Program.cs"));
string script = File.ReadAllText(Path.Combine(src, "scripts", "CollectorsGlow", "MainScript.psc"));
using var page = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(src, "mcm", "config.json")));
using var keys = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(src, "mcm", "keybinds.json")));
List<string> Matches(string text, string pattern) =>
    System.Text.RegularExpressions.Regex.Matches(text, pattern).Select(m => m.Groups[1].Value).ToList();

var scriptProperties = Matches(script, @"(?m)^\s*\w+ Property (\w+) Auto Const Mandatory");
var pluginProperties = Matches(builder, @"Property\(""(\w+)""");
Check(scriptProperties.Count == 24 && scriptProperties.Order().SequenceEqual(pluginProperties.Order()),
    "the plugin fills exactly the script's 24 properties, by the same names");
Check(Matches(builder, "const string ScriptName = \"([^\"]+)\"").SequenceEqual(Matches(script, @"(?m)^Scriptname (\S+)")),
    "the plugin names the script by its own name");

// global name -> form ID, as the builder writes them
var globals = System.Text.RegularExpressions.Regex.Matches(builder, @"Global\(0x([0-9A-F]+), ""(\w+)""")
    .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);
Check(globals.Count == 13, "thirteen globals in the builder");
var controls = page.RootElement.GetProperty("content").EnumerateArray()
    .Where(c => c.TryGetProperty("valueOptions", out _)).ToList();
Check(controls.Count == 12, "twelve controls on the MCM page write a global");
Check(controls.All(c =>
{
    string id = c.GetProperty("id").GetString()!;
    string name = char.ToUpperInvariant(id[0]) + id[1..];
    return globals.TryGetValue(name, out var form)
        && c.GetProperty("valueOptions").GetProperty("sourceForm").GetString() == "CollectorsGlow.esp|" + form;
}), "each control writes the global of its own name, by the form ID the builder gives it");
Check(controls.Select(c => c.GetProperty("valueOptions").GetProperty("sourceForm").GetString()).Distinct().Count() == 12,
    "no two controls write the same global");
var colourLists = controls.Where(c => c.GetProperty("type").GetString() == "dropdown")
    .Select(c => c.GetProperty("valueOptions").GetProperty("options").EnumerateArray().Select(o => o.GetString()).ToList()).ToList();
Check(colourLists.Count == 3 && colourLists.All(l => l.SequenceEqual(Gradient.Presets.Select(p => p.Name))),
    "each of the three colour lists is the nine presets in their order");
Check(Gradient.Presets.Select(p => p.Name).SequenceEqual(["Gold", "Orange", "Red", "Pink", "Purple", "Blue", "Cyan", "Green", "White"]),
    "the preset order a save keeps");
Check(page.RootElement.GetProperty("pluginRequirements")[0].GetString() == "CollectorsGlow.esp"
    && builder.Contains("const string PluginName = \"CollectorsGlow.esp\"") && script.Contains("\"CollectorsGlow.esp\""),
    "the page, the builder and the script name the same plugin file");
var key = keys.RootElement.GetProperty("keybinds")[0];
Check(key.GetProperty("action").GetProperty("script").GetString() == Matches(script, @"(?m)^Scriptname (\S+)")[0]
    && script.Contains("Function " + key.GetProperty("action").GetProperty("function").GetString() + "() Global"),
    "the key calls a global function the script has");
Check(page.RootElement.GetProperty("content").EnumerateArray().Any(c => c.TryGetProperty("type", out var t) && t.GetString() == "hotkey" && c.GetProperty("id").GetString() == key.GetProperty("id").GetString()),
    "the page's hotkey is the key of keybinds.json");
Check(Matches(script, @"GetFormFromFile\(0x0*([0-9A-Fa-f]+),").SequenceEqual(Matches(builder, @"var mainQuest = new Quest\(Own\(0x([0-9A-Fa-f]+)\)")),
    "the script fetches the main quest by the form ID the builder gives it");

// ---- The search for bobbleheads ----
// Comments cut off, so a line that is commented out does not count.
string code = System.Text.RegularExpressions.Regex.Replace(script, @"(?m);.*$", "");
Check(Matches(code, @"ScanKind\(player, Self, Bobbleheads, (\w+, \w+),").SequenceEqual(["FeaturedItem, BobbleheadKeyword"]),
    "the search for bobbleheads asks for FeaturedItem and tests what it returns for BobbleheadKeyword");
Check(code.Contains("RefCollectionAlias held, Keyword search, Keyword needed,")
    && Matches(code, @"FindAllReferencesWithKeyword\((\w+), radius \* KeepFactor\)").SequenceEqual(["search"])
    && Matches(code, @"If item && .*item\.HasKeyword\((\w+)\) && !item\.").SequenceEqual(["needed"]),
    "a look searches for the first keyword it is given and tests for the second");

const int Expected = 52;
if (checks != Expected) { failed++; Console.WriteLine($"FAILED: {checks} checks ran, {Expected} are pinned"); }
Console.WriteLine($"{checks} checks, {failed} failed");
return failed == 0 ? 0 : 1;
