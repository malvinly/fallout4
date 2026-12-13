// The builder of Tales from the Commonwealth Perk Fixes. One command, run by ..\build.ps1:
//
//   plugin <game Data> <folder>   writes Tales from the Commonwealth Perk Fixes.esp into the folder and reads it back
//
// The plugin holds two records and none of its own: the perks Perfect Weapon and Fox Hunting of Tales from the
// Commonwealth (3DNPC_FO4.esp), each with one number changed (Fix.cs). Its masters are Fallout4.esm and the mod, and
// it is flagged light. The fix first checks the value it replaces, so the build stops when the mod's perk is not as
// it was read and a person looks again.
using Mutagen.Bethesda;
using Mutagen.Bethesda.Environments;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using TalesPerkFixes;
using Modify = Mutagen.Bethesda.Fallout4.PerkEntryPointModifyValue;

const string PluginName = "Tales from the Commonwealth Perk Fixes.esp";
const string TalesName = "3DNPC_FO4.esp";

static InvalidOperationException Stop(string what) => new(what + " Stopped: the mod is not as it was read.");

if (args.Length != 3 || args[0] != "plugin")
{
    Console.Error.WriteLine("usage: plugin <game Data folder> <folder>");
    return 2;
}
string dataFolder = args[1], outFolder = args[2];

var vanillaKey = ModKey.FromFileName("Fallout4.esm");
var talesKey = ModKey.FromFileName(TalesName);
using var env = GameEnvironment.Typical.Builder<IFallout4Mod, IFallout4ModGetter>(GameRelease.Fallout4)
    .WithTargetDataFolder(dataFolder)
    .WithLoadOrder(vanillaKey, talesKey)
    .Build();
var tales = env.LoadOrder[talesKey].Mod ?? throw new InvalidOperationException($"There is no {TalesName} in {dataFolder}.");

// The two perks: the record's number in the mod, its editor ID, its name
(uint Id, string EditorId, string Name)[] perks =
[
    (0x0138F6, "f3DNPC_ComR404Perk", "Perfect Weapon"),
    (0x002F65, "f3DNPC_ComAudreyPerkV", "Fox Hunting"),
];

var mod = new Fallout4Mod(ModKey.FromFileName(PluginName), Fallout4Release.Fallout4);
string version = typeof(Fix).Assembly.GetName().Version!.ToString(3);
mod.ModHeader.Author = "Malvin Ly";
mod.ModHeader.Description = $"Tales from the Commonwealth Perk Fixes {version}: the perks Perfect Weapon and Fox Hunting " +
    "no longer make V.A.T.S. attacks cost more Action Points.";
mod.ModHeader.Flags |= Fallout4ModHeader.HeaderFlag.Small;

// All of a perk's entries in the record's order, as Fix.cs reads them: an entry of another kind than a
// value-changing one is null. The library numbers the functions its own way, so "Multiply Value" is passed on as
// the record's number for it and anything else as 0; the raw read-back at the end holds both numbers to the
// record's own bytes.
static List<Entry?> Entries(IPerkGetter perk) =>
    [.. perk.Effects.Select(effect => effect is IPerkEntryPointModifyValueGetter e
        ? new Entry((int)e.EntryPoint, e.Modification == Modify.ModificationType.Multiply ? Fix.Multiply : 0, e.Value ?? float.NaN)
        : (Entry?)null)];

foreach (var (id, editorId, name) in perks)
{
    var source = tales.Perks[new FormKey(talesKey, id)];
    if (source.EditorID != editorId || source.Name?.String != name) throw Stop($"{talesKey}:{id:X6} is {source.EditorID} \"{source.Name?.String}\", not {editorId} \"{name}\".");
    // Fix.Find refuses a perk that is not two value-changing entries and nothing else
    int place;
    try { place = Fix.Find(Entries(source)); }
    catch (InvalidOperationException e) { throw Stop($"{editorId}: {e.Message}"); }

    var copy = mod.Perks.GetOrAddAsOverride(source);
    ((Modify)copy.Effects[place]).Value = Fix.Fixed;
}

// ---- Write, then read back what was written ----
Directory.CreateDirectory(outFolder);
string outPath = Path.Combine(outFolder, PluginName);
mod.BeginWrite.ToPath(outPath).WithLoadOrder(env.LoadOrder).WithDataFolder(dataFolder).Write();

