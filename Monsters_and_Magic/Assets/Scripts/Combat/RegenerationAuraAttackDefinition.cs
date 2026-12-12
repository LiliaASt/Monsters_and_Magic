using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RegenerationAura", menuName = "Monsters and Magic/Attacks/Regeneration Aura")]
public sealed class RegenerationAuraAttackDefinition : AttackDefinition
{
    public StatusEffectConfig regeneration;
    public GameObject castEffect;

    public override IEnumerable<(AttackMetric Metric, float Value)> DescribeStats(AttackStats stats)
    {
        if (regeneration == null)
            return base.DescribeStats(stats);

        return new[]
        {
            (AttackMetric.HealingPerTick, regeneration.amountPerTick * stats.StatusAmountMultiplier),
            (AttackMetric.Cooldown, stats.cooldown)
        };
    }

    public override IAttack Create()
    {
        return new RegenerationAuraAttack(this);
    }
}
