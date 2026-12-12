using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    private const float FragmentRange = 4.5f;
    private const float FragmentScale = .65f;
    private const float BaseFragmentDamage = .45f;
    private const float IgnitionRadiusRatio = .7f;
    private const float GuidanceStart = .28f;
    private const float GuidanceCommit = .72f;

    private readonly HashSet<Health> hitTargets = new();

    private Rigidbody2D body;
    private ProjectileAttackDefinition config;
    private AttackImpact attackImpact;
    private Transform owner;
    private Transform target;
    private Transform model;
    private Transform flightVisual;
    private Vector3 modelRestPosition;
    private Vector3 launchVisualOffset;
    private float visualBlendDistance;
    private Vector2 origin;
    private Vector2 forward;
    private Vector2 lateral;

    private float damage;
    private float range;
    private float speedMultiplier;
    private float fragmentDamage;
    private float explosionRadiusMultiplier;
    private float ignitionDamage;
    private float slowedDamageBonus;
    private float statusRadius;
    private float statusDurationMultiplier;
    private float statusDurationOnMarked;
    private float elapsed;
    private float forwardDistance;
    private float travelled;
    private float initialGuidanceDistance;
    private float previousCurveOffset;
    private int hitCount;
    private int hitLimit;
    private int fragments;
    private CombatTeam ownerTeam;
    private bool launched;
    private bool returning;
    private bool piercingFlight;
    private bool reachedCurveRange;

    internal bool IsFragment { get; private set; }
    private bool FollowsGuidedCurve => initialGuidanceDistance > 0f && !piercingFlight && !IsFragment;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    internal static void Spawn(ProjectileAttackDefinition config, IAttackSource source, AttackImpact impact,
        float damage, float range, Vector3 start, Vector3 emitter, Transform target = null, Vector2? heading = null,
        AttackInstance attack = null)
    {
        if (config.prefab == null)
            return;

        Quaternion rotation = heading.HasValue ? Quaternion.identity : source.Origin.rotation;
        Projectile projectile = Instantiate(config.prefab, start, rotation);
        projectile.Launch(source.Origin, target, source.Team, damage, range, config, impact, emitter, heading, attack);
    }

    public void Launch(
        Transform owner,
        Transform target,
        CombatTeam ownerTeam,
        float damage,
        float range,
        ProjectileAttackDefinition config,
        AttackImpact? impact = null,
        Vector3? emitter = null,
        Vector2? lockedDirection = null,
        AttackInstance attack = null)
    {
        if (body == null)
            body = GetComponent<Rigidbody2D>();

        this.owner = owner;
        this.target = target;
        this.damage = damage;
        this.config = config;
        attackImpact = impact ?? new AttackImpact(config.StatusOnHit, damageType: config.damageType);
        this.range = Mathf.Min(range, config.maxDistance);
        speedMultiplier = config.GetSpeedMultiplier(attack);
        hitLimit = config.impact == ProjectileImpact.Piercing ? Mathf.Max(1, config.maxHits) : 1;
        explosionRadiusMultiplier = 1f;
        ignitionDamage = 0f;
        slowedDamageBonus = 0f;
        statusDurationMultiplier = config.GetStatusDurationMultiplier(ownerTeam);
        statusDurationOnMarked = attack != null && config.statusDurationTrigger != null
            ? attack.Talents.Get(TalentEffect.ProjectileStatusDurationOnMarked, config) : 0f;
        if (attack != null && (config.impact is ProjectileImpact.Single or ProjectileImpact.Piercing))
        {
            int additionalHits = Mathf.Max(0, Mathf.RoundToInt(attack.Talents.Get(TalentEffect.ProjectilePierce, config)));
            hitLimit += additionalHits;
            piercingFlight = additionalHits > 0;
            fragments = Mathf.Clamp(Mathf.RoundToInt(attack.Talents.Get(TalentEffect.ProjectileSplit, config)), 0, 8);
            fragmentDamage = damage * (BaseFragmentDamage + attack.Talents.Get(TalentEffect.ProjectileSplitDamage, config));
            statusRadius = attack.Talents.Get(TalentEffect.ProjectileStatusRadius, config);
        }
        else if (attack != null && (config.impact is ProjectileImpact.Explosion or ProjectileImpact.TimedExplosion))
        {
            explosionRadiusMultiplier += attack.Talents.Get(TalentEffect.ExplosionRadius, config);
            ignitionDamage = damage * attack.Talents.Get(TalentEffect.ExplosionIgnite, config);
            slowedDamageBonus = attack.Talents.Get(TalentEffect.ExplosionAgainstSlowed, config);
        }

        origin = body.position;
        forward = lockedDirection ?? (target != null
            ? ((Vector2)target.position - origin).normalized
            : (Vector2)transform.right);
        lateral = new Vector2(-forward.y, forward.x);
        this.ownerTeam = ownerTeam;

        Vector3 launchPosition = emitter ?? transform.position;
        launchVisualOffset = launchPosition - transform.position;
        float targetDistance = target != null ? Vector2.Distance(origin, target.position) : this.range;
        if (target != null && config.curveHoming && config.motion != ProjectileMotion.Homing)
            initialGuidanceDistance = Mathf.Max(.1f, targetDistance);
        visualBlendDistance = Mathf.Clamp(targetDistance * .7f, .15f, 2.4f);
        if (launchVisualOffset.sqrMagnitude > .0001f)
        {
            model = transform.Find("Visual");
            if (model != null)
            {
                modelRestPosition = model.localPosition;
                model.position += launchVisualOffset;
            }
        }

        if (config.flightEffect != null)
            flightVisual = VfxEffect.Attach(config.flightEffect, transform, launchPosition).transform;

        body.linearVelocity = Vector2.zero;
        body.MoveRotation(Angle(forward));
        launched = true;
    }

    private void LateUpdate()
    {
        if (!launched || launchVisualOffset.sqrMagnitude <= .0001f)
            return;

        // Blend the visual launch point into the ground-plane collision path.
        Vector3 offset = launchVisualOffset * (1f - Mathf.SmoothStep(0f, 1f, travelled / visualBlendDistance));
        if (model != null)
            model.position = transform.TransformPoint(modelRestPosition) + offset;
        if (flightVisual != null)
            flightVisual.position = transform.position + offset;
    }

    private void FixedUpdate()
    {
        if (!launched)
            return;

        if (elapsed >= config.duration)
        {
            EndFlight();
            return;
        }

        elapsed += Time.fixedDeltaTime;

        if (config.motion == ProjectileMotion.Boomerang && returning)
        {
            ReturnToOwner(Time.fixedDeltaTime);
            return;
        }

        if (FollowsGuidedCurve ? reachedCurveRange : travelled >= range)
        {
            if (config.motion == ProjectileMotion.Boomerang && !IsFragment)
                returning = true;
            else
                EndFlight();

            return;
        }

        float progress = Mathf.Clamp01(elapsed / config.duration);

        if (piercingFlight || IsFragment)
        {
            MoveDirect(progress, Time.fixedDeltaTime);
            return;
        }

        switch (config.motion)
        {
            case ProjectileMotion.Homing:
                MoveHoming(progress, Time.fixedDeltaTime);
                break;
            case ProjectileMotion.Boomerang:
                if (progress >= config.returnAt)
                    returning = true;
                else
                    MoveCurve(progress / config.returnAt, Time.fixedDeltaTime);
                break;
            default:
                MoveCurve(progress, Time.fixedDeltaTime);
                break;
        }
    }

    private void MoveCurve(float progress, float deltaTime)
    {
        float step = GetSpeed(progress) * deltaTime;
        forwardDistance = Mathf.Min(range, forwardDistance + step);

        float side = Mathf.Clamp(
            config.lateralOffset.Evaluate(progress),
            -config.maxLateralOffset,
            config.maxLateralOffset);

        if (FollowsGuidedCurve)
        {
            MoveGuidedCurve(step, side - previousCurveOffset);
            previousCurveOffset = side;
            return;
        }

        MoveTo(origin + forward * forwardDistance + lateral * side);
    }

    private void MoveGuidedCurve(float step, float lateralStep)
    {
        float angle = body.rotation;
        if (target != null)
        {
            Vector2 toTarget = (Vector2)target.position - body.position;
            float distance = toTarget.magnitude;
            float approach = Mathf.Max(forwardDistance, initialGuidanceDistance - distance) / initialGuidanceDistance;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GuidanceStart, GuidanceCommit, approach));
            float curveAngle = Angle(forward * step + lateral * lateralStep);
            angle = Mathf.LerpAngle(curveAngle, Angle(toTarget), blend);
            if (blend >= 1f)
                step = Mathf.Min(step, distance);
        }

        float radians = angle * Mathf.Deg2Rad;
        Vector2 direction = new(Mathf.Cos(radians), Mathf.Sin(radians));

        // The arc adds path length, but an enemy at the edge of cast range must still be reachable.
        Vector2 offset = body.position - origin;
        float projection = Vector2.Dot(offset, direction);
        float distanceToRange = Mathf.Sqrt(Mathf.Max(0f,
            projection * projection + range * range - offset.sqrMagnitude)) - projection;
        if (step >= distanceToRange)
        {
            step = Mathf.Max(0f, distanceToRange);
            reachedCurveRange = true;
        }

        MoveTo(body.position + direction * step);
    }

    private void MoveHoming(float progress, float deltaTime)
    {
        float angle = body.rotation;

        if (target != null)
        {
            Vector2 direction = (Vector2)target.position - body.position;
            float desired = Angle(direction);
            angle = Mathf.MoveTowardsAngle(
                angle,
                desired,
                config.homingTurnSpeed.Evaluate(progress) * deltaTime);
        }

        float radians = angle * Mathf.Deg2Rad;
        Vector2 forwardDirection = new(Mathf.Cos(radians), Mathf.Sin(radians));
        float speed = GetSpeed(progress);
        float step = Mathf.Min(speed * deltaTime, range - travelled);

        body.MoveRotation(angle);
        MoveTo(body.position + forwardDirection * step);
    }

    private float GetSpeed(float progress) =>
        config.speed * speedMultiplier * Mathf.Max(0f, config.speedOverLifetime.Evaluate(progress));

    private void MoveDirect(float progress, float deltaTime)
    {
        if (IsFragment && target != null)
        {
            Vector2 toTarget = (Vector2)target.position - body.position;
            if (toTarget.sqrMagnitude > .0001f)
                forward = toTarget.normalized;
        }

        float step = Mathf.Min(GetSpeed(progress) * deltaTime, range - travelled);
        MoveTo(body.position + forward * step);
    }

    private void ReturnToOwner(float deltaTime)
    {
        if (owner == null)
        {
            Finish();
            return;
        }

        Vector2 destination = owner.position;
        Vector2 position = Vector2.MoveTowards(body.position, destination, config.returnSpeed * speedMultiplier * deltaTime);
        MoveTo(position, false);

        if (Vector2.Distance(position, destination) <= 0.2f)
            Finish();
    }

    private void MoveTo(Vector2 position, bool countDistance = true)
    {
        Vector2 direction = position - body.position;

        if (direction.sqrMagnitude > 0f)
            body.MoveRotation(Angle(direction));

        if (countDistance)
            travelled += direction.magnitude;

        body.MovePosition(position);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!launched)
            return;

        Health health = CombatTargets.Get(other, ownerTeam)?.Health;

        if (health == null || !hitTargets.Add(health))
            return;

        switch (config.impact)
        {
            case ProjectileImpact.Explosion:
                Explode();
                break;
            case ProjectileImpact.TimedExplosion:
                ApplyImpact(health, config.pierceDamage);
                SpawnHitEffect();
                break;
            default:
                hitCount++;
                if (ApplyImpact(health, damage))
                {
                    if (statusRadius > 0f && float.IsFinite(statusRadius))
                        SpreadStatus((Vector2)other.bounds.center, health);
                    if (fragments > 0)
                        SpawnFragments(health);
                }
                SpawnHitEffect();
                if (hitCount >= hitLimit)
                    Finish();
                break;
        }
    }

    private void SpreadStatus(Vector2 center, Health impactTarget)
    {
        float radius = statusRadius;
        statusRadius = 0f;
        foreach (var target in CombatTargets.InCircle(center, radius, ownerTeam, ContactFilter2D.noFilter))
            if (target.Health != impactTarget)
                attackImpact.TryApplyStatus(target.Health, StatusDurationScale(target.Health));
    }

    private bool ApplyImpact(Health target, float amount) =>
        attackImpact.Apply(target, amount, StatusDurationScale(target));

    private float StatusDurationScale(Health target) =>
        statusDurationOnMarked > 0f && HasActiveStatus(target, config.statusDurationTrigger)
            ? statusDurationMultiplier * (1f + statusDurationOnMarked) : statusDurationMultiplier;

    private void SpawnFragments(Health impactTarget)
    {
        int count = fragments;
        fragments = 0;
        Vector3 position = transform.position;
        float fragmentRange = Mathf.Min(FragmentRange, config.maxDistance);
        List<CombatTargets.AreaTarget> neighbors = ListPool<CombatTargets.AreaTarget>.Get();
        try
        {
            foreach (var neighbor in CombatTargets.InCircle(position, fragmentRange, ownerTeam, ContactFilter2D.noFilter))
                if (!hitTargets.Contains(neighbor.Health))
                    neighbors.Add(neighbor);

            neighbors.Sort((a, b) => ((Vector2)(a.Position - position)).sqrMagnitude.CompareTo(
                ((Vector2)(b.Position - position)).sqrMagnitude));

            for (int i = 0; i < count; i++)
            {
                Transform neighbor = i < neighbors.Count ? ((Component)neighbors[i].Actor).transform : null;
                Vector2 direction = neighbor != null
                    ? ((Vector2)(neighbor.position - position)).normalized
                    : (Vector2)(Quaternion.Euler(0f, 0f, (i - (count - 1) * .5f) * 55f) * forward);
                if (direction.sqrMagnitude <= .0001f)
                    direction = forward;

                Projectile fragment = Instantiate(config.prefab, position, Quaternion.identity);
                fragment.transform.localScale *= FragmentScale;
                fragment.Launch(owner, neighbor, ownerTeam, fragmentDamage, fragmentRange, config, attackImpact,
                    lockedDirection: direction);
                fragment.speedMultiplier = speedMultiplier;
                fragment.statusDurationOnMarked = statusDurationOnMarked;
                fragment.hitLimit = 1;
                fragment.hitTargets.Add(impactTarget);
                fragment.IsFragment = true;
            }
        }
        finally
        {
            ListPool<CombatTargets.AreaTarget>.Release(neighbors);
        }
    }

    private void Explode()
    {
        launched = false;
        Vector3 position = transform.position;
        float radius = config.explosionRadius * explosionRadiusMultiplier;
        StatusEffectConfig burn = config.StatusOnHit;
        HashSet<Health> blastTargets = null;
        using PooledObject<HashSet<Health>>? blastTargetsLease =
            ignitionDamage > 0f && burn != null && burn.kind == StatusEffectKind.DamageOverTime
                ? HashSetPool<Health>.Get(out blastTargets) : null;
        Vector3? ignitionCenter = null;
        float farthestIgnition = -1f;

        foreach (var target in CombatTargets.InCircle(position, radius, ownerTeam))
        {
            Health health = target.Health;
            blastTargets?.Add(health);
            bool wasBurning = blastTargets != null && HasActiveStatus(health, burn);
            Vector3 targetPosition = target.Position;
            if (!ApplyImpact(health, BlastDamage(health, damage)) || blastTargets == null)
                continue;

            float distance = ((Vector2)(targetPosition - position)).sqrMagnitude;
            if (distance > farthestIgnition && (wasBurning || HasActiveStatus(health, burn)))
            {
                ignitionCenter = targetPosition;
                farthestIgnition = distance;
            }
        }

        SpawnHitEffect(position, explosionRadiusMultiplier);
        if (ignitionCenter.HasValue)
            IgniteNearby(ignitionCenter.Value, radius * IgnitionRadiusRatio, blastTargets);

        Destroy(gameObject);
    }

    private void IgniteNearby(Vector3 position, float radius, HashSet<Health> blastTargets)
    {
        foreach (var target in CombatTargets.InCircle(position, radius, ownerTeam))
            if (!blastTargets.Contains(target.Health))
                ApplyImpact(target.Health, BlastDamage(target.Health, ignitionDamage));

        SpawnHitEffect(position, explosionRadiusMultiplier * IgnitionRadiusRatio);
    }

    private static bool HasActiveStatus(Health target, StatusEffectConfig config)
    {
        foreach (var effect in target.Statuses.Active)
            if (effect.Config == config && !effect.IsExpired)
                return true;

        return false;
    }

    private float BlastDamage(Health target, float amount)
    {
        if (slowedDamageBonus > 0f)
            foreach (var effect in target.Statuses.Active)
                if (effect.Kind == StatusEffectKind.MovementSlow && effect.MovementSpeedMultiplier < 1f)
                    return amount * (1f + slowedDamageBonus);

        return amount;
    }

    private void SpawnHitEffect() => SpawnHitEffect(transform.position, 1f);

    private void SpawnHitEffect(Vector3 position, float scale)
    {
        if (config.hitEffect != null)
        {
            Transform effect = VfxEffect.Spawn(config.hitEffect, position).transform;
            if (scale != 1f)
                effect.localScale *= scale;
        }
    }

    private void EndFlight()
    {
        if (config.impact == ProjectileImpact.TimedExplosion)
            Explode();
        else
            Finish();
    }

    private void Finish()
    {
        launched = false;
        Destroy(gameObject);
    }

    private static float Angle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}
