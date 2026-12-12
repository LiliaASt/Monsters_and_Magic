using System.Collections.Generic;
using UnityEngine;

public enum AttackMetric
{
    Damage,
    ContactDamage,
    Cooldown,
    HitInterval,
    HealingPerTick,
    BlockedHits
}

public abstract class AttackDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public DamageType damageType;
    public AttackStats[] ranks = { new AttackStats() };
    public RunTalent[] talents = System.Array.Empty<RunTalent>();
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private Sprite cardArt;
    [SerializeField] private StatusEffectConfig statusOnHit;

    public int MaxRank => ranks.Length;
    public string Description => description;
    public Sprite Icon => icon;
    public Sprite CardArt => cardArt != null ? cardArt : icon;
    public StatusEffectConfig StatusOnHit => statusOnHit;

    public AttackStats GetStats(int rank)
    {
        return ranks[rank - 1];
    }

    public virtual IEnumerable<(AttackMetric Metric, float Value)> DescribeStats(AttackStats stats)
    {
        yield return (AttackMetric.Damage, stats.damage);
        yield return (AttackMetric.Cooldown, stats.cooldown);
    }

    public abstract IAttack Create();
}
