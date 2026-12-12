using UnityEngine;

internal sealed class EnemySteering
{
    private readonly EnemyConfig config;
    private readonly float moveSpeed;
    private readonly float strafeSide;
    private readonly bool weaveApproach;
    private readonly ChargeMotion charge;
    private readonly float sprintStagger;
    private float chargeCooldown;
    private float skitterPhase;
    private readonly FlankMotion flank;
    private readonly Camera flankCamera;
    private float flankCooldown;

    public bool IsAiming => charge?.IsAiming == true;
    public bool CanAttack => !IsFlanking && (charge == null || charge.IsReady || charge.IsRushing);
    public bool CanSeparate => !IsWithdrawing && charge?.IsReady != false;
    public bool HasCommittedMovement => IsFlanking || charge?.IsCommitted == true;
    public bool IsFlanking => flank?.IsActive == true;
    public bool IsWithdrawing => flank?.IsWithdrawing == true;
    public Vector2 FlankDestination => flank?.Destination ?? Vector2.zero;
    public Vector2 ChargeDirection => charge?.Direction ?? Vector2.zero;
    private bool IsDirectionalSprint => config.movement == EnemyMovement.SprintAlongHeading;

    public EnemySteering(EnemyConfig config, float moveSpeed, bool startsRight, bool weaveApproach, Camera camera,
        bool useNativeCharge)
    {
        this.config = config;
        this.moveSpeed = moveSpeed;
        strafeSide = startsRight ? 1f : -1f;
        this.weaveApproach = weaveApproach;
        if (config.movement == EnemyMovement.SkitterApproach)
            skitterPhase = Random.Range(0f, 2f * Mathf.PI);

        if (config.sidestep.enabled)
        {
            flank = new FlankMotion(config.sidestep);
            flankCamera = camera != null ? camera : Camera.main;
            ResetFlank();
        }

        if (useNativeCharge && (config.movement is EnemyMovement.ChargeHero or EnemyMovement.SprintAlongHeading))
            charge = new ChargeMotion(config.charge, IsDirectionalSprint);

        if (charge != null && IsDirectionalSprint)
        {
            int approachIndex = (startsRight ? 0 : 1) + (weaveApproach ? 2 : 0);
            sprintStagger = config.charge.cooldownStagger * (approachIndex / 3f);
            chargeCooldown = sprintStagger;
        }
    }

    public Vector2 GetVelocity(Vector2 position, Vector2 targetPosition, Vector2 targetVelocity,
        Vector2? toAlly, float seconds, float speedMultiplier)
    {
        Vector2 toTarget = targetPosition - position;
        if ((IsFlanking || (flankCamera != null && charge?.IsReady != false)) &&
            TryFlank(position, targetPosition, seconds, out Vector2 flankVelocity))
            return flankVelocity;

        return config.movement switch
        {
            EnemyMovement.KeepDistance => KeepDistance(toTarget, targetVelocity) * moveSpeed,
            EnemyMovement.SupportAllies => Support(toTarget, toAlly) * moveSpeed,
            EnemyMovement.InterceptHero => Intercept(toTarget, targetVelocity) * moveSpeed,
            EnemyMovement.ChargeHero or EnemyMovement.SprintAlongHeading when charge != null =>
                Charge(position, targetPosition, targetVelocity, seconds, speedMultiplier),
            EnemyMovement.ChargeHero or EnemyMovement.SprintAlongHeading =>
                FlankApproach(toTarget, targetVelocity) * moveSpeed,
            EnemyMovement.ArcApproach => ArcApproach(toTarget, targetVelocity),
            EnemyMovement.SkitterApproach => SkitterApproach(toTarget, targetVelocity, seconds),
            _ => toTarget.normalized * moveSpeed,
        };
    }

    private bool TryFlank(Vector2 position, Vector2 targetPosition, float seconds, out Vector2 velocity)
    {
        velocity = Vector2.zero;
        if (!IsFlanking)
        {
            flankCooldown = Mathf.Max(0f, flankCooldown - seconds);
            if (flankCooldown > 0f || !flank.TryStart(position, targetPosition, flankCamera))
                return false;
        }

        if (flank.Advance(position, targetPosition, seconds, out velocity))
            return true;

        ResetFlank();
        return false;
    }

    private void ResetFlank()
    {
        flank.Reset();
        Vector2 delay = config.sidestep.cooldownRange;
        float minimum = Mathf.Max(.1f, delay.x);
        flankCooldown = Random.Range(minimum, Mathf.Max(minimum, delay.y));
    }

    public void InterruptMovement()
    {
        if (IsFlanking)
            ResetFlank();

        if (charge?.IsCommitted == true)
        {
            charge.Interrupt();
            StartSprintCooldown();
        }
    }

    public bool TryGetWindupTelegraph(Vector2 position, float speedMultiplier, out AttackTelegraph telegraph)
    {
        if (charge != null)
            return charge.TryGetWindupTelegraph(position, speedMultiplier, out telegraph);

        telegraph = default;
        return false;
    }

    private Vector2 Intercept(Vector2 toTarget, Vector2 targetVelocity)
    {
        float distance = toTarget.magnitude;
        float travelTime = distance / Mathf.Max(moveSpeed, .1f);
        float lead = Mathf.Min(config.leadSeconds, travelTime * .55f) * Mathf.Clamp01(distance * .5f);
        return (toTarget + targetVelocity * lead).normalized;
    }

