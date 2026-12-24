// Reads the building plans of Settler Built Settlements from its plugins: every object a plan's marker switches on, with
// its place and its model. Read only; no record is copied.
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;

namespace SettlerBuiltSettlementsPreview;

public sealed record Plan(string Name, string Plugin, uint Marker)
{
    // The plans of one settlement share a plugin. The order never changes and new plans go at the end: it decides each
    // model's form ID, which a save keeps while a preview is shown. A plugin's odd spelling is its own.
    public static readonly Plan[] All =
    [
        new("AbernathyFarm", "SBS -  LivingAbernathyFarm.esp", 0x161),
        new("Castle", "SBS - FalloutTheBedsCastle.esp", 0x0FC),
        new("CoastalCottage", "SBS - LivingCoastalCottage.esp", 0x1B2),
        new("CountyCrossing", "SBS - LivingCountyCrossing.esp", 0x184),
        new("CroupManor", "SBS - LivingCroupManor.esp", 0x16A),
        new("FinchFarm", "SBS - LivingFinchFarm.esp", 0x219),
        new("Graygarden", "SBS - LivingGraygarden.esp", 0x26B),
        new("HangmansAlley", "SBS - LivingHangmanAlley.esp", 0x1BA),
        new("JamaicaPlain", "SBS - LivingJamaicaPlain.esp", 0x239),
        new("KingsportLighthouse", "SBS - LivingKingsportLighthouse.esp", 0x1B0),
        new("EgretToursMarina", "SBS - LivingMarinaEgretTour.esp", 0x2C2),
        new("NordhagenBeach", "SBS - LivingNordHagenBeach.esp", 0x219),
        new("OberlandStation", "SBS - LivingOberlandStation.esp", 0x284),
        new("OutpostZimonja", "SBS - LivingOutpostZimonja.esp", 0x18D),
        new("SomervillePlace", "SBS - LivingSomervillePlace.esp", 0x27D),
        new("StarlightDriveIn", "SBS - LivingStarlightDrive in.esp", 0x358),
        new("SunshineTidings", "SBS - LivingSunshineTindings.esp", 0x089),
        new("TaffingtonBoathouse", "SBS - LivingTaffington.esp", 0x1B0),
        new("TenpinesBluff", "SBS - LivingTenpinesBluff.esp", 0x18E),
        new("TheSlog", "SBS - LivingTheSlog.esp", 0x155),
        new("SanctuaryRepair", "SBS - PerfektSanctuary.esp", 0x135),
        new("SanctuaryCultivation", "SBS - PerfektSanctuary.esp", 0x1C8),
        new("SanctuaryIndustrialization", "SBS - PerfektSanctuary.esp", 0x1CC),
    ];
}

public sealed class Source(string gameData, IReadOnlyList<string> planFolders)
{
    const string Framework = "SettlerBuiltSettlements.esp";
    static readonly string[] Game = ["Fallout4.esm", "DLCRobot.esm", "DLCworkshop01.esm", "DLCCoast.esm", "DLCworkshop02.esm", "DLCworkshop03.esm", "DLCNukaWorld.esm"];
    static readonly string[] Archives = ["Fallout4 - Meshes.ba2", "Fallout4 - MeshesExtra.ba2", .. Game.Skip(1).Select(g => Path.GetFileNameWithoutExtension(g) + " - Main.ba2")];

    // A file of Settler Built Settlements, from its own folders or, installed there, from the game's Data folder.
    string Find(string file) => planFolders.Reverse().Append(gameData).Select(f => Path.Combine(f, file)).FirstOrDefault(File.Exists)
        ?? throw new FileNotFoundException($"{file} is in none of: {string.Join("; ", planFolders.Append(gameData))}. The build needs Settler Built Settlements with all its plans, and all six DLC. Name its folders with -PlansPath if they are not in the game's Data folder.");

