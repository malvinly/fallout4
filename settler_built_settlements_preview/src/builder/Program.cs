// The builder of Settler Built Settlements Preview. Two commands, run by ..\build.ps1:
//
//   scrub-pex <folder>        takes the build machine's folder, user and computer names out of every compiled script
//                             under the folder (PexHeader.cs)
//   mod <game Data> <folder> simple|detailed [<folder of the plans> ...]
//                             writes "Settler Built Settlements Preview.esp" and Meshes\SettlerBuiltSettlementsPreview\ into the folder: one red
//                             see-through model for each building plan of Settler Built Settlements, drawn with the simple
//                             shapes of Shapes.cs, or with detailed with the models themselves. The files have the same names
//                             either way, and the same plugin places them. The detailed ones are copies of models of the game
//                             and of Settler Built Settlements: never committed and never uploaded to GitHub.
//
// The plugin holds a quest that carries the script, 000800, and a static for each model, 000801 and on in the order of
// Plan.All, with Fallout4.esm as its one master. It is flagged light. Never change that flag or a form ID once the mod is
// released: a save finds the quest by it, and the script fetches the quest by it. No record of the game or of Settler
// Built Settlements is copied or changed.
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using SettlerBuiltSettlementsPreview;

const string PluginName = "Settler Built Settlements Preview.esp";
const string ScriptName = "SettlerBuiltSettlementsPreview:MainScript";
const uint FirstModel = 0x801;
const int Margin = 1500;                // how far past the outermost piece the key still works, in game units (about 21 m)
// What the pages say of the plans, and where every piece of them stands. Another version of the plans stops the build here:
// then read what changed, correct README.md, nexus.bbcode and development.md, and put the new line in.
const string PlansRead = "4195 pieces; 466 objects (13 containers) and 8 actors taken away in 19 settlements; layout 2C630151BE3D2457";
// Simple shapes the build accepts although a twentieth of the model's surface or more has nothing red near it: what they leave
// out is loose boards, blocks, posts and nets.
string[] accepted = [@"\shackmidfloor01foundation02.nif", @"\shackbridge01.nif", @"\vss\prefabs\shackprefab3way01.nif", @"\shackprefabcompletesm01.nif",
    @"\dlc05scaffwatchtowerb.nif", @"\junkwall03.nif", @"\junkwallcorner01a.nif"];
const double Fills = 0.6;               // the least share of its model's box a simple shape may fill, along each side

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
if (args.Length < 4 || args[0] != "mod" || args[3] is not ("simple" or "detailed"))
{
    Console.Error.WriteLine("usage: scrub-pex <folder> | mod <game Data folder> <folder> simple|detailed [<folder of the plans> ...]");
    return 2;
}
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
string dataFolder = args[1], outFolder = args[2];
bool detailed = args[3] == "detailed";
void Must(bool holds, string what) { if (!holds) throw new InvalidOperationException($"{what}. Stopped."); }

// ---- The plans and their models ----
var plansFrom = new Source(dataFolder, args[4..]);
var (pieces, removed) = plansFrom.Read();
string places = string.Join('\n', Plan.All.SelectMany(p => pieces[p]).Select(p => FormattableString.Invariant($"{p.Name} {p.Model} {string.Join(' ', p.Place.Turn.Select(t => (float)t))} {p.Place.Move}")));
string plansRead = $"{pieces.Values.Sum(p => p.Count)} pieces; {removed.Values.Sum(r => r.Objects)} objects ({removed.Values.Sum(r => r.Containers)} containers) and {removed.Values.Sum(r => r.Actors)} actors taken away in {removed.Count} settlements; layout "
    + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(places)))[..16];
Must(plansRead == PlansRead, $"These are not the plans the pages were written from. Read: '{plansRead}'. Expected: '{PlansRead}'");
var models = plansFrom.Models(pieces.Values.SelectMany(p => p).Select(p => p.Model));
var boxes = models.ToDictionary(m => m.Key, m => Place.Box(m.Value.SelectMany(s => s.Points)));
var table = Shapes.Table();
var strangers = models.Keys.Where(m => !table.ContainsKey(m)).Order().ToList();
Must(strangers.Count == 0, $"models.tsv has no shape for {strangers.Count} model(s) of the plans: {string.Join(", ", strangers)}");

