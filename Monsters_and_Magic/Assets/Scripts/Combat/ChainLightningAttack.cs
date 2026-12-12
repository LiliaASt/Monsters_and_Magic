using System.Collections.Generic;
using UnityEngine;

internal sealed class ChainLightningAttack : AimedSpellAttack
{
    private readonly ChainLightningAttackDefinition definition;

    public ChainLightningAttack(ChainLightningAttackDefinition definition)
    {
        this.definition = definition;
    }

    protected override void Cast(Transform target, AttackStats stats, AttackImpact impact, Vector3 emitter)
    {
        IDamageable current = target.GetComponentInParent<IDamageable>();
        if (current?.Health is not { IsDead: false })
            return;

        var visited = new HashSet<Health>();
        Vector3 previous = emitter;
        int extraTargets = Mathf.Max(0, Mathf.RoundToInt(Attack.Talents.Get(TalentEffect.ChainTargets, definition)));
        int bonusOnSlowed = Mathf.Max(0, Mathf.RoundToInt(Attack.Talents.Get(TalentEffect.ChainOnSlowed, definition)));
        int targetCount = definition.chainTargets + extraTargets;

        for (int i = 0; i < targetCount; i++)
        {
            visited.Add(current.Health);
            Vector3 position = ((Component)current).transform.position;

            ShowArc(previous, position);
            if (definition.hitEffect != null)
                VfxEffect.Spawn(definition.hitEffect, position);

            bool slowed = bonusOnSlowed > 0 && IsSlowed(current.Health);
            if (impact.Apply(current.Health, stats.damage) && slowed)
            {
                targetCount += bonusOnSlowed;
                bonusOnSlowed = 0;
            }

            previous = position;
            current = FindNext(position, visited);

            if (current == null)
                break;
        }
    }

    private static bool IsSlowed(Health health)
    {
        foreach (ActiveStatusEffect status in health.Statuses.Active)
            if (status.Kind == StatusEffectKind.MovementSlow && status.MovementSpeedMultiplier < 1f)
                return true;

        return false;
    }

    private IDamageable FindNext(Vector3 position, HashSet<Health> visited)
    {
        IDamageable nearest = null;
        float best = definition.chainRadius * definition.chainRadius;

        foreach (var candidate in CombatTargets.InCircle(position, definition.chainRadius, Source.Team))
        {
            if (visited.Contains(candidate.Health))
                continue;

            float distance = (candidate.Position - position).sqrMagnitude;

            if (distance >= best)
                continue;

            nearest = candidate.Actor;
            best = distance;
        }

        return nearest;
    }

    private void ShowArc(Vector3 from, Vector3 to)
    {
        if (definition.arcPrefab == null)
            return;

        VfxEffect arc = VfxEffect.Spawn(definition.arcPrefab, from);
        LightningArcAnimator animator = arc.GetComponent<LightningArcAnimator>();
        if (animator != null)
            animator.Initialize(from, to, definition.arcSegments, definition.arcJitter);

        arc.ExpireAfter(definition.arcLifetime);
    }
}
