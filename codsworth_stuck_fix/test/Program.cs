// Tests of what runs without the game. Prints "<n> checks, 0 failed" and ends with exit code 0, or names each
// failed check and ends with 1. The number of checks is pinned at the end: change it with the tests.
//
// The scripts and archives here are made up. No file of the game is in this repository.
using System.IO.Compression;
using System.Text;
using CodsworthStuckFix;

int checks = 0, failed = 0;
void Check(bool holds, string name)
{
    checks++;
    if (!holds) { failed++; Console.WriteLine("FAILED: " + name); }
}
static bool Throws<T>(Action action) where T : Exception
{
    try { action(); return false; } catch (T) { return true; }
}
static List<string> Diff(Made ours, Made theirs) => PexListing.Differences(PexListing.Of(ours.Bytes()), PexListing.Of(theirs.Bytes()));

// ---- What does nothing is no difference ----
Check(Diff(new Made(), new Made()).Count == 0, "the same script twice: no difference");
var listing = PexListing.Of(new Made().Bytes());
Check(listing.Count(l => l.StartsWith("function ")) == 3 && listing.Count(l => l.StartsWith("  ")) == 7, "the listing holds all 3 functions and all 7 instructions");
Check(Diff(new Made { Source = @"C:\a\b.psc", User = "me", Computer = "pc", Time = 5 }, new Made()).Count == 0, "another header: no difference");
Check(Diff(new Made { Debug = true }, new Made()).Count == 0, "debug information in one only: no difference");
Check(Diff(new Made { Document = "text" }, new Made()).Count == 0, "another documentation text: no difference");
Check(Diff(new Made { Reversed = true }, new Made()).Count == 0, "variables, properties, states, functions and flag names in another order: no difference");
Check(Diff(new Made { Call = "gETstage" }, new Made()).Count == 0, "another letter case: no difference");
Check(Diff(new Made { Parameter = "akOther" }, new Made()).Count == 0, "another parameter name: no difference");
Check(Diff(new Made { Temp = "::temp9" }, new Made()).Count == 0, "another number on a compiler's variable: no difference");

// ---- What does something is one ----
void Differs(Made changed, string name) => Check(Diff(changed, new Made()).Count > 0, name + ": a difference");
Differs(new Made { Helper = "MyName" }, "a function under another name");
Differs(new Made { Script = "Made:Other" }, "another script name");
Differs(new Made { Parent = "Form" }, "another parent");
Differs(new Made { Call = "SetStage" }, "another function called");
Differs(new Made { On = "Other" }, "a call on another object");
Differs(new Made { Seconds = 5.0000005f }, "a number with a fraction, one step away");
Differs(new Made { Stage = 11 }, "a whole number");
Differs(new Made { Event = "OnStageset" }, "a text, by letter case alone");
Differs(new Made { Jump = 3 }, "a jump to another place");
Differs(new Made { Compare = 18 }, "another comparison");
Differs(new Made { TempType = "Int" }, "another type of a compiler's variable");
Differs(new Made { SwapArguments = true }, "two arguments swapped");
Differs(new Made { Extra = true }, "one instruction more");
Differs(new Made { State = "Other" }, "another state name");
Differs(new Made { StartState = "Waiting" }, "another state to start in");
Differs(new Made { Returns = "Bool" }, "another return type");
Differs(new Made { ParameterType = "Float" }, "another parameter type");
Differs(new Made { Property = "Other" }, "another property name");
Differs(new Made { PropertyFlag = 1 }, "another property flag");
Differs(new Made { Variable = "Other" }, "another variable name");
Differs(new Made { Default = 9 }, "another default");
Differs(new Made { Constant = 1 }, "a variable that is constant in one only");
Differs(new Made { Game = 3 }, "another game number in the header");
Check(PexListing.Differences(["a"], ["a", "b"]).Count == 1 && PexListing.Differences(["a", "b"], ["a"]).Count == 1, "a line more on either side: a difference");

// ---- What cannot be read stops the reading ----
Check(Throws<InvalidDataException>(() => PexListing.Of(new Made { Compare = 47 }.Bytes())), "an unknown instruction: refused");
Check(!Throws<InvalidDataException>(() => PexListing.Of(new Made { Stage = 46 }.Bytes())), "the number 46 as a value: read");
Check(Throws<InvalidDataException>(() => PexListing.Of([.. new Made().Bytes(), 0])), "a byte after the script's end: refused");
Check(Throws<InvalidDataException>(() => PexListing.Of(new Made { PropertyKind = 3 }.Bytes())), "a property with functions of its own: refused");
Check(Throws<InvalidDataException>(() => PexListing.Of(new Made { Structs = 1 }.Bytes())), "a script with a struct: refused");
Check(Throws<InvalidDataException>(() => PexListing.Of([1, 2, 3, 4, .. new Made().Bytes()[4..]])), "a file without the mark of a compiled script: refused");

