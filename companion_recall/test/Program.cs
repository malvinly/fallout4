// Tests of what runs without the game. Prints "<n> checks, 0 failed" and ends with exit code 0, or names each
// failed check and ends with 1. The number of checks is pinned at the end: change it with the tests.
using CompanionRecall;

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

// ---- The hand-written links between the builder, the script and the MCM page ----
// Read as text from the source folder: a name or an ID written in two files has to be the same in both.
static string Here([System.Runtime.CompilerServices.CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
string src = Path.Combine(Here(), "..", "src");
string builder = File.ReadAllText(Path.Combine(src, "builder", "Program.cs"));
string script = File.ReadAllText(Path.Combine(src, "scripts", "CompanionRecall", "MainScript.psc"));
using var page = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(src, "mcm", "config.json")));
using var keys = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(src, "mcm", "keybinds.json")));
List<string> Matches(string text, string pattern) =>
    System.Text.RegularExpressions.Regex.Matches(text, pattern).Select(m => m.Groups[1].Value).ToList();

var scriptProperties = Matches(script, @"(?m)^\s*\w+ Property (\w+) Auto Const Mandatory");
var pluginProperties = Matches(builder, @"(?m)^\s+Property\(""(\w+)""");
Check(scriptProperties.Count == 4 && scriptProperties.Order().SequenceEqual(pluginProperties.Order()),
    "the plugin fills exactly the script's 4 properties, by the same names");
var scriptNames = Matches(script, @"(?m)^Scriptname (\S+)");
Check(scriptNames.Count == 1 && Matches(builder, "const string ScriptName = \"([^\"]+)\"").SequenceEqual(scriptNames),
    "the plugin names the script by its own name");
Check(page.RootElement.GetProperty("pluginRequirements")[0].GetString() == "CompanionRecall.esp"
    && builder.Contains("const string PluginName = \"CompanionRecall.esp\"") && script.Contains("\"CompanionRecall.esp\""),
    "the page, the builder and the script name the same plugin file");
Check(page.RootElement.GetProperty("modName").GetString() == keys.RootElement.GetProperty("modName").GetString(),
    "the page and the key file name the same mod");
var key = keys.RootElement.GetProperty("keybinds")[0];
Check(keys.RootElement.GetProperty("keybinds").GetArrayLength() == 1, "one key");
Check(key.GetProperty("action").GetProperty("script").GetString() == Matches(script, @"(?m)^Scriptname (\S+)")[0]
    && script.Contains("Function " + key.GetProperty("action").GetProperty("function").GetString() + "() Global"),
    "the key calls a global function the script has");
Check(page.RootElement.GetProperty("content").EnumerateArray().Any(c => c.TryGetProperty("type", out var t) && t.GetString() == "hotkey" && c.GetProperty("id").GetString() == key.GetProperty("id").GetString()),
    "the page's hotkey is the key of keybinds.json");
var questIds = Matches(builder, @"var mainQuest = new Quest\(Own\(0x([0-9A-Fa-f]+)\)");
Check(questIds.Count == 1 && Matches(script, @"GetFormFromFile\(0x0*([0-9A-Fa-f]+),").SequenceEqual(questIds),
    "the script fetches the quest by the form ID the builder gives it");

// ---- What the script looks up by file name: the names and IDs as they were read ----
// A slip of the hand in one of these would send the key to another record, or to none.
bool Holds(string line) => script.Contains(line + " AutoReadOnly");
Check(Holds("String Property DanielPlugin = \"otm06_remnantcompanion.esm\"") && Holds("Int Property DanielQuestID = 0x00AA82"),
    "Daniel's plugin and follower quest");
Check(Holds("String Property HeatherPlugin = \"llamaCompanionHeatherv2.esp\""), "Heather's plugin");
Check(Holds("Int Property HeatherTransponderID = 0x04F2AE") && Holds("Int Property HeatherHiredFactionID = 0x0357EA")
    && Holds("Int Property HeatherDismissStateID = 0xB30B67") && Holds("Int Property HeatherActorID = 0x00D157"),
    "Heather's transponder, hired faction, dismiss state and actor");
Check(Holds("Float Property HeatherWaitSeconds = 5.0") && Holds("Float Property HeatherTakenSeconds = 1.0"),
    "the waits for her transponder are 1 second to see it go and 5 seconds to see it back");
Check(Holds("Float Property BusySeconds = 30.0"), "a recall blocks the key for 30 seconds at most");

// ---- The script's guards, read as text ----
// These cannot show that the script works. They fail when a guard is taken out, commented out, moved behind what
// it guards, loses its Return, or has its condition changed; they do not catch a change that keeps these lines.
// Comments are cut off first (no text of the script holds a semicolon).
string code = string.Join("\n", script.Split('\n').Select(line => line.Split(';')[0].TrimEnd()));
string Body(string function)
{
    int start = code.IndexOf("Function " + function + "(", StringComparison.Ordinal);
    return code[start..code.IndexOf("EndFunction", start, StringComparison.Ordinal)];
}
string heather = Body("RecallHeather"), recall = Body("Recall"), all = Body("RecallCompanions");
// where a guard stands: the condition as its own line, directly followed by Return and EndIf; -1 without that
int Guard(string body, string condition) => body.IndexOf("\tIf " + condition + "\n\t\tReturn\n\tEndIf\n", StringComparison.Ordinal);
int At(string body, string text) => body.IndexOf(text, StringComparison.Ordinal);
int Count(string body, string text) => body.Split(text).Length - 1;

