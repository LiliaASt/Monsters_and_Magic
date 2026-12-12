using System.Collections.Generic;
using UnityEngine;

public sealed class RegenerationAuraAttack : IAttack
{
    private readonly RegenerationAuraAttackDefinition definition;
    private readonly List<Health> allies = new();
    private IAttackSource source;
    private AttackInstance attack;

    public RegenerationAuraAttack(RegenerationAuraAttackDefinition definition)
    {
        this.definition = definition;
    }

    public void Initialize(IAttackSource source, AttackInstance attack)
    {
        this.source = source;
        this.attack = attack;
    }

    public bool Tick()
    {
        attack.TickCooldown(Time.deltaTime);

        Health caster = source.Health;
        AttackStats stats = attack.Stats;
        StatusEffectConfig regeneration = definition.regeneration;
        if (attack.IsCoolingDown || caster.IsDead || caster.Statuses.IsStunned ||
            regeneration == null || !regeneration.isPositive || regeneration.kind != StatusEffectKind.HealOverTime ||
            !float.IsFinite(stats.range) || stats.range <= 0f)
            return false;

        Vector3 position = source.Origin.position;
        bool needsHealing = caster.Current < caster.Max;
        allies.Add(caster);
        foreach (var target in CombatTargets.InCircle(position, stats.range, source.Team, ContactFilter2D.noFilter, alliesOnly: true))
        {
            Health health = target.Health;
            if (health == caster)
                continue;

            allies.Add(health);
            needsHealing |= health.Current < health.Max;
        }

        if (needsHealing)
        {
            attack.StartCooldown(stats.cooldown);
            var impact = new AttackImpact(regeneration, stats);
            foreach (Health ally in allies)
                impact.TryApplyStatus(ally);

            if (definition.castEffect != null)
                VfxEffect.Spawn(definition.castEffect, position);
        }

        allies.Clear();
        return needsHealing;
    }
}
