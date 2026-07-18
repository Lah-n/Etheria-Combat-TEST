using EtheriaCombat.Models;

namespace EtheriaCombat.Models;

/// <summary>
/// A Fighter is a combatant in the simulation. Could be a player or an NPC.
/// Holds mutable combat state: HP, resources, active status effects, position.
/// </summary>
public sealed class Fighter
{
    // ── Identity ──────────────────────────────────────────────────────────────
    public string Name { get; }
    public int TeamId { get; }
    public int VigorLevel { get; }

    // ── Weapon ────────────────────────────────────────────────────────────────
    public Weapon? EquippedWeapon { get; private set; }

    /// <summary>
    /// A fighter can equip a weapon only if their Vigor meets the requirement.
    /// Returns false if gated — matching Etheria's cancel_event approach.
    /// </summary>
    public bool TryEquipWeapon(Weapon weapon)
    {
        if (VigorLevel < weapon.VigorRequirement) return false;
        EquippedWeapon = weapon;
        return true;
    }

    // ── Health ────────────────────────────────────────────────────────────────
    public double MaxHp { get; }
    public double CurrentHp { get; private set; }
    public bool IsAlive => CurrentHp > 0;
    public double HpPercent => CurrentHp / MaxHp;

    // ── Resources (Redstone, Mana, etc.) ─────────────────────────────────────
    private readonly Dictionary<string, int> _resources = new();

    public void AddResource(string resource, int amount) =>
        _resources[resource] = _resources.GetValueOrDefault(resource) + amount;

    public bool ConsumeResource(string resource, int amount)
    {
        if (_resources.GetValueOrDefault(resource) < amount) return false;
        _resources[resource] -= amount;
        return true;
    }

    public int GetResource(string resource) =>
        _resources.GetValueOrDefault(resource);

    // ── Currency ──────────────────────────────────────────────────────────────
    public int TotalCurrencyEarned { get; private set; }
    public void AddCurrency(int amount) => TotalCurrencyEarned += amount;

    // ── Status Effects ────────────────────────────────────────────────────────
    private readonly Dictionary<StatusEffect, int> _statusEffects = new();

    public void ApplyStatusEffect(StatusEffect effect, int durationTicks) =>
        _statusEffects[effect] = durationTicks;

    public bool HasStatusEffect(StatusEffect effect) =>
        _statusEffects.TryGetValue(effect, out int remaining) && remaining > 0;

    public void TickStatusEffects()
    {
        var expired = _statusEffects
            .Where(kv => kv.Value <= 0)
            .Select(kv => kv.Key)
            .ToList();

        foreach (var key in expired)
            _statusEffects.Remove(key);

        foreach (var key in _statusEffects.Keys.ToList())
            _statusEffects[key]--;

        // Fire damage over time
        if (HasStatusEffect(StatusEffect.OnFire))
            TakeDamage(MaxHp * 0.01, ignoreInvulnerable: false);
    }

    // ── Position (for AoE range checks) ──────────────────────────────────────
    public (double X, double Y) Position { get; set; }

    public double DistanceTo(Fighter other)
    {
        double dx = Position.X - other.Position.X;
        double dy = Position.Y - other.Position.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // ── Knockback ─────────────────────────────────────────────────────────────
    public double AccumulatedKnockback { get; private set; }

    public void ApplyKnockback(double force)
    {
        AccumulatedKnockback += force;
        // Knockback at 5+ means effective displacement in open-world fights
        if (AccumulatedKnockback >= 5)
        {
            Position = (Position.X + 8, Position.Y);
            AccumulatedKnockback = 0;
        }
    }

    // ── Combat Stats (accumulated over the fight) ─────────────────────────────
    public int HitsDealt { get; private set; }
    public int KillsThisFight { get; private set; }
    public double TotalDamageDealt { get; private set; }
    public double TotalDamageTaken { get; private set; }
    public List<string> CombatLog { get; } = new();

    // ── Cooldown tracking ─────────────────────────────────────────────────────
    private readonly Dictionary<string, int> _cooldowns = new();

    public bool IsOnCooldown(string abilityName) =>
        _cooldowns.TryGetValue(abilityName, out int ticks) && ticks > 0;

    public void SetCooldown(string abilityName, int ticks) =>
        _cooldowns[abilityName] = ticks;

    public void TickCooldowns()
    {
        foreach (var key in _cooldowns.Keys.ToList())
            _cooldowns[key] = Math.Max(0, _cooldowns[key] - 1);
    }

    // ── Core actions ─────────────────────────────────────────────────────────
    public void TakeDamage(double amount, bool ignoreInvulnerable = false)
    {
        if (!ignoreInvulnerable && HasStatusEffect(StatusEffect.Invulnerable)) return;
        CurrentHp = Math.Max(0, CurrentHp - amount);
        TotalDamageTaken += amount;
    }

    public void RegisterHit(double damage)
    {
        HitsDealt++;
        TotalDamageDealt += damage;
    }

    public void RegisterKill()
    {
        KillsThisFight++;
    }

    public void Tick()
    {
        TickStatusEffects();
        TickCooldowns();
    }

    // ── Constructor ───────────────────────────────────────────────────────────
    public Fighter(string name, int teamId, int vigorLevel, double maxHp = 200)
    {
        Name = name;
        TeamId = teamId;
        VigorLevel = vigorLevel;
        MaxHp = maxHp;
        CurrentHp = maxHp;
    }

    public override string ToString() =>
        $"{Name} (Vigor {VigorLevel} | HP {CurrentHp:F0}/{MaxHp:F0} | {EquippedWeapon?.Name ?? "Unarmed"})";
}