static IEnumerable<(Point, Point, Point)> Surface(List<Point> points, List<(int A, int B, int C)> triangles) => triangles.Select(t => (points[t.A], points[t.B], points[t.C]));
var unlike = models.AsParallel().Where(m => !accepted.Any(m.Key.EndsWith))
    .Where(m => Shapes.Make(table[m.Key], boxes[m.Key].Low, boxes[m.Key].High) is var s
        && Likeness.Unlike(Likeness.Cells(Surface(s.Points, s.Triangles)), Likeness.Cells(m.Value.SelectMany(r => Surface(r.Points, r.Triangles)))))
    .Select(m => m.Key).Order().ToList();
Must(unlike.Count == 0, $"{unlike.Count} simple shape(s) stand where the model has nothing, or leave out a large part of it: {string.Join(", ", unlike)}");

var shapes = models.AsParallel().ToDictionary(m => m.Key, m =>
{
    if (!detailed) return Ghost.Make(Shapes.Make(table[m.Key], boxes[m.Key].Low, boxes[m.Key].High));
    var (points, directions, triangles) = (new List<Point>(), new List<Point>(), new List<(int, int, int)>());
    foreach (var s in m.Value)
    {
        int k = points.Count;
        points.AddRange(s.Points);
        directions.AddRange(s.Directions);
        triangles.AddRange(s.Triangles.Select(t => (t.A + k, t.B + k, t.C + k)));
    }
    return Ghost.Make(points, directions, triangles);
});

// ---- The models of the plans ----
string meshFolder = Path.Combine(outFolder, "Meshes", "SettlerBuiltSettlementsPreview");
Directory.CreateDirectory(meshFolder);
var spots = new List<(Plan Plan, Point Middle, double Reach)>();
foreach (var plan in Plan.All)
{
    var own = pieces[plan];
    double Mean(Func<Point, double> side) => Math.Round(own.Sum(p => side(p.Place.Move)) / own.Count);
    Point middle = new(Mean(p => p.X), Mean(p => p.Y), Mean(p => p.Z));
    double Away(Piece p) => Math.Sqrt(Math.Pow(p.Place.Move.X - middle.X, 2) + Math.Pow(p.Place.Move.Y - middle.Y, 2));
    spots.Add((plan, middle, Math.Ceiling(own.Max(Away)) + Margin));
    File.WriteAllBytes(Path.Combine(meshFolder, plan.Name + ".nif"), Ghost.File(plan.Name, own, middle, m => shapes[m]));
}

// ---- The plugin ----
var mod = new Fallout4Mod(ModKey.FromFileName(PluginName), Fallout4Release.Fallout4);
string version = typeof(PexHeader).Assembly.GetName().Version!.ToString(3);
mod.ModHeader.Author = "Malvin Ly";
mod.ModHeader.Description = $"Settler Built Settlements Preview {version}: a key that shows in red what Settler Built Settlements will build. Set up in the Mod Configuration Menu.";
mod.ModHeader.Flags |= Fallout4ModHeader.HeaderFlag.Small;
FormKey Own(uint id) => new(mod.ModKey, id);
for (int i = 0; i < spots.Count; i++)
    mod.Statics.Add(new Static(Own(FirstModel + (uint)i), Fallout4Release.Fallout4)
    {
        EditorID = "SettlerBuiltSettlementsPreview_" + spots[i].Plan.Name,
        // no size of its own, so nothing that goes by an object's bounds finds it
        ObjectBounds = new ObjectBounds(),
        Model = new Model { File = $@"SettlerBuiltSettlementsPreview\{spots[i].Plan.Name}.nif" },
    });

static ScriptObjectProperty Link(string name, FormKey target) =>
    new() { Name = name, Flags = ScriptProperty.Flag.Edited, Object = new FormLink<IFallout4MajorRecordGetter>(target), Alias = -1 };
static ScriptFloatListProperty Numbers(string name, IEnumerable<double> values)
{
    var list = new ScriptFloatListProperty { Name = name, Flags = ScriptProperty.Flag.Edited };
    list.Data.AddRange(values.Select(v => (float)v));
    return list;
}
var ghosts = new ScriptObjectListProperty { Name = "Ghosts", Flags = ScriptProperty.Flag.Edited };
ghosts.Objects.AddRange(spots.Select((_, i) => Link("", Own(FirstModel + (uint)i))));
var plugins = new ScriptStringListProperty { Name = "PlanPlugins", Flags = ScriptProperty.Flag.Edited };
plugins.Data.AddRange(spots.Select(s => s.Plan.Plugin));
var markers = new ScriptIntListProperty { Name = "PlanMarkers", Flags = ScriptProperty.Flag.Edited };
markers.Data.AddRange(spots.Select(s => (int)s.Plan.Marker));

