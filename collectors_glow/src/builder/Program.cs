// The builder of Collectors Glow. Three commands, run by ..\build.ps1:
//
//   gradients <folder>            writes one palette texture per colour preset (Gradient.cs) into the folder
//   scrub-pex <folder>            takes the build machine's folder, user and computer names out of every
//                                 compiled script under the folder (PexHeader.cs)
//   plugin <game Data> <folder>   writes CollectorsGlow.esp into the folder
//
// The plugin holds only records of its own, with Fallout4.esm as its one master, and is flagged light: its
// form IDs, 000800 to 00082C, are in the range a light plugin may use. Never change that flag or a form ID once
// the mod is released: a save finds the plugin's records by them, and the MCM page names them.
//
// One base-game record is copied: the effect shader DetectLifePATargetFXS, once per colour preset. The build
// stops when Fallout4.esm no longer holds the values read from it on 1.11.240, so a person looks again.
using CollectorsGlow;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

const string PluginName = "CollectorsGlow.esp";
const string ScriptName = "CollectorsGlow:MainScript";

if (args.Length == 2 && args[0] == "gradients")
{
    Directory.CreateDirectory(args[1]);
    foreach (var preset in Gradient.Presets)
        File.WriteAllBytes(Path.Combine(args[1], preset.Name + ".dds"), Gradient.Dds(preset));
    Console.WriteLine($"Wrote {Gradient.Presets.Length} palette textures to {args[1]}");
    return 0;
}
if (args.Length == 2 && args[0] == "scrub-pex")
{
    var files = Directory.GetFiles(args[1], "*.pex", SearchOption.AllDirectories);
    if (files.Length == 0) throw new InvalidOperationException($"No compiled script under {args[1]}.");
    foreach (var file in files)
    {
        File.WriteAllBytes(file, PexHeader.Scrub(File.ReadAllBytes(file)));
        var (source, user, computer, _) = PexHeader.Read(File.ReadAllBytes(file));
        if (source.IndexOfAny(['\\', '/']) >= 0 || user != "" || computer != "")
            throw new InvalidOperationException($"{file} still names a folder, a user or a computer.");
    }
    Console.WriteLine($"Scrubbed the header of {files.Length} compiled script(s)");
    return 0;
}
if (args.Length != 3 || args[0] != "plugin")
{
    Console.Error.WriteLine("usage: gradients <folder> | scrub-pex <folder> | plugin <game Data folder> <folder>");
    return 2;
}
string dataFolder = args[1], outFolder = args[2];

using var vanilla = Fallout4Mod.CreateFromBinaryOverlay(Path.Combine(dataFolder, "Fallout4.esm"), Fallout4Release.Fallout4);
var mod = new Fallout4Mod(ModKey.FromFileName(PluginName), Fallout4Release.Fallout4);
string version = typeof(Gradient).Assembly.GetName().Version!.ToString(3);
mod.ModHeader.Author = "Malvin Ly";
mod.ModHeader.Description = $"Collectors Glow {version}: a glow and a marker for bobbleheads and perk magazines near you, " +
    "and a key that makes dead bodies glow. Set up in the Mod Configuration Menu.";
mod.ModHeader.Flags |= Fallout4ModHeader.HeaderFlag.Small;

static FormKey Vanilla(string id) => FormKey.Factory($"{id}:Fallout4.esm");
FormKey Own(uint id) => new(mod.ModKey, id);
T Named<T>(T record, string editorId) where T : IMajorRecordGetter =>
    record.EditorID == editorId ? record
        : throw new InvalidOperationException($"{record.FormKey} is {record.EditorID}, expected {editorId}. Stopped.");
void Same(string what, object? actual, object expected)
{
    if (!Equals(actual, expected))
        throw new InvalidOperationException($"DetectLifePATargetFXS: {what} is {actual}, expected {expected} as read on 1.11.240. Stopped: read the record again.");
}

// ---- The base-game records the mod points at ----
var featuredItem = Named(vanilla.Keywords[Vanilla("1B3FAC")], "FeaturedItem");
var bobbleheadKeyword = Named(vanilla.Keywords[Vanilla("135E6C")], "BobbleheadKeyword");
var perkMagKeyword = Named(vanilla.Keywords[Vanilla("1D4A70")], "PerkMagKeyword");
var blockWorkshop = Named(vanilla.Keywords[Vanilla("1BDBA6")], "BlockWorkshopInteractionKeyword");
var isAshpile = Named(vanilla.Keywords[Vanilla("18FB4B")], "IsAshpile");
var playerRef = Vanilla("000014");

