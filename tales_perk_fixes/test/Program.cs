// Tests of what runs without the game. Prints "<n> checks, 0 failed" and ends with exit code 0, or names each
// failed check and ends with 1. The number of checks is pinned at the end: change it with the tests.
//
// The perk entries and the plugin files here are made up. No file of the game or of Tales from the Commonwealth is
// in this repository.
using System.Text;
using TalesPerkFixes;

int checks = 0, failed = 0;
void Check(bool holds, string name)
{
    checks++;
    if (!holds) { failed++; Console.WriteLine("FAILED: " + name); }
}
bool Refuses(params Entry?[] entries)
{
    try { Fix.Find(entries); return false; } catch (InvalidOperationException) { return true; }
}
static float Step(float value, int steps) => BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) + steps);

// ---- The entry to change is found ----
var crit = new Entry(2, Fix.Multiply, 1.1f);          // Perfect Weapon's other entry
var damage = new Entry(35, Fix.Multiply, 1.1f);       // Fox Hunting's other entry
var cost = new Entry(Fix.VatsAttackCost, Fix.Multiply, Fix.Shipped);
Check(Fix.Find([crit, cost]) == 1, "second of two: found");
Check(Fix.Find([cost, damage]) == 0, "first of two: found");

// ---- A perk that is not as it was read is refused ----
Check(Refuses(), "no entries: refused");
Check(Refuses(cost), "one entry: refused");
Check(Refuses(crit, cost, damage), "three entries: refused");
Check(Refuses(null, cost), "an entry of another kind before the cost: refused");
Check(Refuses(cost, null), "an entry of another kind after the cost: refused");
Check(Refuses(crit, damage), "no entry on the V.A.T.S. attack cost: refused, though both multiply by 1.1");
Check(Refuses(cost, cost), "two entries on the V.A.T.S. attack cost: refused");
Check(Refuses(crit, cost with { Function = 2 }), "the entry adds: refused");
Check(Refuses(crit, cost with { Function = 0 }), "the entry's function is unknown: refused");
Check(Refuses(crit, cost with { Value = Fix.Fixed }), "the entry already holds the fixed value: refused");
Check(Refuses(crit, cost with { Value = 1f }), "the entry multiplies by 1: refused");
Check(Refuses(crit, cost with { Value = Step(1.1f, 1) }), "the entry is one step above 1.1: refused");
Check(Refuses(crit, cost with { Value = Step(1.1f, -1) }), "the entry is one step below 1.1: refused");
Check(Refuses(crit, cost with { Value = float.NaN }), "the entry holds no value: refused");
Check(Refuses(crit with { EntryPoint = 78 }, damage with { EntryPoint = 80 }), "the entry points beside 79: refused");

// ---- The numbers the builder writes ----
Check(BitConverter.SingleToInt32Bits(Fix.Shipped) == 0x3F8CCCCD, "the shipped value is 1.1 as a record holds it");
Check(Fix.Fixed == 1f / 1.1f && MathF.Abs(Fix.Fixed - 0.90909f) < 0.00001f && Fix.Fixed < 1f, "the fixed value is 1 / 1.1, which is 0.909 and below 1");

// ---- The arithmetic on the mod's pages. Not the game's calculation: what the game does is for the in-game checks ----
Check(Math.Abs(Fix.Attacks(100, 25, Fix.Fixed) / Fix.Attacks(100, 25, 1) - 1.1) < 1e-6, "a cost of 1 / 1.1 pays for 1.1 times the attacks");
Check(Math.Floor(Fix.Attacks(210, 20, 1)) == 10 && Math.Floor(Fix.Attacks(210, 20, Fix.Shipped)) == 9 && Math.Floor(Fix.Attacks(210, 20, Fix.Fixed)) == 11
    && Math.Round(20 * Fix.Shipped, 1) == 22 && Math.Round(20 * Fix.Fixed, 1) == 18.2,
    "the pages' example: 210 AP and a 20 AP attack give 10, 9 and 11 whole attacks at 20, 22 and 18.2 AP");