// Starts with the game and only carries the script: no stage, no objective, no alias, so it shows nowhere.
mod.Quests.Add(new Quest(Own(0x800), Fallout4Release.Fallout4)
{
    EditorID = "SettlerBuiltSettlementsPreview_Quest",
    Name = "Settler Built Settlements Preview",
    Data = new QuestData
    {
        Flags = Quest.Flag.StartGameEnabled | Quest.Flag.StartsEnabled | Quest.Flag.RunOnce,
        Priority = 0,
        Type = Quest.TypeEnum.None,
    },
    VirtualMachineAdapter = new QuestAdapter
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
                    Link("Commonwealth", FormKey.Factory("00003C:Fallout4.esm")),
                    ghosts,
                    Numbers("GhostX", spots.Select(s => s.Middle.X)), Numbers("GhostY", spots.Select(s => s.Middle.Y)),
                    Numbers("GhostZ", spots.Select(s => s.Middle.Z)), Numbers("Reach", spots.Select(s => s.Reach)),
                    plugins,
                    markers,
                },
            },
        },
    },
});
string outPath = Path.Combine(outFolder, PluginName);
var masters = new[] { ModKey.FromFileName("Fallout4.esm") };
mod.BeginWrite.ToPath(outPath).WithLoadOrder(masters).WithDataFolder(dataFolder).WithExtraIncludedMasters(masters).Write();