// ---- The header ----
byte[] named = new Made { Source = @"C:\Users\someone\src\Made.psc", User = "someone", Computer = "THEIR-PC" }.Bytes(), clean = PexHeader.Scrub(named);
var header = PexHeader.Read(clean);
Check(header is { Source: "Made.psc", User: "", Computer: "" }, "the folder, the user and the computer are taken out");
Check(!Encoding.Latin1.GetString(clean).Contains("someone") && !Encoding.Latin1.GetString(clean).Contains("THEIR-PC"), "neither name is left anywhere in the file");
Check(PexListing.Of(clean).SequenceEqual(PexListing.Of(named)), "the script itself is untouched");

// ---- The archive ----
string archive = Path.GetTempFileName();
try
{
    byte[] first = [1, 2, 3], second = Encoding.ASCII.GetBytes(new string('x', 500));
    foreach (bool packed in new[] { false, true })
    {
        File.WriteAllBytes(archive, Archive("GNRL", packed, ("Scripts/A.pex", first), ("Scripts/Dir/B.pex", second)));
        Check(Ba2.Extract(archive, @"scripts\dir\b.pex").SequenceEqual(second) && Ba2.Extract(archive, @"Scripts\A.pex").SequenceEqual(first), $"each file comes out as it went in, packed: {packed}");
    }
    Check(Throws<FileNotFoundException>(() => Ba2.Extract(archive, @"B.pex")), "a name that is only the end of another: refused");
    File.WriteAllBytes(archive, Archive("DX10", false, ("Scripts/A.pex", first)));
    Check(Throws<InvalidDataException>(() => Ba2.Extract(archive, @"Scripts\A.pex")), "a texture archive: refused");
}
finally { File.Delete(archive); }

// ---- Names written by hand in more than one file ----
string root = AppContext.BaseDirectory;
while (!File.Exists(Path.Combine(root, "src", "build.ps1"))) root = Path.GetDirectoryName(root) ?? throw new DirectoryNotFoundException("src\\build.ps1 not found above the test program.");
string script = File.ReadAllText(Path.Combine(root, "src", "scripts", "CreationClub", "StartAfterCharGenScript.psc"));
string builder = File.ReadAllText(Path.Combine(root, "src", "builder", "Program.cs"));
Check(script.StartsWith("Scriptname CreationClub:StartAfterCharGenScript ") && builder.Contains(@"Scripts\CreationClub\StartAfterCharGenScript.pex"), "our script has the name of the one the builder compares it with");
Check(File.ReadAllText(Path.Combine(root, "src", "build.ps1")).Contains("@('compare', $ours,"), "the build runs the comparison");
Check(File.ReadAllText(Path.Combine(root, "src", "builder", "builder.csproj")).Contains("<NoPlugin>true</NoPlugin>"), "the project says that there is no plugin");

const int Expected = 49;
if (checks != Expected) { failed++; Console.WriteLine($"FAILED: {checks} checks ran, {Expected} expected"); }
Console.WriteLine($"{checks} checks, {failed} failed");
return failed == 0 ? 0 : 1;

static byte[] Archive(string kind, bool packed, params (string Name, byte[] Data)[] files)
{
    var stored = files.Select(f => { if (!packed) return f.Data; var m = new MemoryStream(); using (var z = new ZLibStream(m, CompressionMode.Compress)) z.Write(f.Data); return m.ToArray(); }).ToList();
    var stream = new MemoryStream();
    var w = new BinaryWriter(stream, Encoding.Latin1);
    long place = 24 + 36 * files.Length;
    w.Write("BTDX".ToCharArray()); w.Write(1u); w.Write(kind.ToCharArray()); w.Write((uint)files.Length); w.Write(place + stored.Sum(s => s.Length));
    for (int i = 0; i < files.Length; i++)
    {
        w.Write(new byte[16]); w.Write(place); w.Write(packed ? stored[i].Length : 0); w.Write(files[i].Data.Length); w.Write(0xBAADF00Du);
        place += stored[i].Length;
    }
    foreach (var s in stored) w.Write(s);
    foreach (var f in files) { w.Write((ushort)f.Name.Length); w.Write(f.Name.ToCharArray()); }
    w.Flush();
    return stream.ToArray();
}

// A made-up compiled script: one variable of its own, one property, an empty state with two functions and a state
// with one. Every part a test changes is a member.
class Made
{
    public string Source = "Made.psc", User = "", Computer = "", Document = "", Script = "Made:Up", Parent = "Quest", StartState = "", State = "Waiting";
    public string Helper = "helper", Call = "GetStage", On = "Target", Event = "OnStageSet", Parameter = "akSender", ParameterType = "Quest", Returns = "None";
    public string Temp = "::temp1", TempType = "Bool", Property = "Target", Variable = "Timer";
    public ulong Time = 1;
    public ushort Game = 2, Structs = 0;
    public int Stage = 10, Jump = 2, Default = 10;
    public float Seconds = 5f;
    public byte Compare = 15, PropertyKind = 7, Constant = 0;
    public uint PropertyFlag = 32;
    public bool Debug, Reversed, SwapArguments, Extra;

