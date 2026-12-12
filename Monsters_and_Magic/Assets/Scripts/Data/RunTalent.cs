using System;
using UnityEngine;

public enum TalentRarity
{
    Common,
    Rare,
    Epic
}

public enum TalentEffect
{
    AttackRange,
    SlashEcho,
    SlashEchoDamage,
    ShieldCounter,
    ProjectilePierce,
    ProjectileSplit,
    ProjectileSplitDamage,
    ProjectileSpeed,
    ChainOnSlowed,
    ChainTargets,
    PoisonSpread,
    PoisonConsume,
    PoisonRange,
    PoisonDuration,
    BroodPreferImmobilized,
    SlashWidth,
    BroodHatchSpeed,
    OrbitalRadius,
    OrbitalCount,
    OrbitalGuardSpin,
    ExplosionRadius,
    ExplosionIgnite,
    ExplosionAgainstSlowed,
    BroodHatchlingCount,
    BroodHatchWeb,
    BiteAgainstImmobilized,
    BroodSummonCapacity,
    BroodHatchlingDamage,
    BroodHatchlingHealth,
    BroodHatchlingAttackSpeed,
    ProjectileStatusRadius,
    ProjectileStatusDurationOnMarked,
    SkillHaste,
    SkillStatusDuration,
    SkillDamage,
    ShieldRestore,
    ShieldCounterDamage,
    SlashThrustWave,
    SlashThrustHasteOnPierce,
    SlashEchoReturn
}

[Serializable]
public sealed class RunTalent
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    [SerializeField] private Sprite cardArt;
    public AttackDefinition attack;
    public AttackDefinition[] requiredAttacks = Array.Empty<AttackDefinition>();
    public string prerequisiteTalentId;
    [Tooltip("Only one talent in a choice group can be selected in a run.")]
    public string choiceGroup;
    [Tooltip("Any selected talent in this group unlocks the continuation.")]
    public string prerequisiteChoiceGroup;
    [Min(0)] public int requiredAttackRank = 1;
    [Min(1)] public int minimumLevel = 1;
    [Min(0)] public int maxRank = 1;
    public TalentRarity rarity;
    public TalentEffect effect;
    [Min(0f)] public float amount = 1f;

    public Sprite CardArt => cardArt != null ? cardArt : icon != null ? icon : attack?.CardArt;
}
