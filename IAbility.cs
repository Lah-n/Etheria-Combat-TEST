using EtheriaCombat.Abilities;
using EtheriaCombat.Models;

namespace EtheriaCombat.Simulation;

/// <summary>
/// Tick-based combat simulator. One tick = one game frame (50ms at 20 TPS).
/// Fighters take turns attacking each other; status effects and cooldowns
/// decrement each tick. Fight ends when one fighter hits 0 HP.
/// </summary>
public sealed class CombatSimulator
{
    private const double BaseDamage = 10.0;    // base-damage: 10 in all Etheria configs
    private const double CritChance = 0.15;    // 15% base crit chance
    private const int AttackIntervalTicks = 25; // ~1.25s between swings (255 attack speed)
    private const int MaxTicks = 12000;         // 10 minute fight cap

    private readonly Random _rng;

    public CombatSimulator(int? seed = null)
    {
        _rng = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    /// <summary>
    /// Simulate a 1v1 fight to completion.
    /// </summary>
    public FightResult Simulate1v1(Fighter a, Fighter b)
    {
        var fighters = new List<Fighter> { a, b };
        var log = new List<string>();
        int tick = 0;

        log.Add($"=== {a.Name} vs {b.Name} ===");
        log.Add($"  {a.Name}: {a.EquippedWeapon?.Name ?? "Unarmed"} (Vigor {a.VigorLevel})");
        log.Add($"  {b.Name}: {b.EquippedWeapon?.Name ?? "Unarmed"} (Vigor {b.VigorLevel})");
        log.Add("");

        while (a.IsAlive && b.IsAlive && tick < MaxTicks)
        {
            var ctx = new CombatContext(fighters, _rng, tick);

            // Both fighters act each tick (if swing timer allows)
            if (tick % AttackIntervalTicks == 0)
            {
                var aEvents = ProcessAttack(a, b, ctx);
                var bEvents = ProcessAttack(b, a, ctx);

                foreach (var e in aEvents.Concat(bEvents))
                    if (e is not null) log.Add($"  [t{tick:D4}] {e}");
            }

            // Passive abilities tick on every frame divisible by their cooldown
            foreach (var fighter in fighters.Where(f => f.IsAlive))
            {
                var ctx2 = new CombatContext(fighters, _rng, tick);
                ProcessPassives(fighter, fighters, ctx2, tick, log);
                fighter.Tick();
            }

            tick++;
        }

        Fighter? winner = a.IsAlive ? a : (b.IsAlive ? b : null);
        Fighter? loser = winner == a ? b : a;

        if (winner is not null && loser is not null)
        {
            winner.RegisterKill();

            // Trigger OnKill abilities (e.g. Bounty Hunter)
            if (winner.EquippedWeapon is not null)
            {
                var killCtx = new CombatContext(fighters, _rng, tick);
                foreach (var ability in winner.EquippedWeapon.Abilities
                             .Where(ab => ab.Trigger == AbilityTrigger.OnKill))
                {
                    var result = ability.Execute(winner, loser, killCtx);
                    if (result is not null) log.Add($"  [kill] {result}");
                }
            }
        }

        log.Add("");
        log.Add(winner is null
            ? $"  DRAW after {tick} ticks"
            : $"  WINNER: {winner.Name} | {winner.CurrentHp:F1} HP remaining | {tick} ticks");

        return new FightResult(winner, loser, tick, log);
    }

    /// <summary>
    /// Run a round-robin tournament among all fighters.
    /// Every fighter faces every other fighter once. Returns ranked leaderboard.
    /// </summary>
    public async Task<Leaderboard> RunTournamentAsync(
        IReadOnlyList<Fighter> fighters,
        IProgress<string>? progress = null)
    {
        var results = new List<FightResult>();
        var matchups = GetAllMatchups(fighters).ToList();

        // Simulate matches concurrently in batches to show async/await usage
        var semaphore = new SemaphoreSlim(4); // max 4 concurrent simulations
        var tasks = matchups.Select(async (matchup, i) =>
        {
            await semaphore.WaitAsync();
            try
            {
                // Reset fighter state for each match
                var (a, b) = matchup;
                var freshA = CloneFighter(fighters.First(f => f.Name == a.Name));
                var freshB = CloneFighter(fighters.First(f => f.Name == b.Name));

                var result = Simulate1v1(freshA, freshB);
                progress?.Report($"Match {i + 1}/{matchups.Count}: {a.Name} vs {b.Name}");
                return result;
            }
            finally
            {
                semaphore.Release();
            }
        });

        results.AddRange(await Task.WhenAll(tasks));
        return BuildLeaderboard(fighters, results);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private IEnumerable<string?> ProcessAttack(Fighter attacker, Fighter defender, CombatContext ctx)
    {
        if (!attacker.IsAlive || !defender.IsAlive) yield break;

        var weapon = attacker.EquippedWeapon;

        // Vigor gate — if weapon equipped but Vigor too low, no damage fires
        if (weapon is not null && attacker.VigorLevel < weapon.VigorRequirement)
        {
            yield return $"{attacker.Name} swings {weapon.Name} but lacks Vigor {weapon.VigorRequirement}";
            yield break;
        }

        bool isCrit = _rng.NextDouble() < CritChance;
        double damage = weapon is not null
            ? weapon.CalculateHitDamage(BaseDamage, isCrit)
            : BaseDamage * 0.5;

        defender.TakeDamage(damage);
        attacker.RegisterHit(damage);

        string critStr = isCrit ? " (CRIT)" : "";
        yield return $"{attacker.Name} hits {defender.Name} for {damage:F1}{critStr}";

        // Trigger OnMeleeHit / OnRangedHit abilities
        if (weapon is null) yield break;

        var trigger = weapon.Type == WeaponType.Bow
            ? AbilityTrigger.OnRangedHit
            : AbilityTrigger.OnMeleeHit;

        foreach (var ability in weapon.Abilities.Where(ab => ab.Trigger == trigger))
        {
            if (attacker.IsOnCooldown(ability.Name)) continue;
            var abilityResult = ability.Execute(attacker, defender, ctx);
            if (abilityResult is not null)
            {
                attacker.SetCooldown(ability.Name, ability.CooldownTicks);
                yield return abilityResult;
            }
        }
    }

    private void ProcessPassives(
        Fighter fighter,
        List<Fighter> allFighters,
        CombatContext ctx,
        int tick,
        List<string> log)
    {
        if (fighter.EquippedWeapon is null) return;

        foreach (var ability in fighter.EquippedWeapon.Abilities
                     .Where(ab => ab.Trigger == AbilityTrigger.Passive))
        {
            if (tick % ability.CooldownTicks != 0) continue;
            if (fighter.IsOnCooldown(ability.Name)) continue;

            var result = ability.Execute(fighter, null, ctx);
            if (result is not null) log.Add($"  [t{tick:D4}] {result}");
        }
    }

    private static IEnumerable<(Fighter, Fighter)> GetAllMatchups(IReadOnlyList<Fighter> fighters)
    {
        for (int i = 0; i < fighters.Count; i++)
            for (int j = i + 1; j < fighters.Count; j++)
                yield return (fighters[i], fighters[j]);
    }

    private static Leaderboard BuildLeaderboard(
        IReadOnlyList<Fighter> fighters,
        List<FightResult> results)
    {
        var stats = fighters.ToDictionary(f => f.Name, _ => new LeaderboardEntry());

        foreach (var result in results)
        {
            if (result.Winner is null) continue;
            stats[result.Winner.Name].Wins++;
            if (result.Loser is not null) stats[result.Loser.Name].Losses++;
        }

        // Attach fighter info
        foreach (var fighter in fighters)
        {
            stats[fighter.Name].FighterName = fighter.Name;
            stats[fighter.Name].WeaponName = fighter.EquippedWeapon?.Name ?? "Unarmed";
            stats[fighter.Name].Rarity = fighter.EquippedWeapon?.Rarity ?? Rarity.Common;
            stats[fighter.Name].VigorLevel = fighter.VigorLevel;

            // Aggregate damage and currency from all result logs
            var relevantResults = results.Where(r =>
                r.Winner?.Name == fighter.Name || r.Loser?.Name == fighter.Name);

            stats[fighter.Name].TotalCurrencyEarned =
                relevantResults.Sum(r => r.Winner?.Name == fighter.Name
                    ? r.Winner.TotalCurrencyEarned
                    : 0);
        }

        var ranked = stats.Values
            .OrderByDescending(e => e.Wins)
            .ThenByDescending(e => e.WinRate)
            .ToList();

        for (int i = 0; i < ranked.Count; i++)
            ranked[i].Rank = i + 1;

        return new Leaderboard(ranked, results);
    }

    /// <summary>
    /// Creates a fresh copy of a fighter with reset HP and resources,
    /// retaining their weapon and Vigor level.
    /// </summary>
    private static Fighter CloneFighter(Fighter original)
    {
        var clone = new Fighter(original.Name, original.TeamId, original.VigorLevel, original.MaxHp);
        if (original.EquippedWeapon is not null)
            clone.TryEquipWeapon(original.EquippedWeapon);

        // Restore resources
        clone.AddResource("Redstone", 100);
        clone.AddResource("Mana", 200);

        // Spread fighters out in a grid
        var rng = new Random(original.Name.GetHashCode());
        clone.Position = (rng.NextDouble() * 20, rng.NextDouble() * 20);

        return clone;
    }
}
