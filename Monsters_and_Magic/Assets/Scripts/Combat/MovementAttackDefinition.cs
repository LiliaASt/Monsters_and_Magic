using System.Collections.Generic;
using UnityEngine;

public enum MovementAttackMode
{
    FixedSprint,
    LeadingCharge,
    OffscreenFlank
}

[CreateAssetMenu(fileName = "MovementAttack", menuName = "Monsters and Magic/Attacks/Movement")]
public sealed class MovementAttackDefinition : AttackDefinition
{
    public MovementAttackMode motion;
    public EnemyChargeSettings charge;
    public EnemySidestepSettings sidestep;
    [Min(0f)] public float knockbackSpeed;
    public Material accelerationMaterial;
    [Tooltip("Ignore creature bodies during the rush. Terrain and hurtboxes still apply.")]
    public bool passThroughCreatures;
    public Material rushSpriteMaterial;

    public override IEnumerable<(AttackMetric Metric, float Value)> DescribeStats(AttackStats stats)
    {
        if (motion == MovementAttackMode.LeadingCharge && stats.damage > 0f)
            yield return (AttackMetric.Damage, stats.damage);
        yield return (AttackMetric.Cooldown, stats.cooldown);
    }

    public override IAttack Create() => new MovementAttack(this);
}
