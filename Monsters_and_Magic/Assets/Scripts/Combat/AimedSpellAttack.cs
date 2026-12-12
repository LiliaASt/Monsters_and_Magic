using UnityEngine;

internal abstract class AimedSpellAttack : WindupAttack
{
    private Transform target;
    private Health targetHealth;

    protected override float? PrepareCast(AttackStats stats)
    {
        if (Source.DistanceToTarget > stats.range)
            return null;

        Transform target = Source.TargetOrigin;
        Health targetHealth = Source.TargetHealth;
        if (target == null || targetHealth == null || targetHealth.IsDead)
            return null;

        this.target = target;
        this.targetHealth = targetHealth;
        AimDirection = ((Vector2)(target.position - Source.Origin.position)).normalized;
        return CastPresentation?.GetReleaseDelay(stats.cooldown) ?? 0f;
    }

    protected override void ClearPreparation()
    {
        target = null;
        targetHealth = null;
    }

    protected override void Release()
    {
        if (target != null && !targetHealth.IsDead)
        {
            Vector3 origin = Source.Origin.position;
            Vector3 emitter = CastPresentation?.Release(origin) ?? origin;
            Cast(target, CastStats, CastImpact, emitter);
        }
    }

    protected abstract void Cast(Transform target, AttackStats stats, AttackImpact impact, Vector3 emitter);
}
