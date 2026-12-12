using UnityEngine;

public sealed class FireConeAttack : WindupAttack, IAttackTelegraph
{
    private readonly FireConeAttackDefinition definition;
    private Vector2 aimPoint;
    private float radius;
    private float halfAngle;

    public FireConeAttack(FireConeAttackDefinition definition)
    {
        this.definition = definition;
    }

    protected override float? PrepareCast(AttackStats stats)
    {
        Transform target = Source.TargetOrigin;
        Health targetHealth = Source.TargetHealth;
        if (target == null || targetHealth == null || targetHealth.IsDead ||
            stats.range <= 0f || Source.DistanceToTarget > stats.range)
            return null;

        Vector2 origin = Source.Origin.position;
        aimPoint = target.position;
        Vector2 offset = aimPoint - origin;
        AimDirection = offset.sqrMagnitude > .0001f ? offset.normalized : (Vector2)Source.Origin.right;
        radius = stats.range;
        halfAngle = Mathf.Clamp(definition.arcDegrees, 5f, 160f) * .5f;
        return Mathf.Max(.1f, definition.aimSeconds);
    }

    bool IAttackTelegraph.TryGetWindupTelegraph(out AttackTelegraph telegraph)
    {
        telegraph = default;
        if (!IsWindingUp)
            return false;

        Vector2 origin = Source.Origin.position;
        telegraph = new AttackTelegraph(AttackTelegraphShape.Sector, origin, DirectionFrom(origin), radius, halfAngle, WindupProgress);
        return true;
    }

    protected override void Release()
    {
        Vector3 origin = Source.Origin.position;
        Vector2 heading = DirectionFrom(origin);
        FireConeVisual.ShowFlames(origin, heading, radius, halfAngle,
            definition.flameBodyMaterial, definition.flameMaterial, definition.embersPrefab);

        float radiusSquared = radius * radius;
        float minDot = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        foreach (var target in CombatTargets.InCircle(origin, radius, Source.Team, layers: definition.targetLayers))
        {
            Vector2 offset = target.Position - origin;
            if (IsInside(offset, heading, radiusSquared, minDot))
                CastImpact.Apply(target.Health, CastStats.damage);
        }
    }

    private Vector2 DirectionFrom(Vector2 origin)
    {
        Vector2 offset = aimPoint - origin;
        return offset.sqrMagnitude > .0001f ? offset.normalized : AimDirection;
    }

    internal static bool IsInside(Vector2 offset, Vector2 heading, float radiusSquared, float minDot)
    {
        float distanceSquared = offset.sqrMagnitude;
        return distanceSquared <= radiusSquared && (distanceSquared < .000001f ||
            Vector2.Dot(heading, offset) >= minDot * Mathf.Sqrt(distanceSquared));
    }
}
