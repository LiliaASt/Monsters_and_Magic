using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class MeleeAttack : IAttack
{
    private readonly MeleeAttackDefinition definition;
    private readonly List<(CombatTargets.AreaTarget Target, float DistanceSquared)> cleaveTargets;
    private IAttackSource source;
    private AttackInstance attack;
    private Collider2D attackerCollider;

    public MeleeAttack(MeleeAttackDefinition definition)
    {
        this.definition = definition;
        if (definition.cleaveTargets > 0 && definition.cleaveRadius > 0f && float.IsFinite(definition.cleaveRadius) &&
            definition.cleaveStrength > 0f && float.IsFinite(definition.cleaveStrength))
            cleaveTargets = new();
    }

    public void Initialize(IAttackSource source, AttackInstance attack)
    {
        this.source = source;
        this.attack = attack;
        attackerCollider = source.Origin.GetComponent<Collider2D>();
    }

    public bool Tick()
    {
        attack.TickCooldown(Time.deltaTime);
        AttackStats stats = attack.Stats;

        if (!attack.CanCast(source))
            return false;

        Health targetHealth = source.TargetHealth;
        Transform targetOrigin = source.TargetOrigin;
        if (targetHealth == null || targetHealth.IsDead || targetOrigin == null)
            return false;

        float range = stats.range * (1f + attack.Talents.Get(TalentEffect.PoisonRange, definition));
        if (!(range > 0f) || !float.IsFinite(range) ||
            !targetOrigin.TryGetComponent(out Collider2D hurtbox) || !hurtbox.isActiveAndEnabled ||
            !WithinReach(hurtbox, range))
            return false;

        attack.StartCooldown(stats.cooldown);
        Vector3 impactPosition = targetOrigin.position;
        Hit(targetHealth, targetOrigin, stats, 1f);
        if (cleaveTargets != null)
            Cleave(targetHealth, impactPosition, stats);
        return true;
    }

    private void Cleave(Health primary, Vector2 center, AttackStats stats)
    {
        float radiusSquared = definition.cleaveRadius * definition.cleaveRadius;
        foreach (var target in CombatTargets.InCircle(center, definition.cleaveRadius, source.Team, ContactFilter2D.noFilter))
        {
            float distanceSquared = ((Vector2)target.Position - center).sqrMagnitude;
            if (target.Health != primary && distanceSquared <= radiusSquared)
                cleaveTargets.Add((target, distanceSquared));
        }

        cleaveTargets.Sort((left, right) => left.DistanceSquared.CompareTo(right.DistanceSquared));
        int count = Math.Min(cleaveTargets.Count, definition.cleaveTargets);
        for (int i = 0; i < count; i++)
        {
            var target = cleaveTargets[i].Target;
            Hit(target.Health, ((Component)target.Actor).transform, stats, definition.cleaveStrength);
        }
        cleaveTargets.Clear();
    }

    private void Hit(Health target, Transform targetOrigin, AttackStats stats, float strength)
    {
        if (ApplyHit(target, targetOrigin, stats, strength) && definition.hitEffect != null)
            VfxEffect.Spawn(definition.hitEffect, targetOrigin.position);
    }

    private bool ApplyHit(Health target, Transform targetOrigin, AttackStats stats, float strength)
    {
        float damage = stats.damage * strength;
        float immobilizedBonus = attack.Talents.Get(TalentEffect.BiteAgainstImmobilized, definition);
        if (immobilizedBonus > 0f && target.Statuses.HasActive(StatusEffectKind.Immobilized))
            damage *= 1f + immobilizedBonus;

        StatusEffectConfig poison = definition.StatusOnHit;
        if (poison == null || poison.kind != StatusEffectKind.DamageOverTime)
            return attack.Impact.Apply(target, damage);

        float damageMultiplier = attack.Talents.Get(TalentEffect.PoisonConsume, definition);
        float spreadRadius = attack.Talents.Get(TalentEffect.PoisonSpread, definition);
        float durationBonus = attack.Talents.Get(TalentEffect.PoisonDuration, definition);

        ActiveStatusEffect activePoison = damageMultiplier > 0f ? target.Statuses.Find(poison, attack) : null;
        float bonusDamage = (activePoison?.PendingPeriodicDamage ?? 0f) * damageMultiplier * strength;
        if (!target.TryTakeDamage(damage, definition.damageType, bonusDamage))
            return false;

        if (activePoison != null)
        {
            target.Statuses.Remove(activePoison);
        }
        else if (!target.IsDead)
        {
            float duration = stats.statusDurationMultiplier > 0f ? stats.statusDurationMultiplier : 1f;
            Action<ActiveStatusEffect> onHostDefeated = spreadRadius > 0f
                ? effect => SpreadPoison(effect, targetOrigin, spreadRadius) : null;
            target.Statuses.TryApply(poison, Random.value, duration * (1f + durationBonus),
                stats.StatusAmountMultiplier * strength, stats.statusChanceBonus, attack, onHostDefeated);
        }

        return true;
    }

    private void SpreadPoison(ActiveStatusEffect effect, Transform victim, float radius)
    {
        if (victim == null)
            return;

        Vector2 center = victim.position;
        Health closest = null;
        float bestDistance = radius * radius;
        foreach (CombatTargets.AreaTarget candidate in CombatTargets.InCircle(center, radius, source.Team,
                     ContactFilter2D.noFilter))
        {
            Health health = candidate.Health;
            float distance = ((Vector2)candidate.Position - center).sqrMagnitude;
            if (distance > bestDistance || (closest != null && distance == bestDistance) || health.IsInvulnerable ||
                health.Statuses.Find(effect.Config, attack) != null)
                continue;

            closest = health;
            bestDistance = distance;
        }

        closest?.Statuses.TryTransferPendingDamage(effect);
    }

    private bool WithinReach(Collider2D target, float range)
    {
        Vector2 origin = source.Origin.position;
        if ((target.ClosestPoint(origin) - origin).sqrMagnitude <= range * range)
            return true;

        // A short bite still reaches a target already touching a larger caster's solid body.
        if (attackerCollider == null || !attackerCollider.isActiveAndEnabled)
            return false;

        ColliderDistance2D separation = attackerCollider.Distance(target);
        return separation.isValid && separation.distance <= Physics2D.defaultContactOffset * 2f;
    }
}
