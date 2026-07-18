namespace EtheriaCombat.Models;

public enum WeaponType
{
    Sword,
    Axe,
    Bow,
    Shovel,
    Pickaxe
}

public enum Rarity
{
    Common,
    Rare,
    Epic,
    Legendary,
    Special
}

public enum AbilityTrigger
{
    OnMeleeHit,
    OnRangedHit,
    OnKill,
    OnActivate,    // player-triggered (right click / shift)
    Passive        // static tick / always-on aura
}

public enum AbilityType
{
    Damage,
    AoeDamage,
    Invulnerability,
    Aura,
    LightningStrike,
    HeadDrop,
    SelfIgnite,
    XpBoost
}

public enum StatusEffect
{
    OnFire,
    Invulnerable,
    Slowed,
    Regenerating,
    Speedy
}
