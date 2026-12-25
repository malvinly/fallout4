// The builder of Codsworth Stuck Fix. Two commands, run by ..\build.ps1:
//
//   scrub-pex <folder>              takes the build machine's folder, user and computer names out of every compiled
//                                   script under the folder (PexHeader.cs)
//   compare <our .pex> <archive>    holds our compiled script against the game's own of the same name in the archive
//                                   (Fallout4 - Misc.ba2 of game version 1.11.240) and stops at any difference in what
//                                   the two do (PexListing.cs). Reads the archive, writes nothing.
using CodsworthStuckFix;

const string Script = @"Scripts\CreationClub\StartAfterCharGenScript.pex";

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
if (args.Length == 3 && args[0] == "compare")
{
    byte[] ourFile = File.ReadAllBytes(args[1]), gameFile = Ba2.Extract(args[2], Script);
    var ours = PexListing.Of(ourFile);
    var game = PexListing.Of(gameFile);
    var differences = PexListing.Differences(ours, game);
    foreach (string line in differences) Console.WriteLine(line);
    if (differences.Count > 0) throw new InvalidOperationException($"Our script does not do what the game's does: {differences.Count} lines differ. Stopped.");
    if (ourFile.SequenceEqual(gameFile)) throw new InvalidOperationException("Our script is the game's own file, byte for byte. Stopped: that file is not ours to give away.");
    Console.WriteLine($"Same as the game's script: {ours.Count} lines, {ours.Count(l => l.StartsWith("  "))} instructions in {ours.Count(l => l.StartsWith("function "))} functions");
    return 0;
}
Console.Error.WriteLine("usage: scrub-pex <folder> | compare <our .pex> <Fallout4 - Misc.ba2>");
return 2;
