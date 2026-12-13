// The builder of Companion Recall. Two commands, run by ..\build.ps1:
//
//   scrub-pex <folder>            takes the build machine's folder, user and computer names out of every
//                                 compiled script under the folder (PexHeader.cs)
//   plugin <game Data> <folder>   writes CompanionRecall.esp into the folder
//
// The plugin holds one record, a quest of its own that carries the script, with Fallout4.esm as its one master,
// and is flagged light: its form ID, 000800, is in the range a light plugin may use. Never change that flag or
// the form ID once the mod is released: a save finds the quest by it, and the script fetches the quest by it.
//
// No base-game record is copied or changed. Four are pointed at, and the build stops when Fallout4.esm no
// longer holds them as read on 1.11.240, so a person looks again.
using CompanionRecall;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

const string PluginName = "CompanionRecall.esp";
const string ScriptName = "CompanionRecall:MainScript";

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
    Console.Error.WriteLine("usage: scrub-pex <folder> | plugin <game Data folder> <folder>");
    return 2;
}
string dataFolder = args[1], outFolder = args[2];

using var vanilla = Fallout4Mod.CreateFromBinaryOverlay(Path.Combine(dataFolder, "Fallout4.esm"), Fallout4Release.Fallout4);
var mod = new Fallout4Mod(ModKey.FromFileName(PluginName), Fallout4Release.Fallout4);
string version = typeof(PexHeader).Assembly.GetName().Version!.ToString(3);
mod.ModHeader.Author = "Malvin Ly";
mod.ModHeader.Description = $"Companion Recall {version}: a key that brings your followers to you. Set up in the Mod Configuration Menu.";
mod.ModHeader.Flags |= Fallout4ModHeader.HeaderFlag.Small;

static FormKey Vanilla(string id) => FormKey.Factory($"{id}:Fallout4.esm");
FormKey Own(uint id) => new(mod.ModKey, id);
T Named<T>(T record, string editorId) where T : IMajorRecordGetter =>
    record.EditorID == editorId ? record
        : throw new InvalidOperationException($"{record.FormKey} is {record.EditorID}, expected {editorId}. Stopped.");

// ---- The base-game records the script points at ----
var followers = Named(vanilla.Quests[Vanilla("0289E4")], "Followers");
var followerState = Named(vanilla.ActorValueInformation[Vanilla("000344")], "FollowerState");
var follow = Named(vanilla.Globals[Vanilla("02A106")], "iFollower_Com_Follow");
// The two aliases are pointed at by number, so each has to be the alias of that name
void AliasNamed(uint id, string name)
{
    var found = followers.Aliases?.OfType<IQuestReferenceAliasGetter>().Where(a => a.ID == id).Select(a => a.Name).ToList() ?? [];
    if (found.Count != 1 || found[0] != name)
        throw new InvalidOperationException($"Followers: alias {id} is {string.Join(", ", found)}, expected {name} as read on 1.11.240. Stopped: read the quest again.");
}
AliasNamed(0, "Companion");
AliasNamed(5, "DogmeatCompanion");

static ScriptObjectProperty Property(string name, FormKey target, short alias = -1) =>
    new() { Name = name, Flags = ScriptProperty.Flag.Edited, Object = new FormLink<IFallout4MajorRecordGetter>(target), Alias = alias };

// ---- 000800: the quest ----
// Starts with the game and only carries the script: no stage, no objective, no alias, so it shows nowhere.
var mainQuest = new Quest(Own(0x800), Fallout4Release.Fallout4)
{
    EditorID = "CompanionRecall_Quest",
    Name = "Companion Recall",
    Data = new QuestData
    {
        Flags = Quest.Flag.StartGameEnabled | Quest.Flag.StartsEnabled | Quest.Flag.RunOnce,
        Priority = 0,
        Type = Quest.TypeEnum.None,
    },
};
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
                Property("Companion", followers.FormKey, 0),
                Property("DogmeatCompanion", followers.FormKey, 5),
                Property("FollowerState", followerState.FormKey),
                Property("iFollower_Com_Follow", follow.FormKey),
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
    Must(records.Count == 1 && records[0].FormKey == Own(0x800), $"holds {records.Count} records, not the one quest 000800");
    var script = written.Quests[Own(0x800)].VirtualMachineAdapter?.Scripts.SingleOrDefault();
    Must(script?.Name == ScriptName, "its quest does not carry the one script");
    var links = script!.Properties.OfType<IScriptObjectPropertyGetter>().ToDictionary(p => p.Name, p => (p.Object.FormKey, p.Alias));
    Must(links.Count == 4
        && links["Companion"] == (followers.FormKey, (short)0)
        && links["DogmeatCompanion"] == (followers.FormKey, (short)5)
        && links["FollowerState"] == (followerState.FormKey, (short)-1)
        && links["iFollower_Com_Follow"] == (follow.FormKey, (short)-1),
        "its script's four properties do not point at the Followers quest's aliases 0 and 5, FollowerState and iFollower_Com_Follow");
    Console.WriteLine($"Wrote {outPath}: {records.Count} record, version {version}");
}
return 0;