Check(Math.Abs(Fix.Attacks(100, 25, 0.9) / Fix.Attacks(100, 25, 1) - 1.1) > 0.01, "the pages' aside: a cost of 0.9 is 11% more attacks, not 10%");
Check(Math.Abs(1 / ((double)Fix.Fixed * Fix.Fixed) - 1.21) < 1e-6, "two factors of 1 / 1.1 multiply to 1.21 times the attacks (the product only: whether the game multiplies them is not tested here)");

// ---- A made-up plugin file, read as bytes ----
static byte[] U16(int value) => BitConverter.GetBytes((ushort)value);
static byte[] U32(uint value) => BitConverter.GetBytes(value);
static byte[] Sub(string signature, params byte[] data) => [.. Encoding.ASCII.GetBytes(signature), .. U16(data.Length), .. data];
static byte[] Text(string signature, string text) => Sub(signature, [.. Encoding.ASCII.GetBytes(text), 0]);
static byte[] Record(string signature, uint flags, uint form, params byte[][] subrecords)
{
    byte[] body = [.. subrecords.SelectMany(s => s)];
    return [.. Encoding.ASCII.GetBytes(signature), .. U32((uint)body.Length), .. U32(flags), .. U32(form), .. new byte[8], .. body];
}
static byte[] Group(string label, params byte[][] records)
{
    byte[] body = [.. records.SelectMany(r => r)];
    return [.. Encoding.ASCII.GetBytes("GRUP"), .. U32((uint)body.Length + 24), .. Encoding.ASCII.GetBytes(label), .. new byte[12], .. body];
}
// One entry-point entry as a perk record holds it: its kind, its data (entry point, function, tabs), the value
static byte[][] EntryOf(int entryPoint, int function, float value) =>
    [Sub("PRKE", 2, 0, 0), Sub("DATA", (byte)entryPoint, (byte)function, 3), Sub("EPFT", 1), Sub("EPFD", BitConverter.GetBytes(value)), Sub("PRKF")];
static byte[] PerkOf(string editorId, uint flags, string name, params byte[][][] entries) =>
    Record("PERK", flags, 0x02001234, [Text("EDID", editorId), Text("FULL", name), Sub("DATA", 0, 0, 1, 0, 0), .. entries.SelectMany(e => e)]);
static byte[] Plugin(params byte[][] perks) =>
    [.. Record("TES4", 0, 0, Sub("HEDR", new byte[12])), .. Group("KYWD", Record("KYWD", 0, 0x02000001, Text("EDID", "Other"))), .. Group("PERK", perks)];

byte[][] critEntry = EntryOf(2, 3, 1.1f), costEntry = EntryOf(79, 3, 1.1f);
byte[] shipped = Plugin(PerkOf("Bystander", 0, "Other perk", EntryOf(35, 3, 1.5f)), PerkOf("Ours", 4, "Perfect Weapon", critEntry, costEntry));
RawPerk Written(params byte[][][] entries) => Raw.Perk(Plugin(PerkOf("Ours", 4, "Perfect Weapon", entries)), "Ours");
bool BadFile(Action read)
{
    try { read(); return false; } catch (InvalidDataException) { return true; }
}
bool NotTheFix(RawPerk after) => BadFile(() => Raw.OnlyTheFix(Raw.Perk(shipped, "Ours"), after));

var ours = Raw.Perk(shipped, "Ours");
Check(ours.Flags == 4 && ours.Subrecords.Count == 13 && ours.Subrecords[0].Signature == "EDID" && ours.Subrecords[11].Signature == "EPFD"
    && BitConverter.ToSingle(ours.Subrecords[11].Data) == 1.1f, "the perk is found by its editor ID, after another group and another perk, with its flags and subrecords");
