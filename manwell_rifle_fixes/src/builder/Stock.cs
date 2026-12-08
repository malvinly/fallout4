// The handling of the stock that the Manwell Rifle has built into its barrels, and what each barrel holds before
// the fix. Needs neither the game nor a library, so the tests compile it.
namespace ManwellRifleFixes;

public static class Stock
{
    /// <summary>
    /// What each Rifle barrel takes over from the Creation's own Marksman's Stock (the Carbine's), by the name
    /// of the weapon property, with the value that stock has. Every one is a share added to the weapon's own
    /// value. The builder stops when the Creation's stock no longer holds exactly these values.
    ///
    /// Not taken over: the stock's weight (the Rifle's own weight is 8 against the Carbine's 5, read as already
    /// counting its stock), its price, its crafting rank and its naming keywords.
    /// </summary>
    public static readonly (string Property, float Value)[] Handling =
    [
        ("AimModelBaseStability", 0.09f),
        ("AimModelConeIronSightsMultiplier", -0.4f),
        ("AimModelRecoilMaxDegPerShot", -0.25f),
        ("AimModelRecoilMinDegPerShot", -0.25f),
        ("AimModelRecoilShotsForRunaway", 1f),
        ("AttackActionPointCost", 0.2f),
        ("SecondaryDamage", 1f),
        ("SightedTransitionSeconds", 0.1f),
    ];

    /// <summary>One of the Rifle's seven barrels as the Creation ships it: its record, and the four of the eight
    /// handling properties a barrel holds itself (the recoil value stands for both ends; the short barrels have
    /// no sighting time). The builder stops when a barrel holds anything else for one of the eight, so a
    /// Creation that gains a stock's values by itself is never given them a second time.</summary>
    public sealed record Barrel(string EditorId, uint Id, float Aim, float Recoil, float ApCost, float? SightingTime);

    public static readonly Barrel[] Barrels =
    [
        new("ccSBJFO4002_mod_ManwellRifle_Barrel_Long", 0x000995, -0.4f, -0.15f, 0.1f, 0.03f),
        new("ccSBJFO4002_mod_ManwellRifle_Barrel_Medium", 0x000994, -0.2f, -0.125f, 0f, 0.015f),
        new("ccSBJFO4002_mod_ManwellRifle_Barrel_PortedLong", 0x000992, -0.4f, -0.25f, 0.1f, 0.03f),
        new("ccSBJFO4002_mod_ManwellRifle_Barrel_PortedMedium", 0x000991, -0.2f, -0.25f, 0f, 0.015f),
        new("ccSBJFO4002_mod_ManwellRifle_Barrel_PortedShort", 0x000990, -0.1f, -0.25f, -0.1f, null),
        new("ccSBJFO4002_mod_ManwellRifle_Barrel_Short", 0x000993, -0.1f, -0.1f, -0.1f, null),
        new("ccSBJFO4002_mod_ManwellRifle_Barrel_Suppressed", 0x00098B, -0.4f, -0.15f, 0.1f, 0.03f),
    ];

    /// <summary>What the barrel holds for a handling property before the fix, or null when it holds none.</summary>
    public static float? Before(Barrel barrel, string property) => property switch
    {
        "AimModelConeIronSightsMultiplier" => barrel.Aim,
        "AimModelRecoilMaxDegPerShot" or "AimModelRecoilMinDegPerShot" => barrel.Recoil,
        "AttackActionPointCost" => barrel.ApCost,
        "SightedTransitionSeconds" => barrel.SightingTime,
        "AimModelBaseStability" or "AimModelRecoilShotsForRunaway" or "SecondaryDamage" => null,
        _ => throw new ArgumentException($"{property} is not one of the eight handling properties."),
    };

    /// <summary>A barrel's value once the stock's is added: shares of one property add up across a weapon's
    /// parts, so a barrel that has the property gets the sum and one that has not gets the stock's.</summary>
    public static float Combined(float? barrel, float stock) => (barrel ?? 0f) + stock;
}
