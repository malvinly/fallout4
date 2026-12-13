// A plugin file read as bytes, as far as one perk record: the builder's second read-back, which does not go through
// the library. Needs neither the game nor a library, so the tests compile it.
using System.Text;

namespace TalesPerkFixes;

/// <summary>One perk record as the file holds it: the record's flags and its subrecords in order.</summary>
public sealed record RawPerk(uint Flags, IReadOnlyList<(string Signature, byte[] Data)> Subrecords);

public static class Raw
{
    static InvalidDataException Bad(string what) => new(what);
    static string Tag(byte[] file, int at) => Encoding.ASCII.GetString(file, at, 4);

    /// <summary>
    /// The perk record with this editor ID in a plugin file. Reads the file's header record, then the top groups
    /// until the one of perks, then its records. Throws when the file is not laid out so, when no perk or more
    /// than one has the editor ID, or when that record is compressed or holds an oversized subrecord, neither of
    /// which this reads.
    /// </summary>
    public static RawPerk Perk(byte[] file, string editorId)
    {
        if (file.Length < 24 || Tag(file, 0) != "TES4") throw Bad("The file does not start with a plugin header.");
        long at = 24L + BitConverter.ToUInt32(file, 4);
        RawPerk? found = null;
        while (at < file.Length)
        {
            if (at + 24 > file.Length || Tag(file, (int)at) != "GRUP") throw Bad("A top group was expected.");
            long size = BitConverter.ToUInt32(file, (int)at + 4);
            if (size < 24 || at + size > file.Length) throw Bad("A top group runs past the end of the file.");
            if (Tag(file, (int)at + 8) == "PERK" && BitConverter.ToUInt32(file, (int)at + 12) == 0)
            {
                long record = at + 24, end = at + size;
                while (record < end)
                {
                    if (record + 24 > end || Tag(file, (int)record) != "PERK") throw Bad("The group of perks holds something that is not a perk.");
                    long length = BitConverter.ToUInt32(file, (int)record + 4);
                    uint flags = BitConverter.ToUInt32(file, (int)record + 8);
                    if (record + 24 + length > end) throw Bad("A perk runs past the end of its group.");
                    if ((flags & 0x00040000) == 0)
                    {
                        var subrecords = Subrecords(file, (int)record + 24, (int)length);
                        var id = subrecords.FirstOrDefault(s => s.Signature == "EDID").Data;
                        if (id is not null && Encoding.ASCII.GetString(id).TrimEnd('\0') == editorId)
                            found = found is null ? new RawPerk(flags, subrecords) : throw Bad($"Two perks are called {editorId}.");
                    }
                    record += 24 + length;
                }
            }
            at += size;
        }
        return found ?? throw Bad($"No perk that can be read is called {editorId}.");
    }

    static List<(string Signature, byte[] Data)> Subrecords(byte[] file, int at, int length)
    {
        var list = new List<(string, byte[])>();
        int end = at + length;
        while (at < end)
        {
            if (at + 6 > end) throw Bad("A subrecord's header runs past the end of its record.");
            string signature = Tag(file, at);
            int size = BitConverter.ToUInt16(file, at + 4);
            if (signature == "XXXX") throw Bad("The record holds an oversized subrecord.");
            if (at + 6 + size > end) throw Bad("A subrecord runs past the end of its record.");
            list.Add((signature, file[(at + 6)..(at + 6 + size)]));
            at += 6 + size;
        }
        return list;
    }

    /// <summary>
    /// Throws unless the second record is the first with exactly the fix: the same flags, the same subrecords in
    /// the same order and byte for byte, but for one value subrecord (EPFD) that goes from the shipped 1.1 to the
    /// fixed value; and unless that value belongs to an entry-point entry (PRKE of kind 2) whose own data says
    /// entry point 79, function 3.
    /// </summary>
    public static void OnlyTheFix(RawPerk before, RawPerk after)
    {
        if (before.Flags != after.Flags) throw Bad("The record's flags differ.");
        var was = before.Subrecords;
        var now = after.Subrecords;
        if (was.Count != now.Count) throw Bad($"The record has {now.Count} subrecords, not {was.Count}.");
        int changed = -1;
        for (int i = 0; i < was.Count; i++)
        {
            if (was[i].Signature != now[i].Signature) throw Bad($"Subrecord {i} is {now[i].Signature}, not {was[i].Signature}.");
            if (was[i].Data.AsSpan().SequenceEqual(now[i].Data)) continue;
            if (changed >= 0) throw Bad($"More than one subrecord differs: {changed} and {i}.");
            changed = i;
        }
        if (changed < 0) throw Bad("No subrecord differs: the fix is not there.");
        if (was[changed].Signature != "EPFD" || was[changed].Data.Length != 4
            || !was[changed].Data.AsSpan().SequenceEqual(BitConverter.GetBytes(Fix.Shipped))
            || !now[changed].Data.AsSpan().SequenceEqual(BitConverter.GetBytes(Fix.Fixed)))
            throw Bad($"The subrecord that differs ({was[changed].Signature}, number {changed}) is not a value going from 1.1 to the fixed value.");
        // The entry the value belongs to: back to its DATA, which follows its PRKE directly
        int data = changed;
        while (data > 0 && was[data].Signature != "DATA" && was[data].Signature != "PRKE") data--;
        if (data < 1 || was[data].Signature != "DATA" || was[data - 1].Signature != "PRKE"
            || was[data - 1].Data.Length != 3 || was[data - 1].Data[0] != 2
            || was[data].Data.Length != 3 || was[data].Data[0] != Fix.VatsAttackCost || was[data].Data[1] != Fix.Multiply)
            throw Bad("The changed value does not belong to an entry on the V.A.T.S. attack cost that multiplies.");
    }
}