// ---- Read back what was written ----
using (var written = Fallout4Mod.CreateFromBinaryOverlay(outPath, Fallout4Release.Fallout4))
{
    Must(written.ModHeader.Flags.HasFlag(Fallout4ModHeader.HeaderFlag.Small), "The written plugin is not flagged light");
    Must(written.ModHeader.MasterReferences.Select(m => m.Master.FileName.String).SequenceEqual(["Fallout4.esm"]), "The written plugin does not have Fallout4.esm as its one master");
    // The numbers stand here once more on purpose: a released form ID never changes
    var ids = Enumerable.Range(0, Plan.All.Length).Select(i => Own(0x801 + (uint)i)).ToList();
    Must(written.EnumerateMajorRecords().Select(r => r.FormKey).Order(FormKey.AlphabeticalComparer()).SequenceEqual(ids.Append(Own(0x800)).Order(FormKey.AlphabeticalComparer())),
        "The written plugin does not hold exactly the quest and the models");
    Must(written.Quests[Own(0x800)].Data!.Flags.HasFlag(Quest.Flag.StartGameEnabled | Quest.Flag.StartsEnabled | Quest.Flag.RunOnce), "The written quest does not start with the game, once");
    Must(ids.Select(i => written.Statics[i].Model!.File)
        .SequenceEqual(Plan.All.Select(p => $@"SettlerBuiltSettlementsPreview\{p.Name}.nif")), "A model record of the written plugin names another plan's file");
    var script = written.Quests[Own(0x800)].VirtualMachineAdapter!.Scripts.Single();
    T Property<T>(string name) => script.Properties.OfType<T>().Single(p => ((IScriptPropertyGetter)p!).Name == name);
    IReadOnlyList<float> Floats(string name) => Property<IScriptFloatListPropertyGetter>(name).Data;
    Must(script.Name == ScriptName && script.Properties.Count == 8
        && Property<IScriptObjectListPropertyGetter>("Ghosts").Objects.Select(o => o.Object.FormKey).SequenceEqual(ids)
        && Property<IScriptStringListPropertyGetter>("PlanPlugins").Data.SequenceEqual(Plan.All.Select(p => p.Plugin))
        && Property<IScriptIntListPropertyGetter>("PlanMarkers").Data.SequenceEqual(Plan.All.Select(p => (int)p.Marker))
        && Property<IScriptObjectPropertyGetter>("Commonwealth").Object.FormKey == FormKey.Factory("00003C:Fallout4.esm")
        && new[] { "GhostX", "GhostY", "GhostZ", "Reach" }.All(n => Floats(n).Count == Plan.All.Length),
        "The lists of the written plugin's script do not name the models, plugins and markers in the same order");

    // Every piece, from the written model at the place the script gives it, against the game's model at the piece's own place
    double worst = 0, least = 1;
    int faces = 0;
    for (int i = 0; i < Plan.All.Length; i++)
    {
        var plan = Plan.All[i];
        Point at = new(Floats("GhostX")[i], Floats("GhostY")[i], Floats("GhostZ")[i]);
        var nif = new Nif(File.ReadAllBytes(Path.Combine(meshFolder, plan.Name + ".nif")));
        Must(nif.End + 8 == nif.Length && nif.Blocks.All(b => b.Type is "NiNode" or "BSTriShape" or "BSEffectShaderProperty" or "NiAlphaProperty"), $"{plan.Name}: the model holds more than shapes and their look, or a block has the wrong length");
        var meshes = nif.Meshes(effects: true);
        Must(meshes.SelectMany(m => new[] { m.Shader, m.Blend }).Distinct().Count() == 2 * meshes.Count, $"{plan.Name}: shapes share a look");
        Must(meshes.Count == pieces[plan].Count, $"{plan.Name}: {meshes.Count} shapes for {pieces[plan].Count} pieces");
        foreach (var (mesh, piece) in meshes.OrderBy(m => m.Shader).Zip(pieces[plan]))
        {
            Must(mesh.Name == piece.Name, $"{plan.Name}: {mesh.Name} stands where {piece.Name} belongs");
            var (low, high) = boxes[piece.Model];
            Must(detailed || mesh.Triangles.Count == Ghost.Make(Shapes.Make(table[piece.Model], low, high)).Triangles, $"{plan.Name}: {piece.Name} is not drawn with its simple shape");
            if (detailed)
            {
                // Every corner of every triangle, and the way it faces, against the model's own
                var real = models[piece.Model].SelectMany(s => s.Triangles.SelectMany(t => new[] { s.Points[t.A], s.Points[t.B], s.Points[t.C] })).ToList();
                var drawn = mesh.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Select(k => mesh.Points[k]).Select(p => piece.Place.Back(new(p.X + at.X, p.Y + at.Y, p.Z + at.Z))).ToList();
                Must(drawn.Count == real.Count && drawn.Zip(real).All(p => Math.Abs(p.First.X - p.Second.X) < 0.5 && Math.Abs(p.First.Y - p.Second.Y) < 0.5 && Math.Abs(p.First.Z - p.Second.Z) < 0.5),
                    $"{plan.Name}: {piece.Name} is not drawn as {piece.Model}");
                var faced = models[piece.Model].SelectMany(s => s.Triangles.SelectMany(t => new[] { s.Directions[t.A], s.Directions[t.B], s.Directions[t.C] })).Select(v => Place.Turned(piece.Place.Turn, v));
                Must(mesh.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Select(k => mesh.Directions[k]).Zip(faced).All(p => Math.Abs(p.First.X - p.Second.X) < 0.02 && Math.Abs(p.First.Y - p.Second.Y) < 0.02 && Math.Abs(p.First.Z - p.Second.Z) < 0.02),
                    $"{plan.Name}: {piece.Name} does not face as {piece.Model} does");
            }
            var (l, h) = Place.Box(mesh.Points.Select(p => piece.Place.Back(new(p.X + at.X, p.Y + at.Y, p.Z + at.Z))));
            foreach (var (a, b, c, d) in new[] { (low.X, high.X, l.X, h.X), (low.Y, high.Y, l.Y, h.Y), (low.Z, high.Z, l.Z, h.Z) })
            {
                double end = Math.Max(b, a + 1);                    // a simple shape is at least 1 unit thick
                worst = Math.Max(worst, detailed ? Math.Max(Math.Abs(a - c), Math.Abs(b - d)) : Math.Max(a - c, d - end));
                least = Math.Min(least, (d - c) / (end - a));
                Must(worst < 0.5 && (detailed || least >= Fills), $"{plan.Name}: {piece.Name} ({piece.Model}) is out of place by {worst:0.###} units or fills only {least:0.##} of its model's box");
            }
            // the script shows the plan whose middle is nearest of those in reach
            var near = Enumerable.Range(0, Plan.All.Length).Select(k => (k, Away: Math.Sqrt(Math.Pow(piece.Place.Move.X - Floats("GhostX")[k], 2) + Math.Pow(piece.Place.Move.Y - Floats("GhostY")[k], 2))))
                .Where(k => k.Away < Floats("Reach")[k.k]).OrderBy(k => k.Away).ToList();
            Must(near.Count > 0 && Plan.All[near[0].k].Plugin == plan.Plugin, $"{plan.Name}: at {piece.Name} the key would not show this settlement");
            faces += mesh.Triangles.Count;
        }
    }
    Console.WriteLine($"Wrote {PluginName}, version {version}, and {Plan.All.Length} models: {pieces.Values.Sum(p => p.Count)} pieces of {models.Count} models, {faces} triangles");
    Console.WriteLine($"The plans: {plansRead}");
    Console.WriteLine(detailed ? $"Every piece is the model itself, in its place to {worst:0.###} units. These models are copies: never on GitHub."
        : $"Every shape is a simple one, stays within {Math.Max(worst, 0):0.###} units of its model's box and fills at least {least:0.##} of it along each side");
}
return 0;
