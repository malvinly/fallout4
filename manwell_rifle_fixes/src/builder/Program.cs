// The builder of Manwell Rifle Fixes. Three commands, run by ..\build.ps1:
//
//   meshes <the Creation's archive> <folder>   writes the three fixed meshes under the folder (Nif.cs), each made
//                                              from the archive's own file, and reads each back
//   archive <our archive> <folder>             checks that the packed archive holds exactly the files under the
//                                              folder, at their paths and byte for byte
//   plugin <game Data> <folder>                writes Manwell Rifle Fixes.esp into the folder and reads it back
//
// The plugin holds 14 records and none of its own: each is the copy in the Creation Club's Manwell Rifle Set
// (ccSBJFO4002_ManwellRifle.esl) with its fix or two. Its masters are Fallout4.esm and the Creation, and it is flagged
// light. Every fix first checks the value it replaces, so the build stops when the Creation has changed and a
// person looks again. No mesh is in this repository: they are the Creation's files, and the build makes the
// fixed ones on the machine that has them.
using ManwellRifleFixes;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Environments;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using FloatFn = Mutagen.Bethesda.Fallout4.ObjectModProperty.FloatFunctionType;
using LinkFn = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType;
using P = Mutagen.Bethesda.Fallout4.Weapon.Property;

const string PluginName = "Manwell Rifle Fixes.esp";
const string CreationName = "ccSBJFO4002_ManwellRifle.esl";
const string MeshFolder = @"Meshes\CreationClub\ccSBJFO4002\ManwellRifle\";

static InvalidOperationException Stop(string what) => new(what + " Stopped: the Creation is not as it was read.");

