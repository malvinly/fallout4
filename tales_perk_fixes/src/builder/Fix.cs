// The one fix of Tales from the Commonwealth Perk Fixes, and how the entry it changes is recognised. Needs neither
// the game nor a library, so the tests compile it.
namespace TalesPerkFixes;

/// <summary>One value-changing entry of a perk, as the builder reads it from the record: the entry point's number,
/// the function's number and the value.</summary>
public readonly record struct Entry(int EntryPoint, int Function, float Value);

public static class Fix
{
    /// <summary>The game's entry point "Mod VATS Attack Action Points": the value it changes is what one V.A.T.S.
    /// attack costs, so a factor above 1 makes every attack dearer.</summary>
    public const int VatsAttackCost = 79;

    /// <summary>The function "Multiply Value".</summary>
    public const int Multiply = 3;

    /// <summary>What both perks ship with: every V.A.T.S. attack costs 10% more.</summary>
    public const float Shipped = 1.1f;

    /// <summary>
    /// What the fix writes. The mod's own texts promise 10% more Action Points in V.A.T.S. A bar that is 1.1 times
    /// as large pays for 1.1 times as many attacks, and so does a cost of 1 / 1.1 on the bar as it is.
    /// </summary>
    public const float Fixed = 1f / 1.1f;

    /// <summary>
    /// The place of the one entry to change among all of a perk's entries, in the record's order; an entry of
    /// another kind than a value-changing one (an ability, a quest stage) is passed as null. Throws unless the
    /// perk is exactly two value-changing entries, exactly one of them is on the V.A.T.S. attack cost, and that
    /// one multiplies by the shipped 1.1, bit for bit: a perk that is not as it was read is never changed.
    /// </summary>
    public static int Find(IReadOnlyList<Entry?> entries)
    {
        if (entries.Count != 2 || entries[0] is null || entries[1] is null)
            throw new InvalidOperationException("The perk is not two value-changing entries.");
        int found = -1;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i]!.Value.EntryPoint != VatsAttackCost) continue;
            if (found >= 0) throw new InvalidOperationException("The perk has more than one entry on the V.A.T.S. attack cost.");
            found = i;
        }
        if (found < 0) throw new InvalidOperationException("The perk has no entry on the V.A.T.S. attack cost.");
        var entry = entries[found]!.Value;
        if (entry.Function != Multiply)
            throw new InvalidOperationException($"The perk's entry on the V.A.T.S. attack cost has function {entry.Function}, not Multiply Value.");
        if (BitConverter.SingleToInt32Bits(entry.Value) != BitConverter.SingleToInt32Bits(Shipped))
            throw new InvalidOperationException($"The perk's entry on the V.A.T.S. attack cost multiplies by {entry.Value}, not {Shipped}.");
        return found;
    }

    /// <summary>How many attacks of a given cost a bar pays for, as a fraction: the bar divided by the cost. This is
    /// the arithmetic of the mod's pages, used by the tests alone; it is not the game's own calculation.</summary>
    public static double Attacks(double bar, double cost, double factor) => bar / (cost * factor);
}
