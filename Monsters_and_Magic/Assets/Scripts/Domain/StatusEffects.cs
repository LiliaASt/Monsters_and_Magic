using System;
using System.Collections.Generic;

public sealed class StatusEffects
{
    private readonly Health target;
    private readonly List<ActiveStatusEffect> active = new();

    public IReadOnlyList<ActiveStatusEffect> Active { get; }

    public float MovementSpeedMultiplier
    {
        get
        {
            float multiplier = 1f;
            foreach (ActiveStatusEffect effect in active)
                multiplier = Math.Min(multiplier, effect.MovementSpeedMultiplier);

            return multiplier;
        }
    }

    public bool IsStunned
    {
        get
        {
            foreach (ActiveStatusEffect effect in active)
                if (effect.IsStunned)
                    return true;

            return false;
        }
    }

    public event Action Changed;
    public event Action<ActiveStatusEffect> StunTriggered;

    internal StatusEffects(Health target)
    {
        this.target = target;
        Active = active.AsReadOnly();
    }

    public bool TryApply(StatusEffectConfig config, float randomRoll,
        float durationMultiplier = 1f, float amountMultiplier = 1f, float chanceBonus = 0f) =>
        TryApply(config, randomRoll, durationMultiplier, amountMultiplier, chanceBonus, null);

    internal bool TryApply(StatusEffectConfig config, float randomRoll, float durationMultiplier,
        float amountMultiplier, float chanceBonus, AttackInstance sourceAttack,
        Action<ActiveStatusEffect> onHostDefeated = null)
    {
        if (config == null || target.IsDead || (target.IsInvulnerable && !config.isPositive) ||
            !PassesRoll(config.applicationChance + chanceBonus, randomRoll))
            return false;

        if (config.kind == StatusEffectKind.DamageShield)
            return AddDamageShield(config, null);

        float duration = config.duration * durationMultiplier;
        bool slowsMovement = config.kind == StatusEffectKind.MovementSlow;
        float amount = (slowsMovement ? config.movementSlow : config.amountPerTick) * amountMultiplier;
        float stunDuration = config.stunDuration * amountMultiplier;
        if (!float.IsFinite(duration) || duration <= 0f ||
            (config.HasPeriodicTicks && (!float.IsFinite(config.tickInterval) || config.tickInterval < 0.01f)) ||
            !float.IsFinite(amount) || amount < 0f ||
            !float.IsFinite(stunDuration) || stunDuration < 0f)
            return false;

        ActiveStatusEffect applied = Find(config, sourceAttack);
        if (applied == null)
        {
            applied = new ActiveStatusEffect(config, duration, amount, stunDuration,
                sourceAttack: sourceAttack, onHostDefeated: onHostDefeated);
            active.Add(applied);
        }
        else
        {
            applied.Refresh(duration, amount, stunDuration, onHostDefeated);
        }
        NotifyApplied(applied);
        return true;
    }

    internal ActiveStatusEffect Find(StatusEffectConfig config, AttackInstance sourceAttack)
    {
        foreach (ActiveStatusEffect effect in active)
            if (effect.Config == config && effect.SourceAttack == sourceAttack && !effect.IsExpired)
                return effect;

        return null;
    }

    internal bool HasActive(StatusEffectKind kind)
    {
        foreach (ActiveStatusEffect effect in active)
            if (effect.Kind == kind && !effect.IsExpired)
                return true;

        return false;
    }

    internal bool TryTransferPendingDamage(ActiveStatusEffect effect)
    {
        if (target.IsDead || target.IsInvulnerable || !(effect.PendingPeriodicDamage > 0f) ||
            Find(effect.Config, effect.SourceAttack) != null)
            return false;

        // The remaining duration and next tick move together. Only a fresh hit can spread again.
        active.Add(effect.CopyPendingDamage());
        Changed?.Invoke();
        return true;
    }

    internal void Remove(ActiveStatusEffect effect)
    {
        if (active.Remove(effect))
            Changed?.Invoke();
    }

    internal void HandleHostDefeated()
    {
        foreach (ActiveStatusEffect effect in active)
            if (effect.OnHostDefeated != null && effect.PendingPeriodicDamage > 0f)
                effect.OnHostDefeated(effect);
    }

    private void NotifyApplied(ActiveStatusEffect effect)
    {
        Changed?.Invoke();
        if (effect.Kind == StatusEffectKind.Stun && effect.IsStunned)
            StunTriggered?.Invoke(effect);
    }

    internal bool TryApplyDamageShield(StatusEffectConfig config, Action onConsumed)
    {
        return config != null && config.kind == StatusEffectKind.DamageShield && !target.IsDead &&
            AddDamageShield(config, onConsumed);
    }

    private bool AddDamageShield(StatusEffectConfig config, Action onConsumed)
    {
        foreach (ActiveStatusEffect effect in active)
            if (effect.Kind == StatusEffectKind.DamageShield)
                return false;

        active.Add(new ActiveStatusEffect(config, float.PositiveInfinity, 0f, 0f, onConsumed));
        Changed?.Invoke();
        return true;
    }

    internal bool TryBlockDamage()
    {
        for (int i = 0; i < active.Count; i++)
        {
            ActiveStatusEffect effect = active[i];
            if (effect.Kind != StatusEffectKind.DamageShield)
                continue;

            active.RemoveAt(i);
            effect.ShieldConsumed?.Invoke();
            Changed?.Invoke();
            return true;
        }

        return false;
    }

    internal void Tick(float seconds, Func<float> random)
    {
        double remaining = seconds;
        while (remaining > 0d && active.Count > 0 && !target.IsDead)
        {
            // Advance together so damaging and healing ticks keep their order on long frames.
            double step = remaining;
            foreach (ActiveStatusEffect effect in active)
                step = Math.Min(step, effect.UntilBoundary);

            foreach (ActiveStatusEffect effect in active)
                effect.Advance(step);
            remaining -= step;

            int countAtBoundary = active.Count;
            for (int i = 0; i < countAtBoundary && i < active.Count && !target.IsDead;)
            {
                ActiveStatusEffect effect = active[i];
                if (effect.IsTickDue)
                {
                    effect.ScheduleNextTick();
                    ApplyTick(effect, random);
                }

                // A damaging tick may remove a shield earlier in the list and shift the next effect.
                if (i < active.Count && active[i] == effect)
                    i++;
            }

            if (active.RemoveAll(effect => effect.IsExpired) > 0)
                Changed?.Invoke();
        }
    }

    private void ApplyTick(ActiveStatusEffect effect, Func<float> random)
    {
        switch (effect.Kind)
        {
            case StatusEffectKind.DamageOverTime:
                target.TakeDamage(effect.Amount, DamageType.Magical);
                break;
            case StatusEffectKind.HealOverTime:
                target.Restore(effect.Amount);
                break;
            case StatusEffectKind.IntermittentStun:
                if (!effect.IsExpired && effect.StunChancePerTick > 0f && effect.StunDuration > 0d &&
                    PassesRoll(effect.StunChancePerTick, random()) && effect.BeginStun())
                    StunTriggered?.Invoke(effect);
                break;
        }
    }

    internal void Clear()
    {
        if (active.Count == 0)
            return;

        active.Clear();
        Changed?.Invoke();
    }

    private static bool PassesRoll(float chance, float roll)
    {
        return roll >= 0f && roll <= 1f && (chance >= 1f || roll < chance);
    }
}
