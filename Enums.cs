using EtheriaCombat.Abilities;

namespace EtheriaCombat.Models;

/// <summary>
/// Represents a weapon at a specific reform tier.
/// Weapons are immutable records — a reform produces a new Weapon instance.
/// </summary>
public sealed record Weapon
{
    public string Name { get; init; }
    public WeaponType Type { get; init; }
    public Rarity Rarity { get; init; }

    /// <summary>
    /// Damage multiplier applied to each hit. Formula: base_damage * DamageMultiplier.
    /// Pulled directly from Etheria item configs (the %value% * X formula).
    /// </summary>
    public double DamageMultiplier { get; init; }

    /// <summary>
    /// Applied on critical hits. Values below 1.0 reduce crit bonus (Etheria's crit
    /// system caps early-game crit strength before players have proper gear).
    /// </summary>
    public double CritMultiplier { get; init; }

    /// <summary>
    /// Vigor level required to use this weapon.
    /// Checked before every attack — possession doesn't grant access.
    /// </summary>
    public int VigorRequirement { get; init; }

    /// <summary>
    /// Reform tier (0 = base, 1 = first reform, 2 = max).
    /// </summary>
    public int ReformTier { get; init; }

    /// <summary>
    /// Soulbound items can't be dropped on death.
    /// Only max-reform items become soulbound in Etheria.
    /// </summary>
    public bool IsSoulbound { get; init; }

    /// <summary>
    /// Whether new enchantment slots are locked on this tier.
    /// Reforms progressively unlock enchantments.
    /// </summary>
    public bool HasLockedEnchants { get; init; }

    public IReadOnlyList<IAbility> Abilities { get; init; }

    public Weapon(
        string name,
        WeaponType type,
        Rarity rarity,
        double damageMultiplier,
        double critMultiplier,
        int vigorRequirement,
        int reformTier,
        bool isSoulbound,
        bool hasLockedEnchants,
        IReadOnlyList<IAbility>? abilities = null)
    {
        Name = name;
        Type = type;
        Rarity = rarity;
        DamageMultiplier = damageMultiplier;
        CritMultiplier = critMultiplier;
        VigorRequirement = vigorRequirement;
        ReformTier = reformTier;
        IsSoulbound = isSoulbound;
        HasLockedEnchants = hasLockedEnchants;
        Abilities = abilities ?? Array.Empty<IAbility>();
    }

    /// <summary>
    /// Calculate damage dealt on a single hit.
    /// baseDamage is 10 in Etheria (from base-damage: 10 in all configs).
    /// </summary>
    public double CalculateHitDamage(double baseDamage, bool isCritical)
    {
        double damage = baseDamage * DamageMultiplier;
        if (isCritical) damage *= CritMultiplier;
        return Math.Round(damage, 2);
    }

    public override string ToString() =>
        $"[{Rarity}] {Name} (T{ReformTier}) — ×{DamageMultiplier:F2} DMG | Vigor {VigorRequirement}";
}
