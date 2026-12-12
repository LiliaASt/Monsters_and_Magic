using System;

public class AttackInstance
{
    private float damageMultiplier;
    private float attackSpeedMultiplier;
    private float cooldownDuration;
    private float cooldownRemaining;
    private AttackStats stats;
    private int statsRevision = -1;

    public AttackDefinition Definition { get; }
    public RunTalentState Talents { get; }
    public AttackStats Stats
    {
        get
        {
            if (statsRevision != Talents.Revision)
                RefreshStats();
            return stats;
        }
    }
    public int Rank { get; private set; }
    public float CooldownRemainingRatio => IsCoolingDown ? cooldownRemaining / cooldownDuration : 0f;
    public AttackImpact Impact => new(Definition.StatusOnHit, Stats, Definition.damageType);

    internal bool IsCoolingDown => cooldownRemaining > 0f;

    public AttackInstance(AttackDefinition definition, int initialRank = 1,
        float damageMultiplier = 1f, float attackSpeedMultiplier = 1f, RunTalentState talents = null)
    {
        Definition = definition;
        this.damageMultiplier = damageMultiplier;
        this.attackSpeedMultiplier = attackSpeedMultiplier;
        Talents = talents ?? new RunTalentState();
        Rank = Math.Clamp(initialRank, 1, definition.MaxRank);
    }

    public bool TryUpgrade()
    {
        if (Rank >= Definition.MaxRank)
            return false;

        Rank++;
        RefreshStats();
        return true;
    }

    internal void SetAttackSpeedMultiplier(float multiplier)
    {
        if (IsCoolingDown)
        {
            float scale = attackSpeedMultiplier / multiplier;
            cooldownDuration *= scale;
            cooldownRemaining *= scale;
        }

        attackSpeedMultiplier = multiplier;
        RefreshStats();
    }

    internal void SetDamageMultiplier(float multiplier)
    {
        damageMultiplier = multiplier;
        statsRevision = -1;
    }

    internal static AttackStats CopyStats(AttackDefinition definition, int rank, float damageMultiplier,
        float attackSpeedMultiplier, RunTalentState talents = null)
    {
        AttackStats stats = definition.GetStats(rank).Copy();
        stats.damage *= damageMultiplier;
        stats.cooldown /= attackSpeedMultiplier;
        if (talents != null)
        {
            stats.range *= 1f + talents.Get(TalentEffect.AttackRange, definition);
            stats.cooldown /= 1f + Math.Clamp(talents.Get(TalentEffect.SkillHaste, definition), 0f, .4f);
            stats.statusDurationMultiplier *= 1f + Math.Clamp(talents.Get(TalentEffect.SkillStatusDuration, definition), 0f, .75f);
            stats.damage *= 1f + Math.Clamp(talents.Get(TalentEffect.SkillDamage, definition), 0f, .35f);
        }
        return stats;
    }

    private void RefreshStats()
    {
        stats = CopyStats(Definition, Rank, damageMultiplier, attackSpeedMultiplier, Talents);
        statsRevision = Talents.Revision;
    }

    internal void TickCooldown(float deltaTime)
    {
        cooldownRemaining = Math.Max(0f, cooldownRemaining - deltaTime);
    }

    internal bool CanCast(IAttackSource source)
    {
        return CanStartCast(source) && source.TargetHealth != null;
    }

    internal bool CanStartCast(IAttackSource source)
    {
        Health caster = source.Health;
        return !IsCoolingDown && !caster.IsDead && !caster.Statuses.IsStunned;
    }

    internal void StartCooldown(float duration)
    {
        cooldownDuration = duration;
        cooldownRemaining = duration;
    }
}