    readonly List<string> strings = [];
    ushort S(string text) { int i = strings.IndexOf(text); if (i < 0) { i = strings.Count; strings.Add(text); } return (ushort)i; }

    IEnumerable<T> Order<T>(params T[] items) => Reversed ? items.Reverse() : items;
    void Id(BinaryWriter w, string name) { w.Write((byte)1); w.Write(S(name)); }
    static void Int(BinaryWriter w, int value) { w.Write((byte)3); w.Write(value); }

    void Function(BinaryWriter w, string name, (string Name, string Type)[] parameters, (string Name, string Type)[] locals, params Action[] code)
    {
        w.Write(S(name)); w.Write(S(Returns)); w.Write(S(Document)); w.Write(0u); w.Write((byte)0);
        foreach (var list in new[] { parameters, locals })
        {
            w.Write((ushort)list.Length);
            foreach (var (n, t) in list) { w.Write(S(n)); w.Write(S(t)); }
        }
        w.Write((ushort)code.Length);
        foreach (var instruction in code) instruction();
    }

    public byte[] Bytes()
    {
        var body = new MemoryStream();
        var w = new BinaryWriter(body, Encoding.Latin1);
        w.Write(S(Parent)); w.Write(S(Document)); w.Write((byte)0); w.Write(0u); w.Write(S(StartState));
        w.Write(Structs);
        w.Write((ushort)2);
        foreach (string v in Order(Variable, "::Target_var"))
        {
            bool own = v == Variable;
            w.Write(S(v)); w.Write(S(own ? "Int" : "Quest")); w.Write(0u);
            if (own) Int(w, Default); else w.Write((byte)0);
            w.Write(own ? Constant : (byte)1);
        }
        w.Write((ushort)1);
        w.Write(S(Property)); w.Write(S("Quest")); w.Write(S(Document)); w.Write(PropertyFlag); w.Write(PropertyKind); w.Write(S("::Target_var"));
        w.Write((ushort)2);
        foreach (string state in Order("", State))
        {
            w.Write(S(state));
            if (state != "")
            {
                w.Write((ushort)1);
                Function(w, "OnTimer", [("aiTimer", "Int")], [], () => { w.Write((byte)26); w.Write((byte)0); });
                continue;
            }
            w.Write((ushort)2);
            foreach (string f in Order(Helper, "OnInit"))
            {
                if (f == Helper) { Function(w, f, [], [("::nonevar", "None")], () => { w.Write((byte)23); Id(w, "StartTimer"); Id(w, "self"); Id(w, "::nonevar"); Int(w, 2); w.Write((byte)4); w.Write(Seconds); Id(w, Variable); }); continue; }
                var code = new List<Action>
                {
                    () => { w.Write((byte)23); Id(w, Call); Id(w, On); Id(w, Temp); Int(w, 1); Int(w, Stage); },
                    () => { w.Write(Compare); Id(w, Temp); Id(w, SwapArguments ? Parameter : Temp); Id(w, SwapArguments ? Temp : Parameter); },
                    () => { w.Write((byte)22); Id(w, Temp); Int(w, Jump); },
                    () => { w.Write((byte)23); Id(w, Helper); Id(w, "self"); Id(w, "::nonevar"); Int(w, 0); },
                    () => { w.Write((byte)23); Id(w, "Register"); Id(w, "self"); Id(w, Temp); Int(w, 1); w.Write((byte)2); w.Write(S(Event)); },
                };
                if (Extra) code.Add(() => w.Write((byte)0));
                Function(w, f, [(Parameter, ParameterType)], [(Temp, TempType), ("::nonevar", "None")], [.. code]);
            }
        }
        w.Flush();
        ushort name = S(Script);
        var flags = Order(("hidden", (byte)0), ("mandatory", (byte)5)).Select(f => (S(f.Item1), f.Item2)).ToList();

        var file = new MemoryStream();
        var o = new BinaryWriter(file, Encoding.Latin1);
        void Text(string text) { o.Write((ushort)text.Length); o.Write(text.ToCharArray()); }
        o.Write(PexHeader.Mark); o.Write((byte)3); o.Write((byte)9); o.Write(Game); o.Write(Time);
        Text(Source); Text(User); Text(Computer);
        o.Write((ushort)strings.Count);
        foreach (string text in strings) Text(text);
        o.Write(Debug);
        if (Debug) { o.Write(7UL); o.Write((ushort)1); o.Write(new byte[7]); o.Write((ushort)2); o.Write(new byte[4]); o.Write((ushort)0); o.Write((ushort)0); }
        o.Write((ushort)flags.Count);
        foreach (var (text, bit) in flags) { o.Write(text); o.Write(bit); }
        o.Write((ushort)1); o.Write(name); o.Write((uint)(body.Length + 4)); o.Write(body.ToArray());
        o.Flush();
        return file.ToArray();
    }
}
