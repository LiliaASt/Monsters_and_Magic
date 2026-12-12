using UnityEngine;

public abstract class WindupAttack : IWindupAttack
{
    private float duration;
    private float remaining;

    protected AttackInstance Attack { get; private set; }
    protected IAttackSource Source { get; private set; }
    protected ICastPresentation CastPresentation { get; private set; }
    protected AttackStats CastStats { get; private set; }
    protected AttackImpact CastImpact { get; private set; }
    protected virtual bool IsCasterAvailable => true;
    protected float WindupProgress => IsWindingUp ? 1f - remaining / duration : 1f;

    public bool IsWindingUp => remaining > 0f;
    public Vector2 AimDirection { get; protected set; }

    public virtual void Initialize(IAttackSource source, AttackInstance attack)
    {
        Source = source;
        CastPresentation = source.Origin.GetComponent<ICastPresentation>();
        Attack = attack;
    }

    public bool Tick()
    {
        float deltaTime = Time.deltaTime;
        Attack.TickCooldown(deltaTime);

        if (!IsCasterAvailable)
        {
            CancelWindup();
            return false;
        }

        if (IsWindingUp)
        {
            if (Source.Health.IsDead || Source.Health.Statuses.IsStunned)
            {
                CancelWindup();
                return false;
            }

            remaining -= deltaTime;
            if (!IsWindingUp)
                CompleteCast();
            return false;
        }

        if (!Attack.CanCast(Source))
            return false;

        AttackStats stats = Attack.Stats;
        float? windup = PrepareCast(stats);
        if (!windup.HasValue)
            return false;

        CastStats = stats;
        CastImpact = Attack.Impact;
        duration = remaining = windup.Value;
        Attack.StartCooldown(stats.cooldown);
        if (!IsWindingUp)
            CompleteCast();
        return true;
    }

    public void CancelWindup()
    {
        remaining = 0f;
        ClearPreparation();
    }

    private void CompleteCast()
    {
        Release();
        CancelWindup();
    }

    // Return the delay for a prepared cast, zero for release this tick, or null if aiming fails.
    protected abstract float? PrepareCast(AttackStats stats);
    protected abstract void Release();
    protected virtual void ClearPreparation() { }
}