    private Vector2 ArcApproach(Vector2 toTarget, Vector2 targetVelocity)
    {
        float distance = toTarget.magnitude;
        Vector2 radial = toTarget.normalized;
        float inner = config.approachDirectDistance;
        float outer = config.approachOuterDistance;
        if (distance <= inner || outer <= inner)
            return radial * moveSpeed;

        float progress = Mathf.InverseLerp(inner, outer, distance);
        float sideways = Mathf.SmoothStep(0f, config.approachSideways, progress) * strafeSide;
        float speed = moveSpeed;
        if (weaveApproach)
        {
            float turn = Mathf.InverseLerp(.23f, .62f, progress);
            sideways *= Mathf.SmoothStep(-1f, 1f, turn);

            if (targetVelocity.sqrMagnitude > .09f)
            {
                float travelTime = distance / Mathf.Max(moveSpeed, .1f);
                float leadSeconds = Mathf.Min(config.leadSeconds, travelTime * .55f);
                Vector2 lead = Vector2.ClampMagnitude(targetVelocity * leadSeconds, distance * .8f);
                float leadWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, (inner + outer) * .5f, distance));
                radial = (toTarget + lead * leadWeight).normalized;
                sideways *= 1f - .7f * leadWeight;
                speed *= Mathf.Lerp(1f, config.interceptionSpeedMultiplier, leadWeight);
            }
        }

        Vector2 tangent = new(-radial.y, radial.x);
        return (radial + tangent * sideways).normalized * speed;
    }

    private Vector2 SkitterApproach(Vector2 toTarget, Vector2 targetVelocity, float seconds)
    {
        skitterPhase = Mathf.Repeat(skitterPhase + seconds * 2.2f, 2f * Mathf.PI);
        float distance = toTarget.magnitude;
        float close = config.preferredDistance;
        float turn = Mathf.InverseLerp(close, close + 1.1f, distance);
        Vector2 lead = Vector2.ClampMagnitude(targetVelocity * config.leadSeconds, distance * .3f) * turn;
        Vector2 advance = (toTarget + lead).normalized;
        Vector2 sideways = new(-advance.y, advance.x);
        float weave = Mathf.Sin(skitterPhase) * .28f * turn;
        Vector2 heading = (advance + sideways * weave).normalized;
        float approach = Mathf.InverseLerp(close, close + .25f, distance);
        return heading * (moveSpeed * approach);
    }

    private Vector2 KeepDistance(Vector2 toTarget, Vector2 targetVelocity)
    {
        float distance = toTarget.magnitude;
        Vector2 radial = toTarget.normalized;
        float preferred = Mathf.Max(config.preferredDistance, .1f);
        float approach = Mathf.Clamp01((distance - preferred) / (preferred * .55f));
        float retreat = Mathf.Clamp01((preferred * .75f - distance) / (preferred * .4f));
        Vector2 lateral = Tangent(radial, targetVelocity) * (1f - approach);
        Vector2 advance = FlankApproach(toTarget, targetVelocity) * approach;
        return Vector2.ClampMagnitude(advance - radial * retreat + lateral, 1f);
    }

    private Vector2 Tangent(Vector2 radial, Vector2 targetVelocity)
    {
        var tangent = new Vector2(-radial.y, radial.x);
        float drift = Vector2.Dot(targetVelocity, tangent);
        float side = config.approachFlankWidth > 0f || Mathf.Abs(drift) <= .3f ? strafeSide : Mathf.Sign(drift);
        return tangent * (side * config.rangedStrafe);
    }

    private Vector2 FlankApproach(Vector2 toTarget, Vector2 targetVelocity)
    {
        float width = config.approachFlankWidth;
        float distance = toTarget.magnitude;
        if (width <= 0f || distance <= config.approachDirectDistance)
            return toTarget.normalized;

        float spread = Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(config.approachDirectDistance, config.approachOuterDistance, distance));
        Vector2 forward = targetVelocity.sqrMagnitude > .09f ? targetVelocity.normalized : toTarget.normalized;
        Vector2 lateral = new Vector2(-forward.y, forward.x) * (width * strafeSide);
        float lead = Mathf.Min(config.leadSeconds, distance / Mathf.Max(moveSpeed, .1f) * .55f);
        if (weaveApproach)
        {
            lateral *= .55f;
            lead *= .65f;
        }

        return (toTarget + (targetVelocity * lead + lateral) * spread).normalized;
    }

    private Vector2 Support(Vector2 toTarget, Vector2? toAlly)
    {
        float preferredDistanceSquared = config.preferredDistance * config.preferredDistance;
        if (toAlly.HasValue)
            return toAlly.Value.sqrMagnitude > preferredDistanceSquared ? toAlly.Value.normalized : Vector2.zero;

        float distance = toTarget.magnitude;
        float preferred = Mathf.Max(.1f, config.preferredDistance);
        float approach = Mathf.Clamp((distance - preferred) / (preferred * .5f), -1f, 1f);
        return toTarget.normalized * approach;
    }

    private Vector2 Charge(Vector2 position, Vector2 targetPosition, Vector2 targetVelocity, float seconds, float speedMultiplier)
    {
        if (chargeCooldown > 0f)
            chargeCooldown -= seconds;

        if (charge.IsReady)
        {
            if (chargeCooldown <= 0f && charge.TryStart(position, targetPosition, targetVelocity, config.charge.maxRange))
                return Vector2.zero;
        }
        else
        {
            bool alreadyRecovering = charge.IsRecovering;
            if (charge.Advance(position, seconds, speedMultiplier, out Vector2 velocity))
            {
                if (!alreadyRecovering && charge.IsRecovering)
                    StartSprintCooldown();
                return velocity;
            }
        }

        return FlankApproach(targetPosition - position, targetVelocity) * moveSpeed;
    }

    private void StartSprintCooldown()
    {
        if (IsDirectionalSprint)
            chargeCooldown = config.charge.cooldown + sprintStagger;
    }
}
