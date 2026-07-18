using EtheriaCombat.Models;

namespace EtheriaCombat.Abilities;

/// <summary>
/// Every weapon ability in Etheria implements this interface.
/// Abilities are stateless — all mutable state (cooldowns, charges)
/// lives on the Fighter that holds the weapon, not on the ability itself.
/// </summary>
public interface IAbility
{
    string Name { get; }
    AbilityTrigger Trigger { get; }
    AbilityType Type { get; }
    int CooldownTicks { get; }  // 20 ticks = 1 second

    /// <summary>
    /// Execute the ability. Returns a log line describing what happened.
    /// Null return means the ability silently did nothing (e.g. missed proc chance).
    /// </summary>
    string? Execute(Fighter source, Fighter? target, CombatContext ctx);
}