if (args.Length == 3 && args[0] == "meshes")
{
    var files = new Ba2(File.ReadAllBytes(args[1]));
    byte[] Read(string name) => files.Holds(MeshFolder + name) ? files.Read(MeshFolder + name)
        : throw Stop($"{args[1]} holds no {MeshFolder}{name}.");
    void Write(string name, byte[] bytes)
    {
        string path = Path.Combine(args[2], MeshFolder + name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        Console.WriteLine($"Wrote {MeshFolder}{name} ({bytes.Length} bytes)");
    }

    // 1. The Carbine's Full Stock names Stock_1.nif, which is a copy of the short stock. The archive's Stock.nif
    //    is the full stock and no record names it: it is written under the name the record uses, byte for byte.
    byte[] fullStock = Read("Stock.nif");
    if (new Nif(fullStock).NameOf(0) != "StandardStock0") throw Stop("Stock.nif is not the full stock.");
    if (new Nif(Read("Stock_1.nif")).NameOf(0) != "ShortStock") throw Stop("Stock_1.nif is no longer the short stock.");
    Write("Stock_1.nif", fullStock);
    if (!File.ReadAllBytes(Path.Combine(args[2], MeshFolder + "Stock_1.nif")).SequenceEqual(fullStock)) throw Stop("Stock_1.nif was not written as Stock.nif.");

    // 2. The Rifle's Short Ported Barrel calls its scope point P-Scope001, so no scope finds it. The Rifle's
    //    other six barrels call it P-Scope.
    var ported = new Nif(Read(@"ManwellRifleVersion\BarrelFlutedShortRifle_1.nif"));
    ported.RenameConnectPoint("P-Scope001", "P-Scope");
    Write(@"ManwellRifleVersion\BarrelFlutedShortRifle_1.nif", ported.Write());
    var portedPoints = new Nif(File.ReadAllBytes(Path.Combine(args[2], MeshFolder + @"ManwellRifleVersion\BarrelFlutedShortRifle_1.nif"))).ConnectPoints();
    if (portedPoints.Count(p => p == "P-Scope") != 1 || portedPoints.Contains("P-Scope001")) throw Stop("The written Short Ported Barrel does not hold P-Scope once.");

    // 3. The Rifle's Medium Barrel holds its built-in stock at height -5.366; the other six barrels at -5.638.
    //    It gets the Short Barrel's value, bit for bit.
    const string StockShape = "ImprovedMarksmanStock1:0";
    float height = new Nif(Read(@"ManwellRifleVersion\BarrelShortRifle_1.nif")).ShapeHeight(StockShape);
    if (!(MathF.Abs(height + 5.638f) <= 0.001f)) throw Stop($"The Short Barrel's stock is at height {height}, not -5.638.");
    var medium = new Nif(Read(@"ManwellRifleVersion\BarrelMediumRifle_1.nif"));
    if (!(MathF.Abs(medium.ShapeHeight(StockShape) + 5.366f) <= 0.001f))
        throw Stop($"The Medium Barrel's stock is at height {medium.ShapeHeight(StockShape)}, not -5.366.");
    medium.SetShapeHeight(StockShape, height);
    Write(@"ManwellRifleVersion\BarrelMediumRifle_1.nif", medium.Write());
    float written = new Nif(File.ReadAllBytes(Path.Combine(args[2], MeshFolder + @"ManwellRifleVersion\BarrelMediumRifle_1.nif"))).ShapeHeight(StockShape);
    if (BitConverter.SingleToInt32Bits(written) != BitConverter.SingleToInt32Bits(height)) throw Stop("The written Medium Barrel's stock is not at the Short Barrel's height.");
    return 0;
}
if (args.Length == 3 && args[0] == "archive")
{
    // The game finds a mesh by its path in the archive: a wrong root would leave the Creation's meshes in use
    // and nothing would say so.
    var archive = new Ba2(File.ReadAllBytes(args[1]));
    var packed = archive.Paths.ToDictionary(path => path, archive.Read, StringComparer.OrdinalIgnoreCase);
    var staged = Directory.GetFiles(args[2], "*", SearchOption.AllDirectories)
        .ToDictionary(f => Path.GetRelativePath(args[2], f), File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);
    if (staged.Count != 3 || !staged.Keys.All(k => k.StartsWith(MeshFolder, StringComparison.OrdinalIgnoreCase)))
        throw new InvalidOperationException($"{args[2]} does not hold exactly the three meshes under {MeshFolder}. Stopped.");
    var wrong = staged.Where(f => !packed.TryGetValue(f.Key, out var bytes) || !bytes.SequenceEqual(f.Value)).Select(f => f.Key).ToList();
    if (packed.Count != staged.Count || wrong.Count != 0)
        throw new InvalidOperationException($"{args[1]} does not hold exactly the three meshes, each at its path and byte for byte. Missing or different: {string.Join(", ", wrong)}. It holds: {string.Join(", ", packed.Select(f => $"{f.Key} ({f.Value.Length} bytes)"))}. Stopped.");
    Console.WriteLine($"{Path.GetFileName(args[1])} holds the three meshes at their paths, byte for byte");
    return 0;
}
if (args.Length != 3 || args[0] != "plugin")
{
    Console.Error.WriteLine("usage: meshes <the Creation's archive> <folder> | archive <our archive> <folder> | plugin <game Data folder> <folder>");
    return 2;
}
string dataFolder = args[1], outFolder = args[2];

var vanillaKey = ModKey.FromFileName("Fallout4.esm");
var creationKey = ModKey.FromFileName(CreationName);
// The Creation keeps its names in string tables; they are read in English and written into the plugin.
using var env = GameEnvironment.Typical.Builder<IFallout4Mod, IFallout4ModGetter>(GameRelease.Fallout4)
    .WithTargetDataFolder(dataFolder)
    .WithLoadOrder(vanillaKey, creationKey)
    .Build();
var creation = env.LoadOrder[creationKey].Mod ?? throw new InvalidOperationException($"There is no {CreationName} in {dataFolder}.");

FormKey Own(uint id) => new(creationKey, id);
FormKey Vanilla(uint id) => new(vanillaKey, id);
void Expect<T>(FormKey key, string editorId) where T : class, IMajorRecordGetter
{
    if (!env.LinkCache.TryResolve<T>(key, out var record) || record.EditorID != editorId)
        throw Stop($"{key} is not the {typeof(T).Name} {editorId}.");
}
var ammoList44 = Vanilla(0x0DB29E);
var ammoListHuntingRifle = Vanilla(0x0FF424);
var paintKeyword = Vanilla(0x24A0D7);
var largeMagKeyword = Vanilla(0x03F89B);
var hunterSwap = Own(0x0009A3);
Expect<ILeveledItemGetter>(ammoList44, "LL_Ammo_44");
Expect<ILeveledItemGetter>(ammoListHuntingRifle, "LL_Ammo_HuntingRifle");
Expect<IKeywordGetter>(paintKeyword, "ma_WeaponMaterialSwaps");
Expect<IKeywordGetter>(largeMagKeyword, "AnimsLargeMag");
Expect<IMaterialSwapGetter>(hunterSwap, "ccSBJFO4002_HunterSKINSWAP");

var mod = new Fallout4Mod(ModKey.FromFileName(PluginName), Fallout4Release.Fallout4);
string version = typeof(Stock).Assembly.GetName().Version!.ToString(3);
mod.ModHeader.Author = "Malvin Ly";
mod.ModHeader.Description = $"Manwell Rifle Fixes {version}: bug fixes for the Manwell Rifle and Manwell Carbine of " +
    "the Creation Club's Manwell Rifle Set. Fixes only: no new parts and no recipes.";
mod.ModHeader.Flags |= Fallout4ModHeader.HeaderFlag.Small;

Weapon Gun(uint id, string editorId)
{
    var source = creation.Weapons[Own(id)];
    if (source.EditorID != editorId) throw Stop($"{Own(id)} is {source.EditorID}, not {editorId}.");
    return mod.Weapons.GetOrAddAsOverride(source);
}
WeaponModification Part(uint id, string editorId)
{
    var source = creation.ObjectModifications[Own(id)];
    if (source.EditorID != editorId) throw Stop($"{Own(id)} is {source.EditorID}, not {editorId}.");
    return (WeaponModification)mod.ObjectModifications.GetOrAddAsOverride(source);
}
T Only<T>(WeaponModification part, Func<T, bool> match, string what) where T : AObjectModProperty<P>
{
    var hits = part.Properties.OfType<T>().Where(match).ToList();
    return hits.Count == 1 ? hits[0] : throw Stop($"{part.EditorID} has {hits.Count} entries for {what}, not one.");
}

// ---- Both guns: the ammo an NPC is given. The Rifle: a paint keyword without a paint slot ----
const uint RifleId = 0x00094B, CarbineId = 0x000FC2;
foreach (var (id, editorId) in new[] { (RifleId, "ccSBJFO4002_ManwellRifle"), (CarbineId, "ccSBJFO4002_ManwellCarbine") })
{
    var gun = Gun(id, editorId);
    // Both fire .308 and name the .44 list. The Hunting Rifle's list holds .308.
    if (gun.NpcAddAmmoList.FormKeyNullable != ammoList44) throw Stop($"{editorId}: the NPC ammo list is {gun.NpcAddAmmoList.FormKeyNullable}.");
    gun.NpcAddAmmoList.SetTo(ammoListHuntingRifle);
    if (id == RifleId && gun.Keywords!.RemoveAll(k => k.FormKey == paintKeyword) != 1)
        throw Stop($"{editorId} does not carry ma_WeaponMaterialSwaps once.");
}

// ---- The Rifle's seven barrels: the handling of the stock built into them ----
// The Rifle has no stock slot. Its stock is a shape in each barrel's mesh, named for a marksman's stock, so no
// stock's values ever reach the gun. Each barrel takes over those of the Creation's own Marksman's Stock.
var marksman = (IWeaponModificationGetter)creation.ObjectModifications[Own(0x000856)];
if (marksman.EditorID != "ccSBJFO4002_mod_ManwellCarbine_Grip_StockMarksmans") throw Stop($"000856 is {marksman.EditorID}.");
var handling = Stock.Handling.Select(h => (Property: Enum.Parse<P>(h.Property), h.Value)).ToList();
foreach (var (property, value) in handling)
{
    var entries = marksman.Properties.Where(x => x.Property == property).ToList();
    if (entries.Count != 1 || entries[0] is not IObjectModFloatPropertyGetter<P> entry
        || entry.FunctionType != FloatFn.MultAndAdd || entry.Value != value || entry.Value2 != 0)
        throw Stop($"The Marksman's Stock does not hold {property} once as a share of {value}.");
}
// A barrel gets what it lacks in the order the stock holds it
handling = [.. handling.OrderBy(h => marksman.Properties.Select(x => x.Property).ToList().IndexOf(h.Property))];
foreach (var shipped in Stock.Barrels)
{
    var barrel = Part(shipped.Id, shipped.EditorId);
    foreach (var (property, value) in handling)
    {
        var own = barrel.Properties.Where(x => x.Property == property).ToList();
        // What the barrel holds for this property is what was read, or the stock is not added: a Creation
        // that had gained these values by itself would otherwise get them twice.
        float? before = Stock.Before(shipped, property.ToString());
        if (own.Count != (before is null ? 0 : 1) || (own.Count == 1 && (own[0] as ObjectModFloatProperty<P>)?.Value != before))
            throw Stop($"{barrel.EditorID} does not hold {property} as read ({before?.ToString() ?? "none"}).");
        if (own.Count == 0)
        {
            barrel.Properties.Add((AObjectModProperty<P>)marksman.Properties.Single(x => x.Property == property).DeepCopy());
            continue;
        }
        if (own.Count != 1 || own[0] is not ObjectModFloatProperty<P> entry || entry.FunctionType != FloatFn.MultAndAdd || entry.Value2 != 0)
            throw Stop($"{barrel.EditorID} does not hold {property} once as a share.");
        entry.Value = Stock.Combined(entry.Value, value);
    }
}

// ---- The Lucky Marksman's Stock: two stray entries out, the Lucky Carbine's finish in ----
{
    var lucky = Part(0x000996, "ccSBJFO4002_mod_ManwellCarbine_Grip_StockLegendary");
    // An unnamed property (number 5) at a share of 4, and the damage beyond range set as a whole number where
    // the game keeps a fraction. No other weapon part has either; the stock's description names neither.
    var unnamed = Only<ObjectModFloatProperty<P>>(lucky, x => (int)x.Property == 5, "property 5");
    if (unnamed.FunctionType != FloatFn.MultAndAdd || unnamed.Value != 4f || unnamed.Value2 != 0) throw Stop($"{lucky.EditorID}: property 5 has changed.");
    var beyondRange = Only<ObjectModIntProperty<P>>(lucky, x => x.Property == P.OutOfRangeDamageMult, "OutOfRangeDamageMult");
    if (beyondRange.FunctionType != FloatFn.Add || beyondRange.Value != 2 || beyondRange.Value2 != 1) throw Stop($"{lucky.EditorID}: OutOfRangeDamageMult has changed.");
    if (lucky.Properties.Count(x => x.Property == P.OutOfRangeDamageMult || (int)x.Property == 5) != 2) throw Stop($"{lucky.EditorID} has more range entries than the two.");
    lucky.Properties.Remove(unnamed);
    lucky.Properties.Remove(beyondRange);

    // The Creation's Hunter Skin is the finish made for the Lucky Carbine: a part of its own that nothing ever
    // attaches. Its one entry, the material swap, goes on the stock the quest's Carbine comes with.
    if (lucky.Properties.Any(x => x.Property == P.MaterialSwaps)) throw Stop($"{lucky.EditorID} already has a material swap.");
    var skin = (IWeaponModificationGetter)creation.ObjectModifications[Own(0x0009A2)];
    var swaps = skin.Properties.OfType<IObjectModFormLinkIntPropertyGetter<P>>().Where(x => x.Property == P.MaterialSwaps).ToList();
    if (skin.EditorID != "ccSBJFO4002_mod_ManwellRifle_Skin_HunterSPECIAL" || skin.Properties.Count != 1 || swaps.Count != 1
        || swaps[0].Record.FormKey != hunterSwap || swaps[0].FunctionType != LinkFn.Add)
        throw Stop("The Hunter Skin no longer holds just its material swap.");
    lucky.Properties.Add((AObjectModProperty<P>)swaps[0].DeepCopy());
}

// ---- Both standard receivers fire two projectiles; the guns' own records and the other 24 receivers say one ----
uint[] receiverIds = [0x00097E, 0x000FBF];
string[] receivers = ["ccSBJFO4002_mod_ManwellRifle_Receiver_Standard", "ccSBJFO4002_mod_ManwellCarbine_Receiver_Standard"];
for (int i = 0; i < receivers.Length; i++)
{
    var receiver = Part(receiverIds[i], receivers[i]);
    var projectiles = Only<ObjectModIntProperty<P>>(receiver, x => x.Property == P.NumProjectiles, "NumProjectiles");
    if (projectiles.FunctionType != FloatFn.Set || projectiles.Value != 2) throw Stop($"{receiver.EditorID}: NumProjectiles has changed.");
    receiver.Properties.Remove(projectiles);
}

// ---- Both drum magazines: the reload keyword the base game's drum magazines add ----
uint[] drumIds = [0x00098F, 0x000858];
string[] drums = ["ccSBJFO4002_mod_ManwellRifle_Mag_Drum", "ccSBJFO4002_mod_ManwellCarbine_Mag_Drum"];
for (int i = 0; i < drums.Length; i++)
{
    var drum = Part(drumIds[i], drums[i]);
    var keywords = drum.Properties.OfType<ObjectModFormLinkIntProperty<P>>().Where(x => x.Property == P.Keywords).ToList();
    if (keywords.Count != 1 || keywords[0].FunctionType != LinkFn.Add || keywords[0].Record.FormKey == largeMagKeyword)
        throw Stop($"{drum.EditorID} does not add exactly one keyword, or already adds AnimsLargeMag.");
    var added = keywords[0].DeepCopy();     // the same shape of entry as the one there, with the other keyword
    added.Record.SetTo(largeMagKeyword);
    drum.Properties.Insert(drum.Properties.IndexOf(keywords[0]) + 1, added);
}

// ---- What the three meshes rest on: which part names which file ----
{
    const string Folder = @"CreationClub\ccSBJFO4002\ManwellRifle\";
    string? MeshOf(IAObjectModificationGetter part) => part.Model?.File;
    void Names(uint id, string editorId, string file)
    {
        var part = creation.ObjectModifications[Own(id)];
        if (part.EditorID != editorId || !string.Equals(MeshOf(part), Folder + file, StringComparison.OrdinalIgnoreCase))
            throw Stop($"{editorId} names {MeshOf(part)}, not {Folder}{file}.");
    }
    Names(0x000F9B, "ccSBJFO4002_mod_ManwellCarbine_Grip_StockFull", "Stock_1.nif");
    Names(0x000990, "ccSBJFO4002_mod_ManwellRifle_Barrel_PortedShort", @"ManwellRifleVersion\BarrelFlutedShortRifle_1.nif");
    Names(0x000994, "ccSBJFO4002_mod_ManwellRifle_Barrel_Medium", @"ManwellRifleVersion\BarrelMediumRifle_1.nif");
    var others = creation.ObjectModifications.Where(p => p.FormKey != Own(0x000F9B) && (
        string.Equals(MeshOf(p), Folder + "Stock_1.nif", StringComparison.OrdinalIgnoreCase)
        || string.Equals(MeshOf(p), Folder + "Stock.nif", StringComparison.OrdinalIgnoreCase))).ToList();
    if (others.Count != 0) throw Stop($"{others[0].EditorID} also names the full stock's file or the file it replaces.");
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
    Must(written.ModHeader.MasterReferences.Select(m => m.Master.FileName.String).SequenceEqual(["Fallout4.esm", CreationName]),
        "does not have Fallout4.esm and the Creation as its two masters");
    var records = written.EnumerateMajorRecords().ToList();
    Must(records.Count == 14 && written.Weapons.Count == 2 && written.ObjectModifications.Count == 12, $"holds {records.Count} records, not 2 weapons and 12 parts");
    Must(records.All(r => r.FormKey.ModKey == creationKey), "holds a record that is not the Creation's");
    Must(written.Weapons.All(w => w.NpcAddAmmoList.FormKey == ammoListHuntingRifle), "has a gun that does not name the Hunting Rifle's ammo list");
    Must(!written.Weapons[Own(RifleId)].Keywords!.Any(k => k.FormKey == paintKeyword), "has the Rifle still carrying the paint keyword");

    foreach (var gun in written.Weapons)
    {
        var before = creation.Weapons[gun.FormKey];
        var kept = before.Keywords!.Select(k => k.FormKey).Where(k => gun.FormKey != Own(RifleId) || k != paintKeyword);
        Must(gun.Keywords!.Select(k => k.FormKey).SequenceEqual(kept), $"{gun.EditorID}: the keywords are not the Creation's, in order, less the paint keyword on the Rifle");
        Must(!string.IsNullOrEmpty(gun.Name?.String) && gun.Name!.String == before.Name?.String, $"{gun.EditorID} is not named as the Creation names it");
    }

    // Every part: entry for entry the Creation's, but for exactly what its fix takes out and puts in
    static string Entry(IAObjectModPropertyGetter<P> x) => x switch
    {
        IObjectModFloatPropertyGetter<P> f => $"{(int)f.Property} float {f.FunctionType} {BitConverter.SingleToInt32Bits(f.Value):X8} {BitConverter.SingleToInt32Bits(f.Value2):X8} step {f.Step}",
        IObjectModIntPropertyGetter<P> n => $"{(int)n.Property} int {n.FunctionType} {n.Value} {n.Value2} step {n.Step}",
        IObjectModFormLinkIntPropertyGetter<P> l => $"{(int)l.Property} link {l.FunctionType} {l.Record.FormKey} {l.Value} step {l.Step}",
        _ => $"{(int)x.Property} {x.GetType().Name} {x}",
    };
    static string Share(P property, float value) => $"{(int)property} float {FloatFn.MultAndAdd} {BitConverter.SingleToInt32Bits(value):X8} {0:X8} step 0";
    void Differs(uint id, IEnumerable<string> gone, IEnumerable<string> come)
    {
        var before = (IWeaponModificationGetter)creation.ObjectModifications[Own(id)];
        var after = (IWeaponModificationGetter)written.ObjectModifications[Own(id)];
        var was = before.Properties.Select(Entry).ToList();
        var now = after.Properties.Select(Entry).ToList();
        var expected = was.ToList();
        foreach (string entry in gone) Must(expected.Remove(entry), $"{after.EditorID}: the Creation's part has no entry '{entry}' to take out");
        expected.AddRange(come);
        Must(now.Order().SequenceEqual(expected.Order()), $"{after.EditorID}: its entries are not the Creation's with exactly the fix's change " +
            $"(unexpected: {string.Join("; ", now.Except(expected))}; missing: {string.Join("; ", expected.Except(now))})");
        Must(!string.IsNullOrEmpty(after.Name?.String) && after.Name!.String == before.Name?.String, $"{after.EditorID} is not named as the Creation names it");
        Must(after.Model?.File == before.Model?.File, $"{after.EditorID} names another mesh than the Creation's");
    }
    foreach (var shipped in Stock.Barrels)
        Differs(shipped.Id,
            handling.Where(h => Stock.Before(shipped, h.Property.ToString()) is not null).Select(h => Share(h.Property, Stock.Before(shipped, h.Property.ToString())!.Value)),
            handling.Select(h => Share(h.Property, Stock.Combined(Stock.Before(shipped, h.Property.ToString()), h.Value))));
    Differs(0x000996,
        [Share((P)5, 4f), $"{(int)P.OutOfRangeDamageMult} int {FloatFn.Add} 2 1 step 0"],
        ((IWeaponModificationGetter)creation.ObjectModifications[Own(0x0009A2)]).Properties.Select(Entry));   // the Hunter Skin's one entry, as it is
    foreach (uint id in receiverIds)
        Differs(id, [$"{(int)P.NumProjectiles} int {FloatFn.Set} 2 0 step 0"], []);
    foreach (uint id in drumIds)
    {
        // The entry beside the one that was there, alike in all but the keyword
        var there = ((IWeaponModificationGetter)creation.ObjectModifications[Own(id)]).Properties
            .OfType<IObjectModFormLinkIntPropertyGetter<P>>().Single(x => x.Property == P.Keywords);
        Differs(id, [], [Entry(there).Replace(there.Record.FormKey.ToString(), largeMagKeyword.ToString())]);
    }
}
Console.WriteLine($"Wrote {outPath}: {mod.Weapons.Count} weapons, {mod.ObjectModifications.Count} weapon parts, light");
return 0;