// ---- 000810 to 000818: one effect shader per colour preset, and 000802, the list of them ----
// Each is the game's detect-life shader (light is added, scan lines scroll across the fill, a palette texture
// colours them) with the preset's edge colour and palette, no pulse, and a stronger fill and edge: the game's
// own values are made for whole creatures seen through walls, ours for a bobblehead on a shelf. The strengths
// are our choice and have to prove themselves in the game.
var template = Named(vanilla.EffectShaders[Vanilla("247A3F")], "DetectLifePATargetFXS");
Same("fill texture", template.FillTexture?.ToString(), @"Effects\ScanLines02_d.DDS");
Same("palette", template.MembranePaletteTexture?.ToString(), @"Effects\Gradients\PATargetingDetectGrad.dds");
Same("edge colour", template.EdgeEffectColor.ToArgb() & 0xFFFFFF, 0xF95C2F);
Same("flags", (uint)template.Flags, 0x3888Eu);
Same("blend operation", template.MembraneBlendOperation.ToString(), "Add");
Same("edge pulse", template.EdgeEffectAlphaPulseAmplitude, 0.25f);
Same("fill strength", template.FillFullAlphaRatio, 0.12f);
Same("lasting fill strength", template.FillPersistentAlphaRatio, 0.018f);
Same("lasting edge strength", template.EdgeEffectPersistentAlphaRatio, 0.75f);
// Every other field of the record goes into our copies as it is, so all of them are held to what was read on
// 1.11.240: the record is only checked against here, never a source of values the repository does not state.
// After a deliberate re-read of a changed record, print the new fingerprint and put it here.
const string TemplateFingerprint = "68DC5E43E4123D501A0FA0A327FFB804360D1A081E4E559B88317710B6A51ED8";
string fingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
    string.Join("\n", template.GetType().GetProperties()
        .Where(p => p.Name is not ("StaticRegistration" or "Registration") && p.GetIndexParameters().Length == 0)
        .OrderBy(p => p.Name, StringComparer.Ordinal)
        .Select(p => p.Name + "=" + p.GetValue(template) switch
        {
            Noggog.ReadOnlyMemorySlice<byte> bytes => Convert.ToHexString(bytes.Span),
            float number => number.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            IFormattable value => value.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
            var other => other?.ToString() ?? "",
        })))));
Same("fingerprint of all its fields", fingerprint, TemplateFingerprint);

const float FillStrength = 0.5f;   // the game's: 0.12 at first, 0.018 lasting
const float EdgeStrength = 1.0f;   // the game's: 1 at first, 0.75 lasting

var shaders = new FormList(Own(0x802), Fallout4Release.Fallout4) { EditorID = "CollectorsGlow_Shaders" };
for (int i = 0; i < Gradient.Presets.Length; i++)
{
    var preset = Gradient.Presets[i];
    var shader = template.Duplicate(Own(0x810 + (uint)i));
    shader.EditorID = $"CollectorsGlow_{preset.Name}FXS";
    shader.EdgeEffectColor = System.Drawing.Color.FromArgb(0, preset.R, preset.G, preset.B);
    shader.MembranePaletteTexture = $@"CollectorsGlow\{preset.Name}.dds";
    shader.EdgeEffectAlphaPulseAmplitude = 0f;
    shader.FillFullAlphaRatio = FillStrength;
    shader.FillPersistentAlphaRatio = FillStrength;
    shader.EdgeEffectFullAlphaRatio = EdgeStrength;
    shader.EdgeEffectPersistentAlphaRatio = EdgeStrength;
    mod.EffectShaders.Add(shader);
    shaders.Items.Add(shader.ToLink<IFallout4MajorRecordGetter>());
}
mod.FormLists.Add(shaders);

// ---- 000820 to 00082C: what the MCM page writes (it names them by form ID) ----
// A save keeps a global's value once it has changed, so these are defaults. Colours are places in the preset list.
int ColourIndex(string name) => Array.FindIndex(Gradient.Presets, p => p.Name == name) is >= 0 and var i ? i
    : throw new InvalidOperationException($"No colour preset named {name}.");
