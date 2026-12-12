using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BroodAttack", menuName = "Monsters and Magic/Attacks/Lay Egg")]
public sealed class BroodAttackDefinition : AttackDefinition
{
    public EnemyConfig egg;
    public EnemyConfig hatchling;
    [Tooltip("Time until the first clutch. A negative value uses the attack's rank cooldown.")]
    [Min(-1f)] public float firstLayDelay = -1f;
    [Min(.1f)] public float hatchSeconds = 4f;
    [Range(1, 6)] public int hatchCount = 3;
    [Tooltip("Maximum number of friendly hatchlings. Pending eggs reserve their hatchlings' slots.")]
    [Range(1, EnemySpawner.MaxFriendlySummonCapacity)]
    public int friendlySummonCapacity = EnemySpawner.DefaultFriendlySummonCapacity;
    [Min(0f)] public float eggOffset = .8f;
    public StatusEffectConfig hatchStatus;

    public override IEnumerable<(AttackMetric Metric, float Value)> DescribeStats(AttackStats stats)
    {
        yield return (AttackMetric.Cooldown, stats.cooldown);
    }

    public override IAttack Create() => new BroodAttack(this);
}
