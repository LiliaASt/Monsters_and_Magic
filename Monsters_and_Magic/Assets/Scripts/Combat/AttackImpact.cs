using UnityEngine;

public readonly struct AttackImpact
{
    private readonly StatusEffectConfig status;
    private readonly float durationMultiplier;
    private readonly float amountMultiplier;
    private readonly float chanceBonus;
    private readonly DamageType damageType;

    public AttackImpact(StatusEffectConfig status, AttackStats stats = null,
        DamageType damageType = DamageType.Physical)
    {
        this.status = status;
        this.damageType = damageType;
        // Previously serialized ranks have no status modifiers.
        durationMultiplier = stats != null && stats.statusDurationMultiplier > 0f ? stats.statusDurationMultiplier : 1f;
        amountMultiplier = stats?.StatusAmountMultiplier ?? 1f;
        chanceBonus = stats?.statusChanceBonus ?? 0f;
    }

    public bool Apply(Health target, float damage)
    {
        return Apply(target, damage, 1f);
    }

    internal bool Apply(Health target, float damage, float statusDurationScale)
    {
        if (target == null || !target.TryTakeDamage(damage, damageType))
            return false;

        TryApplyStatus(target, statusDurationScale);
        return true;
    }

    public bool TryApplyStatus(Health target) => TryApplyStatus(target, 1f);

    internal bool TryApplyStatus(Health target, float statusDurationScale)
    {
        return status != null && target != null && !target.IsDead &&
            target.Statuses.TryApply(status, Random.value, durationMultiplier * statusDurationScale, amountMultiplier, chanceBonus);
    }
}
