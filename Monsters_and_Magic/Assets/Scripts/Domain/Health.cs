using System;
using System.Collections.Generic;

public enum DamageType
{
    Physical,
    Magical
}

public class Health
{
    private float max;
    private float regen;
    private readonly float hitProtection;
    private HashSet<object> invulnerabilitySources;

    public float Max => max;
    public float Current { get; private set; }
    public float Regen => regen;
    public float Armor { get; private set; }
    public float PhysicalDamageReduction => GetPhysicalDamageReduction(Armor);
    public bool IsDead => Current <= 0f;
    public bool IsInvulnerable => invulnerabilitySources is { Count: > 0 };
    public float HitProtectionRemaining { get; private set; }
    public StatusEffects Statuses { get; }

    public event Action<float> Damaged;
    public event Action<float> Restored;
    public event Action Died;

    public Health(float max, float regen = 0f, float hitProtection = 0f, float armor = 0f)
    {
        this.max = MathF.Max(1f, max);
        this.regen = MathF.Max(0f, regen);
        this.hitProtection = float.IsFinite(hitProtection) ? MathF.Max(0f, hitProtection) : 0f;
        SetArmor(armor);
        Current = this.max;
        Statuses = new StatusEffects(this);
    }

    public void Tick(float deltaTime)
    {
        if (IsDead || !(deltaTime > 0f) || !float.IsFinite(deltaTime))
            return;

        HitProtectionRemaining = MathF.Max(0f, HitProtectionRemaining - deltaTime);
        if (regen > 0f)
            Restore(regen * deltaTime);
    }

    public void TakeDamage(float amount, DamageType damageType = DamageType.Physical) =>
        TryTakeDamage(amount, damageType);

    internal void SetInvulnerability(object source, bool active)
    {
        if (active)
            (invulnerabilitySources ??= new HashSet<object>()).Add(source);
        else
            invulnerabilitySources?.Remove(source);
    }

    internal bool TryTakeDamage(float amount, DamageType damageType = DamageType.Physical,
        float bonusMagicalDamage = 0f)
    {
        if (IsDead || !(amount > 0f) || !float.IsFinite(amount) ||
            bonusMagicalDamage < 0f || !float.IsFinite(amount + bonusMagicalDamage) ||
            IsInvulnerable || HitProtectionRemaining > 0f || Statuses.TryBlockDamage())
            return false;

        if (damageType == DamageType.Physical)
            amount /= 1f + Armor;
        amount += bonusMagicalDamage;

        Current = MathF.Max(0f, Current - amount);
        bool lethal = IsDead;
        if (!lethal)
            HitProtectionRemaining = hitProtection;
        Damaged?.Invoke(amount);

        if (lethal && IsDead)
        {
            Statuses.HandleHostDefeated();
            Statuses.Clear();
            Died?.Invoke();
        }
        return true;
    }

    public void Restore(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        float before = Current;
        Current = MathF.Min(max, Current + amount);

        float restored = Current - before;
        if (restored > 0f)
            Restored?.Invoke(restored);
    }

    public void SetMax(float value, bool refill = true)
    {
        max = MathF.Max(1f, value);
        Current = refill ? max : MathF.Min(Current, max);
    }

    public void AddMax(float bonus, bool restoreBonus = false)
    {
        SetMax(max + bonus);
        if (restoreBonus)
            Restore(bonus);
    }

    public void SetRegen(float value)
    {
        regen = MathF.Max(0f, value);
    }

    public void SetArmor(float value) => Armor = NormalizeArmor(value);

    public static float GetPhysicalDamageReduction(float armor)
    {
        armor = NormalizeArmor(armor);
        return armor / (1f + armor);
    }

    private static float NormalizeArmor(float armor) => float.IsFinite(armor) ? MathF.Max(0f, armor) : 0f;
}