    static IFallout4ModDisposableGetter Open(string path) => Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4Release.Fallout4);

    static IPlacedGetter Must(IPlacedGetter r, bool holds, string what) => holds ? r : throw new InvalidDataException($"{r.FormKey} {what}. Stopped.");

    // {plan: its pieces, in the order of their form IDs}, and for each plugin how many things its plans take
    // away. Anything a plan adds that is not understood here stops the build: a preview without it would mislead.
    public (Dictionary<Plan, List<Piece>> Pieces, Dictionary<string, (int Objects, int Containers, int Actors)> Removed) Read()
    {
        var shared = Game.Select(g => Open(Path.Combine(gameData, g))).Append(Open(Find(Framework))).ToList();
        var known = shared.ToImmutableLinkCache<IFallout4Mod, IFallout4ModGetter>();
        var found = Plan.All.ToDictionary(p => p, _ => new List<Piece>());
        var removed = new Dictionary<string, (int Objects, int Containers, int Actors)>();
        foreach (var group in Plan.All.GroupBy(p => p.Plugin))
        {
            using var mod = Open(Find(group.Key));
            var own = mod.ToImmutableLinkCache();
            var order = mod.ModHeader.MasterReferences.Select(m => m.Master).Append(mod.ModKey).ToList();
            var placed = mod.Worldspaces.Where(w => w.FormKey == FormKey.Factory("00003C:Fallout4.esm"))
                .SelectMany(w => w.EnumerateMajorRecords<IPlacedGetter>()).Select(r => r.FormKey).ToHashSet();
            foreach (var any in mod.EnumerateMajorRecords<IPlacedGetter>().OrderBy(r => order.IndexOf(r.FormKey.ModKey)).ThenBy(r => r.FormKey.ID))
            {
                var parent = any switch { IPlacedObjectGetter o => o.EnableParent, IPlacedNpcGetter n => n.EnableParent, IAPlacedTrapGetter t => t.EnableParent, _ => null };
                if (any.IsDeleted || parent is null) continue;
                if (parent.Reference.FormKey.ModKey != mod.ModKey)
                {
                    Must(any, Game.Contains(parent.Reference.FormKey.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase), $"hangs on {parent.Reference.FormKey}, a marker of another mod");
                    continue;                                       // on a marker of the game: no plan switches it
                }
                var plan = group.FirstOrDefault(p => p.Marker == parent.Reference.FormKey.ID)
                    ?? throw new InvalidDataException($"{any.FormKey} hangs on {parent.Reference.FormKey}, which is not a marker known here: the plans have changed. Stopped.");
                if (parent.Flags.HasFlag(EnableParent.Flag.SetEnableStateToOppositeOfParent))
                {
                    var (objects, containers, actors) = removed.GetValueOrDefault(group.Key);
                    bool container = any is IPlacedObjectGetter p && (own.TryResolve<IContainerGetter>(p.Base.FormKey, out _) || known.TryResolve<IContainerGetter>(p.Base.FormKey, out _));
                    removed[group.Key] = any is IPlacedNpcGetter ? (objects, containers, actors + 1) : (objects + 1, containers + (container ? 1 : 0), actors);
                    continue;
                }
                Must(any, any is IPlacedObjectGetter, "is an actor or a trap that the plan adds");
                var r = (IPlacedObjectGetter)any;
                IMajorRecordGetter? record = own.TryResolve<IMajorRecordGetter>(r.Base.FormKey, out var a) ? a : known.TryResolve<IMajorRecordGetter>(r.Base.FormKey, out var b) ? b : null;
                Must(r, record is not null, $"places {r.Base.FormKey}, which is in no file");
                if (!placed.Contains(r.FormKey) || r.Scale is not null) throw new InvalidDataException($"{r.FormKey} is outside the Commonwealth or resized, which nothing here allows for. Stopped.");
                string model = (record! as IModeledGetter)?.Model?.File ?? throw new InvalidDataException($"{r.FormKey}: {record!.EditorID} has no model. Stopped.");
                found[plan].Add(new(record!.EditorID ?? "", model.ToLowerInvariant(),
                    new(Place.FromAngles(r.Rotation.X, r.Rotation.Y, r.Rotation.Z), new(r.Position.X, r.Position.Y, r.Position.Z))));
            }
        }
        foreach (var (plan, pieces) in found)
            if (pieces.Count == 0) throw new InvalidDataException($"{plan.Plugin} holds nothing for the marker {plan.Marker:X6} of {plan.Name}: the plan has changed. Stopped.");
        shared.ForEach(m => m.Dispose());
        return (found, removed);
    }

    // {model: its shapes}: the game's own copy where the game has one, whatever other mods are installed, else the plans' own.
    public Dictionary<string, List<Mesh>> Models(IEnumerable<string> names)
    {
        var wanted = names.ToHashSet();
        var files = new Dictionary<string, byte[]>();
        foreach (string archive in Archives)
        {
            using var stream = File.OpenRead(Path.Combine(gameData, archive));
            foreach (var (path, bytes) in Ba2.Read(stream, p => p.StartsWith(@"meshes\") && wanted.Contains(p[7..]))) files[path[7..]] = bytes;
        }
        foreach (string name in wanted.Where(n => !files.ContainsKey(n))) files[name] = File.ReadAllBytes(Find(Path.Combine("Meshes", name)));
        return files.AsParallel().ToDictionary(f => f.Key, f => new Nif(f.Value).Meshes());
    }
}