using (var written = Fallout4Mod.CreateFromBinaryOverlay(outPath, Fallout4Release.Fallout4))
{
    void Must(bool holds, string what) { if (!holds) throw new InvalidOperationException($"The written plugin: {what}. Stopped."); }
    Must(written.ModHeader.Flags.HasFlag(Fallout4ModHeader.HeaderFlag.Small), "is not flagged light");
    Must(!written.ModHeader.Flags.HasFlag(Fallout4ModHeader.HeaderFlag.Localized), "is flagged as keeping its names in string tables");
    Must(written.ModHeader.MasterReferences.Select(m => m.Master.FileName.String).SequenceEqual(["Fallout4.esm", TalesName]),
        "does not have Fallout4.esm and the mod as its two masters");
    var records = written.EnumerateMajorRecords().ToList();
    Must(records.Count == 2 && written.Perks.Count == 2, $"holds {records.Count} records, not the two perks");
    Must(records.All(r => r.FormKey.ModKey == talesKey), "holds a record that is not the mod's");

    // Each entry as text. Of a condition this prints only its tab and kind; the whole-record comparison below
    // holds what it tests.
    static string Text(IAPerkEffectGetter effect) => effect is IPerkEntryPointModifyValueGetter e
        ? $"{(int)e.EntryPoint} fn {(int)e.Modification} value {(e.Value is float v ? BitConverter.SingleToInt32Bits(v).ToString("X8") : "none")} rank {e.Rank} priority {e.Priority} tabs {e.PerkConditionTabCount} " +
          $"conditions [{string.Join(" | ", e.Conditions.Select(c => $"tab {c.RunOnTabIndex}: {string.Join(" ; ", c.Conditions.Select(x => x.ToString()))}"))}]"
        : $"{effect.GetType().Name} {effect}";
    foreach (var (id, editorId, name) in perks)
    {
        var key = new FormKey(talesKey, id);
        var before = tales.Perks[key];
        var after = written.Perks[key];
        int place = Fix.Find(Entries(before));
        var expected = before.Effects.Select(Text).ToList();
        expected[place] = expected[place].Replace(
            $"value {BitConverter.SingleToInt32Bits(Fix.Shipped):X8}", $"value {BitConverter.SingleToInt32Bits(Fix.Fixed):X8}");
        Must(expected[place] != Text(before.Effects[place]), $"{editorId}: the expected entry was not changed");
        Must(after.Effects.Select(Text).SequenceEqual(expected), $"{editorId}: its entries are not the mod's with exactly the one value changed");
        Must(after.EditorID == editorId && after.Name?.String == name, $"{editorId} is not named as the mod names it");
        Must(!string.IsNullOrEmpty(after.Description?.String) && after.Description!.String == before.Description?.String, $"{editorId} does not have the mod's description");
        Must(after.Conditions.Count == before.Conditions.Count && after.Trait == before.Trait && after.Level == before.Level
            && after.NumRanks == before.NumRanks && after.Playable == before.Playable && after.Hidden == before.Hidden
            && after.NextPerk.FormKeyNullable == before.NextPerk.FormKeyNullable,
            $"{editorId}: its level, ranks or flags are not the mod's");

        // The whole record, field for field as the library compares records, the conditions' contents among them:
        // the mod's perk with the one value changed, and nothing else. The text above does not print what a
        // condition holds, so this is what holds the conditions.
        var whole = before.DeepCopy();
        ((Modify)whole.Effects[place]).Value = Fix.Fixed;
        Must(whole.Equals(after), $"{editorId}: the record is not the mod's with exactly the one value changed");
        // That comparison must be able to fail: the unchanged perk, a perk with its other entry changed, and a
        // perk with a condition's value changed are each told apart from what was written.
        Must(!before.DeepCopy().Equals(after), $"{editorId}: the comparison does not tell the mod's own perk from the fixed one");
        var other = whole.DeepCopy();
        ((Modify)other.Effects[1 - place]).Value = 1.2f;
        Must(!other.Equals(after), $"{editorId}: the comparison does not see a change to the other entry");
        var conditioned = whole.DeepCopy();
        var first = conditioned.Effects.SelectMany(e => e.Conditions).SelectMany(c => c.Conditions).OfType<ConditionFloat>().FirstOrDefault();
        if (first is not null)
        {
            first.ComparisonValue += 1;
            Must(!conditioned.Equals(after), $"{editorId}: the comparison does not see a change to a condition");
        }
        Must(first is not null == (editorId == "f3DNPC_ComAudreyPerkV"), $"{editorId}: only Fox Hunting was read with a condition");
    }
}
// ---- The same again on the files' own bytes, without the library ----
// Each written perk is the mod's record subrecord for subrecord and byte for byte, but for the four bytes of the
// one value; and the entry that holds it is, by its own bytes, entry point 79 with function 3.
byte[] talesBytes = File.ReadAllBytes(Path.Combine(dataFolder, TalesName)), writtenBytes = File.ReadAllBytes(outPath);
foreach (var (_, editorId, _) in perks)
{
    try { Raw.OnlyTheFix(Raw.Perk(talesBytes, editorId), Raw.Perk(writtenBytes, editorId)); }
    catch (InvalidDataException e) { throw new InvalidOperationException($"The written plugin, read as bytes: {editorId}: {e.Message} Stopped."); }
}
Console.WriteLine($"Wrote {outPath}: {mod.Perks.Count} perks, light");
return 0;
