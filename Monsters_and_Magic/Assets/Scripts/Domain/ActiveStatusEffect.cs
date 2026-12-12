using System;

public sealed class ActiveStatusEffect
{
    private const double TickTolerance = 0.000001;
    private readonly double tickInterval;
    private double duration;
    private double remaining;
    private double untilTick;
    private double stunRemaining;

    public StatusEffectConfig Config { get; }
    public float RemainingSeconds => (float)remaining;
    public float RemainingRatio => Kind == StatusEffectKind.DamageShield ? 0f : (float)(remaining / duration);

    internal StatusEffectKind Kind { get; }
    internal float Amount { get; private set; }
    internal float MovementSpeedMultiplier => IsExpired ? 1f : Kind switch
    {
        StatusEffectKind.Immobilized or StatusEffectKind.Stun => 0f,
        StatusEffectKind.MovementSlow => 1f - Math.Clamp(Amount, 0f, .9f),
        _ => 1f
    };
    internal float StunChancePerTick { get; }
    internal double StunDuration { get; private set; }
    internal double UntilBoundary => Math.Min(remaining, untilTick);
    internal bool IsTickDue => untilTick <= TickTolerance;
    internal bool IsExpired => remaining <= TickTolerance;
    internal bool IsStunned => Kind == StatusEffectKind.Stun ? !IsExpired : stunRemaining > TickTolerance;
    internal Action ShieldConsumed { get; }
    internal AttackInstance SourceAttack { get; }
    internal Action<ActiveStatusEffect> OnHostDefeated { get; private set; }

    internal float PendingPeriodicDamage
    {
        get
        {
            if (Kind != StatusEffectKind.DamageOverTime || IsExpired || untilTick > remaining + TickTolerance)
                return 0f;

            double ticks = 1d + Math.Floor((remaining - untilTick + TickTolerance) / tickInterval);
            return (float)(ticks * Amount);
        }
    }

    internal ActiveStatusEffect(StatusEffectConfig config, float duration, float amount, float stunDuration,
        Action shieldConsumed = null, AttackInstance sourceAttack = null,
        Action<ActiveStatusEffect> onHostDefeated = null)
    {
        Config = config;
        Kind = config.kind;
        ShieldConsumed = shieldConsumed;
        SourceAttack = sourceAttack;
        tickInterval = config.HasPeriodicTicks ? config.tickInterval : double.PositiveInfinity;
        untilTick = tickInterval;
        StunChancePerTick = config.stunChancePerTick;
        Refresh(duration, amount, stunDuration, onHostDefeated);
    }

    private ActiveStatusEffect(ActiveStatusEffect effect)
    {
        Config = effect.Config;
        Kind = effect.Kind;
        Amount = effect.Amount;
        SourceAttack = effect.SourceAttack;
        duration = effect.duration;
        remaining = effect.remaining;
        tickInterval = effect.tickInterval;
        untilTick = effect.untilTick;
    }

    internal ActiveStatusEffect CopyPendingDamage() => new(this);

    internal void Refresh(float incomingDuration, float amount, float stunDuration,
        Action<ActiveStatusEffect> onHostDefeated = null)
    {
        if (incomingDuration >= remaining)
            duration = remaining = incomingDuration;

        Amount = Math.Max(Amount, amount);
        StunDuration = Math.Max(StunDuration, stunDuration);
        OnHostDefeated = onHostDefeated;
    }

    internal void Advance(double seconds)
    {
        remaining = Math.Max(0d, remaining - seconds);
        untilTick -= seconds;
        stunRemaining = Math.Max(0d, stunRemaining - seconds);
    }

    internal void ScheduleNextTick()
    {
        untilTick += tickInterval;
    }

    internal bool BeginStun()
    {
        double length = Math.Min(remaining, StunDuration);
        if (length <= TickTolerance)
            return false;

        stunRemaining = Math.Max(stunRemaining, length);
        return true;
    }
}