Check(BadFile(() => Raw.Perk(shipped, "Missing")), "an editor ID no perk has: refused");
Check(BadFile(() => Raw.Perk(Plugin(PerkOf("Ours", 0x00040000, "Perfect Weapon", critEntry, costEntry)), "Ours")), "a compressed perk: refused");
Check(BadFile(() => Raw.Perk(Plugin(PerkOf("Ours", 4, "A", costEntry), PerkOf("Ours", 4, "B", costEntry)), "Ours")), "two perks of one editor ID: refused");
Check(BadFile(() => Raw.Perk(shipped[..^3], "Ours")), "a file cut short: refused");
Check(BadFile(() => Raw.Perk([.. Encoding.ASCII.GetBytes("GRUP"), .. shipped[4..]], "Ours")), "a file that does not start as a plugin: refused");

// ---- The written record is the shipped one with exactly the fix ----
byte[][] fixedCost = EntryOf(79, 3, Fix.Fixed);
bool passes = true;
try { Raw.OnlyTheFix(ours, Written(critEntry, fixedCost)); } catch (InvalidDataException) { passes = false; }
Check(passes, "the shipped perk with the cost entry's value fixed: accepted");
Check(NotTheFix(Written(critEntry, costEntry)), "nothing changed: refused");
Check(NotTheFix(Written(EntryOf(2, 3, Fix.Fixed), costEntry)), "the other entry's value fixed and not the cost's: refused");
Check(NotTheFix(Written(EntryOf(2, 3, 1.2f), fixedCost)), "the other entry's value changed too: refused");
Check(NotTheFix(Written(critEntry, EntryOf(79, 3, 0.9f))), "the cost set to 0.9: refused");
Check(NotTheFix(Written(critEntry, EntryOf(79, 2, Fix.Fixed))), "the function changed along with the value: refused");
Check(NotTheFix(Raw.Perk(Plugin(PerkOf("Ours", 4, "Imperfect Weapon", critEntry, fixedCost)), "Ours")), "the name changed too: refused");
Check(NotTheFix(Raw.Perk(Plugin(PerkOf("Ours", 0, "Perfect Weapon", critEntry, fixedCost)), "Ours")), "the record's flags changed: refused");
Check(NotTheFix(Written(critEntry, fixedCost, EntryOf(35, 3, 1.1f))), "an entry added: refused");
// The shipped perk's own entry is checked too: a value of 1.1 going to the fixed value on an entry that adds, or
// on another entry point, is not the fix
bool WrongEntry(int entryPoint, int function) => BadFile(() => Raw.OnlyTheFix(
    Raw.Perk(Plugin(PerkOf("Ours", 4, "Perfect Weapon", critEntry, EntryOf(entryPoint, function, 1.1f))), "Ours"),
    Raw.Perk(Plugin(PerkOf("Ours", 4, "Perfect Weapon", critEntry, EntryOf(entryPoint, function, Fix.Fixed))), "Ours")));
Check(WrongEntry(79, 2), "the value belongs to an entry that adds: refused");
Check(WrongEntry(78, 3) && WrongEntry(80, 3), "the value belongs to entry point 78 or 80: refused");
Check(!WrongEntry(79, 3), "the value belongs to entry point 79 with function 3: accepted");

// ---- What keeps the built zip off GitHub ----
string project = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "builder", "builder.csproj"));
Check(System.Text.RegularExpressions.Regex.Matches(project, "<GitHubZip>false</GitHubZip>").Count == 1 && System.Text.RegularExpressions.Regex.Matches(project, "GitHubZip").Count == 2,
    "the project says <GitHubZip>false</GitHubZip> once, spelled as the release script reads it, and names it nowhere else");

const int Expected = 42;
if (checks != Expected) { failed++; Console.WriteLine($"FAILED: {checks} checks ran, {Expected} are pinned"); }
Console.WriteLine($"{checks} checks, {failed} failed");
return failed == 0 ? 0 : 1;
