using UnityEngine;

internal sealed class ChargeMotion
{
    private enum Phase { Ready, Aiming, Rushing, Recovering }

    private readonly EnemyChargeSettings settings;
    private readonly bool fixedDistance;
    private Phase phase;
    private float remainingTime;
    private Vector2 destination;

    public bool IsReady => phase == Phase.Ready;
    public bool IsAiming => phase == Phase.Aiming;
    public bool IsRushing => phase == Phase.Rushing;
    public bool IsRecovering => phase == Phase.Recovering;
    public bool IsCommitted => IsAiming || IsRushing;
    public Vector2 Direction { get; private set; }
    private Vector2 Origin { get; set; }

    public ChargeMotion(EnemyChargeSettings settings, bool fixedDistance)
    {
        this.settings = settings;
        this.fixedDistance = fixedDistance;
    }

    public bool TryStart(Vector2 position, Vector2 targetPosition, Vector2 targetVelocity, float maxRange)
    {
        Vector2 offset = targetPosition - position;
        float distance = offset.magnitude;
        if (!IsReady || distance < settings.minRange || distance > maxRange || distance <= .001f)
            return false;

        Vector2 lead = fixedDistance ? Vector2.zero :
            Vector2.ClampMagnitude(targetVelocity * settings.anticipation, distance * .5f);
        Origin = position;
        Direction = (offset + lead).normalized;
        Begin(Phase.Aiming, settings.anticipation);
        return true;
    }

    public bool TryGetWindupTelegraph(Vector2 position, float speedMultiplier, out AttackTelegraph telegraph)
    {
        telegraph = default;
        if (!IsAiming)
            return false;

        var shape = fixedDistance ? AttackTelegraphShape.Strip : AttackTelegraphShape.RamStrip;
        float distance = fixedDistance ? settings.distance : settings.speed * settings.duration * speedMultiplier;
        float halfWidth = settings.warningHalfWidth > 0f ? settings.warningHalfWidth : .5f;
        float progress = Mathf.Clamp01(1f - remainingTime / settings.anticipation);
        telegraph = new AttackTelegraph(shape, position, Direction, distance, halfWidth, progress);
        return true;
    }

    public bool Advance(Vector2 position, float seconds, float speedMultiplier, out Vector2 velocity)
    {
        velocity = Vector2.zero;
        remainingTime -= seconds;

        if (phase == Phase.Aiming)
        {
            if (fixedDistance)
                Origin = position;
            if (remainingTime > 0f)
                return true;

            Begin(Phase.Rushing, settings.duration);
            destination = Origin + Direction * settings.distance;
        }

        if (phase == Phase.Rushing)
        {
            if (remainingTime > 0f && TryGetRushVelocity(position, seconds * speedMultiplier, out velocity))
                return true;

            Begin(Phase.Recovering, settings.recovery);
            return true;
        }

        if (phase == Phase.Recovering && remainingTime > 0f)
            return true;

        phase = Phase.Ready;
        return false;
    }

    public void Interrupt()
    {
        if (IsCommitted)
            Begin(Phase.Recovering, settings.recovery);
    }

    public void Reset() => phase = Phase.Ready;

    private bool TryGetRushVelocity(Vector2 position, float step, out Vector2 velocity)
    {
        velocity = Vector2.zero;
        float speed = settings.speed;
        if (fixedDistance)
        {
            float left = Vector2.Dot(destination - position, Direction);
            if (left <= .005f)
                return false;

            if (step > 0f)
                speed = Mathf.Min(speed, left / step);
        }

        velocity = Direction * speed;
        return true;
    }

    private void Begin(Phase next, float duration)
    {
        phase = next;
        remainingTime = duration;
    }
}
