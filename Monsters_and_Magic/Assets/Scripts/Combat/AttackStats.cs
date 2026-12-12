using System;
using UnityEngine;

[Serializable]
public class AttackStats
{
    public float damage = 5f;
    public float range = 2f;
    public float cooldown = 1f;
    [Min(0.01f)] public float statusDurationMultiplier = 1f;
    [Min(0.01f)] public float statusAmountMultiplier = 1f;
    [Range(-1f, 1f)] public float statusChanceBonus;

    internal float StatusAmountMultiplier => statusAmountMultiplier > 0f ? statusAmountMultiplier : 1f;

    public AttackStats Copy()
    {
        return new AttackStats
        {
            damage = damage,
            range = range,
            cooldown = cooldown,
            statusDurationMultiplier = statusDurationMultiplier,
            statusAmountMultiplier = statusAmountMultiplier,
            statusChanceBonus = statusChanceBonus
        };
    }
}