GlobalFloat Global(uint id, string name, float value)
{
    var global = new GlobalFloat(Own(id), Fallout4Release.Fallout4) { EditorID = "CollectorsGlow_" + name, Data = value };
    mod.Globals.Add(global);
    return global;
}
var bobbleHighlight = Global(0x820, "BobbleheadHighlight", 1);
var bobbleMarker = Global(0x821, "BobbleheadMarker", 1);
var bobbleDistance = Global(0x822, "BobbleheadDistance", 25);
var bobbleColour = Global(0x823, "BobbleheadColour", ColourIndex("Gold"));
var magHighlight = Global(0x824, "MagazineHighlight", 1);
var magMarker = Global(0x825, "MagazineMarker", 1);
var magDistance = Global(0x826, "MagazineDistance", 25);
var magColour = Global(0x827, "MagazineColour", ColourIndex("Cyan"));
var corpseDistance = Global(0x828, "CorpseDistance", 30);
var corpseColour = Global(0x829, "CorpseColour", ColourIndex("Red"));
var corpseSeconds = Global(0x82A, "CorpseSeconds", 15);
var corpseSkipEmpty = Global(0x82B, "CorpseSkipEmpty", 1);
// Not on the MCM page: the corpse distance in game units, which the script writes before it starts the corpse
// quest, since that quest's alias compares a distance in units against it.
var corpseDistanceUnits = Global(0x82C, "CorpseDistanceUnits", 30 * 70);

static ScriptObjectProperty Property(string name, FormKey target, short alias = -1) =>
    new() { Name = name, Flags = ScriptProperty.Flag.Edited, Object = new FormLink<IFallout4MajorRecordGetter>(target), Alias = alias };
// A reference collection is written as its collection entry followed by the alias's own data.
void AddCollection(Quest quest, uint id, string name, AQuestAlias.Flag flags, byte maxFill, params Condition[] conditions)
{
    (quest.Aliases ??= new()).Add(new QuestCollectionAlias { Collection = { new CollectionAlias { AliasID = (int)id, MaxInitialFillCount = maxFill } } });
    var alias = new QuestReferenceAlias
    {
        ID = id,
        Name = name,
        Flags = flags,
        VoiceTypes = new FormLinkNullable<IAliasVoiceTypeGetter>(FormKey.Null),
    };
    alias.Conditions.AddRange(conditions);
    quest.Aliases.Add(alias);
}

// ---- 000801: the corpse quest ----
// Not running until the key is pressed. Starting it lets the game fill its one alias: up to 40 dead actors in
// the loaded area, the closest first, within the distance the script wrote into the global. The script plays the
// glow on each and stops the quest again. The fill is shaped as the base game's AO_Dogmeat_FindHostile fills
// its collection (loaded area, actors only, a distance against a global).
var corpseQuest = new Quest(Own(0x801), Fallout4Release.Fallout4)
{
    EditorID = "CollectorsGlow_CorpseQuest",
    Name = "Collectors Glow: bodies",
    Data = new QuestData { Flags = 0, Priority = 0, Type = Quest.TypeEnum.None },
};
AddCollection(corpseQuest, 0, "Corpses",
    AQuestAlias.Flag.Optional | AQuestAlias.Flag.AllowDead | AQuestAlias.Flag.AllowReserved |
    AQuestAlias.Flag.MatchingRefInLoadedArea | AQuestAlias.Flag.MatchingRefClosest | AQuestAlias.Flag.MatchingRefForActorsOnly,
    40,
    new ConditionFloat
    {
        CompareOperator = CompareOperator.EqualTo,
        ComparisonValue = 1,
        Data = new FunctionConditionData { Function = Condition.Function.GetDead },
    },
    new ConditionGlobal
    {
        CompareOperator = CompareOperator.LessThanOrEqualTo,
        ComparisonValue = corpseDistanceUnits.ToLink<IGlobalGetter>(),
        Data = new FunctionConditionData { Function = Condition.Function.GetDistance, ParameterOneRecord = new FormLink<IFallout4MajorRecordGetter>(playerRef) },
    });
mod.Quests.Add(corpseQuest);

