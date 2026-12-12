using System;
using System.Collections.Generic;

public class Enemy
{
    private readonly float baseMaxHealth;
    private SummonGrowth growth;
    private int appliedGrowthRevision = -1;
    private (float Health, float Damage, float AttackSpeed) appliedGrowth = (1f, 1f, 1f);

    public Health Health { get; }
    public float MoveSpeed { get; }
    public int DangerLevel { get; }
    public int ExperienceReward { get; }
    public int ExperienceOrbCount { get; }
    public string Description { get; }
    public IReadOnlyList<AttackInstance> Attacks { get; }

    public Enemy(EnemyConfig config)
    {
        Health = new Health(config.maxHealth, config.regenPerSec, armor: config.armor);
        baseMaxHealth = Health.Max;
        MoveSpeed = config.moveSpeed;
        DangerLevel = config.DangerLevel;
        ExperienceReward = Math.Max(0, config.xpReward);
        int orbCount = config.xpOrbCountOverride > 0 ? Math.Min(config.xpOrbCountOverride, 5) : DangerLevel;
        ExperienceOrbCount = Math.Min(ExperienceReward, orbCount);
        Description = config.Description;

        var attacks = new List<AttackInstance>();
        foreach (EnemyAttackSlot slot in config.GetAttackSlots())
            attacks.Add(new AttackInstance(slot.definition, slot.rank));
        Attacks = attacks.AsReadOnly();
    }

    internal void SetSummonGrowth(SummonGrowth growth)
    {
        this.growth = growth;
        appliedGrowthRevision = -1;
        RefreshSummonGrowth();
    }

    internal void RefreshSummonGrowth()
    {
        if (growth == null || appliedGrowthRevision == growth.Revision || Health.IsDead)
            return;

        appliedGrowthRevision = growth.Revision;
        var multipliers = growth.GetMultipliers();
        if (multipliers.Health != appliedGrowth.Health)
        {
            float previousMax = Health.Max;
            Health.SetMax(baseMaxHealth * multipliers.Health, refill: false);
            Health.Restore(Health.Max - previousMax);
        }

        foreach (AttackInstance attack in Attacks)
        {
            if (multipliers.Damage != appliedGrowth.Damage)
                attack.SetDamageMultiplier(multipliers.Damage);
            if (multipliers.AttackSpeed != appliedGrowth.AttackSpeed)
                attack.SetAttackSpeedMultiplier(multipliers.AttackSpeed);
        }

        appliedGrowth = multipliers;
    }
}
