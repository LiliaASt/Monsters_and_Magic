using UnityEngine;

internal sealed class PredictiveProjectileAttack : WindupAttack
{
    private readonly ProjectileAttackDefinition definition;
    private readonly PredictiveAimSettings defaultSettings;
    private readonly PredictiveAimSettings playerSettings;
    private readonly bool staggerEnemyOnly;
    private PredictiveAimSettings settings;
    private Transform guidanceTarget;

    public PredictiveProjectileAttack(ProjectileAttackDefinition definition, PredictiveAimSettings settings,
        bool staggerEnemyOnly = false, PredictiveAimSettings playerSettings = null)
    {
        this.definition = definition;
        defaultSettings = settings;
        this.playerSettings = playerSettings;
        this.staggerEnemyOnly = staggerEnemyOnly;
    }

    public override void Initialize(IAttackSource source, AttackInstance attack)
    {
        base.Initialize(source, attack);
        settings = source.Team == CombatTeam.Player && playerSettings != null ? playerSettings : defaultSettings;
        if (staggerEnemyOnly ? source.Team == CombatTeam.Enemy : settings.initialCooldownJitter > 0f)
            attack.StartCooldown(Random.Range(0f, settings.initialCooldownJitter));
    }

    protected override float? PrepareCast(AttackStats stats)
    {
        Transform target = Source.TargetOrigin;
        if (target == null || Source.TargetHealth is not { IsDead: false } || definition.prefab == null)
            return null;

        var targetBody = target.GetComponent<Rigidbody2D>();
        Vector2 position = targetBody != null ? targetBody.position : (Vector2)target.position;
        Vector2 velocity = targetBody != null ? targetBody.linearVelocity : Vector2.zero;
        Vector2 offset = position - (Vector2)Source.Origin.position;
        float distance = offset.magnitude;
        if (distance <= settings.minimumRange || distance > stats.range)
            return null;

        float windup = Mathf.Max(.05f, Mathf.Max(settings.windup, CastPresentation?.GetReleaseDelay() ?? 0f));
        AimDirection = PredictDirection(offset, velocity, windup, GetFlightRange(stats));
        guidanceTarget = definition.motion == ProjectileMotion.Homing || definition.curveHoming ? target : null;
        return windup;
    }

    private float GetFlightRange(AttackStats stats) =>
        settings.useFullTravelDistance ? definition.maxDistance : Mathf.Min(stats.range, definition.maxDistance);

    private Vector2 PredictDirection(Vector2 offset, Vector2 velocity, float windup, float flightRange)
    {
        Vector2 atRelease = offset + velocity * windup;
        float speed = Mathf.Max(.1f, definition.speed * definition.GetSpeedMultiplier(Attack));
        float maxFlight = Mathf.Min(definition.duration, flightRange / speed);
        float distanceSquared = atRelease.sqrMagnitude;
        float radialMotion = Vector2.Dot(atRelease, velocity);
        float speedAdvantage = Mathf.Max(0f, speed * speed - velocity.sqrMagnitude);
        // Lead from the release time and hold that heading throughout the visible windup.
        float closing = Mathf.Sqrt(radialMotion * radialMotion + speedAdvantage * distanceSquared) - radialMotion;
        float flight = closing > .0001f ? Mathf.Min(distanceSquared / closing, maxFlight) : maxFlight;
        Vector2 aim = atRelease + velocity * flight;
        return aim.sqrMagnitude > .0001f ? aim.normalized : offset.normalized;
    }

    protected override void Release()
    {
        Vector3 origin = Source.Origin.position;
        float flightRange = GetFlightRange(CastStats);
        float launchOffset = Mathf.Min(settings.spawnAdvance, Mathf.Min(CastStats.range, flightRange) * .25f);
        Vector3 start = origin + (Vector3)AimDirection * launchOffset;
        Vector3 fallback = start + settings.visualOffset;
        Vector3 emitter = CastPresentation?.Release(fallback) ?? fallback;
        Projectile.Spawn(definition, Source, CastImpact, CastStats.damage, flightRange - launchOffset,
            start, emitter, guidanceTarget, AimDirection, Attack);
    }

    protected override void ClearPreparation() => guidanceTarget = null;
}
