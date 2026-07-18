namespace EtheriaCombat.Models;

/// <summary>
/// Passed into every ability Execute() call.
/// Gives abilities read-only access to world state without coupling them
/// to the simulation engine directly.
/// </summary>
public sealed class CombatContext
{
    public Random Random { get; }
    public int CurrentTick { get; }

    private readonly IReadOnlyList<Fighter> _allFighters;

    public CombatContext(IReadOnlyList<Fighter> fighters, Random rng, int tick)
    {
        _allFighters = fighters;
        Random = rng;
        CurrentTick = tick;
    }

    /// <summary>
    /// Returns all living fighters within a given radius of the source.
    /// Used by AoE and aura abilities.
    /// </summary>
    public IEnumerable<Fighter> GetFightersInRange(Fighter source, double radius) =>
        _allFighters.Where(f => f.IsAlive && f.DistanceTo(source) <= radius);

    /// <summary>
    /// Returns all living fighters that aren't the source.
    /// Useful for single-target abilities that need to pick a target.
    /// </summary>
    public IEnumerable<Fighter> GetEnemiesOf(Fighter source) =>
        _allFighters.Where(f => f.IsAlive && f != source && f.TeamId != source.TeamId);
}
