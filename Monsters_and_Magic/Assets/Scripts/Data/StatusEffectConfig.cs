using UnityEngine;

public enum StatusEffectKind
{
    DamageOverTime,
    IntermittentStun,
    HealOverTime,
    MovementSlow,
    DamageShield,
    Immobilized,
    Stun
}

public enum StatusVfxAttachment
{
    Body,
    Feet
}

[CreateAssetMenu(fileName = "StatusEffect", menuName = "Monsters and Magic/Status Effect")]
public sealed class StatusEffectConfig : ScriptableObject
{
    public string id;
    public string displayName;
    public StatusEffectKind kind;
    public bool isPositive;

    [Header("Применение")]
    [Min(0.01f)] public float duration = 3f;
    [Range(0f, 1f)] public float applicationChance = 1f;
    [Min(0.01f)] public float tickInterval = 0.5f;
    [Min(0f)] public float amountPerTick = 1f;

    [Header("Оцепенение")]
    [Range(0f, 1f)] public float stunChancePerTick = 0.25f;
    [Min(0f)] public float stunDuration = 0.2f;

    [Header("Замедление")]
    [Range(0f, .9f)] public float movementSlow = .25f;

    [Header("Визуализация")]
    public Sprite icon;
    public StatusVfxAttachment vfxAttachment;
    public GameObject activeVfx;
    public GameObject stunVfx;

    internal bool HasPeriodicTicks => kind is StatusEffectKind.DamageOverTime or
        StatusEffectKind.HealOverTime or StatusEffectKind.IntermittentStun;
}