// ---- 000800: the main quest, and 000803: the magazine quest ----
// Both start with the game and are Miscellaneous quests, so each one's objective sits in the Pip-Boy's
// Miscellaneous list. Two quests and not two objectives of one: the Pip-Boy switches tracking on and off per
// quest, so only this way can "Bobblehead nearby" and "Magazine nearby" be switched separately there. The
// magazine quest carries no script; the main quest's script fills its alias and shows its objective.
// Starts with the game. A Miscellaneous quest.
// Its two aliases are empty reference collections that only the script fills; each objective points at one,
// which puts a marker on every item in it.
var mainQuest = new Quest(Own(0x800), Fallout4Release.Fallout4)
{
    EditorID = "CollectorsGlow_Quest",
    Name = "Collectibles: bobbleheads",
    Data = new QuestData
    {
        Flags = Quest.Flag.StartGameEnabled | Quest.Flag.StartsEnabled | Quest.Flag.RunOnce,
        Priority = 0,
        Type = Quest.TypeEnum.Misc,
    },
};
mainQuest.Objectives.Add(new QuestObjective { Index = 0, Flags = 0, DisplayText = "Bobblehead nearby", Targets = { new QuestObjectiveTarget { AliasID = 0 } } });
AddCollection(mainQuest, 0, "Bobbleheads", AQuestAlias.Flag.Optional, 0);
var magazineQuest = new Quest(Own(0x803), Fallout4Release.Fallout4)
{
    EditorID = "CollectorsGlow_MagazineQuest",
    Name = "Collectibles: magazines",
    Data = new QuestData
    {
        Flags = Quest.Flag.StartGameEnabled | Quest.Flag.StartsEnabled | Quest.Flag.RunOnce,
        Priority = 0,
        Type = Quest.TypeEnum.Misc,
    },
};
magazineQuest.Objectives.Add(new QuestObjective { Index = 0, Flags = 0, DisplayText = "Magazine nearby", Targets = { new QuestObjectiveTarget { AliasID = 0 } } });
AddCollection(magazineQuest, 0, "Magazines", AQuestAlias.Flag.Optional, 0);
mod.Quests.Add(magazineQuest);
mainQuest.VirtualMachineAdapter = new QuestAdapter
{
    Version = 6,
    ObjectFormat = 2,
    ExtraBindDataVersion = 3,
    Scripts =
    {
        new ScriptEntry
        {
            Name = ScriptName,
            Flags = ScriptEntry.Flag.Local,
            Properties =
            {
                Property("FeaturedItem", featuredItem.FormKey),
                Property("BobbleheadKeyword", bobbleheadKeyword.FormKey),
                Property("PerkMagKeyword", perkMagKeyword.FormKey),
                Property("BlockWorkshopInteractionKeyword", blockWorkshop.FormKey),
                Property("IsAshpile", isAshpile.FormKey),
                Property("Shaders", shaders.FormKey),
                Property("Bobbleheads", mainQuest.FormKey, 0),
                Property("MagazineQuest", magazineQuest.FormKey),
                Property("Magazines", magazineQuest.FormKey, 0),
                Property("CorpseQuest", corpseQuest.FormKey),
                Property("Corpses", corpseQuest.FormKey, 0),
                Property("BobbleheadHighlight", bobbleHighlight.FormKey),
                Property("BobbleheadMarker", bobbleMarker.FormKey),
                Property("BobbleheadDistance", bobbleDistance.FormKey),
                Property("BobbleheadColour", bobbleColour.FormKey),
                Property("MagazineHighlight", magHighlight.FormKey),
                Property("MagazineMarker", magMarker.FormKey),
                Property("MagazineDistance", magDistance.FormKey),
                Property("MagazineColour", magColour.FormKey),
                Property("CorpseDistance", corpseDistance.FormKey),
                Property("CorpseColour", corpseColour.FormKey),
                Property("CorpseSeconds", corpseSeconds.FormKey),
                Property("CorpseSkipEmpty", corpseSkipEmpty.FormKey),
                Property("CorpseDistanceUnits", corpseDistanceUnits.FormKey),
            },
        },
    },
};
mod.Quests.Add(mainQuest);

// ---- Write, then read back what was written ----
Directory.CreateDirectory(outFolder);
string outPath = Path.Combine(outFolder, PluginName);
var masters = new[] { ModKey.FromFileName("Fallout4.esm") };
mod.BeginWrite.ToPath(outPath).WithLoadOrder(masters).WithDataFolder(dataFolder).WithExtraIncludedMasters(masters).Write();

using (var written = Fallout4Mod.CreateFromBinaryOverlay(outPath, Fallout4Release.Fallout4))
{
    void Must(bool holds, string what) { if (!holds) throw new InvalidOperationException($"The written plugin: {what}. Stopped."); }
    var records = written.EnumerateMajorRecords().ToList();
    Must(written.ModHeader.Flags.HasFlag(Fallout4ModHeader.HeaderFlag.Small), "is not flagged light");
    Must(written.ModHeader.MasterReferences.Select(m => m.Master.FileName.String).SequenceEqual(["Fallout4.esm"]), "does not have Fallout4.esm as its one master");
    Must(records.All(r => r.FormKey.ModKey == mod.ModKey && r.FormKey.ID is >= 0x800 and <= 0xFFF), "holds a record that is not its own or is outside 000800 to 000FFF");
    Must(records.Count == 3 + 1 + Gradient.Presets.Length + 13, $"holds {records.Count} records, not the 3 quests, 1 list, {Gradient.Presets.Length} shaders and 13 globals");
    Must(written.FormLists[shaders.FormKey].Items.Select(l => l.FormKey).SequenceEqual(Enumerable.Range(0, Gradient.Presets.Length).Select(i => Own(0x810 + (uint)i))), "lists its shaders in another order than the presets");
    Console.WriteLine($"Wrote {outPath}: {records.Count} records, version {version}");
}
return 0;