int use = At(heather, "\tplayer.EquipItem(transponder, False, True)\n");
Check(use > 0 && Count(code, ".EquipItem(") == 1, "the script uses an item in one place, the transponder, silently");
Check(Guard(heather, "carried < 1") is > 0 and var none && none < use
    && At(heather, "Int carried = player.GetItemCount(transponder)\n") is > 0 and var counted && counted < none,
    "none carried, no use: the count is read and tested before the use");
Check(Guard(heather, "heather.IsDead() || heather.IsDisabled() || !heather.IsInFaction(hired) || dismissState.GetValue() == 2.0") is > 0 and var state && state < use,
    "a Heather who is dead, disabled, not hired or assigned to a settlement is left before the use");
int firstFetch = At(heather, "Game.GetFormFromFile(");
Check(Guard(heather, "!Game.IsPluginInstalled(HeatherPlugin)") is > 0 and var installed && installed < firstFetch,
    "without her plugin nothing is fetched");
Check(Guard(heather, "transponder == None || hired == None || dismissState == None || heather == None") is > 0 and var found && found < use,
    "with a record missing or of another kind the function ends before the use");
Check(new[] { ("Potion transponder", "HeatherTransponderID", "Potion"), ("Faction hired", "HeatherHiredFactionID", "Faction"),
        ("GlobalVariable dismissState", "HeatherDismissStateID", "GlobalVariable"), ("Actor heather", "HeatherActorID", "Actor") }
    .All(f => Count(heather, $"\t{f.Item1} = Game.GetFormFromFile({f.Item2}, HeatherPlugin) as {f.Item3}\n") == 1)
    && Count(heather, "GetFormFromFile(") == 4,
    "each of her four records is fetched by its own ID from her file and cast to its kind");
var heatherCalls = Matches(heather, @"\bheather\.(\w+)\(").Distinct().Order().ToList();
var playerCalls = Matches(heather, @"\bplayer\.(\w+)\(").Distinct().Order().ToList();
Check(heatherCalls.SequenceEqual(["IsDead", "IsDisabled", "IsInFaction"]) && playerCalls.SequenceEqual(["EquipItem", "GetItemCount"])
    && Matches(heather, @"\b(?:transponder|hired)\.(\w+)\(").Count == 0 && Matches(heather, @"\bdismissState\.(\w+)\(").SequenceEqual(["GetValue"]),
    "Heather is only asked three things and the player's inventory only counted and used: nothing else is called on either");
Check(At(heather, "\tWhile player.GetItemCount(transponder) >= carried && waited < HeatherTakenSeconds\n") is var gone && gone > use
    && At(heather, "\tWhile player.GetItemCount(transponder) < carried && waited < HeatherWaitSeconds\n") is var back && back > gone
    && Count(heather, "\t\twaited += HeatherWaitStep\n") == 2 && Count(heather, "\t\tUtility.Wait(HeatherWaitStep)\n") == 2,
    "after the use the key waits for the item to go and then to come back, each wait counted against its limit");
Check(Count(heather, "Return") == 4, "RecallHeather ends early in four places, the four guards");

Check(Guard(recall, "follower == None || follower.IsDead() || follower.IsDisabled() || !follower.IsPlayerTeammate()") is > 0 and var team
    && At(recall, "\tfollower.SetValue(FollowerState, follow)\n") is var follow && follow > team
    && At(recall, "\tfollower.MoveTo(player)\n") is var move && move > follow
    && At(recall, "\tfollower.EvaluatePackage(True)\n") > move && Count(recall, "Return") == 1,
    "only a living, enabled teammate is told to follow, moved and made to pick its package, in that order");

int clock = At(all, "\tFloat limit = BusySeconds\n\tFloat now = Utility.GetCurrentRealTime()\n");
int test = Guard(all, "startedAt >= 0.0 && now >= startedAt && now - startedAt < limit");
int set = At(all, "\tstartedAt = now\n");
Check(clock > 0 && test > clock && set > test && !all[(test + 4)..set].Contains('('),
    "the limit and the clock are read first, then the mark is tested and set with no call between");
Check(Count(all, "Return") == 1 && all.TrimEnd().EndsWith("\tstartedAt = -1.0") && Count(code, "startedAt = ") == 3,
    "a recall has one way out before its end, the test of the mark, and clears the mark as its last step");
Check(At(all, "\tIf Game.IsPluginInstalled(DanielPlugin)\n") is > 0 and var daniel && daniel < At(all, "GetFormFromFile(DanielQuestID, DanielPlugin) as Quest")
    && Count(all, "GetFormFromFile(") == 1,
    "Daniel's quest is fetched from his file only when his plugin is installed");
Check(At(all, "\tRecall(Companion.GetActorReference(), player, follow)\n") > set && At(all, "\tRecall(DogmeatCompanion.GetActorReference(), player, follow)\n") > set
    && At(all, "\t\t\t\tRecall(danielAlias.GetActorReference(), player, follow)\n") > set
    && At(all, "\tRecallHeather(player)\n") > At(all, "Recall(danielAlias"),
    "the companion, Dogmeat and Daniel are recalled, and Heather's transponder is used last");

const int Expected = 41;
if (checks != Expected) { failed++; Console.WriteLine($"FAILED: {checks} checks ran, {Expected} are pinned"); }
Console.WriteLine($"{checks} checks, {failed} failed");
return failed == 0 ? 0 : 1;
